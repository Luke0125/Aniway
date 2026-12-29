using UnityEngine;

namespace AniWay
{
    /// <summary>동물 몸 그림의 크기. 새로 그린 동물은 꼬리와 앞발을 멀리 뻗을 수 있게 그림 칸(80×60)이 몸(48×48)보다 크다.
    /// 칸에서 몸을 뺀 여백을 스프라이트의 Border에 적어 두었고, 여기서 그 여백을 빼서 예전과 같은 몸 상자를 돌려준다.
    /// 머리 위 글자·상태 효과·정화 빛처럼 몸 크기를 재는 코드는 renderer.bounds 대신 이것을 쓴다. Border가 0인 그림은 그대로다.</summary>
    internal static class BodyBounds
    {
        /// <summary>지금 화면에 그려진 몸 상자(월드 좌표).</summary>
        internal static Bounds Of(SpriteRenderer body)
        {
            Sprite sprite = body.sprite;
            if (sprite == null || sprite.border == Vector4.zero) return body.bounds;

            Bounds local = Local(sprite);
            Vector3 center = local.center;
            if (body.flipX) center.x = -center.x;
            if (body.flipY) center.y = -center.y;
            Transform art = body.transform;
            Vector3 right = art.TransformVector(new Vector3(local.extents.x, 0f, 0f));
            Vector3 up = art.TransformVector(new Vector3(0f, local.extents.y, 0f));
            return new Bounds(art.TransformPoint(center), new Vector3(
                2f * (Mathf.Abs(right.x) + Mathf.Abs(up.x)), 2f * (Mathf.Abs(right.y) + Mathf.Abs(up.y)), body.bounds.size.z));
        }

        /// <summary>피벗에서 잰 몸 상자. 크기나 방향을 바꾸기 전의 값이다.</summary>
        internal static Bounds Local(Sprite sprite)
        {
            Bounds cell = sprite.bounds;
            Vector4 margin = sprite.border / sprite.pixelsPerUnit;   // x 왼쪽, y 아래, z 오른쪽, w 위
            var body = new Bounds();
            body.SetMinMax(cell.min + new Vector3(margin.x, margin.y), cell.max - new Vector3(margin.z, margin.w));
            return body;
        }
    }
}
