using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>늪의 물 위에서 끝나게 된 이동을 어느 물가에 내릴지 찾는다.
    /// 몸 상자를 이동 방향으로 조금씩 옮겨 보며 물에 닿는지 잰다. 몸을 실제로 옮기는 것은 PlayerMovement가 한다.</summary>
    internal sealed class SwampShore
    {
        private const float Clearance = 0.02f;        // 물가에서 이만큼 띄워 선다
        private const float LandingRoom = 0.2f;       // 대시로 건너면 물가에 붙지 않고 이만큼 들어가 내린다(바로 더 큰 동물로 바꿔도 물에 덜 걸린다)
        private const float ContactProbe = 0.1f;      // 물가에 붙어 선 몸이 물에 조금 겹쳤을 때, 바로 뒤의 땅을 찾는 거리
        private const float ProbeStep = 0.05f;
        private const float Precision = 0.001f;
        private const float WidestWater = 40f;        // 방 하나보다 넓다. 이 안에 건너편이 없으면 이쪽 물가에서 멈춘다
        private const float StraightExtra = 1f;       // 이만큼까지는 더 가더라도 누른 방향 그대로 건넌다
        private const float GrazeStepDegrees = 2f;    // 물가를 스치는 대시를 틀어 보는 각도: 2, 4, … 10도
        private const int GrazeSteps = 5;
        private const float BodyMargin = 0.02f;       // 벽에 붙어 서 있어도 앞이 트였으면 지나가도록, 몸보다 이만큼 작은 상자로 벽을 본다

        private readonly Rigidbody2D _body;
        private readonly Collider2D _collider;
        private readonly ContactFilter2D _water;
        private readonly ContactFilter2D _walls;
        private readonly List<Collider2D> _overlaps = new();
        private readonly List<RaycastHit2D> _hits = new();

        internal SwampShore(Rigidbody2D body, Collider2D collider)
        {
            _body = body;
            _collider = collider;
            _water.SetLayerMask(SwampTerrain.Mask);
            _water.useTriggers = false;
            _walls.SetLayerMask(LayerMask.GetMask("Wall"));
            _walls.useTriggers = false;
        }

        /// <summary>몸을 이 자리에 두면 물에 닿는가.</summary>
        internal bool Overlaps(Vector2 position) => _collider.Overlap(position, _body.rotation, _water, _overlaps) > 0;

        /// <summary>실제로 갈 거리. 물 위에서 끝나지 않으면 requested 그대로다.</summary>
        /// <param name="direction">갈 방향. 물가를 스치는 대시는 10도 안에서 틀어진다</param>
        /// <param name="dryStart">도중에 끊겼을 때 돌아갈 출발점의 땅</param>
        /// <param name="overWater">물 위를 지나가는가</param>
        internal float Resolve(SwampCrossing crossing, ref Vector2 direction, float requested, out Vector2 dryStart, out bool overWater)
        {
            Vector2 start = _body.position;
            dryStart = start;
            float nearLimit = 0f;
            // 걸어서 물가에 붙으면 물리 판정상 몸체가 물에 조금 겹칠 수 있습니다.
            // 이때만 출발점 바로 뒤의 땅을 찾아 중간점 계산과 이동 취소에 씁니다.
            if (Overlaps(start) && TryFindDry(start, direction, 0f, -ContactProbe, out float behind))
            {
                nearLimit = behind;
                dryStart = start + direction * behind;
            }

            if (!Overlaps(start + direction * requested))
            {
                overWater = Meets(_water, start, direction, requested);
                return requested;
            }

            overWater = false;
            bool hasNearShore = TryFindDry(start, direction, requested, nearLimit, out float nearShore);
            if (crossing == SwampCrossing.FarShore)
            {
                bool crosses = TryFindLanding(start, direction, requested, requested + WidestWater, LandingRoom, out float far);
                if ((!crosses || far > requested + StraightExtra) && TryTurnAlongShore(start, ref direction, requested))
                {
                    overWater = Meets(_water, start, direction, requested);
                    return requested;
                }
                if (crosses)
                {
                    overWater = true;
                    return far;
                }
            }
            // 이쪽 물가부터 목표점까지 들어간 거리만큼 더 가서 반대 물가가 나오면 목표점은 웅덩이 중간 이상입니다.
            else if (hasNearShore && TryFindLanding(start, direction, requested,
                         requested + (requested - nearShore) + Precision, Clearance, out float landing))
            {
                overWater = true;
                return landing;
            }

            if (!hasNearShore) return 0f;
            float stop = Mathf.Max(0f, nearShore - Clearance);
            return Overlaps(start + direction * stop) ? Mathf.Max(0f, nearShore) : stop;
        }

        // 물 위의 한 점에서 앞으로 가며 내릴 땅을 찾습니다. 물가의 좁은 틈에 걸려 내리자마자 다시 물이면 그 뒤를 더 찾습니다.
        private bool TryFindLanding(Vector2 start, Vector2 direction, float wetDistance, float limit, float room, out float landing)
        {
            while (wetDistance < limit && TryFindDry(start, direction, wetDistance, limit, out float shore))
            {
                landing = shore + room;
                if (!Overlaps(start + direction * landing)) return !Meets(_walls, start, direction, landing);
                wetDistance = landing;
            }
            landing = 0f;
            return false;
        }

        // 물가를 따라 나란히 쓴 대시는 끝이 물에 살짝 걸쳐도 건너려는 것이 아닙니다. 그대로 두면 긴 물가를 따라 몇 배나 끌려갑니다.
        // 방향을 조금만 틀어 원래 거리에서 땅에 닿으면 그쪽으로 갑니다.
        private bool TryTurnAlongShore(Vector2 start, ref Vector2 direction, float requested)
        {
            for (int i = 1; i <= GrazeSteps; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float radians = side * i * GrazeStepDegrees * Mathf.Deg2Rad;
                    float cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
                    var turned = new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
                    if (Overlaps(start + turned * requested) || Meets(_walls, start, turned, requested)) continue;
                    direction = turned;
                    return true;
                }
            }
            return false;
        }

        private bool TryFindDry(Vector2 start, Vector2 direction, float wetDistance, float limit, out float dryDistance)
        {
            int probes = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(limit - wetDistance) / ProbeStep));
            float lastWet = wetDistance;
            for (int i = 1; i <= probes; i++)
            {
                float probe = Mathf.Lerp(wetDistance, limit, i / (float)probes);
                if (Overlaps(start + direction * probe))
                {
                    lastWet = probe;
                    continue;
                }

                // 마지막으로 물에 겹친 지점과 땅 사이를 좁혀 몸체가 들어갈 물가를 찾습니다.
                dryDistance = probe;
                while (Mathf.Abs(dryDistance - lastWet) > Precision)
                {
                    float middle = (dryDistance + lastWet) * 0.5f;
                    if (Overlaps(start + direction * middle)) lastWet = middle;
                    else dryDistance = middle;
                }
                return true;
            }
            dryDistance = 0f;
            return false;
        }

        // 몸이 이 방향으로 distance만큼 가는 길에 물이나 벽이 있는가
        private bool Meets(ContactFilter2D layers, Vector2 start, Vector2 direction, float distance)
        {
            Vector2 center = start + (Vector2)_collider.transform.TransformVector(_collider.offset);
            Vector2 size = (Vector2)_collider.bounds.size - Vector2.one * (BodyMargin * 2f);
            return Physics2D.BoxCast(center, size, 0f, direction, layers, _hits, distance) > 0;
        }
    }
}
