using UnityEngine;

namespace AniWay
{
    /// <summary>눈사태(격앙한 뒤에만): 하늘을 보고 길게 울면 한동안 천장에서 눈덩이가 떨어진다. 그동안 북극곰은 평소처럼 싸운다.
    /// 눈덩이마다 떨어질 자리를 먼저 보여 준다. 언제 어디에 떨어뜨릴지는 BearAvalanche가, 떨어지는 일은 포물선 탄(LobProjectile)이 맡는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/북극곰 패턴/눈사태", fileName = "Pattern_BearAvalanche")]
    public sealed class BearAvalanchePattern : BossPatternData
    {
        [Header("눈덩이 (피해·떨어지는 시간·맞는 반지름은 Lump에)")]
        public LobAttackData Lump;
        [Tooltip("눈덩이가 떨어지는 동안(초). 다시 쓰기까지의 시간(ReuseSeconds)보다 짧아야 겹치지 않는다")]
        [Min(0.1f)] public float Seconds = 7f;
        [Tooltip("눈덩이 사이의 시간(초)")]
        [Min(0.05f)] public float Gap = 0.35f;
        [Tooltip("이 높이(m)에서 나타난다. 화면 위쪽 바깥이어야 한다")]
        [Min(0f)] public float FallHeight = 12f;
        [Tooltip("몇 개에 하나씩 동물이 서 있는 자리에 떨어뜨리나. 나머지는 그 둘레와 방 곳곳에 번갈아 떨어진다")]
        [Min(1)] public int AimEvery = 3;
        [Tooltip("둘레에 떨어뜨릴 때 동물에게서 떨어진 거리(m): 가장 가까이·가장 멀리")]
        public Vector2 AroundDistance = new Vector2(1.8f, 4f);

        [Header("그림")]
        public FxSlot LumpArt;
        public FxSlot BurstArt;
        [Tooltip("입에서 나오는 숨. 오른쪽을 보고 그린다. 하늘을 보고 울므로 위로 기울여 쓴다")]
        public FxSlot BreathArt;
        public FacingOffset Mouth = new FacingOffset();
        [Min(0f)] public float ShakeSeconds = 0.6f;
        [Min(0f)] public float ShakeAmplitude = 0.1f;

        public override bool CanUse(BossBrain boss) =>
            boss.IsEnraged && boss.Room != null && Lump != null && Lump.Prefab != null;

        // 바닥에 미리 보여 줄 자리는 없다. 눈덩이마다 따로 보인다
        public override BossCast ShowTelegraph(BossBrain boss) =>
            new BossCast { Origin = boss.Position, Aim = boss.TargetPosition, Dir = (boss.TargetPosition - boss.Position).normalized };

        public override void Perform(BossBrain boss, BossCast cast)
        {
            Vector2 facing = boss.RenderedFacing;
            Vector2 breath = facing.x != 0f ? new Vector2(facing.x, 1f) : Vector2.up;
            FrameFx.Spawn(BreathArt, boss.Position + Mouth.Of(facing), MathUtil.AngleOf(breath));
            ScreenShake.Play(ShakeSeconds, ShakeAmplitude);
            boss.Hazards.Add(BearAvalanche.Begin(boss, this).gameObject);
        }
    }
}
