using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>가면 분신: 연기와 함께 셋으로 늘어나 무대를 돈다. 똑같이 생겼지만 발밑 그림자는 진짜에게만 있다.
    /// 진짜를 때리면 가짜가 사라지고 극락조가 비틀거린다. 가짜를 때리면 터지면서 그 자리에서 깃털이 날아온다(예고가 먼저 나온다).
    /// 끝까지 못 찾으면 남은 새가 모두 깃털을 던지고 가짜는 사라진다. 세 마리의 움직임은 BirdDecoys가 맡는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/극락조 패턴/가면 분신", fileName = "Pattern_BirdMask")]
    public sealed class BirdMaskPattern : BossSequencePattern
    {
        [Tooltip("HP가 이 비율 아래로 내려간 뒤에만 쓴다. 약해진 뒤에는 쓰지 않는다")]
        [Range(0f, 1f)] public float BelowHp = 0.65f;
        [Tooltip("몸을 가리는 연기. 나타날 때와 사라질 때 쓴다")]
        public FxSlot SmokeArt;
        [Tooltip("가짜가 터지는 그림")]
        public FxSlot PopArt;

        [Header("셋이 도는 동안")]
        [Tooltip("연기가 몸을 다 가리는 때(초). 이때 자리를 바꾼다")]
        [Min(0f)] public float SwapAt = 0.1f;
        [Tooltip("자리를 바꾼 뒤 돌기 시작할 때까지(초). 이 사이에 그림자를 볼 수 있다")]
        [Min(0f)] public float ShowSeconds = 0.5f;
        [Min(0.1f)] public float CircleSeconds = 5f;
        [Min(0.5f)] public float CircleRadius = 4f;
        [Tooltip("도는 빠르기(m/초)")]
        [Min(0.1f)] public float CircleSpeed = 3.2f;
        [Tooltip("진짜를 찾았을 때 비틀거리는 시간(초)")]
        [Min(0.1f)] public float FoundStagger = 1.5f;

        [Header("던지는 깃털 — 빠르기와 그림은 깃털 부채의 값을 쓴다")]
        public BossVolleyPattern Feathers;
        [Tooltip("한 마리가 던지는 수")]
        [Min(1)] public int FeatherCount = 3;
        [Range(0f, 90f)] public float FeatherSideAngle = 14f;
        [Tooltip("한 마리가 던진 깃털의 피해. 세 마리가 함께 던지므로 깃털 부채보다 작게 둔다")]
        [Min(1)] public int FeatherDamage = 10;
        [Tooltip("가짜가 터진 자리에서 깃털이 나가기까지의 예고(초)")]
        [Min(EnemyAttackData.MinTelegraph)] public float PopWarning = 0.6f;
        [Tooltip("못 찾았을 때 모두 던지기까지의 예고(초)")]
        [Min(EnemyAttackData.MinTelegraph)] public float FinaleWarning = 0.7f;

        public override bool CanUse(BossBrain boss) =>
            boss.Room != null && !boss.IsWeakened && boss.Health.Hp <= boss.Health.MaxHp * BelowHp &&
            boss.TryGetComponent(out BirdDecoys _);

        public override BossCast ShowTelegraph(BossBrain boss) => LockAim(boss);

        public override void Perform(BossBrain boss, BossCast cast)
        {
            if (boss.TryGetComponent(out BirdDecoys decoys)) decoys.Scatter(this);
        }

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            if (boss.TryGetComponent(out BirdDecoys decoys)) yield return decoys.Play();
        }
    }
}
