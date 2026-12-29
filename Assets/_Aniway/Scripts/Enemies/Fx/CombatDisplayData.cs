using TMPro;
using UnityEngine;

namespace AniWay
{
    /// <summary>전투 표시(머리 위 막대·피해 숫자·짧은 낱말)의 그림과 글꼴, 움직임 값 한곳.
    /// 그림은 게임 그림과 같은 픽셀 크기로 그린 한 장(UI/Sprites/Game/Hud/combat_display.png)에 들어 있다.
    /// Resources 폴더(ScriptableObjects/Enemies/Resources)에 두고 코드가 이름으로 읽는다 → 씬에 연결하지 않아도 모든 씬에서 보인다.
    /// 막대 색은 EnemyHpBars의 칸에서 바꾼다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/전투 표시 데이터", fileName = ResourceName)]
    public class CombatDisplayData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "CombatDisplayData";

        [Header("막대 틀 — Sprite 테두리(Border)의 안쪽이 HP가 차는 홈이다. 가로만 늘려 쓴다")]
        public Sprite EnemyFrame;
        public Sprite PurifiableFrame;
        public Sprite EliteFrame;
        public Sprite ElitePurifiableFrame;
        public Sprite PlayerFrame;
        public Sprite SatietyFrame;

        [Header("홈을 채우는 그림 — 흰색~회색이고 색은 코드가 곱한다. 높이가 틀의 홈 높이와 같아야 한다")]
        public Sprite Fill;
        public Sprite EliteFill;
        public Sprite SatietyFill;
        [Tooltip("흰 네모(눈금)")]
        public Sprite White;

        [Header("표식 — 정화 가능(물방울), 막힘(방패)")]
        public Sprite PurifyMark;
        public Sprite GuardMark;

        [Header("숫자 0~9 — 작은(화상·중독, 격앙 보스가 줄여 받은 피해), 보통, 큰(센 공격·약해짐·처치)")]
        public Sprite[] SmallDigits = new Sprite[0];
        public Sprite[] Digits = new Sprite[0];
        public Sprite[] LargeDigits = new Sprite[0];

        [Header("낱말(정화 가능·엘리트·벽 충돌·막힘·교대로 탈출)")]
        public TMP_FontAsset Font;
        [Tooltip("테두리가 있는 글꼴 재질. 비우면 글꼴의 기본 재질")]
        public Material FontOutline;
        [Tooltip("1080p 기준 픽셀")]
        public float WordSize = 17f;

        [Header("막대 움직임 — 방금 잃은 만큼은 하얗게 번쩍인 뒤 자국으로 남았다가 빠르게 줄어든다")]
        public Color TrailColor = new Color(1f, 0.93f, 0.72f);
        [Min(0f)] public float TrailFlashSeconds = 0.07f;
        [Tooltip("자국이 줄기 시작할 때까지(초)")]
        [Min(0f)] public float TrailHoldSeconds = 0.16f;
        [Tooltip("자국이 줄어드는 빠르기(막대 전체 = 1, 1초에)")]
        [Min(0.1f)] public float TrailSpeed = 2f;
        [Tooltip("쓰러지거나 정화된 적의 막대가 흐려져 사라지는 시간(초)")]
        [Min(0f)] public float LeaveSeconds = 0.3f;
        [Tooltip("정화하는 동안 그 적의 막대에 차오르는 색")]
        public Color PurifyProgressColor = new Color(0.9f, 1f, 0.94f);

        [Header("큰 숫자")]
        [Tooltip("센 공격·약해짐·처치 숫자의 색. 센 공격의 기준은 맞음 연출 데이터의 HeavyDamage")]
        public Color LargeHitColor = new Color(1f, 0.92f, 0.62f);
        [Tooltip("플레이어가 한 번에 최대 HP의 이만큼 이상 잃으면 큰 숫자로 보인다")]
        [Range(0f, 1f)] public float PlayerLargeHitRatio = 0.2f;

        internal bool IsReady => White != null && EnemyFrame != null && Fill != null && Digits.Length == 10;

        /// <summary>Resources 폴더에서 이름으로 읽는다. 없으면 null.</summary>
        public static CombatDisplayData Load() => Resources.Load<CombatDisplayData>(ResourceName);
    }
}
