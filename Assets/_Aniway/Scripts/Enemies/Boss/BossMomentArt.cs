using UnityEngine;

namespace AniWay
{
    /// <summary>보스 연출의 픽셀 그림 모음: 퍼지는 고리와 번쩍이는 원, 기절 별, 땅속을 드나드는 자리.
    /// 고리와 원은 반경마다 한 장씩 그려 두었다. 퍼지는 동안 한 장을 늘리지 않고 지금 반경에 맞는 장으로 바꿔 끼운다 → 커져도 픽셀이 굵어지지 않는다.
    /// 에셋이 없거나 칸이 비면 예전처럼 원·네모로 보인다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 연출 그림", fileName = "BossMomentArt")]
    public sealed class BossMomentArt : ScriptableObject
    {
        const string ResourceName = "BossMomentArt";
        const float Margin = 6f / 48f;   // 그림 칸의 가장자리에서 고리 바깥까지(m)

        [Header("퍼지는 고리와 원 — 작은 반경부터. Plain 그림을 쓰던 자리가 모두 아래 그림들로 바뀐다")]
        public Sprite PlainRing;
        public Sprite[] Rings = { };
        public Sprite PlainDisc;
        public Sprite[] Discs = { };

        [Header("기절 별 — 도는 순서대로")]
        public Sprite[] Stars = { };
        [Min(1f)] public float StarFps = 8f;

        [Header("땅속을 드나드는 자리 — 누운 타원. 색은 보스 데이터(BossFxData)의 색을 곱한다")]
        public Sprite BurrowPool;
        public Sprite BurrowRipple;

        /// <summary>Resources 폴더에서 읽는다. 없으면 null.</summary>
        public static BossMomentArt Load() => Resources.Load<BossMomentArt>(ResourceName);

        /// <summary>plain(고리·원 한 장) 대신 쓸 반경별 그림들. 바꿀 그림이 없으면 null.</summary>
        internal static Sprite[] StepsFor(Sprite plain)
        {
            BossMomentArt art = plain != null ? Load() : null;
            if (art == null) return null;
            Sprite[] steps = plain == art.PlainRing ? art.Rings : plain == art.PlainDisc ? art.Discs : null;
            return steps != null && steps.Length > 0 ? steps : null;
        }

        /// <summary>그림에 그려진 고리의 반경(m).</summary>
        internal static float RadiusOf(Sprite step) => step.rect.width * 0.5f / step.pixelsPerUnit - Margin;

        /// <summary>반경(m)에 가장 가까운 장.</summary>
        internal static Sprite Nearest(Sprite[] steps, float radius)
        {
            Sprite best = steps[0];
            for (int i = 1; i < steps.Length; i++)
                if (Mathf.Abs(RadiusOf(steps[i]) - radius) < Mathf.Abs(RadiusOf(best) - radius)) best = steps[i];
            return best;
        }
    }
}
