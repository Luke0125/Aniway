using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>Tab을 누르는 동안 보이는 진행 요약. 위: 지금 방과 기록, 가운데: 12개 방의 길, 아래: 가진 스킬·습성·축복·버프의 이름과 효과.
    /// HUD에는 그림만 있어서, 전투 중에 무엇을 가졌는지 글로 읽는 곳이 여기다. 값은 읽기만 한다.</summary>
    internal sealed class RunSummaryPanel
    {
        private const int Rows = 4;   // 왼쪽: 고유 스킬 1 + 작별로 얻은 스킬·습성 2 + 축복. 오른쪽: 버프(한 판에 2개, 개발자 모드로 더 넣으면 4개까지)
        private const int LeastRows = 2;
        // 자리는 네 줄이 다 찬 판(456)의 가운데가 0. 줄이 적으면 판의 아래쪽만 줄어든다
        private const float Width = 1080f, Height = 456f, Side = 496f, ColumnGap = 22f;
        private const float HeadY = 186f, HeadLineY = 159f, RoomY = 119f, StageNameY = 83f, RoomLineY = 59f, TitleY = 36f;
        private const float FirstRowY = -4f, RowHeight = 52f, IconSize = 44f, TextLeft = 56f;
        private const float StageGap = 330f, RoomGap = 58f, RoomIconSize = 40f;
        private static readonly Color BrightColor = new Color(0.98f, 0.93f, 0.82f);
        private static readonly Color TextColor = new Color(0.86f, 0.81f, 0.74f);
        private static readonly Color SoftColor = new Color(0.74f, 0.67f, 0.58f);
        private static readonly Color GoldColor = new Color(1f, 0.78f, 0.3f);
        private static readonly Color LineColor = new Color(0.72f, 0.46f, 0.2f, 0.55f);
        private static readonly Color AheadColor = new Color(0.5f, 0.47f, 0.45f, 0.7f);   // 아직 가지 않은 방

        private sealed class Row
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Name, Note, Detail;
        }

        private readonly TMP_Text _source;
        private readonly HudSkin _skin;
        private readonly StageLabFlow _flow;
        private readonly StageHudParty _partyHud;
        private readonly PlayerSkillController _skills;
        private readonly PlayerBuffs _buffs;
        private readonly PlayerBlessings _blessings;
        private readonly PlayerFarewellController _farewell;
        private readonly RectTransform _panel;
        private readonly Transform _content;
        private readonly Image _divider;
        private readonly TMP_Text _place, _record, _noBuff;
        private readonly Image[,] _rooms = new Image[StageLabFlow.StageCount, StageLabFlow.RoomsPerStage];
        private readonly TMP_Text[] _stageNames = new TMP_Text[StageLabFlow.StageCount];
        private readonly Row[] _buffRows, _growthRows;
        private int _rowsShown;

        /// <summary>panel은 HUD 프리팹의 요약 판, source는 그 안의 글자(글꼴을 복사한다). 판에 있던 글자는 숨기고 새로 채운다.</summary>
        public RunSummaryPanel(GameObject panel, TMP_Text source, HudSkin skin, StageLabFlow flow, StageHudParty partyHud, GameObject player)
        {
            _source = source;
            _skin = skin;
            _flow = flow;
            _partyHud = partyHud;
            _skills = player.GetComponent<PlayerSkillController>();
            _buffs = player.GetComponent<PlayerBuffs>();
            _blessings = player.GetComponent<PlayerBlessings>();
            _farewell = player.GetComponent<PlayerFarewellController>();
            _panel = (RectTransform)panel.transform;

            foreach (Transform child in _panel) child.gameObject.SetActive(false);
            var content = (RectTransform)new GameObject("Content", typeof(RectTransform)).transform;
            content.SetParent(_panel, false);
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.anchoredPosition = new Vector2(0f, -Height * 0.5f);
            _content = content;
            var frame = Resources.Load<Sprite>("FarewellResultFrame");   // 결과 화면의 작별 판과 같은 틀
            if (frame != null && panel.TryGetComponent(out Image background))
            {
                background.sprite = frame;
                background.type = Image.Type.Sliced;
                background.pixelsPerUnitMultiplier = 100f / frame.pixelsPerUnit;   // 틀의 한 점 = 화면 한 점(HUD 그림과 같은 굵기)
                background.color = Color.white;
            }

            _place = Text(-Side, HeadY, 520f, 27f, BrightColor);
            _record = Text(Side - 470f, HeadY, 470f, 20f, SoftColor, TextAlignmentOptions.Right);
            Line(HeadLineY);
            BuildRooms();
            Line(RoomLineY);
            Text(-Side, TitleY, 440f, 20f, GoldColor).text = "스킬 · 습성 · 축복";
            Text(ColumnGap, TitleY, 440f, 20f, GoldColor).text = "버프";
            _divider = UiLabels.Fill(_content, Vector2.zero, Vector2.zero, LineColor);
            _noBuff = Text(ColumnGap, FirstRowY, 440f, 18f, SoftColor, bold: false);
            _noBuff.text = "1·2스테이지의 보스 방을 나갈 때 하나씩 고릅니다";
            _growthRows = BuildRows(-Side);
            _buffRows = BuildRows(ColumnGap);
        }

        /// <summary>요약이 보이는 동안 프레임마다 부른다. visited는 [스테이지, 방] 순서로 지나온 방.</summary>
        public void Refresh(bool[,] visited, float seconds)
        {
            int whole = Mathf.FloorToInt(seconds);
            _place.text = $"{_flow.StageNumber}스테이지 {_flow.StageName}  ·  {_flow.CurrentRoom.DisplayName}";
            _record.text = $"{whole / 60:00}:{whole % 60:00}   ·   처치 {_flow.Result.Killed}   ·   정화 {_flow.Result.Purified}";
            ShowRooms(visited);
            FitHeight(Mathf.Max(LeastRows, Mathf.Max(ShowGrowth(), ShowBuffs())));
        }

        private void FitHeight(int rows)
        {
            if (rows == _rowsShown) return;
            _rowsShown = rows;
            _panel.sizeDelta = new Vector2(Width, Height - RowHeight * (Rows - rows));
            float top = TitleY + 12f, bottom = FirstRowY - RowHeight * (rows - 0.5f);
            _divider.rectTransform.anchoredPosition = new Vector2(0f, (top + bottom) * 0.5f);
            _divider.rectTransform.sizeDelta = new Vector2(2f, top - bottom);
        }

        private void BuildRooms()
        {
            for (int stage = 0; stage < StageLabFlow.StageCount; stage++)
            {
                float center = StageGap * (stage - (StageLabFlow.StageCount - 1) * 0.5f);
                UiLabels.Fill(_content, new Vector2(center, RoomY), new Vector2(RoomGap * (StageLabFlow.RoomsPerStage - 1), 3f), LineColor);
                for (int room = 0; room < StageLabFlow.RoomsPerStage; room++)
                {
                    float x = center + RoomGap * (room - (StageLabFlow.RoomsPerStage - 1) * 0.5f);
                    _rooms[stage, room] = UiLabels.Picture(_content, new Vector2(x, RoomY), Vector2.one * RoomIconSize);
                }
                _stageNames[stage] = UiLabels.Copy(_source, _content, new Vector2(center, StageNameY), new Vector2(240f, 28f), 19f,
                    SoftColor, TextAlignmentOptions.Center);
                _stageNames[stage].text = $"{stage + 1}스테이지 {StageLabFlow.StageNames[stage]}";
            }
        }

        // 지난 스테이지의 보스 칸에는 결과(정화 → 씨앗, 처치 → 보석)를 둔다
        private void ShowRooms(bool[,] visited)
        {
            for (int stage = 0; stage < StageLabFlow.StageCount; stage++)
            {
                bool here = stage + 1 == _flow.StageNumber;
                bool? outcome = _flow.Outcome(stage + 1);
                _stageNames[stage].color = here ? GoldColor : SoftColor;
                for (int room = 0; room < StageLabFlow.RoomsPerStage; room++)
                {
                    Image icon = _rooms[stage, room];
                    HudSkin.RoomKind kind = StageHudProgress.RoomKinds[room];
                    icon.sprite = kind == HudSkin.RoomKind.Boss && outcome.HasValue
                        ? _skin.Journey(outcome.Value ? HudSkin.JourneyMark.Seed : HudSkin.JourneyMark.Gem, false)
                        : _skin.Room(kind, here && room == _flow.RoomInStage);
                    icon.color = visited[stage, room] ? Color.white : AheadColor;
                }
            }
        }

        private int ShowBuffs()
        {
            int count = _buffs != null ? Mathf.Min(_buffs.Owned.Count, _buffRows.Length) : 0;
            for (int i = 0; i < _buffRows.Length; i++)
            {
                _buffRows[i].Root.SetActive(i < count);
                if (i < count) Fill(_buffRows[i], _buffs.Owned[i].Icon, _buffs.Owned[i].DisplayName, "", _buffs.Owned[i].Description);
            }
            _noBuff.gameObject.SetActive(count == 0);
            return count;
        }

        // 지금 동물의 스킬(고유 → 포식) → 귀향으로 이어받은 습성 → 축복
        private int ShowGrowth()
        {
            int row = 0;
            for (int i = 0; i < _skills.SkillCount && row < Rows; i++)
            {
                PlayerSkillBehaviour skill = _skills.GetSkillAt(i);
                AnimalCardData card = _partyHud.CardOfSkill(skill);
                if (card == null) continue;
                float wait = _skills.GetCooldownRemaining(skill.SkillId);
                Fill(_growthRows[row++], card.SkillIcon, _skills.IsConsumedSkill(skill) ? $"{card.SkillName}  (포식)" : card.SkillName,
                    $"포만감 {_skills.GetSatietyCost(skill):0.#}  ·  {(wait > 0f ? $"{wait:0.0}초 뒤" : "준비됨")}", card.SkillLine);
            }
            foreach (PlayerFarewellRecord record in _farewell.History)
            {
                if (record.Method != PlayerAnimalStatus.Returned || row >= Rows) continue;
                AnimalCardData card = _partyHud.CardById(record.AnimalId);
                if (card != null) Fill(_growthRows[row++], card.TraitIcon, $"{card.TraitName}  (귀향)", "습성", card.TraitLine);
            }
            if (_blessings != null && _blessings.Count > 0 && row < Rows)
                Fill(_growthRows[row++], _skin.BlessingOn, "축복", $"{_blessings.Count} / {_blessings.Maximum}",
                    $"쓰러질 피해를 한 번 막고 HP {_blessings.RecoveryHp}로 버팁니다");
            for (int i = row; i < Rows; i++) _growthRows[i].Root.SetActive(false);
            return row;
        }

        private static void Fill(Row row, Sprite icon, string name, string note, string detail)
        {
            row.Root.SetActive(true);
            row.Icon.sprite = icon;
            row.Icon.enabled = icon != null;
            row.Name.text = name;
            row.Note.text = note;
            row.Detail.text = detail;
        }

        private Row[] BuildRows(float left)
        {
            var rows = new Row[Rows];
            const float textWidth = Side - ColumnGap - TextLeft;
            for (int i = 0; i < Rows; i++)
            {
                var root = new GameObject("Row", typeof(RectTransform));
                root.transform.SetParent(_content, false);
                ((RectTransform)root.transform).anchoredPosition = new Vector2(left, FirstRowY - RowHeight * i);
                float center = TextLeft + textWidth * 0.5f;
                rows[i] = new Row
                {
                    Root = root,
                    Icon = UiLabels.Picture(root.transform, new Vector2(IconSize * 0.5f, 0f), Vector2.one * IconSize),
                    Name = UiLabels.Copy(_source, root.transform, new Vector2(TextLeft + 115f, 11f), new Vector2(230f, 28f), 20f,
                        BrightColor, TextAlignmentOptions.Left),
                    Note = UiLabels.Copy(_source, root.transform, new Vector2(TextLeft + textWidth - 90f, 11f), new Vector2(180f, 26f), 16f,
                        SoftColor, TextAlignmentOptions.Right, false),
                    Detail = UiLabels.Copy(_source, root.transform, new Vector2(center, -12f), new Vector2(textWidth, 24f), 16.5f,
                        TextColor, TextAlignmentOptions.Left, false),
                };
            }
            return rows;
        }

        private TMP_Text Text(float left, float y, float width, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool bold = true) =>
            UiLabels.Copy(_source, _content, new Vector2(left + width * 0.5f, y), new Vector2(width, size * 1.5f), size, color, alignment, bold);

        private void Line(float y) => UiLabels.Fill(_content, new Vector2(0f, y), new Vector2(Side * 2f, 2f), LineColor);
    }
}
