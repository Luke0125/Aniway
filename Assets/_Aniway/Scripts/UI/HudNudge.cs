using UnityEngine;

namespace AniWay
{
    /// <summary>못 쓰는 것을 눌렀을 때 HUD 칸이 좌우로 짧게 떨리는 값. 게임 시간이 느려지거나 멈춰도 같은 빠르기로 돈다.</summary>
    internal struct HudNudge
    {
        private const float Seconds = 0.3f, Width = 7f, Turns = 3f;

        private float _until;

        internal void Start() => _until = Time.unscaledTime + Seconds;

        /// <summary>1(막 눌렀을 때) → 0(끝).</summary>
        internal float Strength => Mathf.Clamp01((_until - Time.unscaledTime) / Seconds);

        /// <summary>제자리에서 옆으로 벗어난 거리.</summary>
        internal float Shift
        {
            get
            {
                float left = Strength;
                return left <= 0f ? 0f : Mathf.Sin((1f - left) * Turns * 2f * Mathf.PI) * Width * left;
            }
        }
    }
}
