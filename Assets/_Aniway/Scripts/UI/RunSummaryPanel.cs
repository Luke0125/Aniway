using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>Tab을 누르는 동안 보이는 진행 요약. 위: 지금 방과 기록, 가운데: 12개 방의 길, 아래: 가진 스킬·습성·축복·버프의 이름과 효과.
    /// HUD에는 그림만 있어서, 전투 중에 무엇을 가졌는지 글로 읽는 곳이 여기다. 값은 읽기만 한다.</summary>
    internal sealed class RunSummaryPanel
    {
        private const int GrowthRows = 6;   // 왼쪽: 고유 스킬 1 + 두 동물에게서 이어받은 스킬과 습성(기본 모드 2, 무한 모드 4까지) + 축복
        private const int BuffRows = 8;     // 오른쪽: 버프. 이보다 많으면(무한 모드) 설명을 빼고 이름과 크기만 두 줄로 적는다
        private const int LeastRows = 2, DesignRows = 4;
        // 자리는 네 줄(DesignRows)이 찬 판(456)의 가운데가 0. 줄 수에 따라 판의 아래쪽만 늘거나 줄어든다
        private const float Width = 1080f, Height = 456f, Side = 496f, ColumnGap = 22f;
        private const float HeadY = 186f, HeadLineY = 159f, RoomY = 119f, StageNameY = 83f, RoomLineY = 59f, TitleY = 36f;
        private const float FirstRowY = -4f, RowHeight = 52f, IconSize = 44f, TextLeft = 56f;
        private const float CellHeight = 34f, CellIconSize = 28f, CellTextLeft = 36f;
        private const float CellWidth = (Side - ColumnGap - 18f) * 0.5f;   // 두 줄 사이를 18 띄운다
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
        private readonly PlayerPartyController _party;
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
        private readonly List<Row> _buffCells = new List<Row>();   // 버프가 많을 때만 만든다(설명 글자가 없다)
        private int _rowsShown;

        /// <summary>panel은 HUD 프리팹의 요약 판, source는 그 안의 글자(글꼴을 복사한다). 판에 있던 글자는 숨기고 새로 채운다.</summary>
        public RunSummaryPanel(GameObject panel, TMP_Text source, HudSkin skin, StageLabFlow flow, StageHudParty partyHud, GameObject player)
        {
            _source = source;
            _skin = skin;
            _flow = flow;
            _partyHud = partyHud;
            _party = player.GetComponent<PlayerPartyController>();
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
            ScreenWords.Write(Text(-Side, TitleY, 440f, 20f, GoldColor), "스킬 · 습성 · 축복");
            ScreenWords.Write(Text(ColumnGap, TitleY, 440f, 20f, GoldColor), "버프");
            _divider = UiLabels.Fill(_content, Vector2.zero, Vector2.zero, LineColor);
            _noBuff = Text(ColumnGap, FirstRowY, 440f, 18f, SoftColor, bold: false);
            ScreenWords.Write(_noBuff, RunSetup.IsEndless
                ? "전투 방을 비우거나 보스를 넘으면 하나씩 고릅니다"
                : "1·2스테이지의 보스 방을 나갈 때 하나씩 고릅니다");
            _growthRows = BuildRows(-Side, GrowthRows);
            _buffRows = BuildRows(ColumnGap, BuffRows);
        }

        /// <summary>요약이 보이는 동안 프레임마다 부른다. visited는 [스테이지, 방] 순서로 지나온 방.</summary>
        public void Refresh(bool[,] visited, float seconds)
        {
            int whole = Mathf.FloorToInt(seconds);
            string first = RunSetup.IsEndless ? Words.Of("비운 방 {0}", _flow.ClearedRooms) : StoryLevel.ShownName;
            if (first.Length > 0) first += "   ·   ";
            _place.text = $"{_flow.StagePlace}  ·  {_flow.CurrentRoom.DisplayName}";
            _record.text = $"{first}{whole / 60:00}:{whole % 60:00}   ·   " +
                $"{Words.Of("처치 {0}", _flow.Result.Killed)}   ·   {Words.Of("정화 {0}", _flow.Result.Purified)}";
            ShowRooms(visited);
            FitHeight(Mathf.Max(LeastRows, Mathf.Max(ShowGrowth(), ShowBuffs())));
        }

        private void FitHeight(int rows)
        {
            if (rows == _rowsShown) return;
            _rowsShown = rows;
            _panel.sizeDelta = new Vector2(Width, Height + RowHeight * (rows - DesignRows));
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
                TMP_Text label = UiLabels.Copy(_source, _content, new Vector2(center, StageNameY), new Vector2(240f, 28f), 19f,
                    SoftColor, TextAlignmentOptions.Center);
                int index = stage;
                ScreenWords.Keep(label, () => label.text = Words.Of("{0}스테이지 {1}", index + 1, Words.Of(StageLabFlow.StageNames[index])));
                _stageNames[stage] = label;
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

        // 돌려주는 값은 차지한 높이(보통 줄의 수)
        private int ShowBuffs()
        {
            int count = _buffs != null ? _buffs.Owned.Count : 0;
            bool many = count > _buffRows.Length;
            for (int i = 0; i < _buffRows.Length; i++)
            {
                bool on = !many && i < count;
                _buffRows[i].Root.SetActive(on);
                if (on) Fill(_buffRows[i], _buffs.Owned[i].Icon, _buffs.Owned[i].ShownName, "", _buffs.Owned[i].Description);
            }
            _noBuff.gameObject.SetActive(count == 0);
            return many ? ShowBuffCells(count) : count;
        }

        // 왼쪽 줄을 위에서 아래로 채우고 오른쪽 줄로 넘어간다
        private int ShowBuffCells(int count)
        {
            while (_buffCells.Count < count) _buffCells.Add(BuildCell());
            int perColumn = (count + 1) / 2;
            float top = FirstRowY + (RowHeight - CellHeight) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                BuffStack buff = _buffs.Owned[i];
                Row cell = _buffCells[i];
                ((RectTransform)cell.Root.transform).anchoredPosition = new Vector2(
                    ColumnGap + (CellWidth + 18f) * (i / perColumn), top - CellHeight * (i % perColumn));
                cell.Icon.sprite = buff.Icon;
                cell.Icon.enabled = buff.Icon != null;
                cell.Name.text = buff.ShownName;
                cell.Note.text = buff.AmountText;
            }
            return Mathf.CeilToInt(perColumn * CellHeight / RowHeight);
        }

        // 지금 동물의 스킬(고유 → 포식) → 귀향으로 이어받은 습성 → 축복
        private int ShowGrowth()
        {
            int row = 0;
            for (int i = 0; i < _skills.SkillCount && row < GrowthRows; i++)
            {
                PlayerSkillBehaviour skill = _skills.GetSkillAt(i);
                AnimalCardData card = _partyHud.CardOfSkill(skill);
                if (card == null) continue;
                float wait = _skills.GetCooldownRemaining(skill.SkillId);
                string skillName = Words.Of(card.SkillName);
                Fill(_growthRows[row++], card.SkillIcon, _skills.IsConsumedSkill(skill) ? Words.Of("{0}  (포식)", skillName) : skillName,
                    $"{Words.Of("포만감 {0:0.#}", _skills.GetSatietyCost(skill))}  ·  {(wait > 0f ? Words.Of("{0:0.0}초 뒤", wait) : Words.Of("준비됨"))}",
                    Words.Of(card.SkillLine));
            }
            foreach (PlayerFarewellRecord record in _farewell.Gifts)
            {
                if (record.Method != PlayerAnimalStatus.Returned || record.SlotIndex == _party.CurrentSlotIndex || row >= GrowthRows) continue;
                AnimalCardData card = _partyHud.CardById(record.AnimalId);
                if (card != null) Fill(_growthRows[row++], card.TraitIcon, Words.Of("{0}  (귀향)", Words.Of(card.TraitName)),
                    Words.Of("습성"), Words.Of(card.TraitLine));
            }
            if (_blessings != null && _blessings.Count > 0 && row < GrowthRows)
                Fill(_growthRows[row++], _skin.BlessingOn, Words.Of("축복"), $"{_blessings.Count} / {_blessings.Maximum}",
                    Words.Of("쓰러질 피해를 한 번 막고 HP {0}로 버팁니다", _blessings.RecoveryHp));
            for (int i = row; i < GrowthRows; i++) _growthRows[i].Root.SetActive(false);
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

        private Row[] BuildRows(float left, int count)
        {
            var rows = new Row[count];
            const float textWidth = Side - ColumnGap - TextLeft;
            for (int i = 0; i < count; i++)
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

        private Row BuildCell()
        {
            var root = new GameObject("Cell", typeof(RectTransform));
            root.transform.SetParent(_content, false);
            const float textWidth = CellWidth - CellTextLeft, nameWidth = textWidth - 56f;
            return new Row
            {
                Root = root,
                Icon = UiLabels.Picture(root.transform, new Vector2(CellIconSize * 0.5f, 0f), Vector2.one * CellIconSize),
                Name = UiLabels.Copy(_source, root.transform, new Vector2(CellTextLeft + nameWidth * 0.5f, 0f), new Vector2(nameWidth, 26f), 17f,
                    BrightColor, TextAlignmentOptions.Left),
                Note = UiLabels.Copy(_source, root.transform, new Vector2(CellWidth - 27f, 0f), new Vector2(54f, 24f), 16f,
                    SoftColor, TextAlignmentOptions.Right, false),
            };
        }

        private TMP_Text Text(float left, float y, float width, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool bold = true) =>
            UiLabels.Copy(_source, _content, new Vector2(left + width * 0.5f, y), new Vector2(width, size * 1.5f), size, color, alignment, bold);

        private void Line(float y) => UiLabels.Fill(_content, new Vector2(0f, y), new Vector2(Side * 2f, 2f), LineColor);
    }
}
