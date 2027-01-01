using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>북극곰이 한 줄로 달리는 동작. 공격 '빙판 돌진'과 습성 '예민한 코'가 함께 쓴다. 값은 BearRushPattern에 있다.
    /// 길은 달리기 전에 정하고 바꾸지 않는다: Origin에서 Dir 쪽으로 Aim까지. 벽이 있으면 머리가 벽에 닿는 자리까지다.</summary>
    internal static class BearRun
    {
        const float SlowestPace = 0.35f;   // 미끄러지며 멈추는 끝의 빠르기(처음의 비율)
        const float WallGap = 0.3f;        // 머리끝에서 벽까지 이보다 가까이 멈추면 부딪힌 것이다

        /// <summary>toward 쪽으로 wanted(m)만큼 달릴 길.</summary>
        internal static BossCast Plan(BossBrain boss, BearRushPattern rush, Vector2 toward, float wanted)
        {
            Vector2 from = boss.Position, way = (toward - from).normalized;
            if (way == Vector2.zero) way = boss.RenderedFacing;
            float head = HeadRoom(boss, rush, way);
            Vector2 end = boss.FindStepEnd(from, from + way * (wanted + head), includeTargets: false);
            return new BossCast { Origin = from, Dir = way, Aim = from + way * Mathf.Max(0f, Vector2.Distance(from, end) - head) };
        }

        internal static void Warn(BossBrain boss, BearRushPattern rush, BossCast path) =>
            boss.Telegraphs[0].ShowLine(path.Origin, path.Dir, Length(path) + rush.ReachOf(boss, path.Dir), rush.LaneWidth, followBody: false);

        internal static float Length(BossCast path) => Vector2.Distance(path.Origin, path.Aim);

        /// <summary>이 길로 달리면 벽에 머리를 부딪히는가. 몇 걸음 못 달리는 길이면 힘이 붙지 않아 그냥 멈춘다.</summary>
        internal static bool Crashes(BossBrain boss, BearRushPattern rush, BossCast path)
        {
            if (Length(path) < rush.CrashRunUp) return false;
            float ahead = HeadRoom(boss, rush, path.Dir) + WallGap;
            return Vector2.Distance(path.Aim, boss.FindStepEnd(path.Aim, path.Aim + path.Dir * ahead, includeTargets: false)) < ahead - 0.01f;
        }

        // 몸 원보다 앞으로 나온 머리의 길이
        static float HeadRoom(BossBrain boss, BearRushPattern rush, Vector2 way) => rush.ReachOf(boss, way) - boss.Data.BodyRadius;

        internal static IEnumerator Go(BossBrain boss, BearRushPattern rush, BossCast path, float speed)
        {
            float length = Length(path), gone = 0f, nextPuffAt = 0f;
            float skid = Crashes(boss, rush, path) ? 0f : rush.SkidLength;
            Vector2 feet = Vector2.down * rush.FeetDepth;
            BossBrain.State running = boss.Current;
            var struck = new HashSet<IDamageable>();
            IceLane ice = IceLane.Lay(rush.Ice, path.Origin, path.Dir);
            // 도중에 끊기면 예고와 함께 치워진다
            boss.KeepWhileWarning(FrameFx.Spawn(rush.SprayArt, path.Origin + feet, follow: boss.transform, followOffset: feet));
            boss.PassThroughTarget(true);
            boss.PlayPose(rush.RunMotion, path.Dir, length / (speed * SlowestPace));
            while (gone < length)
            {
                yield return null;
                float left = length - gone;
                float pace = left < skid ? Mathf.Lerp(SlowestPace, 1f, left / skid) : 1f;
                float step = Mathf.Min(left, speed * pace * Time.deltaTime);
                Strike(boss, rush, path, gone, step, struck);
                // 받혀서 쓰러진 동물 대신 나온 동물의 공격에 비틀거리거나 약해졌으면, 이미 시작한 그 동작을 덮지 않는다
                if (boss.Current != running) yield break;
                gone += step;
                boss.MoveSequenceBody(path.Origin + path.Dir * gone);
                if (ice != null) ice.ReachTo(gone);
                if (Time.time < nextPuffAt) continue;
                nextPuffAt = Time.time + rush.PuffGap;
                FrameFx.Spawn(rush.PuffArt, boss.Position + feet + Random.insideUnitCircle * 0.4f, flipX: Random.value < 0.5f);
            }
            boss.PassThroughTarget(false);
            boss.HideTelegraphs();   // 발밑의 얼음 가루
            boss.EndPose();
        }

        static void Strike(BossBrain boss, BearRushPattern rush, BossCast path, float gone, float step, HashSet<IDamageable> struck)
        {
            var hits = new List<IDamageable>();
            HitScan.Box(path.Origin + path.Dir * gone, path.Dir, step + rush.ReachOf(boss, path.Dir), rush.LaneWidth, boss.TargetLayers, hits);
            foreach (IDamageable target in hits)
            {
                if (!struck.Add(target)) continue;
                // 길 가운데에서 벗어나 있던 쪽으로 튕겨 낸다 → 달리는 몸에 다시 걸리지 않는다
                var side = new Vector2(-path.Dir.y, path.Dir.x);
                if (Vector2.Dot(target.Position - path.Origin, side) < 0f) side = -side;
                if (PlayerBossEffects.Hit(target, rush.RushHit(boss), BossPlayerEffect.Push, rush.PushSeconds, rush.PushDistance,
                    way: side + path.Dir * 0.5f))
                    FrameFx.Spawn(rush.PuffArt, target.Position);
            }
        }

        /// <summary>벽에 머리를 부딪히는 순간. 이어서 비틀거리게 하는 일(Stun)은 부른 쪽이 한다.</summary>
        internal static IEnumerator Crash(BossBrain boss, BearRushPattern rush, BossCast path)
        {
            boss.PlayPose(rush.CrashMotion, path.Dir, rush.CrashSeconds);
            FrameFx.Spawn(rush.CrashArt, path.Aim + path.Dir * rush.ReachOf(boss, path.Dir));
            ScreenShake.Play(rush.CrashShakeSeconds, rush.CrashShakeAmplitude);
            boss.ReportWallHit();
            yield return new WaitForSeconds(rush.CrashSeconds);
        }
    }
}
