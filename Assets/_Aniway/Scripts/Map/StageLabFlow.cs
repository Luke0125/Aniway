using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace AniWay
{
    [DefaultExecutionOrder(150)]
    public sealed class StageLabFlow : MonoBehaviour
    {
        public const int StageCount = 3;
        public const int RoomsPerStage = 4;
        private const float RoomRewardDelay = 0.8f;     // 방을 비운 뒤 보상 창까지(무한 모드). 마지막 적이 사라지고 문이 열리는 것을 봅니다
        private const float RoomSlideSeconds = 0.45f;   // 옆방으로 넘어갈 때 화면이 미끄러지는 시간
        private const float MaxRoomSlide = 30f;         // 이보다 멀리 옮기면(개발자 이동) 바로 바꾼다

        [SerializeField] private StageLabRoom[] _rooms;
        [SerializeField] private Rigidbody2D _player;
        [SerializeField] private Camera _camera;
        [SerializeField, Min(1f)] private float _viewHalfHeight = 5.625f;
        [SerializeField, Min(0f)] private float _verticalCameraMargin = 3f;
        [SerializeField] private StageRunResult _result;
        [SerializeField] private Sprite _exitGuideArrow;
        [SerializeField] private Sprite _exitGuideFirefly;
        [Tooltip("0이면 판마다 새로 뽑습니다. Console에 적힌 '이번 판의 시드'를 넣으면 같은 판(맵, 방 배치, 적 구성, 보스의 공격 순서, 버프 후보)이 다시 나옵니다. 무한 모드의 다음 바퀴도 이 시드에서 이어집니다. 버그를 확인한 뒤에는 0으로 되돌려 주세요.")]
        [SerializeField, Min(0)] private int _fixedSeed;

        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private StageFarewellCutscene _farewellCutscene;
        private StageEndingCutscene _ending;
        private System.Action<bool> _showResult;
        private StageReunion _reunion;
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
        private readonly bool[] _buffDone = new bool[StageCount];
        private int _recoveredStage;    // 작별 없이 파티를 회복시킨 스테이지
        private int _finishedStage;     // 보스 방의 보상(버프와 작별)까지 마친 스테이지
        private int _strengthStage;     // 적의 세기를 맞춘 스테이지
        private int _firstSeed;
        private float _roundStartedAt;  // 이번 바퀴가 시작된 플레이 시간
        private readonly List<(RoomWaves Waves, UnityAction Cleared)> _battleRooms = new List<(RoomWaves, UnityAction)>();
        private int _rewardRoom = -1;   // 비웠지만 아직 보상을 고르지 않은 방
        private float _rewardAt;
        private int _roomIndex;
        private bool _swampTipShown;
        private RunSnapshot _carried;   // 이어 가는 판. Start가 마저 맞추면 놓습니다
        private bool _saveDue;          // 저장할 일이 생겼습니다. 싸움과 창이 끝나는 대로 저장합니다
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private int _developerDestination;
        private bool _previewsEnding;
#endif
        public int CurrentRoomIndex => _roomIndex;
        public int StageNumber => _roomIndex / RoomsPerStage + 1;
        public int RoomInStage => _roomIndex % RoomsPerStage;
        public StageLabRoom CurrentRoom => _rooms[_roomIndex];
        public bool IsChoosingBuff => _buffs != null && _buffs.IsChoosing;
        public bool IsRunComplete { get; private set; }
        /// <summary>새로 시작한 판이 아니라 이어 가는 판인지: 저장한 판이거나 무한 모드의 다음 바퀴.</summary>
        internal bool IsContinued { get; private set; }
        /// <summary>싸움이 끝나 판을 저장한 순간(화면 표시용).</summary>
        internal event System.Action Saved;
        /// <summary>지금 싸우고 있는지. 싸우는 동안에는 판을 저장하지 않는다.</summary>
        internal bool IsFighting => System.Array.Exists(_rooms, room => room.IsFighting);
        internal bool CanSave => RoomToSave() >= 0;
        /// <summary>이번 판의 첫 시드. 무한 모드의 다음 바퀴는 여기에 하나씩 더한 시드를 쓴다 → 이 숫자만 알면 모든 바퀴가 다시 나온다.</summary>
        internal int FirstSeed => _firstSeed;
        /// <summary>이번 판에 비운 방의 수: 비운 전투 방과 넘은 보스. 무한 모드의 기록이다.</summary>
        internal int ClearedRooms { get; private set; }
        internal bool DeveloperUsed => _achievements != null && _achievements.DeveloperUsed;
        internal bool IsShowingBoss => _bossEntrance != null;
        /// <summary>결말 장면에서 빛이 친구에게 닿는 순간과 집이 깨어나는 순간(소리용).</summary>
        internal event System.Action<StageEndingCutscene.Moment> EndingReached;
        /// <summary>무한 모드: 돌아온 동물의 빛이 플레이어에게 닿아 합류한 순간(소리용).</summary>
        internal event System.Action CompanionJoined;
        public string StageName => StageRoute.NameOf(StageNumber);
        /// <summary>지금 지나는 맵.</summary>
        internal StageMap Map => StageRoute.Of(StageNumber);
        /// <summary>어디까지 왔는지: '2스테이지 늪'. 무한 모드에서는 '3바퀴  ·  늪'.</summary>
        internal string StagePlace => RunSetup.IsEndless
            ? $"{Words.Of("{0}바퀴", EndlessRun.Round)}  ·  {StageName}"
            : Words.Of("{0}스테이지 {1}", StageNumber, StageName);
        public BossRoom CurrentStageBoss => BossRoomAt(StageNumber).Boss;
        public bool? Outcome(int stage)
        {
            StageLabRoom room = BossRoomAt(stage);
            return room.IsBossHandled ? room.IsBossPurified : null;
        }

        private StageLabRoom BossRoomAt(int stage) => _rooms[stage * RoomsPerStage - 1];

        private void Awake()
        {
            _carried = RunSnapshot.Take();   // 이어 가는 판이면 넘겨받은 것, 새 판이면 null
            IsContinued = _carried != null;
            EndlessRun.Begin(_carried);
            int pastRounds = EndlessRun.Round - 1;
            int seed = IsContinued ? _carried.FirstSeed : _fixedSeed;
            RunSeed.Begin(seed > 0 ? seed + pastRounds : 0);
            _firstSeed = RunSeed.Value - pastRounds;
            StageRoute.Begin(_carried);
            StageMapRooms.Place(_rooms, transform);
            Debug.Log($"[판] 이번 판의 시드 {_firstSeed}{(RunSetup.IsEndless ? $" · 무한 모드 {EndlessRun.Round}바퀴" : "")} · {StageRoute.Of(1)}-{StageRoute.Of(2)}-{StageRoute.Of(3)} — StageLabFlow의 Fixed Seed에 넣으면 같은 판이 다시 나옵니다.", this);
            if (IsContinued) _roomIndex = _carried.Room;
            MatchStrength();
            _party = _player.GetComponent<PlayerPartyController>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            _buffs = _player.GetComponent<PlayerBuffs>();
            if (_player.TryGetComponent(out PlayerSatiety satiety)) satiety.ConnectStage(this);
            _contamination = gameObject.AddComponent<StageContamination>();
            _contamination.Connect(_player);
            _achievements = _player.gameObject.AddComponent<AchievementRun>();
            _achievements.Connect(_rooms);
            if (IsContinued) ContinueRun(_carried);
            if (_exitGuideArrow != null && _exitGuideFirefly != null)
                _exitGuide = new StageExitGuide(transform, _exitGuideArrow, _exitGuideFirefly);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gameObject.AddComponent<StageDeveloperPanel>().Connect(this, _rooms, _player);
#endif
        }

        private void ContinueRun(RunSnapshot run)
        {
            run.Restore(_player.gameObject, _result);
            _achievements.ContinueRun(run);
            ClearedRooms = run.ClearedRooms;
            _finishedStage = run.FinishedStage;
            _roundStartedAt = run.RoundStartedAt;
            _swampTipShown = run.SwampTipShown;
            _saveDue = false;   // 저장한 그대로입니다
        }

        // 이어 가는 판의 나머지: HP는 최대 HP 버프가 걸린 뒤에, 방과 자리는 문과 길찾기가 준비된 뒤에 맞춥니다.
        private void Start()
        {
            if (_carried == null) return;
            RunSnapshot run = _carried;
            _carried = null;
            _party.ContinueHp(run.Hp);
            for (int i = 0; i <= run.Room; i++)
                _rooms[i].ContinuePassed(run.BossPurified[StageOf(i) - 1], StageOf(i) <= _finishedStage);
            if (run.Room > 0) MovePlayer(_rooms[run.Room]);
            _player.GetComponent<PlayerFoodPouch>().ContinueDrops(run.Drops);
            _rewardRoom = run.RewardRoom;
            _rewardAt = Time.time + RoomRewardDelay;
            if (run.Reunited != null && run.Reunited.Length > 0)
                _reunion = new StageReunion(run.Reunited, _party, _farewell.Gifts, _player.position, () => CompanionJoined?.Invoke());
        }

        // 지난 바퀴에 떠났던 동물이 첫 방에서 합류합니다. 다른 방으로 넘어가면 바로 끝냅니다.
        private void TickReunion(Vector2 player)
        {
            if (_reunion != null && (_roomIndex > 0 || !_reunion.Tick(player))) EndReunion();
        }

        private void EndReunion()
        {
            _reunion?.Dispose();
            _reunion = null;
        }

        // 저장한 판을 이어서 시작할 방: 지금 방의 싸움이 아직이면 그 앞 방. 지금 저장하면 안 되면 -1입니다.
        // 동물을 고르지 않고 씬을 바로 플레이한 판은 저장하지 않습니다.
        private int RoomToSave()
        {
            if (!RunSetup.HasSelection || SceneFader.IsBusy || IsFighting || !IsUnderWay) return -1;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_developerDestination != 0) return -1;
#endif
            int room = CurrentRoom.IsPassed ? _roomIndex : _roomIndex - 1;
            // 개발자 이동으로 싸움이나 보상을 남겨 두고 온 판은 그대로 이을 수 없습니다.
            if (_finishedStage < StageOf(room) - 1) return -1;
            for (int i = 0; i < room; i++)
                if (!_rooms[i].IsPassed) return -1;
            return room;
        }

        /// <summary>싸우는 중이 아니면 판을 저장한다. 전투가 끝날 때마다, 그리고 타이틀로 나가거나 게임을 끌 때 부른다.</summary>
        internal void SaveIfSafe()
        {
            int room = RoomToSave();
            if (room < 0) return;
            _saveDue = false;
            // 스테이지에 들어설 때의 저장과, 보상을 고른 뒤 곧 다시 할 저장은 알리지 않습니다.
            if (RunSave.Write(TakeSnapshot(room)) && RoomInStage > 0 && _rewardRoom < 0) Saved?.Invoke();
        }

        private void OnApplicationQuit() => SaveIfSafe();

        private RunSnapshot TakeSnapshot(int room)
        {
            RunSnapshot run = RunSnapshot.Of(_player.gameObject, _result);
            run.FirstSeed = _firstSeed;
            run.Room = room;
            run.RewardRoom = _rewardRoom;
            run.FinishedStage = _finishedStage;
            run.BossPurified = PurifiedBosses();
            run.SwampTipShown = _swampTipShown;
            run.ClearedRooms = ClearedRooms;
            run.RoundStartedAt = _roundStartedAt;
            _achievements.SaveTo(run);
            return run;
        }

        private bool[] PurifiedBosses()
        {
            var purified = new bool[StageCount];
            for (int i = 0; i < StageCount; i++) purified[i] = Outcome(i + 1) == true;
            return purified;
        }

        private void MarkSaveDue() => _saveDue = true;

        // 판이 끝났습니다(전원 전투 불능, 결말). 이어 할 판이 없습니다.
        private void ForgetRun()
        {
            if (RunSetup.HasSelection) RunSave.Delete();
        }

        // 판이 그대로 이어지는 중인지: 끝나지 않았고, 고르는 창이나 작별 장면도 떠 있지 않습니다.
        private bool IsUnderWay => _party.IsReady && !_party.IsGameOver && !IsRunComplete && !IsChoosingBuff &&
            !_farewell.IsSelecting && !_farewell.IsPresenting;

        // 무한 모드의 바퀴와 기본 모드의 난이도에 맞춥니다. 스테이지의 첫 방에는 적이 없어서 들어선 뒤에 맞춰도 늦지 않습니다.
        private void MatchStrength()
        {
            if (_strengthStage == StageNumber) return;
            if (StageNumber > _strengthStage) _saveDue = true;   // 새 판의 첫 방과 새 스테이지의 첫 방(보스 방으로 되돌아온 것은 아닙니다)
            _strengthStage = StageNumber;
            RunDifficulty.EnterStage(StageNumber);
            if (!DeveloperUsed) MapUnlocks.Visit(Map);
        }

        private void OnEnable()
        {
            for (int stage = 1; stage <= StageCount; stage++)
            {
                BossRoomAt(stage).Exit.Approached += OnBossExitApproached;
                BossRoomAt(stage).Boss.OnBossStarted.AddListener(OnBossStarted);
                BossRoomAt(stage).Boss.OnBossKilled.AddListener(MarkSaveDue);
                BossRoomAt(stage).Boss.OnBossPurified.AddListener(OnBossPurified);
            }
            for (int i = 0; i < _rooms.Length; i++)
            {
                if (_rooms[i].Waves == null) continue;
                int room = i;
                UnityAction cleared = () => OnBattleRoomCleared(room);
                _rooms[i].Waves.OnRoomCleared.AddListener(cleared);
                _battleRooms.Add((_rooms[i].Waves, cleared));
            }
            _party.GameOver += ForgetRun;
            _farewell.Completed += OnFarewellCompleted;
            _farewell.StayedTogether += FinishStage;
            _farewell.PlayPresentation = PlayFarewell;
            if (_result != null) _result.PlayEnding = PlayEnding;
        }

        private void OnDisable()
        {
            _exitGuide?.Hide();
            EndBossEntrance();
            EndReunion();
            _warningRoom = -1;
            AttackTelegraph.LimitToFloor(default);
            for (int stage = 1; stage <= StageCount; stage++)
            {
                BossRoomAt(stage).Exit.Approached -= OnBossExitApproached;
                BossRoomAt(stage).Boss.OnBossStarted.RemoveListener(OnBossStarted);
                BossRoomAt(stage).Boss.OnBossKilled.RemoveListener(MarkSaveDue);
                BossRoomAt(stage).Boss.OnBossPurified.RemoveListener(OnBossPurified);
            }
            foreach (var (waves, cleared) in _battleRooms)
                if (waves != null) waves.OnRoomCleared.RemoveListener(cleared);
            _battleRooms.Clear();
            _rewardRoom = -1;
            if (_result != null) _result.PlayEnding = null;
            EndEnding();
            if (_party != null) _party.GameOver -= ForgetRun;
            if (_farewell == null) return;
            _farewell.PlayPresentation = null;
            EndFarewell();
            _farewell.Completed -= OnFarewellCompleted;
            _farewell.StayedTogether -= FinishStage;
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
                _bossEntrance = new BossEntranceScene(boss, stage, room, this, _player, HudCanvas());
                return;
            }
        }

        // 보스를 정화하면 그 스테이지의 다른 맵이 열립니다. 개발자 창을 쓴 판은 업적처럼 기록하지 않습니다.
        private void OnBossPurified()
        {
            MarkSaveDue();
            if (!DeveloperUsed) MapUnlocks.OnBossPurified(Map);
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
                _finishedStage != stage - 1 || !_party.IsReady || _party.IsGameOver || IsRunComplete) return;

            if (stage == StageCount && !RunSetup.IsEndless) TryFinishRun();
            else OpenStageRewards(stage);
        }

        private void TryFinishRun()
        {
            if (SceneFader.IsBusy || Time.timeScale <= 0f) return;

            IsRunComplete = true;
            ForgetRun();
            int seeds = 0;
            for (int stage = 1; stage <= StageCount; stage++)
                if (Outcome(stage) == true) seeds++;
            _achievements.Finish(seeds, _result.ElapsedSeconds);
            if (!DeveloperUsed && _result.ElapsedSeconds is float seconds) _result.LevelNote = StoryLevel.Finish(RunSetup.Level, seconds);
            _result.Open(seeds);
        }

        // 결말 장면을 차립니다. 화면이 검을 때 결과 창(StageRunResult)이 부릅니다. 거짓이면 장면 없이 결과 창이 바로 열립니다.
        private bool PlayEnding(int seeds, System.Action<bool> showResult)
        {
            if (_camera == null || !_result.TryGetComponent(out Canvas window)) return false;
            bool[] purified = PurifiedBosses();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_previewsEnding)
                for (int i = 0; i < StageCount; i++) purified[i] = i < seeds;
#endif
            _showResult = showResult;
            _ending = StageEndingCutscene.Create(seeds, _party, PartedAnimals(), purified, _camera, window, () => ShowRunResult(true));
            if (_ending == null) return false;
            _ending.Reached += moment => EndingReached?.Invoke(moment);
            _achievements.HoldToasts = true;
            return true;
        }

        // 결말에서 다시 만날 동물: 작별한 차례대로. 평소에는 이 둘이 전부입니다.
        // 개발자 창으로 건너뛰어 아직 작별하지 않은 동물이 남았으면, 먼저 집에 가 있는 것으로 칩니다.
        private List<PlayerFarewellRecord> PartedAnimals()
        {
            var parted = new List<PlayerFarewellRecord>(_farewell.History);
            for (int slot = 0; slot < 3; slot++)
            {
                PlayerAnimalState animal = _party.GetState(slot);
                if (animal == null || slot == _party.CurrentSlotIndex || parted.Exists(record => record.SlotIndex == slot)) continue;
                var method = PlayerAnimalStatus.Returned;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (_previewsEnding && parted.Count == 0) method = PlayerAnimalStatus.Consumed;   // 미리 보기에서는 두 모습을 다 보여 줍니다
#endif
                parted.Add(new PlayerFarewellRecord(parted.Count + 1, slot, animal.Data.AnimalId, method));
            }
            return parted;
        }

        // 장면이 도중에 망가져도 결과 창은 열립니다. 이야기가 끝난 뒤에도 장면은 결과 창 뒤에서 계속 움직입니다.
        private void TickEnding()
        {
            try { _ending.Tick(); }
            catch (System.Exception error)
            {
                Debug.LogException(error, this);
                EndEnding();
                ShowRunResult(false);
            }
        }

        private void ShowRunResult(bool overScene)
        {
            _achievements.HoldToasts = false;
            _showResult?.Invoke(overScene);
        }

        private void EndEnding()
        {
            if (_ending == null) return;
            _ending.Dispose();
            _ending = null;
        }

        // 무한 모드에서는 전투 방을 비울 때마다 버프를 하나 고릅니다. 창은 잠시 뒤(RoomRewardDelay)에 엽니다.
        private void OnBattleRoomCleared(int room)
        {
            CountClearedRoom();
            _saveDue = true;
            if (_buffs == null || !RunSetup.IsEndless) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_developerDestination != 0)
            {
                _buffs.TakeRoomReward(StageOf(room), room);   // 개발자 이동으로 건너뛴 방은 창 없이 하나를 받습니다
                return;
            }
#endif
            _rewardRoom = room;
            _rewardAt = Time.time + RoomRewardDelay;
        }

        // 그사이 다음 방으로 넘어갔으면 다음 싸움이 시작되기 전에 바로 엽니다.
        // 다른 창이 떠 있거나(시간이 0) 타격의 짧은 멈춤 중이면 시간이 제 빠르기로 돌아올 때까지 기다립니다.
        private void OpenRoomReward()
        {
            if (_rewardRoom < 0 || (Time.time < _rewardAt && _roomIndex == _rewardRoom)) return;
            if (Time.timeScale != 1f || SceneFader.IsBusy || !IsUnderWay) return;
            int room = _rewardRoom;
            _rewardRoom = -1;
            _saveDue = true;
            // 쓸 수 있는 버프를 모두 가졌으면 그 대신 HP를 조금 회복합니다.
            if (!_buffs.TryOpenRoomReward(StageOf(room), room)) _party.HealSurvivingAnimals(EndlessRules.Load().HealWithoutBuff);
        }

        // 개발자 창을 쓴 판은 기록에 남기지 않습니다.
        private void CountClearedRoom()
        {
            ClearedRooms++;
            if (RunSetup.IsEndless && !DeveloperUsed) EndlessRun.SaveBest(ClearedRooms);
        }

        private static int StageOf(int room) => room / RoomsPerStage + 1;

        // 1·2스테이지의 보스를 넘으면 한 번씩 작별합니다. 무한 모드에서 이어받을 수 있는 것을 다 받았으면 작별 없이 함께 갑니다.
        private bool FarewellDue(int stage) => stage < StageCount && _farewell.CompletedStage < stage && _farewell.HasGiftLeft;

        // 보스를 처리한 뒤: 회복 → 버프 선택 → 작별 → 문이 열립니다.
        private void OpenStageRewards(int stage)
        {
            if (FarewellDue(stage)) _farewell.TryPrepareStageRecovery(stage);
            else if (_recoveredStage != stage && _party.TryRecoverAfterStage()) _recoveredStage = stage;
            if (!_buffDone[stage - 1] && _buffs != null && _buffs.TryOpenSelection(stage, () => OnBuffChosen(stage))) return;
            OpenFarewell(stage);
        }

        private void OnBuffChosen(int stage)
        {
            _buffDone[stage - 1] = true;
            OpenFarewell(stage);
        }

        private void OpenFarewell(int stage)
        {
            if (FarewellDue(stage)) _farewell.TryOpenFarewellSelection(stage);
            else FinishStage(stage);
        }

        private void OnFarewellCompleted(PlayerFarewellRecord record) => FinishStage(record.Stage);

        private void FinishStage(int stage)
        {
            _finishedStage = stage;
            _saveDue = true;
            CountClearedRoom();
            if (stage < StageCount) BossRoomAt(stage).OpenExit();
            else StartNextRound();
        }

        // 무한 모드: 세 번째 보스를 넘으면 얻은 것을 그대로 들고 실험실부터 다시 시작합니다. 떠난 동물이 돌아오고, 적은 더 강해집니다(EndlessRules).
        private void StartNextRound()
        {
            if (SceneFader.IsBusy) return;
            RunSnapshot next = TakeSnapshot(0).ForNextRound();
            if (RunSetup.HasSelection) RunSave.Write(next);
            next.HandOver();
            SceneFader.Load(gameObject.scene.name);
        }

        private bool PlayFarewell(PlayerFarewellRecord record)
        {
            StageLabRoom room = BossRoomAt(record.Stage);
            if (room.Exit == null || _camera == null || !_camera.orthographic) return false;

            int bossIndex = record.Stage * RoomsPerStage - 1;
            float right = CameraRightLimit(bossIndex);
            float left = room.Center.x - room.SizeWithWalls.x * .5f;
            float vertical = room.Center.y - room.transform.position.y + _verticalCameraMargin;
            var roomView = Rect.MinMaxRect(left, room.Center.y - vertical, right, room.Center.y + vertical);
            _farewellCutscene = new StageFarewellCutscene(record, _farewell.Gifts, _party, room, roomView, _player, _camera,
                HudCanvas(), _farewell.AnnounceGift);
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

        // 무한 모드: 남은 스테이지를 건너뛰고 다음 바퀴까지 갑니다. 그사이의 버프와 작별은 직접 고릅니다.
        internal bool CanSkipRoundForDeveloper => RunSetup.IsEndless && _developerDestination == 0 && _finishedStage < StageCount &&
            !IsRunComplete && _party.IsReady && !_party.IsGameOver && !_farewell.IsSelecting && !_farewell.IsPresenting && !IsChoosingBuff;

        internal void SkipRoundForDeveloper()
        {
            if (CanSkipRoundForDeveloper) _developerDestination = StageCount + 1;
        }

        // 지금 동물 그대로 결말을 바로 봅니다. 보스의 자리는 씨앗 수만큼 앞에서부터 정화한 것으로 그립니다. 기록과 업적은 남지 않습니다.
        internal void PreviewEndingForDeveloper(int seeds)
        {
            if (SceneFader.IsBusy || Time.timeScale <= 0f || !_party.IsReady || _party.IsGameOver || IsRunComplete) return;
            IsRunComplete = true;
            _previewsEnding = true;
            _result.Open(seeds);
        }

        private void ContinueDeveloperTravel()
        {
            if (_developerDestination == 0 || _farewell.IsSelecting || _farewell.IsPresenting || IsChoosingBuff) return;

            int stage = _finishedStage + 1;
            if (stage >= _developerDestination)
            {
                if (_developerDestination <= StageCount) MovePlayer(_rooms[(_developerDestination - 1) * RoomsPerStage]);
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

        // 방의 입구 안쪽으로 바로 옮깁니다(이어 가는 판, 개발자 이동).
        internal void MovePlayer(StageLabRoom room)
        {
            _player.GetComponent<PlayerMovement>().CancelCurrentMotion();
            _player.position = room.Arrival;
            _player.transform.position = room.Arrival;
            Physics2D.SyncTransforms();
        }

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
            float seconds = (_result?.ElapsedSeconds ?? 0f) - _roundStartedAt;   // 오염 구역은 바퀴마다 처음부터 늘어납니다
            _contamination.Refresh(CurrentRoom, StageNumber, Map, seconds, killed, purified, IsRunComplete || _party.IsGameOver);
        }

        private void LateUpdate()
        {
            if (_ending != null)
            {
                TickEnding();
                return;
            }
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
            MatchStrength();
            OpenRoomReward();
            if (_roomIndex != _warningRoom)
            {
                _warningRoom = _roomIndex;
                AttackTelegraph.LimitToFloor(CurrentRoom.Floor);
            }

            if (!_swampTipShown && Map == StageMap.Swamp && RoomInStage == 0 && _party.IsReady && !_party.IsGameOver)
                _swampTipShown = ControlsGuide.TryShowSwampTip(_player.GetComponent<PlayerInputReader>());
            if (_saveDue) SaveIfSafe();

            RefreshContamination();
            _exitGuide?.Refresh(CurrentRoom, _roomIndex, Map, position, IsUnderWay);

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
            TickReunion(position);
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
