using UnityEngine;

namespace AniWay
{
    /// <summary>기본 모드 난이도의 수치(모두 시험값). 에셋 하나를 Resources에서 읽는다. 보통은 여기 수치를 하나도 쓰지 않는다.
    /// 오염 단계는 쌓인다 → 3단계면 1·2·3단계의 규칙이 모두 걸린다. 몇 단계에서 무엇이 걸리는지는 RunDifficulty에, 화면에 적는 설명은 StoryLevel에 있다.
    /// 공격 예고 시간과 맞는 범위는 어느 난이도에서도 바꾸지 않는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/난이도 규칙", fileName = ResourceName)]
    public sealed class StoryRules : ScriptableObject
    {
        public const string ResourceName = "StoryRules";

        [Header("쉬움")]
        [Tooltip("플레이어가 받는 피해에 곱하는 배율")]
        [Range(0.1f, 1f)] public float EasyDamage = 0.6f;

        [Header("오염 1단계: 오염 구역이 더 빨리 번진다")]
        [Tooltip("구역이 늘어나는 빠르기. 1.5면 60초마다 한 칸이 40초마다 한 칸이 된다")]
        [Min(1f)] public float ContaminationSpeed = 1.5f;

        [Header("오염 2단계: 포만감이 더 빨리 줄어든다")]
        [Tooltip("시간이 지나며 줄어드는 포만감에 곱하는 배율. 스킬에 드는 포만감은 그대로다")]
        [Min(1f)] public float Hunger = 1.4f;

        [Header("오염 3단계: 웨이브마다 엘리트가 더 나온다")]
        [Tooltip("스테이지에 정해진 수에 더하는 엘리트 수")]
        [Min(0)] public int ExtraElites = 1;
        [Tooltip("늘어난 엘리트가 한 웨이브에서 차지할 수 있는 가장 큰 비율")]
        [Range(0f, 1f)] public float MostElites = 0.5f;

        [Header("오염 4단계: 다음 웨이브가 더 빨리 온다")]
        [Tooltip("적이 남아 있을 때 다음 웨이브를 기다려 주는 시간에 곱하는 배율. 0.4면 30초가 12초가 된다")]
        [Range(0.1f, 1f)] public float WaveWait = 0.4f;

        [Header("오염 5단계: 보스가 덜 쉬고 더 오래 버틴다")]
        [Tooltip("공격과 공격 사이에 쉬는 시간을 나누는 값. 격앙 배율과 곱한다")]
        [Min(1f)] public float BossSpeed = 1.2f;
        [Tooltip("보스의 최대 HP에 곱하는 배율")]
        [Min(1f)] public float BossHp = 1.2f;

        [Header("오염 6단계: 적이 더 자주, 더 세게 공격한다")]
        [Tooltip("잡몹의 공격 재사용 대기에 곱하는 배율")]
        [Range(0.1f, 1f)] public float AttackInterval = 0.8f;
        [Tooltip("플레이어가 받는 피해에 곱하는 배율")]
        [Min(1f)] public float Damage = 1.2f;

        private static StoryRules _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _loaded = null;

        /// <summary>규칙 에셋. 없으면 경고 한 번 뒤 위에 적힌 수치로 돌아간다.</summary>
        internal static StoryRules Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<StoryRules>(ResourceName);
            if (_loaded != null) return _loaded;
            Debug.LogWarning("[난이도] StoryRules 에셋이 없어 코드에 적힌 수치를 씁니다.");
            _loaded = CreateInstance<StoryRules>();
            return _loaded;
        }
    }
}
