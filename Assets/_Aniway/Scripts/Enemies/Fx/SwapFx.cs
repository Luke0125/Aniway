using UnityEngine;

namespace AniWay
{
    /// <summary>교대 공격 이펙트: 교대할 때 들어온 동물의 퍼짐 이펙트를 교대 공격 자리에 한 번 보인다(범위 원은 소환 포털에 가려져 있어, 공격이 닿는 곳을 이 그림으로 보인다).
    /// 어떤 그림을 쓰는지는 AnimalFxData.SwapSlot. 그림은 교대 공격 지름(4m)에 맞춰 게임 픽셀 크기로 그려 두어 늘리지 않는다.
    /// 빠르기는 SwapFxSpeed배(기본 0.9)라 들어오는 동물이 포털에서 올라오는 동안 이어진다.</summary>
    public sealed class SwapFx : AnimalFxPart
    {
        PlayerSwapAttack _swap;
        PlayerPartyController _party;

        protected override void OnWatch(GameObject player)
        {
            _swap = player.GetComponent<PlayerSwapAttack>();
            _party = player.GetComponent<PlayerPartyController>();
            if (_swap != null) _swap.AttackPerformed += OnSwapAttack;
        }

        protected override void OnUnwatch()
        {
            if (_swap != null) _swap.AttackPerformed -= OnSwapAttack;
        }

        // 교대 공격은 들어온 동물로 바꾼 뒤에 나간다 → 지금 칸의 동물이 들어온 동물이다
        // 판정과 같은 순간(0초)에 터진다 — 몸은 조금 뒤 포털에서 올라오므로, 들어오는 동물의 힘이 먼저 터지는 것으로 보인다
        void OnSwapAttack()
        {
            PlayerAnimalSlot slot = _party != null ? _party.CurrentSlot : null;
            FxSlot fx = slot != null && slot.Data != null ? Fx.SwapSlot(slot.Data.AnimalId) : null;
            if (fx == null || fx.Prefab == null) return;
            FrameFx.Spawn(fx, _swap.LastAttackPosition, scaleMultiplier: fx.ScaleTo(_swap.LastAttackRadius * 2f), speed: Fx.SwapFxSpeed);
        }
    }
}
