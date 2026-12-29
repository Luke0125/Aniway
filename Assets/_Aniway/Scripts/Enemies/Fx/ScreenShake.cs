using UnityEngine;

namespace AniWay
{
    /// <summary>화면 흔들림. 실행 중에 지금 카메라(Camera.main)에 저절로 붙는다 → 씬과 카메라 코드는 고치지 않는다.
    /// 두 가지가 있다: 떨림(Play — 보스 연출, 플레이어가 맞음)과 밀림(Kick — 때린 쪽으로 툭 밀렸다가 돌아옴).
    /// 한 프레임의 순서: Update에서 지난 프레임의 흔들림을 걷어 내 '기억해 둔 제자리'로 되돌린다 →
    /// 카메라를 옮기는 코드(StageLabFlow·RoomCamera의 LateUpdate)가 이번 자리를 정한다 →
    /// 맨 마지막 LateUpdate(실행 순서 1000)에서 그 자리를 제자리로 기억하고 흔들림만큼 더해 화면에 그린다.
    /// 그래서 끝나면 정확히 제자리이고, 방이 바뀌어도 카메라 코드의 자리를 그대로 따른다.
    /// 세기에는 설정의 '화면 흔들림'(0~100%)을 곱한다.
    /// 시간은 실제 시간으로 잰다 → 때리는 순간의 멈춤(HitStop) 동안에도 흔들린다. 창이 떠서 시간이 멈추면(0) 그 프레임에 끝낸다.</summary>
    [DefaultExecutionOrder(1000)]
    public class ScreenShake : MonoBehaviour
    {
        const float NoisePerSecond = 24f;   // 떨림이 방향을 바꾸는 빠르기. 프레임마다 무작위로 튀면 지지직거려 보인다
        const float KickSwings = 0.75f;     // 밀림이 돌아올 때 반대로 한 번 넘어갔다 멈춘다(왕복 횟수)

        float _duration, _remaining, _amplitude;                 // 떨림
        Vector2 _kick;                                           // 밀림(방향 × 거리)
        float _kickDuration, _kickRemaining;
        float _clock;
        Vector3 _rest;      // 흔들기 전 제자리(이번 프레임에 카메라 코드가 정한 자리)
        Vector3 _written;   // 흔들어서 써 둔 자리
        bool _applied;      // 지금 카메라에 흔들림이 더해져 있는지

        /// <summary>지금 카메라를 seconds 동안 amplitude(m)만큼 떤다. 더 센 떨림이 돌고 있으면 그대로 둔다.</summary>
        public static void Play(float seconds, float amplitude)
        {
            amplitude *= GameSettings.ShakeStrength;
            if (seconds <= 0f || amplitude <= 0f) return;
            ScreenShake shake = OnMainCamera();
            if (shake != null) shake.Begin(seconds, amplitude);
        }

        /// <summary>direction 쪽으로 amplitude(m)만큼 툭 밀렸다가 seconds 동안 돌아온다. 더 크게 밀린 중이면 그대로 둔다.</summary>
        public static void Kick(Vector2 direction, float seconds, float amplitude)
        {
            amplitude *= GameSettings.ShakeStrength;
            if (seconds <= 0f || amplitude <= 0f || direction.sqrMagnitude < 0.0001f) return;
            ScreenShake shake = OnMainCamera();
            if (shake != null) shake.BeginKick(direction.normalized * amplitude, seconds);
        }

        static ScreenShake OnMainCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return null;
            var shake = cam.GetComponent<ScreenShake>();
            return shake != null ? shake : cam.gameObject.AddComponent<ScreenShake>();
        }

        // 남은 시간만큼 약해진다(끝으로 갈수록 0에 가깝게)
        float Strength => _remaining > 0f ? _amplitude * (_remaining / _duration) : 0f;
        float KickStrength => _kickRemaining > 0f ? _kick.magnitude * (_kickRemaining / _kickDuration) : 0f;

        void Begin(float seconds, float amplitude)
        {
            if (enabled && Strength >= amplitude) return;
            _duration = seconds;
            _remaining = seconds;
            _amplitude = amplitude;
            enabled = true;
        }

        void BeginKick(Vector2 kick, float seconds)
        {
            if (enabled && KickStrength >= kick.magnitude) return;
            _kick = kick;
            _kickDuration = seconds;
            _kickRemaining = seconds;
            enabled = true;
        }

        // 카메라 코드(LateUpdate)보다 먼저 지난 흔들림을 걷어 낸다
        void Update() => Restore();

        void LateUpdate()
        {
            Restore();
            Vector2 offset = Vector2.zero;
            if (Time.timeScale <= 0f) _remaining = _kickRemaining = 0f;
            else
            {
                offset = Shaken() + Kicked();   // 시작한 프레임에는 가장 큰 값을 그대로 보인다
                float dt = Time.unscaledDeltaTime;
                _clock += dt;
                _remaining = Mathf.Max(0f, _remaining - dt);
                _kickRemaining = Mathf.Max(0f, _kickRemaining - dt);
            }
            if (offset == Vector2.zero && _remaining <= 0f && _kickRemaining <= 0f)
            {
                enabled = false;   // 이미 제자리다
                return;
            }
            _rest = transform.position;
            transform.position = _rest + (Vector3)offset;
            _written = transform.position;
            _applied = true;
        }

        // 부드러운 무작위(펄린 노이즈)로 방향을 이어 가며 떤다
        Vector2 Shaken()
        {
            if (_remaining <= 0f) return Vector2.zero;
            float at = _clock * NoisePerSecond;
            var noise = new Vector2(Mathf.PerlinNoise(at, 0.37f), Mathf.PerlinNoise(0.71f, at + 31.4f)) * 2f - Vector2.one;
            return Vector2.ClampMagnitude(noise * 1.6f, 1f) * Strength;
        }

        // 처음에 끝까지 밀렸다가, 점점 줄며 반대로 조금 넘어갔다 멈춘다
        Vector2 Kicked()
        {
            if (_kickRemaining <= 0f) return Vector2.zero;
            float left = _kickRemaining / _kickDuration;
            return _kick * (left * left * Mathf.Cos((1f - left) * KickSwings * 2f * Mathf.PI));
        }

        // 흔들어 둔 자리 그대로면 기억해 둔 제자리로 되돌린다. 그 사이에 다른 코드가 옮겼으면 그 자리를 그대로 둔다
        void Restore()
        {
            if (!_applied) return;
            _applied = false;
            if (transform.position == _written) transform.position = _rest;
        }

        // 중간에 꺼지면(씬 바뀜 등) 제자리로 돌려 둔다
        void OnDisable() => Restore();
    }
}
