using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>보스 두뇌 = 상태 머신. 잡몹 두뇌(EnemyBrain)와 따로 두어 잡몹을 복잡하게 만들지 않는다. HP·상태 효과는 잡몹과 같은 코드(EnemyHealth·EnemyStatus)를 쓴다.
    /// Intro(무적) → Move → Telegraph → Attack → Recover → Move …
    /// 35% 아래로 내려가는 피해 → 바로 아래에서 멈춤 → Transition(1초 무적) → 격앙·기둥 → 기둥을 다 끝내면 Stunned(영구 기절) → 본체 정화.
    /// HP가 0이면 언제든 Dead(처치). 경직은 Stagger.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth), typeof(EnemyStatus))]
    public class BossBrain : MonoBehaviour, IEnemyBody, IPullReceiver, ICombatState
    {
        public enum State { Intro, Move, Telegraph, Attack, Recover, Stagger, Transition, Stunned, Dead }

        const float TargetSearchInterval = 0.5f;

        [SerializeField] EnemyData _data;
        [SerializeField] BossData _settings;
        [Tooltip("예고 그림들. 주사기 3줄처럼 여러 개를 함께 쓴다")]
        [SerializeField] AttackTelegraph[] _telegraphs = new AttackTelegraph[0];
        [SerializeField] SpriteRenderer _sprite;
        [SerializeField] Animator _motionAnimator;
        [SerializeField] LayerMask _targetLayers;
        [SerializeField] LayerMask _wallLayers;

        readonly BossPillarSet _pillars = new BossPillarSet();
        readonly BossHazards _hazards = new BossHazards();
        readonly EnemyStuckWatch _stuck = new EnemyStuckWatch();
        readonly List<FrameFx> _warningArt = new List<FrameFx>();   // 예고와 함께 치우는 그림(극락조의 조명)
        Rigidbody2D _rb;
        Collider2D _body, _passedBody;   // _passedBody: 습성으로 지나치는 중인 플레이어의 몸
        EnemyHealth _health;
        EnemyStatus _status;
        BossMover _mover;
        BossPatternChooser _chooser;
        float _nextTargetSearch;
        float _spawnedAt;
        float _pendingStagger;
        bool _enraged;
        int _strikes;   // 지금 패턴에서 나간 타격 수(이어지는 공격 알림에 쓴다)
        BossBurrowEffect _burrowEffect;
        BossFlight _flight;             // 나는 공격이 있는 보스만 생긴다
        Vector2 _burrowOrigin;
        BossMotion _motion;             // 공격·약해짐·기절 동작. Animator가 없으면 null
        BossFacing _motionDirection;
        bool _motionWalking;
        bool _motionPlayed;             // 동작이 끝난 뒤 걷기·대기를 다시 틀어야 한다
        bool _stepping;
        bool _turnedAway;               // 등장할 때 돌아서기 전까지 등을 보인다
        Vector2 _attackFacing;
        float _telegraphStartedAt;   // 지금 패턴의 예고를 시작한 시각
        ScorpionAttackPose _sequencePose;
        float _fullRecoveryUntil;
        ScorpionClawsPattern _closeInClaws;
        ScorpionStingFanPattern _closeInStingFan;
        float? _closeInAt;
        bool _closingIn;

        internal Vector2 RenderedFacing
        {
            get
            {
                if (_motionAnimator == null) return _sprite != null && _sprite.flipX ? Vector2.left : Vector2.right;
                return _motionDirection switch
                {
                    BossFacing.Left => Vector2.left,
                    BossFacing.Right => Vector2.right,
                    BossFacing.Back => Vector2.up,
                    _ => Vector2.down,
                };
            }
        }

        public State Current { get; private set; }
        public BossRoom Room { get; private set; }
        public Transform Target { get; private set; }
        public System.Random Rng { get; private set; }
        public BossPatternData CurrentPattern { get; private set; }
        public EnemyData Data => _data;
        /// <summary>몸 그림(머리 위 표시의 높이를 잴 때 쓴다). 없을 수 있다.</summary>
        public SpriteRenderer BodySprite => _sprite;
        public BossData Settings => _settings;
        public EnemyHealth Health => _health;
        public EnemyStatus Status => _status;
        public BossHazards Hazards => _hazards;
        public BossPillarSet Pillars => _pillars;
        public BossPatternChooser Chooser => _chooser;
        public AttackTelegraph[] Telegraphs => _telegraphs;
        public LayerMask TargetLayers => _targetLayers;
        public LayerMask WallLayers => _wallLayers;
        public LayerMask GroundObstacleLayers => _wallLayers.value | SwampTerrain.Mask;
        public Vector2 Position => _rb.position;
        public Vector2 TargetPosition => Target != null ? (Vector2)Target.position : Position;
        internal ScorpionAttackPose SequencePose => _sequencePose != null ? _sequencePose
            : (_sequencePose = gameObject.AddComponent<ScorpionAttackPose>());
        internal BossFlight Flight => _flight != null ? _flight : (_flight = gameObject.AddComponent<BossFlight>());

        // 다른 담당이 읽는 값(읽기 전용)
        public bool IsBoss => true;
        public bool IsSuperArmor => false;
        public bool IsTelegraphing => Current == State.Telegraph;
        public bool IsWeakened { get; private set; }
        public bool IsBurrowed { get; private set; }
        private BossPurifyChannel _purifyChannel;
        private Vector2 _stillCenter;
        private float _stillSince;
        internal float SecondsSinceSpawn => Time.time - _spawnedAt;
        internal bool IsChannelingPillar => _purifyChannel != null && _purifyChannel.IsChannelingPillar;
        /// <summary>등장 장면(BossEntranceScene)이 보이는 동안 켜진다. 켜져 있으면 장면이 끝난 뒤에 싸움을 시작한다.</summary>
        internal bool InEntranceScene { get; set; }
        public float StationarySeconds => IsChannelingPillar ? 0f : Time.time - _stillSince;
        public bool IsEnraged => _enraged;
        internal float EnragedDamageReduction => IsEnraged && !IsPermanentlyStunned
            ? _settings.EnragedDamageReduction : 0f;
        public bool IsPermanentlyStunned => Current == State.Stunned;
        /// <summary>습성 동작(극락조의 무대 쓸기, 북극곰의 예민한 코)을 하는 중인가. 경직이나 전환으로 끊기면 바로 꺼진다 → 습성 쪽은 이 값을 보고 그림을 치운다.</summary>
        internal bool IsInHabit { get; private set; }
        /// <summary>직접 받는 피해에 곱하는 값. 습성이 빈틈을 만드는 동안만 1보다 크고, 하던 일이 끊기면 1로 돌아간다.</summary>
        internal float DamageTakenMultiplier { get; set; } = 1f;
        public int PillarCount => _pillars.Count;
        public float PillarProgress(int index) => _pillars.ProgressOf(index);
        internal Vector2 PillarPosition(int index) => _pillars.PositionOf(index);

        // 다른 담당이 듣는 알림. 방(BossRoom)이 Inspector용 이벤트로 넘긴다
        public event Action Weakened, Staggered, PermanentlyStunned, Killed, Purified, MinionKilled;
        /// <summary>35% 아래로 내려간 바로 그 순간(1초 무적 전환이 시작될 때). Weakened는 전환이 끝나고 기둥이 생길 때 온다.</summary>
        public event Action WeakenStarted;
        internal static event Action<BossBrain, BossPatternData, BossCast, float> AnyTelegraphed;
        internal static event Action<BossBrain, BossPatternData, BossCast> AnyAttackPerformed;
        /// <summary>한 패턴 안에서 이어지는 공격이 나간 순간(엇갈린 집게의 두 번째, 꼬리 찍기의 두 번째·세 번째…). 숫자는 몇 번째 타격인지(2부터).</summary>
        internal static event Action<BossBrain, BossPatternData, int> AnyFollowUpPerformed;
        internal static event Action<BossBrain, BossAreaPattern> AnyBurrowTravelStarted;
        /// <summary>습성 동작이 시작된 순간(극락조가 무대를 쓸기 시작할 때, 북극곰이 냄새를 맡을 때). 소리가 듣는다.</summary>
        internal static event Action<BossBrain> AnyHabitAct;
        /// <summary>달리다가 벽에 부딪힌 순간(북극곰). 소리가 듣는다.</summary>
        internal static event Action<BossBrain> AnyWallHit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAttackFxEvents()
        {
            AnyTelegraphed = null;
            AnyAttackPerformed = null;
            AnyFollowUpPerformed = null;
            AnyBurrowTravelStarted = null;
            AnyHabitAct = null;
            AnyWallHit = null;
        }

        // 패턴 사이 시간에 곱하는 값. 격앙과 난이도가 줄인다
        float Haste => (_enraged ? 1f / _settings.EnragedSpeed : 1f) / RunDifficulty.BossSpeed;
        internal float ReuseDuration(BossPatternData pattern) =>
            pattern.ReuseSeconds * (_enraged ? _settings.EnragedReuseMultiplier : 1f);

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _body = GetComponent<Collider2D>();
            _health = GetComponent<EnemyHealth>();
            _status = GetComponent<EnemyStatus>();
            _purifyChannel = GetComponent<BossPurifyChannel>();
            _spawnedAt = Time.time;
            _stillSince = _spawnedAt;
            if (_data == null || _settings == null || _data.BodyRadius <= 0f || _data.MoveRules == null)
            {
                Debug.LogError($"{name}: BossBrain의 데이터가 비어 있다. 메뉴 AniWay → 연구원 보스 시험 씬 만들기를 누른다", this);
                enabled = false;
                return;
            }
            // 몸의 반지름과 재질은 잡몹과 같이 데이터 값을 쓴다. 콜라이더는 끄지 않는다(정화 판정이 쓴다)
            if (_body is CircleCollider2D circle) circle.radius = _data.BodyRadius;
            if (_body != null)
            {
                _body.sharedMaterial = _data.MoveRules.BodyMaterial;
                // 몸 충돌은 유지하고, 플레이어가 주는 밀림만 받지 않습니다.
                _body.forceReceiveLayers = _body.forceReceiveLayers.value & ~_targetLayers.value;
            }
            GroundShadow.Follow(_sprite);
            if (_motionAnimator != null) _motion = new BossMotion(_motionAnimator, _sprite);
            Rng = RunSeed.For(_settings.Seed);
            _mover = new BossMover(_settings, _data, GroundObstacleLayers, _targetLayers, Rng);
            _chooser = new BossPatternChooser(Rng);
            if (_settings.ScorpionCloseInDelay > 0f)
            {
                foreach (BossPatternData pattern in _settings.Patterns)
                {
                    if (pattern is ScorpionClawsPattern claws) _closeInClaws = claws;
                    if (pattern is ScorpionStingFanPattern stingFan) _closeInStingFan = stingFan;
                }
            }
            foreach (AttackTelegraph telegraph in _telegraphs)
                if (telegraph != null) telegraph.SetAnimalWarning(_data.Element, bossPreview: true);
        }

        /// <summary>방이 보스를 만든 직후 부른다. 자리(장치·기둥·드론)는 방에 있다.</summary>
        public void Setup(BossRoom room) => Room = room;

        void Start()
        {
            // 35% 바로 아래를 HP의 바닥으로 둔다 → 큰 피해 한 번에 전환을 건너뛰지 못한다
            _health.HpFloor = Mathf.CeilToInt(_health.MaxHp * _data.WeakenRatio) - 1;
            _health.DamageReported += OnDamageReported;
            _health.OnDied.AddListener(() => Killed?.Invoke());
            _health.OnPurified.AddListener(() => Purified?.Invoke());
            _pillars.AllDone += EnterPermanentStun;
            FindTarget();
            StartCoroutine(IntroRoutine());
        }

        void Update()
        {
            if (Target == null && Time.time >= _nextTargetSearch) FindTarget();
            if (Target == null) return;
            Vector2 offset = TargetPosition - _stillCenter;
            if (Mathf.Abs(offset.x) > 1f || Mathf.Abs(offset.y) > 1f ||
                (_purifyChannel != null && _purifyChannel.IsChannelingPillar))
            {
                _stillCenter = TargetPosition;
                _stillSince = Time.time;
            }
        }

        void FindTarget()
        {
            _nextTargetSearch = Time.time + TargetSearchInterval;
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) Target = go.transform;
        }

        void FixedUpdate()
        {
            bool walking = Current == State.Move && Target != null;
            Vector2 v = walking
                ? _mover.Velocity(Position, TargetPosition, _data.MoveSpeed * _status.MoveSpeedMultiplier, _enraged, CloseInRange())
                : Vector2.zero;
            RigidbodyUtil.SetVelocity(_rb, v);
            WatchStuck(walking && v.sqrMagnitude > 0f);
        }

        float? CloseInRange()
        {
            if (!_closeInAt.HasValue) return null;
            float distance = Vector2.Distance(Position, TargetPosition);
            float clawsRange = _closeInClaws.StartRange;
            if (distance >= _closeInStingFan.MinimumDistance || (!_closingIn && distance <= clawsRange))
            {
                ResetCloseIn();
                return null;
            }
            if (Time.time < _closeInAt.Value) return null;
            // 접근을 시작하면 집게 사거리에 막 들어왔을 때 다시 옆걸음으로 돌아가지 않습니다.
            _closingIn = true;
            return Mathf.Max(0f, clawsRange - 0.1f);
        }

        void ResetCloseIn()
        {
            _closeInAt = null;
            _closingIn = false;
        }

        void WatchStuck(bool walking)
        {
            var rules = _data.MoveRules;
            bool pressingWall = walking && _body != null && _body.IsTouchingLayers(GroundObstacleLayers);
            if (_stuck.Update(Position, pressingWall, Time.time, rules.StuckSeconds, rules.StuckMinMove))
                EnemyMoveLog.Stuck(_data.DisplayName, Position, rules.StuckSeconds, rules.FieldOnlySeconds);
        }

        void LateUpdate()
        {
            if (_motionAnimator == null)
            {
                if (_sprite != null && Target != null && !(CurrentPattern is BossTailSweepPattern))
                    _sprite.flipX = Target.position.x < transform.position.x;
                return;
            }
            // 공격·약해짐·기절 동작이 나오는 동안에는 걷기·대기로 바꾸지 않고 방향도 그대로 둔다
            if (_motion.Tick())
            {
                _motionDirection = _motion.Facing;
                _motionPlayed = true;
                return;
            }

            Vector2 velocity = _rb.linearVelocity;
            bool walking = _stepping || (Current == State.Move && Target != null && velocity.sqrMagnitude > 0.0001f);
            Vector2 facing = walking ? velocity : TargetPosition - Position;
            if (Current == State.Telegraph || Current == State.Attack) facing = _attackFacing;
            if (_turnedAway) facing = Vector2.up;

            BossFacing direction = FacingOf(facing);
            if (direction == _motionDirection && walking == _motionWalking && !_motionPlayed) return;

            float progress = walking && _motionWalking && !_motionPlayed
                ? _motionAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime % 1f
                : 0f;
            if (_sprite != null) _sprite.flipX = false;   // 한쪽만 그린 동작을 뒤집어 보인 뒤일 수 있다
            _motion.Show((walking ? "Walk" : "Idle") + direction, progress);
            _motionDirection = direction;
            _motionWalking = walking;
            _motionPlayed = false;
        }

        BossFacing FacingOf(Vector2 facing) => BossMotion.FacingOf(facing, _motionDirection);

        // 옆모습 하나만 그린 동작을 왼쪽으로 뒤집을지. 옆을 보고 있었으면 그쪽, 아니면 플레이어가 있는 쪽
        bool LooksLeft => _motionDirection == BossFacing.Left ||
            (_motionDirection != BossFacing.Right && TargetPosition.x < Position.x);

        /// <summary>준비 동작을 seconds(예고 시간)에 맞춰 보이고, 공격이 나갈 때까지 마지막 자세로 버틴다. 이름이 비었거나 그림이 없으면 지금 그림 그대로다.</summary>
        internal void PlayWindup(string motion, float seconds)
        {
            if (_motion == null) return;
            _motionDirection = FacingOf(_attackFacing);
            _motion.Windup(motion, _motionDirection, LooksLeft, seconds);
        }

        /// <summary>타격 동작. 실제로 맞는 순간에 부른다.</summary>
        internal void PlayStrike(string motion)
        {
            // 때린 순간 쓰러진 동물 대신 나온 동물의 공격에 약해지거나 쓰러졌으면, 이미 시작한 그 동작을 덮지 않는다
            if (_motion == null || Current != State.Attack) return;
            _motionDirection = FacingOf(_attackFacing);
            _motion.Strike(motion, _motionDirection, LooksLeft);
        }

        /// <summary>쓰러지는 동작을 시작하고 걸리는 시간(초)을 돌려준다. 그림이 없으면 0이다.</summary>
        internal float PlayDown() => _motion != null ? _motion.Down(_motionDirection, LooksLeft) : 0f;

        IEnumerator IntroRoutine()
        {
            Current = State.Intro;
            Protect(true);
            StartCoroutine(EntranceMotion());
            yield return new WaitForSeconds(_settings.IntroSeconds);
            if (InEntranceScene)
            {
                while (InEntranceScene) yield return null;
                // 장면에 더 쓴 시간은 세지 않는다 → 몇 초 뒤부터 쓰는 공격이 장면이 없을 때와 같은 때에 나온다
                _spawnedAt = Time.time - _settings.IntroSeconds;
                _stillCenter = TargetPosition;
                _stillSince = Time.time;
            }
            Protect(false);
            yield return MainLoop();
        }

        // 등장 동작: 땅속에서 솟거나(악어·전갈) 등을 보이고 서 있다가 돌아서서(연구원) 포효한다.
        // 보이는 것만 바꾼다. 움직이지 않고 맞지 않는 시간은 IntroRoutine이 정한다
        IEnumerator EntranceMotion()
        {
            BossFxData fx = _settings.Fx;
            if (_motion == null || _sprite == null || fx == null) yield break;
            if (_settings.IntroSeconds <= fx.EntranceRoarAt) yield break;   // 동작이 들어갈 시간이 없으면 바로 서 있는다
            float startedAt = Time.time;
            bool left = TargetPosition.x < Position.x;
            BossFacing side = left ? BossFacing.Left : BossFacing.Right;
            if (fx.RisesFromGround)
            {
                if (_burrowEffect == null) _burrowEffect = gameObject.AddComponent<BossBurrowEffect>();
                bool hidden = _burrowEffect.Sink(_sprite, fx, BossBurrowEffect.Duration);
                if (hidden) _burrowEffect.Sample(1f);
                while (Time.time - startedAt < fx.EntranceRiseAt)
                {
                    if (hidden) _burrowEffect.ShowTravelRipple((Time.time - startedAt) / fx.EntranceRiseAt);
                    yield return null;
                }
                _burrowEffect.Rise(BossBurrowEffect.Duration);
                _motion.Strike("Emerge", side, left);
                FrameFx burst = FrameFx.Spawn(fx.EntranceBurst, Position);
                if (burst != null) burst.SortRelativeTo(_sprite, 1);   // 터지는 진흙·모래가 솟는 몸을 앞에서 가린다
                ScreenShake.Play(fx.EntranceShakeSeconds, fx.EntranceShakeAmplitude);
            }
            else _turnedAway = true;

            while (Time.time - startedAt < fx.EntranceRoarAt) yield return null;
            _turnedAway = false;
            _motion.Pose("Roar", side, left, startedAt + _settings.IntroSeconds - Time.time);
            ScreenShake.Play(fx.RoarShakeSeconds, fx.RoarShakeAmplitude);
        }

        // 평소의 흐름: 움직이고 → 패턴을 고르고 → 예고 → 공격 → 회복
        IEnumerator MainLoop()
        {
            // 경직이나 35% 전환이 시작되어도 이미 확보한 반격 시간은 줄지 않습니다.
            float protectedRecovery = _fullRecoveryUntil - Time.time;
            if (protectedRecovery > 0f)
            {
                Current = State.Recover;
                yield return new WaitForSeconds(protectedRecovery);
            }

            while (true)
            {
                Current = State.Move;
                float moveStartedAt = Time.time;
                float t = (float)Rng.NextDouble();
                yield return new WaitForSeconds(Mathf.Lerp(_settings.MoveMin, _settings.MoveMax, t) * Haste);
                if (Target == null)
                {
                    ResetCloseIn();
                    continue;
                }
                float distance = Vector2.Distance(Position, TargetPosition);
                BossPatternData pattern = _chooser.Pick(this, distance);
                if (pattern == null)
                {
                    // 집게와 독침 사이에서 고를 공격이 없으면, 이번 이동을 시작한 시각부터 기다린 뒤 접근합니다.
                    if (!_closeInAt.HasValue && _closeInClaws != null && _closeInStingFan != null &&
                        distance > _closeInClaws.StartRange && distance < _closeInStingFan.MinimumDistance)
                        _closeInAt = moveStartedAt + _settings.ScorpionCloseInDelay;
                    continue;
                }
                ResetCloseIn();
                yield return PatternRoutine(pattern);
                if (_pendingStagger <= 0f) continue;
                float wait = _pendingStagger;
                _pendingStagger = 0f;
                BeginStagger(wait);
                yield return new WaitForSeconds(wait);
            }
        }

        IEnumerator PatternRoutine(BossPatternData pattern)
        {
            BossTailSweepPattern tail = _settings.TailCombo;
            float recover = pattern.Recover;
            // 물어뜯기를 고른 뒤 데스롤 거리 안에서만 연계를 결정하고 꼬리치기로 알립니다.
            if (tail != null && pattern == tail.Bite && CanContinueCombo && tail.DeathRoll != null &&
                tail.DeathRoll.CanUse(this) && Rng.NextDouble() < tail.ComboChance)
            {
                recover = tail.Recover;
                yield return AttackStep(tail);
                if (CanContinueCombo)
                {
                    yield return AttackStep(pattern, waitForActive: false);
                    // 물어뜯기 타격 직후부터 기존 공격 동작 시간만큼 데스롤 범위를 표시합니다.
                    if (CanContinueCombo)
                        yield return AttackStep(tail.DeathRoll, comboTelegraph: pattern.Active);
                }
            }
            else yield return AttackStep(pattern);

            bool fullRecovery = pattern is BossSequencePattern sequence && sequence.KeepsFullRecovery;
            float recoverySeconds = fullRecovery ? recover : recover * Haste;
            if (fullRecovery) _fullRecoveryUntil = Time.time + recoverySeconds;
            Current = State.Recover;
            CurrentPattern = null;
            if (_motion != null) _motion.HoldUntil(Time.time + recoverySeconds);
            yield return new WaitForSeconds(recoverySeconds);
            if (_sequencePose != null) _sequencePose.Clear();
        }

        bool CanContinueCombo => _pendingStagger <= 0f && Target != null;

        // comboTelegraph = 준비 동작 없이 바로 이어지는 공격의 예고, warning = 준비 동작은 하되 예고만 바꿔 쓸 때
        IEnumerator AttackStep(BossPatternData pattern, float? comboTelegraph = null, bool waitForActive = true, float? warning = null)
        {
            CurrentPattern = pattern;
            _chooser.MarkUsed(pattern);
            Current = State.Telegraph;
            _attackFacing = pattern is BossTailSweepPattern ? RenderedFacing : TargetPosition - Position;
            _telegraphStartedAt = Time.time;
            float telegraphSeconds = comboTelegraph ?? warning ?? pattern.TelegraphSeconds;
            // 앞 타격에서 바로 이어지는 공격은 앞 타격의 그림이 끝까지 보이게 준비 동작을 넣지 않는다
            if (!comboTelegraph.HasValue) PlayWindup(pattern.Motion, pattern.WindupSeconds(telegraphSeconds));
            BossCast cast = pattern.ShowTelegraph(this);
            pattern.FillTelegraphs(this, telegraphSeconds + pattern.HitDelay);   // 예고 안쪽이 실제로 맞는 순간에 한 번 꽉 차게(가스통은 그 뒤 떨어질 자리 원이 이어서 찬다)
            AnyTelegraphed?.Invoke(this, pattern, cast, telegraphSeconds);
            IEnumerator during = pattern.DuringTelegraph(this, cast, telegraphSeconds);
            if (during != null) yield return during;
            else if (pattern is BossAreaPattern area && area.Burrow)
                yield return BurrowTelegraph(area, cast, telegraphSeconds);
            else if (pattern is BossAreaPattern step && cast.StepDestination.HasValue)
                yield return ForwardStep(cast.StepDestination.Value, telegraphSeconds, step.StepSeconds);
            else if (telegraphSeconds > 0f) yield return new WaitForSeconds(telegraphSeconds);
            pattern.HideTelegraphs(this);

            Current = State.Attack;
            pattern.Perform(this, cast);
            if (!IsBurrowed) PlayStrike(pattern.Motion);   // 아직 땅속이면 솟는 순간에 패턴이 부른다(모래 가르기)
            _strikes = 1;
            AnyAttackPerformed?.Invoke(this, pattern, cast);
            IEnumerator rest = pattern.FinishSequence(this, cast);
            if (rest != null)
            {
                yield return rest;
                if (_sequencePose != null && !(pattern is BossSequencePattern { KeepsFullRecovery: true })) _sequencePose.Clear();
            }
            else if (waitForActive) yield return new WaitForSeconds(pattern.Active);
        }

        internal void BeginSequenceWarning(Vector2 facing)
        {
            Current = State.Telegraph;
            _attackFacing = facing;
        }

        internal void EndSequenceWarning(bool report = true)
        {
            HideTelegraphs();
            Current = State.Attack;
            if (report) ReportFollowUp();
        }

        /// <summary>한 패턴 안에서 이어지는 타격이 나갔다고 알린다(소리가 듣는다).</summary>
        internal void ReportFollowUp() => AnyFollowUpPerformed?.Invoke(this, CurrentPattern, ++_strikes);

        /// <summary>한 패턴 안에서 다른 패턴의 공격이 나갔다고 알린다(분신이 던지는 깃털 부채의 소리).</summary>
        internal void ReportAttack(BossPatternData pattern, BossCast cast) => AnyAttackPerformed?.Invoke(this, pattern, cast);

        /// <summary>타격 뒤 이어지는 그림(…Hold)을 회복에 들어가기 전부터 seconds 동안 버티게 한다. 그림이 없으면 아무 일도 없다.</summary>
        internal void HoldStrikePose(float seconds)
        {
            if (_motion != null) _motion.HoldUntil(Time.time + seconds);
        }

        /// <summary>지금 공격에 이어서 next를 예고부터 한다(극락조가 내려앉은 뒤의 꼬리 채찍). FinishSequence 안에서 부른다.
        /// warning을 주면 next의 예고 대신 그만큼 알린다(0.4초보다 짧아지지 않는다).</summary>
        internal IEnumerator FollowWith(BossPatternData next, float warning = 0f) =>
            AttackStep(next, warning: warning > 0f ? Mathf.Max(EnemyAttackData.MinTelegraph, warning) : (float?)null);

        /// <summary>이어지는 공격 안에서 facing 쪽을 보고 걷는 그림으로 몸을 옮긴다. 멈출 때는 StopSequenceWalk를 부른다.</summary>
        internal void WalkSequenceBody(Vector2 position, Vector2 facing)
        {
            if (!_stepping && _motion != null) _motion.Stop();   // 앞 타격의 그림이 남아 있으면 걷는 그림으로 바로 바꾼다
            _stepping = true;
            _attackFacing = facing;
            MoveSequenceBody(position);
        }

        internal void StopSequenceWalk() => _stepping = false;

        /// <summary>공격 안에서 보는 쪽을 바꾼다. 다음에 시작하는 동작부터 그쪽으로 그린다.</summary>
        internal void TurnTo(Vector2 facing) => _attackFacing = facing;

        internal void MoveSequenceBody(Vector2 position)
        {
            SetBodyPosition(position);
            foreach (AttackTelegraph telegraph in _telegraphs)
                if (telegraph != null) telegraph.RefreshPinnedPoint();
        }

        internal Vector2 FindStepEnd(Vector2 origin, Vector2 destination, bool includeTargets = true)
        {
            Vector2 delta = destination - origin;
            float distance = delta.magnitude;
            if (distance <= 0.001f) return origin;
            Vector2 direction = delta / distance;
            int blockingLayers = GroundObstacleLayers;
            if (includeTargets) blockingLayers |= _targetLayers.value;
            RaycastHit2D hit = Physics2D.CircleCast(origin, _data.BodyRadius, direction, distance, blockingLayers);
            return hit.collider != null ? origin + direction * Mathf.Max(0f, hit.distance - 0.02f) : destination;
        }

        IEnumerator ForwardStep(Vector2 destination, float telegraphSeconds, float stepSeconds)
        {
            float attackAt = Time.time + telegraphSeconds;
            float stepAt = attackAt - Mathf.Min(stepSeconds, telegraphSeconds);
            while (Time.time < stepAt) yield return null;

            Vector2 origin = Position;
            _stepping = true;
            while (true)
            {
                float progress = Mathf.InverseLerp(stepAt, attackAt, Time.time);
                Vector2 requested = Vector2.Lerp(origin, destination, progress);
                Vector2 next = FindStepEnd(Position, requested);
                SetBodyPosition(next);
                // 도중에 길이 막히면 그 자리에서 원래 타격 시각을 기다립니다.
                if ((next - requested).sqrMagnitude > 0.000001f)
                {
                    _stepping = false;
                    while (Time.time < attackAt) yield return null;
                    break;
                }
                if (Time.time >= attackAt) break;
                yield return null;
            }
            _stepping = false;
        }

        IEnumerator BurrowTelegraph(BossAreaPattern area, BossCast cast, float telegraphSeconds)
        {
            if (area.BurrowHealPerTick > 0 && area.BurrowHealTickCount > 0)
                StartCoroutine(HealWhileBurrowed(area.BurrowHealPerTick, area.BurrowHealTickCount, telegraphSeconds));
            float riseSeconds = Mathf.Min(BossBurrowEffect.Duration, telegraphSeconds * 0.5f);
            if (area.TracksBurrowTarget)
            {
                float attackAt = Time.time + telegraphSeconds;
                float riseAt = attackAt - riseSeconds;
                float lockAt = Mathf.Clamp(attackAt - area.BurrowLockSeconds, Time.time, riseAt);
                while (Time.time < lockAt)
                {
                    yield return null;
                    area.TrackBurrowTarget(this, cast);
                }
                area.LockBurrowWarning(this);
                if (area.TravelsWhileBurrowed)
                {
                    float arrivalAt = Mathf.Min(lockAt + area.BurrowTravelSeconds, attackAt - 0.01f);
                    AnyBurrowTravelStarted?.Invoke(this, area);
                    yield return TravelWhileBurrowed(cast.Aim, lockAt, arrivalAt);
                }
                else
                {
                    while (Time.time < riseAt) yield return null;
                }
                // 도착한 자리에서 솟구치고 기존 예고가 끝나는 시점에 타격합니다.
                riseSeconds = Mathf.Max(0.01f, attackAt - Time.time);
            }
            else yield return new WaitForSeconds(telegraphSeconds - riseSeconds);

            if (_burrowEffect != null) _burrowEffect.Sample(1f);
            SetBodyPosition(cast.Aim);
            _telegraphs[0].MovePinnedCircle(cast.Aim);
            if (_motion != null) _motion.ShowLastPicture();   // 파고드는 자세에서 뛰어오르기 직전 자세로
            if (_burrowEffect != null) _burrowEffect.Rise(riseSeconds);
            yield return new WaitForSeconds(riseSeconds);
        }

        IEnumerator HealWhileBurrowed(int amount, int count, float telegraphSeconds)
        {
            float startedAt = Time.time;
            float interval = telegraphSeconds / (count + 1f);
            for (int tick = 1; tick <= count; tick++)
            {
                float tickAt = startedAt + tick * interval;
                while (Time.time < tickAt) yield return null;
                if (!IsBurrowed) yield break;
                _health.Restore(amount);
            }
        }

        IEnumerator TravelWhileBurrowed(Vector2 destination, float departAt, float arrivalAt)
        {
            Vector2 origin = Position;
            if (_burrowEffect != null) _burrowEffect.Sample(1f);
            while (Time.time < arrivalAt)
            {
                float progress = Mathf.InverseLerp(departAt, arrivalAt, Time.time);
                SetBodyPosition(Vector2.Lerp(origin, destination, progress));
                if (_burrowEffect != null) _burrowEffect.ShowTravelRipple(progress);
                yield return null;
            }
        }

        /// <summary>습성(극락조의 무대 쓸기, 북극곰의 예민한 코): 하던 이동이나 공격을 끊고 routine을 한 뒤 평소의 흐름으로 돌아간다.
        /// 등장·전환·경직·기절 중이거나 이미 습성 동작을 하고 있으면 아무 일도 하지 않고 false를 돌려준다.</summary>
        internal bool TryStartHabit(IEnumerator routine)
        {
            bool free = Current == State.Move || Current == State.Telegraph || Current == State.Attack || Current == State.Recover;
            if (!free || IsInHabit || IsBurrowed) return false;
            InterruptAll();
            StartCoroutine(HabitRoutine(routine));
            return true;
        }

        IEnumerator HabitRoutine(IEnumerator routine)
        {
            IsInHabit = true;
            Current = State.Recover;
            yield return routine;
            IsInHabit = false;
            yield return MainLoop();
        }

        internal void ReportHabitAct() => AnyHabitAct?.Invoke(this);

        /// <summary>달리다가 벽에 부딪혔다고 알린다(소리가 듣는다).</summary>
        internal void ReportWallHit() => AnyWallHit?.Invoke(this);

        /// <summary>습성이나 돌진으로 달리는 동안 플레이어의 몸을 지나친다(서로 밀지 않는다). 도중에 끊기면 저절로 되돌아간다.</summary>
        internal void PassThroughTarget(bool pass)
        {
            if (_passedBody != null) Physics2D.IgnoreCollision(_body, _passedBody, false);
            _passedBody = pass && Target != null ? Target.GetComponent<Collider2D>() : null;
            if (_passedBody != null) Physics2D.IgnoreCollision(_body, _passedBody, true);
        }

        /// <summary>습성 동작의 그림을 facing 쪽으로 seconds 동안 보인다.</summary>
        internal void PlayPose(string action, Vector2 facing, float seconds)
        {
            if (_motion == null) return;
            _motionDirection = FacingOf(facing);
            _motion.Pose(action, _motionDirection, LooksLeft, seconds);
        }

        /// <summary>보이던 동작을 끝내고 걷기·대기로 돌아간다(북극곰이 벽에 닿지 않고 멈췄을 때).</summary>
        internal void EndPose()
        {
            if (_motion != null) _motion.Stop();
        }

        /// <summary>경직(EnemyStatus가 게이지가 찼을 때 부른다). 하던 패턴을 끊는다. 돌고 있는 장치와 드론은 그대로다(데이터로 바꿀 수 있다).</summary>
        public void Stun(float seconds, EnemyBrain.StunReason reason)
        {
            if (Current == State.Intro || Current == State.Transition || Current == State.Stunned || Current == State.Dead) return;
            if (!_settings.StaggerCancelsPattern && (Current == State.Telegraph || Current == State.Attack))
            {
                _pendingStagger = Mathf.Max(_pendingStagger, seconds);
                return;
            }
            InterruptAll();
            if (_settings.StaggerClearsHazards) _hazards.ClearAll();
            StartCoroutine(StaggerRoutine(seconds));
        }

        IEnumerator StaggerRoutine(float seconds)
        {
            BeginStagger(seconds);
            yield return new WaitForSeconds(seconds);
            yield return MainLoop();
        }

        void BeginStagger(float seconds)
        {
            Current = State.Stagger;
            if (_motion != null) _motion.Pose("Stagger", _motionDirection, LooksLeft, seconds);
            Staggered?.Invoke();
        }

        // 처음 35% 아래로 내려간 순간 한 번만 전환한다
        void OnDamageReported(EnemyDamageReport report)
        {
            if (IsWeakened || !report.Weakened) return;
            IsWeakened = true;
            _health.HpFloor = 0;
            InterruptAll();
            if (_settings.TransitionClearsHazards) _hazards.ClearAll();
            StartCoroutine(TransitionRoutine());
            WeakenStarted?.Invoke();
        }

        IEnumerator TransitionRoutine()
        {
            Current = State.Transition;
            if (_motion != null) _motion.Pose("Weaken", _motionDirection, LooksLeft, _settings.TransitionSeconds);
            Protect(true);
            yield return new WaitForSeconds(_settings.TransitionSeconds);
            Protect(false);
            _enraged = true;
            if (Room != null && _settings.PillarPrefab != null) _pillars.Spawn(_settings.PillarPrefab, Room.PillarSpots, _settings);
            Weakened?.Invoke();
            yield return MainLoop();
        }

        // 기둥을 다 끝내면 영구 기절: 공격·피해 없음, 장치·드론·장판을 없앤다
        void EnterPermanentStun()
        {
            InterruptAll();
            _hazards.ClearAll();
            Protect(true);
            Current = State.Stunned;
            if (_motion != null) _motion.PoseForever("Stun", _motionDirection, LooksLeft);
            PermanentlyStunned?.Invoke();
        }

        /// <summary>쓰러짐·정화 완료(EnemyHealth가 부른다). 처치여도 정화여도 한 번만 온다.</summary>
        public void OnDied()
        {
            InterruptAll();
            _hazards.ClearAll();
            if (Target != null && Target.TryGetComponent(out PlayerBossEffects effects))
                effects.ClearDeathRollFrom(gameObject);
            _pillars.Clear();
            if (_body != null) _body.enabled = false;              // 쓰러진 몸이 길을 막지 않게
            Current = State.Dead;
            RigidbodyUtil.SetVelocity(_rb, Vector2.zero);
            if (_motionAnimator != null) _motionAnimator.enabled = false;
            enabled = false;
        }

        // 끌어모으기는 보스를 끌어오지 않고 경직 게이지만 채운다
        public bool TryPull(Vector2 center, float duration, GameObject source, float bossStaggerGauge = -1f) =>
            _status.ApplyPullStagger(bossStaggerGauge, source);

        /// <summary>부른 부하를 등록한다. 부하가 처치되면 알림을 낸다.</summary>
        public void AddMinion(EnemyBrain minion)
        {
            var health = minion.GetComponent<EnemyHealth>();
            health.OnDied.AddListener(() => MinionKilled?.Invoke());
            minion.SummonerHazards = _hazards;
            _hazards.AddMinion(health);
        }

        internal Vector2 FindEmergence(Vector2 target)
        {
            if (Physics2D.OverlapCircle(target, _data.BodyRadius, GroundObstacleLayers) == null) return target;
            for (int i = 0; i < 8; i++)
            {
                Vector2 candidate = target + MathUtil.Rotate(Vector2.right, i * 45f) * _data.BodyRadius;
                if (Physics2D.OverlapCircle(candidate, _data.BodyRadius, GroundObstacleLayers) == null &&
                    Physics2D.Linecast(target, candidate, _wallLayers).collider == null) return candidate;
            }
            return IsBurrowed ? _burrowOrigin : Position;
        }

        void SetBodyPosition(Vector2 position)
        {
            _rb.position = position;
            transform.position = position;
        }

        internal void EmergeAt(Vector2 position)
        {
            SetBodyPosition(position);
            SetBurrow(false);
        }

        internal void SetBurrow(bool hidden)
        {
            if (IsBurrowed == hidden) return;
            IsBurrowed = hidden;
            if (hidden) _burrowOrigin = Position;
            Protect(hidden);
            _body.enabled = !hidden;
            if (hidden && _sprite != null)
            {
                if (_burrowEffect == null) _burrowEffect = gameObject.AddComponent<BossBurrowEffect>();
                float seconds = Mathf.Min(BossBurrowEffect.Duration,
                    Mathf.Max(EnemyAttackData.MinTelegraph, CurrentPattern != null ? CurrentPattern.Telegraph : 1f) * 0.5f);
                if (!_burrowEffect.Sink(_sprite, _settings.Fx, seconds)) _sprite.enabled = false;
            }
            else
            {
                if (_burrowEffect != null) _burrowEffect.Cancel();
                if (_sprite != null) _sprite.enabled = true;
            }
        }

        void Protect(bool on)
        {
            _health.Invulnerable = on;
            _status.GaugeLocked = on;
        }

        void InterruptAll()
        {
            StopAllCoroutines();
            ResetCloseIn();
            _stepping = _turnedAway = false;
            if (_sequencePose != null) _sequencePose.Clear();
            // 벽 아래에서 매복이 끊겼다면 안전한 잠수 시작점에서 다시 드러납니다.
            if (IsBurrowed && Physics2D.OverlapCircle(Position, _data.BodyRadius, GroundObstacleLayers) != null)
                SetBodyPosition(_burrowOrigin);
            SetBurrow(false);
            if (_flight != null) _flight.Land();
            if (_burrowEffect != null) _burrowEffect.Cancel();   // 등장하며 솟는 도중에 끊겨도 몸이 보이게
            if (_motion != null) _motion.Stop();   // SetBurrow가 되돌린 재생 빠르기까지 원래대로
            HideTelegraphs();
            CurrentPattern = null;
            _pendingStagger = 0f;
            IsInHabit = false;
            PassThroughTarget(false);
            DamageTakenMultiplier = 1f;
            // 홀리던 쪽이 멈추면 홀린 동물도 풀려난다
            if (Target != null && Target.TryGetComponent(out PlayerBossEffects effects)) effects.ClearCharmFrom(gameObject);
        }

        internal void HideTelegraphs()
        {
            foreach (AttackTelegraph telegraph in _telegraphs)
                if (telegraph != null) telegraph.Hide();
            foreach (FrameFx art in _warningArt)
                if (art != null) art.Stop();
            _warningArt.Clear();
        }

        /// <summary>예고가 끝나거나 끊길 때 예고와 함께 치울 그림을 맡긴다.</summary>
        internal void KeepWhileWarning(FrameFx art)
        {
            if (art != null) _warningArt.Add(art);
        }

        /// <summary>지금 패턴의 예고를 시작한 뒤 지난 시간(초). 던진 가스통의 떨어질 자리 원이 예고에서 찬 만큼 이어서 차게 넘긴다.</summary>
        internal float TelegraphElapsed => Time.time - _telegraphStartedAt;

        /// <summary>보이는 예고들의 안쪽이 seconds 동안 바깥까지 차오르게 한다. 패턴 안에서 따로 띄우는 예고(전갈 연속 공격)도 부른다.</summary>
        internal void FillTelegraphs(float seconds)
        {
            foreach (AttackTelegraph telegraph in _telegraphs)
                if (telegraph != null) telegraph.FillOver(seconds);
        }
    }
}
