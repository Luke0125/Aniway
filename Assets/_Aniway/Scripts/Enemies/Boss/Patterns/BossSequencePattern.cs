using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>첫 타격 뒤에도 이어지는 공격의 틀(전갈의 집게·꼬리 찍기, 극락조의 꼬리 채찍·분신).
    /// 첫 타격은 Perform에서, 나머지는 FinishSequence에서 한다.</summary>
    public abstract class BossSequencePattern : BossPatternData
    {
        internal virtual bool KeepsFullRecovery => false;
        internal abstract override IEnumerator FinishSequence(BossBrain boss, BossCast cast);

        protected static BossCast LockAim(BossBrain boss)
        {
            Vector2 facing = (boss.TargetPosition - boss.Position).normalized;
            return new BossCast
            {
                Origin = boss.Position,
                Aim = boss.TargetPosition,
                Dir = facing == Vector2.zero ? boss.RenderedFacing : facing,
            };
        }

        protected void Damage(BossBrain boss, IEnumerable<IDamageable> targets, int amount)
        {
            DamageInfo hit = HitOf(boss, amount);
            foreach (IDamageable target in targets) target.TakeDamage(hit);
        }

        protected DamageInfo HitOf(BossBrain boss, int amount) => new DamageInfo
        {
            Amount = amount,
            AttackName = PatternName,
            Element = boss.Data.Element,
            Source = boss.gameObject,
        };
    }
}
