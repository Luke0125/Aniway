using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>동물 선택 화면 아래쪽의 기본 모드 · 무한 모드 버튼과 그 설명 한 줄. 화면에 이미 있는 버튼과 글자를 복사해 만든다(그림·소리·글꼴이 같다).
    /// 고른 모드는 RunSetup에 담긴다. 타이틀로 나갔다 와도 게임을 끌 때까지 남는다.</summary>
    internal sealed class RunModeTabs
    {
        // 카드(아래 끝 -290)와 출발 버튼(위 끝 -431) 사이. 화면 가운데가 0
        private const float TabY = -334f, TabGap = 335f, LineY = -390f;
        private static readonly Vector2 TabSize = new Vector2(319f, 56f), LineSize = new Vector2(1380f, 36f);
        private const float TabFont = 27f, LineFont = 24f;
        private static readonly Color ChosenLabel = new Color32(255, 250, 232, 255), OtherLabel = new Color32(176, 160, 142, 255);
        private static readonly Color OtherTint = new Color(0.8f, 0.8f, 0.8f), LineColor = new Color32(226, 212, 190, 255);

        private readonly Sprite _chosenArt, _otherArt;
        private readonly Tab[] _tabs;
        private readonly TMP_Text _line;

        private sealed class Tab
        {
            public RunMode Mode;
            public Button Button;
            public TMP_Text Label;
        }

        /// <summary>button은 복사할 버튼(그림 바꾸기 방식), text는 글꼴을 복사할 글자.</summary>
        internal static void Attach(Transform screen, Button button, TMP_Text text) => new RunModeTabs(screen, button, text);

        private RunModeTabs(Transform screen, Button button, TMP_Text text)
        {
            _chosenArt = button.spriteState.highlightedSprite;
            _otherArt = button.spriteState.pressedSprite;
            _tabs = new[] { Build(screen, button, RunMode.Story, "기본 모드", -0.5f), Build(screen, button, RunMode.Endless, "무한 모드", 0.5f) };
            _line = UiLabels.Copy(text, screen, new Vector2(0f, LineY), LineSize, LineFont, LineColor, TextAlignmentOptions.Center, false);
            Show();
        }

        private Tab Build(Transform screen, Button source, RunMode mode, string name, float side)
        {
            Button button = Object.Instantiate(source, screen);
            button.name = $"Mode {mode}";
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(TabGap * side, TabY);
            rect.sizeDelta = TabSize;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.enableAutoSizing = false;
            label.fontSize = TabFont;
            label.text = name;
            button.onClick.AddListener(() => Choose(mode));
            return new Tab { Mode = mode, Button = button, Label = label };
        }

        private void Choose(RunMode mode)
        {
            if (SceneFader.IsBusy) return;
            RunSetup.SetMode(mode);
            Show();
        }

        // 고른 쪽은 밝은 테 그림, 다른 쪽은 눌린 그림을 어둡게
        private void Show()
        {
            foreach (Tab tab in _tabs)
            {
                bool on = tab.Mode == RunSetup.Mode;
                tab.Button.image.sprite = on ? _chosenArt : _otherArt;
                tab.Button.image.color = on ? Color.white : OtherTint;
                tab.Label.color = on ? ChosenLabel : OtherLabel;
            }
            _line.text = RunSetup.IsEndless ? EndlessLine() : "세 스테이지를 지나 집으로 돌아갑니다. 버프는 1·2스테이지의 보스를 넘을 때 하나씩 고릅니다";
        }

        private static string EndlessLine()
        {
            const string rule = "쓰러질 때까지 세 스테이지를 되풀이합니다. 전투 방을 비울 때마다 버프를 고르고, 적은 점점 강해집니다";
            int best = EndlessRun.BestRooms;
            return best > 0 ? $"{rule} · 최고 기록 {best}방" : rule;
        }
    }
}
