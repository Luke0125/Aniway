using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>구애의 춤: 망토를 펼쳐 얼굴로 변하는 동안 바닥에 조명이 여러 개 켜지고, 다 켜진 순간 그 안에 있으면 홀린다.
    /// 평소에는 홀린 동물을 가만히 노려보기만 하고, 격앙하면 다가온 동물에게 이어서 꼬리 채찍을 쓴다. 홀림은 BirdCharmPattern이 맡는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/극락조 패턴/구애의 춤", fileName = "Pattern_BirdDance")]
    public sealed class BirdDancePattern : BirdCharmPattern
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
                    if (cast.Struck.Add(target)) Charm(boss, target);
            }
        }
    }
}
