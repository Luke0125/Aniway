using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>게임 오버 창에 이번 판의 기록을 적는다: 어디에서 무엇에 쓰러졌는지, 플레이 시간, 처치·정화 수, 작별한 동물. 무한 모드는 비운 방과 최고 기록도.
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
        private static readonly Color RecordColor = new Color(1f, 0.78f, 0.3f);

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
            AddText($"{flow.StagePlace}  ·  {flow.CurrentRoom.DisplayName}", PlaceY, 25f, PlaceColor,
                TextWidth, TextAlignmentOptions.Center);
            if (cause.Length > 0) AddText(cause, CauseY, 20f, LabelColor, TextWidth, TextAlignmentOptions.Center);
            UiLabels.Fill(_panel, new Vector2(0f, DividerY), new Vector2(RowWidth, 2f), DividerColor);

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
            string attack = Words.Of(damage.AttackName);
            return owner.Length > 0 ? Words.Of("{0}의 {1}에 쓰러졌습니다", owner, attack) : Words.Of("{0}에 쓰러졌습니다", attack);
        }

        private static string OwnerName(GameObject source)
        {
            if (source == null) return "";
            if (source.TryGetComponent(out BossBrain boss)) return Words.Of(boss.Data.DisplayName);
            return source.TryGetComponent(out EnemyBrain enemy) ? Words.Of(enemy.Data.DisplayName) : "";
        }

        private static List<(string, string, Color)> Rows(StageLabFlow flow, PlayerPartyController party)
        {
            StageRunResult result = flow.Result;
            int seconds = Mathf.FloorToInt(result.ElapsedSeconds ?? 0f);
            var rows = new List<(string, string, Color)> { (Words.Of("플레이 시간"), $"{seconds / 60:00}:{seconds % 60:00}", ValueColor) };
            if (RunSetup.IsEndless)
            {
                // 줄이 여섯을 넘으면 글자가 서로 닿으므로 처치와 정화는 한 줄에 적는다
                bool record = !flow.DeveloperUsed && flow.ClearedRooms > EndlessRun.BestBefore;
                rows.Insert(0, (Words.Of("비운 방"), record ? Words.Of("{0}  새 기록!", flow.ClearedRooms) : flow.ClearedRooms.ToString(), record ? RecordColor : ValueColor));
                rows.Insert(1, (Words.Of("최고 기록"), EndlessRun.BestRooms.ToString(), ValueColor));
                rows.Add((Words.Of("처치 · 정화"), $"{result.Killed}  ·  {result.Purified}", ValueColor));
            }
            else
            {
                // 난이도까지 적어도 여섯 줄이다: 난이도 · 시간 · 처치 · 정화 · 작별 둘
                if (StoryLevel.ShownName.Length > 0) rows.Insert(0, (Words.Of("난이도"), StoryLevel.ShownName, ValueColor));
                rows.Add((Words.Of("처치한 적"), result.Killed.ToString(), ValueColor));
                rows.Add((Words.Of("정화한 적"), result.Purified.ToString(), ValueColor));
            }
            if (party.TryGetComponent(out PlayerFarewellController farewell))
                foreach (PlayerFarewellRecord entry in farewell.History)
                {
                    bool returned = entry.Method == PlayerAnimalStatus.Returned;
                    string animal = Words.Of(party.GetState(entry.SlotIndex).Data.DisplayName);
                    rows.Add((Words.Of("작별 · {0}", animal), Words.Of(returned ? "귀향|떠난 동물" : "포식|떠난 동물"), returned ? ReturnedColor : ConsumedColor));
                }
            return rows;
        }

        private void AddText(string content, float y, float size, Color color, float width, TextAlignmentOptions alignment)
        {
            UiLabels.Copy(_heading, _panel, new Vector2(0f, y), new Vector2(width, size * 1.5f), size, color, alignment).text = content;
        }
    }
}
