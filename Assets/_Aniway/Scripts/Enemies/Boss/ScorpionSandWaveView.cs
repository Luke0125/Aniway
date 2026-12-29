using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    // 진한 모래 능선이 피격 범위입니다. 붉은 띠와 흐르는 화살표는 파도가 지나갈 길과 방향을 미리 알려 줍니다.
    public sealed class ScorpionSandWaveView : MonoBehaviour
    {
        const int CrestPieces = 9;
        const float ArrowGap = 2f;         // 앞뒤 화살표 사이(m)
        const float ArrowRowHeight = 5f;   // 길의 폭이 이만큼 늘 때마다 화살표를 한 줄 더 놓는다(m)
        const float EdgeGap = 1f;          // 가장자리 줄 사이(m). ArrowGap을 나누어떨어지게 하는 값이어야 흐름이 끊기지 않는다
        const float FlowSpeed = 2.1f;      // 화살표와 줄이 흐르는 빠르기(m/s)
        const float MarkFade = 0.6f;       // 파도 앞과 반대편 벽 앞에서 옅어지는 거리(m)
        const float FadeInSeconds = 0.15f;
        const float MarkAlpha = 0.85f;
        static readonly Color PathColor = new(1f, 0.3f, 0.2f, 0.13f);       // 다른 공격 예고(AttackTelegraph)와 같은 붉은색
        const float WholeRoomAlpha = 0.07f;                                // 방 전체를 쓸 때는 화면이 붉게 덮이지 않게 옅게
        readonly List<SpriteRenderer> _marks = new();
        ScorpionSandWaveData _data;
        SpriteRenderer _path;
        int _arrowRows, _arrowColumns, _edgeColumns;
        float _flow;
        Transform[] _ridges;
        FrameFx _frontArt;
        SpriteRenderer _crest;
        Vector2 _crestSize;
        Transform _front;
        SpriteRenderer _frontRenderer;
        Vector2 _ridgeUnit;
        Sprite _sprite;
        float _span, _length, _thickness;

        internal static ScorpionSandWaveView Create(Transform room, ScorpionSandWaveData data)
        {
            Sprite ridge = data.RidgeSprite;
            FrameFx frontArt = data.FrontArt;
            var root = new GameObject("모래 파도");
            root.transform.SetParent(room, false);
            var view = root.AddComponent<ScorpionSandWaveView>();
            view._data = data;
            view._sprite = data.GrainSprite;
            view._path = view.Piece("지나갈 길", PathColor, -2).GetComponent<SpriteRenderer>();
            view._front = view.Piece("파면", new Color(0.69f, 0.40f, 0.14f, 0.60f), -2);
            view._frontRenderer = view._front.GetComponent<SpriteRenderer>();
            view._frontArt = frontArt;
            if (frontArt != null)
            {
                view._crest = view.Piece("모래 파도 이펙트", Color.white, -1).GetComponent<SpriteRenderer>();
                view._crest.sprite = frontArt.FrameAt(0f);
                view._crest.drawMode = SpriteDrawMode.Tiled;
            }
            else
            {
                view._ridgeUnit = ridge.bounds.size;
                view._ridges = new Transform[CrestPieces];
                for (int i = 0; i < view._ridges.Length; i++)
                {
                    view._ridges[i] = view.Piece("능선", Color.white, -1);
                    view._ridges[i].GetComponent<SpriteRenderer>().sprite = ridge;
                    view._ridges[i].localRotation = Quaternion.Euler(0, 0, -90f);
                }
            }
            root.SetActive(false);
            return view;
        }

        Transform Piece(string label, Color color, int order)
        {
            var item = new GameObject(label);
            item.transform.SetParent(transform, false);
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = _sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return item.transform;
        }

        internal void Begin(Vector2 origin, Vector2 direction, float span, float length, float thickness)
        {
            transform.SetPositionAndRotation(origin, Quaternion.Euler(0, 0, MathUtil.AngleOf(direction)));
            _span = span;
            _length = length;
            _thickness = thickness;
            _flow = 0f;
            PrepareMarks();
            if (_crest != null) FitCrest();
            gameObject.SetActive(true);
            Draw(0f, 0f, true);
        }

        /// <summary>그림을 늘리지 않는다. 위아래 끝(그림의 테두리)은 그대로 두고, 가운데 물결만 길이에 맞는 수만큼 되풀이한다.</summary>
        void FitCrest()
        {
            Sprite art = _frontArt.FrameAt(0f);
            float ends = (art.border.y + art.border.w) / art.pixelsPerUnit;
            float wave = art.rect.height / art.pixelsPerUnit - ends;
            int repeats = Mathf.Max(1, Mathf.RoundToInt((_length - ends) / wave));
            _crestSize = new Vector2(art.rect.width / art.pixelsPerUnit, ends + wave * repeats);
            _crest.transform.localScale = new Vector3(1f, _length / _crestSize.y, 1f);
        }

        /// <summary>길의 크기에 맞는 수만큼 화살표와 가장자리 줄을 준비한다. 한 번 만든 것은 다음 파도에서 다시 쓴다.</summary>
        void PrepareMarks()
        {
            _arrowRows = _data.PathArrow != null ? Mathf.Max(1, Mathf.FloorToInt(_length / ArrowRowHeight)) : 0;
            _arrowColumns = Mathf.CeilToInt(_span / ArrowGap);
            _edgeColumns = _data.PathEdge != null ? Mathf.CeilToInt(_span / EdgeGap) : 0;
            int arrows = _arrowRows * _arrowColumns, count = arrows + _edgeColumns * 2;
            while (_marks.Count < count) _marks.Add(Piece("길 표시", Color.white, -1).GetComponent<SpriteRenderer>());
            for (int i = 0; i < _marks.Count; i++)
            {
                _marks[i].enabled = i < count;
                _marks[i].sprite = i < arrows ? _data.PathArrow : _data.PathEdge;
            }
        }

        /// <summary>파도 앞에 남은 길. 파도가 나아가면 그만큼 줄어든다.</summary>
        void DrawPath(float distance, float show)
        {
            float from = distance + _thickness * 0.5f, left = Mathf.Max(0f, _span - from);
            Place(_path.transform, from + left * 0.5f, 0f, left, _length, _sprite.bounds.size);
            Color band = PathColor;
            band.a = (_length < ArrowRowHeight * 2f ? PathColor.a : WholeRoomAlpha) * show;
            _path.color = band;
            _flow = Mathf.Repeat(_flow + Time.deltaTime * FlowSpeed, ArrowGap);
            int next = 0;
            for (int row = 0; row < _arrowRows; row++)
                for (int i = 0; i < _arrowColumns; i++)
                    PlaceMark(_marks[next++], i * ArrowGap + _flow, ((row + 0.5f) / _arrowRows - 0.5f) * _length, from, show);
            float edge = _length * 0.5f - 0.06f;   // 줄이 띠의 바깥으로 나가지 않게 줄 두께의 절반만큼 안쪽
            float edgeFlow = Mathf.Repeat(_flow, EdgeGap);
            for (int i = 0; i < _edgeColumns; i++)
            {
                PlaceMark(_marks[next++], i * EdgeGap + edgeFlow, edge, from, show);
                PlaceMark(_marks[next++], i * EdgeGap + edgeFlow, -edge, from, show);
            }
        }

        // 그림은 늘리지 않고 자리만 옮긴다. 능선 그림(앞으로 0.75m)에 닿기 전에 사라진다.
        void PlaceMark(SpriteRenderer mark, float x, float y, float from, float show)
        {
            float ahead = Mathf.Min(x - from - 0.7f, _span - 0.3f - x) / MarkFade;
            mark.enabled = ahead > 0f;
            if (ahead <= 0f) return;
            mark.color = new Color(1f, 1f, 1f, Mathf.Clamp01(ahead) * MarkAlpha * show);
            mark.transform.localPosition = new Vector3(x, y, 0f);
        }

        internal void Draw(float distance, float elapsed, bool warning)
        {
            float pulse = warning ? 0.78f + 0.22f * Mathf.Sin(elapsed * 14f) : 1f;
            float width = _thickness * pulse;
            Place(_front, distance, 0, width, _length, _sprite.bounds.size);
            if (_crest != null)
            {
                // 능선이 움직일 때는 바탕을 옅게 남겨 연기와 판정 폭이 함께 보이게 합니다.
                _frontRenderer.color = new Color(0.69f, 0.40f, 0.14f, warning ? 0.60f : 0.24f);
                _crest.enabled = !warning;
                if (!warning)
                {
                    _crest.sprite = _frontArt.FrameAt(elapsed);
                    _crest.size = _crestSize;
                    _crest.transform.localPosition = new Vector3(distance, 0f, 0f);
                }
            }
            else DrawRidges(distance, width, elapsed);
            DrawPath(distance, warning ? Mathf.Clamp01(elapsed / FadeInSeconds) : 1f);
        }

        void DrawRidges(float distance, float width, float elapsed)
        {
            float step = _length / CrestPieces;
            for (int i = 0; i < _ridges.Length; i++)
            {
                float edge = (i + 0.5f) * step - _length * 0.5f;
                float offset = Mathf.Sin(i * 2.1f + elapsed * 8f) * width * 0.14f;
                Place(_ridges[i], distance + offset, edge, step * 2.1f, width * 3.5f, _ridgeUnit);
            }
        }

        static void Place(Transform part, float x, float y, float width, float height, Vector2 spriteSize)
        {
            part.localPosition = new Vector3(x, y, 0f);
            part.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1f);
        }
    }
}
