using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>맞음 연출: 적이나 플레이어가 '진짜로 맞은' 순간 몸을 하얗게 번쩍이고 잠깐 찌그러뜨린다.
    /// 플레이어가 때린 순간에는 게임을 아주 짧게 멈추고(HitStop), 카메라와 맞은 몸 그림을 때린 쪽으로 밀고(ScreenShake.Kick·HitRecoil),
    /// 맞은 자리에 불꽃과 파편을 띄운다. 세기는 보통·센 공격·약해짐·처치 네 가지다(HitImpact).
    /// 게임 규칙은 바꾸지 않고 알림만 듣는다(관찰자). 적 = EnemyHealth.AnyDamageReported 중 직접 피해·껍질 피해만
    /// (상태 효과 틱에는 하지 않는다 — 틱마다 번쩍이면 몸의 상태 색이 가려진다). 플레이어 = PlayerHealth.HitAccepted(무적이면 오지 않는다).
    /// 씬·프리팹에 붙이지 않는다: 게임이 시작되면 스스로 하나 생기고(DontDestroyOnLoad), 데이터는 Resources 폴더에서 읽는다(HitFxData).
    /// 다시 하기·타이틀로처럼 씬을 다시 불러도 그대로 하나이고, 씬마다 새로 생긴 플레이어를 다시 찾아 듣는다. 수치는 HitFxData에 있다.</summary>
    public sealed class HitFeedback : MonoBehaviour
    {
        const string ObjectName = "HitFeedback (맞음 연출 · 자동 생성)";

        static HitFeedback _instance;   // 하나만 있게 기억해 둔다

        HitFxData _fx;
        PlayerHealth _player;           // 지금 씬의 플레이어(없는 씬도 있다 — 타이틀·적 시험 씬)
        PlayerPartyController _party;

        // 도메인 리로드를 끈 설정에서는 정적 값이 지난 플레이에서 남는다 → 플레이를 시작할 때 비운다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        // 플레이를 시작할 때 한 번(첫 씬을 부른 뒤) 불린다. 이미 있으면 만들지 않는다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            HitFxData fx = HitFxData.Load();
            if (fx == null)
            {
                Debug.LogWarning("HitFeedback: Resources 폴더에 HitFxData가 없어 맞음 연출을 끈다. 메뉴 AniWay → 맞음 연출 입히기를 누른다");
                return;
            }
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);   // 씬을 바꿔도 지워지지 않는다
            go.AddComponent<HitStop>();
            _instance = go.AddComponent<HitFeedback>();
            _instance._fx = fx;
            _instance.WatchPlayer();   // 첫 씬은 이미 불린 뒤라 여기서 한 번 찾는다
        }

        void OnEnable()
        {
            EnemyHealth.AnyDamageReported += OnEnemyHit;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable()
        {
            EnemyHealth.AnyDamageReported -= OnEnemyHit;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            StopWatchingPlayer();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => WatchPlayer();

        // 새 씬의 플레이어를 찾아 듣는다. 앞 씬의 플레이어는 듣기를 멈춘다
        void WatchPlayer()
        {
            StopWatchingPlayer();
            _player = FindAnyObjectByType<PlayerHealth>();
            if (_player == null) return;
            _party = _player.GetComponent<PlayerPartyController>();
            _player.HitAccepted += OnPlayerHit;
            _player.HpDamaged += OnPlayerHurt;
            if (_party != null) _party.Swapped += OnSwapped;
        }

        void StopWatchingPlayer()
        {
            if (_player != null)
            {
                _player.HitAccepted -= OnPlayerHit;
                _player.HpDamaged -= OnPlayerHurt;
            }
            if (_party != null) _party.Swapped -= OnSwapped;
            _player = null;
            _party = null;
        }

        void OnEnemyHit(EnemyDamageReport report)
        {
            if (_fx == null || report.Type == EnemyDamageReport.Kind.Status) return;
            // 깎인 양이 0인 직접 피해 = 개발자 모드에서 HP를 올린 경우. 껍질은 0이어도 '막았다'를 보이려고 번쩍인다
            if (report.Type == EnemyDamageReport.Kind.Direct && report.Amount <= 0) return;
            SpriteRenderer body = EnemyBody(report.Enemy);
            Punch(body, report.Enemy.transform);
            if (report.Source != null) Strike(report, body);   // 시험 키·개발자 모드로 깎은 HP는 번쩍임만
        }

        // 때린 순간: 멈춤 → 카메라 밀림 → 몸 밀림 → 맞은 자리의 불꽃·파편
        void Strike(EnemyDamageReport report, SpriteRenderer body)
        {
            bool killed = report.Hp <= 0;
            bool heavy = killed || report.JustWeakened || report.Amount >= _fx.HeavyDamage;
            HitImpact impact = killed ? _fx.Kill : report.JustWeakened ? _fx.Weaken : heavy ? _fx.Heavy : _fx.Light;
            Vector2 toEnemy = report.Enemy.Position - (Vector2)report.Source.transform.position;
            Vector2 direction = toEnemy.sqrMagnitude > 0.0001f ? toEnemy.normalized : Vector2.zero;
            if (toEnemy.magnitude <= _fx.Reach)   // 멀리 날아간 공격이 맞았을 때 화면이 멈추면 어색하다
            {
                HitStop.Play(impact.Stop, impact.Gap);
                ScreenShake.Kick(direction, _fx.KickSeconds, impact.Kick);
            }
            if (body == null) return;

            bool boss = !report.Enemy.TryGetComponent(out EnemyBrain _);
            if (report.Type != EnemyDamageReport.Kind.Guarded && body.transform != report.Enemy.transform)   // 껍질로 막으면 밀리지 않는다
            {
                Vector2 push = direction * (impact.Recoil * (boss ? _fx.BossRecoil : 1f));
                push.y *= 0.5f;   // 발밑 그림자는 바닥에 남는다 → 위아래로는 덜 밀어 떠 보이지 않게
                HitRecoil recoil = HitRecoil.On(body.transform);
                if (killed && !boss) recoil.Slide(push);
                else recoil.Play(push, _fx.RecoilSeconds);
            }
            Spark(report.Element, direction, body, report.Enemy.transform, heavy);
        }

        void Spark(Element element, Vector2 direction, SpriteRenderer body, Transform enemy, bool heavy)
        {
            Bounds bounds = BodyBounds.Of(body);
            Vector2 at = (Vector2)bounds.center - direction * (bounds.extents.x * 0.45f);   // 때린 쪽에 가까운 몸 표면
            // 픽셀이 비스듬히 깨지지 않게 네 방향 중 가장 가까운 쪽으로만 돌린다
            float angle = Mathf.Round(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg / 90f) * 90f;
            FrameFx spark = FrameFx.Spawn(_fx.SparkOf(element, heavy), at, angle);
            // 사막에서는 몸이 통째로 앞에 그려진다(DesertDepthSorting) → 맞은 몸과 같은 묶음에 넣어야 가려지지 않는다
            if (spark != null) spark.SortRelativeTo(body, 3, enemy);

            var palette = AnimalFxData.InheritedSkillPalette(element);
            for (int i = heavy ? _fx.HeavyBits : _fx.LightBits; i > 0; i--)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, Random.Range(-48f, 48f)) * direction;
                PixelBits.Emit(at + Random.insideUnitCircle * 0.08f, way * Random.Range(1.6f, heavy ? 5f : 3.6f) + Vector2.up * Random.Range(0f, 1.4f),
                    9f, Random.Range(0.18f, 0.34f), heavy && i % 2 == 0 ? 3 : 2, i % 3 == 0 ? palette.Body : palette.Highlight);
            }
        }

        void OnPlayerHit()
        {
            if (_fx != null && _party != null) Punch(_party.BodyRenderer, _party.transform);
        }

        // 보호막이 다 막은 공격에는 멈추지도 떨리지도 않는다(HP가 줄었을 때만 불린다). 중독 같은 지속 피해도 오지 않는다
        void OnPlayerHurt(int lost)
        {
            if (_fx == null) return;
            bool down = !_player.IsAlive;   // 이번에 맞아 이 동물이 쓰러졌다
            HitStop.Play(down ? _fx.DownStop : _fx.HurtStop, 0f);
            ScreenShake.Play(_fx.HurtShakeSeconds, down ? _fx.DownShake : _fx.HurtShake);
        }

        // 교대는 몸 크기를 동물에 맞게 새로 정한다 → 맞음 찌그러뜨림이 도는 중이었다면 '원래 크기'를 다시 잰다
        void OnSwapped(int previous, int index, bool automatic)
        {
            SpriteRenderer body = _party.BodyRenderer;
            SquashPunch squash = body != null ? body.GetComponent<SquashPunch>() : null;
            if (squash != null) squash.Rebase();
        }

        // 몸 그림을 번쩍이고, 그림이 자식이면 찌그러뜨린다(루트면 충돌 크기까지 바뀌므로 번쩍임만)
        void Punch(SpriteRenderer body, Transform root)
        {
            if (body == null) return;
            SpriteFlash flash = SpriteFlash.On(body, _fx.FlashMaterial);
            if (flash != null) flash.Flash(_fx.FlashColor, _fx.FlashSeconds);
            if (body.transform != root) SquashPunch.On(body.transform).Play(_fx.Squash, _fx.SquashSeconds);
        }

        static SpriteRenderer EnemyBody(EnemyHealth enemy)
        {
            if (enemy.TryGetComponent(out EnemyBrain brain)) return brain.BodySprite;
            if (enemy.TryGetComponent(out BossBrain boss)) return boss.BodySprite;
            return null;
        }
    }
}
