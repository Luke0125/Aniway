using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>전투 방 하나의 장애물 배치를 판마다 다르게 고른다. 씬에 놓인 것이 배치 1이고, 나머지는 RoomLayout 프리팹이다.
    /// 판의 시드로 고른다 → 같은 시드의 판과 이어 가는 판에서는 같은 배치가 나온다. 무한 모드는 바퀴마다 다음 배치로 넘어간다.
    /// 길찾기·탄·돌진·오염 구역은 장애물의 콜라이더를 직접 읽는다. 그래서 시드가 정해진 뒤(StageLabFlow 150), 길찾기가 벽을 읽기(NavGrid.Start) 전에 놓는다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(StageLabRoom)), DefaultExecutionOrder(160)]
    public sealed class RoomLayouts : MonoBehaviour
    {
        /// <summary>켜져 있는 전투 방 전부. 기록이 어느 방의 일인지 찾는다.</summary>
        private static readonly List<RoomLayouts> All = new List<RoomLayouts>();

        [SerializeField] private NavGrid _grid;
        [Tooltip("이 방만의 번호. 이번 판의 시드(RunSeed)와 섞어 배치를 고른다. RoomWaves의 Seed와 겹치지 않게 둔다")]
        [SerializeField] private int _seed = 1001;
        [Tooltip("배치 1: 씬에 놓인 바닥 그림과 장애물. 다른 배치가 나오면 꺼진다")]
        [SerializeField] private GameObject[] _first = new GameObject[0];
        [Tooltip("배치 1의 생성 지점(SpawnPoints)")]
        [SerializeField] private Transform _firstSpawnPoints;
        [Tooltip("배치 2부터. 방 바닥의 왼쪽 아래 모서리가 원점인 프리팹")]
        [SerializeField] private RoomLayout[] _others = new RoomLayout[0];

        private readonly List<Collider2D> _obstacles = new List<Collider2D>();
        private readonly RoomFightRecord _record = new RoomFightRecord();
        private StageLabRoom _room;
        private RoomLayout _placed;   // 배치 1이면 null

        internal int Count => _others.Length + 1;
        /// <summary>지금 놓인 배치. 1부터 센다.</summary>
        internal int Number { get; private set; } = 1;
        private Transform SpawnPoints => _placed != null ? _placed.SpawnPoints : _firstSpawnPoints;
        private string Label => $"{_room.DisplayName} 배치 {Number}{(_placed != null ? $" '{_placed.Title}'" : "")}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void Awake()
        {
            _room = GetComponent<StageLabRoom>();
            FindObstacles();
            Place(Draw());
        }

        private void OnEnable()
        {
            All.Add(this);
            _room.Waves.OnRoomStarted.AddListener(_record.Begin);
            _room.Waves.OnRoomCleared.AddListener(WriteRecord);
        }

        private void OnDisable()
        {
            All.Remove(this);
            if (_room.Waves == null) return;
            _room.Waves.OnRoomStarted.RemoveListener(_record.Begin);
            _room.Waves.OnRoomCleared.RemoveListener(WriteRecord);
        }

        private void Start() => Report();

        // 첫 바퀴는 시드로 뽑고, 다음 바퀴부터는 하나씩 넘어간다 → 무한 모드에서 이어지는 두 바퀴의 배치가 같지 않다
        private int Draw() => (RunSeed.ForWholeRun(_seed).Next(Count) + EndlessRun.Round - 1) % Count + 1;

        private void Place(int number)
        {
            if (number == Number) return;
            Number = number;
            foreach (GameObject part in _first) part.SetActive(number == 1);
            if (_placed != null)
            {
                _placed.gameObject.SetActive(false);   // Destroy는 이 프레임이 끝나야 지우므로 콜라이더를 먼저 치운다
                Destroy(_placed.gameObject);
            }
            _placed = number > 1 ? Instantiate(_others[number - 2], transform) : null;
            FindObstacles();
            _room.Waves.UseSpawnPoints(SpawnPoints);
            if (_grid.IsReady) _grid.Rebuild();
        }

        private void FindObstacles()
        {
            _obstacles.Clear();
            if (_placed != null) _obstacles.AddRange(_placed.GetComponentsInChildren<Collider2D>());
            else foreach (GameObject part in _first) _obstacles.AddRange(part.GetComponentsInChildren<Collider2D>());
        }

        // 놓은 배치를 Console에 적는다. 에디터와 개발 빌드에서는 적이 걸릴 만한 곳도 찾아 경고로 적는다
        private void Report()
        {
            Debug.Log($"[방 배치] {Label} · 장애물 {_obstacles.Count}개 · 등장 자리 {SpawnPoints.childCount}곳", this);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            foreach (string problem in RoomLayoutCheck.Find(_room, _grid, _obstacles, SpawnPoints))
                Debug.LogWarning($"[방 배치] {Label}: {problem}", this);
#endif
        }

        private void WriteRecord() => Debug.Log($"[방 기록] {Label} — {_record.Summary()}", this);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>개발자 창: 정한 번호의 배치로 바꾼다. 0이면 이번 판의 시드대로. 싸우는 중이면 그대로 둔다.</summary>
        internal void PlaceForDeveloper(int number)
        {
            if (_room.IsFighting) return;
            Place(number == 0 ? Draw() : Mathf.Min(number, Count));
            Report();
        }
#endif

        /// <summary>적과 벽 사이에 생긴 일을 그 방의 기록에 더한다. reach = 이 거리(m) 안의 장애물에서 생긴 일로 친다.</summary>
        internal static void Note(EnemyMoveLog.Kind kind, Vector2 position, float reach)
        {
            RoomLayouts room = Find(position);
            if (room == null) return;
            Collider2D obstacle = room.Nearest(position, out float distance);
            room._record.Add(kind, obstacle != null && distance <= reach ? obstacle.name : null);
        }

        /// <summary>어느 방의 어느 배치에서, 어느 장애물 곁에서 생긴 일인지. 전투 방이 아니면 빈 글.</summary>
        internal static string Describe(Vector2 position)
        {
            RoomLayouts room = Find(position);
            if (room == null) return "";
            Collider2D obstacle = room.Nearest(position, out float distance);
            return obstacle == null ? $" · {room.Label}" : $" · {room.Label} · {obstacle.name}에서 {distance:0.0}m";
        }

        private static RoomLayouts Find(Vector2 position)
        {
            foreach (RoomLayouts room in All)
            {
                Vector2 offset = position - room._room.Center, half = room._room.SizeWithWalls * 0.5f;
                if (Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y) return room;
            }
            return null;
        }

        private Collider2D Nearest(Vector2 position, out float distance)
        {
            Collider2D nearest = null;
            distance = float.MaxValue;
            foreach (Collider2D obstacle in _obstacles)
            {
                float reach = Vector2.Distance(obstacle.ClosestPoint(position), position);
                if (reach >= distance) continue;
                distance = reach;
                nearest = obstacle;
            }
            return nearest;
        }
    }
}
