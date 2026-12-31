using System.Collections.Generic;

namespace AniWay
{
    /// <summary>거리 지도의 칸을 '상하좌우로 이어진 것끼리' 묶는다. 물가와 장애물 사이에는 다른 칸과 이어지지 않은 외딴 칸이 생긴다.
    /// 플레이어 곁의 외딴 칸이 지도의 출발점이 되면 나머지 칸에 숫자가 하나도 안 적혀 모든 적이 길을 잃는다 → 그런 칸을 가려낸다.</summary>
    sealed class NavRegions
    {
        const int PocketShare = 4;   // 가장 큰 구역의 1/4보다 작으면 외딴 구역으로 친다

        readonly int[] _region;                            // 칸마다 구역 번호. 막힌 칸은 −1
        readonly List<int> _sizes = new List<int>();       // 구역마다 칸 수
        int _largest;

        /// <summary>open = 칸마다 몸이 들어가는 칸인가.</summary>
        public NavRegions(bool[] open, int cols)
        {
            _region = new int[open.Length];
            for (int i = 0; i < open.Length; i++) _region[i] = -1;
            var queue = new Queue<int>();
            for (int i = 0; i < open.Length; i++)
            {
                if (!open[i] || _region[i] >= 0) continue;
                int id = _sizes.Count, size = 0;
                _region[i] = id;
                queue.Enqueue(i);
                while (queue.Count > 0)
                {
                    int cur = queue.Dequeue();
                    size++;
                    int x = cur % cols;
                    if (x > 0) Join(open, cur - 1, id, queue);
                    if (x < cols - 1) Join(open, cur + 1, id, queue);
                    Join(open, cur - cols, id, queue);
                    Join(open, cur + cols, id, queue);
                }
                _sizes.Add(size);
                if (size > _largest) _largest = size;
            }
        }

        void Join(bool[] open, int i, int id, Queue<int> queue)
        {
            if (i < 0 || i >= open.Length || !open[i] || _region[i] >= 0) return;
            _region[i] = id;
            queue.Enqueue(i);
        }

        /// <summary>외딴 칸인가: 몸은 들어가지만 방의 넓은 쪽과 이어지지 않은 칸.</summary>
        public bool IsPocket(int cell) => _region[cell] >= 0 && _sizes[_region[cell]] * PocketShare < _largest;

        /// <summary>두 칸이 같은 구역인가. 막힌 칸은 어디와도 이어지지 않는다.</summary>
        public bool AreJoined(int a, int b) => _region[a] >= 0 && _region[a] == _region[b];
    }
}
