using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>보스를 처리하면(무한 모드에서는 전투 방을 비워도) 여는 버프 선택 창. 서로 다른 버프 2개를 보여 주고, 카드를 고른 뒤 '선택하기'를 누르면 그 버프 하나만 얻는다.
    /// 후보와 제목은 PlayerBuffs가 정해 준다. 카드의 추천 동물은 버프 데이터에서 읽되 지금 파티에서 살아 있는 동물만 보인다.
    /// 여는 동안 게임 시간을 멈추고(포만감 소모 포함) 이동·공격 입력을 잠근다. 작별 창과 같은 방식이다.
    /// 닫을 때는 시간을 먼저 되돌린 뒤 알린다 → 바로 이어서 여는 작별 창이 멈춘 시간을 '이전 값'으로 기억하지 않게.</summary>
    public sealed class BuffSelectPanel : MonoBehaviour
    {
        [Tooltip("켜고 끄는 화면(어두운 바탕 + 카드). 이 오브젝트의 자식")]
        [SerializeField] private GameObject _window;
        [SerializeField] private BuffCard[] _cards;
        [SerializeField] private Button _confirm;
        [SerializeField] private TMP_Text _title, _subtitle;
        [Tooltip("동물 → 카드용 그림(동물 선택 카드 데이터의 Portrait)")]
        [SerializeField] private AnimalCardData[] _animalCards = new AnimalCardData[0];

        private readonly List<BuffData> _offer = new List<BuffData>();
        private PlayerBuffs _buffs;
        private PlayerInputReader _input;
        private PlayerPartyController _party;
        private Action _chosen;
        private float _previousTimeScale = 1f;
        private int _selected = -1;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                _cards[i].Button.onClick.AddListener(() => Select(index));
            }
            _confirm.onClick.AddListener(Confirm);
            _window.SetActive(false);
        }

        /// <summary>창을 연다(PlayerBuffs가 부른다). 보여 줄 후보가 없으면 false → 버프 없이 넘어간다.</summary>
        public bool Open(PlayerBuffs buffs, IReadOnlyList<BuffData> offer, string title, Action chosen)
        {
            if (IsOpen || buffs == null || offer.Count == 0) return false;
            _offer.Clear();
            _offer.AddRange(offer);

            _buffs = buffs;
            _input = buffs.GetComponent<PlayerInputReader>();
            _party = buffs.GetComponent<PlayerPartyController>();
            _title.text = title;
            _subtitle.text = _offer.Count > 1
                ? Words.Of("{0}개의 버프 중 1개를 선택하세요.", _offer.Count)
                : Words.Of("남은 버프가 하나입니다. 카드를 눌러 선택하세요.");
            _chosen = chosen;
            _selected = -1;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (_input != null) _input.SetGameplayBlocked(this, true);
            IsOpen = true;
            _window.SetActive(true);
            Refresh();
            UiSounds.Open();
            return true;
        }

        private void Select(int index)
        {
            if (!IsOpen || index >= _offer.Count) return;
            _selected = index;
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                bool shown = i < _offer.Count;
                _cards[i].gameObject.SetActive(shown);
                if (shown) _cards[i].Show(_offer[i], _buffs.CountOf(_offer[i]), i == _selected, LivingRecommended(_offer[i]));
            }
            _confirm.interactable = _selected >= 0;
        }

        // 버프의 추천 동물 중 지금 파티(3칸)에 있고 살아 있는(쓰러지지·떠나지 않은) 동물의 그림만 고른다
        private List<Sprite> LivingRecommended(BuffData buff)
        {
            var portraits = new List<Sprite>();
            foreach (PlayerAnimalData animal in buff.Recommended)
            {
                Sprite portrait = PortraitOf(animal);
                if (portrait != null && IsAlive(animal)) portraits.Add(portrait);
            }
            return portraits;
        }

        private bool IsAlive(PlayerAnimalData animal)
        {
            if (_party == null || animal == null) return false;
            for (int slot = 0; slot < 3; slot++)
            {
                PlayerAnimalState state = _party.GetState(slot);
                if (state != null && state.Data == animal && state.IsPlayable) return true;
            }
            return false;
        }

        private Sprite PortraitOf(PlayerAnimalData animal)
        {
            foreach (AnimalCardData card in _animalCards)
                if (card != null && card.Animal == animal) return card.Portrait;
            return null;
        }

        // 먼저 닫아서, 같은 창에서 '선택'을 여러 번 눌러도 버프는 한 번만 준다
        private void Confirm()
        {
            if (!IsOpen || _selected < 0) return;
            BuffData buff = _offer[_selected];
            Action chosen = _chosen;
            Close();
            UiSounds.Confirm();
            _buffs.Add(buff);
            chosen?.Invoke();
        }

        private void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _chosen = null;
            _window.SetActive(false);
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
            if (_input != null) _input.SetGameplayBlocked(this, false);
        }

        // 씬이 바뀌거나 창이 꺼지면 멈춤·입력 잠금을 풀어 둔다(버프는 주지 않는다)
        private void OnDisable() => Close();
    }
}
