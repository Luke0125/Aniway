#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>배치 하나에 적이나 플레이어가 걸릴 만한 곳이 있는지 실제 콜라이더로 잰다. RoomLayouts가 배치를 놓을 때마다 부르고, 찾은 것은 Console에 경고로 나온다.</summary>
    internal static class RoomLayoutCheck
    {
        private const float SpotGap = 0.6f;     // 등장 자리와 장애물 사이. 가장 큰 몸(코뿔소·거북이) 상자의 모서리가 발밑 기준점에서 0.6m다
        private const float Touching = 0.12f;   // 이만큼 붙어 있으면 이어진 벽으로 친다
        private const float WalkGap = 2f;       // 이보다 좁은 틈은 지도의 칸(1m)과 어긋나면 길이 안 생겨, 밀려 들어간 적이 갇힌다
        private const float LandingGap = 1.6f;  // 웅덩이 둘레에 비워 둘 땅. 몸이 가장 긴 동물(대각선 1.27m)이 물가에서 0.2m 들어가 내려도 남는 너비

        /// <summary>고칠 곳을 한 줄씩. 없으면 빈 목록. 길찾기 격자가 벽을 읽은 뒤에 부른다.</summary>
        internal static List<string> Find(StageLabRoom room, NavGrid grid, List<Collider2D> obstacles, Transform spots)
        {
            var problems = new List<string>();
            CheckSpots(room, grid, obstacles, spots, problems);
            CheckGaps(room, grid, obstacles, problems);
            var exit = new Vector2(room.Floor.xMax - 0.5f, room.Exit.transform.position.y);
            if (!grid.IsConnected(room.Arrival, room.Arrival)) problems.Add("들어오는 자리가 장애물에 막혀 있다");
            else if (!grid.IsConnected(room.Arrival, exit)) problems.Add("들어오는 자리에서 나가는 문까지 가는 길이 없다");
            return problems;
        }

        private static void CheckSpots(StageLabRoom room, NavGrid grid, List<Collider2D> obstacles, Transform spots, List<string> problems)
        {
            if (spots.childCount < room.Waves.LargestWave)
                problems.Add($"등장 자리가 {spots.childCount}곳뿐이다(가장 큰 웨이브 {room.Waves.LargestWave}마리)");
            foreach (Transform spot in spots)
            {
                Vector2 at = spot.position;
                if (!grid.IsConnected(room.Arrival, at)) problems.Add($"{spot.name} {Local(room, at)}에서 들어오는 자리까지 가는 길이 없다");
                foreach (Collider2D obstacle in obstacles)
                {
                    float gap = Vector2.Distance(obstacle.ClosestPoint(at), at);
                    if (gap < SpotGap) problems.Add($"{spot.name} {Local(room, at)}이 {obstacle.name}에서 {gap:0.00}m라 적이 장애물에 걸친 채 나온다({SpotGap}m 이상)");
                }
            }
        }

        // 장애물끼리, 장애물과 벽 사이의 어중간한 틈 가운데 길이 없는 곳. 붙이거나 넉넉히 띄워야 한다
        private static void CheckGaps(StageLabRoom room, NavGrid grid, List<Collider2D> obstacles, List<string> problems)
        {
            var others = new List<Collider2D>();
            var walls = new ContactFilter2D { useTriggers = false };
            walls.SetLayerMask(LayerMask.GetMask("Wall", "Water"));
            Physics2D.OverlapBox(room.Center, room.SizeWithWalls, 0f, walls, others);
            for (int i = 0; i < obstacles.Count; i++)
            {
                foreach (Collider2D other in others)
                {
                    int j = obstacles.IndexOf(other);
                    if (j >= 0 && j <= i) continue;   // 장애물끼리는 한 번만 잰다
                    ColliderDistance2D between = obstacles[i].Distance(other);
                    if (between.isValid && between.distance < LandingGap && (IsPool(obstacles[i]) || IsPool(other)))
                    {
                        problems.Add($"{obstacles[i].name}와 {(j >= 0 ? other.name : "벽")} 사이 {Local(room, between.pointA)}이 {between.distance:0.00}m뿐이라 대시로 물을 건너와 내릴 땅이 모자란다 — {LandingGap}m 이상 띄운다");
                        continue;
                    }
                    if (!between.isValid || between.distance <= Touching || between.distance >= WalkGap) continue;
                    // 가장 가까운 두 점은 장애물의 끝일 때가 많다 → 틈을 따라 앞뒤를 다 보고, 둘 다 길이면 좁아도 지나다닐 수 있는 틈이다
                    Vector2 middle = (between.pointA + between.pointB) * 0.5f;
                    Vector2 along = Vector2.Perpendicular(between.pointB - between.pointA).normalized * 0.1f;
                    if (grid.IsConnected(room.Arrival, middle + along) && grid.IsConnected(room.Arrival, middle - along)) continue;
                    problems.Add($"{obstacles[i].name}와 {(j >= 0 ? other.name : "벽")} 사이 {Local(room, middle)}이 {between.distance:0.00}m뿐이고 길이 없다 — 붙이거나 {WalkGap}m 이상 띄운다");
                }
            }
        }

        private static bool IsPool(Collider2D solid) => (SwampTerrain.Mask & (1 << solid.gameObject.layer)) != 0;

        private static string Local(StageLabRoom room, Vector2 at)
        {
            Vector2 local = at - room.Floor.min;
            return $"({local.x:0.0}, {local.y:0.0})";
        }
    }
}
#endif
