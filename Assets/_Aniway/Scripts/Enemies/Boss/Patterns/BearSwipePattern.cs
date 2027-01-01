using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>휘두르기: 오른쪽 앞발, 왼쪽 앞발, 마지막은 두 앞발로 크게. 세 번 모두 따로 예고하고, 둘째부터는 동물 쪽으로 한 걸음 다가서며 친다.
    /// 마지막은 범위가 넓고, 맞으면 밀려난다. 예고는 다가선 자리를 기준으로 처음부터 그 자리에 보인다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/북극곰 패턴/휘두르기", fileName = "Pattern_BearSwipe")]
    public sealed class BearSwipePattern : BossSequencePattern
    {
        [Serializable]
        public sealed class Stroke
        {
            [Tooltip("몸 동작 이름(준비 + 타격)")]
            public string Motion = "Swipe";
            [Tooltip("예고 시간(초). 첫 번째는 패턴의 예고 시간(Telegraph)을 쓴다")]
            [Min(0.4f)] public float Warning = 0.45f;
            [Min(1)] public int HitDamage = 12;
            [Min(0.1f)] public float Radius = 2.6f;
            [Range(1f, 180f)] public float HalfAngle = 50f;
            [Tooltip("예고하는 동안 다가서는 거리(m). 첫 번째는 제자리에서 친다")]
            [Min(0f)] public float Step = 0.9f;
            [Tooltip("맞으면 밀려나는 거리(m). 0이면 밀리지 않는다")]
            [Min(0f)] public float PushDistance;
            [Tooltip("휘두른 자국. 오른쪽을 보고 위에서 아래로 휘두르게 그린다")]
            public FxSlot Art;
            [Tooltip("자국을 반대로 뒤집는다(왼쪽 앞발)")]
            public bool Mirrored;
        }

        public Stroke[] Strokes = { new Stroke() };
        [Min(0.05f)] public float PushSeconds = 0.35f;
        [Tooltip("동물에게 이만큼(m)보다 가까이 다가서지 않는다")]
        [Min(0f)] public float StopDistance = 1.3f;
        [Tooltip("예고 시간 가운데 다가서는 데 쓰는 비율. 나머지는 제자리에서 겨눈다")]
        [Range(0.1f, 1f)] public float StepShare = 0.6f;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            Show(boss, cast, Strokes[0]);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast) => Strike(boss, cast, Strokes[0]);

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            for (int i = 1; i < Strokes.Length; i++)
            {
                yield return new WaitForSeconds(Active);
                Stroke stroke = Strokes[i];
                BossCast next = LockAim(boss);
                Vector2 from = boss.Position;
                float step = Mathf.Min(stroke.Step, Vector2.Distance(from, next.Aim) - StopDistance);
                if (step > 0f) next.Origin = boss.FindStepEnd(from, from + next.Dir * step, includeTargets: false);

                boss.BeginSequenceWarning(next.Dir);
                Show(boss, next, stroke);
                boss.FillTelegraphs(stroke.Warning);
                boss.PlayWindup(stroke.Motion, stroke.Warning);
                yield return Approach(boss, from, next.Origin, stroke.Warning);
                boss.EndSequenceWarning();
                Strike(boss, next, stroke);
                boss.PlayStrike(stroke.Motion);
            }
            yield return new WaitForSeconds(Active);
        }

        // 다가선 뒤의 자리를 기준으로 보인다. 몸을 따라 움직이면 예고가 밀려 보인다
        static void Show(BossBrain boss, BossCast cast, Stroke stroke) =>
            boss.Telegraphs[0].ShowSector(cast.Origin, cast.Dir, stroke.Radius, stroke.HalfAngle, followBody: false);

        IEnumerator Approach(BossBrain boss, Vector2 from, Vector2 to, float warning)
        {
            float startedAt = Time.time;
            while (true)
            {
                float t = (Time.time - startedAt) / warning;
                float moved = Mathf.Clamp01(t / StepShare);
                boss.MoveSequenceBody(Vector2.Lerp(from, to, moved * moved * (3f - 2f * moved)));   // 천천히 떼고 천천히 딛는다
                if (t >= 1f) yield break;
                yield return null;
            }
        }

        void Strike(BossBrain boss, BossCast cast, Stroke stroke)
        {
            // 뒤집는 그림은 반 바퀴 돌려야 같은 쪽을 본다
            FrameFx.Spawn(stroke.Art, cast.Origin, MathUtil.AngleOf(cast.Dir) + (stroke.Mirrored ? 180f : 0f), flipX: stroke.Mirrored);
            var hits = new List<IDamageable>();
            HitScan.Sector(cast.Origin, cast.Dir, stroke.Radius, stroke.HalfAngle, boss.TargetLayers, hits);
            DamageInfo hit = HitOf(boss, stroke.HitDamage);
            foreach (IDamageable target in hits)
                PlayerBossEffects.Hit(target, hit, stroke.PushDistance > 0f ? BossPlayerEffect.Push : BossPlayerEffect.None,
                    PushSeconds, stroke.PushDistance, way: target.Position - cast.Origin);
        }
    }
}
