using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>오염 기둥. 몸은 막지 않는다. 정화 진행도를 가지고, 정화가 끊기면 줄어들고, 끝난 기둥은 그대로 남는다.
    /// 정화 입력은 BossPurifyChannel이 보고 Advance를 부른다.
    /// 진행도에 맞는 단계 그림을 보여 준다: 정화하는 동안은 경계가 빛나며 아래에서 위로 깨끗해지고, 끊기면 빛이 꺼진 채 되돌아간다.
    /// 단계 그림이 비어 있으면 색만 바뀐다. 그림은 시간과 판정에 관여하지 않는다.</summary>
    public class BossPillar : MonoBehaviour
    {
        [SerializeField] SpriteRenderer _sprite;
        [SerializeField] Sprite _purifiedSprite;
        [SerializeField] Color _dirtyColor = new Color(0.62f, 0.3f, 0.85f);
        [SerializeField] Color _cleanColor = new Color(0.6f, 0.9f, 1f);
        [Header("단계 그림 (0% → 100%)")]
        [Tooltip("정화하는 동안")]
        [SerializeField] Sprite[] _purifySteps = new Sprite[0];
        [Tooltip("정화가 끊겨 줄어드는 동안")]
        [SerializeField] Sprite[] _decaySteps = new Sprite[0];
        [Header("기둥 앞에 겹치는 빛")]
        [SerializeField] SpriteRenderer _light;
        [Tooltip("정화하는 동안 되풀이")]
        [SerializeField] Sprite[] _lightFrames = new Sprite[0];
        [Tooltip("정화가 끝난 순간 한 번")]
        [SerializeField] Sprite[] _doneFrames = new Sprite[0];
        [SerializeField, Min(1f)] float _framesPerSecond = 12f;

        BossData _settings;
        int _lastAdvanceFrame = -2;   // 첫 프레임에도 '정화 중'이 아니게
        float _doneAt;

        public float Progress { get; private set; }
        public bool IsDone { get; private set; }
        public event Action Completed;

        // Advance는 LateUpdate에서 불리므로 지난 프레임까지 본다
        bool IsPurifying => !IsDone && _lastAdvanceFrame >= Time.frameCount - 1;

        public void Setup(BossData settings)
        {
            _settings = settings;
            transform.localScale = Vector3.one * (settings.PillarRadius * 2f);   // 그림은 지름 1m 기준
            Paint();
            Burst(settings.Fx != null ? settings.Fx.PillarAppearColor : Color.clear);   // 어디에 생겼는지 보이게
        }

        /// <summary>발밑에서 기둥 가장자리까지의 거리.</summary>
        public float EdgeDistance(Vector2 feet) =>
            Mathf.Max(0f, Vector2.Distance(feet, transform.position) - _settings.PillarRadius);

        /// <summary>이번 프레임만큼 정화한다.</summary>
        public void Advance(float deltaTime)
        {
            if (IsDone) return;
            _lastAdvanceFrame = Time.frameCount;
            Progress = Mathf.Min(1f, Progress + deltaTime / _settings.PillarPurifySeconds);
            Paint();
            if (Progress >= 1f) Complete();
        }

        /// <summary>바로 끝낸다(시험 키).</summary>
        public void Complete()
        {
            if (IsDone) return;
            IsDone = true;
            _doneAt = Time.time;
            Progress = 1f;
            Paint();
            if (_settings != null) Burst(_settings.Fx != null ? _settings.Fx.PillarDoneColor : Color.clear);
            Completed?.Invoke();
        }

        // 지난 프레임에 정화하지 않았으면 줄어든다
        void Update()
        {
            ShowLight();
            if (IsDone || _settings == null || Progress <= 0f || IsPurifying) return;
            Progress = Mathf.Max(0f, Progress - _settings.PillarDecayPerSecond * Time.deltaTime);
            Paint();
        }

        // 연출 데이터가 있으면 기둥 자리에서 고리가 퍼진다
        void Burst(Color color)
        {
            BossFxData fx = _settings != null ? _settings.Fx : null;
            if (fx != null) FxBurst.Spawn(fx.RingSprite, transform.position, color, fx.PillarRingRadius, fx.RingSeconds);
        }

        void Paint()
        {
            if (_sprite == null) return;
            Sprite step = IsDone ? _purifiedSprite : StepAt(IsPurifying ? _purifySteps : _decaySteps, Progress);
            if (step != null) _sprite.sprite = step;
            _sprite.color = Color.Lerp(_dirtyColor, _cleanColor, Progress);
        }

        // 올림이라서 조금이라도 정화하면 바로 둘째 그림이 보인다
        static Sprite StepAt(Sprite[] steps, float progress) =>
            steps.Length == 0 ? null : steps[Mathf.CeilToInt(Mathf.Clamp01(progress) * (steps.Length - 1))];

        // 정화하는 동안은 빛이 오르고, 끝난 순간 한 번 번쩍인 뒤 꺼진다
        void ShowLight()
        {
            if (_light == null) return;
            Sprite frame = null;
            if (IsDone)
            {
                int index = (int)((Time.time - _doneAt) * _framesPerSecond);
                if (index < _doneFrames.Length) frame = _doneFrames[index];
            }
            else if (IsPurifying && _lightFrames.Length > 0)
                frame = _lightFrames[(int)(Time.time * _framesPerSecond) % _lightFrames.Length];
            _light.sprite = frame;
        }
    }
}
