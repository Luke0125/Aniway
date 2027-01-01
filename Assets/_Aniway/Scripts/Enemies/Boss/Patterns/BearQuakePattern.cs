using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>충격파: 앞발로 바닥을 내리찍을 때마다 얼음 가시가 부채꼴 여러 갈래로 바깥을 향해 솟아 나간다.
    /// 다음에 찍을 때는 방금 비어 있던 갈래로 나간다 → 가시가 지나간 자리로 한 걸음 옮기면 된다.
    /// 격앙하면 한 번 더 찍는다. 갈래와 피해는 BearQuakeWave가 맡는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/북극곰 패턴/충격파", fileName = "Pattern_BearQuake")]
    public sealed class BearQuakePattern : BossSequencePattern
    {
        [Header("얼음 가시")]
        [Min(1)] public int HitDamage = 14;
        [Min(0.5f)] public float Radius = 7f;
        [Tooltip("한 번에 나가는 갈래 수. 첫 갈래는 동물 쪽이다")]
        [Min(1)] public int Sectors = 3;
        [Tooltip("한 갈래의 절반 각도(도). 갈래 사이에는 이보다 조금 넓은 빈 곳이 남아야 한다")]
        [Range(1f, 90f)] public float HalfAngle = 27f;
        [Tooltip("가시가 퍼지는 빠르기(m/초)")]
        [Min(0.5f)] public float Speed = 8f;
        [Tooltip("가시에 맞는 두께(m)")]
        [Min(0.1f)] public float Band = 0.8f;

        [Header("잇달아 찍기")]
        [Min(1)] public int Stomps = 2;
        [Min(1)] public int EnragedStomps = 3;
        [Tooltip("다음에 찍을 갈래를 보여 주는 시간(초). 찍은 자세를 Active만큼 보인 뒤에 시작한다")]
        [Min(0.4f)] public float NextWarning = 0.65f;

        [Header("그림")]
        public FxSlot SlamArt;
        [Tooltip("내리찍은 앞발이 닿는 자리")]
        public FacingOffset Paws = new FacingOffset();
        [Tooltip("모양 3가지 × 솟기 2장 + 다 솟음 1장 + 부서짐 3장")]
        public Sprite[] SpikeArt = new Sprite[0];
        [Min(0f)] public float ShakeSeconds = 0.25f;
        [Min(0f)] public float ShakeAmplitude = 0.16f;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            BossCast cast = LockAim(boss);
            ShowSectors(boss, cast, 0);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast) => Stomp(boss, cast, 0);

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            int count = boss.IsEnraged ? EnragedStomps : Stomps;
            for (int i = 1; i < count; i++)
            {
                yield return new WaitForSeconds(Active);
                boss.BeginSequenceWarning(cast.Dir);
                ShowSectors(boss, cast, i);
                boss.FillTelegraphs(NextWarning);
                boss.PlayWindup(Motion, NextWarning);
                yield return new WaitForSeconds(NextWarning);
                boss.EndSequenceWarning();
                Stomp(boss, cast, i);
                boss.PlayStrike(Motion);
            }
            yield return new WaitForSeconds(Active);
        }

        void ShowSectors(BossBrain boss, BossCast cast, int stomp)
        {
            for (int i = 0; i < Mathf.Min(Sectors, boss.Telegraphs.Length); i++)
                boss.Telegraphs[i].ShowSector(cast.Origin, Way(cast, stomp, i), Radius, HalfAngle);
        }

        // 홀수 번째에는 갈래 사이의 빈 곳으로 돌린다
        Vector2 Way(BossCast cast, int stomp, int sector) =>
            MathUtil.Rotate(cast.Dir, (sector + (stomp % 2) * 0.5f) * 360f / Sectors);

        void Stomp(BossBrain boss, BossCast cast, int stomp)
        {
            FrameFx.Spawn(SlamArt, cast.Origin + Paws.Of(boss.RenderedFacing));
            ScreenShake.Play(ShakeSeconds, ShakeAmplitude);
            var ways = new Vector2[Sectors];
            for (int i = 0; i < Sectors; i++) ways[i] = Way(cast, stomp, i);
            BearQuakeWave wave = BearQuakeWave.Launch(boss, this, cast.Origin, ways, HitOf(boss, HitDamage));
            boss.Hazards.Add(wave.gameObject);
        }
    }
}
