using System.Collections;
using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/전갈 패턴/부채꼴 독침")]
    public sealed class ScorpionStingFanPattern : BossSequencePattern
    {
        public EnemyProjectile ShotPrefab;
        public FxSlot FlightArt;
        public FxSlot WindupArt;
        [Min(1)] public int HitDamage = 11;
        [Min(0.1f)] public float ShotSpeed = 6.8f;
        [Min(0.1f)] public float ShotRange = 14f;
        [Min(0f)] public float TailBackOffset = 0.65f;
        [Min(0f)] public float TailHeightOffset = 0.4f;
        [Min(0f)] public float MinimumDistance = 3.5f;
        [Range(1f, 45f)] public float LaneSpacing = 22f;
        [Range(1f, 30f)] public float SecondRotation = 11f;
        [Min(0.4f)] public float BetweenVolleys = 0.90f;

        const float ShownStrikeSeconds = 0.25f;   // 첫 독침을 쏜 자세를 보이는 시간. 두 번째 예고 시간 안에서만 쓴다

        // 꼬리를 치켜든 그림에서 침 끝이 있는 자리(발 기준, m). 독이 여기에 맺힙니다. 독침이 떠나는 자리와 예고 선은 그대로입니다.
        static readonly Vector2 StingerFront = new Vector2(-0.20f, 0.86f);
        static readonly Vector2 StingerBack = new Vector2(0.16f, 1.00f);
        static readonly Vector2 StingerRight = new Vector2(-0.04f, 1.15f);

        public override bool CanUse(BossBrain boss) =>
            ShotPrefab != null && Vector2.Distance(boss.Position, boss.TargetPosition) >= MinimumDistance &&
            WallCheck.ReachesBody(boss.Position, boss.TargetPosition, ShotPrefab.Radius, 0f, boss.WallLayers, boss.TargetLayers);

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            // 네 발 모두 꼬리 끝 한 자리에서 출발합니다. 몸이 벽에 붙었을 때는
            // 벽을 가로질러 탄을 생성하지 않도록 꼬리 쪽 이동을 제한합니다.
            Vector2 offset = Vector2.up * TailHeightOffset - cast.Dir * TailBackOffset;
            float distance = offset.magnitude;
            Vector2 direction = offset.normalized;
            RaycastHit2D wall = Physics2D.CircleCast(cast.Origin, ShotPrefab.Radius, direction, distance, boss.WallLayers);
            cast.Origin += direction * (wall.collider == null ? distance : Mathf.Max(0f, wall.distance - 0.02f));
            Vector2 aim = (cast.Aim - cast.Origin).normalized;
            if (aim != Vector2.zero) cast.Dir = aim;
            Warn(boss, cast, 0f, TelegraphSeconds);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast) => Fire(boss, cast, 0f);

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            boss.BeginSequenceWarning(cast.Dir);
            float fireAt = Time.time + BetweenVolleys;
            Warn(boss, cast, SecondRotation, BetweenVolleys);
            yield return new WaitForSeconds(Mathf.Min(ShownStrikeSeconds, BetweenVolleys * 0.5f));
            boss.PlayWindup(Motion, fireAt - Time.time);
            yield return new WaitForSeconds(fireAt - Time.time);
            boss.EndSequenceWarning();
            Fire(boss, cast, SecondRotation);
            boss.PlayStrike(Motion);
            yield return new WaitForSeconds(Active);
        }

        void Warn(BossBrain boss, BossCast cast, float rotation, float seconds)
        {
            boss.SequencePose.Follow(WindupArt, boss.transform, boss.Position + Stinger(cast.Dir), cast.Dir, seconds);
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = Direction(cast, i, rotation);
                Vector2 start = cast.Origin;
                // 벽에서 사라지는 탄이라 예고 선도 벽 앞까지만 보여 줍니다.
                RaycastHit2D wall = Physics2D.CircleCast(start, ShotPrefab.Radius, dir, ShotRange, boss.WallLayers);
                float length = wall.collider == null ? ShotRange : wall.distance;
                boss.Telegraphs[i].ShowLine(start, dir, length, ShotPrefab.Radius * 2f);
            }
            boss.FillTelegraphs(seconds);   // 예고 안쪽이 이번 독침이 나가는 순간 꽉 차게
        }

        void Fire(BossBrain boss, BossCast cast, float rotation)
        {
            boss.SequencePose.StopEffect();
            ProjectileShot shot = MakeShot(boss, HitDamage, ShotSpeed, ShotRange);
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = Direction(cast, i, rotation);
                var projectile = ProjectilePool.Get(ShotPrefab);
                projectile.Launch(shot, cast.Origin, dir);
                // 독침 그림의 폭은 0.36m인 기본 탄에 맞춰 두었습니다.
                projectile.ApplyFlightArt(FlightArt, ShotPrefab.Radius * 2f / 0.36f);
            }
        }

        static Vector2 Stinger(Vector2 facing)
        {
            if (Mathf.Abs(facing.x) <= Mathf.Abs(facing.y)) return facing.y > 0f ? StingerBack : StingerFront;
            return facing.x > 0f ? StingerRight : new Vector2(-StingerRight.x, StingerRight.y);
        }

        Vector2 Direction(BossCast cast, int lane, float rotation) =>
            MathUtil.Rotate(cast.Dir, (lane - 1.5f) * LaneSpacing + rotation);
    }
}
