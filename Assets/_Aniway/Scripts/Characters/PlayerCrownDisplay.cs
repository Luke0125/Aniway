using UnityEngine;

namespace AniWay
{
    // Animator가 몸 스프라이트를 갱신한 뒤 그 프레임의 머리에 왕관을 붙입니다.
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class PlayerCrownDisplay : MonoBehaviour
    {
        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private PlayerSwapEffect _swap;
        private SpriteRenderer _body;
        private CrownView _view;
        private CrownView.Kind _crown;
        private int _slot = -1;   // 그 왕관을 쓴 동물의 칸

        internal static void Attach(PlayerPartyController party, PlayerFarewellController farewell)
        {
            var anchor = new GameObject("CrownAnchor");
            anchor.transform.SetParent(party.BodyRenderer.transform, false);
            var display = anchor.AddComponent<PlayerCrownDisplay>();
            display._party = party;
            display._farewell = farewell;
            display._swap = party.GetComponent<PlayerSwapEffect>();
            display._body = party.BodyRenderer;
            display._view = new CrownView(anchor.transform, display._body);
            display._farewell.Completed += display.OnFarewellCompleted;
            display.ReadHistory();
            display.Refresh();
        }

        private void OnDestroy()
        {
            if (_farewell != null) _farewell.Completed -= OnFarewellCompleted;
        }

        private void OnDisable()
        {
            if (_view != null) _view.Hide();
        }

        private void OnFarewellCompleted(PlayerFarewellRecord _)
        {
            ReadHistory();
            Refresh();
        }

        private void ReadHistory()
        {
            _slot = _party.CurrentSlotIndex;
            _crown = CrownView.After(_farewell.Gifts, _farewell.Gifts.Count, _slot);
        }

        private void LateUpdate()
        {
            bool swapped = _slot != _party.CurrentSlotIndex;   // 무한 모드에서는 동물마다 쓰는 왕관이 다를 수 있습니다
            if (swapped) ReadHistory();
            if (swapped || _crown != CrownView.Kind.None) Refresh();
        }

        private void Refresh()
        {
            if (_crown == CrownView.Kind.None || !_party.isActiveAndEnabled || !_body.enabled ||
                _party.IsGameOver || _party.CurrentState == null || !_party.CurrentState.IsPlayable)
            {
                _view.Hide();
                return;
            }
            _view.Show(_crown, _party.CurrentState.Data.AnimalId, _swap != null ? _swap.IncomingVisibility : 1f);
        }
    }
}
