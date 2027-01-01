using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/전갈 패턴/모래 가르기")]
    public sealed class ScorpionSandRidgePattern : BossSequencePattern
    {
        // 둔덕과 결정은 그림을 늘리지 않고 줄을 따라 여러 개 세웁니다.
        const float MoundSpacing = 0.62f;
        const float MoundSway = 0.2f;
        const float CrystalSpacing = 0.9f;
        const float CrystalDrop = 0.3f;        // 위로 솟는 그림이라 밑동을 조금 내려 줄 가운데에 오게
        const float DepthPerMeter = 0.001f;    // 아래쪽 결정이 앞에 보이게

        public FxSlot TravelArt;
        public FxSlot EruptionArt;
        [Min(1)] public int TravelDamage = 14;
        [Min(1)] public int EruptionDamage = 18;
        [Min(1f)] public float MinimumDistance = 6.2f;
        [Min(1f)] public float MaximumTravel = 11.5f;
        [Min(0f)] public float AimPastTarget = 0.5f;
        [Min(0.1f)] public float LaneWidth = 2f;
        [Min(0.4f)] public float EruptionWarning = 0.55f;

        public override bool CanUse(BossBrain boss)
        {
            Vector2 offset = boss.TargetPosition - boss.Position;
            if (offset.magnitude < MinimumDistance) return false;
            float length = Vector2.Distance(boss.Position, EndPoint(boss, boss.Position, offset));
            if (length <= LaneWidth) return false;
            // 몸은 벽 앞에서 멈추고 줄도 거기서 끝난다 → 벽에 붙은 동물에게 닿지 않는 줄이면 다른 공격을 고른다
            var reached = new List<IDamageable>();
            HitScan.Box(boss.Position, offset, length, LaneWidth, boss.TargetLayers, reached);
            return reached.Count > 0;
        }

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            cast.Aim = EndPoint(boss, cast.Origin, cast.Aim - cast.Origin);
            boss.SetBurrow(true);
            DrawLane(boss, cast);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            DrawLane(boss, cast);
        }

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            var hits = new List<IDamageable>();
            var alreadyHit = new HashSet<IDamageable>();
            float started = Time.time;
            float duration = Mathf.Max(0.01f, Active);
            Vector2 previous = cast.Origin;
            int mounds = 0;
            while (true)
            {
                yield return null;
                float progress = Mathf.Clamp01((Time.time - started) / duration);
                Vector2 next = Vector2.Lerp(cast.Origin, cast.Aim, progress);
                float step = Vector2.Distance(previous, next);
                if (step > 0f)
                {
                    HitScan.Box(previous, cast.Dir, step, LaneWidth, boss.TargetLayers, hits);
                    hits.RemoveAll(target => !alreadyHit.Add(target));
                    Damage(boss, hits, TravelDamage);
                    boss.MoveSequenceBody(next);
                    mounds = RaiseMounds(cast, next, mounds, duration * (1f - progress) + EruptionWarning);
                    previous = next;
                }
                if (progress >= 1f) break;
            }

            boss.BeginSequenceWarning(cast.Dir);
            DrawLane(boss, cast);
            boss.FillTelegraphs(EruptionWarning);   // 분출 예고 안쪽이 분출하는 순간 꽉 차게
            yield return new WaitForSeconds(EruptionWarning);
            boss.EndSequenceWarning();
            float length = Vector2.Distance(cast.Origin, cast.Aim);
            HitScan.Box(cast.Origin, cast.Dir, length, LaneWidth, boss.TargetLayers, hits);
            Damage(boss, hits, EruptionDamage);
            boss.EmergeAt(cast.Aim);
            boss.PlayStrike(Motion);   // 솟는 순간에 뛰어오른다
            Erupt(cast, length);
        }

        /// <summary>몸이 지나간 자리마다 모래가 솟고, 그 아래의 금이 분출하는 순간까지 밝아진다. 지금까지 세운 개수를 돌려준다.</summary>
        int RaiseMounds(BossCast cast, Vector2 body, int count, float secondsToEruption)
        {
            if (TravelArt?.Prefab == null) return count;
            Vector2 side = new Vector2(-cast.Dir.y, cast.Dir.x);
            float passed = Vector2.Distance(cast.Origin, body);
            for (; (count + 0.5f) * MoundSpacing <= passed; count++)
            {
                bool even = count % 2 == 0;
                Vector2 at = cast.Origin + cast.Dir * ((count + 0.5f) * MoundSpacing) + side * (even ? MoundSway : -MoundSway);
                FrameFx.Spawn(TravelArt, at, flipX: even,
                    speed: TravelArt.Prefab.Duration / Mathf.Max(0.01f, secondsToEruption));
            }
            return count;
        }

        /// <summary>줄 전체에서 독 결정이 두 줄로 어긋나게 솟는다.</summary>
        void Erupt(BossCast cast, float length)
        {
            if (EruptionArt?.Prefab == null) return;
            Vector2 side = new Vector2(-cast.Dir.y, cast.Dir.x) * (LaneWidth * 0.24f);
            int count = Mathf.Max(1, Mathf.RoundToInt(length / CrystalSpacing));
            for (int i = 0; i < count * 2; i++)
            {
                bool left = i % 2 == 0;
                float along = (i / 2 + (left ? 0.3f : 0.7f)) * length / count;
                Vector2 at = cast.Origin + cast.Dir * along + (left ? side : -side) + Vector2.down * CrystalDrop;
                FrameFx crystal = FrameFx.Spawn(EruptionArt, at, flipX: i / 2 % 2 == (left ? 0 : 1));
                crystal.transform.position = new Vector3(at.x, at.y, (at.y - cast.Aim.y) * DepthPerMeter);
            }
        }

        Vector2 EndPoint(BossBrain boss, Vector2 origin, Vector2 offset)
        {
            float distance = Mathf.Min(MaximumTravel, offset.magnitude + AimPastTarget);
            return boss.FindStepEnd(origin, origin + offset.normalized * distance, includeTargets: false);
        }

        void DrawLane(BossBrain boss, BossCast cast)
        {
            boss.Telegraphs[0].ShowLine(cast.Origin, cast.Dir,
                Vector2.Distance(cast.Origin, cast.Aim), LaneWidth, followBody: false);
            boss.Telegraphs[1].ShowCircle(cast.Aim, 0.33f, followBody: false);
            boss.Telegraphs[1].ShowLockOutline(boss.Settings.Fx != null ? boss.Settings.Fx.RingSprite : null);
        }
    }
}
