using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AniWay
{
    /// <summary>이번 판에 얻은 버프 목록. 버프는 파티 전체에 걸리고 작별 뒤에도 남는다.
    /// 목록이 바뀔 때마다 목록 전체로 처음부터 다시 계산해 PlayerStatCalculator에 넣는다 → 몇 번을 다시 계산해도 쌓이지 않는다.
    /// 버프 창도 여기서 연다(보스를 처리했을 때, 무한 모드에서는 전투 방을 비웠을 때도): 창 프리팹과 스테이지별 후보군이 PlayerBase 프리팹에 연결돼 있어서 씬마다 따로 놓고 연결하지 않아도 된다.
    /// 목록은 이 몸체에 있다(세 스테이지가 씬 하나). 판을 이어 갈 때(저장한 판, 무한 모드의 다음 바퀴)는 RunSnapshot이 이름으로 적어 둔 목록을 돌려준다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStatCalculator), typeof(PlayerPartyController))]
    public sealed class PlayerBuffs : MonoBehaviour
    {
        private const int DefaultOfferCount = 2;                       // 후보군이 없는 스테이지에서 보여 줄 버프 수
        private const int RoomRewardPart = 1000, BossRewardPart = 1100;   // 후보를 뽑는 난수의 번호(방·보스의 번호와 겹치지 않게)

        [Tooltip("버프 선택 창 프리팹. 처음 고를 때 씬에 하나 만든다")]
        [SerializeField] private BuffSelectPanel _panelPrefab;
        [Tooltip("스테이지별 후보군. 각 후보군의 Stage 번호로 찾는다")]
        [SerializeField] private StageBuffPool[] _pools = new StageBuffPool[0];

        private readonly List<BuffStack> _owned = new List<BuffStack>();   // 받은 순서. 또 받은 버프는 횟수만 늘어난다
        private PlayerStatCalculator _stats;
        private PlayerPartyController _party;
        private readonly List<BuffData> _offer = new List<BuffData>();   // 이번에 보여 줄 후보
        private BuffSelectPanel _panel;
        private PlayerStageBuffEffects _effects;

        internal BuffStack Find(BuffStat stat) => _owned.Find(buff => buff.Stat == stat);

        /// <summary>가진 버프. 같은 버프를 여러 번 받아도 한 칸이다.</summary>
        public IReadOnlyList<BuffStack> Owned => _owned;
        /// <summary>이 버프를 몇 번 받았는지.</summary>
        internal int CountOf(BuffData buff) => StackOf(buff)?.Count ?? 0;
        private BuffStack StackOf(BuffData buff) => _owned.Find(stack => stack.Data == buff);
        public bool IsChoosing => _panel != null && _panel.IsOpen;

        /// <summary>적용 코드가 연결된 수치 종류인지. 아니면 후보에 내지 않는다(보이기만 하고 적용 안 되는 버프가 없게).</summary>
        public static bool IsConnected(BuffStat stat)
        {
            switch (stat)
            {
                case BuffStat.MaxHp:
                case BuffStat.BasicDamage:
                case BuffStat.AttackSpeed:
                case BuffStat.SkillPower:
                case BuffStat.SkillCooldown:
                case BuffStat.SkillCost:
                case BuffStat.SplitShot:
                case BuffStat.FollowThrough:
                case BuffStat.ReserveDash:
                case BuffStat.ShieldPulse:
                case BuffStat.VenomBurst:
                case BuffStat.LightStep:
                case BuffStat.SlowHunger:
                case BuffStat.HeartyMeal:
                case BuffStat.PurificationReward:
                case BuffStat.QuickDodge:
                case BuffStat.Ricochet:
                case BuffStat.FocusedHunt:
                case BuffStat.HuntingFlow:
                case BuffStat.LongThreat:
                case BuffStat.ClosePressure:
                case BuffStat.AlternatingSkills:
                case BuffStat.OverflowShield:
                    return true;
                default:
                    return false;
            }
        }

        private void Awake()
        {
            _stats = GetComponent<PlayerStatCalculator>();
            _party = GetComponent<PlayerPartyController>();
            _effects = GetComponent<PlayerStageBuffEffects>();
        }

        // 파티가 Awake에서 동물 상태를 만든 뒤에 한 번 맞춘다(이어 가는 판에서는 이어받은 목록으로)
        private void Start() => Apply();

        // 이어 가는 판: 얻어 둔 버프를 에셋 이름으로 찾아 이어받는다. 수치는 Start가 맞춘다
        internal void ContinueRun(IEnumerable<string> names)
        {
            BuffData[] known = _pools.Where(pool => pool != null).SelectMany(pool => pool.Candidates).Where(buff => buff != null).ToArray();
            foreach (string buffName in names)
            {
                BuffData buff = Array.Find(known, candidate => candidate.name == buffName);
                if (buff != null) Take(buff);
                else Debug.LogWarning($"[버프] 이어 가는 판에 적힌 '{buffName}'이 이 버전에 없어 뺍니다.", this);
            }
        }

        /// <summary>보스를 처리한 뒤의 버프 창을 연다. 낼 후보나 창 프리팹이 없으면 false → 부른 쪽은 버프 없이 넘어간다.</summary>
        public bool TryOpenSelection(int stage, Action chosen)
        {
            DrawOffer(stage, BossRewardPart + stage);
            return Open(Words.Of("{0}스테이지 버프 선택", stage), chosen);
        }

        /// <summary>전투 방을 비운 보상 창을 연다(무한 모드). room은 몇 번째 방인지(0부터). 낼 후보가 없으면 false.</summary>
        internal bool TryOpenRoomReward(int stage, int room)
        {
            DrawOffer(stage, RoomRewardPart + room);
            return Open(Words.Of("전투 방 보상"), null);
        }

        /// <summary>창을 열지 않고 하나를 무작위로 받는다. 개발자 이동으로 건너뛴 전투 방의 몫 → 적의 HP에 맞는 세기로 시험하게.</summary>
        internal void TakeRoomReward(int stage, int room)
        {
            DrawOffer(stage, RoomRewardPart + room);
            if (_offer.Count > 0) Add(_offer[0]);
        }

        private bool Open(string title, Action chosen)
        {
            if (_panelPrefab == null)
            {
                Debug.LogWarning("PlayerBuffs: 버프 창 프리팹이 비어 있어 버프 선택을 건너뜁니다.", this);
                return false;
            }
            if (_panel == null)
            {
                _panel = Instantiate(_panelPrefab);   // 창은 자기 캔버스가 있어 씬 맨 위에 만든다
                ScreenWords.Apply(_panel.gameObject);
            }
            return _panel.Open(this, _offer, title, chosen);
        }

        // 그 스테이지의 후보군에서 뽑는다. 후보군이 없거나(3스테이지) 남은 후보가 모자라면 모든 후보군을 섞어 뽑는다.
        // 난수는 이번 판의 시드에서 나온다 → 같은 시드, 같은 버프면 같은 후보. 시험 씬에서는 누를 때마다 다르게.
        private void DrawOffer(int stage, int part)
        {
            _offer.Clear();
            StageBuffPool own = FindPool(stage);
            int count = own != null ? own.OfferCount : DefaultOfferCount;
            if (own != null) own.AddTo(_offer, CanOffer);
            if (_offer.Count < count)
                foreach (StageBuffPool pool in _pools)
                    if (pool != null) pool.AddTo(_offer, CanOffer);
            StageBuffPool.KeepRandom(_offer, count, RunSeed.Value == 0 ? new System.Random() : RunSeed.For(part));
        }

        // 더 받을 수 없는 버프와, 받아도 아무것도 달라지지 않는 버프는 내지 않는다
        private bool CanOffer(BuffData buff) =>
            IsConnected(buff.Stat) && CanTakeMore(buff) && PartyCanUse(buff.Stat);

        /// <summary>이 버프를 한 번 더 받을 수 있는지. 기본 모드에서는 한 번씩이고, 무한 모드에서는 버프마다 정해진 횟수까지 쌓인다.</summary>
        internal bool CanTakeMore(BuffData buff) => CountOf(buff) < (RunSetup.IsEndless ? buff.MostCopies : 1);

        // 투사체·근접 전용이거나 특정 스킬이 있어야 하는 버프가 있다. 동물이 떠나면 그 버프를 쓸 동물이 파티에 하나도 없을 수 있다.
        // 쓰러진 동물은 보스를 처리하면 돌아오므로 있는 것으로 센다.
        private bool PartyCanUse(BuffStat stat)
        {
            switch (stat)
            {
                case BuffStat.SplitShot:
                case BuffStat.Ricochet:
                case BuffStat.LongThreat:
                    return CountMembers((slot, status) => Stays(status) && slot.Attack != null && slot.Attack.FiresProjectile) > 0;
                case BuffStat.FollowThrough:
                    return CountMembers((slot, status) => Stays(status) && slot.Attack != null && !slot.Attack.FiresProjectile) > 0;
                case BuffStat.ShieldPulse:   // 보호막 스킬: 포식으로 이어받아도 된다
                    return CountMembers((slot, status) => status != PlayerAnimalStatus.Returned && slot.Skill is TurtleShieldSkill) > 0;
                case BuffStat.VenomBurst:    // 중독: 코브라가 떠나도 습성(귀향)이나 스킬(포식)로 남는다
                    return CountMembers((slot, status) => slot.Data != null && (slot.Data.NativeTraits & PlayerTraitKind.PoisonFangs) != 0) > 0;
                case BuffStat.AlternatingSkills:   // 번갈아 쓸 스킬이 둘은 있어야 한다
                    return CountMembers((slot, status) => status != PlayerAnimalStatus.Returned && slot.Skill != null) > 1;
                default:
                    return true;
            }
        }

        private static bool Stays(PlayerAnimalStatus status) =>
            status == PlayerAnimalStatus.Available || status == PlayerAnimalStatus.Defeated;

        // 지난 바퀴에 포식으로 스킬을 이어받은 동물은, 이번 바퀴에 귀향했어도 스킬이 남아 있으므로 포식으로 센다(무한 모드).
        private int CountMembers(Func<PlayerAnimalSlot, PlayerAnimalStatus, bool> match)
        {
            TryGetComponent(out PlayerFarewellController farewell);
            int count = 0;
            for (int i = 0; i < RunSetup.PartySize; i++)
            {
                PlayerAnimalSlot slot = _party.GetSlot(i);
                PlayerAnimalState state = _party.GetState(i);
                if (slot == null || state == null) continue;
                bool leftSkill = state.Status == PlayerAnimalStatus.Returned && farewell != null &&
                    farewell.HasReceived(i, PlayerAnimalStatus.Consumed);
                if (match(slot, leftSkill ? PlayerAnimalStatus.Consumed : state.Status)) count++;
            }
            return count;
        }

        public StageBuffPool FindPool(int stage)
        {
            foreach (StageBuffPool pool in _pools)
                if (pool != null && pool.Stage == stage) return pool;
            return null;
        }

        /// <summary>버프 하나를 얻는다. Console에 바뀌기 전 → 후 값을 적는다.</summary>
        public bool Add(BuffData buff)
        {
            if (buff == null || !IsConnected(buff.Stat)) return false;
            string before = Describe(buff.Stat);
            BuffStack stack = Take(buff);
            Apply();
            Debug.Log($"[버프] {stack.ShownName} {stack.AmountText}: {before} → {Describe(buff.Stat)}", this);
            return true;
        }

        private BuffStack Take(BuffData buff)
        {
            BuffStack stack = StackOf(buff);
            if (stack != null) stack.Count++;
            else _owned.Add(stack = new BuffStack(buff));
            return stack;
        }

        /// <summary>모두 지운다(시험용).</summary>
        public void Clear()
        {
            _owned.Clear();
            if (_effects != null) _effects.Clear();
            Apply();
        }

        /// <summary>이 종류 버프의 크기. 여러 번 받았으면 쌓인 크기다(BuffData.AmountAt). 예: 20% 두 번이면 0.4. 없으면 0</summary>
        public float Total(BuffStat stat)
        {
            float sum = 0f;
            foreach (BuffStack buff in _owned)
                if (buff.Stat == stat) sum += buff.Amount;
            return sum;
        }

        // 늘리는 배율은 1 + 합, 줄이는 배율은 1 − 합. 피해·위력은 증가분(합)을 그대로 넘긴다 → 최종타 같은 다른 배율과 더하려고
        private void Apply()
        {
            _stats.SetSkillMultipliers(1f - Total(BuffStat.SkillCooldown), 1f - Total(BuffStat.SkillCost));
            _stats.SetCombatMultipliers(1f + Total(BuffStat.MaxHp), Total(BuffStat.BasicDamage),
                1f + Total(BuffStat.AttackSpeed), Total(BuffStat.SkillPower));
            _stats.SetMovementMultipliers(1f + Total(BuffStat.LightStep), 1f,
                Mathf.Max(.1f, 1f - Total(BuffStat.QuickDodge)));
            _party.SetMaxHpMultiplier(_stats.MaxHpMultiplier);
        }

        /// <summary>수치 하나를 글로 적는다. Console 기록과 시험 화면에서 쓴다.</summary>
        public string Describe(BuffStat stat)
        {
            switch (stat)
            {
                case BuffStat.MaxHp: return $"최대 HP ×{_stats.MaxHpMultiplier:0.00}{CurrentHpText()}";
                case BuffStat.BasicDamage: return $"기본 공격 피해 +{_stats.BasicDamageBonus:0%}";
                case BuffStat.AttackSpeed: return $"공격 간격 ÷{_stats.AttackSpeedMultiplier:0.00}";
                case BuffStat.SkillPower: return $"스킬 위력 +{_stats.SkillPowerBonus:0%}";
                case BuffStat.SkillCooldown: return $"스킬 재사용 대기 ×{_stats.SkillCooldownMultiplier:0.00}";
                case BuffStat.SkillCost: return $"스킬 포만감 비용 ×{_stats.SkillSatietyCostMultiplier:0.00}";
                default:
                    var buff = Find(stat);
                    return buff != null ? buff.Description : "없음";
            }
        }

        private string CurrentHpText()
        {
            PlayerAnimalState state = _party.CurrentState;
            return state != null ? $" (지금 동물 HP {state.Hp}/{state.MaxHp})" : "";
        }
    }
}
