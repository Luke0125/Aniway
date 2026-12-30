using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>되돌릴 수 없는 일(다시하기 · 타이틀로) 앞에서 한 번 더 묻는 창. 일시정지 창을 복사해 같은 판과 버튼을 쓴다.
    /// '취소'가 방금 누른 '다시하기' 자리에, 확인은 그보다 위에 온다 → 실수로 두 번 눌러도 진행이 사라지지 않는다.</summary>
    internal sealed class ConfirmWindow
    {
        private const float MessageY = 88f, ConfirmY = 4f, CancelY = -62f;
        private const float MessageSize = 24f;
        private static readonly Color MessageColor = new Color(0.93f, 0.89f, 0.82f);

        private readonly GameObject _window;
        private readonly TMP_Text _title, _message, _confirmLabel;
        private Action _confirmed;

        public bool IsOpen => _window.activeSelf;

        /// <summary>source는 복사할 창(꺼진 상태), confirm·cancel은 그 창에서 확인·취소로 바꿔 쓸 버튼이다. 나머지 버튼은 지운다.</summary>
        public ConfirmWindow(GameObject source, Button confirm, Button cancel, Action cancelled)
        {
            Transform original = confirm.transform.parent;
            _window = Object.Instantiate(source, source.transform.parent);
            _window.name = "ConfirmWindow";
            _window.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
            Transform panel = _window.transform.GetChild(original.GetSiblingIndex());

            foreach (Transform child in panel)
            {
                if (child.TryGetComponent(out Button button))
                {
                    int index = child.GetSiblingIndex();
                    if (index == confirm.transform.GetSiblingIndex()) _confirmLabel = Place(button, ConfirmY, () => _confirmed());
                    else if (index == cancel.transform.GetSiblingIndex()) ScreenWords.Write(Place(button, CancelY, () => cancelled()), "취소");
                    else Object.Destroy(child.gameObject);
                }
                else if (child.TryGetComponent(out TMP_Text title)) _title = title;
            }

            _message = Object.Instantiate(_title, panel);
            _message.name = "Message";
            _message.fontSize = MessageSize;
            _message.color = MessageColor;
            _message.fontSharedMaterial = _message.font.material;
            _message.rectTransform.anchoredPosition = new Vector2(0f, MessageY);
            _message.rectTransform.sizeDelta = new Vector2(440f, 80f);
        }

        public void Open(string title, string message, string confirm, Action confirmed)
        {
            _title.text = title;
            _message.text = message;
            _confirmLabel.text = confirm;
            _confirmed = confirmed;
            _window.SetActive(true);
            UiSounds.Open();
        }

        public void Close() => _window.SetActive(false);

        private static TMP_Text Place(Button button, float y, UnityEngine.Events.UnityAction clicked)
        {
            ((RectTransform)button.transform).anchoredPosition = new Vector2(0f, y);
            button.onClick.AddListener(clicked);
            return button.GetComponentInChildren<TMP_Text>(true);
        }
    }
}
