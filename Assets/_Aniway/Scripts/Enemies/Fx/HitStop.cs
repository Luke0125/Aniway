using UnityEngine;

namespace AniWay
{
    /// <summary>때리는 순간의 짧은 멈춤. 게임 시간을 거의 멈췄다가(SlowScale) 실제 시간으로 잰 만큼 지나면 되돌린다.
    /// 판정·피해·재사용 대기가 모두 같은 시간을 쓰므로 함께 느려질 뿐 규칙은 그대로다.
    /// 시간을 0으로 하지 않는 이유: 0은 '창이 떠서 멈춘 것'이라는 뜻으로 다른 코드가 쓴다(머리 위 막대 숨김·일시정지 창).
    /// 멈춘 사이에 창(일시정지·버프·작별·결과)이 열리면 그 창은 느린 값을 원래 빠르기로 알고 있다가 닫을 때 되돌려 놓는다
    /// → 창이 떠 있는 동안은 기다리고, 닫히면 바로 1로 되돌린다. 다른 코드가 이미 1로 바꿨으면(씬을 새로 부름) 손을 뗀다.
    /// HitFeedback이 자기 오브젝트에 하나 붙여 쓴다.</summary>
    [DisallowMultipleComponent]
    public sealed class HitStop : MonoBehaviour
    {
        const float SlowScale = 0.05f;

        static HitStop _instance;

        bool _holding;
        float _startedAt, _until;   // 실제 시간. FixedUpdate 안에서 불려도 같은 시계를 쓰려고 realtimeSinceStartup으로 잰다
        float _nextAt;              // 이 시각 전에는 새로 멈추지 않는다(빠른 연타가 끊겨 보이지 않게)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        void Awake() => _instance = this;

        /// <summary>seconds 동안 멈춘다. 이미 멈춘 중이면 더 긴 쪽만 남는다(한 번에 여럿을 때려도 멈춤은 한 번).
        /// gap: 앞 멈춤이 끝난 뒤 다시 멈출 수 있을 때까지. 0이면 바로 멈춘다(처치처럼 꼭 느껴져야 하는 순간).</summary>
        internal static void Play(float seconds, float gap)
        {
            if (_instance != null && _instance.isActiveAndEnabled && seconds > 0f) _instance.Begin(seconds, gap);
        }

        void Begin(float seconds, float gap)
        {
            float now = Time.realtimeSinceStartup;
            if (!_holding)
            {
                if ((gap > 0f && now < _nextAt) || Time.timeScale != 1f) return;
                _holding = true;
                _startedAt = now;
                _until = now;
                Time.timeScale = SlowScale;
            }
            _until = Mathf.Max(_until, _startedAt + seconds);
            _nextAt = _until + gap;
        }

        void Update()
        {
            if (_holding && Time.realtimeSinceStartup >= _until && Time.timeScale > 0f) Release();
        }

        void OnDisable()
        {
            if (_holding) Release();
        }

        void Release()
        {
            _holding = false;
            if (Mathf.Approximately(Time.timeScale, SlowScale)) Time.timeScale = 1f;
        }
    }
}
