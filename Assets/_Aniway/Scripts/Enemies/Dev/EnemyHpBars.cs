using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>머리 위 HP 막대와 떠오르는 피해 숫자. 그림은 CombatOverlay(게임 카메라가 세계 위에 그리는 캔버스)에 그린다.
    /// 적 코드는 이 표시를 모른다. 이 표시가 EnemyHealth의 피해 알림(AnyDamageReported)을 '듣기'만 한다(관찰자 패턴) →
    /// 표시를 바꿔도 적 코드는 그대로다. 그림·글꼴·움직임 값은 CombatDisplayData, 색은 이 컴포넌트의 칸에서 바꾼다.
    /// 적 막대: 약해짐 지점에 흰 눈금이 있고, 그 아래로 내려가면 틀이 민트빛으로 빛나며 '정화 가능'이 붙는다(SFR-032).
    /// 방금 잃은 만큼은 하얗게 번쩍인 뒤 자국으로 남았다가 줄고, 정화하는 동안에는 막대에 빛이 차오른다. 쓰러지거나 정화되면 막대가 흐려져 사라진다.
    /// 피해 숫자: 직접 피해 = 흰색 · 센 공격·약해짐·처치 = 크고 노랗게 · 껍질로 줄어든 피해 = 방패 + 하늘색(0이면 '막힘') ·
    /// 상태 효과 피해 = 그 효과 색(화상·중독은 작게, 벽 충돌은 이름을 붙여서) · 플레이어가 잃은 HP = 빨간색.
    /// 숫자는 생길 때 '톡' 튀고 포물선으로 떠오른다.</summary>
    [DefaultExecutionOrder(1100)]   // 카메라가 흔들림(ScreenShake 1000)까지 마친 자리를 읽어야 막대가 그림과 같이 움직인다
    public class EnemyHpBars : MonoBehaviour
    {
        [Tooltip("화상·중독 숫자 색을 몸 색과 같게 쓰려고 상태 효과 규칙에서 읽는다")]
        [SerializeField] StatusRules _rules;
        [Header("HP 막대")]
        [Tooltip("막대 길이(m). 두께는 그림(CombatDisplayData)이 정해서 세로 값은 쓰지 않는다")]
        [SerializeField] Vector2 _barSize = new Vector2(1.2f, 0.14f);
        [SerializeField] float _barAboveHead = 0.25f;                            // 머리 꼭대기에서 막대 가운데까지(m)
        [Tooltip("작별 뒤 왕관을 쓰면 플레이어 막대를 이만큼 더 올린다(m). 왕관은 머리 위로 0.13~0.21m 솟는다")]
        [SerializeField] float _crownRoom = 0.2f;
        [SerializeField] Color _barColor = new Color(0.9f, 0.3f, 0.3f);
        [SerializeField] Color _purifiableColor = new Color(0.4f, 0.95f, 1f);   // 35% 미만 = 정화 가능
        [Header("플레이어")]
        [SerializeField, Range(.01f, 1f)] float _lowHpThreshold = .30f;
        [SerializeField] Color _playerBarColor = new Color(.37f, .92f, .40f);
        [SerializeField] Color _shieldBarColor = new Color(.88f, .94f, 1f);
        [SerializeField] Color _satietyBarColor = new Color(1f, .77f, .19f);
        [Header("피해 숫자")]
        [SerializeField] float _numberSeconds = 0.9f;                            // 보이는 시간
        [SerializeField] float _numberRise = 0.8f;                               // 그동안 떠오르는 높이(m)
        [SerializeField] float _numberSpread = 0.3f;                             // 겹치지 않게 좌우로 흩는 폭(m)
        [SerializeField] Color _guardedColor = new Color(0.6f, 0.8f, 1f);        // 껍질로 줄어든 직접 피해
        [SerializeField] Color _playerHitColor = new Color(1f, 0.35f, 0.3f);     // 플레이어가 잃은 HP
        [Tooltip("생긴 순간 숫자 크기 배율 → PopSeconds 동안 1배로 줄어 '톡' 튄다")]
        [SerializeField] float _popScale = 1.5f;
        [SerializeField] float _popSeconds = 0.1f;
        [Tooltip("보이는 동안 옆으로 흘러가는 거리(m). 왼쪽·오른쪽은 숫자마다 무작위")]
        [SerializeField] float _numberDrift = 0.35f;
        [SerializeField] Color _wallHitColor = new Color(1f, 0.45f, 0.45f);      // 넉백 벽 충돌
        [SerializeField] Color _defendedColor = new Color(0.62f, 0.64f, 0.68f);  // 격앙 보스가 줄여 받은 직접 피해(작은 회색)

        const float NumberLean = 0.2f;   // 숫자는 화면이 작아도 읽히게 큰 쪽으로 반올림한다
        const float WordGap = 2f;        // 막대와 낱말 사이(그림 픽셀)

        enum NumberSize { Small, Normal, Large }

        // 지켜보는 적 하나: 마지막 알림으로 정한 막대의 길이·색과, 방금 잃은 만큼의 자국
        class Watched
        {
            public EnemyBrain Brain;
            public EnemyHealth Health;
            public float Ratio = 1f;             // 남은 HP 비율
            public float Trail = 1f;             // 자국의 끝(비율). Ratio보다 크면 그 사이가 방금 잃은 만큼이다
            public float HitAt = float.NegativeInfinity;
            public bool Weakened;
            public float WeakenRatio;
            public float Scale = 1f;             // 엘리트면 1보다 크다
            public Vector2 At;                   // 막대 가운데(월드). 적이 사라진 뒤에도 그 자리에서 흐려진다
            public float LeftAt = -1f;           // 싸움에서 빠진 때. 아직 싸우는 중이면 음수
        }

        // 떠오르는 피해 숫자 하나. 맞은 적이 먼저 사라져도 끝까지 보이게 적을 가리키지 않는다
        struct Popup
        {
            public Vector2 At;            // 생긴 자리(월드)
            public int Amount;
            public NumberSize Size;
            public Color Color;
            public float Born;
            public float Side;            // 옆으로 흘러가는 쪽: −1 왼쪽, +1 오른쪽
            public bool Guarded;          // 방패를 붙인다
            public string Word;           // 숫자 위 작은 낱말('벽 충돌'). 없으면 null
        }

        readonly List<Watched> _watched = new List<Watched>();
        readonly List<Popup> _popups = new List<Popup>();
        // 동물마다 지금까지 본 몸 그림 꼭대기(그림 자체 좌표 — 찌그러짐 연출의 크기 변화는 안 들어감)
        readonly Dictionary<PlayerAnimalData, float> _artTops = new Dictionary<PlayerAnimalData, float>();

        /// <summary>플레이어 HP 막대 틀의 자리(화면 픽셀, 왼쪽 아래가 0). 안 그렸으면 Rect.zero.
        /// 머리 위 안내 글자(데스롤 교대)가 이 위에 놓인다</summary>
        internal static Rect PlayerBarArea { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPlayerBarArea() => PlayerBarArea = Rect.zero;

        PlayerHealth _player;
        Collider2D _playerBody;
        PlayerShield _playerShield;
        PlayerPartyController _party;
        PlayerSatiety _satiety;
        PlayerPurification _purification;
        PlayerFarewellController _farewell;
        PlayerScreenEdge _screenEdge;
        CombatDisplayData _data;
        int _heavyDamage = int.MaxValue;

        // 플레이어 막대의 자국(HP 수치). 교대하면 다른 동물의 HP가 되므로 새로 맞춘다
        int _trailSlot = -1;
        float _playerTrail, _playerHitAt = float.NegativeInfinity;

        // 잡몹은 머리 위 HP 막대를, 보스를 포함한 적은 공통 피해 숫자를 표시합니다.
        void OnEnable()
        {
            EnemyHealth.AnyDamageReported += OnDamageReported;
            _data = CombatDisplayData.Load();
            HitFxData hit = HitFxData.Load();
            if (hit != null) _heavyDamage = hit.HeavyDamage;   // '센 공격'의 기준을 맞음 연출과 같게
            _player = FindAnyObjectByType<PlayerHealth>();     // 시험 씬에 따라 플레이어가 없을 수 있다(더미)
            if (_player == null) return;
            _playerBody = _player.GetComponent<Collider2D>();
            _playerShield = _player.GetComponent<PlayerShield>();
            _party = _player.GetComponent<PlayerPartyController>();
            _satiety = _player.GetComponent<PlayerSatiety>();
            _purification = _player.GetComponent<PlayerPurification>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            _screenEdge = new PlayerScreenEdge(_player, _satiety, _lowHpThreshold);
            if (_party != null) _party.HpRestored += OnHpRestored;
            _player.HpDamaged += OnPlayerDamaged;
            _player.TickDamaged += OnPlayerDamaged;   // 틱(중독·가스·장판)도 같은 빨간 숫자로
        }

        void OnDisable()
        {
            PlayerBarArea = Rect.zero;
            EnemyHealth.AnyDamageReported -= OnDamageReported;
            if (_player != null)
            {
                _player.HpDamaged -= OnPlayerDamaged;
                _player.TickDamaged -= OnPlayerDamaged;
            }
            if (_party != null) _party.HpRestored -= OnHpRestored;
            if (_screenEdge != null) _screenEdge.Dispose();
            _screenEdge = null;
            _trailSlot = -1;
            _watched.Clear();
            _popups.Clear();
        }

        void OnHpRestored(int slot, int previousHp) => _screenEdge.PlayRecovery();

        // 새로 나타난 잡몹의 막대를 더하고, 싸움에서 빠진 적의 막대는 잠깐 흐려지다 사라지게 합니다.
        void Update()
        {
            foreach (var w in _watched)
                if (w.LeftAt < 0f && (w.Brain == null || !EnemyBrain.All.Contains(w.Brain))) w.LeftAt = Time.time;
            float leave = _data != null ? _data.LeaveSeconds : 0f;
            _watched.RemoveAll(w => w.LeftAt >= 0f && Time.time - w.LeftAt >= leave);
            foreach (var brain in EnemyBrain.All)
            {
                if (brain == null || brain.gameObject.scene != gameObject.scene || Find(brain) != null) continue;
                var health = brain.GetComponent<EnemyHealth>();
                if (health == null || !health.IsAlive) continue;
                float ratio = (float)health.Hp / health.MaxHp;
                _watched.Add(new Watched { Brain = brain, Health = health, Ratio = ratio, Trail = ratio,
                    Weakened = health.IsWeakened, WeakenRatio = brain.Data != null ? brain.Data.WeakenRatio : 0f,
                    Scale = EliteEnemy.BarScaleOf(brain), At = BarPosition(brain) });
            }
            _popups.RemoveAll(p => Time.time - p.Born > _numberSeconds);
            if (_screenEdge != null) _screenEdge.Tick();
        }

        // 피해 알림을 받으면: 막대의 길이·색을 바꾸고, 머리 위에 숫자를 띄운다
        void OnDamageReported(EnemyDamageReport report)
        {
            if (report.Enemy.gameObject.scene != gameObject.scene) return;
            foreach (var w in _watched)
            {
                if (w.Health != report.Enemy) continue;
                w.Ratio = (float)report.Hp / report.MaxHp;
                w.Weakened = report.Weakened;
                w.HitAt = Time.time;
            }
            // 껍질이 줄인 피해는 0이 돼도 띄운다('막힘'). 그 밖의 0(개발자 모드에서 HP를 올림)은 띄우지 않는다
            bool guarded = report.Type == EnemyDamageReport.Kind.Guarded;
            if (report.Amount <= 0 && !guarded) return;
            AddPopup(report.Enemy.Position, DebugGui.HeadHeight(report.Enemy), new Popup
            {
                Amount = report.Amount, Guarded = guarded, Size = SizeOf(report), Color = ColorOf(report),
                Word = IsWallHit(report) ? (DebugGui.English ? "wall hit" : "벽 충돌") : null,
            });
        }

        // 플레이어 머리 = 몸 충돌 상자의 위끝(상자가 없으면 0.5m). 동물마다 상자 크기가 달라서 매번 잰다
        void OnPlayerDamaged(int lost)
        {
            _playerHitAt = Time.time;
            bool large = _data != null && lost >= _player.MaxHp * _data.PlayerLargeHitRatio;
            Vector2 at = _player.transform.position;
            float head = _playerBody != null ? _playerBody.bounds.max.y - at.y : 0.5f;
            AddPopup(at, head, new Popup { Amount = lost, Size = large ? NumberSize.Large : NumberSize.Normal, Color = _playerHitColor });
        }

        // 겹치지 않게 좌우로 조금 흩어 놓고, 흘러갈 쪽을 무작위로 고른다
        void AddPopup(Vector2 position, float head, Popup popup)
        {
            popup.At = position + new Vector2(Random.Range(-_numberSpread, _numberSpread), head);
            popup.Born = Time.time;
            popup.Side = Random.value < 0.5f ? -1f : 1f;
            _popups.Add(popup);
        }

        void LateUpdate()
        {
            PlayerBarArea = Rect.zero;
            if (DebugGui.Hidden) return;
            Camera cam = Camera.main;
            CombatOverlay overlay = cam != null ? CombatOverlay.Get(cam) : null;
            if (overlay == null) return;
            int pixel = CombatOverlay.PixelSize(cam);
            if (_screenEdge != null) _screenEdge.DrawWarning(overlay);
            if (_player != null && _player.IsAlive) DrawPlayerBar(overlay, cam, pixel);
            foreach (var w in _watched) DrawBar(overlay, cam, pixel, w);
            foreach (var p in _popups) DrawPopup(overlay, cam, p);
        }

        // 틀 → 방금 잃은 만큼의 자국 → 남은 HP → 정화 진행 → 35% 눈금 순서로 겹쳐 그린다
        void DrawBar(CombatOverlay overlay, Camera cam, int pixel, Watched w)
        {
            CombatDisplayData data = overlay.Data;
            bool here = w.LeftAt < 0f && w.Brain != null;
            if (here)
            {
                w.At = BarPosition(w.Brain);
                w.Scale = EliteEnemy.BarScaleOf(w.Brain);
            }
            w.Trail = Follow(w.Trail, w.Ratio, w.HitAt, 1f, data);
            float alpha = here ? 1f : 1f - (Time.time - w.LeftAt) / Mathf.Max(0.01f, data.LeaveSeconds);
            bool elite = w.Scale > 1f;
            Sprite frame = FrameOf(w, data), fill = elite ? data.EliteFill : data.Fill;
            Vector2 center = cam.WorldToScreenPoint(w.At);
            int cells = BarCells(cam, pixel, w.Scale);
            Rect groove = overlay.Frame(frame, center, cells, pixel, Faded(Color.white, alpha));
            overlay.Fill(groove, fill, w.Ratio, w.Trail, pixel, Faded(TrailColor(w.HitAt, data), alpha));
            overlay.Fill(groove, fill, 0f, w.Ratio, pixel, Faded(w.Weakened ? _purifiableColor : _barColor, alpha));
            if (!here) return;

            if (IsPurifying(w.Health)) overlay.Fill(groove, fill, 0f, _purification.Progress, pixel, data.PurifyProgressColor);
            else if (w.WeakenRatio > 0f) overlay.Notch(groove, w.WeakenRatio, pixel, Color.white);

            Rect area = CombatOverlay.FrameArea(frame, center, cells, pixel);
            if (elite)
                overlay.Word(DebugGui.English ? "ELITE" : "엘리트", new Vector2(area.center.x, area.yMax + data.WordSize * .5f * DebugGui.Scale),
                    data.WordSize * .85f, EliteEnemy.MarkColor);
            if (!w.Weakened || w.WeakenRatio <= 0f || data.PurifyMark == null) return;
            // 물방울이 천천히 위아래로 떠서 눈에 띈다
            float bob = Mathf.Round(Mathf.Sin(Time.time * 5f)) * pixel;
            float right = overlay.Mark(data.PurifyMark, new Vector2(area.xMax + pixel, area.center.y + bob), pixel, Color.white);
            overlay.Word(DebugGui.English ? "purifiable" : "정화 가능", new Vector2(right + WordGap * pixel, area.center.y),
                data.WordSize, _purifiableColor, true);
        }

        static Sprite FrameOf(Watched w, CombatDisplayData data)
        {
            bool purifiable = w.Weakened && w.WeakenRatio > 0f;
            if (w.Scale > 1f) return purifiable ? data.ElitePurifiableFrame : data.EliteFrame;
            return purifiable ? data.PurifiableFrame : data.EnemyFrame;
        }

        bool IsPurifying(EnemyHealth enemy) => _purification != null && _purification.IsChanneling && _purification.Target == enemy;

        // 막대 길이는 세계의 길이(m)를 따르고, 두께는 그림 픽셀을 따른다
        int BarCells(Camera cam, int pixel, float scale) =>
            Mathf.Max(8, Mathf.RoundToInt(_barSize.x * scale * DebugGui.PixelsPerMeter(cam) / pixel));

        // 자국: 맞은 뒤 잠깐 그대로 있다가 남은 HP까지 빠르게 줄어든다. HP가 늘면 바로 따라간다. full = 막대 전체에 해당하는 값
        static float Follow(float trail, float now, float hitAt, float full, CombatDisplayData data)
        {
            if (trail <= now) return now;
            return Time.time - hitAt < data.TrailHoldSeconds ? trail : Mathf.MoveTowards(trail, now, full * data.TrailSpeed * Time.deltaTime);
        }

        static Color TrailColor(float hitAt, CombatDisplayData data) =>
            Time.time - hitAt < data.TrailFlashSeconds ? Color.white : data.TrailColor;

        static Color Faded(Color color, float alpha)
        {
            color.a *= Mathf.Clamp01(alpha);
            return color;
        }

        // 막대 위치는 그리는 시점의 transform(그림·루트)으로만 잡는다. 몸은 보간(Interpolate)이라 그림·카메라는 보간된 transform을 따라가는데,
        // 콜라이더 bounds·Rigidbody2D.position 같은 물리 위치는 물리 한 걸음(초당 50번)씩 앞서 있어 섞으면 막대가 흔들린다.
        Vector2 PlayerBarPosition()
        {
            Vector2 at = _player.transform.position;   // Rigidbody2D가 붙은 루트 — 보간된 위치
            PlayerAnimalData animal = _party != null ? _party.CurrentState?.Data : null;
            float above = _barAboveHead + (_farewell != null && _farewell.History.Count > 0 ? _crownRoom : 0f);
            // 발에서 잰 높이를 쓰면 스프라이트 프레임의 여백과 자세에 체력바가 끌려가지 않습니다.
            if (animal != null && animal.HealthBarHeadHeight > 0f)
                return at + Vector2.up * (animal.HealthBarHeadHeight + above);

            SpriteRenderer bodyArt = _party != null ? _party.BodyRenderer : null;
            float top = bodyArt != null && bodyArt.sprite != null ? SteadyArtTop(animal, bodyArt) : at.y + .5f;
            return new Vector2(at.x, top + above);
        }

        // 적 막대의 기준점: 루트 transform(Rigidbody2D가 붙은 곳 — 보간된 위치). Brain.Position(Rigidbody2D.position, 물리 위치)은 쓰지 않는다.
        // 몸 그림은 도약 연출(EnemyBrain.SetVisualHeight) 때 위로 떠서, 그림 위치를 쓰면 막대가 따라 출렁인다. HeadHeight는 그림이 제자리(localPosition 0)일 때의 높이다.
        internal static Vector2 BarAnchor(EnemyBrain brain) => brain.transform.position;

        Vector2 BarPosition(EnemyBrain brain) => BarAnchor(brain) + Vector2.up * (DebugGui.HeadHeight(brain) + _barAboveHead);

        /// <summary>화면의 이 자리(픽셀)에 겹치는 적 막대가 있나. HUD의 웨이브 판이 흐려질 때를 정하는 데 쓴다.</summary>
        internal bool OverlapsEnemyBar(Camera cam, Rect screenArea)
        {
            if (!isActiveAndEnabled || DebugGui.Hidden || _data == null || !_data.IsReady) return false;
            int pixel = CombatOverlay.PixelSize(cam);
            foreach (Watched w in _watched)
            {
                if (w.LeftAt >= 0f || w.Brain == null) continue;
                Vector2 center = cam.WorldToScreenPoint(BarPosition(w.Brain));
                if (screenArea.Overlaps(CombatOverlay.FrameArea(FrameOf(w, _data), center, BarCells(cam, pixel, w.Scale), pixel))) return true;
            }
            return false;
        }

        // 몸 그림 꼭대기(월드 y). 걷는 그림은 프레임마다 높이가 달라 그대로 쓰면 막대가 떨린다
        // → 동물마다 지금까지 본 가장 높은 꼭대기를 기억해 두고 내려가지 않게 쓴다.
        float SteadyArtTop(PlayerAnimalData animal, SpriteRenderer art)
        {
            float local = BodyBounds.Head(art.sprite);
            if (animal != null)
            {
                if (_artTops.TryGetValue(animal, out float seen) && seen > local) local = seen;
                else _artTops[animal] = local;
            }
            return art.transform.TransformPoint(new Vector3(0f, local, 0f)).y;
        }

        void DrawPlayerBar(CombatOverlay overlay, Camera cam, int pixel)
        {
            CombatDisplayData data = overlay.Data;
            Vector2 center = cam.WorldToScreenPoint(PlayerBarPosition());
            int cells = BarCells(cam, pixel, 1f);
            Rect groove = overlay.Frame(data.PlayerFrame, center, cells, pixel, Color.white);
            PlayerBarArea = CombatOverlay.FrameArea(data.PlayerFrame, center, cells, pixel);

            int hp = _player.Hp, maxHp = _player.MaxHp;
            int shield = _playerShield != null ? _playerShield.Total : 0;
            int slot = _party != null ? _party.CurrentSlotIndex : 0;
            if (slot != _trailSlot) _playerTrail = hp;
            _trailSlot = slot;
            _playerTrail = Mathf.Min(maxHp, Follow(_playerTrail, hp, _playerHitAt, maxHp, data));
            // 보호막이 최대 HP를 넘어도 체력과 보호막을 한 줄에 함께 표시합니다.
            float capacity = Mathf.Max(1f, Mathf.Max(maxHp, (float)hp + shield));
            overlay.Fill(groove, data.Fill, hp / capacity, _playerTrail / capacity, pixel, TrailColor(_playerHitAt, data));
            overlay.Fill(groove, data.Fill, 0f, hp / capacity, pixel, _playerBarColor);
            overlay.Fill(groove, data.Fill, hp / capacity, (hp + shield) / capacity, pixel, _shieldBarColor);

            if (_satiety == null || !_satiety.isActiveAndEnabled || data.SatietyFrame == null) return;
            float maximumSatiety = _satiety.Maximum;
            if (maximumSatiety <= 0f) return;
            // 포만감 줄은 막대 틀 바로 아래에 테두리 한 칸을 겹쳐 붙인다
            float below = groove.yMin - 2f * pixel - data.SatietyFill.rect.height * pixel * .5f;
            Rect track = overlay.Frame(data.SatietyFrame, new Vector2(groove.center.x, below), cells, pixel, Color.white);
            overlay.Fill(track, data.SatietyFill, 0f, _satiety.Current / maximumSatiety, pixel, _satietyBarColor);
        }

        // 톡: 생긴 뒤 _popSeconds 동안 _popScale배에서 1배로 줄어든다.
        // 포물선: 옆으로는 일정하게(_numberDrift × t), 위로는 처음 빠르고 끝에서 느리게(_numberRise × (1 − (1 − t)²)) → 길이 위로 볼록한 곡선이 된다.
        // 끝으로 갈수록 빨리 흐려진다(투명도 1 − t²)
        void DrawPopup(CombatOverlay overlay, Camera cam, Popup p)
        {
            CombatDisplayData data = overlay.Data;
            float age = Time.time - p.Born;
            float t = Mathf.Clamp01(age / _numberSeconds);
            float pop = Mathf.Lerp(_popScale, 1f, Mathf.Clamp01(age / Mathf.Max(0.01f, _popSeconds)));
            float rise = 1f - (1f - t) * (1f - t);
            var offset = new Vector2(p.Side * _numberDrift * t, _numberRise * rise);
            Color color = Faded(p.Color, 1f - t * t);
            Vector2 center = cam.WorldToScreenPoint(p.At + offset);
            float pixel = CombatOverlay.PixelSize(cam, NumberLean) * pop;
            Sprite[] digits = DigitsOf(p.Size, data);
            Sprite mark = p.Guarded ? data.GuardMark : null;
            if (p.Amount <= 0 && mark != null)
            {
                // 다 막혔다: 숫자 0 대신 방패와 '막힘'
                float right = overlay.Mark(mark, center - new Vector2((mark.rect.width + 9f) * pixel, 0f), Mathf.RoundToInt(pixel), color);
                overlay.Word(DebugGui.English ? "blocked" : "막힘", new Vector2(right + pixel, center.y), data.WordSize * pop, color, true);
                return;
            }
            overlay.Number(p.Amount, digits, center, pixel, color, mark);
            if (p.Word != null)
                overlay.Word(p.Word, center + Vector2.up * (digits[0].rect.height * pixel * .5f + data.WordSize * .55f * DebugGui.Scale), data.WordSize, color);
        }

        Watched Find(EnemyBrain brain)
        {
            foreach (var w in _watched)
                if (w.Brain == brain) return w;
            return null;
        }

        // ── 숫자의 크기와 색 ──

        static Sprite[] DigitsOf(NumberSize size, CombatDisplayData data)
        {
            Sprite[] digits = size == NumberSize.Small ? data.SmallDigits : size == NumberSize.Large ? data.LargeDigits : data.Digits;
            return digits.Length == 10 ? digits : data.Digits;
        }

        static bool IsWallHit(EnemyDamageReport r) => r.Type == EnemyDamageReport.Kind.Status && r.Cause == StatusEffect.Knockback;

        // 크게: 플레이어가 직접 때린 센 공격, 이번에 약해졌거나 쓰러진 공격. 작게: 화상·중독 틱, 격앙 보스가 줄여 받은 피해
        NumberSize SizeOf(EnemyDamageReport r)
        {
            if (r.Type == EnemyDamageReport.Kind.Guarded) return NumberSize.Normal;
            if (r.Type == EnemyDamageReport.Kind.Status) return IsWallHit(r) ? NumberSize.Normal : NumberSize.Small;
            if (BossDefense.Reduced(r)) return NumberSize.Small;
            return IsBig(r) ? NumberSize.Large : NumberSize.Normal;
        }

        bool IsBig(EnemyDamageReport r) => r.Amount >= _heavyDamage || r.JustWeakened || r.Hp <= 0;

        Color ColorOf(EnemyDamageReport r)
        {
            if (r.Type == EnemyDamageReport.Kind.Direct)
            {
                if (BossDefense.Reduced(r)) return _defendedColor;   // 지속 피해 숫자는 원래 색 그대로
                return _data != null && IsBig(r) ? _data.LargeHitColor : Color.white;
            }
            if (r.Type == EnemyDamageReport.Kind.Guarded) return _guardedColor;
            if (_rules != null && r.Cause == StatusEffect.Burn) return _rules.BurnColor;
            if (_rules != null && r.Cause == StatusEffect.Poison) return _rules.PoisonColor;
            return _wallHitColor;
        }
    }
}
