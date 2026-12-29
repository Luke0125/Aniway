using UnityEngine;

namespace AniWay
{
    /// <summary>맞은 몸 그림이 때린 쪽 반대로 살짝 밀렸다가 돌아온다(쓰러질 때는 밀린 자리에 남는다).
    /// 그림만 움직이고 몸의 위치·충돌·판정은 그대로다. 화면 흔들림(ScreenShake)과 같은 방식:
    /// Update에서 밀어 둔 만큼 걷어 내고, 다른 코드가 자리를 정한 뒤(도약 높이) LateUpdate에서 더한다 → 끝나면 정확히 제자리다.
    /// 몸 그림(자식)에만 붙인다 — 루트를 밀면 충돌 위치까지 움직인다.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class HitRecoil : MonoBehaviour
    {
        const float SlideSeconds = 0.28f;   // 쓰러지며 밀려가는 시간

        Vector2 _push;
        float _start, _seconds;
        bool _stay;
        Vector3 _rest, _written;
        bool _applied;

        /// <summary>대상에 밀림 부품을 붙이고(처음 한 번만) 돌려준다.</summary>
        public static HitRecoil On(Transform target)
        {
            var recoil = target.GetComponent<HitRecoil>();
            return recoil != null ? recoil : target.gameObject.AddComponent<HitRecoil>();
        }

        /// <summary>push(m)만큼 밀렸다가 seconds 동안 돌아온다.</summary>
        public void Play(Vector2 push, float seconds) => Begin(push, seconds, false);

        /// <summary>push(m)만큼 밀려가 그 자리에 남는다(쓰러질 때).</summary>
        public void Slide(Vector2 push) => Begin(push, SlideSeconds, true);

        void Begin(Vector2 push, float seconds, bool stay)
        {
            _push = push;
            _start = Time.time;
            _seconds = Mathf.Max(0.01f, seconds);
            _stay = stay;
            enabled = true;
        }

        void Update() => Restore();

        void LateUpdate()
        {
            Restore();
            float t = (Time.time - _start) / _seconds;
            if (t >= 1f && !_stay)
            {
                enabled = false;   // 이미 제자리다
                return;
            }
            float left = 1f - Mathf.Clamp01(t);
            // 돌아올 때는 처음에 가장 멀고, 밀려갈 때는 맞은 순간 3분의 1을 밀린 뒤 미끄러진다
            float amount = _stay ? 1f - left * left * 0.67f : left * left;
            _rest = transform.localPosition;
            transform.localPosition = _rest + (Vector3)(_push * amount);
            _written = transform.localPosition;
            _applied = true;
        }

        // 밀어 둔 자리 그대로면 제자리로 되돌린다. 그 사이에 다른 코드가 옮겼으면(도약 높이) 그 자리를 그대로 둔다
        void Restore()
        {
            if (!_applied) return;
            _applied = false;
            if (transform.localPosition == _written) transform.localPosition = _rest;
        }

        void OnDisable() => Restore();
    }
}
