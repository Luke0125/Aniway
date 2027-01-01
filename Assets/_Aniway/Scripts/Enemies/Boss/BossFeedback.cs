using TMPro;
using UnityEngine;

namespace AniWay
{
    /// <summary>보스 연출. 보스의 알림과 상태를 '듣고 읽기만' 해서 도형·글자로 보여 준다(보스 행동은 바꾸지 않는다 — 관찰자).
    /// 35% 순간: 무적 1초 동안 흰 덮개 깜빡임·흔들림·보라 고리·'약해짐!' / 격앙: 몸 뒤 붉은 오라 맥박과 방패 / 기둥 가까이: '[정화 키] 정화' /
    /// 영구 기절: 회색 덮개·도는 별·'기절 [정화 키] 길게 눌러 정화' / 본체 정화 중: 오염이 발끝부터 걷히는 그림(없으면 덮개가 하늘색으로) / 정화 완료·처치: 고리·흔들림·글자.
    /// 몸 색 자체는 상태 효과 색(EnemyStatus)이 매 프레임 칠하므로 건드리지 않는다. 몸 그림은 정화 중에만 바꿔 끼운다(그 밖의 동작은 BossMotion). 수치는 BossFxData에 있다.
    /// 덮개는 몸 모양 그대로의 실루엣(SpriteFlash, 재질은 HitFxData)이다. HitFxData가 없을 때만 예전처럼 둥근 원(_overlay)에 칠한다.
    /// 땅속에 숨은 동안(몸 그림이 꺼짐) 덮개도 숨는다 → 덮개만 허공에 보이지 않는다.</summary>
    [RequireComponent(typeof(BossBrain))]
    public class BossFeedback : MonoBehaviour
    {
        [Tooltip("몸 뒤 오라(격앙). 몸 둘레를 그릴 수 없을 때만 쓴다")]
        [SerializeField] SpriteRenderer _aura;
        [Tooltip("몸 위 둥근 덮개(번쩍임·기절·정화 진행). 몸 모양 덮개를 쓸 수 없을 때만 쓴다")]
        [SerializeField] SpriteRenderer _overlay;
        [Tooltip("머리 위 별들의 부모(기절)")]
        [SerializeField] Transform _stunMark;
        [Tooltip("안내 글자(기절한 보스 위·가까운 기둥 위)")]
        [SerializeField] TextMeshPro _prompt;

        const int RevealMotes = 7;   // 오염이 한 단계 걷힐 때마다 오르는 빛 알갱이

        BossBrain _boss;
        BossPurifyChannel _channel;
        EnemyStatus _status;
        BossFxData _fx;
        SpriteRenderer _defenseBadge;
        SpriteFlash _flash;   // 몸 모양 덮개. 없으면 둥근 원 덮개에 칠한다
        BossRageOutline _rage;   // 격앙한 몸 둘레. 없으면 몸 뒤의 원(_aura)으로 보인다
        BossMomentArt _art;
        SpriteRenderer[] _stars;   // 그림 별을 쓸 때만
        int _starOrder;
        Sprite[] _reveal;     // 본체를 정화하는 동안 오염이 걷히는 그림. 없으면 덮개 색으로만 알린다
        int _revealed;        // 지금까지 걷힌 그림 번호. 정화를 멈추면 처음부터
        Vector3 _stunHome;    // 별이 도는 자리(옮기기 전)
        string _key;
        string _stunLabel;
        float _flashUntil;
        bool _finished;

        /// <summary>기절한 보스나 가까운 기둥 위에 뜨는 안내 글자. 화면 끝 UI가 글자를 덮는지 볼 때 쓴다(HudOcclusionFade).</summary>
        public TextMeshPro Prompt => _prompt;

        void Awake()
        {
            _boss = GetComponent<BossBrain>();
            _channel = GetComponent<BossPurifyChannel>();
        }

        void Start()
        {
            _fx = _boss.Settings != null ? _boss.Settings.Fx : null;
            if (_fx == null || _aura == null || _overlay == null || _stunMark == null || _prompt == null)
            {
                Debug.LogWarning($"{name}: 보스 연출 데이터나 부품이 비어 있어 연출을 끈다. 메뉴 AniWay → 연구원 보스 시험 씬 만들기를 누른다", this);
                enabled = false;
                return;
            }
            _status = GetComponent<EnemyStatus>();
            _status.SetBaseColor(_fx.BodyColor);
            _status.TintScale = _fx.StatusTint;
            PlayerKeyBindings.Changed += RefreshPromptWords;
            ScreenWords.Keep(this, RefreshPromptWords);
            HitFxData hitFx = HitFxData.Load();
            _flash = hitFx != null ? SpriteFlash.On(_boss.BodySprite, hitFx.FlashMaterial) : null;
            if (_flash != null) _overlay.gameObject.SetActive(false);   // 몸 모양 덮개를 쓰면 둥근 원은 늘 꺼 둔다
            _rage = hitFx != null ? BossRageOutline.On(_boss.BodySprite, hitFx.FlashMaterial, _fx) : null;
            DressStars();
            EnemyEndingData endings = EnemyEndingData.Load();
            EnemyEndingData.Art ending = endings != null ? endings.ArtOf(_boss.Data) : null;
            if (ending != null && ending.Reveal.Length > 0 && _boss.BodySprite != null) _reveal = ending.Reveal;
            _stunHome = _stunMark.localPosition;
            _boss.WeakenStarted += OnWeakenStarted;
            _boss.Staggered += OnStaggered;
            _boss.PermanentlyStunned += OnStunned;
            _boss.Killed += OnKilled;
            _boss.Purified += OnPurified;
            HideAll();
        }

        // 키나 언어를 바꾸면 다시 적는다
        void RefreshPromptWords()
        {
            _key = _fx.PurifyKeyName();
            _stunLabel = $"<color=#{ColorUtility.ToHtmlStringRGB(_fx.StarColor)}>{Words.Of(_fx.StunText)}</color>\n";
        }

        // 프리팹의 네모 별을 그림 별로 갈아입힌다
        void DressStars()
        {
            _art = BossMomentArt.Load();
            if (_art == null || _art.Stars.Length == 0) return;
            _stars = new SpriteRenderer[_stunMark.childCount];
            for (int i = 0; i < _stars.Length; i++)
            {
                if (!_stunMark.GetChild(i).TryGetComponent(out SpriteRenderer star)) continue;
                _stars[i] = star;
                _starOrder = star.sortingOrder;
                star.color = Color.white;
                star.transform.localRotation = Quaternion.identity;
                star.transform.localScale = Vector3.one;
            }
        }

        void OnDestroy()
        {
            PlayerKeyBindings.Changed -= RefreshPromptWords;
            if (_boss == null) return;
            _boss.WeakenStarted -= OnWeakenStarted;
            _boss.Staggered -= OnStaggered;
            _boss.PermanentlyStunned -= OnStunned;
            _boss.Killed -= OnKilled;
            _boss.Purified -= OnPurified;
        }

        void Update()
        {
            if (_finished) return;
            float now = Time.time;
            UpdateAura(now);
            UpdateOverlay(now);
            UpdateStunMark(now);
            UpdatePrompt();
        }

        // 애니메이터가 이번 프레임의 기절 그림을 넣은 뒤에 정화되는 그림으로 바꿔 끼운다. 정화를 멈추면 다시 기절 그림이 보인다
        void UpdateReveal()
        {
            if (_reveal == null || _finished || !IsPurifyingBody)
            {
                if (_revealed > 0 && !_finished) _status.SetBaseColor(_fx.BodyColor);
                _revealed = 0;
                return;
            }
            SpriteRenderer body = _boss.BodySprite;
            int step = Mathf.Min((int)(_channel.Progress * _reveal.Length), _reveal.Length - 1);
            body.sprite = _reveal[step];
            if (step <= _revealed) return;
            _revealed = step;
            _status.SetBaseColor(Color.Lerp(_fx.BodyColor, Color.white, _channel.Progress));   // 오염 때문에 어둡던 몸도 함께 밝아진다
            // 빛이 지나간 높이에서 맑은 빛 알갱이가 오른다
            Bounds bounds = BodyBounds.Of(body);
            float height = Mathf.Lerp(bounds.min.y + bounds.size.y * 0.2f, bounds.center.y + bounds.size.y * 0.15f, _channel.Progress);
            for (int i = 0; i < RevealMotes; i++)
                PixelBits.Emit(new Vector2(bounds.center.x + Random.Range(-0.45f, 0.45f) * bounds.size.x, height),
                    new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.5f, 1f)), 0f, Random.Range(0.35f, 0.6f), i % 3 == 0 ? 3 : 2, _fx.CleanColor);
        }

        void LateUpdate()
        {
            UpdateReveal();
            bool show = !_finished && _fx.DefenseBadge != null && _boss.EnragedDamageReduction > 0f
                && !_boss.IsBurrowed && BodyShown;
            if (!show)
            {
                HideDefenseBadge();
                return;
            }

            if (_defenseBadge == null)
            {
                _defenseBadge = new GameObject("BossDefenseBadge").AddComponent<SpriteRenderer>();
                _defenseBadge.transform.SetParent(transform, false);
                _defenseBadge.sprite = _fx.DefenseBadge;
                _defenseBadge.sharedMaterial = _aura.sharedMaterial;
                _defenseBadge.sortingLayerID = _aura.sortingLayerID;
                _defenseBadge.sortingOrder = 22;
                _defenseBadge.transform.localScale = Vector3.one * (0.55f / _fx.DefenseBadge.bounds.size.y);
            }

            // 중독 표시는 왼쪽 위에 오므로 방패는 몸의 오른쪽 위를 따라갑니다.
            SpriteRenderer body = _boss.BodySprite;
            Bounds bounds = body != null ? BodyBounds.Of(body)
                : new Bounds(transform.position, Vector3.one * (_boss.Data.BodyRadius * 2f));
            _defenseBadge.transform.position = new Vector3(bounds.max.x + 0.24f, bounds.max.y + 0.12f, transform.position.z);
            _defenseBadge.enabled = true;
        }

        void OnDisable() => HideDefenseBadge();

        void HideDefenseBadge()
        {
            if (_defenseBadge != null) _defenseBadge.enabled = false;
        }

        // 격앙(기절 전)일 때만: 1초에 AuraPulsePerSecond번 커졌다 작아지고, 클 때 진해진다
        void UpdateAura(float now)
        {
            bool on = _boss.IsEnraged && !_boss.IsPermanentlyStunned && !_boss.IsBurrowed;
            if (_rage != null)
            {
                _rage.Show(on);
                return;
            }
            _aura.gameObject.SetActive(on);
            if (!on) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * Mathf.PI * 2f * _fx.AuraPulsePerSecond);
            _aura.transform.localScale = Vector3.one * Mathf.Lerp(_fx.AuraScaleMin, _fx.AuraScaleMax, pulse);
            Color c = _fx.AuraColor;
            c.a *= Mathf.Lerp(_fx.AuraMinAlpha, 1f, pulse);
            _aura.color = c;
        }

        // 덮개의 우선순위: 35% 무적 깜빡임 → 기절(정화 중이면 걷히거나 하늘색으로) → 없음
        void UpdateOverlay(float now)
        {
            Color c = Color.clear;
            if (now < _flashUntil)
            {
                bool lit = Mathf.FloorToInt((_flashUntil - now) / Mathf.Max(0.01f, _fx.FlashBlinkSeconds)) % 2 == 0;
                if (GameSettings.ReduceFlash) c = Softened(_fx.FlashColor);   // 깜빡이지 않고 옅게 칠해 둔다
                else if (lit) c = _fx.FlashColor;
            }
            else if (_boss.IsPermanentlyStunned)
            {
                float progress = IsPurifyingBody ? _channel.Progress : 0f;
                // 정화되는 그림이 있으면 덮개는 일찍 걷어 그림을 보여 준다
                c = _reveal != null ? Color.Lerp(_fx.StunTint, Color.clear, progress * 4f) : Color.Lerp(_fx.StunTint, _fx.CleanColor, progress);
            }
            Paint(c);
        }

        // 설정의 '번쩍임 줄이기'를 켰으면 옅어진 색
        static Color Softened(Color c)
        {
            c.a *= GameSettings.FlashStrength;
            return c;
        }

        // 몸 모양 덮개가 있으면 그쪽에 '계속 칠하는 색'으로 준다 → 그동안은 맞음 번쩍임이 겹치지 않고, 몸 그림이 꺼지면 저절로 숨는다.
        // 둥근 원은 몸 그림과 따로라서, 몸 그림이 꺼졌으면(땅속에 숨음) 여기서 투명하게 한다
        void Paint(Color c)
        {
            if (_flash != null) _flash.SetTint(c);
            else _overlay.color = BodyShown ? c : Color.clear;
        }

        bool BodyShown => _boss.BodySprite == null || _boss.BodySprite.enabled;

        // 기절한 동안 별 StarCount개가 머리 위에서 납작한 원(위에서 비스듬히 본 모양)을 그리며 돈다
        void UpdateStunMark(float now)
        {
            bool on = _boss.IsPermanentlyStunned;
            _stunMark.gameObject.SetActive(on);
            if (!on) return;
            Vector2 offset = _fx.StarOffset;
            _stunMark.localPosition = _stunHome + new Vector3(_boss.RenderedFacing.x < 0f ? -offset.x : offset.x, offset.y, 0f);
            int count = _stunMark.childCount;
            float turn = now * _fx.StarTurnsPerSecond * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float angle = turn + i * Mathf.PI * 2f / count;
                _stunMark.GetChild(i).localPosition = new Vector3(Mathf.Cos(angle) * _fx.StarOrbitRadius, Mathf.Sin(angle) * _fx.StarOrbitRadius * _fx.StarOrbitFlatten, 0f);
                if (_stars == null || _stars[i] == null) continue;
                _stars[i].sprite = _art.Stars[(int)(now * _art.StarFps + i * 1.4f) % _art.Stars.Length];
                bool behind = Mathf.Sin(angle) > 0f && _boss.BodySprite != null;   // 뒤쪽 반 바퀴는 머리 뒤로 지나간다
                _stars[i].sortingOrder = behind ? _boss.BodySprite.sortingOrder - 1 : _starOrder;
            }
        }

        // 기절한 보스 위에는 늘, 기둥은 플레이어가 정화 거리 안에 왔을 때만 그 기둥 위에 안내를 띄운다
        void UpdatePrompt()
        {
            if (_boss.IsPermanentlyStunned)
            {
                string line = IsPurifyingBody ? Percent(_channel.Progress) : Words.Of(_fx.BodyPrompt, _key);
                ShowPrompt(_boss.Position + Vector2.up * (_boss.Data.BodyRadius + _fx.TextHeight), _stunLabel + line, _fx.TextSize);
                return;
            }
            BossPillar pillar = _channel != null ? _channel.PillarInReach : null;
            if (pillar != null)
            {
                string line = _channel.IsChanneling ? Percent(pillar.Progress) : Words.Of(_fx.PillarPrompt, _key);
                ShowPrompt((Vector2)pillar.transform.position + Vector2.up * _fx.PillarPromptHeight, line, _fx.PillarPromptSize);
                return;
            }
            _prompt.gameObject.SetActive(false);
        }

        bool IsPurifyingBody => _channel != null && _channel.IsChanneling && _boss.IsPermanentlyStunned;

        string Percent(float progress) => Words.Of(_fx.PurifyingText, Mathf.FloorToInt(progress * 100f));

        void ShowPrompt(Vector2 at, string text, float size)
        {
            _prompt.gameObject.SetActive(true);
            _prompt.transform.position = at;
            _prompt.fontSize = size;
            _prompt.text = text;
        }

        // 35% 아래로 내려간 순간(1초 무적 전환이 시작될 때)
        void OnWeakenStarted()
        {
            _flashUntil = Time.time + _boss.Settings.TransitionSeconds;
            ScreenShake.Play(_fx.WeakenShakeSeconds, _fx.WeakenShakeAmplitude);
            FxBurst.Spawn(_fx.RingSprite, _boss.Position, _fx.WeakenColor, _fx.WeakenRingRadius, _fx.RingSeconds);
            FxText.Spawn(_fx, _fx.WeakenText, _boss.Position, _fx.WeakenColor, HeadHeight, transform);
        }

        void OnStaggered() =>
            FxBurst.Spawn(_fx.RingSprite, _boss.Position, new Color(1f, 0.92f, 0.45f), _boss.Data.BodyRadius + 0.7f, 0.4f);

        void OnStunned()
        {
            ScreenShake.Play(_fx.StunShakeSeconds, _fx.StunShakeAmplitude);
            FxBurst.Spawn(_fx.RingSprite, _boss.Position, _fx.StarColor, _fx.StunRingRadius, _fx.RingSeconds);
        }

        void OnPurified() => Finish(_fx.CleanColor, _fx.PurifiedText, _fx.PurifiedShakeSeconds, _fx.PurifiedShakeAmplitude);

        void OnKilled()
        {
            FxBurst.Spawn(_fx.DiscSprite, _boss.Position, Softened(_fx.KilledFlashColor), _boss.Data.BodyRadius * _fx.KilledFlashScale, _fx.KilledFlashSeconds);
            Finish(_fx.KilledColor, _fx.KilledText, _fx.KilledShakeSeconds, _fx.KilledShakeAmplitude);
        }

        // 몸은 마지막 장면(EnemyEnding)이 빛이나 재로 지운다. 고리·글자는 따로 떨어진 오브젝트라 그 뒤에도 남는다
        void Finish(Color color, string text, float shakeSeconds, float shakeAmplitude)
        {
            _finished = true;
            Vector2 at = _boss.Position;
            Color solid = color;
            solid.a = 1f;
            for (int i = 0; i < _fx.FinishRingCount; i++)
                FxBurst.Spawn(_fx.RingSprite, at, solid, _fx.FinishRingRadius, _fx.RingSeconds, i * _fx.FinishRingGap);
            ScreenShake.Play(shakeSeconds, shakeAmplitude);
            FxText.Spawn(_fx, text, at, solid, HeadHeight);
            HideAll();
            // 몸이 흐려질 때(EnemyHealth) 켜져 있는 그림은 모두 투명도가 1부터 내려간다 → 투명한 덮개가 검게 보이지 않게 끈다
            _overlay.gameObject.SetActive(false);
        }

        float HeadHeight => _boss.Data.BodyRadius + _fx.PopupHeight;

        void HideAll()
        {
            HideDefenseBadge();
            _aura.gameObject.SetActive(false);
            if (_rage != null) _rage.Show(false);
            Paint(Color.clear);
            _stunMark.gameObject.SetActive(false);
            _prompt.gameObject.SetActive(false);
        }
    }
}
