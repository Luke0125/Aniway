using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>홀리는 공격의 틀(구애의 춤·깜짝 구애). 걸린 동물은 조금 다치면서 바로 홀려, 잠깐 극락조 쪽으로 걸어가며 공격과 스킬을 쓰지 못한다.
    /// 대시나 교대로 바로 풀린다(PlayerBossEffects). 홀린 뒤에는 가만히 노려보거나 이어서 꼬리 채찍을 쓴다.
    /// 채찍에는 따로 예고가 있고, 홀림이 풀린 뒤에 나간다.</summary>
    public abstract class BirdCharmPattern : BossSequencePattern
    {
        [Header("홀림")]
        [Min(1)] public int HitDamage = 12;
        [Min(0.1f)] public float CharmSeconds = 1.5f;
        [Tooltip("홀린 동물이 걸어오는 빠르기(m/초)")]
        [Min(0f)] public float CharmSpeed = 2.4f;
        [Tooltip("홀림이 끝난 뒤에도 노려보는 시간(초). 그 사이 몸을 추스를 수 있다")]
        [Min(0f)] public float StareSeconds = 0.5f;

        [Header("홀린 동물에게 이어서 쓰는 공격")]
        public BossPatternData FollowUp;
        [Tooltip("켜면 언제나, 끄면 격앙한 뒤에만 이어서 쓴다")]
        public bool FollowAlways;
        [Tooltip("홀린 뒤 이어지는 공격을 준비하기까지(초). 이 시간 + 그 공격의 예고가 홀리는 시간보다 길어야 피할 수 있다")]
        [Min(0f)] public float FollowDelay = 1.1f;

        /// <summary>피해와 홀림을 함께 준다.</summary>
        protected void Charm(BossBrain boss, IDamageable target) =>
            PlayerBossEffects.Hit(target, HitOf(boss, HitDamage), BossPlayerEffect.Charm, CharmSeconds, CharmSpeed);

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            if (!HasCharmed(boss))
            {
                yield return Missed(boss);
                yield break;
            }
            if (FollowUp != null && (FollowAlways || boss.IsEnraged))
            {
                boss.HoldStrikePose(FollowDelay);
                yield return new WaitForSeconds(FollowDelay);
                yield return boss.FollowWith(FollowUp);
                yield break;
            }
            // 홀린 동물이 걸어오는 동안 노려본다. 대시나 교대로 풀리면 거기서 끝난다
            boss.HoldStrikePose(CharmSeconds + StareSeconds);
            while (HasCharmed(boss)) yield return null;
        }

        /// <summary>아무도 홀리지 못했을 때. 그냥 얼굴을 접는다(나머지는 회복 동안).</summary>
        protected virtual IEnumerator Missed(BossBrain boss)
        {
            yield return new WaitForSeconds(Active);
        }

        static bool HasCharmed(BossBrain boss) =>
            boss.Target != null && boss.Target.TryGetComponent(out PlayerBossEffects effects) && effects.IsCharmed;
    }
}
