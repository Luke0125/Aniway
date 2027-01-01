using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>설산에 날리는 눈. 눈송이는 카메라 둘레에만 있고, 화면을 벗어나면 반대쪽으로 다시 들어온다 → 맵이 넓어도 수가 늘지 않는다.
    /// _left와 _right 사이(설산의 바깥 방)에만 내린다. 앞 맵과 북극곰의 굴 안에는 내리지 않는다.
    /// 그림만 움직이고 충돌과 판정에는 관여하지 않는다. 게임 시간이 멈추면 눈도 멈춘다.</summary>
    [DefaultExecutionOrder(1050)]   // 카메라가 자리를 정하고(StageLabFlow) 흔들린(ScreenShake) 다음
    [DisallowMultipleComponent]
    public sealed class SnowFall : MonoBehaviour
    {
        private const int MaxFlakes = 220;
        private const int SortingOrder = 1840;      // 캐릭터보다 위, 맞은 자리의 조각(PixelBits 1850)보다 아래
        private const float PixelsPerUnit = 48f;
        private const float EdgeFade = 1.5f;        // 눈이 그치는 자리에서는 이만큼(m)에 걸쳐 옅어진다

        private struct Flake
        {
            public SpriteRenderer View;
            public Vector2 Seed;                    // 눈이 움직이는 네모 안에서 처음 있던 자리(0~1)
            public float Speed, Parallax, Sway, Phase, Alpha;
        }

        [Tooltip("1㎡에 떠 있는 눈송이 수")]
        [SerializeField, Range(0f, 1f)] private float _density = 0.5f;
        [Tooltip("중간 크기의 눈송이가 날아가는 빠르기(m/s). 큰 것은 더 빠르고 작은 것은 더 느리다")]
        [SerializeField] private Vector2 _wind = new Vector2(-1.1f, -1.5f);
        [Tooltip("이 x의 오른쪽부터 눈이 내린다")]
        [SerializeField] private float _left = 214f;
        [Tooltip("이 x의 왼쪽까지 눈이 내린다")]
        [SerializeField] private float _right = 285.5f;

        private readonly List<Flake> _flakes = new List<Flake>(MaxFlakes);
        private readonly System.Random _random = new System.Random(7);   // 판의 시드와 상관없는 그림용
        private readonly Sprite[] _shapes = new Sprite[3];
        private GameObject _root;
        private Texture2D _picture;
        private Camera _camera;
        private Vector2 _area;

        private void Awake()
        {
            _root = new GameObject("Snow flakes");
            _root.transform.SetParent(transform, false);
            _root.SetActive(false);
            MakeShapes();
        }

        private void OnDestroy()
        {
            foreach (Sprite shape in _shapes) Destroy(shape);
            Destroy(_picture);
        }

        // 눈송이 그림 셋: 두 픽셀 네모, 세 픽셀 십자, 네 픽셀 둥근 것. 눈밭이 밝아서 아래쪽에 푸른 그늘(+)을 붙인다
        private void MakeShapes()
        {
            string[] rows =
            {
                "##..#...##..",
                "##.###.####.",
                "++.+#+.####.",
                "....+..+##+.",
                "........++.."
            };
            var shade = new Color32(150, 178, 216, 190);
            int width = rows[0].Length, height = rows.Length;
            _picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Snow flakes" };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    char dot = rows[y][x];
                    _picture.SetPixel(x, height - 1 - y, dot == '#' ? Color.white : dot == '+' ? (Color)shade : Color.clear);
                }
            _picture.Apply();
            _shapes[0] = Cut(0, 2, 3);
            _shapes[1] = Cut(3, 3, 4);
            _shapes[2] = Cut(7, 4, 5);
        }

        private Sprite Cut(int left, int width, int height) =>
            Sprite.Create(_picture, new Rect(left, _picture.height - height, width, height), new Vector2(0.5f, 0.5f),
                PixelsPerUnit, 0, SpriteMeshType.FullRect);

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            Vector2 center = _camera.transform.position;
            // 등장 장면처럼 화면이 잠깐 좁아져도 눈송이가 한꺼번에 자리를 옮기지 않게, 가장 넓었던 크기를 쓴다
            float height = _camera.orthographicSize * 2f + 1f;
            _area = Vector2.Max(_area, new Vector2(height * _camera.aspect, height));
            bool inView = center.x + _area.x * 0.5f > _left && center.x - _area.x * 0.5f < _right;
            if (_root.activeSelf != inView) _root.SetActive(inView);
            if (!inView) return;
            int wanted = Mathf.Min(MaxFlakes, Mathf.RoundToInt(_area.x * _area.y * _density));
            while (_flakes.Count < wanted) _flakes.Add(MakeFlake());
            foreach (Flake flake in _flakes) Move(flake, center);
        }

        private Flake MakeFlake()
        {
            double roll = _random.NextDouble();
            int size = roll < 0.5 ? 0 : roll < 0.82 ? 1 : 2;
            var view = new GameObject("Flake").AddComponent<SpriteRenderer>();
            view.transform.SetParent(_root.transform, false);
            view.sprite = _shapes[size];
            view.sortingOrder = SortingOrder;
            return new Flake
            {
                View = view,
                Seed = new Vector2((float)_random.NextDouble(), (float)_random.NextDouble()),
                Speed = (size == 0 ? 0.7f : size == 1 ? 1f : 1.35f) * (0.85f + 0.3f * (float)_random.NextDouble()),
                Parallax = size == 0 ? 1f : size == 1 ? 1.05f : 1.14f,   // 클수록 가까이 있는 눈이라 화면을 더 빨리 지난다
                Sway = 0.1f + 0.25f * (float)_random.NextDouble(),
                Phase = Mathf.PI * 2f * (float)_random.NextDouble(),
                Alpha = size == 0 ? 0.75f : size == 1 ? 0.9f : 1f
            };
        }

        private void Move(in Flake flake, Vector2 center)
        {
            float time = Time.time;
            Vector2 at = Vector2.Scale(flake.Seed, _area) + _wind * (flake.Speed * time) - center * flake.Parallax;
            at.x += Mathf.Sin(time * 1.3f + flake.Phase) * flake.Sway;
            at = center - _area * 0.5f + new Vector2(Mathf.Repeat(at.x, _area.x), Mathf.Repeat(at.y, _area.y));
            float edge = Mathf.Clamp01(Mathf.Min(at.x - _left, _right - at.x) / EdgeFade);
            flake.View.enabled = edge > 0f;
            if (edge <= 0f) return;
            flake.View.transform.position = at;
            flake.View.color = new Color(1f, 1f, 1f, flake.Alpha * edge);
        }
    }
}
