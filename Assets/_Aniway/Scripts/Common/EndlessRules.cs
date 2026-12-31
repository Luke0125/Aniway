using UnityEngine;

namespace AniWay
{
    /// <summary>무한 모드의 수치(모두 시험값). 에셋 하나를 Resources에서 읽는다. 기본 모드에는 쓰지 않는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/무한 모드 규칙", fileName = ResourceName)]
    public sealed class EndlessRules : ScriptableObject
    {
        public const string ResourceName = "EndlessRules";

        [Header("스테이지마다")]
        [Tooltip("1·2·3스테이지의 적과 보스의 HP에 더 곱하는 배율. 전투 방마다 버프를 받는 만큼 기본 모드보다 높인다")]
        public float[] StageHp = { 1f, 1.15f, 1.25f };

        [Header("바퀴마다")]
        [Tooltip("한 바퀴를 돌 때마다 적과 보스의 HP에 다시 곱하는 배율. 1.6이면 2바퀴 ×1.6, 3바퀴 ×2.56. 버프가 쌓이는 힘도 바퀴마다 곱으로 커져서, 더하는 배율로는 어느 바퀴부터 적이 따라오지 못한다")]
        [Min(1f)] public float HpGrowth = 1.6f;
        [Tooltip("한 바퀴를 돌 때마다 플레이어가 받는 피해에 다시 곱하는 배율. 1.4면 2바퀴 ×1.4, 3바퀴 ×1.96")]
        [Min(1f)] public float DamageGrowth = 1.4f;
        [Tooltip("한 바퀴를 돌 때마다 웨이브마다 늘어나는 엘리트 수")]
        [Min(0)] public int ElitesPerRound = 1;
        [Tooltip("늘어난 엘리트가 한 웨이브에서 차지할 수 있는 가장 큰 비율")]
        [Range(0f, 1f)] public float MostElites = 0.5f;

        [Header("보상")]
        [Tooltip("고를 버프가 남지 않은 전투 방에서 대신 회복하는 HP")]
        [Min(0)] public int HealWithoutBuff = 30;

        private static EndlessRules _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _loaded = null;

        /// <summary>규칙 에셋. 없으면 경고 한 번 뒤 위에 적힌 수치로 돌아간다.</summary>
        internal static EndlessRules Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<EndlessRules>(ResourceName);
            if (_loaded != null) return _loaded;
            Debug.LogWarning("[무한 모드] EndlessRules 에셋이 없어 코드에 적힌 수치를 씁니다.");
            _loaded = CreateInstance<EndlessRules>();
            return _loaded;
        }
    }
}
