using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>한국어가 그려져 있던 그림 하나를, 글자를 지운 그림과 그 위에 얹은 번역한 글로 바꿔 놓은 것. Restore로 원래 그림을 되돌린다.</summary>
    internal sealed class TranslatedPicture
    {
        private readonly Image _image;
        private readonly Sprite _korean;
        private readonly bool _hidden;   // 글자뿐인 그림이라 꺼 두었는가
        private readonly TMP_Text[] _lines;

        internal TranslatedPicture(Image image, WordPictures.Entry entry, TMP_FontAsset font)
        {
            _image = image;
            _korean = entry.Korean;
            Rect picture = entry.Korean.rect;
            float scale = image.rectTransform.rect.width / picture.width;   // 화면의 크기 ÷ 그림의 크기
            _hidden = image.enabled && entry.Blank == null;
            image.sprite = entry.Blank;
            if (_hidden) image.enabled = false;
            _lines = new TMP_Text[entry.Lines.Length];
            for (int i = _lines.Length - 1; i >= 0; i--) _lines[i] = CreateLine(image.transform, entry.Lines[i], picture, scale, font);
        }

        internal void Restore()
        {
            if (_image == null) return;
            _image.sprite = _korean;
            if (_hidden) _image.enabled = true;
            foreach (TMP_Text line in _lines) Object.Destroy(line.gameObject);
        }

        private static TMP_Text CreateLine(Transform parent, WordPictures.Line line, Rect picture, float scale, TMP_FontAsset font)
        {
            var text = new GameObject("Words", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            RectTransform rect = text.rectTransform;
            rect.SetParent(parent, false);
            rect.SetAsFirstSibling();   // 그림 바로 위, 그림에 딸린 다른 것들의 아래(그림에 그려져 있던 글자와 같은 자리)
            rect.anchorMin = new Vector2(line.Area.xMin / picture.width, 1f - line.Area.yMax / picture.height);
            rect.anchorMax = new Vector2(line.Area.xMax / picture.width, 1f - line.Area.yMin / picture.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            text.font = font;
            text.fontSize = line.Size * scale;
            text.fontStyle = FontStyles.Bold;
            text.color = line.Color;
            text.alignment = line.Alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = Words.Of(line.Text);
            UiLabels.FitTranslated(text);
            return text;
        }
    }
}
