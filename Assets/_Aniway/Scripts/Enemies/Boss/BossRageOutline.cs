using UnityEngine;

namespace AniWay
{
    /// <summary>격앙한 보스의 몸 둘레를 붉게 두르고 불티를 올린다.
    /// 몸 그림과 모양이 같은 한 가지 색 실루엣을 네 방향으로 조금씩 밀어 몸 뒤에 깐다 → 둘레만 보이고, 어떤 동작을 해도 몸을 따라간다.
    /// 안쪽 밝은 줄(1픽셀)은 늘 있고, 바깥 어두운 줄은 맥박이 커지는 동안만 더해진다.</summary>
    [DefaultExecutionOrder(1000)]   // 몸 그림을 바꾸는 코드(애니메이션·좌우 뒤집기·숨기)가 끝난 뒤에 따라 그린다
    public sealed class BossRageOutline : MonoBehaviour
    {
        const float Pixel = 1f / 48f;     // 그림 48픽셀 = 1m
        const float EmberGap = 0.07f;     // 불티 사이의 시간(초)
        const float WidePulse = 0.4f;     // 맥박(0~1)이 이보다 크면 바깥 줄을 더한다
        static readonly Vector2[] Sides = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };

        readonly SpriteRenderer[] _inner = new SpriteRenderer[4];
        readonly SpriteRenderer[] _outer = new SpriteRenderer[4];
        SpriteRenderer _body;
        Material _melting;                // 땅속을 드나들 때 몸에 잠깐 끼우는 재질(BossBurrowEffect)
        Color _line, _edge;
        float _pulsePerSecond, _nextEmber;

        /// <summary>몸 그림에 붙인다. 실루엣 재질이 없으면 null(예전처럼 몸 뒤의 원으로 보인다).</summary>
        public static BossRageOutline On(SpriteRenderer body, Material silhouette, BossFxData fx)
        {
            if (body == null || silhouette == null) return null;
            var outline = body.gameObject.AddComponent<BossRageOutline>();
            outline.Build(body, silhouette, fx);
            return outline;
        }

        void Build(SpriteRenderer body, Material silhouette, BossFxData fx)
        {
            _body = body;
            _melting = Resources.Load<Material>("PlayerSwapMelt");
            _line = Solid(fx.AuraColor);
            _edge = Solid(fx.AuraEdgeColor);
            _pulsePerSecond = fx.AuraPulsePerSecond;
            for (int i = 0; i < Sides.Length; i++)
            {
                _inner[i] = Layer("RageLine", silhouette, Sides[i] * Pixel);
                _outer[i] = Layer("RageEdge", silhouette, Sides[i] * (Pixel * 2f));
            }
            enabled = false;
        }

        static Color Solid(Color c)
        {
            c.a = 1f;
            return c;
        }

        SpriteRenderer Layer(string label, Material silhouette, Vector2 offset)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            child.transform.localPosition = offset;
            var layer = child.AddComponent<SpriteRenderer>();
            layer.sharedMaterial = silhouette;
            layer.enabled = false;
            return layer;
        }

        /// <summary>격앙한 동안 켠다. 매 프레임 불러도 된다.</summary>
        public void Show(bool on) => enabled = on;

        void LateUpdate()
        {
            // 땅속으로 녹아드는 동안에는 몸 모양이 그림과 달라지므로 둘레를 끈다
            bool shown = _body.enabled && _body.sprite != null && _body.sharedMaterial != _melting;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f * _pulsePerSecond);
            for (int i = 0; i < Sides.Length; i++)
            {
                Copy(_inner[i], shown, _line, 1);
                Copy(_outer[i], shown && pulse > WidePulse, _edge, 2);
            }
            if (!shown || Time.time < _nextEmber) return;
            _nextEmber = Time.time + EmberGap;
            Bounds box = BodyBounds.Of(_body);
            var from = new Vector2(box.center.x + Random.Range(-0.5f, 0.5f) * box.size.x, box.min.y + Random.Range(0.1f, 0.6f) * box.size.y);
            PixelBits.Emit(from, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.7f, 1.4f)), 0f, Random.Range(0.4f, 0.75f),
                Random.value < 0.35f ? 3 : 2, Color.Lerp(_line, Color.white, Random.Range(0f, 0.45f)));
        }

        void Copy(SpriteRenderer layer, bool on, Color color, int below)
        {
            layer.enabled = on;
            if (!on) return;
            layer.sprite = _body.sprite;   // 애니메이션이 바꾼 이번 프레임의 그림
            layer.flipX = _body.flipX;
            layer.flipY = _body.flipY;
            layer.sortingLayerID = _body.sortingLayerID;
            layer.sortingOrder = _body.sortingOrder - below;
            color.a = _body.color.a;       // 몸이 흐려지면 같이 흐려진다
            layer.color = color;
        }

        void OnDisable()
        {
            for (int i = 0; i < Sides.Length; i++)
            {
                if (_inner[i] != null) _inner[i].enabled = false;
                if (_outer[i] != null) _outer[i].enabled = false;
            }
        }
    }
}
