using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>작별 장면의 화면 틀: 위아래 검은 띠, 가장자리의 어둠, 제목과 받은 것, 건너뛰기 안내, 장면을 여닫는 검은 막.
    /// 그림 파일 없이 코드로 만든다. 언제 얼마나 보일지는 장면이 정한다.</summary>
    internal sealed class FarewellScreen : IDisposable
    {
        private const float BarHeight = 96f;           // 1080p 기준 px
        private const float IconSize = 48f, IconGap = 12f, GiftGap = 52f;

        private readonly GameObject _overlay;
        private readonly CanvasGroup _curtain, _gifts;
        private readonly Texture2D _shade;
        private readonly TextMeshProUGUI _title, _skipHint;

        internal FarewellScreen(string title, Color accent, TMP_FontAsset font, params (Sprite Icon, string Text)[] gifts)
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
            CutsceneScreen.Bar(root, "Top bar", 1f).sizeDelta = new Vector2(0f, BarHeight);
            CutsceneScreen.Bar(root, "Bottom bar", 0f).sizeDelta = new Vector2(0f, BarHeight);

            _title = CutsceneScreen.Label(root, "Title", font, 28f, new Vector2(0.5f, 1f), FontStyles.Normal);
            _title.rectTransform.anchoredPosition = new Vector2(0f, -BarHeight * 0.5f);
            _title.color = accent;
            _title.text = title;
            _gifts = Gifts(root, font, accent, gifts);
            _skipHint = CutsceneScreen.CreateSkipHint(root, font);
            _skipHint.alignment = TextAlignmentOptions.MidlineRight;       // 받은 것과 같은 높이에
            _skipHint.rectTransform.anchorMin = _skipHint.rectTransform.anchorMax = new Vector2(0.97f, 0f);
            _skipHint.rectTransform.pivot = new Vector2(1f, 0.5f);
            _skipHint.rectTransform.anchoredPosition = new Vector2(0f, BarHeight * 0.5f);
            _skipHint.enabled = false;

            var black = Cover(new GameObject("Black", typeof(RectTransform)).AddComponent<Image>(), root);
            black.color = Color.black;
            _curtain = black.gameObject.AddComponent<CanvasGroup>();
            _curtain.blocksRaycasts = false;
            Draw(0f, 0f);
        }

        /// <summary>검은 막의 진하기(0 = 장면이 보인다, 1 = 온통 검다).</summary>
        internal void SetCurtain(float alpha) => _curtain.alpha = alpha;

        internal void ShowSkipHint(bool on) => _skipHint.enabled = on;

        /// <summary>위의 제목과 아래의 받은 것이 보이는 정도(0~1).</summary>
        internal void Draw(float title, float gifts)
        {
            _title.alpha = title;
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
            Place(row, root, 0f, new Vector2(0f, BarHeight * 0.5f), new Vector2(0f, IconSize));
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

        private static void Place(RectTransform rect, Transform parent, float edge, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, edge);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>화면 전체를 덮게 늘린다. 클릭은 받지 않는다.</summary>
        internal static T Cover<T>(T graphic, Transform root) where T : Graphic
        {
            RectTransform rect = graphic.rectTransform;
            rect.SetParent(root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            graphic.raycastTarget = false;
            return graphic;
        }

        /// <summary>가운데는 비고 화면 가장자리로 갈수록 어두워지는 그림. 쓴 쪽이 치울 때 없앤다.</summary>
        internal static Texture2D Shade()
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
