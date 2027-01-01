using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    public sealed class StageFarewellPanel : MonoBehaviour
    {
        private const float StayOffset = -420f;   // '함께 계속 가기'는 최종 확인의 왼쪽에 둔다
        private static readonly Color StayTint = new Color(0.82f, 0.8f, 0.88f);         // 최종 확인보다 조금만 어둡게
        private static readonly Color TitleColor = new Color(0.976f, 0.933f, 0.847f);   // 제목 그림의 글자와 같은 색
        private const float TitleSize = 37f;

        [SerializeField] private PlayerPartyController _party;
        [SerializeField] private PlayerFarewellController _farewell;
        [SerializeField] private GameObject _panel;
        [SerializeField] private AnimalCardData[] _animals;
        [SerializeField] private StageHudPartySlot[] _cards;
        [Tooltip("새 디자인 동물 칸. 연결돼 있으면 _cards 대신 이것을 쓴다")]
        [SerializeField] private FarewellSlotView[] _slotViews = new FarewellSlotView[0];
        [SerializeField] private Button[] _animalButtons;
        [SerializeField] private Button _consume, _homecoming, _confirm;
        [SerializeField] private TMP_Text _skillPreview, _traitPreview, _message;

        [SerializeField] private Sprite _swampPreview, _desertPreview;
        [SerializeField] private Image _nextRegionCard;
        [SerializeField] private TMP_Text _nextRegionBoss, _nextRegionTerrain;

        private int _slot = -1;
        private PlayerAnimalStatus? _method;
        private Button _stay;   // 무한 모드의 둘째 바퀴부터 쓴다. 처음 필요할 때 만든다

        private void Awake()
        {
            for (int i = 0; i < _animalButtons.Length; i++)
            {
                int index = i;
                _animalButtons[i].onClick.AddListener(() => SelectAnimal(index));
            }

            _consume.onClick.AddListener(() => SelectMethod(PlayerAnimalStatus.Consumed));
            _homecoming.onClick.AddListener(() => SelectMethod(PlayerAnimalStatus.Returned));
            _confirm.onClick.AddListener(Confirm);

            Transform blessingIcon = _homecoming.transform.Find("Blessing");
            if (blessingIcon != null && blessingIcon.TryGetComponent(out Image icon))
            {
                PlayerBlessings blessings = _farewell.GetComponent<PlayerBlessings>();
                EffectTooltip.Bind(icon, _message.font,
                    () => EffectTooltip.BlessingInfo(blessings, _party.CurrentState));
            }
        }

        private void OnEnable()
        {
            _farewell.Changed += RefreshVisibility;
            RefreshVisibility();
        }

        private void OnDisable() => _farewell.Changed -= RefreshVisibility;

        private void RefreshVisibility()
        {
            if (_panel.activeSelf == _farewell.IsSelecting) return;

            _slot = -1;
            _method = null;
            _panel.SetActive(_farewell.IsSelecting);
            if (!_farewell.IsSelecting) return;
            UiSounds.Open();

            for (int i = 0; i < _animalButtons.Length; i++)
            {
                if (!_party.IsPlayable(i) || (_farewell.HasReceived(i, PlayerAnimalStatus.Consumed) &&
                    _farewell.HasReceived(i, PlayerAnimalStatus.Returned))) continue;   // 이어받을 것이 남은 동물부터 보인다
                _slot = i;
                break;
            }

            if (_farewell.CanStayTogether && _stay == null) BuildStayChoice();
            ShowNextRegion();
            Refresh();
        }

        // 떠나보내지 않아도 될 때: 제목 그림의 '한 마리와 작별해야 한다'를 다른 글로 바꾸고, 최종 확인을 복사해 왼쪽에 하나 더 둔다
        private void BuildStayChoice()
        {
            _stay = Instantiate(_confirm, _confirm.transform.parent);
            _stay.name = "StayTogether";
            ((RectTransform)_stay.transform).anchoredPosition += new Vector2(StayOffset, 0f);
            _stay.interactable = true;
            _stay.image.color = StayTint;
            _stay.onClick.AddListener(() => _farewell.TryStayTogether());
            ScreenWords.Write(_stay.GetComponentInChildren<TMP_Text>(true), "함께 계속 가기");

            if (_panel.transform.Find("Title") is not RectTransform title) return;
            title.gameObject.SetActive(false);
            ScreenWords.Write(UiLabels.Copy(_message, title.parent, title.anchoredPosition, new Vector2(title.sizeDelta.x, TitleSize * 1.5f),
                TitleSize, TitleColor, TextAlignmentOptions.Center), "작별 - 이번에는 함께 갈 수도 있다");
        }

        private void ShowNextRegion()
        {
            if (_nextRegionCard == null || _nextRegionBoss == null || _nextRegionTerrain == null) return;

            StageMap map = StageRoute.Of(_farewell.SelectionStage + 1);   // 작별은 다음 스테이지가 있을 때만 한다
            _nextRegionCard.sprite = map switch
            {
                StageMap.Swamp => _swampPreview,
                StageMap.Desert => _desertPreview,
                _ => Resources.Load<Sprite>(StageMaps.CardName(map)),
            };
            _nextRegionCard.gameObject.SetActive(_nextRegionCard.sprite != null);
            _nextRegionBoss.text = StageMaps.BossOf(map);
            _nextRegionTerrain.text = Words.Of("다음 지형 · {0}", StageMaps.NameOf(map));
        }

        private void SelectAnimal(int slot)
        {
            if (!_farewell.IsSelecting || !_party.IsPlayable(slot)) return;
            _slot = slot;
            if (_method.HasValue && _farewell.HasReceived(slot, _method.Value)) _method = null;
            Refresh();
        }

        private void SelectMethod(PlayerAnimalStatus method)
        {
            if (!_farewell.IsSelecting || _slot < 0) return;
            _method = method;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < _animalButtons.Length; i++)
            {
                PlayerAnimalState state = _party.GetState(i);
                if (i < _slotViews.Length) _slotViews[i].Show(i, state, CardOf(state != null ? state.Data : null), i == _slot);
                else _cards[i].Show(i, state, i == _slot, Words.Of("선택"));
                _animalButtons[i].interactable = _party.IsPlayable(i);
            }

            bool hasAnimal = _slot >= 0 && _party.IsPlayable(_slot);
            PlayerAnimalData animal = hasAnimal ? _party.GetState(_slot).Data : null;
            AnimalCardData card = CardOf(animal);

            if (_skillPreview != null)
                _skillPreview.text = card != null ? $"{Words.Of(card.SkillName)}\n{Words.Of(card.SkillLine)}"
                    : hasAnimal ? StageHudParty.SkillName(_party.GetSlot(_slot).Skill) : Words.Of("동물을 선택하세요");
            if (_traitPreview != null)
                _traitPreview.text = card != null ? $"{Words.Of(card.TraitName)}\n{Words.Of(card.TraitLine)}"
                    : Words.Of(hasAnimal ? "선택한 동물의 고유 습성" : "동물을 선택하세요");
            ShowMethod(_consume, PlayerAnimalStatus.Consumed, hasAnimal, card);
            ShowMethod(_homecoming, PlayerAnimalStatus.Returned, hasAnimal, card);
            _confirm.interactable = hasAnimal && _method.HasValue;
            ShowMessage(!_confirm.interactable ? "" : Words.Of(RunSetup.IsEndless
                ? "떠난 동물은 다음 바퀴에 돌아옵니다"
                : "떠난 동물은 이번 여정에 돌아오지 않습니다"));
        }

        // 최종 확인 위의 한 줄. 글 길이에 맞춰 앞의 아이콘과 한 덩어리로 가운데에 놓는다. 빈 글이면 끈다
        private void ShowMessage(string line)
        {
            const float gap = 12f;
            Transform row = _message.transform.parent;
            row.gameObject.SetActive(line.Length > 0);
            _message.text = line;
            if (line.Length == 0) return;
            Image icon = row.GetComponentInChildren<Image>(true);
            float mark = icon != null ? icon.rectTransform.sizeDelta.x + gap : 0f;
            float width = _message.GetPreferredValues(line).x + 4f;
            RectTransform text = _message.rectTransform;
            text.sizeDelta = new Vector2(width, text.sizeDelta.y);
            text.anchoredPosition = new Vector2(mark * .5f, text.anchoredPosition.y);
            if (icon != null) icon.rectTransform.anchoredPosition =
                new Vector2((mark - gap - width - mark) * .5f, icon.rectTransform.anchoredPosition.y);
        }

        private void ShowMethod(Button button, PlayerAnimalStatus method, bool hasAnimal, AnimalCardData card)
        {
            bool received = hasAnimal && _farewell.HasReceived(_slot, method);   // 지난 바퀴에 이미 이어받은 것(무한 모드)
            button.interactable = hasAnimal && !received;
            // 디자인 카드가 아이콘과 선택 테두리를 표시합니다.
            if (button.TryGetComponent(out FarewellMethodView view)) view.Show(hasAnimal ? card : null, _method == method, received);
            else button.image.color = _method == method ? new Color(.13f, .31f, .37f) : new Color(.10f, .14f, .18f);
        }

        private AnimalCardData CardOf(PlayerAnimalData animal)
        {
            if (animal == null) return null;
            foreach (AnimalCardData entry in _animals)
                if (entry != null && entry.Animal == animal) return entry;
            return null;
        }

        private void Confirm()
        {
            if (!_farewell.IsSelecting || !_confirm.interactable) return;
            // 미리보기에서는 파티를 바꾸지 않고, 최종 확인에서만 기존 작별 처리를 호출합니다.
            bool confirmed = _method == PlayerAnimalStatus.Consumed
                ? _farewell.TryConfirmConsumption(_slot)
                : _farewell.TryConfirmHomecoming(_slot);
            if (!confirmed)
                ShowMessage(Words.Of("작별을 완료할 수 없습니다. 동물과 방식을 다시 확인하세요."));
        }
    }
}
