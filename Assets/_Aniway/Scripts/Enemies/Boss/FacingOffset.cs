using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>보는 쪽에 따라 달라지는 몸 위의 자리(입, 앞발). 몸 기준점에서 잰 거리(m)다.</summary>
    [Serializable]
    public sealed class FacingOffset
    {
        [Tooltip("옆을 볼 때. 오른쪽 기준이고, 왼쪽을 보면 뒤집는다")]
        public Vector2 Side;
        [Tooltip("앞(아래)을 볼 때")]
        public Vector2 Front;
        [Tooltip("뒤(위)를 볼 때")]
        public Vector2 Back;

        /// <summary>facing은 보스가 보는 네 방향 가운데 하나(BossBrain.RenderedFacing).</summary>
        internal Vector2 Of(Vector2 facing)
        {
            if (facing.x != 0f) return new Vector2(facing.x < 0f ? -Side.x : Side.x, Side.y);
            return facing.y > 0f ? Back : Front;
        }
    }
}
