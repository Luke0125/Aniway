using UnityEngine;

namespace AniWay
{
    /// <summary>전갈 공격에 붙어 다니는 이펙트(꼬리에 맺히는 독). 보스를 따라다니다가 공격이 끝나거나 끊기면 함께 사라진다.
    /// 몸 동작은 BossMotion이 맡는다. 충돌체와 바닥 예고 오브젝트는 움직이지 않는다.</summary>
    public sealed class ScorpionAttackPose : MonoBehaviour
    {
        FrameFx _effect;

        internal void Follow(FxSlot art, Transform owner, Vector2 at, Vector2 direction, float seconds)
        {
            StopEffect();
            _effect = FrameFx.Spawn(art, at, MathUtil.AngleOf(direction), owner,
                duration: seconds, followOffset: at - (Vector2)owner.position);
        }

        internal void StopEffect()
        {
            if (_effect != null && _effect.IsFollowing(transform)) _effect.Stop();
            _effect = null;
        }

        internal void Clear() => StopEffect();

        void OnDisable() => Clear();
    }
}
