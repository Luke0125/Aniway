using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 아래쪽: 파티 칸 3개(조작 중 칸은 크게, 나머지는 옆으로 밀림) · 축복 판 · 음식 판 · 버프 아이콘 줄 · 현재 동물 습성 아이콘,
    /// 오른쪽 아래 습성 칸 2개(귀향으로 얻은 습성) · 대시 원 · 큰 스킬 원(테두리 = 지금 동물 속성) · 보조 스킬 원 2개(앞 = Q로 다음에 고를 스킬, 뒤 = 그다음, 흐리게).
    /// 매 프레임 끝에 플레이어 부품들을 읽어 그린다(읽기만 하고 게임은 바꾸지 않는다).</summary>
    [DefaultExecutionOrder(220)]
    public sealed class StageHudParty : MonoBehaviour
    {
        [SerializeField] private GameObject _player;
        [SerializeField] private HudSkin _skin;
        [Tooltip("동물 그림을 찾을 카드 데이터(Card_*)")]
        [SerializeField] private AnimalCardData[] _animals = new AnimalCardData[0];
        [Header("파티 칸 줄")]
        [SerializeField] private HudPartySlotView[] _slots = new HudPartySlotView[0];
        [SerializeField] private RectTransform _blessingPlate;
        [Tooltip("칸 줄 왼쪽 아래 모서리의 자리(화면 왼쪽 아래 기준)")]
        [SerializeField] private Vector2 _rowCorner = new Vector2(16f, 36.8f);
        [SerializeField] private float _slotGap = 15f;
        [Header("음식·축복·버프·상태")]
        [SerializeField] private TMP_Text _food;
        [Tooltip("기존 상태 글자. 화면에서는 숨기고 툴팁 글꼴을 읽는 데 사용합니다.")]
        [SerializeField] private TMP_Text _status;
        [Tooltip("현재 조작하는 동물의 습성 아이콘")]
        [SerializeField] private Image _statusIcon;
        [SerializeField] private Image[] _blessingDots = new Image[0];
        [SerializeField] private float _blessingDotSpacing = 20.8f;
        [Tooltip("버프 아이콘(아래부터 위로). 각 아이콘의 부모가 칸 틀이라, 틀째 켜고 끈다")]
        [SerializeField] private Image[] _buffIcons = new Image[0];
        [Header("오른쪽 아래 — 습성 칸·대시·스킬")]
        [Tooltip("귀향으로 얻은 습성 아이콘(귀향한 순서대로, 최대 2). 각 아이콘의 부모가 빈 칸 그림")]
        [SerializeField] private Image[] _habitIcons = new Image[0];
        [SerializeField] private HudSkillSlotView _dashSlot, _mainSkill;
        [Tooltip("보조 스킬 원: 0 = 앞(Q로 다음에 고를 스킬), 1 = 뒤(그다음, 흐리게). 포식할 때마다 하나씩 보인다")]
        [SerializeField] private HudSkillSlotView[] _nextSkills = new HudSkillSlotView[0];
        [Tooltip("큰 스킬 원 테두리(속성 색으로 살짝 물들임)와 그 위 속성 배지의 아이콘")]
        [SerializeField] private Image _skillRing, _skillElement;
        [SerializeField] private ElementPalette _palette;
        [Tooltip("테두리를 속성 색으로 물들이는 정도(0 = 그림 그대로)")]
        [SerializeField, Range(0f, 1f)] private float _ringTint = 0.35f;
        // 카메라 여유·반투명이 읽는 아래쪽 칸: 파티 칸 / 스킬 칸(큰 원·대시·습성) / 다음 스킬 원(반투명만, 카메라 여유에는 안 넣음)
        internal RectTransform[] PartyRects => System.Array.ConvertAll(_slots, slot => slot.Rect);
        internal RectTransform[] SkillRects => System.Array.ConvertAll(new Component[] { _mainSkill, _dashSlot }, c => (RectTransform)c.transform);
        internal RectTransform[] NextSkillRects => System.Array.ConvertAll(_nextSkills, c => (RectTransform)c.transform);
        internal RectTransform[] HabitRects => System.Array.ConvertAll(_habitIcons, icon => (RectTransform)icon.transform.parent);

        private PlayerPartyController _party;
        private PlayerDash _dash;
        private PlayerSkillController _skills;
        private PlayerStatCalculator _stats;
        private PlayerBossEffects _bossEffects;
        private PlayerSatiety _satiety;
        private PlayerFoodPouch _pouch;
        private PlayerBlessings _blessingPool;
        private PlayerBuffs _buffs;
        private PlayerFarewellController _farewell;
        private PlayerInputReader _input;
        private const int EndlessBuffSlots = 8;
        private static readonly Color BuffTextColor = new Color(0.98f, 0.93f, 0.82f);
        private TMP_Text _moreBuffs;   // 칸이 모자랄 때 마지막 칸에 적는 '+N'(무한 모드)
        private TMP_Text[] _buffCounts = new TMP_Text[0];   // 두 번 이상 받은 버프의 횟수. 부모는 글자 밑의 어두운 판(무한 모드)

        private void Awake()
        {
            _party = _player.GetComponent<PlayerPartyController>();
            _dash = _player.GetComponent<PlayerDash>();
            _skills = _player.GetComponent<PlayerSkillController>();
            _stats = _player.GetComponent<PlayerStatCalculator>();
            _bossEffects = _player.GetComponent<PlayerBossEffects>();
            _satiety = _player.GetComponent<PlayerSatiety>();
            _pouch = _player.GetComponent<PlayerFoodPouch>();
            _blessingPool = _player.GetComponent<PlayerBlessings>();
            _buffs = _player.GetComponent<PlayerBuffs>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            _input = _player.GetComponent<PlayerInputReader>();
            _status.gameObject.SetActive(false);
            if (RunSetup.IsEndless) ArrangeBuffSlots(EndlessBuffSlots);
            BindTooltips();
            if (_player.GetComponent<DeathRollSwapHint>() == null) _player.AddComponent<DeathRollSwapHint>();   // 데스롤 때 머리 위 '교대로 탈출' 안내
        }

        // 화면의 글이 번역된 뒤(ScreenWords)에 잰다. 번역한 '축복'이 작은 판보다 길면 판을 넓힌다
        private void Start()
        {
            if (_blessingPlate == null) return;
            var label = _blessingPlate.GetComponentInChildren<TMP_Text>(true);
            Vector2 plateSize = _blessingPlate.sizeDelta, labelSize = label.rectTransform.sizeDelta;
            ScreenWords.Keep(this, () =>
            {
                _blessingPlate.sizeDelta = plateSize;
                label.rectTransform.sizeDelta = labelSize;
                UiLabels.WidenPlate(label, _blessingPlate, 10f);
            });
        }

        // 무한 모드는 버프를 많이 얻습니다. 프리팹의 칸(6개)이 모자란 만큼 첫 칸을 복사해 채우고, 네 칸씩 두 줄로 세웁니다.
        // 한 줄로 쌓으면 왼쪽 가장자리의 '화면 밖 적' 화살표를 가립니다.
        private void ArrangeBuffSlots(int count)
        {
            const int perColumn = 4;
            int made = _buffIcons.Length;
            if (made < 2) return;
            var first = (RectTransform)_buffIcons[0].transform.parent;
            Vector2 corner = first.anchoredPosition;
            float step = ((RectTransform)_buffIcons[1].transform.parent).anchoredPosition.y - corner.y;
            if (made < count) System.Array.Resize(ref _buffIcons, count);
            for (int i = 0; i < _buffIcons.Length; i++)
            {
                if (i >= made)
                {
                    RectTransform copy = Instantiate(first, first.parent);
                    copy.name = $"Buff{i + 1}";
                    copy.SetSiblingIndex(first.GetSiblingIndex() + 1);   // Tab 요약 창보다 뒤에 그려지게
                    _buffIcons[i] = copy.GetChild(0).GetComponent<Image>();
                }
                var slot = (RectTransform)_buffIcons[i].transform.parent;
                slot.anchoredPosition = corner + new Vector2(i / perColumn, i % perColumn) * step;
            }
            var last = (RectTransform)_buffIcons[_buffIcons.Length - 1].transform.parent;
            _moreBuffs = UiLabels.Copy(_status, last, Vector2.zero, last.sizeDelta, 17f, BuffTextColor, TextAlignmentOptions.Center);
            _buffCounts = System.Array.ConvertAll(_buffIcons, icon => BuildBuffCount((RectTransform)icon.transform.parent));
        }

        // 칸의 오른쪽 아래 모서리에 걸치는 작은 숫자
        private TMP_Text BuildBuffCount(RectTransform slot)
        {
            const float width = 18f, height = 17f;
            Vector2 corner = new Vector2(slot.sizeDelta.x - 7f, 7f - slot.sizeDelta.y) * 0.5f;
            Image plate = UiLabels.Fill(slot, corner, new Vector2(width, height), new Color(0.09f, 0.05f, 0.05f, 0.92f));
            return UiLabels.Copy(_status, plate.transform, Vector2.zero, new Vector2(width, height), 15f, BuffTextColor, TextAlignmentOptions.Center);
        }

        // 두 줄에 다 넣지 못한 버프의 가짓수. 마지막 칸을 '+N'에 내주므로 그 칸의 버프도 센다
        private int HiddenBuffs => _moreBuffs != null && _buffs.Owned.Count > _buffIcons.Length
            ? _buffs.Owned.Count - _buffIcons.Length + 1 : 0;

        private void BindTooltips()
        {
            TMP_FontAsset font = _status.font;
            if (_blessingPlate != null)
                EffectTooltip.BindArea(_blessingPlate, font,
                    () => EffectTooltip.BlessingInfo(_blessingPool, _party.CurrentState));

            for (int i = 0; i < _buffIcons.Length; i++)
            {
                int slot = i;
                EffectTooltip.BindArea((RectTransform)_buffIcons[i].transform.parent, font, () =>
                {
                    if (_buffs == null || slot >= _buffs.Owned.Count) return default;
                    if (HiddenBuffs > 0 && slot == _buffIcons.Length - 1)
                        return (Words.Of("버프 {0}개 더", HiddenBuffs),
                            Words.Of("{0} 키를 누르고 있으면 모두 보입니다.", HudKeyLabel.SpokenName(_input.KeyName("Player/Summary"))));
                    BuffStack buff = _buffs.Owned[slot];
                    return (buff.ShownName, buff.Description);
                });
            }
            for (int i = 0; i < _habitIcons.Length; i++)
            {
                int slot = i;
                EffectTooltip.BindArea((RectTransform)_habitIcons[i].transform.parent, font, () => HabitInfo(slot));
            }

            EffectTooltip.Bind(_statusIcon, font, () =>
            {
                AnimalCardData card = CardOf(_party.CurrentState?.Data);
                return card == null ? default : (Words.Of(card.TraitName), Words.Of(card.TraitLine));
            });
            EffectTooltip.Bind(_skillElement, font, SkillElementInfo);
            EffectTooltip.BindArea((RectTransform)_mainSkill.transform, font, () => SkillInfo(_skills.SelectedSkill));
            for (int i = 0; i < _nextSkills.Length; i++)
            {
                int offset = i + 1;
                EffectTooltip.BindArea((RectTransform)_nextSkills[i].transform, font, () =>
                {
                    int count = _skills.SkillCount;
                    int selected = _skills.SelectedIndex;
                    return selected >= 0 && count > offset ? SkillInfo(_skills.GetSkillAt((selected + offset) % count)) : default;
                });
            }
        }

        // 스킬 속성 칸: 고른 스킬이 포식 스킬이면 지금 동물 속성이 '포식 추가 효과'로 붙으므로 그 설명을, 고유 스킬이면 속성 설명을 보인다.
        private (string, string) SkillElementInfo()
        {
            Element element = _party.CurrentState?.Data.Element ?? Element.None;
            PlayerSkillBehaviour skill = _skills.SelectedSkill;
            return skill != null && _skills.IsConsumedSkill(skill)
                ? EffectTooltip.DevourInfo(element, _palette, _skills.ConsumedPoisonStacks)
                : EffectTooltip.ElementInfo(element, _palette);
        }

        private (string, string) HabitInfo(int slot)
        {
            foreach (PlayerFarewellRecord record in _farewell.Gifts)
            {
                if (record.Method != PlayerAnimalStatus.Returned || record.SlotIndex == _party.CurrentSlotIndex) continue;
                if (slot-- != 0) continue;
                AnimalCardData card = CardById(record.AnimalId);
                return card == null ? default : (Words.Of(card.TraitName), Words.Of(card.TraitLine));
            }
            return default;
        }

        private (string, string) SkillInfo(PlayerSkillBehaviour skill)
        {
            AnimalCardData card = CardOfSkill(skill);
            if (card == null) return default;
            // 지금 쓰면 걸리는 재사용 대기 — 스킬을 쓸 때(PlayerSkillController.TryUseSelectedSkill)와 같은 계산(버프 반영).
            // GetCooldownDuration은 마지막으로 쓴 때 기록한 값이라 한 번도 안 쓴 스킬은 0이 나왔다.
            float cooldown = _stats != null ? _stats.CalculateSkillCooldown(skill.Cooldown) : skill.Cooldown;
            return (Words.Of(card.SkillName),
                $"{Words.Of(card.SkillLine)}\n{Words.Of("포만감 {0:0.#} · 재사용 {1:0.#}초", _skills.GetSatietyCost(skill), cooldown)}");
        }

        private void OnEnable()
        {
            if (_party != null) _party.HpRestored += OnHpRestored;
            if (_blessingPool != null) _blessingPool.Triggered += OnBlessingTriggered;
            if (_party != null) _party.SwapRefused += OnSwapRefused;
            if (_skills != null) _skills.SkillRefused += _mainSkill.Refuse;
            if (_dash != null) _dash.DashRefused += _dashSlot.Refuse;
        }

        private void OnDisable()
        {
            if (_party != null) _party.HpRestored -= OnHpRestored;
            if (_blessingPool != null) _blessingPool.Triggered -= OnBlessingTriggered;
            if (_party != null) _party.SwapRefused -= OnSwapRefused;
            if (_skills != null) _skills.SkillRefused -= _mainSkill.Refuse;
            if (_dash != null) _dash.DashRefused -= _dashSlot.Refuse;
        }

        private void OnHpRestored(int slot, int previousHp)
        {
            if (slot < _slots.Length && _slots[slot] != null)
                _slots[slot].PlayRecovery(_party.GetState(slot), previousHp);
        }

        private void OnSwapRefused(int slot)
        {
            if (slot < _slots.Length && _slots[slot] != null) _slots[slot].Refuse();
        }

        private void OnBlessingTriggered()
        {
            int slot = _party.CurrentSlotIndex;
            if (slot >= 0 && slot < _slots.Length && _slots[slot] != null)
                _slots[slot].PlayBlessing(_party.GetState(slot));
        }

        private void LateUpdate()
        {
            if (!_party.IsReady) return;
            ShowSlots();
            _food.text = Words.Of("음식 {0}/{1}", _pouch.Count, _pouch.Capacity);
            ShowBlessings();
            ShowBuffs();
            AnimalCardData card = CardOf(_party.CurrentState != null ? _party.CurrentState.Data : null);
            _statusIcon.sprite = card != null ? card.TraitIcon : null;
            _statusIcon.enabled = _statusIcon.sprite != null;
            ShowHabits();
            int maxCharges = _dash.MaxCharges;
            string charges = maxCharges > 1 ? $"{_dash.AvailableCharges}/{maxCharges}" : "";
            _dashSlot.Show(_skin.Dash, _dash.RechargeRemaining, false, false,
                cooldownDuration: _dash.RechargeDuration, readyLabel: charges);
            ShowSkills();
        }

        // 칸 너비를 더해 가며 왼쪽부터 놓는다 → 조작 중 칸이 커지면 뒤 칸이 그만큼 밀린다. 축복 판은 마지막 칸 뒤에
        private void ShowSlots()
        {
            float swapWait = _party.SurvivingCount > 1 && !_party.IsGameOver ? _party.ManualCooldownRemaining : 0f;
            float x = _rowCorner.x;
            for (int i = 0; i < _slots.Length; i++)
            {
                PlayerAnimalState state = _party.GetState(i);
                bool current = _party.CurrentSlotIndex == i;
                _slots[i].Show(i, state, CardOf(state != null ? state.Data : null), current, current ? 0f : swapWait);
                bool departed = state != null && (state.Status == PlayerAnimalStatus.Consumed || state.Status == PlayerAnimalStatus.Returned);
                _slots[i].SetTooltipElement(state?.Data.Element ?? Element.None, _palette, state != null && !departed, _skills.ConsumedPoisonStacks);
                _slots[i].Rect.anchoredPosition = new Vector2(x + _slots[i].RefuseShift, _rowCorner.y);
                x += _slots[i].Rect.sizeDelta.x + _slotGap;
            }
            _blessingPlate.anchoredPosition = new Vector2(x, _rowCorner.y);
        }

        // 축복: 최대 개수만큼 점을 가운데 맞춰 놓고, 가진 만큼 켜진 그림
        private void ShowBlessings()
        {
            int max = _blessingPool.Maximum;
            for (int i = 0; i < _blessingDots.Length; i++)
            {
                Image dot = _blessingDots[i];
                dot.gameObject.SetActive(i < max);
                if (i >= max) continue;
                dot.sprite = i < _blessingPool.Count ? _skin.BlessingOn : _skin.BlessingOff;
                Vector2 at = dot.rectTransform.anchoredPosition;
                dot.rectTransform.anchoredPosition = new Vector2((i - (max - 1) * 0.5f) * _blessingDotSpacing, at.y);
            }
        }

        // 얻은 버프의 아이콘을 아래부터 위로(무한 모드는 넷이 차면 오른쪽 줄에 — 자리는 ArrangeBuffSlots가 정한다)
        private void ShowBuffs()
        {
            int owned = _buffs != null ? _buffs.Owned.Count : 0;
            int hidden = owned > 0 ? HiddenBuffs : 0;
            if (_moreBuffs != null)
            {
                _moreBuffs.enabled = hidden > 0;
                if (hidden > 0) _moreBuffs.text = $"+{hidden}";
            }
            for (int i = 0; i < _buffIcons.Length; i++)
            {
                bool on = i < owned;
                _buffIcons[i].transform.parent.gameObject.SetActive(on);
                if (!on) continue;
                bool more = hidden > 0 && i == _buffIcons.Length - 1;
                ShowBuffCount(i, more ? 1 : _buffs.Owned[i].Count);
                if (more)
                {
                    _buffIcons[i].enabled = false;
                    continue;
                }
                Sprite icon = _buffs.Owned[i].Icon;
                _buffIcons[i].sprite = icon;
                _buffIcons[i].enabled = icon != null;
            }
        }

        private void ShowBuffCount(int slot, int count)
        {
            if (slot >= _buffCounts.Length) return;
            _buffCounts[slot].transform.parent.gameObject.SetActive(count > 1);
            if (count > 1) _buffCounts[slot].SetText("{0}", count);
        }

        private AnimalCardData CardOf(PlayerAnimalData animal)
        {
            if (animal == null) return null;
            foreach (AnimalCardData card in _animals)
                if (card != null && card.Animal == animal) return card;
            return null;
        }

        // 큰 스킬 원: 지금 고른 스킬 그림, 교대 직후 제한이면 자물쇠, 포만감이 모자라면 어둡게. 보조 원: 그다음 스킬들(SFR-011 순서)
        private void ShowSkills()
        {
            PlayerSkillBehaviour selected = _skills.SelectedSkill;
            bool lowSatiety = selected != null && (_party.IsGameOver || !_satiety.CanSpend(_skills.GetSatietyCost(selected)));
            Element element = _party.CurrentState != null ? _party.CurrentState.Data.Element : Element.None;
            Sprite ring = _skin.SkillElementRing(element);
            _mainSkill.Show(SkillIcon(selected), selected != null ? _skills.CooldownRemaining : 0f,
                _party.IsSwapPaused || (_bossEffects != null && _bossEffects.BlocksSkill), lowSatiety, ring,
                cooldownDuration: selected != null ? _skills.GetCooldownDuration(selected.SkillId) : 0f);
            ShowElement(element, ring != null);

            int count = _skills.SkillCount;
            int current = _skills.SelectedIndex;
            for (int i = 0; i < _nextSkills.Length; i++)
            {
                bool owned = current >= 0 && count > i + 1;   // 스킬 1·2·3개 → 보조 원 0·1·2개
                _nextSkills[i].gameObject.SetActive(owned);
                if (!owned) continue;
                PlayerSkillBehaviour skill = _skills.GetSkillAt((current + i + 1) % count);
                _nextSkills[i].Show(SkillIcon(skill), _skills.GetCooldownRemaining(skill.SkillId), false, false,
                    cooldownDuration: _skills.GetCooldownDuration(skill.SkillId));
            }
        }

        // 테두리는 스킬 종류와 상관없이 지금 조작 중인 동물의 속성: 속성 색으로 살짝 물들이고, 위에 속성 아이콘 배지
        private void ShowElement(Element element, bool hasRing)
        {
            ElementPalette.Entry entry = _palette != null ? _palette.Find(element) : null;
            _skillRing.color = !hasRing && entry != null ? Color.Lerp(Color.white, entry.Color, _ringTint) : Color.white;
            Sprite icon = _skin.ElementIcon(element);
            _skillElement.sprite = icon;
            _skillElement.transform.parent.gameObject.SetActive(icon != null);
        }

        // 귀향으로 이어받은 습성만 표시한다. 지금 동물이 제가 남긴 것(무한 모드에서 돌아온 동물)이면 고유 습성이므로 뺀다.
        private void ShowHabits()
        {
            int shown = 0;
            foreach (PlayerFarewellRecord record in _farewell.Gifts)
            {
                if (record.Method != PlayerAnimalStatus.Returned || record.SlotIndex == _party.CurrentSlotIndex ||
                    shown >= _habitIcons.Length) continue;
                AnimalCardData card = CardById(record.AnimalId);
                Image icon = _habitIcons[shown++];
                icon.sprite = card != null ? card.TraitIcon : null;
                icon.enabled = icon.sprite != null;
                icon.transform.parent.gameObject.SetActive(true);
            }
            for (int i = shown; i < _habitIcons.Length; i++)
                _habitIcons[i].transform.parent.gameObject.SetActive(false);
        }

        // 스킬 → 둥근 스킬 그림. 스킬 이름표(SkillId)가 동물 이름표로 시작한다(FoxFireLeap → Fox) → 그 동물의 카드 데이터
        private Sprite SkillIcon(PlayerSkillBehaviour skill)
        {
            AnimalCardData card = CardOfSkill(skill);
            return card != null ? card.SkillRound : null;   // ScriptableObject라 ?. 대신 null 비교(팀 규칙)
        }

        internal AnimalCardData CardOfSkill(PlayerSkillBehaviour skill)
        {
            if (skill == null || string.IsNullOrEmpty(skill.SkillId)) return null;
            foreach (AnimalCardData card in _animals)
                if (card != null && card.Animal != null && skill.SkillId.StartsWith(card.Animal.AnimalId, System.StringComparison.Ordinal))
                    return card;
            return null;
        }

        internal AnimalCardData CardById(string animalId)
        {
            foreach (AnimalCardData card in _animals)
                if (card != null && card.Animal != null && card.Animal.AnimalId == animalId) return card;
            return null;
        }

        internal static string SkillName(PlayerSkillBehaviour skill) => skill switch
        {
            FoxLeapSkill => Words.Of("도약"),
            WindGatherSkill => Words.Of("돌풍 모으기"),
            CobraShotSkill => Words.Of("독니 사격"),
            TurtleShieldSkill => Words.Of("자기보호"),
            RhinoChargeSkill => Words.Of("대지 돌진"),
            PlatypusPulseSkill => Words.Of("감지 파동"),
            _ => skill.SkillId
        };

        public static string ElementName(Element element) => Words.Of(element switch
        {
            Element.Fire => "불", Element.Water => "물", Element.Earth => "땅",
            Element.Wind => "바람", Element.Electric => "전기", Element.Poison => "독", _ => "무속성"
        });
    }
}
