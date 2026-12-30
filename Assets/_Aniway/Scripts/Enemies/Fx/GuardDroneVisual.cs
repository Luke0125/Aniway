using UnityEngine;

namespace AniWay
{
    /// <summary>경비 드론의 몸 그림. 나타남 → 떠다님 · 발사 준비(보랏빛을 모음) · 발사 반동 · 맞음 · 마비를 두뇌의 상태에 맞춰 바꿔 낀다.
    /// 눈은 바라보는 쪽으로 돌아간다(그린 방향은 아래·오른쪽 아래·오른쪽·오른쪽 위·위, 왼쪽은 뒤집기).
    /// 그림만 고른다 — 언제 쏘고 얼마나 아픈지는 EnemyBrain과 공격 데이터가 정한다.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)]   // EnemyBrain이 좌우(flipX)를 정한 다음에 그림을 고른다
    [RequireComponent(typeof(EnemyBrain), typeof(EnemyHealth))]
    public sealed class GuardDroneVisual : MonoBehaviour
    {
        // DroneBody 시트의 칸 순서: 한 줄 = 한 방향(아래 → 위), 한 줄 안에 동작이 차례로
        const int Looks = 5, Moves = 8, Charges = 6, Fires = 3, Hurts = 2, Stuns = 2;
        const int ChargeAt = Moves, FireAt = ChargeAt + Charges, HurtAt = FireAt + Fires, StunAt = HurtAt + Hurts;
        /// <summary>한 방향의 그림 수 × 방향 수. Editor 폴더의 스크립트는 따로 컴파일되므로 public이어야 보인다.</summary>
        public const int FrameCount = Looks * (StunAt + Stuns);

        const float MoveFps = 10f, StunFps = 4f;
        const float FireFlash = 0.05f, FireKick = 0.11f, FireSeconds = 0.2f;   // 번쩍 → 밀림 → 제자리
        const float HurtFirst = 0.07f, HurtSeconds = 0.17f;
        const float LookStep = 45f, LookSlack = 5f;                            // 방향 경계에서 그림이 떨리지 않게 주는 여유(도)

        [Tooltip("DroneBody 시트의 그림 전부(방향 5줄 × 21칸). 메뉴 'AniWay → 연구원 보스 시험 씬 만들기'가 채운다")]
        [SerializeField] Sprite[] _frames = new Sprite[0];

        EnemyBrain _brain;
        SpriteRenderer _body;
        EnemyHealth _health;
        FxSlot _destroy;
        FrameFx _spawn, _move;
        float _spawnedAt, _firedAt, _hurtAt;
        int _look;
        bool _charging, _destroyed;

        void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
            _body = _brain.BodySprite;
            _brain.Telegraph?.EnableDroneWarning();
            _health = GetComponent<EnemyHealth>();
            AnimalFxData fx = AnimalFxData.Load();
            if (fx == null) return;
            _spawn = fx.DroneSpawn?.Prefab;
            _move = fx.DroneMove?.Prefab;
            _destroy = fx.DroneDestroy;
        }

        void OnEnable()
        {
            _destroyed = _charging = false;
            _spawnedAt = Time.time;
            _firedAt = _hurtAt = float.NegativeInfinity;
            _health.DamageReported += ShowHurt;
            _health.OnDied.AddListener(ShowDestruction);
            _health.Removed += ShowDestruction;   // 보스가 쓰러지며 한꺼번에 치울 때도 폭발
            LateUpdate();
        }

        void LateUpdate()
        {
            if (_destroyed || _body == null) return;
            EnemyBrain.State state = _brain.Current;
            // 예고가 끝까지 가서 공격으로 넘어간 순간 = 쏜 순간. 끊긴 예고(마비·처치)는 반동이 없다
            if (_charging && (state == EnemyBrain.State.Attack || state == EnemyBrain.State.Recover)) _firedAt = Time.time;
            _charging = state == EnemyBrain.State.Telegraph;
            TurnEye();
            Sprite frame = Pick(state);
            if (frame != null) _body.sprite = frame;
        }

        // 바라보는 쪽에 가장 가까운 줄을 고른다. 위·아래를 볼 때는 뒤집지 않는다(좌우가 바뀔 때마다 깜박이지 않게)
        void TurnEye()
        {
            Vector2 facing = _brain.Facing;
            float angle = Mathf.Atan2(facing.y, Mathf.Abs(facing.x)) * Mathf.Rad2Deg + 90f;   // 아래 0 · 옆 90 · 위 180
            if (Mathf.Abs(angle - _look * LookStep) > LookStep * 0.5f + LookSlack)
                _look = Mathf.Clamp(Mathf.RoundToInt(angle / LookStep), 0, Looks - 1);
            if (_look == 0 || _look == Looks - 1) _body.flipX = false;
        }

        Sprite Pick(EnemyBrain.State state)
        {
            float now = Time.time, age = now - _spawnedAt;
            float spawnSeconds = _spawn != null ? _spawn.Duration : 0f;
            if (_frames.Length < FrameCount)   // 그림이 연결되지 않은 프리팹: 한 방향 그림이라도 보인다
                return age < spawnSeconds ? _spawn.FrameAt(age) : _move != null ? _move.FrameAt(age - spawnSeconds) : null;

            if (_charging) return Frame(ChargeAt + Mathf.Min(Charges - 1, (int)(ChargeProgress() * Charges)));
            if (state == EnemyBrain.State.Stunned) return Frame(StunAt + (int)(now * StunFps) % Stuns);
            float fired = now - _firedAt;
            if (fired < FireSeconds) return Frame(FireAt + (fired < FireFlash ? 0 : fired < FireKick ? 1 : 2));
            if (age < spawnSeconds) return _spawn.FrameAt(age);
            float hurt = now - _hurtAt;
            if (hurt < HurtSeconds) return Frame(HurtAt + (hurt < HurtFirst ? 0 : 1));
            return Frame((int)(age * MoveFps) % Moves);
        }

        Sprite Frame(int column) => _frames[_look * (StunAt + Stuns) + column];

        // 예고가 얼마나 찼나(0~1)
        float ChargeProgress()
        {
            EnemyAttackData[] attacks = _brain.Data.Attacks;
            float seconds = attacks != null && attacks.Length > 0 && attacks[0] != null ? attacks[0].Telegraph : 0f;
            return seconds > 0f ? Mathf.Clamp01(_brain.TelegraphElapsed / seconds) : 1f;
        }

        // 직접 맞았을 때만 움찔한다. 화상·중독 틱마다 움찔거리지 않게(EnemyHealth와 같은 기준)
        void ShowHurt(EnemyDamageReport report)
        {
            if (report.Type == EnemyDamageReport.Kind.Direct && report.Amount > 0) _hurtAt = Time.time;
        }

        void ShowDestruction()
        {
            _destroyed = true;
            // 드론 몸체가 제거된 뒤에도 폭발 프레임은 씬의 이펙트 풀에서 끝까지 재생합니다.
            if (_body != null && FrameFx.Spawn(_destroy, _body.transform.position, flipX: _body.flipX) != null)
                _body.enabled = false;
        }

        void OnDisable()
        {
            if (_health == null) return;
            _health.DamageReported -= ShowHurt;
            _health.OnDied.RemoveListener(ShowDestruction);
            _health.Removed -= ShowDestruction;
        }
    }
}
