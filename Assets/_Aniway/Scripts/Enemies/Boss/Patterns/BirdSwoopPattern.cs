using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>깜짝 구애: 동물을 따라다니던 동그라미가 멈추면 그 자리로 날아들어, 내려앉는 순간 망토를 확 펼쳐 얼굴을 들이민다.
    /// 동그라미 안에 있으면 조금 다치면서 바로 홀린다. 날아오는 동안에는 어디에도 걸리지 않는다.
    /// 동물이 기둥을 정화하려고 멈춰 서면 자주 쓴다(WhilePurifying). 피해도 바로 꼬리를 휘두르고, 그것까지 피하면 때릴 틈이 생긴다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/극락조 패턴/깜짝 구애", fileName = "Pattern_BirdSwoop")]
    public sealed class BirdSwoopPattern : BirdCharmPattern
    {
        [Header("날아들기")]
        [Min(0.1f)] public float Radius = 1.25f;
        [Tooltip("맞기 전 이만큼(초) 남았을 때 동그라미가 멈추고 날아오른다. 그 전까지는 동물을 따라다닌다")]
        [Min(0.1f)] public float FlightSeconds = 0.45f;
        [Tooltip("동그라미 가운데에서 이만큼(m) 떨어져 내려앉는다. 두 몸이 겹치지 않을 만큼 둔다")]
        [Min(0f)] public float LandingDistance = 1.05f;
        [Tooltip("가장 높이 떴을 때의 높이(m)")]
        [Min(0f)] public float FlightHeight = 1.1f;
        [Tooltip("나는 동안의 몸 동작")]
        public string FlightMotion = "SwoopFly";
        [Tooltip("내려앉으며 망토를 펼치는 순간 동그라미에서 터지는 빛")]
        public FxSlot BurstArt;

        [Header("빗나갔을 때 이어서 쓰는 공격")]
        public BossPatternData MissFollowUp;
        [Tooltip("내려앉은 뒤 이어지는 공격을 준비하기까지(초)")]
        [Min(0f)] public float MissDelay = 0.15f;
        [Tooltip("이어지는 공격의 예고(초). 0이면 그 공격의 예고를 그대로 쓴다")]
        [Min(0f)] public float MissWarning = 0.6f;

        // 내려앉는 자리는 언제나 동물의 위쪽 대각선이다. 아래에 내려앉으면 등을 보이고, 펼친 망토가 동물을 가린다
        const float LowestSide = 20f;    // 옆에서 이만큼(도)은 위로
        const float HighestSide = 65f;   // 바로 위는 피한다
        const float TurnStep = 40f;      // 거기가 막혔을 때 동그라미 둘레로 옮겨 보는 각도(도)
        const int Sides = 9;             // 한 바퀴

        // 몸을 웅크리는 동작은 날아오를 때까지다
        internal override float WindupSeconds(float telegraphSeconds) => Mathf.Max(0.05f, telegraphSeconds - FlightSeconds);

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            boss.Telegraphs[0].ShowCircle(cast.Aim, Radius, followBody: false);
            return cast;
        }

        internal override IEnumerator DuringTelegraph(BossBrain boss, BossCast cast, float seconds)
        {
            float landAt = Time.time + seconds;
            float leaveAt = landAt - FlightSeconds;
            while (Time.time < leaveAt)
            {
                yield return null;
                if (boss.Target == null) continue;
                cast.Aim = boss.TargetPosition;
                boss.Telegraphs[0].MovePinnedCircle(cast.Aim);
            }
            BossFxData fx = boss.Settings.Fx;
            boss.Telegraphs[0].ShowLockOutline(fx != null ? fx.RingSprite : null);

            Vector2 from = boss.Position;
            Vector2 landing = FindLanding(boss, cast.Aim);
            leaveAt = Time.time;
            boss.TurnTo(cast.Aim - from);
            boss.PlayPose(FlightMotion, cast.Aim - from, landAt - leaveAt);
            boss.Flight.TakeOff();
            while (Time.time < landAt)
            {
                float t = Mathf.InverseLerp(leaveAt, landAt, Time.time);
                boss.Flight.MoveTo(Vector2.Lerp(from, landing, Mathf.SmoothStep(0f, 1f, t)), 4f * FlightHeight * t * (1f - t));
                yield return null;
            }
            boss.Flight.MoveTo(landing, 0f);
            boss.Flight.Land();
            boss.TurnTo(cast.Aim - landing);
        }

        // 날아온 쪽의 위쪽 대각선 앞. 거기가 막혔으면 동그라미 둘레를 가까운 쪽부터 번갈아 본다
        Vector2 FindLanding(BossBrain boss, Vector2 aim)
        {
            Vector2 from = boss.Position - aim;
            float rise = Mathf.Clamp(Mathf.Atan2(from.y, Mathf.Abs(from.x)) * Mathf.Rad2Deg, LowestSide, HighestSide);
            Vector2 side = MathUtil.Rotate(Vector2.right, from.x >= 0f ? rise : 180f - rise);
            for (int i = 0; i < Sides; i++)
            {
                float angle = (i + 1) / 2 * (i % 2 == 0 ? TurnStep : -TurnStep);
                Vector2 at = aim + MathUtil.Rotate(side, angle) * LandingDistance;
                if (boss.Flight.IsFree(at) && Physics2D.Linecast(aim, at, boss.WallLayers).collider == null) return at;
            }
            return boss.Position;   // 둘레가 모두 막혀 있으면 제자리에서 뛰어올랐다 내려앉는다
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            FrameFx.Spawn(BurstArt, cast.Aim, scaleMultiplier: BurstArt?.Prefab != null ? BurstArt.ScaleTo(Radius * 2f) : 1f);
            var hits = new List<IDamageable>();
            HitScan.Circle(cast.Aim, Radius, boss.TargetLayers, hits);
            foreach (IDamageable target in hits) Charm(boss, target);
        }

        // 피했어도 그냥 물러나지 않고 바로 꼬리를 휘두른다
        protected override IEnumerator Missed(BossBrain boss)
        {
            if (MissFollowUp == null)
            {
                yield return base.Missed(boss);
                yield break;
            }
            boss.HoldStrikePose(MissDelay);
            yield return new WaitForSeconds(MissDelay);
            yield return boss.FollowWith(MissFollowUp, MissWarning);
        }
    }
}
