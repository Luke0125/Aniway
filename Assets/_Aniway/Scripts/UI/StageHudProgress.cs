using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 위쪽의 진행 정보: 왼쪽 위 여정과 플레이 시간, 판을 저장했을 때 잠깐 뜨는 '저장됨', 오른쪽 위 방 진행과 오염도, Tab 요약 창.
    /// 그림은 HudSkin에서 상태에 맞게 고른다: 지금 스테이지·지금 방은 노란 테 그림, 아직 가지 않은 방은 어둡게.</summary>
    [DefaultExecutionOrder(220)]
    public sealed class StageHudProgress : MonoBehaviour
    {
        [SerializeField] private StageLabFlow _flow;
        [SerializeField] private BossRoom _bossRoom;
        [SerializeField] private GameObject _player;
        [SerializeField] private StageHudParty _partyHud;
        [SerializeField] private HudSkin _skin;
        [Tooltip("여정 원 3개(1·2·3스테이지)")]
        [SerializeField] private Image[] _journey = new Image[0];
        [Tooltip("방 진행 아이콘 4개(시작·전투·전투·보스) — RoomKinds와 같은 수·같은 순서")]
        [SerializeField] private Image[] _rooms = new Image[0];
        [SerializeField] private TMP_Text _location, _time, _summaryText;
        [SerializeField] private GameObject _summary;
        [Tooltip("아직 가지 않은 방 아이콘에 곱하는 색(어둡게)")]
        [SerializeField] private Color _notVisited = new Color(0.4f, 0.4f, 0.4f, 1f);
        [Tooltip("보스가 약해져 정화할 수 있는 동안 지금 여정 원이 이 밝기까지 깜박인다")]
        [SerializeField] private Color _pulseDim = new Color(0.55f, 0.55f, 0.55f, 1f);
        // 반투명(HudOcclusionFade)이 읽는 위쪽 구석 판: 왼쪽 위 여정 칸 · 오른쪽 위 방 순서 표시
        internal RectTransform[] CornerPanels => new[]
        {
            (RectTransform)_journey[0].transform.parent,
            (RectTransform)_rooms[0].transform.parent,
            (RectTransform)_contamination.transform.parent
        };

        /// <summary>방 진행 아이콘 칸의 종류(스테이지마다 방 4개와 같은 순서). 칸 수는 프리팹의 Rooms 칸 수와 같아야 한다.</summary>
        public static readonly HudSkin.RoomKind[] RoomKinds =
            { HudSkin.RoomKind.Start, HudSkin.RoomKind.Battle, HudSkin.RoomKind.Battle, HudSkin.RoomKind.Boss };
        internal static readonly string[] RoomNames = { "시작", "전투 1", "전투 2", "보스" };
        // 무한 모드에서는 스테이지 번호 대신 바퀴 수를 앞에 적는다
        internal static string DescribeLocation(StageLabFlow flow) =>
            $"{(RunSetup.IsEndless ? Words.Of("{0}바퀴", EndlessRun.Round) : $"{flow.StageNumber}")}·{flow.StageName}·{Words.Of(RoomNames[flow.RoomInStage])}";

        private readonly bool[,] _visited = new bool[StageLabFlow.StageCount, RoomKinds.Length];
        private PlayerInputReader _input;
        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private TMP_Text _contamination;
        private CanvasGroup _savedMark;
        private float _savedAt = float.NegativeInfinity;
        private RunSummaryPanel _summaryPanel;   // 처음 Tab을 누를 때 만든다
        private int _lastZoneCount = -1, _lastPenalty = -1;
        private bool _wasContaminated;
        public float ElapsedSeconds { get; private set; }
        private const float SavedSeconds = 1.8f, SavedFadeSeconds = 0.25f;   // '저장됨'이 떠 있는 시간(나타나고 사라지는 시간 포함)
        private const float MaxFrameSeconds = 0.25f;   // 한 프레임에 더하는 판 시간의 최대값: 창을 뒤로 뒀다 돌아온 첫 프레임처럼 길어도 이만큼만 센다

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void AddDeveloperMinute() => ElapsedSeconds += 60f;
#endif

        // 이어 가는 판: 플레이 시간을 이어서 셉니다.
        internal void ContinueRun(float seconds) => ElapsedSeconds = seconds;

        private void Awake()
        {
            _input = _player.GetComponent<PlayerInputReader>();
            _party = _player.GetComponent<PlayerPartyController>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            _contamination = CreatePlate("Contamination", (RectTransform)_location.transform.parent, 0.5f, new Vector2(0f, -6f), new Vector2(264f, 44f));
            _contamination.transform.parent.gameObject.SetActive(false);
            var journey = (RectTransform)_time.transform.parent.parent;
            TMP_Text saved = CreatePlate("Saved", journey, 1f, new Vector2(-4f, -7f), new Vector2(124f, 55.2f));   // 시간 판의 오른쪽
            ScreenWords.Write(saved, "저장됨");
            _savedMark = saved.transform.parent.gameObject.AddComponent<CanvasGroup>();
            _savedMark.alpha = 0f;
            ScreenWords.Keep(this, () => _lastZoneCount = -1);   // 오염도는 값이 달라질 때만 적는다 → 언어가 바뀌면 다시 적게 한다
        }

        private void OnEnable() => _flow.Saved += ShowSaved;

        private void OnDisable()
        {
            _flow.Saved -= ShowSaved;
            DebugGui.Covered = false;
        }

        private void ShowSaved() => _savedAt = Time.unscaledTime;

        private void LateUpdate()
        {
            int room = _flow.RoomInStage;
            // 버프·작별을 고르는 동안에는 세지 않는다: 오래 읽어도 오염 구역이 늘지 않게
            if (!_flow.IsRunComplete && !_party.IsGameOver && Time.timeScale > 0f)
                ElapsedSeconds += Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds);

            int stage = _flow.StageNumber;
            // 길은 앞으로만 이어지므로 지금 방까지는 모두 지나온 방이다(이어 가는 판도 그렇다)
            for (int i = 0; i <= _flow.CurrentRoomIndex; i++) _visited[i / RoomKinds.Length, i % RoomKinds.Length] = true;
            _location.text = DescribeLocation(_flow);
            ShowRooms(room);
            ShowJourney();
            float savedAge = Time.unscaledTime - _savedAt;
            _savedMark.alpha = Mathf.Clamp01(Mathf.Min(savedAge, SavedSeconds - savedAge) / SavedFadeSeconds);

            int seconds = Mathf.FloorToInt(ElapsedSeconds);
            string time = $"{seconds / 60:00}:{seconds % 60:00}";
            _time.transform.parent.gameObject.SetActive(GameSettings.ShowPlayTime);
            _time.text = time;
            ShowContamination(stage);

            bool show = _input.SummaryHeld && !_farewell.IsSelecting && !_flow.IsChoosingBuff;
            _summary.SetActive(show);
            DebugGui.Covered = show;   // 요약 창 위에 머리 위 글자·막대(IMGUI)가 겹쳐 그려지지 않게
            if (!show) return;
            _summaryPanel ??= new RunSummaryPanel(_summary, _summaryText, _skin, _flow, _partyHud, _player);
            _summaryPanel.Refresh(_visited, ElapsedSeconds);
        }

        // 시간 판을 복사해 다른 판(above)의 아래에 매단다(그림과 글꼴이 같다). side는 맞출 끝: 0 왼쪽, 0.5 가운데, 1 오른쪽
        private TMP_Text CreatePlate(string plateName, RectTransform above, float side, Vector2 position, Vector2 size)
        {
            var plate = Instantiate((RectTransform)_time.transform.parent, above, false);
            plate.name = plateName;
            plate.anchorMin = plate.anchorMax = new Vector2(side, 0f);
            plate.pivot = new Vector2(side, 1f);
            plate.anchoredPosition = position;
            plate.sizeDelta = size;

            var text = plate.GetComponentInChildren<TMP_Text>(true);
            RectTransform label = text.rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            var padding = new Vector2(26f, 6f);
            label.offsetMin = padding;
            label.offsetMax = -padding;
            text.fontSize = 24f;
            text.fontSizeMax = 24f;
            text.fontSizeMin = 18f;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        private void ShowContamination(int stage)
        {
            StageContamination contamination = _flow.Contamination;
            bool show = stage >= 2 && contamination != null;
            _contamination.transform.parent.gameObject.SetActive(show);
            if (!show) return;

            bool affected = contamination.IsAffected;
            int count = contamination.ZoneCount;
            int penalty = contamination.PenaltyPercent;
            if (count == _lastZoneCount && penalty == _lastPenalty && affected == _wasContaminated) return;
            _lastZoneCount = count;
            _lastPenalty = penalty;
            _wasContaminated = affected;
            _contamination.text = Words.Of("오염도 {0}구역  ·  -{1}%", count, penalty);
            _contamination.color = affected ? new Color(1f, 0.61f, 0.97f) : Color.white;
        }

        // 지금 방은 노란 테 그림, 지나온 방은 보통 그림, 아직 가지 않은 방은 어둡게
        private void ShowRooms(int current)
        {
            for (int i = 0; i < _rooms.Length; i++)
            {
                _rooms[i].sprite = _skin.Room(RoomKinds[i], i == current);
                _rooms[i].color = _visited[_flow.StageNumber - 1, i] ? Color.white : _notVisited;
            }
        }

        // 1스테이지 원은 보스 결과(정화 → 씨앗, 처치 → 보석), 지금 있는 스테이지는 노란 테 그림
        private void ShowJourney()
        {
            var boss = _flow.CurrentStageBoss.Boss;
            bool weak = boss != null && boss.Health.IsAlive && boss.IsWeakened;
            for (int i = 0; i < _journey.Length; i++)
            {
                bool current = i + 1 == _flow.StageNumber;
                bool? outcome = _flow.Outcome(i + 1);
                var mark = outcome == true ? HudSkin.JourneyMark.Seed :
                    outcome == false ? HudSkin.JourneyMark.Gem : HudSkin.JourneyMark.Empty;
                _journey[i].sprite = _skin.Journey(mark, current);
                _journey[i].color = weak && current
                    ? Color.Lerp(Color.white, _pulseDim, Mathf.PingPong(Time.time * 2f, 1f)) : Color.white;
            }
        }
    }
}
