using UnityEngine;

namespace AniWay
{
    /// <summary>씬 창 표시(기즈모): 길찾기 격자를 고르면 칸을 그린다(플레이 중).
    /// 빨강 = 막힌 칸, 파랑이 진할수록 플레이어에 가까운 칸, 흰 선 = 그 칸에서 다음에 갈 칸 쪽, 숫자 = 플레이어까지 걸음 수.
    /// NavGrid가 300줄을 넘지 않게 따로 뗐다(동작은 그대로).</summary>
    static class NavGridGizmos
    {
        public static void Draw(NavGrid grid, Vector2 size, bool showNumbers)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireCube(grid.transform.position, new Vector3(size.x, size.y, 0f));
            if (!grid.IsReady) return;

            int max = 1;                                                    // 가장 작은 몸의 지도를 보여 준다
            for (int y = 0; y < grid.Rows; y++)
                for (int x = 0; x < grid.Cols; x++) max = Mathf.Max(max, grid.StepsAt(x, y));
            Vector3 cell = new Vector3(grid.CellSize, grid.CellSize, 0f) * 0.92f;
            for (int y = 0; y < grid.Rows; y++)
            {
                for (int x = 0; x < grid.Cols; x++)
                {
                    Vector2 center = grid.CellCenter(x, y);
                    if (grid.IsBlocked(x, y))
                    {
                        Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.45f);
                        Gizmos.DrawCube(center, cell);
                        continue;
                    }
                    int steps = grid.StepsAt(x, y);
                    if (steps < 0) continue;
                    float near = 1f - (float)steps / max;
                    Gizmos.color = new Color(0.2f, 0.55f, 1f, 0.08f + 0.4f * near);
                    Gizmos.DrawCube(center, cell);
                    if (grid.TryGetStep(center, false, out Vector2 next))
                    {
                        Gizmos.color = Color.white;
                        Gizmos.DrawLine(center, Vector2.Lerp(center, next, 0.45f));
                    }
                    if (showNumbers) DrawNumber(center, steps);
                }
            }
        }

        // 글자는 에디터 기능(Handles)으로만 그릴 수 있어서, 게임 빌드에서는 아무것도 하지 않는다
        static void DrawNumber(Vector2 at, int number)
        {
#if UNITY_EDITOR
            UnityEditor.Handles.Label(at, number.ToString());
#endif
        }
    }
}
