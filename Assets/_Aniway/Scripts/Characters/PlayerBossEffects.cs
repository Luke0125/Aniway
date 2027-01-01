using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PlayerBossEffects : MonoBehaviour
    {
        [SerializeField] private Transform _visual;
        [SerializeField, Min(0f)] private float _liftHeight = .65f;
        private Vector3 _visualBase;
        private float _launchStartedAt;
        private bool _visualLifted;
        private PlayerHealth _health;
        private PlayerMovement _movement;
        private PlayerPartyController _party;
        private float _mudUntil, _mudSpeed = 1f, _rollUntil, _launchUntil, _silenceUntil, _rootUntil;
        private const float RollBleedInterval = .5f;
        private float _rollBleedNextAt;
        private int _rollBleedDamage;
        private GameObject _rollSource;
        private const float CharmStopDistance = 1.2f;
        private float _charmUntil, _charmSpeed;
        private GameObject _charmSource;
        private readonly List<BossGroundZone> _mudZones = new List<BossGroundZone>();
        private readonly float[] _poisonUntil = new float[RunSetup.PartySize];
        private readonly float[] _poisonNext = new float[RunSetup.PartySize];
        private readonly int[] _poisonStacks = new int[RunSetup.PartySize];

        public bool BlocksMovement => Time.time < Mathf.Max(_rollUntil, Mathf.Max(_rootUntil, _launchUntil));
        public bool BlocksAttack => IsLaunched || IsCharmed;
        public bool BlocksSkill => BlocksAttack || HasSilence;
        internal bool HasSilence => Time.time < _silenceUntil;
        internal bool HasDeathRoll => Time.time < _rollUntil;
        private bool IsLaunched => Time.time < _launchUntil;
        /// <summary>극락조에게 홀려 그쪽으로 걸어가는 중인가. 공격과 스킬을 쓸 수 없고, 대시나 교대로 풀린다.</summary>
        internal bool IsCharmed => Time.time < _charmUntil && _charmSource != null;
        public float MoveMultiplier
        {
            get
            {
                if (BlocksMovement) return 0f;
                float speed = Time.time < _mudUntil ? _mudSpeed : 1f;
                var zone = MudAtFeet();
                return zone != null ? Mathf.Min(speed, zone.SpeedMultiplier) : speed;
            }
        }

        /// <summary>홀린 동안의 걸음(m/초). 홀린 쪽 바로 앞에서는 멈춘다.</summary>
        internal Vector2 CharmVelocity(Vector2 from)
        {
            Vector2 toward = (Vector2)_charmSource.transform.position - from;
            return toward.magnitude > CharmStopDistance ? toward.normalized * (_charmSpeed * MoveMultiplier) : Vector2.zero;
        }

        internal void AddMudZone(BossGroundZone zone) => _mudZones.Add(zone);
        internal void RemoveMudZone(BossGroundZone zone) => _mudZones.Remove(zone);

        private BossGroundZone MudAtFeet()
        {
            if (_mudZones.Count == 0 || !_health.IsAlive || _health.IsInvulnerable) return null;
            BossGroundZone chosen = null;
            foreach (var zone in _mudZones)
            {
                if (zone != null && zone.Contains(_health.Position) &&
                    (chosen == null || zone.SpeedMultiplier < chosen.SpeedMultiplier ||
                     (zone.SpeedMultiplier == chosen.SpeedMultiplier && zone.EndsAt > chosen.EndsAt)))
                    chosen = zone;
            }
            return chosen;
        }

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
            _party = GetComponent<PlayerPartyController>();
            if (_visual != null) _visualBase = _visual.localPosition;
        }

        private void OnEnable()
        {
            _party.Swapped += OnSwap;
            _movement.MotionStarted += OnMotionStarted;
        }

        private void OnDisable()
        {
            _party.Swapped -= OnSwap;
            _movement.MotionStarted -= OnMotionStarted;
            if (_visualLifted && _visual != null) _visual.localPosition = _visualBase;
            _visualLifted = false;
        }

        private void LateUpdate()
        {
            if (_visual == null) return;
            if (IsLaunched)
            {
                float t = Mathf.InverseLerp(_launchStartedAt, _launchUntil, Time.time);
                _visual.localPosition = _visualBase + Vector3.up * (Mathf.Sin(t * Mathf.PI) * _liftHeight);
                _visualLifted = true;
            }
            else if (_visualLifted)
            {
                _visual.localPosition = _visualBase;
                _visualLifted = false;
            }
        }

        private void OnSwap(int oldIndex, int newIndex, bool automatic)
        {
            ClearDeathRoll();
            ClearCharm();
            _silenceUntil = 0f;
            _rootUntil = 0f;
        }

        // 홀린 동안 시작할 수 있는 이동은 대시뿐입니다. 대시하면 정신을 차립니다.
        private void OnMotionStarted(MonoBehaviour owner) => ClearCharm();

        internal void ClearCharmFrom(GameObject source)
        {
            if (_charmSource == source) ClearCharm();
        }

        private void ClearCharm()
        {
            _charmUntil = 0f;
            _charmSource = null;
        }

        internal void ClearDeathRollFrom(GameObject source)
        {
            if (_rollSource == source) ClearDeathRoll();
        }

        private void ClearDeathRoll()
        {
            _rollUntil = 0f;
            _rollBleedNextAt = 0f;
            _rollBleedDamage = 0;
            _rollSource = null;
        }

        // tick: 장판처럼 시간마다 주는 피해면 true → 맞음이 아니라 정화를 끊지 않는다(PlayerHealth.TakeTickDamage)
        // 반환값: 맞았나. 대시 무적이나 보호막으로 피했으면 false
        internal static bool Hit(IDamageable target, DamageInfo damage, BossPlayerEffect effect,
            float seconds, float secondary, bool applyOnZeroDamage = false, bool tick = false,
            int deathRollBleedDamage = 0)
        {
            if (!(target is PlayerHealth health) || !health.IsAlive) return false;
            var status = health.GetComponent<PlayerBossEffects>();
            int slot = status != null ? status._party.CurrentSlotIndex : -1;
            bool accepted = damage.Amount > 0 ? (tick ? health.TakeTickDamage(damage) : health.TakeDamage(damage))
                : applyOnZeroDamage && !health.IsInvulnerable;
            if (accepted && effect != BossPlayerEffect.None && status != null &&
                slot == status._party.CurrentSlotIndex && health.IsAlive)
                status.Apply(effect, seconds, secondary, deathRollBleedDamage, damage.Source);
            return accepted;
        }

        private void Apply(BossPlayerEffect effect, float seconds, float secondary, int deathRollBleedDamage, GameObject source)
        {
            float until = Time.time + Mathf.Max(0f, seconds);
            switch (effect)
            {
                case BossPlayerEffect.Mud:
                    _mudUntil = until;
                    _mudSpeed = Mathf.Clamp01(secondary);
                    break;
                case BossPlayerEffect.DeathRoll:
                    if (seconds > 0f && deathRollBleedDamage > 0)
                    {
                        if (_rollBleedDamage == 0 || Time.time >= _rollUntil)
                            _rollBleedNextAt = Time.time + RollBleedInterval;
                        _rollBleedDamage = deathRollBleedDamage;
                    }
                    _rollUntil = Mathf.Max(_rollUntil, until);
                    _rollSource = source;
                    break;
                case BossPlayerEffect.Launch:
                    if (until > _launchUntil)
                    {
                        _launchStartedAt = Time.time;
                        _launchUntil = until;
                    }
                    break;
                case BossPlayerEffect.Silence:
                    _silenceUntil = Mathf.Max(_silenceUntil, until);
                    _rootUntil = Mathf.Max(_rootUntil, Time.time + secondary);
                    break;
                case BossPlayerEffect.Charm:
                    _charmUntil = until;
                    _charmSpeed = secondary;
                    _charmSource = source;
                    break;
                case BossPlayerEffect.Poison:
                    int slot = _party.CurrentSlotIndex;
                    if (slot < 0) return;
                    if (Time.time >= _poisonUntil[slot])
                    {
                        _poisonStacks[slot] = 0;
                        _poisonNext[slot] = Time.time + 1f;
                    }
                    _poisonUntil[slot] = until;
                    _poisonStacks[slot] = Mathf.Min(5, _poisonStacks[slot] + 1);
                    break;
            }
            if (BlocksMovement) _movement.CancelCurrentMotion();
        }

        private void Update()
        {
            UpdateRollBleed();
            for (int slot = 0; slot < _poisonStacks.Length; slot++)
            {
                if (_poisonStacks[slot] == 0 || Time.time < _poisonNext[slot]) continue;
                if (_poisonNext[slot] > _poisonUntil[slot] + .001f || !_party.IsPlayable(slot))
                {
                    _poisonStacks[slot] = 0;
                    continue;
                }
                _poisonNext[slot] += 1f;
                PlayerAnimalState animal = _party.GetState(slot);
                int damage = Mathf.Min(_poisonStacks[slot], animal.Hp - 1);
                if (damage <= 0) continue;
                if (slot == _party.CurrentSlotIndex)
                    _health.TakeTickDamage(new DamageInfo { Amount = damage, AttackName = "중독", Element = Element.Poison });
                else
                    animal.LoseHp(damage);
            }
        }

        private void UpdateRollBleed()
        {
            // 마지막 틱이 속박 종료 시각과 같으면 그 틱까지 적용합니다.
            while (_rollBleedDamage > 0 && _health.IsAlive && Time.time >= _rollBleedNextAt &&
                _rollBleedNextAt <= _rollUntil + .001f)
            {
                _rollBleedNextAt += RollBleedInterval;
                _health.TakeTickDamage(new DamageInfo { Amount = _rollBleedDamage, AttackName = "출혈" });
            }
            if (_rollUntil > 0f && Time.time >= _rollUntil) ClearDeathRoll();
        }

        public void AppendStatus(StringBuilder text)
        {
            var mud = MudAtFeet();
            Append(text, Words.Of("진흙"), mud != null ? Mathf.Max(mud.EndsAt, _mudUntil) : _mudUntil);
            Append(text, Words.Of("데스롤 · 교대로 해제"), _rollUntil);
            if (_rollBleedDamage > 0) Append(text, Words.Of("출혈 · 교대로 해제"), _rollUntil);
            if (IsCharmed) Append(text, Words.Of("유혹 · 대시나 교대로 해제"), _charmUntil);
            Append(text, Words.Of("띄워 올림"), _launchUntil);
            Append(text, Words.Of("스킬 봉인 · 교대로 해제"), _silenceUntil);
            Append(text, Words.Of("속박"), _rootUntil);
            int slot = _party.CurrentSlotIndex;
            if (slot >= 0 && _poisonStacks[slot] > 0) Append(text, Words.Of("중독"), _poisonUntil[slot]);
        }

        private static void Append(StringBuilder text, string name, float until)
        {
            if (Time.time < until) text.Append(Words.Of("{0} {1:0.0}초", name, until - Time.time)).Append("   ");
        }
    }
}
