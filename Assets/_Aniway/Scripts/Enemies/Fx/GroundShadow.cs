using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>발밑 그림자: 동물·적·보스가 바닥을 딛고 선 것처럼 보이게 하는 납작한 타원.
    /// 몸의 자식으로 두지 않고 따로 몸을 따라간다 → 사막에서 몸이 통째로 앞으로 정렬될 때도 바닥에 남아 공격 예고를 가리지 않는다.
    /// 그림만 떠오를 때(도약·띄우기)는 바닥에 남아 작고 옅어지고, 몸이 꺼지거나(땅속·교대) 흐려지면 함께 사라진다.
    /// 새 동물을 넣으면 Shapes에 한 줄을 더한다.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(1100)]
    internal sealed class GroundShadow : MonoBehaviour
    {
        // 바닥·오염 구역·장애물보다 위, 공격 예고(-1)보다 아래. 같은 순서인 가스·진흙보다는 살짝 뒤에 둔다
        private const int SortingOrder = -2;
        private const float BehindZones = 0.01f;
        private const float FadeSeconds = 0.12f;
        private const float CoreAlpha = 0.60f, RimAlpha = 0.36f, CoreSize = 0.62f;
        private const float PixelsPerUnit = 48f;
        private const int PlayerFoot = -4, EnemyFoot = -24;

        // 그림 이름에 든 종류마다 너비와, 오른쪽을 볼 때 가운데가 앞으로 치우친 정도(픽셀)
        private static readonly (string name, int width, int forward)[] Animals =
        {
            ("Fox", 38, 3), ("Turtle", 44, -1), ("Rhino", 44, -1), ("Platypus", 38, 1), ("Cobra", 42, 0), ("Roadrunner", 30, 2)
        };
        // 보스는 옆모습과 앞뒤 모습의 너비가 다르다. foot은 몸 기준점에서 발끝까지의 높이, reach는 앞다리가 그보다 더 앞(아래)으로 나온 길이(픽셀)
        private static readonly (string name, int width, int sideWidth, int foot, int sideFoot, int reach)[] Bosses =
        {
            ("Researcher", 50, 42, -21, -21, 0), ("Crocodile", 60, 88, -12, -12, 0), ("Scorpion", 76, 80, -5, -1, 8),
            ("BirdOfParadise", 46, 44, -20, -20, 0), ("PolarBear", 60, 92, -30, -26, 0)
        };
        // 드론은 떠 있으므로 몸보다 낮은 바닥에 작게
        private const int DroneWidth = 22, DroneFoot = -26;

        private struct Shape
        {
            public Sprite Art;
            public float Width, Forward, Foot, Reach;
            public bool Floats;   // 바닥에서 떠 있는 몸(드론)
        }

        private static readonly Dictionary<Sprite, Shape> ByFrame = new Dictionary<Sprite, Shape>();
        private static readonly Dictionary<int, Sprite> ByWidth = new Dictionary<int, Sprite>();

        private SpriteRenderer _body, _view;
        private Transform _ground;
        private Sprite _frame;
        private Shape _shape;
        private bool _known;
        private float _strength;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ByFrame.Clear();
            ByWidth.Clear();
        }

        /// <summary>그림자만 따로 옅게 할 때 쓴다(작별 장면에서 몸이 빛으로 흩어질 때). 보통은 1.</summary>
        internal float Fade { get; set; } = 1f;

        /// <summary>몸 그림에 그림자를 붙인다. 바닥 자리는 ground를 따르고, 비우면 몸을 움직이는 Rigidbody2D를, 그것도 없으면 그림 자리를 따른다.</summary>
        internal static GroundShadow Follow(SpriteRenderer body, Transform ground = null)
        {
            if (body == null) return null;
            var shadow = new GameObject("Ground shadow").AddComponent<GroundShadow>();
            var root = ground == null ? body.GetComponentInParent<Rigidbody2D>() : null;
            shadow._body = body;
            shadow._ground = ground != null ? ground : root != null ? root.transform : body.transform;
            shadow._view = shadow.gameObject.AddComponent<SpriteRenderer>();
            shadow._view.sortingLayerID = body.sortingLayerID;
            shadow._view.sortingOrder = SortingOrder;
            shadow._view.enabled = false;
            return shadow;
        }

        /// <summary>몸 그림의 발끝 자리: 그림자 가운데와 같은 세로줄에서 발이 닿는 높이. 도약하면 몸과 함께 떠오른다.
        /// 화상·둔화·정화처럼 발밑에 두르는 그림이 쓴다. 떠 있는 드론과 모르는 그림은 몸 상자의 아래 가운데.</summary>
        internal static Vector2 FeetOf(SpriteRenderer body)
        {
            Shape shape = ShapeOf(body.sprite);
            if (shape.Art == null || shape.Floats)
            {
                Bounds bounds = BodyBounds.Of(body);
                return new Vector2(bounds.center.x, bounds.min.y);
            }
            Vector3 art = body.transform.position, size = body.transform.lossyScale;
            float forward = body.flipX ? -shape.Forward : shape.Forward;
            return new Vector2(art.x + forward / PixelsPerUnit * Mathf.Abs(size.x), art.y + (shape.Foot - shape.Reach) / PixelsPerUnit * Mathf.Abs(size.y));
        }

        /// <summary>그 발이 딛는 바닥 자리. 도약해도 바닥에 남는다. ground는 몸을 움직이는 물체의 자리.</summary>
        internal static Vector2 FloorUnder(SpriteRenderer body, Vector2 ground)
        {
            Vector2 feet = FeetOf(body);
            Shape shape = ShapeOf(body.sprite);
            if (shape.Art != null) feet.y = ground.y + (shape.Foot - shape.Reach) / PixelsPerUnit;
            return feet;
        }

        private void LateUpdate()
        {
            if (_body == null || _ground == null)
            {
                Destroy(gameObject);
                return;
            }

            if (_body.sprite != _frame)
            {
                _frame = _body.sprite;
                Shape next = ShapeOf(_frame);
                _known = next.Art != null;
                if (_known) _shape = next;   // 모르는 그림이면 앞 모양 그대로 흐려진다
            }

            bool shown = _known && _body.enabled && !_body.forceRenderingOff && _body.gameObject.activeInHierarchy;
            // 작별 장면은 게임 시간이 멈춘 채 나오므로 멈추지 않는 시간을 쓴다
            _strength = Mathf.MoveTowards(_strength, shown ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
            float alpha = _strength * _body.color.a * Fade;
            _view.enabled = alpha > 0.01f;
            if (!_view.enabled) return;

            Vector3 ground = _ground.position, art = _body.transform.position, size = _body.transform.lossyScale;
            float scale = Mathf.Abs(size.x), foot = _shape.Foot / PixelsPerUnit;
            // 엘리트처럼 발을 기준으로 커진 몸은 떠오른 것이 아니다 → 발끝이 바닥에서 얼마나 떨어졌는지로 잰다
            float lift = Mathf.Max(0f, art.y - ground.y + foot * (Mathf.Abs(size.y) - 1f));
            float near = 1f / (1f + lift * 0.8f);
            float middle = (Height(_shape.Width) * 0.5f - Below(_shape.Width)) / PixelsPerUnit;
            float forward = (_body.flipX ? -_shape.Forward : _shape.Forward) / PixelsPerUnit;

            _view.sprite = _shape.Art;
            _view.color = new Color(1f, 1f, 1f, alpha * near);
            transform.position = new Vector3(art.x + forward * scale, ground.y + foot + middle * scale, ground.z + BehindZones);
            transform.localScale = new Vector3(scale * near, scale * near, 1f);
        }

        // 폭의 약 1/3 높이로 눕히고, 발끝보다 조금 아래까지 나오게 한다
        private static int Height(float width) => Mathf.Max(6, Mathf.RoundToInt(width * 0.18f) * 2);
        private static int Below(float width) => 4 + Mathf.RoundToInt(width * 0.03f);

        private static Shape ShapeOf(Sprite frame)
        {
            if (frame == null) return default;
            if (ByFrame.TryGetValue(frame, out Shape shape) && (shape.Art != null || shape.Width == 0f)) return shape;
            shape = Read(frame.name);
            if (shape.Width > 0f) shape.Art = Ellipse(Mathf.RoundToInt(shape.Width));
            ByFrame[frame] = shape;
            return shape;
        }

        private static Shape Read(string name)
        {
            if (name.StartsWith("Drone")) return new Shape { Width = DroneWidth, Foot = DroneFoot, Floats = true };
            foreach (var boss in Bosses)
            {
                if (!name.StartsWith(boss.name)) continue;
                bool side = name.Contains("Left") || name.Contains("Right");
                return new Shape { Width = side ? boss.sideWidth : boss.width, Foot = side ? boss.sideFoot : boss.foot, Reach = boss.reach };
            }
            bool enemy = name.StartsWith("Enemy_") || name.StartsWith("Elite_");
            foreach (var animal in Animals)
                if (name.Contains(animal.name))
                    return new Shape { Width = animal.width, Forward = animal.forward, Foot = enemy ? EnemyFoot : PlayerFoot };
            return default;
        }

        // 가운데는 진하고 가장자리는 옅은 두 단계 픽셀 타원
        private static Sprite Ellipse(int width)
        {
            if (ByWidth.TryGetValue(width, out Sprite art) && art != null) return art;
            int height = Height(width);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x + 0.5f) / width * 2f - 1f, dy = (y + 0.5f) / height * 2f - 1f;
                    float distance = dx * dx + dy * dy;
                    float alpha = distance <= CoreSize ? CoreAlpha : distance <= 1f ? RimAlpha : 0f;
                    pixels[y * width + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Ground shadow " + width,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            art = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            ByWidth[width] = art;
            return art;
        }
    }
}
