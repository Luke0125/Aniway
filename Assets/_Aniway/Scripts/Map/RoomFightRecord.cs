using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AniWay
{
    /// <summary>방 하나에서 싸우는 동안 적과 벽 사이에 생긴 일을 장애물마다 센다. 방을 비우면 RoomLayouts가 Console에 한 줄로 적는다.
    /// 적이 자주 걸리는 장애물이나 탄을 너무 많이 막는 장애물을 찾아 배치를 고칠 때 본다.</summary>
    internal sealed class RoomFightRecord
    {
        private static readonly string[] Names = { "끼임", "끼임 구조", "막힌 탄", "벽에 박힌 돌진" };   // EnemyMoveLog.Kind 순서

        private readonly Dictionary<string, int>[] _counts = new Dictionary<string, int>[Names.Length];
        private float _startedAt;

        internal RoomFightRecord()
        {
            for (int i = 0; i < _counts.Length; i++) _counts[i] = new Dictionary<string, int>();
        }

        internal void Begin()
        {
            _startedAt = Time.time;
            foreach (var counts in _counts) counts.Clear();
        }

        /// <param name="obstacle">장애물의 이름. null이면 방의 벽</param>
        internal void Add(EnemyMoveLog.Kind kind, string obstacle)
        {
            var counts = _counts[(int)kind];
            string key = obstacle ?? "방의 벽";
            counts.TryGetValue(key, out int count);
            counts[key] = count + 1;
        }

        /// <summary>'41초 · 끼임 0 · 끼임 구조 0 · 막힌 탄 9 (Console_A 6, 방의 벽 3) · 벽에 박힌 돌진 1 (Desk_1 1)'. 많이 생긴 곳부터 적는다.</summary>
        internal string Summary()
        {
            var text = new StringBuilder($"{Time.time - _startedAt:0}초");
            for (int i = 0; i < _counts.Length; i++)
            {
                int total = 0;
                var parts = new List<string>();
                var pairs = new List<KeyValuePair<string, int>>(_counts[i]);
                pairs.Sort((a, b) => b.Value.CompareTo(a.Value));   // 많이 생긴 곳부터
                foreach (var pair in pairs)
                {
                    total += pair.Value;
                    parts.Add($"{pair.Key} {pair.Value}");
                }
                text.Append($" · {Names[i]} {total}");
                if (total > 0) text.Append($" ({string.Join(", ", parts)})");
            }
            return text.ToString();
        }
    }
}
