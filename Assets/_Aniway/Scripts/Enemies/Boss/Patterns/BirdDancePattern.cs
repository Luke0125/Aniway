using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>구애의 춤: 망토를 펼쳐 얼굴로 변하는 동안 바닥에 조명이 여러 개 켜지고, 다 켜진 순간 그 안에 있으면 홀린다.
    /// 홀리면 잠깐 극락조 쪽으로 걸어가며 공격과 스킬을 쓰지 못한다. 대시나 교대로 바로 풀린다(PlayerBossEffects).
    /// 평소에는 홀린 동물을 가만히 노려보기만 하고, 격앙하면 다가온 동물에게 이어서 꼬리 채찍을 쓴다. 채찍에는 따로 예고가 있고, 홀림이 풀린 뒤에 나간다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/극락조 패턴/구애의 춤", fileName = "Pattern_BirdDance")]
    public sealed class BirdDancePattern : BossSequencePattern
    {
        [Header("조명")]
        [Tooltip("예고 동안 바닥에 켜지는 조명")]
        public FxSlot LightArt;
        [Tooltip("홀리는 순간 조명마다 터지는 빛")]
        public FxSlot BurstArt;
        [Min(1)] public int Lights = 4;
        [Min(1)] public int EnragedLights = 6;
        [Min(0.1f)] public float Radius = 1.4f;
        [Tooltip("첫 조명은 동물에게, 나머지는 거기서 이만큼(m) 떨어진 둘레에 켠다")]
        [Min(0f)] public float RingDistance = 3.3f;
        [Tooltip("조명 가장자리끼리 적어도 이만큼(m) 벌린다. 그 사이로 빠져나간다")]
        [Min(0f)] public float Gap = 0.3f;

        [Header("홀림")]
        [Min(1)] public int HitDamage = 12;
        [Min(0.1f)] public float CharmSeconds = 1.5f;
        [Tooltip("홀린 동물이 걸어오는 빠르기(m/초)")]
        [Min(0f)] public float CharmSpeed = 2.4f;
        [Tooltip("홀림이 끝난 뒤에도 노려보는 시간(초). 그 사이 몸을 추스를 수 있다")]
        [Min(0f)] public float StareSeconds = 0.5f;

        [Header("격앙 — 홀린 동물에게 이어서 쓰는 공격")]
        public BossPatternData FollowUp;
        [Tooltip("홀린 뒤 이어지는 공격을 준비하기까지(초). 이 시간 + 그 공격의 예고가 홀리는 시간보다 길어야 피할 수 있다")]
        [Min(0f)] public float FollowDelay = 1.1f;

        const int Tries = 12;   // 자리가 좁을 때 각도를 바꿔 다시 찾는 횟수

        public override bool CanUse(BossBrain boss) => boss.Room != null;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            PlaceLights(boss, cast.Spots, Mathf.Min(boss.IsEnraged ? EnragedLights : Lights, boss.Telegraphs.Length));
            for (int i = 0; i < cast.Spots.Count; i++)
            {
                boss.Telegraphs[i].ShowCircle(cast.Spots[i], Radius, followBody: false);
                if (LightArt?.Prefab != null)
                    boss.KeepWhileWarning(FrameFx.Spawn(LightArt, cast.Spots[i], scaleMultiplier: LightArt.ScaleTo(Radius * 2f)));
            }
            return cast;
        }

        void PlaceLights(BossBrain boss, List<Vector2> spots, int count)
        {
            Rect floor = boss.Room.Floor;
            Vector2 first = Inside(floor, boss.TargetPosition);
            spots.Add(first);
            float start = (float)boss.Rng.NextDouble() * 360f;
            for (int i = 1; i < count; i++)
            {
                float angle = start + (i - 1) * 360f / (count - 1);
                // 벽 가까이에서는 안쪽으로 당긴 자리가 서로 붙을 수 있다 → 조금씩 돌려 보며 빈 곳을 찾는다
                for (int turn = 0; turn < Tries; turn++)
                {
                    Vector2 spot = Inside(floor, first + MathUtil.Rotate(Vector2.right, angle + turn * 360f / Tries) * RingDistance);
                    if (!IsApart(spot, spots)) continue;
                    spots.Add(spot);
                    break;
                }
            }
        }

        Vector2 Inside(Rect floor, Vector2 at) => new Vector2(
            Mathf.Clamp(at.x, floor.xMin + Radius, floor.xMax - Radius),
            Mathf.Clamp(at.y, floor.yMin + Radius, floor.yMax - Radius));

        bool IsApart(Vector2 spot, List<Vector2> spots)
        {
            float least = Radius * 2f + Gap;
            foreach (Vector2 other in spots)
                if ((spot - other).sqrMagnitude < least * least) return false;
            return true;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            var hits = new List<IDamageable>();
            foreach (Vector2 spot in cast.Spots)
            {
                FrameFx.Spawn(BurstArt, spot);
                HitScan.Circle(spot, Radius, boss.TargetLayers, hits);
                foreach (IDamageable target in hits)
                    if (cast.Struck.Add(target))
                        PlayerBossEffects.Hit(target, HitOf(boss, HitDamage), BossPlayerEffect.Charm, CharmSeconds, CharmSpeed);
            }
        }

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            if (!HasCharmed(boss))
            {
                yield return new WaitForSeconds(Active);   // 나머지는 회복 동안 얼굴을 접는다
                yield break;
            }
            if (boss.IsEnraged && FollowUp != null)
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

        static bool HasCharmed(BossBrain boss) =>
            boss.Target != null && boss.Target.TryGetComponent(out PlayerBossEffects effects) && effects.IsCharmed;
    }
}
