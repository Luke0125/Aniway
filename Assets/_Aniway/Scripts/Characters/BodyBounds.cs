using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>동물 몸 그림의 크기. 새로 그린 동물은 꼬리와 앞발을 멀리 뻗을 수 있게 그림 칸(80×60)이 몸(48×48)보다 크다.
    /// 칸에서 몸을 뺀 여백을 스프라이트의 Border에 적어 두었고, 여기서 그 여백을 빼서 예전과 같은 몸 상자를 돌려준다.
    /// 머리 위 글자·상태 효과·정화 빛처럼 몸 크기를 재는 코드는 renderer.bounds 대신 이것을 쓴다. Border가 0인 그림은 그대로다.</summary>
    internal static class BodyBounds
    {
        // 서거나 걷는 동안 실제로 보이는 머리 꼭대기(피벗에서 위로 그림 픽셀, 48픽셀 = 1m). 몸 상자는 동물마다 같은 크기라
        // 키 작은 동물(오리너구리·거북이)은 상자 위끝이 머리보다 반 미터쯤 높다. 그림을 새로 그려 키가 바뀌면 이 숫자도 고친다.
        // 이름은 그림 파일 이름의 앞부분이다: Enemy_Platypus_Walk → Enemy_Platypus, Fox_Idle → Fox.
        static readonly Dictionary<string, float> HeadPixels = new Dictionary<string, float>
        {
            ["Fox"] = 44f, ["Cobra"] = 44f, ["Platypus"] = 24f, ["Rhino"] = 38f, ["Roadrunner"] = 45f, ["Turtle"] = 34f,
            ["Enemy_Fox"] = 21f, ["Enemy_Cobra"] = 23f, ["Enemy_Platypus"] = 5f,
            ["Enemy_Rhino"] = 16f, ["Enemy_Roadrunner"] = 20f, ["Enemy_Turtle"] = 12f,
            ["Elite_Fox"] = 21f, ["Elite_Cobra"] = 31f, ["Elite_Platypus"] = 10f,
            ["Elite_Rhino"] = 17f, ["Elite_Roadrunner"] = 21f, ["Elite_Turtle"] = 18f,
            ["DroneBody"] = 14f, ["DroneMove"] = 14f, ["DroneSpawn"] = 14f, ["DroneDestroy"] = 14f,
        };
        static readonly Dictionary<Sprite, float> _heads = new Dictionary<Sprite, float>();   // 그림마다 한 번만 이름을 읽는다

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetHeads() => _heads.Clear();

        /// <summary>피벗에서 실제 머리 꼭대기까지의 높이(크기를 바꾸기 전의 값). 표에 없는 그림(보스)은 몸 상자의 위끝이다.</summary>
        internal static float Head(Sprite sprite)
        {
            if (_heads.TryGetValue(sprite, out float height)) return height;
            string name = sprite.name;
            int end = name.IndexOf('_');
            if (name.StartsWith("Enemy_", System.StringComparison.Ordinal) || name.StartsWith("Elite_", System.StringComparison.Ordinal))
                end = name.IndexOf('_', end + 1);
            height = end > 0 && HeadPixels.TryGetValue(name.Substring(0, end), out float pixels)
                ? pixels / sprite.pixelsPerUnit : Local(sprite).max.y;
            _heads[sprite] = height;
            return height;
        }

        /// <summary>지금 화면에 그려진 머리 꼭대기의 높이(월드 y).</summary>
        internal static float HeadY(SpriteRenderer body) =>
            body.transform.TransformPoint(new Vector3(0f, Head(body.sprite), 0f)).y;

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
