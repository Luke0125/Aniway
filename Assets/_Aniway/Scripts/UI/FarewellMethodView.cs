using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>포식·귀향 카드의 선택 테두리와 동물별 아이콘을 갱신합니다. 이미 이어받은 것이면 어둡게 하고 그렇다고 적습니다.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FarewellMethodView : MonoBehaviour
    {
        [SerializeField] private bool _isConsume = true;
        [SerializeField] private GameObject _selectedLook;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _iconName;

        private AnimalCardData _card;
        private TMP_Text _subtitle;   // 카드 이름 밑의 한 줄(고유 스킬 획득 · 습성 전원 계승)

        private void Awake()
        {
            Transform subtitle = transform.Find("SubtitlePlate/Subtitle");
            if (subtitle != null) _subtitle = subtitle.GetComponent<TMP_Text>();
            EffectTooltip.Bind(_icon, _iconName.font, () => _card == null ? default
                : _isConsume ? (Words.Of(_card.SkillName), Words.Of(_card.SkillLine)) : (Words.Of(_card.TraitName), Words.Of(_card.TraitLine)));
        }

        public void Show(AnimalCardData card, bool selected, bool received = false)
        {
            _card = card;
            bool showSelection = selected && card != null;
            GetComponent<CanvasGroup>().alpha = showSelection ? 1f : received ? 0.4f : 0.72f;
            if (_subtitle != null) _subtitle.text = Words.Of(received ? "이미 이어받음" : _isConsume ? "고유 스킬 획득" : "습성 전원 계승");
            _selectedLook.SetActive(showSelection);
            Sprite icon = card == null ? null : _isConsume ? card.SkillIcon : card.TraitIcon;
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _iconName.text = card == null ? "" : Words.Of(_isConsume ? card.SkillName : card.TraitName);
        }
    }
}
