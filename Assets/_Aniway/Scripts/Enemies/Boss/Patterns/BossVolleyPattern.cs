using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>주사기 투척·깃털 부채: 부채꼴로 여러 발을 쏜다. 예고는 탄이 갈 방향의 선이다.
    /// 가운데 탄의 길이 막혀 있으면 고르지 않는다(잡몹 산탄과 같은 확인).</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 패턴 - 부채꼴 투척", fileName = "Pattern_Syringe")]
    public class BossVolleyPattern : BossPatternData
    {
        [Header("탄")]
        public EnemyProjectile ShotPrefab;
        [Min(1)] public int Count = 3;
        [Tooltip("가운데에서 가장 바깥 탄까지의 각도(도)")]
        public float SideAngle = 18f;
        public float ShotSpeed = 11f;
        [Tooltip("탄이 날아가는 거리(m)")]
        public float ShotRange = 18f;
        public int Damage = 8;
        [Tooltip("켜면 함께 쏜 탄 가운데 하나만 피해를 준다. 촘촘한 부채를 코앞에서 맞아도 한 번이다")]
        public bool HitsOnce;
        [Tooltip("탄이 나오는 자리 = 몸 가운데에서 이만큼(m) 앞")]
        public float MuzzleOffset = 0.6f;

        [Tooltip("날아가는 탄의 그림. 비우면 탄 프리팹의 그림을 쓴다")]
        public FxSlot FlightArt;
        [Tooltip("탄이 맞은 자리의 그림. 비우면 공통 그림을 쓴다")]
        public FxSlot ImpactArt;

        [Header("예고 선")]
        public float LineLength = 8f;
        public float LineWidth = 0.2f;

        public override bool CanUse(BossBrain boss)
        {
            if (ShotPrefab == null) return false;
            Vector2 muzzle = Vector2.MoveTowards(boss.Position, boss.TargetPosition, MuzzleOffset);
            return WallCheck.ReachesBody(muzzle, boss.TargetPosition, ShotPrefab.Radius, boss.Data.MoveRules.AttackPathMargin, boss.WallLayers, boss.TargetLayers);
        }

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            var cast = new BossCast { Aim = boss.TargetPosition };
            cast.Dir = (cast.Aim - boss.Position).normalized;
            ShowLines(boss, 0, boss.Position, cast.Dir, Count, SideAngle);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast) =>
            Fire(boss, boss.Position, cast.Dir, Count, SideAngle, Damage);

        /// <summary>탄이 갈 선을 first번째 예고 그림부터 차례로 그린다. 분신처럼 몸이 아닌 자리에서 쏠 때는 followBody를 끈다.</summary>
        internal void ShowLines(BossBrain boss, int first, Vector2 from, Vector2 dir, int count, float sideAngle, bool followBody = true)
        {
            for (int i = 0; i < count && first + i < boss.Telegraphs.Length; i++)
                boss.Telegraphs[first + i].ShowLine(from, MathUtil.Rotate(dir, AngleOf(i, count, sideAngle)),
                    LineLength, LineWidth, followBody, smoothFill: true);
        }

        internal void Fire(BossBrain boss, Vector2 from, Vector2 dir, int count, float sideAngle, int damage)
        {
            ProjectileShot shot = MakeShot(boss, damage, ShotSpeed, ShotRange);
            shot.FlightArt = FlightArt;
            shot.ImpactArt = ImpactArt;
            if (HitsOnce) shot.Struck = new HashSet<IDamageable>();
            for (int i = 0; i < count; i++)
            {
                Vector2 way = MathUtil.Rotate(dir, AngleOf(i, count, sideAngle));
                ProjectilePool.Get(ShotPrefab).Launch(shot, from + way * MuzzleOffset, way);
            }
        }

        // i번째 탄의 각도: −sideAngle … +sideAngle을 고르게 나눈다
        static float AngleOf(int i, int count, float sideAngle) =>
            count <= 1 ? 0f : Mathf.Lerp(-sideAngle, sideAngle, i / (float)(count - 1));
    }
}
