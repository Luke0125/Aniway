using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>타이틀에서 '게임 시작'을 누르면 같은 판에 나오는 모드 고르기: 기본 모드 · 무한 모드 · 뒤로. 모드마다 설명이 한 줄 있고, 무한 모드에는 최고 기록이 붙는다.
    /// 타이틀에 이미 있는 버튼을 복사해 만든다(그림·소리·글꼴이 같다). 기본 모드는 '게임 시작'과 같은 자리라서, 같은 곳을 한 번 더 누르면 바로 넘어간다.</summary>
    internal sealed class TitleModeMenu
    {
        // '게임 시작' 버튼의 가운데에서 아래로 얼마나 떨어지는지. 뒤로 버튼의 아래 끝이 판의 장식보다 위에 온다
        private const float StoryLineY = -55f, EndlessY = -127f, EndlessLineY = -182f, RecordY = -209f, BackY = -273f;
        private const float LineSize = 24f;
        private static readonly Vector2 LineBox = new Vector2(430f, 32f);
        private static readonly Color LineColor = new Color32(226, 212, 190, 255), RecordColor = new Color32(255, 210, 138, 255);

        private readonly Button[] _menu;
        private readonly GameObject _page;
        private readonly TMP_Text _record;

        internal bool IsOpen => _page.activeSelf;

        /// <summary>menu는 모드를 고르는 동안 숨길 타이틀의 버튼들(첫째가 '게임 시작'이고, 이것을 복사한다).</summary>
        internal TitleModeMenu(Button[] menu, Action<RunMode> chosen, Action back)
        {
            _menu = menu;
            _page = new GameObject("Mode Page", typeof(RectTransform));
            var page = (RectTransform)_page.transform;
            page.SetParent(menu[0].transform.parent, false);
            page.anchorMin = Vector2.zero;
            page.anchorMax = Vector2.one;
            page.offsetMin = page.offsetMax = Vector2.zero;

            Copy("기본 모드", 0f, () => chosen(RunMode.Story));
            Line(StoryLineY, LineColor).text = "세 스테이지를 지나 집으로 돌아갑니다";
            Copy("무한 모드", EndlessY, () => chosen(RunMode.Endless));
            Line(EndlessLineY, LineColor).text = "쓰러질 때까지 버프를 쌓으며 싸웁니다";
            _record = Line(RecordY, RecordColor);
            Copy("뒤로(Esc)", BackY, back);
            Show(false);
        }

        internal void Show(bool open)
        {
            foreach (Button button in _menu)
                if (button != null) button.gameObject.SetActive(!open);
            _page.SetActive(open);
            if (!open) return;
            int best = EndlessRun.BestRooms;
            _record.text = best > 0 ? $"최고 기록 {best}방" : "";
        }

        private void Copy(string label, float y, Action clicked)
        {
            Button button = Object.Instantiate(_menu[0], _page.transform);
            button.name = label;
            ((RectTransform)button.transform).anchoredPosition = At(y);
            button.GetComponentInChildren<TMP_Text>(true).text = label;
            button.onClick.AddListener(() => clicked());
        }

        private TMP_Text Line(float y, Color color) =>
            UiLabels.Copy(_menu[0].GetComponentInChildren<TMP_Text>(true), _page.transform, At(y), LineBox, LineSize, color, TextAlignmentOptions.Center, false);

        private Vector2 At(float y) => ((RectTransform)_menu[0].transform).anchoredPosition + new Vector2(0f, y);
    }
}
