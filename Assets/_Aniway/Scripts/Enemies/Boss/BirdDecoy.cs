using UnityEngine;

namespace AniWay
{
    /// <summary>극락조의 분신 하나. 진짜와 같은 컨트롤러와 그림으로 걷고 던지며, 몸은 진짜처럼 동물을 막는다.
    /// 다른 점은 발밑 그림자가 없다는 것뿐이다(GroundShadow를 붙이지 않는다). 한 번 맞으면 터진다 — 터뜨리는 일은 BirdDecoys가 한다.</summary>
    internal sealed class BirdDecoy : MonoBehaviour, IDamageable
    {
        Rigidbody2D _body;
        SpriteRenderer _view;
        Animator _animator;
        BossMotion _motion;
        Vector2 _way;             // 보는 쪽
        BossFacing _direction;
        bool _walking, _wasWalking;
        bool _standing;           // 걷기·서기 그림이 나오는 중. 아니면 다음 갱신에서 다시 튼다

        /// <summary>맞았나. 다음 갱신에서 BirdDecoys가 터뜨린다.</summary>
        internal bool IsHit { get; private set; }

        // 맞은 프레임에는 아직 서 있는 것으로 답한다 → 스킬로 터뜨려도 적을 처치한 것으로 세지 않는다
        public bool IsAlive => isActiveAndEnabled;
        public Vector2 Position => _body.position;

        internal static BirdDecoy Create(BossBrain original)
        {
            SpriteRenderer source = original.BodySprite;
            var root = new GameObject("Bird decoy") { layer = original.gameObject.layer };
            root.SetActive(false);
            var decoy = root.AddComponent<BirdDecoy>();
            decoy._body = root.AddComponent<Rigidbody2D>();
            decoy._body.bodyType = RigidbodyType2D.Kinematic;
            root.AddComponent<CircleCollider2D>().radius = original.Data.BodyRadius;

            var art = new GameObject("Body") { layer = root.layer };
            art.transform.SetParent(root.transform, false);
            art.transform.localPosition = source.transform.localPosition;
            art.transform.localScale = source.transform.localScale;
            decoy._view = art.AddComponent<SpriteRenderer>();
            decoy._view.sharedMaterial = source.sharedMaterial;
            decoy._view.sortingLayerID = source.sortingLayerID;
            decoy._view.sortingOrder = source.sortingOrder;
            if (original.Settings.Fx != null) decoy._view.color = original.Settings.Fx.BodyColor;
            decoy._animator = art.AddComponent<Animator>();
            decoy._animator.runtimeAnimatorController = source.GetComponent<Animator>().runtimeAnimatorController;
            decoy._motion = new BossMotion(decoy._animator, decoy._view);
            return decoy;
        }

        internal void Appear(Vector2 at, Vector2 way)
        {
            IsHit = false;
            _way = way;
            _walking = _standing = false;
            gameObject.SetActive(true);
            MoveTo(at);
        }

        internal void Leave()
        {
            _motion.Stop();
            gameObject.SetActive(false);
        }

        internal void Walk(Vector2 to, Vector2 way)
        {
            if (!_walking) _motion.Stop();   // 앞 동작의 그림이 남아 있으면 걷는 그림으로 바로 바꾼다
            _walking = true;
            _way = way;
            MoveTo(to);
        }

        internal void Windup(string motion, Vector2 way, float seconds)
        {
            Stand(way);
            _motion.Windup(motion, _direction, way.x < 0f, seconds);
        }

        internal void Strike(string motion, Vector2 way)
        {
            Stand(way);
            _motion.Strike(motion, _direction, way.x < 0f);
        }

        void Stand(Vector2 way)
        {
            _walking = false;
            _way = way;
            _direction = BossMotion.FacingOf(way, _direction);
        }

        void MoveTo(Vector2 position)
        {
            _body.position = position;
            transform.position = position;
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (IsHit) return false;
            IsHit = true;
            return true;
        }

        // 걷기·서기와 방향은 진짜(BossBrain.LateUpdate)와 같은 방식으로 고른다
        void LateUpdate()
        {
            if (_motion.Tick())
            {
                _standing = false;
                return;
            }
            BossFacing direction = BossMotion.FacingOf(_way, _direction);
            if (_standing && direction == _direction && _walking == _wasWalking) return;
            float progress = _standing && _walking && _wasWalking
                ? _animator.GetCurrentAnimatorStateInfo(0).normalizedTime % 1f
                : 0f;
            _view.flipX = false;
            _motion.Show((_walking ? "Walk" : "Idle") + direction, progress);
            _direction = direction;
            _wasWalking = _walking;
            _standing = true;
        }
    }
}
