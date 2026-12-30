using TMPro;

namespace AniWay
{
    /// <summary>씬이나 프리팹에 있는 글자 하나. 적혀 있던 한국어를 기억해 두고 지금 언어로 다시 적는다.
    /// 번역한 글이 칸보다 길면 글자를 줄이고, 한국어로 돌아오면 원래 크기로 되돌린다.
    /// 그사이 게임 코드가 다른 글을 적었거나 크기를 따로 정했으면 그것은 그대로 둔다.</summary>
    internal sealed class TranslatedLabel
    {
        private readonly TMP_Text _text;
        private readonly string _korean;
        private string _shown;                      // 여기서 마지막으로 적은 글
        private float _koreanSize, _smallestSize;   // 여기서 줄어들게 해 두었을 때의 원래 크기와 가장 작은 크기. 아니면 0

        internal TranslatedLabel(TMP_Text text)
        {
            _text = text;
            _korean = _shown = text.text;
        }

        internal void Show()
        {
            if (_text == null) return;
            if (Words.Language == GameLanguage.Korean) RestoreSize();
            else FitSize();
            if (string.IsNullOrEmpty(_korean) || _text.text != _shown) return;
            _shown = Words.TryTranslate(_korean, out string translated) ? translated : _korean;
            _text.text = _shown;
        }

        private void FitSize()
        {
            if (_text.enableAutoSizing) return;   // 이미 칸에 맞춰 줄어드는 글자
            _koreanSize = _text.fontSize;
            UiLabels.FitTranslated(_text);
            _smallestSize = _text.fontSizeMin;
        }

        private void RestoreSize()
        {
            bool fittedHere = _smallestSize > 0f && _text.enableAutoSizing && _text.fontSizeMin == _smallestSize;
            _smallestSize = 0f;
            if (!fittedHere) return;
            _text.enableAutoSizing = false;
            _text.fontSize = _koreanSize;
        }
    }
}
