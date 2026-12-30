using UnityEngine;

namespace AniWay
{
    // 동물별 공격은 이 약속을 구현합니다. 입력과 반복 간격은 컨트롤러가 맡습니다.
    public abstract class PlayerAttackBehaviour : MonoBehaviour
    {
        public abstract float AttackInterval { get; }

        // 투사체를 쏘는 공격인지. 투사체에만 걸리는 버프를 이 동물이 쓸 수 있는지 볼 때 읽습니다.
        internal virtual bool FiresProjectile => false;

        // 실제로 공격을 시작했으면 true를 돌려줍니다.
        public abstract bool TryAttack(Vector2 direction);
    }
}
