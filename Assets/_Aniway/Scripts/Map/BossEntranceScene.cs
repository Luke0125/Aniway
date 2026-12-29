using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>보스 등장 장면: 방에 들어서면 카메라가 보스에게 가서 등장 동작과 이름을 보이고 플레이어에게 돌아온다(약 2초).
    /// 장면 동안 조작을 막고 플레이어를 지키며, 싸움은 장면이 끝난 뒤 시작한다(BossBrain.IntroRoutine).
    /// Space·Enter·클릭으로 건너뛰면 카메라만 먼저 돌아오고, 보스가 움직이지 않는 시간(BossData.IntroSeconds)은 그대로다.
    /// 게임 시간으로 재서 일시정지하면 같이 멈춘다. 카메라 자리는 StageLabFlow가 정하고 여기서는 두 자리 사이를 잇는다.</summary>
    internal sealed class BossEntranceScene : IDisposable
    {
        private const int SortingOrder = 10;        // HUD(0) 위, 일시정지·설정·도감 창 아래
        private const float PanIn = 0.5f;
        private const float LeaveAt = 1.65f;        // 포효가 끝나는 때(BossData.IntroSeconds = 1.6초)
        private const float PanOut = 0.45f;
        private const float SkipPanOut = 0.3f;
        private const float SkipDelay = 0.6f;       // 들어오면서 누르던 대시·공격이 장면을 넘기지 않게
        private const float Zoom = 1.5f;            // 1080p에서 그림 한 칸이 화면 2칸 → 3칸
        private const float NameAt = 0.4f;
        private const float BarHeight = 96f;
        private const float NameSlide = 46f;
        private const float LineWidth = 560f;
        private static readonly Vector2 LookOffset = new Vector2(-1.7f, 0.55f);   // 보스를 오른쪽에 두고 왼쪽에 이름을 쓴다
        private static readonly Color32[] StageColors =
        {
            new Color32(126, 226, 232, 255), new Color32(188, 222, 142, 255), new Color32(240, 196, 122, 255)
        };

        private readonly BossBrain _boss;
        private readonly MonoBehaviour _owner;
        private readonly PlayerInputReader _input;
        private readonly PlayerInvulnerability _protection;
        private readonly Canvas _hud;
        private readonly bool _hudWasEnabled;
        private readonly GameObject _overlay;
        private readonly RectTransform _topBar, _bottomBar, _card, _line;
        private readonly CanvasGroup _cardGroup;
        private readonly TextMeshProUGUI _skipHint;
        private readonly Texture2D _shade;
        private float _elapsed;
        private float _leaveAt = LeaveAt;
        private float _panOut = PanOut;
        private bool _wasPaused;

        internal BossEntranceScene(BossBrain boss, int stage, string stageName, MonoBehaviour owner, Rigidbody2D player, Canvas hud)
        {
            _boss = boss;
            _boss.InEntranceScene = true;
            _owner = owner;
            _input = player.GetComponent<PlayerInputReader>();
            _protection = player.GetComponent<PlayerInvulnerability>();
            if (_input != null) _input.SetGameplayBlocked(owner, true);
            _hud = hud;
            _hudWasEnabled = hud != null && hud.enabled;
            if (_hud != null) _hud.enabled = false;

            CutsceneData cutscene = CutsceneData.Load();
            TMP_FontAsset font = cutscene != null ? cutscene.Font : null;
            _overlay = new GameObject("Boss entrance", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = _overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = _overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _shade = Shade();
            _card = CreateCard(stage, stageName, font, out _cardGroup, out _line);
            _topBar = Bar("Top bar", 1f);
            _bottomBar = Bar("Bottom bar", 0f);
            _skipHint = CutsceneScreen.CreateSkipHint(_overlay.transform, font);
            Draw();
        }

        /// <summary>한 프레임 나아간다. 끝났거나 보스가 사라졌으면 false.</summary>
        internal bool Tick()
        {
            if (_boss == null || _boss.Current != BossBrain.State.Intro) return false;
            bool paused = Time.timeScale <= 0f;
            // 일시정지 창을 닫은 누름이 장면까지 넘기지 않게, 멈춰 있던 바로 다음 프레임의 누름은 받지 않는다
            if (!paused && !_wasPaused && CanSkip && CutscenePlayer.SkipPressed())
            {
                _leaveAt = _elapsed;
                _panOut = SkipPanOut;
            }
            _wasPaused = paused;
            _elapsed += Time.deltaTime;
            if (_protection != null) _protection.GrantProtection(0.1f);
            Draw();
            return _elapsed < _leaveAt + _panOut;
        }

        /// <summary>플레이어를 비추는 자리(position·height)를 보스를 비추는 자리 쪽으로 옮긴다. 두 자리가 모두 방 안이라 그 사이도 방 안이다.</summary>
        internal void Frame(Rect area, float aspect, ref Vector2 position, ref float height)
        {
            float closeUp = height / Zoom;
            Vector2 boss = StageLabFlow.ClampView(area, (Vector2)_boss.transform.position + LookOffset, closeUp, aspect);
            position = Vector2.Lerp(position, boss, Weight);
            height = Mathf.Lerp(height, closeUp, Weight);
        }

        public void Dispose()
        {
            if (_boss != null) _boss.InEntranceScene = false;
            if (_input != null) _input.SetGameplayBlocked(_owner, false);
            if (_hud != null) _hud.enabled = _hudWasEnabled;
            if (_overlay != null) Object.Destroy(_overlay);
            if (_shade != null) Object.Destroy(_shade);
        }

        private bool CanSkip => _elapsed >= SkipDelay && _elapsed < _leaveAt;

        // 0 = 플레이어, 1 = 보스
        private float Weight => Ease(_elapsed / PanIn) * (1f - Ease((_elapsed - _leaveAt) / _panOut));

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

        private void Draw()
        {
            float bars = BarHeight * Weight;
            _topBar.sizeDelta = _bottomBar.sizeDelta = new Vector2(0f, bars);
            float shown = Ease((_elapsed - NameAt) / 0.22f) * (1f - Ease((_elapsed - _leaveAt) / (_panOut * 0.6f)));
            _cardGroup.alpha = shown;
            _card.anchoredPosition = new Vector2(-NameSlide * (1f - Ease((_elapsed - NameAt) / 0.3f)), _card.anchoredPosition.y);
            _line.sizeDelta = new Vector2(LineWidth * Ease((_elapsed - NameAt - 0.1f) / 0.4f), _line.sizeDelta.y);
            _skipHint.enabled = CanSkip;
        }

        // 왼쪽의 어두운 바탕 위에 스테이지 이름, 보스 이름, 자라나는 줄
        private RectTransform CreateCard(int stage, string stageName, TMP_FontAsset font, out CanvasGroup group, out RectTransform line)
        {
            var card = new GameObject("Name", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            Place(card, _overlay.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, -40f), new Vector2(1240f, 380f));
            group = card.GetComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;

            var shade = new GameObject("Shade", typeof(RectTransform)).AddComponent<RawImage>();
            Place(shade.rectTransform, card, Vector2.zero, Vector2.zero, new Vector2(-NameSlide, 0f), Vector2.zero);
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.sizeDelta = new Vector2(NameSlide, 0f);
            shade.texture = _shade;
            shade.raycastTarget = false;

            Color accent = StageColors[Mathf.Clamp(stage - 1, 0, StageColors.Length - 1)];
            Text(card, "Stage", font, 34f, $"{stage}스테이지 · {stageName}", new Vector2(150f, 96f)).color = accent;
            Text(card, "Boss", font, 104f, _boss.Data.DisplayName, new Vector2(144f, 10f));

            var bar = new GameObject("Line", typeof(RectTransform)).AddComponent<Image>();
            bar.color = accent;
            bar.raycastTarget = false;
            line = bar.rectTransform;
            Place(line, card, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(150f, -78f), new Vector2(0f, 6f));
            return card;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, TMP_FontAsset font, float size, string text, Vector2 position)
        {
            TextMeshProUGUI label = CutsceneScreen.Label(parent, name, font, size, new Vector2(0f, 0.5f),
                size > 50f ? FontStyles.Bold : FontStyles.Normal);
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = new Vector2(1000f, size * 1.5f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.text = text;
            return label;
        }

        private RectTransform Bar(string name, float edge)
        {
            var bar = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            bar.color = Color.black;
            bar.raycastTarget = false;
            Place(bar.rectTransform, _overlay.transform, new Vector2(0f, edge), new Vector2(0.5f, edge), Vector2.zero, Vector2.zero);
            bar.rectTransform.anchorMax = new Vector2(1f, edge);
            return bar.rectTransform;
        }

        private static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // 왼쪽은 어둡고 오른쪽·위·아래로 갈수록 투명해지는 바탕(그림 파일 없이 만든다)
        private static Texture2D Shade()
        {
            const int width = 64, height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float side = 1f - Ease(Mathf.InverseLerp(0.35f, 1f, x / (width - 1f)));
                    float edge = Mathf.Sin((y + 0.5f) / height * Mathf.PI);
                    texture.SetPixel(x, y, new Color(0f, 0f, 0f, 0.72f * side * Mathf.Clamp01(edge * 1.6f)));
                }
            texture.Apply();
            return texture;
        }
    }
}
