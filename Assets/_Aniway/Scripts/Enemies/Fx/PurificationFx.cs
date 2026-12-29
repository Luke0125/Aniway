using UnityEngine;

namespace AniWay
{
    // 진행 중에는 대상을 따라가고, 성공한 자리에만 소멸 프레임이 남습니다.
    internal struct PurificationFx
    {
        private FrameFx _active;
        private Transform _target;
        private SpriteRenderer _body;

        internal void Begin(EnemyHealth target, SpriteRenderer body)
        {
            Stop();
            _target = target.transform;
            _body = body;
            Vector2 at = Position(_target, body);
            bool big = IsBoss(target);
            _active = FrameFx.Spawn(StatusFx.Get(StatusFxKind.PurifyChannel, big), at, follow: _target,
                followOffset: at - (Vector2)_target.position, scaleMultiplier: big ? 1f : StatusFx.ScaleOf(body));
        }

        internal void AlignToFeet()
        {
            if (_active != null && _active.IsFollowing(_target))
                _active.MoveFollowOffset(Position(_target, _body) - (Vector2)_target.position);
        }

        internal void Stop()
        {
            if (_active != null && _active.IsFollowing(_target)) _active.Stop();
            _active = null;
            _target = null;
            _body = null;
        }

        internal static void Finish(EnemyHealth target, SpriteRenderer body)
        {
            bool big = IsBoss(target);
            FrameFx.Spawn(StatusFx.Get(StatusFxKind.PurifyFade, big), Position(target.transform, body),
                scaleMultiplier: big ? 1f : StatusFx.ScaleOf(body));
        }

        internal static SpriteRenderer BodyOf(EnemyHealth target) =>
            target.TryGetComponent(out EnemyBrain enemy) ? enemy.BodySprite : null;

        private static bool IsBoss(EnemyHealth target) => target.TryGetComponent(out BossBrain _);

        private static Vector2 Position(Transform target, SpriteRenderer body) =>
            body != null && body.sprite != null ? GroundShadow.FeetOf(body) : (Vector2)target.position;
    }
}
