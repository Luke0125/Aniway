using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>철사 꼬리 채찍: 몸을 한 바퀴 돌리며 긴 꼬리로 앞쪽 세 방향을 차례로 친다.
    /// 세 방향을 처음부터 함께 예고하고, 안쪽은 맞는 순서대로 찬다 → 어느 쪽이 먼저인지 보고 빠질 수 있다.
    /// 부채꼴이 조금 겹치지만 한 번 돌 때 한 번만 맞는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/극락조 패턴/철사 꼬리 채찍", fileName = "Pattern_BirdWhip")]
    public sealed class BirdWhipPattern : BossSequencePattern
    {
        [Tooltip("꼬리가 지나간 자국. 오른쪽을 보고, 가운데가 그림의 왼쪽 끝에 오게 그린다")]
        public FxSlot StrokeArt;
        [Min(1)] public int HitDamage = 18;
        [Min(0.1f)] public float Radius = 3.4f;
        [Tooltip("한 번 치는 부채꼴의 절반 각도(도)")]
        [Range(1f, 90f)] public float HalfAngle = 32f;
        [Tooltip("동물이 있는 쪽을 0도로 본 타격 방향(도). 적은 순서대로 친다. 몸은 시계 반대 방향으로 돈다")]
        public float[] Angles = { -60f, 0f, 60f };
        [Tooltip("타격 사이의 시간(초). 몸이 도는 그림과 맞춘다")]
        [Min(0.02f)] public float StrokeGap = 0.12f;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            for (int i = 0; i < Strokes(boss); i++)
                boss.Telegraphs[i].ShowSector(cast.Origin, Way(cast, i), Radius, HalfAngle);
            return cast;
        }

        internal override void FillTelegraphs(BossBrain boss, float seconds)
        {
            for (int i = 0; i < Strokes(boss); i++) boss.Telegraphs[i].FillOver(seconds + i * StrokeGap);
        }

        // 나머지 두 방향은 제 차례에 치운다
        internal override void HideTelegraphs(BossBrain boss) => boss.Telegraphs[0].Hide();

        public override void Perform(BossBrain boss, BossCast cast) => Stroke(boss, cast, 0);

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            for (int i = 1; i < Strokes(boss); i++)
            {
                yield return new WaitForSeconds(StrokeGap);
                boss.Telegraphs[i].Hide();
                Stroke(boss, cast, i);
                boss.ReportFollowUp();
            }
            yield return new WaitForSeconds(Active);
        }

        void Stroke(BossBrain boss, BossCast cast, int index)
        {
            Vector2 way = Way(cast, index);
            FrameFx.Spawn(StrokeArt, cast.Origin, MathUtil.AngleOf(way), scaleMultiplier: StrokeArt?.Prefab != null ? StrokeArt.ScaleTo(Radius) : 1f);
            var hits = new List<IDamageable>();
            HitScan.Sector(cast.Origin, way, Radius, HalfAngle, boss.TargetLayers, hits);
            hits.RemoveAll(target => !cast.Struck.Add(target));
            Damage(boss, hits, HitDamage);
        }

        Vector2 Way(BossCast cast, int index) => MathUtil.Rotate(cast.Dir, Angles[index]);

        int Strokes(BossBrain boss) => Mathf.Min(Angles.Length, boss.Telegraphs.Length);
    }
}
