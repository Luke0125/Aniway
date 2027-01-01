using UnityEngine;

namespace AniWay
{
    /// <summary>북극곰의 습성 '예민한 코'의 값. 움직임은 BearNoseHabit이 한다. 달리는 값(폭·피해·그림)은 '빙판 돌진'과 같다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/북극곰 패턴/예민한 코(습성)", fileName = "BearNoseHabit")]
    public sealed class BearNoseHabitData : ScriptableObject
    {
        [Tooltip("싸움이 시작되고 이만큼(초) 지난 뒤부터 반응한다")]
        [Min(0f)] public float FirstDelay = 2f;
        [Tooltip("한 번 달려들면 다시 반응하기까지(초)")]
        [Min(0f)] public float Cooldown = 14f;

        [Header("냄새 맡기 → 달려들기")]
        public string SniffMotion = "Sniff";
        [Tooltip("냄새를 맡으며 달릴 길을 보여 주는 시간(초)")]
        [Min(0.4f)] public float SniffSeconds = 0.8f;
        public BearRushPattern Rush;
        [Min(1f)] public float Speed = 12f;
        [Tooltip("먹은 자리를 이만큼(m) 지나쳐 달린다. 그 안에 벽이 있으면 머리를 부딪힌다")]
        [Min(0f)] public float PastFood = 2.5f;
        [Tooltip("아무리 멀어도 이만큼(m)까지만 달린다")]
        [Min(1f)] public float MaximumLength = 16f;
        [Tooltip("벽에 부딪히지 않았을 때 두리번거리는 시간(초)")]
        [Min(0f)] public float LookAroundSeconds = 0.6f;

        [Header("벽에 부딪혔을 때")]
        [Tooltip("기절하는 시간(초)")]
        [Min(0.1f)] public float DazeSeconds = 2.4f;
        [Tooltip("기절한 동안 직접 받는 피해에 곱하는 값")]
        [Min(1f)] public float DamageTaken = 1.3f;

        [Header("냄새: 먹은 자리에서 코까지 줄지어 흘러간다")]
        public FxSlot ScentArt;
        [Tooltip("냄새 가닥 사이의 거리(m)")]
        [Min(0.1f)] public float ScentGap = 0.75f;
        [Tooltip("냄새가 코에 닿기까지(초). 냄새를 맡는 시간보다 짧게")]
        [Min(0f)] public float ScentSeconds = 0.35f;
        [Tooltip("냄새가 피어오르는 높이(m). 먹은 동물의 머리 위다")]
        [Min(0f)] public float ScentHeight = 1.1f;
        [Tooltip("냄새를 맡을 때 코의 자리(m)")]
        public FacingOffset Nose;
    }
}
