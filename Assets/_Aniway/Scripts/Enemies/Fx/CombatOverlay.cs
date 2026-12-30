using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>전투 표시 화면: 머리 위 막대·피해 숫자·짧은 낱말을 그리는 캔버스. 처음 부를 때 저절로 생기고 씬과 함께 사라진다.
    /// 게임 카메라가 세계와 함께 그린다(Screen Space - Camera) → 세계가 보이는 창에는 막대도 함께 보인다. 세계의 그림보다는 위, HUD와 메뉴보다는 아래다.
    /// 쓰는 법: 매 프레임 LateUpdate에서 Get(카메라)을 받아 Frame·Fill·Number·Word를 부른다. 부른 프레임에만 보이고, 부르지 않으면 사라진다.
    /// 그림은 한 장의 시트에서 잘라 메시 하나로 모아 한 번에 그리고, 낱말(TextMeshPro)은 만들어 둔 것을 다시 쓴다.
    /// 좌표는 화면 픽셀(왼쪽 아래가 0). 그림은 정수배로만 키우고 자리도 픽셀에 맞춰서 흐려지지 않는다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]   // 직접 만든 Graphic에는 저절로 붙지 않는다. 없으면 에디터에서 오류 없이 아무것도 안 그린다
    [DefaultExecutionOrder(2000)]   // 그리는 쪽(EnemyHpBars 1100 등)의 LateUpdate가 모두 끝난 뒤에 모은다
    internal sealed class CombatOverlay : MaskableGraphic
    {
        const int SortingOrder = 5000;        // 세계의 그림 중 맨 위(출구 안내 화살표 2100보다 위). HUD와 메뉴는 카메라가 다 그린 뒤에 얹힌다
        const float PlaneDistance = 1f;       // 카메라 앞 1m = 카메라(z −10)와 세계(z 0) 사이
        const float ArtPixelsPerMeter = 48f;  // 게임 그림: 1m = 48픽셀

        struct Quad
        {
            public Rect Area;    // 화면 픽셀
            public Rect Uv;
            public Color32 Color;
        }

        static CombatOverlay _instance;
        static bool _missing;                 // 그림 데이터가 없다는 알림은 한 번만 남긴다
        static readonly int[] Places = new int[6];

        readonly List<Quad> _quads = new List<Quad>();
        readonly List<TextMeshProUGUI> _words = new List<TextMeshProUGUI>();
        CombatDisplayData _data;
        Canvas _screen;                       // 이 표시만 담는 캔버스
        RawImage _edge;                       // 화면 가장자리 경고(막대·숫자보다 아래)
        int _usedWords;
        int _frame = -1;                      // 마지막으로 그림을 받은 프레임
        bool _edgeUsed, _hadQuads;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _missing = false;
        }

        internal CombatDisplayData Data => _data;
        public override Texture mainTexture => _data != null && _data.White != null ? _data.White.texture : s_WhiteTexture;

        /// <summary>이번 프레임에 그릴 전투 표시 화면. cam = 게임 화면을 비추는 카메라.
        /// 그림 데이터가 없으면 null(표시만 안 보이고 게임은 그대로 돌아간다).</summary>
        internal static CombatOverlay Get(Camera cam)
        {
            if (_instance == null)
            {
                if (_missing) return null;
                CombatDisplayData data = CombatDisplayData.Load();
                if (data == null || !data.IsReady)
                {
                    _missing = true;
                    string why = data == null ? "Resources 폴더에서 CombatDisplayData를 읽지 못해" :
                        $"전투 표시 데이터의 {data.EmptySlot} 그림이 비어 있어(그림이 여러 칸으로 잘려 있는지 확인)";
                    Debug.LogError($"CombatOverlay: {why} 머리 위 막대와 피해 숫자를 그리지 못합니다.", data);
                    return null;
                }
                _instance = Create(data, cam);
            }
            if (_instance._screen.worldCamera != cam) _instance._screen.worldCamera = cam;
            _instance.StartFrame();
            return _instance;
        }

        static CombatOverlay Create(CombatDisplayData data, Camera cam)
        {
            var root = new GameObject("[전투 표시]", typeof(RectTransform), typeof(Canvas));
            var overlay = root.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceCamera;
            overlay.worldCamera = cam;
            overlay.planeDistance = PlaneDistance;
            overlay.sortingOrder = SortingOrder;
            overlay.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 |
                AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;   // TextMeshPro가 쓰는 칸

            var edge = new GameObject("화면 가장자리 경고", typeof(RectTransform)).AddComponent<RawImage>();
            Stretch(edge.rectTransform, root.transform);
            edge.raycastTarget = false;
            edge.enabled = false;

            var graphic = new GameObject("막대와 숫자", typeof(RectTransform)).AddComponent<CombatOverlay>();
            Stretch(graphic.rectTransform, root.transform);
            graphic.raycastTarget = false;
            graphic._data = data;
            graphic._screen = overlay;
            graphic._edge = edge;
            graphic.SetAllDirty();
            return graphic;
        }

        // 캔버스를 꽉 채우고 왼쪽 아래를 (0, 0)으로 → 안쪽 좌표가 화면 픽셀과 같아진다
        static void Stretch(RectTransform rect, Transform parent)
        {
            rect.SetParent(parent, false);
            rect.pivot = Vector2.zero;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>그림 1픽셀을 화면 몇 픽셀로 그리나. 1080p 게임 화면이면 2(1m = 96픽셀 ÷ 48).
        /// 정수로 맞춰야 픽셀 크기가 고르다. lean만큼 큰 쪽으로 기울여 반올림한다(숫자는 작은 화면에서도 읽히게).</summary>
        internal static int PixelSize(Camera cam, float lean = 0f) =>
            Mathf.Max(1, Mathf.RoundToInt(DebugGui.PixelsPerMeter(cam) / ArtPixelsPerMeter + lean));

        // 이번 프레임의 첫 부름이면 지난 프레임에 그린 것을 비운다
        void StartFrame()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            _quads.Clear();
            _usedWords = 0;
            _edgeUsed = false;
        }

        void LateUpdate()
        {
            StartFrame();   // 이번 프레임에 아무도 그리지 않았으면 비운다
            for (int i = _usedWords; i < _words.Count; i++)
                if (_words[i].enabled) _words[i].enabled = false;
            if (_edge.enabled != _edgeUsed) _edge.enabled = _edgeUsed;
            if (_quads.Count > 0 || _hadQuads) SetVerticesDirty();
            _hadQuads = _quads.Count > 0;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (Quad quad in _quads)
            {
                int first = mesh.currentVertCount;
                Rect a = quad.Area, uv = quad.Uv;
                mesh.AddVert(new Vector3(a.xMin, a.yMin), quad.Color, new Vector2(uv.xMin, uv.yMin));
                mesh.AddVert(new Vector3(a.xMin, a.yMax), quad.Color, new Vector2(uv.xMin, uv.yMax));
                mesh.AddVert(new Vector3(a.xMax, a.yMax), quad.Color, new Vector2(uv.xMax, uv.yMax));
                mesh.AddVert(new Vector3(a.xMax, a.yMin), quad.Color, new Vector2(uv.xMax, uv.yMin));
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first + 2, first + 3, first);
            }
        }

        // ── 그리기 ──

        /// <summary>막대 틀이 차지하는 자리. center = 홈의 가운데, cells = 홈의 가로 칸 수(그림 픽셀).</summary>
        internal static Rect FrameArea(Sprite frame, Vector2 center, int cells, int pixel)
        {
            Vector4 border = frame.border;   // x 왼쪽, y 아래, z 오른쪽, w 위
            float groove = frame.rect.height - border.y - border.w;
            float x = Mathf.Round(center.x - cells * pixel * 0.5f) - border.x * pixel;
            float y = Mathf.Round(center.y - groove * pixel * 0.5f) - border.y * pixel;
            return new Rect(x, y, (cells + border.x + border.z) * pixel, frame.rect.height * pixel);
        }

        /// <summary>막대 틀 하나. 양끝 장식은 그대로 두고 가운데만 늘린다. 돌려주는 값 = HP가 차는 홈의 자리.</summary>
        internal Rect Frame(Sprite frame, Vector2 center, int cells, int pixel, Color tint)
        {
            Rect area = FrameArea(frame, center, cells, pixel);
            Vector4 border = frame.border;
            float left = border.x * pixel, right = border.z * pixel, middle = cells * pixel;
            float width = frame.rect.width;
            Add(frame, 0f, border.x, new Rect(area.x, area.y, left, area.height), tint);
            Add(frame, border.x, width - border.z, new Rect(area.x + left, area.y, middle, area.height), tint);
            Add(frame, width - border.z, width, new Rect(area.x + left + middle, area.y, right, area.height), tint);
            return new Rect(area.x + left, area.y + border.y * pixel, middle, area.height - (border.y + border.w) * pixel);
        }

        /// <summary>홈의 from~to(0~1)를 채운다. 길이는 그림 픽셀 단위로 맞추고, 남은 것이 있으면 적어도 한 칸은 보인다.</summary>
        internal void Fill(Rect groove, Sprite fill, float from, float to, int pixel, Color color)
        {
            int cells = Mathf.RoundToInt(groove.width / pixel);
            int start = Mathf.RoundToInt(Mathf.Clamp01(from) * cells), end = Mathf.RoundToInt(Mathf.Clamp01(to) * cells);
            if (to > from && end == start && start == 0) end = 1;
            if (end <= start) return;
            Add(fill, 0f, fill.rect.width, new Rect(groove.x + start * pixel, groove.y, (end - start) * pixel, groove.height), color);
        }

        /// <summary>홈을 가로지르는 흰 눈금. 위아래로 한 칸씩 더 나온다.</summary>
        internal void Notch(Rect groove, float ratio, int pixel, Color color)
        {
            float x = groove.x + Mathf.Round(groove.width / pixel * ratio) * pixel;
            Add(_data.White, 0f, _data.White.rect.width, new Rect(x, groove.y - pixel, pixel, groove.height + 2f * pixel), color);
        }

        /// <summary>표식 하나를 왼쪽 가운데가 at에 오게 그린다. 돌려주는 값 = 오른쪽 끝 x.</summary>
        internal float Mark(Sprite mark, Vector2 at, int pixel, Color color)
        {
            Vector2 size = mark.rect.size * pixel;
            Add(mark, 0f, mark.rect.width, new Rect(Mathf.Round(at.x), Mathf.Round(at.y - size.y * 0.5f), size.x, size.y), color);
            return Mathf.Round(at.x) + size.x;
        }

        /// <summary>숫자를 center 가운데에 그린다. mark가 있으면 숫자 왼쪽에 붙인다. pixel은 튀는 동안 정수가 아닐 수 있다.</summary>
        internal void Number(int value, Sprite[] digits, Vector2 center, float pixel, Color color, Sprite mark = null)
        {
            value = Mathf.Abs(value);
            int count = 0;
            do
            {
                Places[count++] = value % 10;
                value /= 10;
            }
            while (value > 0 && count < Places.Length);

            // 이웃한 숫자는 테두리 한 칸을 같이 쓴다
            float cells = 1f;
            for (int i = 0; i < count; i++) cells += digits[Places[i]].rect.width - 1f;
            float gap = mark != null ? mark.rect.width + 1f : 0f;
            float height = digits[0].rect.height;
            float x = Mathf.Round(center.x - (cells + gap) * pixel * 0.5f), y = Mathf.Round(center.y - height * pixel * 0.5f);
            if (mark != null)
            {
                float markY = y + Mathf.Round((height - mark.rect.height) * 0.5f) * pixel;
                Add(mark, 0f, mark.rect.width, new Rect(x, markY, mark.rect.width * pixel, mark.rect.height * pixel), color);
                x += gap * pixel;
            }
            for (int i = count - 1; i >= 0; i--)
            {
                Sprite digit = digits[Places[i]];
                Add(digit, 0f, digit.rect.width, new Rect(x, y, digit.rect.width * pixel, digit.rect.height * pixel), color);
                x += (digit.rect.width - 1f) * pixel;
            }
        }

        /// <summary>짧은 낱말. size는 1080p 기준 픽셀. leftAligned면 at이 글자의 왼쪽 가운데, 아니면 한가운데.</summary>
        internal void Word(string text, Vector2 at, float size, Color color, bool leftAligned = false)
        {
            TextMeshProUGUI word = NextWord(text);
            if (word == null) return;
            word.fontSize = size * DebugGui.Scale;
            word.color = color;
            word.alignment = leftAligned ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            RectTransform rect = word.rectTransform;
            rect.pivot = new Vector2(leftAligned ? 0f : 0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
            if (!word.enabled) word.enabled = true;
        }

        /// <summary>화면 가장자리 그림을 color로 물들여 깐다(막대·숫자보다 아래).</summary>
        internal void Edge(Texture texture, Color color)
        {
            _edge.texture = texture;
            _edge.color = color;
            _edgeUsed = true;
        }

        // 같은 글자를 보이던 것이 남아 있으면 그것을 먼저 쓴다 → 글자 모양을 다시 만들지 않는다
        TextMeshProUGUI NextWord(string text)
        {
            for (int i = _usedWords; i < _words.Count; i++)
            {
                if (_words[i].text != text) continue;
                TextMeshProUGUI same = _words[i];
                _words[i] = _words[_usedWords];
                _words[_usedWords++] = same;
                return same;
            }
            if (_usedWords == _words.Count)
            {
                if (_data.Font == null) return null;
                _words.Add(NewWord());
            }
            TextMeshProUGUI word = _words[_usedWords++];
            word.text = text;
            return word;
        }

        TextMeshProUGUI NewWord()
        {
            var word = new GameObject("낱말", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            RectTransform rect = word.rectTransform;
            rect.SetParent(transform.parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.sizeDelta = new Vector2(400f, 60f);
            word.font = _data.Font;
            if (_data.FontOutline != null) word.fontSharedMaterial = _data.FontOutline;
            word.textWrappingMode = TextWrappingModes.NoWrap;
            word.overflowMode = TextOverflowModes.Overflow;
            word.raycastTarget = false;
            return word;
        }

        // 그림의 가로 from~to 픽셀(세로는 전부)을 area에 그린다
        void Add(Sprite sprite, float from, float to, Rect area, Color color)
        {
            if (color.a <= 0f || area.width <= 0f) return;
            Rect cut = sprite.packed ? sprite.textureRect : sprite.rect;
            Texture2D sheet = sprite.texture;
            float u = 1f / sheet.width, v = 1f / sheet.height;
            _quads.Add(new Quad
            {
                Area = area,
                Uv = new Rect((cut.x + from) * u, cut.y * v, (to - from) * u, cut.height * v),
                Color = color,
            });
        }
    }
}
