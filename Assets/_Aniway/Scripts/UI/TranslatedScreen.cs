using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>씬의 맨 위 오브젝트 하나, 또는 프리팹으로 만든 창 하나에 미리 들어 있는 글과 그림.
    /// 적혀 있던 한국어와 원래 모습을 기억해 두고, Show를 부를 때마다 지금 언어로 다시 보인다. 한국어로 돌아오면 처음과 똑같다.</summary>
    internal sealed class TranslatedScreen
    {
        private readonly GameObject _root;
        private readonly List<TranslatedLabel> _labels = new List<TranslatedLabel>();
        private readonly List<TranslatedPicture> _pictures = new List<TranslatedPicture>();   // 지금 번역한 글로 바꿔 놓은 그림

        internal TranslatedScreen(GameObject root)
        {
            _root = root;
            foreach (TextMeshProUGUI text in root.GetComponentsInChildren<TextMeshProUGUI>(true)) _labels.Add(new TranslatedLabel(text));
        }

        internal bool IsDestroyed => _root == null;

        internal void Show()
        {
            foreach (TranslatedLabel label in _labels) label.Show();
            foreach (TranslatedPicture picture in _pictures) picture.Restore();
            _pictures.Clear();
            if (Words.Language != GameLanguage.Korean) RedrawPictures();
        }

        // 글자가 그려져 있는 그림을 찾아 번역한 글로 바꾼다
        private void RedrawPictures()
        {
            var drawn = Resources.Load<WordPictures>(WordPictures.ResourceName);
            if (drawn == null) return;
            foreach (Image image in _root.GetComponentsInChildren<Image>(true))
                foreach (WordPictures.Entry entry in drawn.Entries)
                    if (image.sprite != null && image.sprite == entry.Korean)
                    {
                        _pictures.Add(new TranslatedPicture(image, entry, drawn.Font));
                        break;
                    }
        }
    }
}
