using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(75)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerAim), typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerSatiety), typeof(PlayerStatCalculator))]
    public sealed class PlayerSkillController : MonoBehaviour
    {
        [SerializeField] private PlayerSkillBehaviour _skillBehaviour;

        [SerializeField] private PlayerFarewellData _farewellData;
        public bool CanInheritSkills => _farewellData != null;
        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerMovement _movement;
        private PlayerSatiety _satiety;
        private PlayerBuffs _buffs;
        private PlayerStatCalculator _stats;
        private PlayerSkillBehaviour _lastUsedSkill;
        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private readonly List<PlayerSkillBehaviour> _availableSkills = new List<PlayerSkillBehaviour>();
        public int SkillCount => _availableSkills.Count;
        public int SelectedIndex => _availableSkills.IndexOf(_skillBehaviour);
        public PlayerSkillBehaviour GetSkillAt(int index) =>
            index >= 0 && index < _availableSkills.Count ? _availableSkills[index] : null;
        // 포식 스킬의 독 추가 효과 중첩 수(HUD 툴팁이 읽음). 실제 적용은 아래 TryUseSelectedSkill의 PlayerSkillHitContext와 같은 값.
        internal int ConsumedPoisonStacks => _farewellData != null ? Mathf.Max(1, _farewellData.ConsumedPoisonStacks) : 1;
        public bool IsConsumedSkill(PlayerSkillBehaviour skill) =>
            _party != null && _party.CurrentSlot != null && skill != null && skill != _party.CurrentSlot.Skill;
        private readonly Dictionary<string, float> _nextUseTimes = new Dictionary<string, float>();
        private readonly Dictionary<string, float> _cooldownDurations = new Dictionary<string, float>();

        public bool IsBusy => _skillBehaviour != null && _skillBehaviour.IsBusy;
        public PlayerSkillBehaviour SelectedSkill => _skillBehaviour;
        public float CooldownRemaining => _skillBehaviour != null
            ? GetCooldownRemaining(_skillBehaviour.SkillId) : 0f;
        public event Action<PlayerSkillBehaviour> SkillUsed;
        /// <summary>스킬을 눌렀지만 재사용 대기가 남았거나 포만감이 모자라 나가지 않았다(화면·소리로 알려 줄 때 쓴다).</summary>
        internal event Action SkillRefused;

        internal void RearmGallerySkill()
        {
            if (!_input.GalleryControlled || _skillBehaviour == null) return;
            _nextUseTimes.Remove(_skillBehaviour.SkillId);
            _satiety.Restore(_satiety.Maximum);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void ResetDeveloperCooldowns()
        {
            _nextUseTimes.Clear();
            _cooldownDurations.Clear();
        }
#endif

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _aim = GetComponent<PlayerAim>();
            _movement = GetComponent<PlayerMovement>();
            _satiety = GetComponent<PlayerSatiety>();
            _buffs = GetComponent<PlayerBuffs>();
            _stats = GetComponent<PlayerStatCalculator>();
            _party = GetComponent<PlayerPartyController>();
            _farewell = GetComponent<PlayerFarewellController>();
            if (_skillBehaviour == null && _party == null)
            {
                Debug.LogError("PlayerSkillController: 사용할 스킬 컴포넌트를 연결해 주세요.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (!_input.isActiveAndEnabled) return;
            // Q와 E를 동시에 누르면 선택을 유지합니다.
            // 스킬을 바꾸면, 바꾸기 전에 일찍 눌러 둔 입력은 버립니다.
            if (_input.CycleSkillPressedThisFrame != _input.PreviousSkillPressedThisFrame &&
                TryCycleSkill(_input.PreviousSkillPressedThisFrame) && !_input.SkillPressedThisFrame)
                _input.UseSkill();
            // 쓰는 중인 스킬을 다시 누르는 조작(대지 돌진 멈추기)은 누른 순간에만 받습니다.
            if (!_input.SkillRequested || (IsBusy && !_input.SkillPressedThisFrame)) return;
            bool refused = _input.SkillPressedThisFrame && IsRefused();   // 쓰기 전에 본다(쓰고 나면 대기가 시작된다)
            if (!TryUseSelectedSkill())
            {
                if (refused) SkillRefused?.Invoke();
                return;
            }
            _input.UseSkill();
            // 스킬보다 먼저 눌러 둔 대시가 방금 시작한 돌진을 취소하지 않게 합니다.
            _input.UseDash();
        }

        // 지금은 물론이고 일찍 누른 입력을 기억하는 시간 안에도 나갈 수 없는가
        private bool IsRefused() =>
            !_input.GameplayBlocked && !IsBusy && _skillBehaviour != null && (_party == null || !_party.IsGameOver) &&
            (CooldownRemaining > _input.EarlyPressSeconds || !_satiety.CanSpend(GetSatietyCost(_skillBehaviour)));

        public float GetCooldownRemaining(string skillId)
        {
            return !string.IsNullOrEmpty(skillId) && _nextUseTimes.TryGetValue(skillId, out float nextTime)
                ? Mathf.Max(0f, nextTime - Time.time) : 0f;
        }

        public float GetCooldownDuration(string skillId) =>
            !string.IsNullOrEmpty(skillId) && _cooldownDurations.TryGetValue(skillId, out float duration) ? duration : 0f;

        // 교대 시 준비 동작과 보호막은 끝내고, 고유 스킬부터 목록을 다시 만듭니다.
        // 쿨타임 사전은 지우지 않아 같은 포식 스킬의 대기를 모든 동물이 공유합니다.
        internal void ResetForAnimal(PlayerSkillBehaviour native)
        {
            foreach (var skill in GetComponents<PlayerSkillBehaviour>()) skill.enabled = false;
            _availableSkills.Clear();
            if (native != null) _availableSkills.Add(native);
            if (_party != null)
                for (int i = 0; i < 3; i++)
                    if (_party.GetState(i) != null && IsDevoured(i))
                    {
                        PlayerSkillBehaviour skill = _party.GetSlot(i).Skill;
                        if (skill != null && !_availableSkills.Contains(skill)) _availableSkills.Add(skill);
                    }
            foreach (var skill in _availableSkills) skill.enabled = true;
            _skillBehaviour = native;
            _lastUsedSkill = null;
        }

        // 떠난 동물의 스킬입니다. 무한 모드에서 그 동물이 돌아온 뒤에도 이어받은 스킬은 남습니다.
        private bool IsDevoured(int slot) => _party.GetState(slot).Status == PlayerAnimalStatus.Consumed ||
            (_farewell != null && _farewell.HasReceived(slot, PlayerAnimalStatus.Consumed));

        public bool TryCycleSkill(bool previous = false)
        {
            if (!isActiveAndEnabled || !_input.isActiveAndEnabled || _input.GameplayBlocked ||
                IsBusy || _availableSkills.Count <= 1 ||
                (_party != null && (_party.SwappedThisFrame || _party.IsGameOver))) return false;
            int offset = previous ? _availableSkills.Count - 1 : 1;
            int next = (Mathf.Max(0, SelectedIndex) + offset) % _availableSkills.Count;
            return SelectSkill(_availableSkills[next]);
        }

        // Q는 선택만 바꿉니다. 이미 시작한 보호막이나 투사체는 선택 변경으로 끝나지 않습니다.
        public bool SelectSkill(PlayerSkillBehaviour skill)
        {
            if (IsBusy) return false;
            if (_party != null && _party.IsReady && skill != null && !_availableSkills.Contains(skill)) return false;
            if (skill != null && (skill.gameObject != gameObject || string.IsNullOrEmpty(skill.SkillId))) return false;
            _skillBehaviour = skill;
            return true;
        }

        public float GetSatietyCost(PlayerSkillBehaviour skill)
        {
            if (_satiety.IsInRestRoom) return 0f;

            float cost = _stats.CalculateSkillSatietyCost(skill.SatietyCost);
            var buff = _buffs != null ? _buffs.Find(BuffStat.AlternatingSkills) : null;
            return buff != null && _lastUsedSkill != null && _lastUsedSkill != skill
                ? cost * (1f - Mathf.Clamp01(buff.Amount)) : cost;
        }

        public bool TryUseSelectedSkill()
        {
            if (_input.GameplayBlocked || (_movement.BossEffects != null && _movement.BossEffects.BlocksSkill)) return false;
            PlayerSkillBehaviour skill = _skillBehaviour;
            // 진행 중 재입력은 새 사용이 아니므로 비용과 대기를 추가하지 않습니다.
            if (IsBusy)
            {
                if (!isActiveAndEnabled || !_input.isActiveAndEnabled ||
                    (_party != null && (_party.SwappedThisFrame || _party.IsGameOver))) return false;
                return skill.TryHandleReinput();
            }
            if ((_party != null && (_party.SwappedThisFrame || _party.IsGameOver)) ||
                !isActiveAndEnabled || !_input.isActiveAndEnabled || !_aim.isActiveAndEnabled ||
                !_aim.HasAimTarget || _movement.IsPerformingAction || !_satiety.isActiveAndEnabled ||
                IsBusy || skill == null || !skill.isActiveAndEnabled || string.IsNullOrEmpty(skill.SkillId) ||
                GetCooldownRemaining(skill.SkillId) > 0f)
            {
                return false;
            }

            bool consumed = IsConsumedSkill(skill);
            if (consumed && !CanInheritSkills) return false;
            float cost = GetSatietyCost(skill);
            float cooldown = _stats.CalculateSkillCooldown(skill.Cooldown);
            Vector2 target = _aim.AimWorldPosition;
            if (!_satiety.CanSpend(cost) || !skill.CanUse(target)) return false;

            // 시작 전에 비용을 확보하고, 동작 시작에 실패하면 즉시 돌려줍니다.
            if (!_satiety.TrySpend(cost)) return false;
            bool hasElement = consumed && _party.CurrentState != null;
            string skillId = skill.SkillId;
            bool resetsOnKill = _buffs != null && _buffs.Find(BuffStat.HuntingFlow) != null;
            PlayerSkillHitContext context = hasElement
                ? new PlayerSkillHitContext(_party.CurrentState.Data.Element, gameObject, _farewellData.ConsumedPoisonStacks, _farewellData.ConsumedPullDuration)
                : resetsOnKill ? new PlayerSkillHitContext(Element.None, gameObject, 0) : null;
            // 늦게 적중한 스킬도 발사 당시 기록한 스킬의 재사용 대기만 초기화합니다.
            if (resetsOnKill) context.OnDirectKill = () => _nextUseTimes.Remove(skillId);
            skill.SetHitContext(context);

            bool started = skill.TryUse(target);
            if (!started)
            {
                _satiety.Restore(cost);
                return false;
            }

            _lastUsedSkill = skill;
            // 슬롯이 바뀌어도 사용 당시의 전체 대기 시간을 기준으로 그립니다.
            _cooldownDurations[skillId] = cooldown;
            if (!resetsOnKill || !context.HasDirectKill) _nextUseTimes[skillId] = Time.time + cooldown;
            SkillUsed?.Invoke(skill);
            return true;
        }

        public bool TryCancelForDash()
        {
            if (_skillBehaviour == null || !IsBusy || !_skillBehaviour.AllowsDashCancel) return false;
            _skillBehaviour.CancelForDash();
            return !IsBusy && !_movement.IsPerformingAction;
        }

        private void OnDisable()
        {
            if (_movement != null && _lastUsedSkill != null) _movement.CancelMotion(_lastUsedSkill);
        }
    }
}
