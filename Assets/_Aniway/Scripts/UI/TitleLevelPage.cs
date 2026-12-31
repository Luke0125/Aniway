using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>타이틀에서 '기본 모드'를 누르면 나오는 쪽: ◀ 난이도 ▶, 그 난이도에서 달라지는 규칙, 이 컴퓨터에 남은 기록.
    /// 아직 열리지 않은 단계로는 넘어가지 않는다. 화살표는 설정 창의 해상도 버튼을 복사해 쓴다(그림·소리가 같다).</summary>
    internal sealed class TitleLevelPage
    {
        // 첫 버튼의 가운데에서 아래로 얼마나 떨어지는지
        private const float NameY = -78f, RuleY = -124f, StackedY = -151f, RecordY = -190f;
        private const float ArrowX = 186f, ArrowTextSize = 26f, NameSize = 36f;
        private static readonly Vector2 ArrowSize = new Vector2(76f, 52f), NameBox = new Vector2(280f, 48f);

        private readonly Button _lower, _higher;
        private readonly TMP_Text _name, _rule, _stacked, _record;
        private int _level;

        /// <summary>chosen은 첫 버튼을 눌렀을 때 고른 난이도와 함께 부른다.</summary>
        internal TitleLevelPage(TitleStartMenu menu, GameObject page, VolumeStepper arrows, Action<int> chosen)
        {
            menu.Copy(page, "동물 고르기", 0f, () => chosen(_level));
            _lower = Arrow(arrows.Minus, page, menu.At(NameY) + Vector2.left * ArrowX, -1);
            _higher = Arrow(arrows.Plus, page, menu.At(NameY) + Vector2.right * ArrowX, +1);
            _name = menu.Line(page, NameY, NameBox, NameSize, Color.white, true);
            _rule = menu.Line(page, RuleY);
            _stacked = menu.Line(page, StackedY);
            _record = menu.Record(page, RecordY);
        }

        /// <summary>쪽을 열 때마다 마지막에 고른 난이도부터 보인다.</summary>
        internal void Refresh() => Show(StoryLevel.Chosen);

        private void Show(int level)
        {
            _level = level;
            _lower.interactable = level > StoryLevel.Easy;
            _higher.interactable = level < StoryLevel.Open;
            _name.text = StoryLevel.NameOf(level);
            _rule.text = StoryLevel.RuleOf(level);
            _stacked.text = level > 1 ? Words.Of("앞 단계의 규칙도 모두 이어집니다") : "";
            _record.text = Record(level);
        }

        private static string Record(int level)
        {
            int best = Mathf.FloorToInt(StoryLevel.BestSeconds(level));
            if (best > 0) return Words.Of("가장 빠른 기록 {0}", $"{best / 60:00}:{best % 60:00}");
            return level == StoryLevel.Open && level < StoryLevel.Last ? Words.Of("집에 도착하면 오염 {0}단계가 열립니다", level + 1) : "";
        }

        private Button Arrow(Button source, GameObject page, Vector2 position, int step)
        {
            Button arrow = Object.Instantiate(source, page.transform);
            arrow.name = step < 0 ? "Lower" : "Higher";
            var rect = (RectTransform)arrow.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = ArrowSize;
            arrow.GetComponentInChildren<TMP_Text>(true).fontSize = ArrowTextSize;
            arrow.onClick.AddListener(() => { if (!SceneFader.IsBusy) Show(_level + step); });
            return arrow;
        }
    }
}
