using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>큰 이름 카드: 어두운 바탕 위에 작은 글 한 줄, 큰 이름, 자라나는 줄. 보스 등장(왼쪽)과 스테이지 시작(가운데)이 같은 모양을 쓴다.
    /// 그림 파일 없이 코드로 만들고 클릭을 막지 않는다. 언제 얼마나 보일지는 쓰는 쪽이 Draw로 정한다.</summary>
    internal sealed class TitleCard : IDisposable
    {
        private const float Slide = 46f;
        private const float TextLeft = 150f;
        private const float SmallHeight = 96f, LineHeight = -78f;
        private const float OneLineWidth = 1000f, TwoLineWidth = 860f;   // 두 줄로 쓸 때는 오른쪽에 선 보스와 닿지 않게 더 좁게
        private const float HalfLine = 62f;
        // 맵마다 작은 글과 줄의 색(StageMap의 번호 순서): 실험실 청록 · 늪 연두 · 사막 모래 · 숲 새잎 · 설산 얼음
        private static readonly Color32[] MapColors =
        {
            new Color32(126, 226, 232, 255), new Color32(188, 222, 142, 255), new Color32(240, 196, 122, 255), new Color32(203, 224, 139, 255),
            new Color32(184, 216, 255, 255)
        };

        private readonly bool _centered;
        private readonly float _lineWidth;
        private readonly RectTransform _card, _line;
        private readonly TextMeshProUGUI _small, _big;
        private readonly CanvasGroup _group;
        private readonly Texture2D _shade;
        private readonly float _y;

        /// <param name="centered">참이면 화면 가운데, 거짓이면 왼쪽 끝에 붙여 왼쪽부터 쓴다</param>
        /// <param name="y">화면 가운데에서 위로 떨어진 거리(1080p 기준 px)</param>
        /// <param name="note">줄 아래 덧붙이는 글. null이면 없다</param>
        internal TitleCard(Transform parent, bool centered, float y, int stage, Func<string> small, Func<string> big, Func<string> note, TMP_FontAsset font)
        {
            _centered = centered;
            _y = y;
            _lineWidth = centered ? 420f : 560f;
            float side = centered ? 0.5f : 0f;
            _card = new GameObject("Title card", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            Place(_card, parent, new Vector2(side, 0.5f), new Vector2(side, 0.5f), new Vector2(0f, y), centered ? new Vector2(1920f, 460f) : new Vector2(1240f, 380f));
            _group = _card.GetComponent<CanvasGroup>();
            _group.blocksRaycasts = _group.interactable = false;
            _card.SetAsFirstSibling();   // 같은 캔버스의 다른 판(Tab 요약 등)을 가리지 않게

            _shade = Shade(centered);
            var shade = new GameObject("Shade", typeof(RectTransform)).AddComponent<RawImage>();
            float spare = centered ? 0f : Slide;   // 왼쪽에서 밀려 들어오는 동안 화면 끝에 틈이 보이지 않게 더 넓게
            Place(shade.rectTransform, _card, Vector2.zero, Vector2.zero, new Vector2(-spare, 0f), Vector2.zero);
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.sizeDelta = new Vector2(spare, 0f);
            shade.texture = _shade;
            shade.raycastTarget = false;

            Color accent = MapColors[(int)StageRoute.Of(stage)];
            _small = Text("Small", font, 34f, small, new Vector2(TextLeft, SmallHeight));
            _small.color = accent;
            _big = Text("Big", font, 104f, big, new Vector2(TextLeft - 6f, 10f));   // 큰 글자는 왼쪽 여백이 있어 줄과 맞추려고 조금 당긴다

            var bar = new GameObject("Line", typeof(RectTransform)).AddComponent<Image>();
            bar.color = accent;
            bar.raycastTarget = false;
            if (note != null) Text("Note", font, 30f, note, new Vector2(TextLeft, -116f));
            _line = bar.rectTransform;
            Place(_line, _card, new Vector2(side, 0.5f), new Vector2(side, 0.5f), new Vector2(centered ? 0f : TextLeft, LineHeight), new Vector2(0f, 6f));
            if (!centered) ScreenWords.Keep(_card, SpreadForLongName);
            Draw(0f, 0f);
        }

        // 한 줄에 안 들어가는 긴 이름(영어)은 두 줄로 쓰고, 위의 작은 글과 아래의 줄을 반 줄씩 벌린다
        private void SpreadForLongName()
        {
            bool twoLines = _big.GetPreferredValues(_big.text).x > OneLineWidth;
            float away = twoLines ? HalfLine : 0f;
            _big.rectTransform.sizeDelta = new Vector2(twoLines ? TwoLineWidth : OneLineWidth, _big.rectTransform.sizeDelta.y);
            _small.rectTransform.anchoredPosition = new Vector2(TextLeft, SmallHeight + away);
            _line.anchoredPosition = new Vector2(TextLeft, LineHeight - away);
        }

        /// <param name="shown">보이는 정도(0~1)</param>
        /// <param name="since">나타나기 시작한 뒤의 시간(초). 밀려 들어오는 것과 줄이 자라는 것에 쓴다</param>
        internal void Draw(float shown, float since)
        {
            _group.alpha = shown;
            float slide = _centered ? 0f : -Slide * (1f - Ease(since / 0.3f));
            _card.anchoredPosition = new Vector2(slide, _y);
            _line.sizeDelta = new Vector2(_lineWidth * Ease((since - 0.1f) / 0.4f), _line.sizeDelta.y);
        }

        public void Dispose()
        {
            if (_card != null) Object.Destroy(_card.gameObject);
            if (_shade != null) Object.Destroy(_shade);
        }

        internal static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

        private TextMeshProUGUI Text(string name, TMP_FontAsset font, float size, Func<string> words, Vector2 position)
        {
            float side = _centered ? 0.5f : 0f;
            TextMeshProUGUI label = CutsceneScreen.Label(_card, name, font, size, new Vector2(side, 0.5f),
                size > 50f ? FontStyles.Bold : FontStyles.Normal);
            label.rectTransform.pivot = new Vector2(side, 0.5f);
            label.rectTransform.anchoredPosition = _centered ? new Vector2(0f, position.y) : position;
            label.rectTransform.sizeDelta = new Vector2(OneLineWidth, size * 1.5f);
            label.alignment = _centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            ScreenWords.Keep(label, () => label.text = words());
            return label;
        }

        private static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // 글자 뒤가 어둡고 끝으로 갈수록 투명해지는 바탕. 왼쪽 카드는 왼쪽이, 가운데 카드는 가운데가 어둡다
        private static Texture2D Shade(bool centered)
        {
            const int width = 64, height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float across = x / (width - 1f);
                    float edge = Mathf.Sin((y + 0.5f) / height * Mathf.PI);
                    float strength = centered
                        ? 0.62f * Ease(Mathf.Sin(across * Mathf.PI)) * Ease(edge)
                        : 0.72f * (1f - Ease(Mathf.InverseLerp(0.35f, 1f, across))) * Mathf.Clamp01(edge * 1.6f);
                    texture.SetPixel(x, y, new Color(0f, 0f, 0f, strength));
                }
            texture.Apply();
            return texture;
        }
    }
}
