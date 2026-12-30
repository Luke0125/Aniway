using UnityEngine;

namespace AniWay
{
    /// <summary>작은 네모 조각(그림 1~3픽셀): 맞은 자리의 파편, 정화의 빛 알갱이와 부서진 결정, 처치의 재.
    /// 한 오브젝트가 조각을 모두 들고 움직인다. 끝난 조각은 지우지 않고 꺼 두었다가 다시 쓴다(오브젝트 풀링)
    /// → 여럿이 한꺼번에 쓰러져도 새로 만들지 않는다. 처음 필요할 때 씬마다 하나가 저절로 생긴다.
    /// 한꺼번에 Max개까지만 보이고, 넘치면 가장 오래된 조각부터 다시 쓴다.</summary>
    internal sealed class PixelBits : MonoBehaviour
    {
        const int Max = 320;
        const float Pixel = 1f / 48f;        // 그림 48픽셀 = 1m
        // 사막에서는 캐릭터가 1800에 그려진다(DesertDepthSorting) → 그 위, 앞쪽 가림 그림(2000)보다는 아래
        const int SortingOrder = 1850;

        struct Bit
        {
            public Vector2 At, Velocity;
            public float Gravity, Age, Life;
            public Color Color;
            public bool Unscaled;
        }

        static PixelBits _instance;
        static Sprite _square;

        readonly Bit[] _bits = new Bit[Max];
        readonly SpriteRenderer[] _views = new SpriteRenderer[Max];
        int _next, _alive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            _square = null;
        }

        /// <summary>조각 하나를 at에서 velocity(m/s)로 날린다. gravity(m/s²)만큼 아래로 당겨지고 life초 뒤에 사라진다. pixels는 한 변의 크기.
        /// unscaled가 참이면 게임 시간이 멈춘 동안에도 움직인다(작별 장면).</summary>
        internal static void Emit(Vector2 at, Vector2 velocity, float gravity, float life, int pixels, Color color, bool unscaled = false)
        {
            if (life <= 0f) return;
            if (_instance == null) _instance = new GameObject("[픽셀 조각 풀]").AddComponent<PixelBits>();
            _instance.Add(at, velocity, gravity, life, pixels, color, unscaled);
        }

        void Add(Vector2 at, Vector2 velocity, float gravity, float life, int pixels, Color color, bool unscaled)
        {
            int i = _next;
            _next = (_next + 1) % Max;
            if (_bits[i].Life <= 0f) _alive++;
            _bits[i] = new Bit { At = at, Velocity = velocity, Gravity = gravity, Life = life, Color = color, Unscaled = unscaled };
            if (_views[i] == null) _views[i] = MakeView();
            _views[i].transform.localScale = new Vector3(pixels * Pixel, pixels * Pixel, 1f);
            _views[i].enabled = true;
            Paint(i);
            enabled = true;
        }

        SpriteRenderer MakeView()
        {
            if (_square == null)
            {
                Texture2D white = Texture2D.whiteTexture;
                _square = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f),
                    white.width, 0, SpriteMeshType.FullRect);
            }
            var view = new GameObject("조각").AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform, false);
            view.sprite = _square;
            view.sortingOrder = SortingOrder;
            return view;
        }

        void Update()
        {
            for (int i = 0; i < Max && _alive > 0; i++)
            {
                if (_bits[i].Life <= 0f) continue;
                float dt = _bits[i].Unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                _bits[i].Age += dt;
                if (_bits[i].Age >= _bits[i].Life)
                {
                    _bits[i].Life = 0f;
                    _views[i].enabled = false;
                    _alive--;
                    continue;
                }
                _bits[i].Velocity += Vector2.down * (_bits[i].Gravity * dt);
                _bits[i].At += _bits[i].Velocity * dt;
                Paint(i);
            }
            if (_alive <= 0) enabled = false;
        }

        // 마지막 1/3 동안 옅어진다
        void Paint(int i)
        {
            Color color = _bits[i].Color;
            color.a *= Mathf.Clamp01((1f - _bits[i].Age / _bits[i].Life) * 3f);
            _views[i].color = color;
            _views[i].transform.position = _bits[i].At;
        }
    }
}
