using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>첫 판 안내: 처음 겪는 순간(약해진 적, 반으로 준 포만감, 보스의 기둥 …)에 화면 아래 가운데에 짧은 카드를 띄운다. 게임은 멈추지 않는다.
    /// 그 행동을 한 번 해 보면 익힌 것으로 적어 두고 다시 띄우지 않는다. 안 해 봤어도 모두 세 번까지만 띄운다.
    /// 적어 두는 곳은 PlayerPrefs(ProgressKey)라 게임을 다시 켜도 남는다. 다시 보려면 메뉴 AniWay → 첫 판 안내 다시 보기.
    /// StageHudCombat이 만들어 연결한다. 읽기만 하고 게임은 바꾸지 않는다.</summary>
    [DefaultExecutionOrder(221)]   // 전투 HUD(220)가 이번 프레임의 방·보스를 정한 뒤
    public sealed class HudHints : MonoBehaviour
    {
        /// <summary>앞에 있을수록 먼저 띄운다.</summary>
        internal enum Hint { BossBody, Pillars, Purify, Eat, LeftSkill, Swap }

        const string SaveKey = ProgressKey.Prefix + "Hint.";
        const int Learned = 100;            // 익혔다(적어 두는 값). 그보다 작으면 띄운 횟수
        const int MaxTimes = 3;
        const float ShowSeconds = 8f;       // 띄워 두는 시간(시험값)
        const float AgainSeconds = 40f;     // 같은 안내를 다시 띄우기까지(시험값)
        const float RestSeconds = 4f;       // 한 안내가 끝나고 다음 안내까지
        const float CheckSeconds = 0.25f, FadeSeconds = 0.2f;
        const float LowRatio = 0.5f;        // 포만감·체력이 이만큼 남으면

        // 카드 자리(1920×1080, 화면 아래 가운데 기준). 파티 칸·축복과 습성 칸 사이, 상태 한 줄 아래, 화면 밖 적 화살표 위
        static readonly Vector2 CardAt = new Vector2(31f, 72f), CardSize = new Vector2(474f, 150f);
        static readonly Vector2 TitleAt = new Vector2(-6f, 31f), TitleSize = new Vector2(416f, 34f);
        static readonly Vector2 BodyAt = new Vector2(-6f, -15f), BodySize = new Vector2(416f, 62f);
        static readonly Color TitleColor = new Color(1f, 0.824f, 0.478f), BodyColor = new Color(1f, 0.92f, 0.76f);
        const string KeyColor = "#FFFFFF";

        readonly int[] _times = new int[System.Enum.GetValues(typeof(Hint)).Length];
        float[] _readyAt;
        int _shown = -1;                    // 지금 띄운 안내(Hint 번호)
        float _hideAt, _nextAt, _checkAt;
        int _food;

        CanvasGroup _card;
        TMP_Text _title, _body;
        StageLabFlow _flow;
        Camera _camera;
        PlayerPartyController _party;
        PlayerInputReader _input;
        PlayerSkillController _skills;
        PlayerSatiety _satiety;
        PlayerFoodPouch _pouch;

        /// <summary>카드의 자리. 몸이 뒤에 들어오면 흐려지게 HudOcclusionFade가 읽는다.</summary>
        internal RectTransform Card => (RectTransform)_card.transform;

        internal void Build(RectTransform parent, int siblingIndex, HudSkin skin, TMP_FontAsset font, GameObject player, StageLabFlow flow, Camera camera)
        {
            _flow = flow;
            _camera = camera;
            _party = player.GetComponent<PlayerPartyController>();
            _input = player.GetComponent<PlayerInputReader>();
            _skills = player.GetComponent<PlayerSkillController>();
            _satiety = player.GetComponent<PlayerSatiety>();
            _pouch = player.GetComponent<PlayerFoodPouch>();
            _readyAt = new float[_times.Length];
            for (int i = 0; i < _times.Length; i++) _times[i] = PlayerPrefs.GetInt(SaveKey + (Hint)i, 0);

            var card = new GameObject("HintCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            _card = card.GetComponent<CanvasGroup>();
            _card.alpha = 0f;
            _card.blocksRaycasts = _card.interactable = false;
            var rect = (RectTransform)card.transform;
            rect.SetParent(parent, false);
            rect.SetSiblingIndex(siblingIndex);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = CardAt;
            rect.sizeDelta = CardSize;
            var plate = card.GetComponent<Image>();
            plate.sprite = skin.WavePanel;
            plate.raycastTarget = false;
            _title = Label("Title", font, 25f, TitleColor, TitleAt, TitleSize);
            _title.fontStyle = FontStyles.Bold;
            _body = Label("Body", font, 19f, BodyColor, BodyAt, BodySize);
            card.SetActive(false);
            ScreenWords.Keep(this, WriteShown);
            Listen();
        }

        void Listen()
        {
            EnemyHealth.AnyResolved += OnResolved;
            if (_party != null) _party.Swapped += OnSwapped;
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
        }

        void OnDestroy()
        {
            EnemyHealth.AnyResolved -= OnResolved;
            if (_party != null) _party.Swapped -= OnSwapped;
            if (_skills != null) _skills.SkillUsed -= OnSkillUsed;
        }

        void OnResolved(EnemyHealth enemy, bool purified)
        {
            if (!purified || enemy == null) return;
            if (enemy.GetComponent<BossBrain>() == null) Learn(Hint.Purify);
            else Learn(Hint.BossBody);
        }

        void OnSwapped(int previous, int current, bool automatic)
        {
            if (!automatic) Learn(Hint.Swap);
        }

        void OnSkillUsed(PlayerSkillBehaviour skill)
        {
            if (_skills.IsConsumedSkill(skill)) Learn(Hint.LeftSkill);
        }

        void LateUpdate()
        {
            if (_card == null) return;
            bool open = CanShow();
            if (open && Time.time >= _checkAt)
            {
                _checkAt = Time.time + CheckSeconds;
                Check();
            }
            if (_shown >= 0 && Time.time >= _hideAt) _shown = -1;

            float alpha = Mathf.MoveTowards(_card.alpha, open && _shown >= 0 ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
            _card.alpha = alpha;
            if (_card.gameObject.activeSelf != alpha > 0f) _card.gameObject.SetActive(alpha > 0f);
        }

        // 고르는 창·결과 창이 떠 있거나, HUD가 숨는 보스 등장 장면이거나, 판이 끝났으면 띄우지 않는다
        bool CanShow() => _party != null && _party.IsReady && !_party.IsGameOver && !_flow.IsRunComplete && !_flow.IsChoosingBuff && !_flow.IsShowingBoss &&
            Time.timeScale > 0f && !SceneFader.IsBusy;

        void Check()
        {
            StageLabRoom room = _flow.CurrentRoom;
            BossBrain boss = room.Boss != null ? room.Boss.Boss : null;
            if (boss != null && !boss.Health.IsAlive) boss = null;
            if (_pouch != null)
            {
                if (_pouch.Count < _food) Learn(Hint.Eat);   // 음식이 줄었다 = 먹었다
                _food = _pouch.Count;
            }
            if (boss != null && boss.IsWeakened)
                for (int i = 0; i < boss.PillarCount; i++)
                    if (boss.PillarProgress(i) >= 1f) Learn(Hint.Pillars);

            if (_shown >= 0 || Time.time < _nextAt) return;
            bool fighting = boss != null || (room.Waves != null && room.Waves.IsStarted && !room.Waves.IsCleared);
            if (!fighting) return;
            for (int i = 0; i < _times.Length; i++)
            {
                if (_times[i] >= MaxTimes || Time.time < _readyAt[i] || !IsTime((Hint)i, boss)) continue;
                Show((Hint)i);
                return;
            }
        }

        // 지금이 그 안내를 볼 때인가
        bool IsTime(Hint hint, BossBrain boss) => hint switch
        {
            Hint.BossBody => boss != null && boss.IsPermanentlyStunned,
            Hint.Pillars => boss != null && boss.IsWeakened && !boss.IsPermanentlyStunned && boss.PillarCount > 0,
            Hint.Purify => SeesWeakEnemy(),
            Hint.Eat => _satiety != null && _pouch != null && _pouch.Count > 0 && _satiety.Current <= _satiety.Maximum * LowRatio,
            Hint.LeftSkill => HasLeftSkill(),
            Hint.Swap => IsTired() && _party.ManualCooldownRemaining <= 0f && HasOther(),
            _ => false,
        };

        bool SeesWeakEnemy()
        {
            foreach (EnemyBrain enemy in EnemyBrain.All)
            {
                if (enemy == null || enemy.IsBoss || !enemy.TryGetComponent(out EnemyHealth health) || !health.CanBePurified) continue;
                Vector3 view = _camera.WorldToViewportPoint(enemy.Position);
                if (view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f) return true;
            }
            return false;
        }

        bool HasLeftSkill()
        {
            if (_skills == null) return false;
            for (int i = 0; i < _skills.SkillCount; i++)
                if (_skills.IsConsumedSkill(_skills.GetSkillAt(i))) return true;
            return false;
        }

        bool IsTired()
        {
            PlayerAnimalState animal = _party.CurrentState;
            return animal != null && animal.Hp <= animal.MaxHp * LowRatio;
        }

        bool HasOther()
        {
            for (int i = 0; i < RunSetup.PartySize; i++)
                if (i != _party.CurrentSlotIndex && _party.IsPlayable(i)) return true;
            return false;
        }

        void Show(Hint hint)
        {
            _shown = (int)hint;
            WriteShown();
            _hideAt = Time.time + ShowSeconds;
            _nextAt = _hideAt + RestSeconds;
            _readyAt[_shown] = _hideAt + AgainSeconds;
            Save(hint, _times[_shown] + 1);
        }

        void WriteShown()
        {
            if (_shown >= 0) (_title.text, _body.text) = Describe((Hint)_shown);
        }

        /// <summary>해 봤다: 다시 띄우지 않고, 떠 있으면 바로 내린다.</summary>
        void Learn(Hint hint)
        {
            if (_times[(int)hint] >= Learned) return;
            Save(hint, Learned);
            if (_shown != (int)hint) return;
            _shown = -1;
            _nextAt = Time.time + RestSeconds;
        }

        void Save(Hint hint, int value)
        {
            _times[(int)hint] = value;
            PlayerPrefs.SetInt(SaveKey + hint, value);
        }

        /// <summary>적어 둔 것을 지워 처음부터 다시 띄운다(메뉴·시험용).</summary>
        public static void Forget()
        {
            foreach (Hint hint in System.Enum.GetValues(typeof(Hint))) PlayerPrefs.DeleteKey(SaveKey + hint);
            PlayerPrefs.Save();
        }

        // 제목 한 줄과 내용 두 줄. 키 이름은 지금 설정된 키로 쓴다
        (string, string) Describe(Hint hint)
        {
            string hold = Words.Of("{0} 길게 누르기 — 가까이에 멈춰 서서 합니다.", Key("Player/Purify"));
            return hint switch
            {
                Hint.BossBody => (Words.Of("이제 보스를 정화할 수 있습니다"),
                    $"{hold}\n{Words.Of(RunSetup.IsEndless ? "정화한 보스마다 오염 구역이 줄어듭니다." : "정화한 보스의 수에 따라 결말이 달라집니다.")}"),
                Hint.Pillars => (Words.Of("오염 기둥을 정화하세요"),
                    Words.Of("셋을 모두 정화하면 보스가 기절합니다.\n그 전에 쓰러뜨리면 정화가 아니라 처치로 남습니다.")),
                Hint.Purify => (Words.Of("약해진 적은 정화할 수 있습니다"),
                    $"{hold}\n{Words.Of("맞으면 끊기고, 해내면 파티의 체력이 찹니다.")}"),
                Hint.Eat => (Words.Of("포만감이 반으로 줄었습니다"),
                    Words.Of("{0} 음식 먹기 — 남은 동물이 나눠 먹습니다.\n0이 되면 공격과 이동이 절반으로 약해집니다.", Key("Player/EatFood"))),
                Hint.LeftSkill => (Words.Of("떠난 동물의 스킬을 쓸 수 있습니다"),
                    Words.Of("{0} 스킬 바꾸기 · {1} 쓰기\n지금 동물의 속성 효과가 함께 걸립니다.", Key("Player/CycleSkill"), Key("Player/Skill"))),
                _ => (Words.Of("지쳤다면 다른 동물과 교대하세요"),
                    Words.Of("{0} · {1} · {2} — 체력과 포만감은 저마다 따로입니다.\n교대하면 {3:0.##}초 동안 움직이지 못합니다.",
                        Key("Player/Swap1"), Key("Player/Swap2"), Key("Player/Swap3"), _party.SwapPauseSeconds)),
            };
        }

        string Key(string action) => $"<b><color={KeyColor}>{HudKeyLabel.SpokenName(_input.KeyName(action))}</color></b>";

        TMP_Text Label(string name, TMP_FontAsset font, float size, Color color, Vector2 at, Vector2 box)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)label.transform;
            rect.SetParent(_card.transform, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = box;
            var text = label.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
    }
}
