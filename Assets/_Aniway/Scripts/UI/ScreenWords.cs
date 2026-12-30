using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>씬과 프리팹에 미리 적어 둔 글, 그림에 그려 둔 글자를 지금 언어로 바꾼다. 한국어일 때는 아무것도 하지 않는다.
    /// 씬에 있는 것은 씬이 열릴 때 저절로 바뀐다. 실행 중에 프리팹으로 만드는 창은 만든 쪽이 만들자마자 Apply를 부른다.</summary>
    internal static class ScreenWords
    {
        private static WordPictures _pictures;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            _pictures = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;   // 플레이를 여러 번 눌러도 한 번만 등록
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // 씬의 Awake 뒤, Start 앞에 불린다
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Words.Language == GameLanguage.Korean) return;
            foreach (GameObject root in scene.GetRootGameObjects()) Apply(root);
        }

        /// <summary>root 아래의 글과 그림을 지금 언어로 바꾼다. 꺼져 있는 것도 함께.</summary>
        internal static void Apply(GameObject root)
        {
            if (Words.Language == GameLanguage.Korean) return;
            foreach (TextMeshProUGUI text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (text.text != null && Words.TryTranslate(text.text, out string translated)) text.text = translated;
                UiLabels.FitTranslated(text);
            }

            if (_pictures == null) _pictures = Resources.Load<WordPictures>(WordPictures.ResourceName);
            if (_pictures == null) return;
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
                foreach (WordPictures.Entry entry in _pictures.Entries)
                    if (image.sprite != null && image.sprite == entry.Korean)
                    {
                        Redraw(image, entry);
                        break;
                    }
        }

        private static void Redraw(Image image, WordPictures.Entry entry)
        {
            Rect picture = entry.Korean.rect;
            float scale = image.rectTransform.rect.width / picture.width;   // 화면의 크기 ÷ 그림의 크기
            image.sprite = entry.Blank;
            image.enabled &= entry.Blank != null;
            for (int i = entry.Lines.Length - 1; i >= 0; i--) AddLine(image.transform, entry.Lines[i], picture, scale);
        }

        private static void AddLine(Transform parent, WordPictures.Line line, Rect picture, float scale)
        {
            var text = new GameObject("Words", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            RectTransform rect = text.rectTransform;
            rect.SetParent(parent, false);
            rect.SetAsFirstSibling();   // 그림 바로 위, 그림에 딸린 다른 것들의 아래(그림에 그려져 있던 글자와 같은 자리)
            rect.anchorMin = new Vector2(line.Area.xMin / picture.width, 1f - line.Area.yMax / picture.height);
            rect.anchorMax = new Vector2(line.Area.xMax / picture.width, 1f - line.Area.yMin / picture.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            text.font = _pictures.Font;
            text.fontSize = line.Size * scale;
            text.fontStyle = FontStyles.Bold;
            text.color = line.Color;
            text.alignment = line.Alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = Words.Of(line.Text);
            UiLabels.FitTranslated(text);
        }
    }
}
