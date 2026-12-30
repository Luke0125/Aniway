using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(150)]
    public sealed class StageLabFlow : MonoBehaviour
    {
        public const int StageCount = 3;
        public const int RoomsPerStage = 4;
        private const float RoomSlideSeconds = 0.45f;   // 옆방으로 넘어갈 때 화면이 미끄러지는 시간
        private const float MaxRoomSlide = 30f;         // 이보다 멀리 옮기면(개발자 이동) 바로 바꾼다
        internal static readonly string[] StageNames = { "실험실", "늪", "사막" };

        [SerializeField] private StageLabRoom[] _rooms;
        [SerializeField] private Rigidbody2D _player;
        [SerializeField] private Camera _camera;
        [SerializeField, Min(1f)] private float _viewHalfHeight = 5.625f;
        [SerializeField, Min(0f)] private float _verticalCameraMargin = 3f;
        [SerializeField] private StageRunResult _result;
        [SerializeField] private Sprite _exitGuideArrow;
        [SerializeField] private Sprite _exitGuideFirefly;
        [Tooltip("0이면 판마다 새로 뽑습니다. Console에 적힌 '이번 판의 시드'를 넣으면 같은 판(적 구성, 보스의 공격 순서, 버프 후보)이 다시 나옵니다. 버그를 확인한 뒤에는 0으로 되돌려 주세요.")]
        [SerializeField, Min(0)] private int _fixedSeed;

        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private StageFarewellCutscene _farewellCutscene;
        private BossEntranceScene _bossEntrance;
        private int _cameraRoom = -1;
        private int _warningRoom = -1;   // 공격 예고를 이 방의 바닥 안에만 그린다
        private Vector2 _view, _slideFrom;
        private float _viewHeight, _slideFromHeight;
        private float _slideStartedAt = float.NegativeInfinity;
        private PlayerBuffs _buffs;
        private AchievementRun _achievements;
        private StageContamination _contamination;
        private StageExitGuide _exitGuide;
        internal StageContamination Contamination => _contamination;
        internal StageRunResult Result => _result;
        internal RoomWaves StageWaves => _rooms[(StageNumber - 1) * RoomsPerStage + 1].Waves;
        private readonly bool[] _buffDone = new bool[StageCount - 1];
        private int _roomIndex;
        private bool _swampTipShown;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private int _developerDestination;
#endif
        public int CurrentRoomIndex => _roomIndex;
        public int StageNumber => _roomIndex / RoomsPerStage + 1;
        public int RoomInStage => _roomIndex % RoomsPerStage;
        public StageLabRoom CurrentRoom => _rooms[_roomIndex];
        public bool IsChoosingBuff => _buffs != null && _buffs.IsChoosing;
        public bool IsRunComplete { get; private set; }
        internal bool IsShowingBoss => _bossEntrance != null;
        public string StageName => StageNames[StageNumber - 1];
        public BossRoom CurrentStageBoss => BossRoomAt(StageNumber).Boss;
        public bool? Outcome(int stage)
        {
            StageLabRoom room = BossRoomAt(stage);
            return room.IsBossHandled ? room.IsBossPurified : null;
        }

        private StageLabRoom BossRoomAt(int stage) => _rooms[stage * RoomsPerStage - 1];

        private void Awake()
        {
            RunSeed.Begin(_fixedSeed);
            Debug.Log($"[판] 이번 판의 시드 {RunSeed.Value} — StageLabFlow의 Fixed Seed에 넣으면 같은 판이 다시 나옵니다.", this);
            _party = _player.GetComponent<PlayerPartyController>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            _buffs = _player.GetComponent<PlayerBuffs>();
            if (_player.TryGetComponent(out PlayerSatiety satiety)) satiety.ConnectStage(this);
            _contamination = gameObject.AddComponent<StageContamination>();
            _contamination.Connect(_player);
            _achievements = _player.gameObject.AddComponent<AchievementRun>();
            _achievements.Connect(_rooms);
            if (_exitGuideArrow != null && _exitGuideFirefly != null)
                _exitGuide = new StageExitGuide(transform, _exitGuideArrow, _exitGuideFirefly);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gameObject.AddComponent<StageDeveloperPanel>().Connect(this, _rooms, _player);
#endif
        }

        private void OnEnable()
        {
            for (int stage = 1; stage <= StageCount; stage++)
            {
                BossRoomAt(stage).Exit.Approached += OnBossExitApproached;
                BossRoomAt(stage).Boss.OnBossStarted.AddListener(OnBossStarted);
            }
            _farewell.Completed += OnFarewellCompleted;
            _farewell.PlayPresentation = PlayFarewell;
        }

        private void OnDisable()
        {
            _exitGuide?.Hide();
            EndBossEntrance();
            _warningRoom = -1;
            AttackTelegraph.LimitToFloor(default);
            for (int stage = 1; stage <= StageCount; stage++)
            {
                BossRoomAt(stage).Exit.Approached -= OnBossExitApproached;
                BossRoomAt(stage).Boss.OnBossStarted.RemoveListener(OnBossStarted);
            }
            if (_farewell == null) return;
            _farewell.PlayPresentation = null;
            EndFarewell();
            _farewell.Completed -= OnFarewellCompleted;
        }

        // 보스가 나타난 방을 찾아 등장 장면을 시작합니다. 보스 방은 화면보다 넓어서 장면이 없으면 등장이 화면 밖에서 끝납니다.
        private void OnBossStarted()
        {
            if (_camera == null || !_camera.orthographic || !_party.IsReady || _party.IsGameOver) return;
            for (int stage = 1; stage <= StageCount; stage++)
            {
                StageLabRoom room = BossRoomAt(stage);
                BossBrain boss = room.Boss.Boss;
                if (boss == null || boss.Current != BossBrain.State.Intro) continue;
                EndBossEntrance();
                _bossEntrance = new BossEntranceScene(boss, stage, room.DisplayName, this, _player, HudCanvas());
                return;
            }
        }

        private void EndBossEntrance()
        {
            if (_bossEntrance == null) return;
            _bossEntrance.Dispose();
            _bossEntrance = null;
        }

        private static Canvas HudCanvas()
        {
            var hud = FindFirstObjectByType<StageHudCombat>();
            return hud != null ? hud.GetComponentInParent<Canvas>() : null;
        }

        private void OnBossExitApproached(StageLabExit exit, Rigidbody2D body)
        {
            int stage = StageNumber;
            StageLabRoom room = BossRoomAt(stage);
            if (body != _player || exit != room.Exit || !room.IsBossHandled || _farewell.IsSelecting || _farewell.IsPresenting || IsChoosingBuff ||
                _farewell.CompletedStage != stage - 1 || !_party.IsReady || _party.IsGameOver || IsRunComplete) return;

            if (stage == StageCount) TryFinishRun();
            else OpenStageRewards(stage);
        }

        private void TryFinishRun()
        {
            if (SceneFader.IsBusy || Time.timeScale <= 0f) return;

            IsRunComplete = true;
            int seeds = 0;
            for (int stage = 1; stage <= StageCount; stage++)
                if (Outcome(stage) == true) seeds++;
            _achievements.Finish(seeds, _result.ElapsedSeconds);
            _result.Open(seeds);
        }

        private void OpenStageRewards(int stage)
        {
            // 버프가 연결된 스테이지만 후보를 먼저 보여 줍니다.
            _farewell.TryPrepareStageRecovery(stage);
            if (!_buffDone[stage - 1] && _buffs != null && _buffs.TryOpenSelection(stage, () => OnBuffChosen(stage))) return;
            _farewell.TryOpenFarewellSelection(stage);
        }

        private void OnBuffChosen(int stage)
        {
            _buffDone[stage - 1] = true;
            _farewell.TryOpenFarewellSelection(stage);
        }

        private void OnFarewellCompleted(PlayerFarewellRecord record) => BossRoomAt(record.Stage).OpenExit();

        private bool PlayFarewell(PlayerFarewellRecord record)
        {
            StageLabRoom room = BossRoomAt(record.Stage);
            if (room.Exit == null || _camera == null || !_camera.orthographic) return false;

            int bossIndex = record.Stage * RoomsPerStage - 1;
            float right = CameraRightLimit(bossIndex);
            float left = room.Center.x - room.SizeWithWalls.x * .5f;
            float vertical = room.Center.y - room.transform.position.y + _verticalCameraMargin;
            var roomView = Rect.MinMaxRect(left, room.Center.y - vertical, right, room.Center.y + vertical);
            _farewellCutscene = new StageFarewellCutscene(record, _party, room, roomView, _player, _camera, HudCanvas());
            return true;
        }

        private void EndFarewell()
        {
            if (_farewellCutscene == null) return;
            _farewellCutscene.Dispose();
            _farewellCutscene = null;
            _farewell.FinishPresentation();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 개발자 이동으로 건너뛴 보스를 정화로 기록할지(정화 엔딩 시험용). 끄면 처치로 기록합니다.
        internal bool DeveloperSkipAsPurified { get; set; }

        internal bool CanTravelForDeveloper(int targetStage) =>
            targetStage > StageNumber && targetStage <= StageCount &&
            _developerDestination == 0 && !IsRunComplete && _party.IsReady && !_party.IsGameOver &&
            !_farewell.IsSelecting && !_farewell.IsPresenting && !IsChoosingBuff;

        internal void BeginDeveloperTravel(int targetStage)
        {
            if (CanTravelForDeveloper(targetStage)) _developerDestination = targetStage;
        }

        internal void MovePlayerForDeveloper(StageLabRoom room)
        {
            _player.GetComponent<PlayerMovement>().CancelCurrentMotion();
            _player.position = room.Arrival;
            _player.transform.position = room.Arrival;
            Physics2D.SyncTransforms();
        }

        private void ContinueDeveloperTravel()
        {
            if (_developerDestination == 0 || _farewell.IsSelecting || _farewell.IsPresenting || IsChoosingBuff) return;

            int stage = _farewell.CompletedStage + 1;
            if (stage >= _developerDestination)
            {
                MovePlayerForDeveloper(_rooms[(_developerDestination - 1) * RoomsPerStage]);
                _developerDestination = 0;
                return;
            }

            // 건너뛴 전투를 닫고 실제 보상과 작별 창을 순서대로 엽니다.
            int start = (stage - 1) * RoomsPerStage;
            for (int i = start; i < start + RoomsPerStage - 1; i++)
                if (_rooms[i].Waves != null) _rooms[i].Waves.SkipForDeveloper();   // 시작 방은 웨이브가 없다

            StageLabRoom bossRoom = BossRoomAt(stage);
            if (!bossRoom.IsBossHandled)
            {
                bossRoom.Boss.SkipForDeveloper();
                if (DeveloperSkipAsPurified) bossRoom.MarkBossPurified();   // 정화의 씨앗 +1
                else bossRoom.MarkBossHandled();
            }

            OpenStageRewards(stage);
        }
#endif

        private float CameraRightLimit(int roomIndex)
        {
            StageLabRoom room = _rooms[roomIndex];
            float right = room.Center.x + room.SizeWithWalls.x * 0.5f;
            if (room.Exit != null) right = Mathf.Min(right, room.Exit.CameraRightEdge);
            if (roomIndex + 1 < _rooms.Length)
                right = Mathf.Min(right, _rooms[roomIndex + 1].transform.position.x - 0.05f);
            return right;
        }

        private void RefreshContamination()
        {
            int killed = 0, purified = 0;
            for (int stage = 1; stage <= StageCount; stage++)
            {
                bool? outcome = Outcome(stage);
                if (outcome == true) purified++;
                else if (outcome == false) killed++;
            }
            _contamination.Refresh(CurrentRoom, StageNumber, _result?.ElapsedSeconds ?? 0f, killed, purified,
                IsRunComplete || _party.IsGameOver);
        }

        private void LateUpdate()
        {
            if (_farewellCutscene != null)
            {
                if (_farewell.IsPresenting && _farewellCutscene.Tick()) return;
                EndFarewell();
            }
            if (_bossEntrance != null && (_party.IsGameOver || !_bossEntrance.Tick())) EndBossEntrance();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ContinueDeveloperTravel();
#endif
            // 몸체가 화면에 그려지는 보간 위치에 맞춰 카메라와 방 표시를 갱신합니다.
            Vector2 position = _player.transform.position;
            _roomIndex = 0;
            for (int i = 1; i < _rooms.Length && position.x >= _rooms[i].transform.position.x - 0.5f; i++)
                _roomIndex = i;
            if (_roomIndex != _warningRoom)
            {
                _warningRoom = _roomIndex;
                AttackTelegraph.LimitToFloor(CurrentRoom.Floor);
            }

            if (!_swampTipShown && StageNumber == 2 && RoomInStage == 0 && _party.IsReady && !_party.IsGameOver)
                _swampTipShown = ControlsGuide.TryShowSwampTip(_player.GetComponent<PlayerInputReader>());

            RefreshContamination();
            bool showGuide = _party.IsReady && !_party.IsGameOver && !IsRunComplete && !IsChoosingBuff &&
                !_farewell.IsSelecting && !_farewell.IsPresenting;
            _exitGuide?.Refresh(CurrentRoom, _roomIndex, StageNumber, position, showGuide);

            // Switch only the camera after an open exit is crossed. Gameplay/HUD
            // room selection retains its original floor-based transition point.
            int cameraRoomIndex = _roomIndex;
            while (cameraRoomIndex + 1 < _rooms.Length && _rooms[cameraRoomIndex].Exit != null &&
                _rooms[cameraRoomIndex].Exit.IsOpen && position.x >= CameraRightLimit(cameraRoomIndex) - 0.3f)
                cameraRoomIndex++;
            StageLabRoom cameraRoom = _rooms[cameraRoomIndex];
            Vector2 center = cameraRoom.Center;
            Vector2 half = cameraRoom.SizeWithWalls * 0.5f;
            // Stop at the exit artwork instead of exposing its outgoing passage.
            float left = center.x - half.x, right = CameraRightLimit(cameraRoomIndex);
            const float neighborInset = 0.05f;
            if (cameraRoomIndex > 0)
            {
                StageLabRoom previous = _rooms[cameraRoomIndex - 1];
                float previousFloorRight = previous.Center.x * 2f - previous.transform.position.x;
                left = Mathf.Max(Mathf.Min(left, CameraRightLimit(cameraRoomIndex - 1) - 0.3f),
                    previousFloorRight + neighborInset);
            }
            // Clamp the complete viewport to the floor plus this fixed margin.
            // HUD bands must not extend the camera beyond the wall exterior.
            float verticalHalf = center.y - cameraRoom.transform.position.y + _verticalCameraMargin;
            float height = Mathf.Min(_viewHalfHeight, verticalHalf, (right - left) * 0.5f / _camera.aspect);
            Rect area = Rect.MinMaxRect(left, center.y - verticalHalf, right, center.y + verticalHalf);
            Vector2 view = ClampView(area, position, height, _camera.aspect);
            SlideToRoom(cameraRoomIndex, ref view, ref height);
            if (_bossEntrance != null) _bossEntrance.Frame(area, _camera.aspect, ref view, ref height);
            _camera.orthographicSize = height;
            _camera.transform.position = new Vector3(view.x, view.y, _camera.transform.position.z);
        }

        // 옆방으로 넘어가면 화면이 한 번에 바뀌지 않고, 앞 방을 비추던 자리에서 새 자리로 미끄러집니다.
        // 안내 창이 떠서 게임이 멈춰도 두 방 사이에 걸려 있지 않게 실제 시간으로 잽니다.
        // 설정의 '화면 흔들림'이 0%면 화면이 크게 움직이는 것도 싫다는 뜻으로 보고 바로 바꿉니다.
        private void SlideToRoom(int room, ref Vector2 view, ref float height)
        {
            if (room != _cameraRoom)
            {
                bool walked = _cameraRoom >= 0 && GameSettings.ShakeStrength > 0f &&
                    (view - _view).sqrMagnitude < MaxRoomSlide * MaxRoomSlide;
                _slideStartedAt = walked ? Time.unscaledTime : float.NegativeInfinity;
                _slideFrom = _view;
                _slideFromHeight = _viewHeight;
                _cameraRoom = room;
            }
            // 문을 대시로 지나도 몸이 화면 밖에 남지 않게 처음에 가장 빠르고, 끝에서 부드럽게 멈춥니다.
            float arrived = Mathf.Sin(Mathf.Clamp01((Time.unscaledTime - _slideStartedAt) / RoomSlideSeconds) * Mathf.PI * 0.5f);
            if (arrived < 1f)
            {
                view = Vector2.Lerp(_slideFrom, view, arrived);
                height = Mathf.Lerp(_slideFromHeight, height, arrived);
            }
            _view = view;
            _viewHeight = height;
        }

        // 화면이 area 밖을 비추지 않게 카메라 자리를 옮깁니다. height는 화면 높이의 절반입니다.
        internal static Vector2 ClampView(Rect area, Vector2 position, float height, float aspect)
        {
            float width = height * aspect;
            float low = area.yMin + height, high = area.yMax - height;
            return new Vector2(Mathf.Clamp(position.x, area.xMin + width, area.xMax - width),
                low <= high ? Mathf.Clamp(position.y, low, high) : (low + high) * 0.5f);
        }
    }
}
