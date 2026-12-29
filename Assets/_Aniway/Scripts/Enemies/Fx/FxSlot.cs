using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>효과 칸 하나: 어떤 이펙트(프리팹)를 몇 배 크기로 보일지. 그림은 48px = 1m로 줄여 두었고, 여기 배율로 Unity에서 보며 바로 키우거나 줄인다.</summary>
    [Serializable]
    public class FxSlot
    {
        public FrameFx Prefab;
        [Tooltip("그림 크기에 곱하는 배율(1 = 변환한 크기 그대로). 키우면 픽셀도 같이 굵어진다")]
        [Min(0.1f)] public float Scale = 1f;
        [Tooltip("배율 1일 때 그림이 나타내는 너비(m): 고리면 판정 지름, 줄기면 길이. 0이면 그림 한 장의 너비")]
        [Min(0f)] public float ArtWidth;

        // 이만큼 어긋날 때까지는 그린 크기 그대로 쓴다. 조금 늘리거나 줄이면 픽셀 굵기가 들쭉날쭉해진다
        const float Snap = 0.15f;

        /// <summary>그림을 width(m)에 맞추는 배율(FrameFx.Spawn의 scaleMultiplier). 거의 맞으면 1.</summary>
        internal float ScaleTo(float width)
        {
            float own = ArtWidth > 0f ? ArtWidth : Prefab.Width;
            float ratio = width / Mathf.Max(0.01f, own * Scale);
            return Mathf.Abs(ratio - 1f) <= Snap ? 1f : ratio;
        }
    }
}
