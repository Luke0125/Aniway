using UnityEngine;

namespace AniWay
{
    public sealed class StageLabRoom : MonoBehaviour
    {
        [SerializeField] private string _displayName;
        [SerializeField] private Vector2 _floorSize;
        [SerializeField] private Vector2 _wallPadding = Vector2.one;
        [SerializeField] private Transform _arrival;
        [SerializeField] private StageLabExit _exit;
        [SerializeField] private StageLabExit _entrance;
        [SerializeField] private RoomWaves _waves;
        [SerializeField] private BossRoom _boss;

        public string DisplayName => Words.Of(_displayName);
        public Vector2 Center => (Vector2)transform.position + _floorSize * 0.5f;
        public Vector2 SizeWithWalls => _floorSize + _wallPadding * 2f;
        public Rect Floor => new Rect(transform.position, _floorSize);
        public Vector2 Arrival => _arrival.position;
        public StageLabExit Exit => _exit;
        public RoomWaves Waves => _waves;
        public BossRoom Boss => _boss;

        internal bool OverlapsDoor(Rect area) => (_exit != null && _exit.Overlaps(area)) ||
            (_entrance != null && _entrance.Overlaps(area));

        public bool IsBossHandled { get; private set; }
        public bool IsBossPurified { get; private set; }
        /// <summary>이 방의 싸움이 시작돼 아직 끝나지 않았는지.</summary>
        internal bool IsFighting => _waves != null ? _waves.IsStarted && !_waves.IsCleared : _boss != null && _boss.IsEntered && !IsBossHandled;
        /// <summary>남은 싸움이 없는 방인지: 시작 방, 비운 전투 방, 보스를 넘은 방.</summary>
        internal bool IsPassed => _waves != null ? _waves.IsCleared : _boss == null || IsBossHandled;

        /// <summary>들어오는 문을 다시 잇는다. 앞 스테이지의 맵이 바뀌면 그 보스 방의 문으로 들어온다(StageMapRooms).</summary>
        internal void ConnectEntrance(StageLabExit entrance) => _entrance = entrance;

        public void LockDoors()
        {
            CloseEntrance();
            if (_exit != null) _exit.SetOpen(false);
        }

        public void MarkCombatCleared()
        {
            CloseEntrance();
            OpenExit();
        }

        public void MarkBossHandled()
        {
            IsBossHandled = true;
            CloseEntrance();
            // 오른쪽 문을 열어 보상 위치를 알리고, 통과는 작별 확정에서 허용합니다.
            if (_exit != null) _exit.ShowOpenMarker();
        }

        public void MarkBossPurified()
        {
            IsBossPurified = true;
            MarkBossHandled();
        }

        /// <summary>이어 가는 판: 이미 지나온 방으로 둔다. 싸움도 알림도 없이 문만 그때의 모습으로 맞춘다. 앞 방부터 차례로 부른다.</summary>
        internal void ContinuePassed(bool bossPurified, bool stageFinished)
        {
            if (_waves != null)
            {
                _waves.ContinueCleared();
                MarkCombatCleared();
            }
            if (_boss == null) return;
            _boss.ContinueHandled();
            if (bossPurified) MarkBossPurified();
            else MarkBossHandled();
            if (stageFinished) OpenExit();
        }

        public void OpenExit()
        {
            if (_exit != null) _exit.SetOpen(true);
        }

        private void CloseEntrance()
        {
            if (_entrance != null) _entrance.SetOpen(false);
        }
    }
}
