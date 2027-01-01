using UnityEngine;

namespace AniWay
{
    /// <summary>굵은 길 확인: 원을 from에서 to까지 밀어 봐서 벽에 안 걸리는지 본다.
    /// 가는 선은 모서리를 스쳐도 통과하지만, 굵기가 있는 탄과 몸은 거기서 걸린다.</summary>
    public static class WallCheck
    {
        /// <summary>radius + margin 굵기로 확인한다. 출발부터 겹치면(벽 옆에 서 있으면) 여유를 빼고 radius로만 다시 본다 —
        /// 벽을 따라가거나 벽에서 멀어지는 길까지 막힌 것으로 치지 않으려고.</summary>
        public static bool IsClear(Vector2 from, Vector2 to, float radius, float margin, LayerMask walls)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.0001f) return true;
            Vector2 dir = delta / length;
            RaycastHit2D hit = Physics2D.CircleCast(from, radius + margin, dir, length, walls);
            if (hit.collider == null) return true;
            if (hit.distance > 0f) return false;
            return Physics2D.CircleCast(from, radius, dir, length, walls).collider == null;
        }

        // 몸이 벽에 붙었을 때 쓰는 가는 원: 몸 반지름의 이만큼. 가장 납작한 몸 상자(오리너구리)보다도 가늘어 벽에 겹치지 않는다
        const float HugWidth = 0.3f;

        /// <summary>몸 확인: IsClear와 같지만, 출발부터 벽에 겹치면 몸 가운데의 가는 원으로 다시 본다.
        /// 적의 몸 상자는 원보다 좁거나 납작해서, 벽에 붙으면 원은 벽 안으로 들어간다. 원으로만 보면 어느 쪽으로도 못 가는 것이 된다.
        /// 가는 원이 지나가면 가도 된다 — 모서리에 살짝 스치는 것은 마찰 없는 몸이 미끄러져 넘는다.</summary>
        public static bool IsClearForBody(Vector2 from, Vector2 to, float radius, float margin, LayerMask walls)
        {
            if (IsClear(from, to, radius, margin, walls)) return true;
            return IsHugging(from, radius, walls) && IsThinClear(from, to, radius, walls);
        }

        /// <summary>몸 가운데의 가는 원이 지나가는지만 본다.</summary>
        public static bool IsThinClear(Vector2 from, Vector2 to, float radius, LayerMask walls) =>
            IsClear(from, to, radius * HugWidth, 0f, walls);

        // 이 자리에서 이미 몸 크기의 원이 벽에 겹쳐 있나
        static bool IsHugging(Vector2 at, float radius, LayerMask walls) =>
            Physics2D.OverlapCircle(at, radius, walls) != null;

        /// <summary>탄과 보스의 눈: IsClear와 같지만, 벽보다 targets 층의 몸에 먼저 닿으면 통과다.
        /// 플레이어 자리(to)는 발끝이라 벽에 붙으면 끝점 둘레가 벽에 걸리지만, 실제 탄과 보스의 몸은 그 전에 플레이어 몸에 닿는다.</summary>
        public static bool ReachesBody(Vector2 from, Vector2 to, float radius, float margin, LayerMask walls, LayerMask targets)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.0001f) return true;
            Vector2 dir = delta / length;
            int mask = walls.value | targets.value;
            RaycastHit2D hit = Physics2D.CircleCast(from, radius + margin, dir, length, mask);
            if (hit.collider == null || IsOn(hit.collider, targets)) return true;
            if (hit.distance > 0f) return false;
            hit = Physics2D.CircleCast(from, radius, dir, length, mask);
            return hit.collider == null || IsOn(hit.collider, targets);
        }

        // 이 콜라이더가 layers 안의 층에 있나
        static bool IsOn(Collider2D collider, LayerMask layers) => (layers.value & (1 << collider.gameObject.layer)) != 0;
    }
}
