using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>게임 오버 창에 이번 판의 기록을 적는다: 어디에서 무엇에 쓰러졌는지, 플레이 시간, 처치·정화 수, 작별한 동물.
    /// 값은 결과 화면(StageRunResult)과 같은 곳에서 읽고, 글자는 창의 제목 글자를 복사해 만든다(글꼴이 같다).</summary>
    internal sealed class GameOverRecord
    {
        // 판(560×646) 가운데가 0. 제목(178)과 버튼 사이에 놓고, 버튼은 일시정지 창의 마지막 두 버튼 자리로 내린다
        private const float PlaceY = 128f, CauseY = 97f, DividerY = 76f;
        private const float RowsTop = 70f, RowsBottom = -92f, MaxRowHeight = 38f;
        private const float RestartY = -128f, TitleY = -194f;
        private const float TextWidth = 400f, RowWidth = 330f;   // 줄 너비는 버튼과 같다
        private static readonly Color PlaceColor = new Color(0.98f, 0.93f, 0.82f);
        private static readonly Color ValueColor = new Color(0.93f, 0.89f, 0.82f);
        private static readonly Color LabelColor = new Color(0.74f, 0.67f, 0.58f);
        private static readonly Color DividerColor = new Color(0.72f, 0.46f, 0.2f, 0.55f);
        private static readonly Color ReturnedColor = new Color(0.57f, 0.89f, 0.72f);   // 결과 화면의 귀향·포식 색
        private static readonly Color ConsumedColor = new Color(1f, 0.64f, 0.5f);

        private readonly TMP_Text _heading;
        private readonly Transform _panel;

        /// <summary>heading은 창의 제목 글자('게임 오버'). 새 글자는 이 글자를 복사한다.</summary>
        public GameOverRecord(TMP_Text heading)
        {
            _heading = heading;
            _panel = heading.transform.parent;
        }

        /// <summary>기록을 적고 버튼을 아래로 내린다. 게임 오버는 씬마다 한 번뿐이라 다시 그리는 일은 없다.</summary>
        public void Show(StageLabFlow flow, PlayerPartyController party, string cause, Button restart, Button title)
        {
            AddLine($"{flow.StageNumber}스테이지 {flow.StageName}  ·  {flow.CurrentRoom.DisplayName}", PlaceY, 25f, PlaceColor);
            if (cause.Length > 0) AddLine(cause, CauseY, 20f, LabelColor);
            AddDivider();

            List<(string Label, string Value, Color Color)> rows = Rows(flow, party);
            float height = Mathf.Min(MaxRowHeight, (RowsTop - RowsBottom) / rows.Count);
            float y = (RowsTop + RowsBottom + height * (rows.Count - 1)) * 0.5f;   // 줄이 적으면 남은 자리의 가운데에 둔다
            foreach (var row in rows)
            {
                AddText(row.Label, y, 22f, LabelColor, RowWidth, TextAlignmentOptions.Left);
                AddText(row.Value, y, 22f, row.Color, RowWidth, TextAlignmentOptions.Right);
                y -= height;
            }

            ((RectTransform)restart.transform).anchoredPosition = new Vector2(0f, RestartY);
            ((RectTransform)title.transform).anchoredPosition = new Vector2(0f, TitleY);
        }

        /// <summary>'코뿔소의 돌진에 쓰러졌습니다'처럼 마지막 피해를 한 문장으로 쓴다. 때린 쪽이 이미 사라졌으면 공격 이름만 쓴다.</summary>
        public static string Cause(DamageInfo damage)
        {
            if (string.IsNullOrEmpty(damage.AttackName)) return "";
            string owner = OwnerName(damage.Source);
            return owner.Length > 0 ? $"{owner}의 {damage.AttackName}에 쓰러졌습니다" : $"{damage.AttackName}에 쓰러졌습니다";
        }

        private static string OwnerName(GameObject source)
        {
            if (source == null) return "";
            if (source.TryGetComponent(out BossBrain boss)) return boss.Data.DisplayName;
            return source.TryGetComponent(out EnemyBrain enemy) ? enemy.Data.DisplayName : "";
        }

        private static List<(string, string, Color)> Rows(StageLabFlow flow, PlayerPartyController party)
        {
            StageRunResult result = flow.Result;
            int seconds = Mathf.FloorToInt(result.ElapsedSeconds ?? 0f);
            var rows = new List<(string, string, Color)>
            {
                ("플레이 시간", $"{seconds / 60:00}:{seconds % 60:00}", ValueColor),
                ("처치한 적", result.Killed.ToString(), ValueColor),
                ("정화한 적", result.Purified.ToString(), ValueColor),
            };
            if (party.TryGetComponent(out PlayerFarewellController farewell))
                foreach (PlayerFarewellRecord entry in farewell.History)
                {
                    bool returned = entry.Method == PlayerAnimalStatus.Returned;
                    string animal = party.GetState(entry.SlotIndex).Data.DisplayName;
                    rows.Add(($"작별 · {animal}", returned ? "귀향" : "포식", returned ? ReturnedColor : ConsumedColor));
                }
            return rows;
        }

        private void AddLine(string content, float y, float size, Color color)
        {
            TMP_Text text = AddText(content, y, size, color, TextWidth, TextAlignmentOptions.Center);
            text.enableAutoSizing = true;   // 방 이름·공격 이름이 길어도 판 밖으로 나가지 않는다
            text.fontSizeMin = size * 0.7f;
            text.fontSizeMax = size;
        }

        private TMP_Text AddText(string content, float y, float size, Color color, float width, TextAlignmentOptions alignment)
        {
            TMP_Text text = Object.Instantiate(_heading, _panel);
            text.name = "Record";
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSharedMaterial = text.font.material;   // 제목의 테두리 없이
            text.rectTransform.anchoredPosition = new Vector2(0f, y);
            text.rectTransform.sizeDelta = new Vector2(width, size * 1.5f);
            return text;
        }

        private void AddDivider()
        {
            var divider = new GameObject("Record divider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            divider.transform.SetParent(_panel, false);
            var image = divider.GetComponent<Image>();
            image.color = DividerColor;
            image.raycastTarget = false;
            image.rectTransform.anchoredPosition = new Vector2(0f, DividerY);
            image.rectTransform.sizeDelta = new Vector2(RowWidth, 2f);
        }
    }
}
