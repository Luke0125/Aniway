using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerPartyController), typeof(PlayerTraits), typeof(PlayerBlessings))]
    public sealed class PlayerFarewellController : MonoBehaviour
    {
        private PlayerPartyController _party;
        private PlayerTraits _traits;
        private PlayerBlessings _blessings;
        private PlayerSkillController _skills;
        private PlayerInputReader _input;
        private PlayerMovement _movement;
        private readonly List<PlayerFarewellRecord> _history = new List<PlayerFarewellRecord>();
        private readonly List<PlayerFarewellRecord> _gifts = new List<PlayerFarewellRecord>();
        private int _preparedStage;
        private int _selectionStage;
        private bool _applying;
        private float _previousTimeScale;
        private PlayerFarewellRecord _presentation;
        private bool _giftArrived;

        public int CompletedStage { get; private set; }
        public bool IsSelecting { get; private set; }
        internal bool IsPresenting => _presentation != null;
        internal Func<PlayerFarewellRecord, bool> PlayPresentation { get; set; }
        /// <summary>이번 바퀴의 작별. 기본 모드에서는 이번 판의 작별이다.</summary>
        public IReadOnlyList<PlayerFarewellRecord> History => _history;
        /// <summary>지금까지 이어받은 것 전부: 지난 바퀴의 작별(무한 모드) 다음에 이번 바퀴의 작별.
        /// 떠난 동물이 다음 바퀴에 돌아와도 이어받은 스킬과 습성은 남는다.</summary>
        internal IReadOnlyList<PlayerFarewellRecord> Gifts => _gifts;
        /// <summary>지금 고르고 있는 작별의 스테이지. 창이 닫혀 있으면 0.</summary>
        internal int SelectionStage => _selectionStage;
        /// <summary>아무도 떠나보내지 않고 계속 갈 수 있는지: 무한 모드의 둘째 바퀴부터.</summary>
        internal bool CanStayTogether => EndlessRun.Round > 1;
        public event Action Changed;
        public event Action<PlayerFarewellRecord> Completed;
        /// <summary>작별하지 않고 함께 가기로 했다(스테이지 번호).</summary>
        internal event Action<int> StayedTogether;
        /// <summary>떠난 동물이 남긴 것이 남은 동물에게 닿은 순간. 한 번의 작별에 한 번만, 늦어도 Completed 바로 전에 알린다
        /// (장면이 없거나 그 전에 건너뛰었을 때).</summary>
        public event Action<PlayerFarewellRecord> GiftArrived;

        private void Awake()
        {
            _party = GetComponent<PlayerPartyController>();
            _traits = GetComponent<PlayerTraits>();
            _blessings = GetComponent<PlayerBlessings>();
            _skills = GetComponent<PlayerSkillController>();
            _input = GetComponent<PlayerInputReader>();
            _movement = GetComponent<PlayerMovement>();
        }

        // 이어 가는 판: 지금까지 한 작별을 이어받습니다. 이번 바퀴에 이미 한 작별은 다시 하지 않습니다.
        internal void ContinueRun(IReadOnlyList<PlayerFarewellRecord> history, IReadOnlyList<PlayerFarewellRecord> past)
        {
            _gifts.AddRange(past);
            _gifts.AddRange(history);
            _history.AddRange(history);
            foreach (PlayerFarewellRecord record in history)
                CompletedStage = Mathf.Max(CompletedStage, record.Stage);
            _preparedStage = CompletedStage;
        }

        /// <summary>이 칸의 동물에게서 이미 그 방식으로 이어받았는지(지난 바퀴까지). 같은 것은 두 번 받지 않는다.</summary>
        internal bool HasReceived(int slot, PlayerAnimalStatus method) =>
            _gifts.Exists(gift => gift.SlotIndex == slot && gift.Method == method);

        /// <summary>이 칸의 동물이 다른 동물에게서 이어받은 것이 있는지. 있으면 왕관을 쓴다.</summary>
        internal bool HasGiftFor(int slot) => _gifts.Exists(gift => gift.SlotIndex != slot);

        /// <summary>작별할 일이 남았는지: 함께 가는 동물이 둘 이상이고, 그중 누군가에게 아직 이어받지 않은 것이 있다. 기본 모드에서는 늘 참이다.
        /// 쓰러진 동물은 보스를 넘으면 일어나므로 함께 센다.</summary>
        internal bool HasGiftLeft
        {
            get
            {
                int together = 0;
                bool left = false;
                for (int i = 0; i < RunSetup.PartySize; i++)
                {
                    PlayerAnimalState animal = _party.GetState(i);
                    if (animal == null || animal.Status is PlayerAnimalStatus.Consumed or PlayerAnimalStatus.Returned) continue;
                    together++;
                    left |= !HasReceived(i, PlayerAnimalStatus.Consumed) || !HasReceived(i, PlayerAnimalStatus.Returned);
                }
                return left && together > 1;
            }
        }

        // 스테이지 담당이 보스 완료 후, 버프 선택 전에 한 번 호출합니다.
        public bool TryPrepareStageRecovery(int stage)
        {
            if (!CanAdvance(stage) || IsSelecting || _preparedStage == stage) return false;
            _applying = true;
            bool recovered = _party.TryRecoverAfterStage();
            _applying = false;
            if (!recovered) return false;
            _preparedStage = stage;
            Changed?.Invoke();
            return true;
        }

        // 버프 선택을 마친 뒤 호출합니다. 회복과 작별 선택의 시점을 구분합니다.
        public bool TryOpenFarewellSelection(int stage)
        {
            if (!CanAdvance(stage) || IsSelecting || _preparedStage != stage ||
                _party.SurvivingCount <= 1) return false;
            _selectionStage = stage;
            _previousTimeScale = Time.timeScale;
            IsSelecting = true;
            Time.timeScale = 0f;
            _input.SetGameplayBlocked(this, true);
            _movement.CancelCurrentMotion();
            Changed?.Invoke();
            return true;
        }

        // 기존 스테이지 연결 코드에서도 같은 작별 창을 열 수 있습니다.
        public bool TryOpenHomecomingSelection(int stage) => TryOpenFarewellSelection(stage);

        private bool CanAdvance(int stage)
        {
            return isActiveAndEnabled && !_applying && !IsPresenting && _party.IsReady && !_party.IsGameOver &&
                _blessings.isActiveAndEnabled && _blessings.Maximum > 0 &&
                stage >= 1 && stage <= 2 && stage > CompletedStage;
        }

        public bool TryConfirmHomecoming(int slotIndex) => TryConfirm(slotIndex, PlayerAnimalStatus.Returned);
        public bool TryConfirmConsumption(int slotIndex) => TryConfirm(slotIndex, PlayerAnimalStatus.Consumed);

        private bool TryConfirm(int slotIndex, PlayerAnimalStatus method)
        {
            if (!IsSelecting || !CanAdvance(_selectionStage) ||
                !_party.IsPlayable(slotIndex) || _party.SurvivingCount <= 1 || HasReceived(slotIndex, method)) return false;
            bool consume = method == PlayerAnimalStatus.Consumed;
            PlayerSkillBehaviour skill = _party.GetSlot(slotIndex).Skill;
            if (consume && (_skills == null || !_skills.isActiveAndEnabled || !_skills.CanInheritSkills ||
                skill == null || string.IsNullOrEmpty(skill.SkillId))) return false;

            PlayerAnimalData animal = _party.GetState(slotIndex).Data;
            _applying = true;
            bool removed = consume ? _party.TryConsumeAnimal(slotIndex) : _party.TryReturnAnimal(slotIndex);
            if (!removed) { _applying = false; return false; }

            if (!consume)
            {
                _traits.SetInheritedTraits(_traits.InheritedTraits | animal.NativeTraits);
                _blessings.GrantHomecoming();
            }
            var record = new PlayerFarewellRecord(_selectionStage, slotIndex, animal.AnimalId, method);
            _history.Add(record);
            _gifts.Add(record);
            CompletedStage = _selectionStage;
            IsSelecting = false;
            _selectionStage = 0;
            _presentation = record;
            _giftArrived = false;
            _applying = false;
            bool playing = false;
            try
            {
                Changed?.Invoke();
                playing = IsPresenting && PlayPresentation?.Invoke(record) == true;
            }
            finally
            {
                if (!playing) FinishPresentation();
            }
            return true;
        }

        /// <summary>이번에는 아무도 떠나보내지 않는다. 새로 이어받는 것도 없다.</summary>
        internal bool TryStayTogether()
        {
            if (!CanStayTogether || !IsSelecting || !CanAdvance(_selectionStage)) return false;
            int stage = _selectionStage;
            CompletedStage = stage;
            CloseSelection();
            Changed?.Invoke();
            StayedTogether?.Invoke(stage);
            return true;
        }

        /// <summary>장면에서 빛이 닿은 순간에 부른다.</summary>
        internal void AnnounceGift()
        {
            if (_presentation == null || _giftArrived) return;
            _giftArrived = true;
            GiftArrived?.Invoke(_presentation);
        }

        internal void FinishPresentation()
        {
            AnnounceGift();
            PlayerFarewellRecord record = _presentation;
            if (record == null) return;
            _presentation = null;
            ReleasePause();
            Completed?.Invoke(record);
        }

        public void CancelSelection()
        {
            if (_applying || !IsSelecting) return;
            CloseSelection();
            Changed?.Invoke();
        }

        private void CloseSelection()
        {
            if (!IsSelecting) return;
            IsSelecting = false;
            _selectionStage = 0;
            ReleasePause();
        }

        private void ReleasePause()
        {
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
            _input.SetGameplayBlocked(this, false);
        }

        private void OnDisable()
        {
            FinishPresentation();
            CloseSelection();
        }
    }
}
