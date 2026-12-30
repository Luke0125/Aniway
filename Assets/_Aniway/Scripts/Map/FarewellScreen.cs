using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>작별 장면의 화면 틀: 위아래 검은 띠, 가장자리의 어둠, 글, 건너뛰기 안내, 장면을 여닫는 검은 막.
    /// 그림 파일 없이 코드로 만든다. 언제 얼마나 보일지는 장면이 정한다.</summary>
    internal sealed class FarewellScreen : IDisposable
    {
        internal const float TopBar = 96f, BottomBar = 156f;     // 1080p 기준 px
        private const float LineY = 104f, GiftY = 46f;           // 아래 띠의 바닥에서 글 가운데까지
        private const float IconSize = 48f, IconGap = 12f, GiftGap = 52f;

        private readonly GameObject _overlay;
        private readonly CanvasGroup _curtain, _gifts;
        private readonly Texture2D _shade;
        private readonly TextMeshProUGUI _title, _first, _second, _skipHint;

        internal FarewellScreen(string title, Color accent, string first, string second, TMP_FontAsset font,
            params (Sprite Icon, string Text)[] gifts)
        {
            _overlay = new GameObject("Farewell overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = _overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;
            var scaler = _overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = _overlay.transform;

            _shade = Shade();
            var shade = Cover(new GameObject("Shade", typeof(RectTransform)).AddComponent<RawImage>(), root);
            shade.texture = _shade;
            CutsceneScreen.Bar(root, "Top bar", 1f).sizeDelta = new Vector2(0f, TopBar);
            CutsceneScreen.Bar(root, "Bottom bar", 0f).sizeDelta = new Vector2(0f, BottomBar);

            _title = Line(root, "Title", font, 28f, 1f, -TopBar * 0.5f, title);
            _title.color = accent;
            _first = Line(root, "First line", font, 32f, 0f, LineY, first);
            _second = Line(root, "Second line", font, 32f, 0f, LineY, second);
            _gifts = Gifts(root, font, accent, gifts);
            _skipHint = CutsceneScreen.CreateSkipHint(root, font);
            _skipHint.enabled = false;

            var black = Cover(new GameObject("Black", typeof(RectTransform)).AddComponent<Image>(), root);
            black.color = Color.black;
            _curtain = black.gameObject.AddComponent<CanvasGroup>();
            _curtain.blocksRaycasts = false;
            Draw(0f, 0f, 0f, 0f);
        }

        /// <summary>검은 막의 진하기(0 = 장면이 보인다, 1 = 온통 검다).</summary>
        internal void SetCurtain(float alpha) => _curtain.alpha = alpha;

        internal void ShowSkipHint(bool on) => _skipHint.enabled = on;

        /// <summary>글마다 보이는 정도(0~1): 위의 제목, 첫 문장, 둘째 문장, 받은 것.</summary>
        internal void Draw(float title, float first, float second, float gifts)
        {
            _title.alpha = title;
            _first.alpha = first;
            _second.alpha = second;
            _gifts.alpha = gifts;
        }

        public void Dispose()
        {
            if (_overlay != null)
            {
                _overlay.SetActive(false);
                Object.Destroy(_overlay);
            }
            if (_shade != null) Object.Destroy(_shade);
        }

        // 받은 것들을 아이콘과 글로 한 줄에 놓고 전체를 가운데로 맞춘다
        private static CanvasGroup Gifts(Transform root, TMP_FontAsset font, Color accent, (Sprite Icon, string Text)[] gifts)
        {
            var row = new GameObject("Gifts", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            Place(row, root, 0f, new Vector2(0f, GiftY), new Vector2(0f, IconSize));
            var labels = new TextMeshProUGUI[gifts.Length];
            var widths = new float[gifts.Length];
            float total = GiftGap * (gifts.Length - 1);
            for (int i = 0; i < gifts.Length; i++)
            {
                labels[i] = CutsceneScreen.Label(row, "Gift", font, 24f, new Vector2(0.5f, 0.5f), FontStyles.Normal);
                labels[i].alignment = TextAlignmentOptions.MidlineLeft;
                labels[i].color = accent;
                labels[i].text = gifts[i].Text;
                widths[i] = labels[i].GetPreferredValues(gifts[i].Text).x;
                total += widths[i] + (gifts[i].Icon != null ? IconSize + IconGap : 0f);
            }
            float x = -total * 0.5f;
            for (int i = 0; i < gifts.Length; i++)
            {
                if (gifts[i].Icon != null)
                {
                    var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
                    icon.sprite = gifts[i].Icon;
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    Place(icon.rectTransform, row, 0.5f, new Vector2(x + IconSize * 0.5f, 0f), new Vector2(IconSize, IconSize));
                    x += IconSize + IconGap;
                }
                labels[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                labels[i].rectTransform.anchoredPosition = new Vector2(x, 0f);
                labels[i].rectTransform.sizeDelta = new Vector2(widths[i] + 8f, 40f);
                x += widths[i] + GiftGap;
            }
            return row.GetComponent<CanvasGroup>();
        }

        private static TextMeshProUGUI Line(Transform root, string name, TMP_FontAsset font, float size, float edge, float y, string text)
        {
            TextMeshProUGUI label = CutsceneScreen.Label(root, name, font, size, new Vector2(0.5f, edge), FontStyles.Normal);
            label.rectTransform.anchoredPosition = new Vector2(0f, y);
            label.text = text;
            return label;
        }

        private static void Place(RectTransform rect, Transform parent, float edge, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, edge);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static T Cover<T>(T graphic, Transform root) where T : Graphic
        {
            RectTransform rect = graphic.rectTransform;
            rect.SetParent(root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            graphic.raycastTarget = false;
            return graphic;
        }

        // 가운데는 비고 화면 가장자리로 갈수록 어두워진다
        private static Texture2D Shade()
        {
            const int width = 64, height = 36;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float dx = (x + 0.5f) / width * 2f - 1f, dy = (y + 0.5f) / height * 2f - 1f;
                    float edge = Mathf.InverseLerp(0.55f, 1.35f, Mathf.Sqrt(dx * dx + dy * dy));
                    texture.SetPixel(x, y, new Color(0f, 0f, 0f, 0.7f * edge * edge));
                }
            texture.Apply();
            return texture;
        }
    }
}
