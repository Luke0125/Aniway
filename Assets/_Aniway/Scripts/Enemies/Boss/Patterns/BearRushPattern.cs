using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>빙판 돌진: 한 줄을 예고한 뒤 그대로 달려가며 길 위의 동물을 옆으로 튕겨 낸다. 달린 자리에는 얼음길이 남는다.
    /// 빙판 위에서 시작하면 더 멀리 달린다. 벽에 부딪히면 잠깐 비틀거린다.
    /// 격앙하면 부딪히지 않고 멈췄을 때 동물을 다시 겨눠 한 번 더 달린다. 두 번째에도 예고가 따로 있다.
    /// 습성 '예민한 코'(BearNoseHabit)도 이 값으로 달린다. 실제로 달리는 일은 BearRun이 한다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/북극곰 패턴/빙판 돌진", fileName = "Pattern_BearRush")]
    public sealed class BearRushPattern : BossSequencePattern
    {
        [Header("달리기")]
        public string RunMotion = "Run";
        [Min(1f)] public float Speed = 11f;
        [Tooltip("이만큼(m) 달릴 자리가 없으면 고르지 않는다")]
        [Min(1f)] public float MinimumLength = 4.5f;
        [Min(1f)] public float MaximumLength = 9f;
        [Tooltip("동물을 이만큼(m) 지나쳐 달린다")]
        [Min(0f)] public float PastTarget = 3f;
        [Tooltip("빙판 위에서 시작하면 최대 거리에 곱하는 값")]
        [Min(1f)] public float IceLengthMultiplier = 1.5f;
        [Tooltip("벽에 부딪히지 않을 때 끝에서 이만큼(m) 미끄러지며 멈춘다")]
        [Min(0.1f)] public float SkidLength = 1.6f;

        [Header("맞았을 때")]
        [Min(1)] public int HitDamage = 20;
        [Tooltip("맞는 폭(m). 예고의 폭과 같다")]
        [Min(0.1f)] public float LaneWidth = 2f;
        [Min(0f)] public float PushDistance = 3f;
        [Min(0.05f)] public float PushSeconds = 0.35f;

        [Header("벽에 부딪혔을 때")]
        public string CrashMotion = "Crash";
        [Min(0f)] public float CrashSeconds = 0.42f;
        [Tooltip("이만큼(m)은 달려야 부딪혀서 비틀거린다")]
        [Min(0f)] public float CrashRunUp = 2f;
        [Tooltip("돌진이 벽에서 끝났을 때 비틀거리는 시간(초)")]
        [Min(0f)] public float DazeSeconds = 1.2f;
        [Min(0f)] public float CrashShakeSeconds = 0.35f;
        [Min(0f)] public float CrashShakeAmplitude = 0.2f;

        [Header("격앙 — 부딪히지 않고 멈추면 다시 달린다")]
        [Tooltip("모두 몇 번 달리나. 벽에 부딪히면 거기서 끝난다")]
        [Min(1)] public int EnragedRuns = 2;
        [Tooltip("다시 달리기 전의 예고(초). 멈춘 자세를 Active만큼 보인 뒤에 시작한다")]
        [Min(EnemyAttackData.MinTelegraph)] public float NextWarning = 0.75f;

        [Header("그림")]
        [Tooltip("옆으로 달릴 때 몸 가운데에서 머리끝까지(m). 이 앞까지 맞고, 벽에서는 머리가 닿는 자리에 멈춘다")]
        [Min(0f)] public float HeadReach = 1.35f;
        [Tooltip("몸 가운데에서 발까지(m)")]
        [Min(0f)] public float FeetDepth = 0.42f;
        public IceLaneData Ice;
        [Tooltip("달리는 발밑의 얼음 가루. 몸을 따라간다")]
        public FxSlot SprayArt;
        [Tooltip("지나간 자리에 남는 눈먼지")]
        public FxSlot PuffArt;
        [Min(0.02f)] public float PuffGap = 0.08f;
        public FxSlot CrashArt;

        /// <summary>몸 가운데에서 달리는 쪽으로 몸이 어디까지 나와 있는가(m). 위아래로 달릴 때는 몸 반지름만큼이다.</summary>
        internal float ReachOf(BossBrain boss, Vector2 way) => Mathf.Lerp(boss.Data.BodyRadius, HeadReach, Mathf.Abs(way.x));
        internal DamageInfo RushHit(BossBrain boss) => HitOf(boss, HitDamage);

        // 길이를 좌표로 다시 재면 아주 조금 짧게 나오기도 한다 → 가장 짧은 돌진이 그 때문에 빠지지 않게
        const float Rounding = 0.01f;
        public override bool CanUse(BossBrain boss) => BearRun.Length(Plan(boss)) >= MinimumLength - Rounding;

        BossCast Plan(BossBrain boss)
        {
            float most = MaximumLength * (IceLane.TryFind(boss.Position, out _, out _) ? IceLengthMultiplier : 1f);
            float wanted = Vector2.Distance(boss.Position, boss.TargetPosition) + PastTarget;
            return BearRun.Plan(boss, this, boss.TargetPosition, Mathf.Clamp(wanted, MinimumLength, most));
        }

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = Plan(boss);
            BearRun.Warn(boss, this, cast);
            return cast;
        }

        // 타격은 달리는 동안 BearRun이 한다
        public override void Perform(BossBrain boss, BossCast cast) { }

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            for (int run = 1; ; run++)
            {
                yield return BearRun.Go(boss, this, cast, Speed);
                if (BearRun.Crashes(boss, this, cast))
                {
                    yield return BearRun.Crash(boss, this, cast);
                    boss.Stun(DazeSeconds, EnemyBrain.StunReason.WallHit);   // 하던 공격은 여기서 끝난다
                    yield break;
                }
                yield return new WaitForSeconds(Active);
                if (!boss.IsEnraged || run >= EnragedRuns || !CanUse(boss)) yield break;
                cast = Plan(boss);
                yield return WarnAgain(boss, cast);
            }
        }

        IEnumerator WarnAgain(BossBrain boss, BossCast cast)
        {
            boss.BeginSequenceWarning(cast.Dir);
            BearRun.Warn(boss, this, cast);
            boss.FillTelegraphs(NextWarning);
            boss.PlayWindup(Motion, NextWarning);
            yield return new WaitForSeconds(NextWarning);
            boss.EndSequenceWarning();
        }
    }
}
