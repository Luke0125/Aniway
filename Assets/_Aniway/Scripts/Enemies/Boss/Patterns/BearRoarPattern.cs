using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>포효: 숨을 깊이 들이쉰 뒤 크게 울부짖어 둘레의 동물을 바깥으로 밀어낸다. 피해는 작지만 벽 쪽으로 몰리고, 하던 정화가 끊긴다.
    /// 숨이 퍼지는 바람 고리(BearGustRing)는 보이기만 하고, 맞는 것은 울부짖는 순간 한 번이다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/북극곰 패턴/포효", fileName = "Pattern_BearRoar")]
    public sealed class BearRoarPattern : BossPatternData
    {
        [Header("맞았을 때")]
        [Min(1)] public int HitDamage = 10;
        [Min(0.1f)] public float Radius = 5f;
        [Min(0f)] public float PushDistance = 3.4f;
        [Min(0.05f)] public float PushSeconds = 0.4f;

        [Header("그림")]
        [Tooltip("입에서 나오는 숨. 오른쪽을 보고 그린다")]
        public FxSlot BreathArt;
        public FacingOffset Mouth = new FacingOffset();
        [Tooltip("퍼지는 바람 조각: 모양 3가지 × 진한 것부터 옅은 것까지 3장. 오른쪽이 바깥이다")]
        public Sprite[] GustArt = new Sprite[0];
        [Min(0.05f)] public float GustSeconds = 0.42f;
        [Min(0f)] public float ShakeSeconds = 0.4f;
        [Min(0f)] public float ShakeAmplitude = 0.12f;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            boss.Telegraphs[0].ShowCircle(boss.Position, Radius);
            return new BossCast { Origin = boss.Position, Aim = boss.TargetPosition, Dir = (boss.TargetPosition - boss.Position).normalized };
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            Vector2 facing = boss.RenderedFacing;
            FrameFx.Spawn(BreathArt, boss.Position + Mouth.Of(facing), facing.y * 90f, flipX: facing.x < 0f);
            BearGustRing.Spread(cast.Origin, Radius, GustSeconds, GustArt);
            ScreenShake.Play(ShakeSeconds, ShakeAmplitude);

            var hit = new DamageInfo { Amount = HitDamage, AttackName = PatternName, Element = boss.Data.Element, Source = boss.gameObject };
            var hits = new List<IDamageable>();
            HitScan.Circle(cast.Origin, Radius, boss.TargetLayers, hits);
            foreach (IDamageable target in hits)
                PlayerBossEffects.Hit(target, hit, BossPlayerEffect.Push, PushSeconds, PushDistance, way: target.Position - cast.Origin);
        }
    }
}
