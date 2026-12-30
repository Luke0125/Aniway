using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>코드로 만드는 창의 글자와 줄. 창에 이미 있는 글자를 복사하므로 글꼴이 같다.</summary>
    internal static class UiLabels
    {
        private const float SmallestSize = 0.65f;

        /// <summary>source와 같은 글꼴의 한 줄 글자. 폭을 넘으면 글자를 줄이고(최대 35%), 제목용 테두리는 뺀다.</summary>
        public static TMP_Text Copy(TMP_Text source, Transform parent, Vector2 position, Vector2 size, float fontSize, Color color,
            TextAlignmentOptions alignment, bool bold = true)
        {
            TMP_Text text = Object.Instantiate(source, parent);
            text.name = "Label";
            text.gameObject.SetActive(true);   // 복사한 글자는 원본이 숨어 있으면 같이 숨은 채로 생긴다
            text.fontSharedMaterial = text.font.material;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSize = fontSize;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = fontSize * SmallestSize;
            text.enableAutoSizing = true;
            text.raycastTarget = false;
            Place(text.rectTransform, position, size);
            return text;
        }

        /// <summary>번역한 글이 칸보다 길면 들어갈 때까지 글자를 줄인다(최대 35%). 한국어는 칸에 맞춰 적혀 있으므로 건드리지 않는다.</summary>
        public static void FitTranslated(TMP_Text text)
        {
            if (Words.Language == GameLanguage.Korean || text.enableAutoSizing) return;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = text.fontSize * SmallestSize;
            text.enableAutoSizing = true;
        }

        /// <summary>번역한 이름표가 한국어보다 길면 글자 칸과 그 밑의 판을 함께 넓힌다. margin은 글자 양옆에 남길 자리를 더한 값.</summary>
        public static void WidenPlate(TMP_Text label, RectTransform plate, float margin)
        {
            if (Words.Language == GameLanguage.Korean) return;
            float extra = label.GetPreferredValues(label.text).x + margin - label.rectTransform.sizeDelta.x;
            if (extra <= 0f) return;
            label.rectTransform.sizeDelta += new Vector2(extra, 0f);
            plate.sizeDelta += new Vector2(extra, 0f);
        }

        /// <summary>그림 없는 색 면 하나(구분선).</summary>
        public static Image Fill(Transform parent, Vector2 position, Vector2 size, Color color)
        {
            Image image = Picture(parent, position, size);
            image.color = color;
            return image;
        }

        /// <summary>그림 칸 하나. 그림의 비율을 지킨다.</summary>
        public static Image Picture(Transform parent, Vector2 position, Vector2 size)
        {
            var child = new GameObject("Picture", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            child.transform.SetParent(parent, false);
            var image = child.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            Place(image.rectTransform, position, size);
            return image;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
