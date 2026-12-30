using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>타이틀에서 '게임 시작'을 누르면 같은 판에 나오는 두 쪽. 하던 판이 있으면 먼저 이어하기 · 새로하기를 묻고, 새로 할 때(하던 판이 없으면 바로) 기본 모드 · 무한 모드를 고른다.
    /// 버튼마다 설명이 한 줄 있고, 뒤로는 한 쪽씩 돌아간다. 하던 판은 새 판이 정말 시작될 때 바뀌므로, 그 전에는 언제든 돌아와서 이을 수 있다.
    /// 타이틀에 이미 있는 버튼을 복사해 만든다(그림·소리·글꼴이 같다). 첫 버튼은 '게임 시작'과 같은 자리라서, 같은 곳을 한 번 더 누르면 바로 넘어간다.</summary>
    internal sealed class TitleStartMenu
    {
        // '게임 시작' 버튼의 가운데에서 아래로 얼마나 떨어지는지. 뒤로 버튼의 아래 끝이 판의 장식보다 위에 온다
        private const float FirstLineY = -55f, SecondY = -127f, SecondLineY = -182f, RecordY = -209f, BackY = -273f;
        private const float LineSize = 24f;
        private static readonly Vector2 LineBox = new Vector2(430f, 32f);
        private static readonly Color LineColor = new Color32(226, 212, 190, 255), RecordColor = new Color32(255, 210, 138, 255);

        private readonly Button[] _menu;
        private readonly GameObject _runPage, _modePage;
        private readonly TMP_Text _saved, _record;
        private bool _hasSaved;

        internal bool IsOpen => _runPage.activeSelf || _modePage.activeSelf;

        /// <summary>menu는 두 쪽이 열려 있는 동안 숨길 타이틀의 버튼들(첫째가 '게임 시작'이고, 이것을 복사한다).</summary>
        internal TitleStartMenu(Button[] menu, Action continued, Action<RunMode> started, Action back)
        {
            _menu = menu;

            _runPage = Page("Run Page");
            Copy(_runPage, "이어하기", 0f, continued);
            _saved = Line(_runPage, FirstLineY, RecordColor);
            Copy(_runPage, "새로하기", SecondY, () => { if (!SceneFader.IsBusy) Show(_modePage); });
            ScreenWords.Write(Line(_runPage, SecondLineY, LineColor), "새 판을 시작하면 하던 판은 사라집니다");
            Copy(_runPage, "뒤로(Esc)", BackY, back);

            _modePage = Page("Mode Page");
            Copy(_modePage, "기본 모드", 0f, () => started(RunMode.Story));
            ScreenWords.Write(Line(_modePage, FirstLineY, LineColor), "세 스테이지를 지나 집으로 돌아갑니다");
            Copy(_modePage, "무한 모드", SecondY, () => started(RunMode.Endless));
            ScreenWords.Write(Line(_modePage, SecondLineY, LineColor), "쓰러질 때까지 버프를 쌓으며 싸웁니다");
            _record = Line(_modePage, RecordY, RecordColor);
            Copy(_modePage, "뒤로(Esc)", BackY, back);
            Close();
        }

        /// <summary>'게임 시작'을 눌렀을 때 연다. saved는 하던 판이고, 없으면 null.</summary>
        internal void Open(RunSnapshot saved)
        {
            _hasSaved = saved != null;
            if (_hasSaved) _saved.text = Describe(saved);
            int best = EndlessRun.BestRooms;
            _record.text = best > 0 ? Words.Of("최고 기록 {0}방", best) : "";
            Show(_hasSaved ? _runPage : _modePage);
        }

        internal void Back() => Show(_hasSaved && _modePage.activeSelf ? _runPage : null);
        internal void Close() => Show(null);

        // 두 쪽 중 하나를 보인다. null이면 타이틀의 버튼으로 돌아간다
        private void Show(GameObject page)
        {
            foreach (Button button in _menu)
                if (button != null) button.gameObject.SetActive(page == null);
            _runPage.SetActive(page == _runPage);
            _modePage.SetActive(page == _modePage);
        }

        private static string Describe(RunSnapshot run)
        {
            int stage = run.Room / StageLabFlow.RoomsPerStage, seconds = Mathf.FloorToInt(run.Seconds);
            string stageName = Words.Of(StageLabFlow.StageNames[stage]);
            string where = run.Mode == RunMode.Endless
                ? Words.Of("무한 모드 · {0}바퀴 {1}", run.Round, stageName)
                : Words.Of("기본 모드 · {0}스테이지 {1}", stage + 1, stageName);
            return $"{where} · {seconds / 60:00}:{seconds % 60:00}";
        }

        private GameObject Page(string pageName)
        {
            var page = new GameObject(pageName, typeof(RectTransform));
            var rect = (RectTransform)page.transform;
            rect.SetParent(_menu[0].transform.parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return page;
        }

        private void Copy(GameObject page, string label, float y, Action clicked)
        {
            Button button = Object.Instantiate(_menu[0], page.transform);
            button.name = label;
            ((RectTransform)button.transform).anchoredPosition = At(y);
            ScreenWords.Write(button.GetComponentInChildren<TMP_Text>(true), label);
            button.onClick.AddListener(() => clicked());
        }

        private TMP_Text Line(GameObject page, float y, Color color) =>
            UiLabels.Copy(_menu[0].GetComponentInChildren<TMP_Text>(true), page.transform, At(y), LineBox, LineSize, color, TextAlignmentOptions.Center, false);

        private Vector2 At(float y) => ((RectTransform)_menu[0].transform).anchoredPosition + new Vector2(0f, y);
    }
}
