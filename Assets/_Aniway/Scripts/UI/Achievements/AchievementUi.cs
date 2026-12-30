using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AniWay
{
    // PauseMenu가 ESC를 먼저 읽도록 해 업적창을 닫을 때 일시정지가 함께 풀리지 않게 합니다.
    [DefaultExecutionOrder(50)]
    public sealed class AchievementUi : MonoBehaviour
    {
        public const string ResourceName = "AchievementsUI";
        [SerializeField] GameObject _window, _toast, _progress;
        [SerializeField] Button _close, _confirm;
        [SerializeField] ScrollRect _scroll;
        [SerializeField] AchievementRow _row;
        [SerializeField] Image _detailIcon, _statusBadge, _progressFill, _toastIcon;
        [SerializeField] Sprite _lockedBadge, _completedBadge;
        [SerializeField] TMP_Text _detailTitle, _detailCondition, _detailStatus, _progressText, _toastName;

        static AchievementUi _instance;
        static AchievementRun _run;
        readonly Queue<AchievementCatalog.Entry> _queued = new();
        readonly List<AchievementRow> _rows = new();
        GameObject _previousSelection;
        GameLanguage _language;   // 이 창의 글을 어느 언어로 만들었는가
        float _toastRemaining;
        int _selected;
        internal static bool IsOpen => _instance != null && _instance._window.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _instance = null; _run = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            var prefab = Resources.Load<AchievementUi>(ResourceName);
            if (prefab == null) return;
            _instance = Instantiate(prefab);
            _instance._language = Words.Language;
            ScreenWords.Apply(_instance.gameObject);
            DontDestroyOnLoad(_instance.gameObject);
        }

        internal static void Track(AchievementRun run) => _run = run;

        internal static void Open()
        {
            if (SceneFader.IsBusy || IsOpen) return;
            Install();
            if (_instance != null) _instance.ShowWindow();
        }

        void Awake()
        {
            _window.SetActive(false);
            _toast.SetActive(false);
            _close.onClick.AddListener(Close);
            _confirm.onClick.AddListener(Close);
        }

        void OnEnable()
        {
            AchievementProgress.Unlocked += OnUnlocked;
            AchievementProgress.Cleared += OnCleared;
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        void OnDisable()
        {
            AchievementProgress.Unlocked -= OnUnlocked;
            AchievementProgress.Cleared -= OnCleared;
            SceneManager.activeSceneChanged -= OnSceneChanged;
        }

        void ShowWindow()
        {
            var catalog = AchievementProgress.Catalog;
            if (catalog == null || catalog.Entries.Length == 0) return;
            _previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (_rows.Count == 0)
            {
                for (int i = 0; i < catalog.Entries.Length; i++)
                {
                    int index = i;
                    var row = Instantiate(_row, _scroll.content);
                    row.Bind(catalog.Entries[i], () => Select(index));
                    row.gameObject.SetActive(true);
                    _rows.Add(row);
                }
            }
            _window.SetActive(true);
            UiSounds.Open();
            Select(0);
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 1f;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_rows[0].Selection);
        }

        void Select(int index)
        {
            _selected = index;
            var entries = AchievementProgress.Catalog.Entries;
            var entry = entries[index];
            for (int i = 0; i < _rows.Count; i++) _rows[i].SetState(entries[i], i == index);

            bool complete = AchievementProgress.IsUnlocked(entry);
            _detailIcon.sprite = complete ? entry.ColorIcon : entry.LockedIcon;
            _detailTitle.text = Words.Of(entry.Title);
            _detailCondition.text = Words.Of(entry.Condition);
            _detailStatus.text = Words.Of(complete ? "달성 완료" : entry.Goal == 0 ? "조건 확정 대기" : "미달성");
            _statusBadge.sprite = complete ? _completedBadge : _lockedBadge;
            _progress.SetActive(entry.Goal > 1);
            if (entry.Goal <= 1) return;
            int score = Mathf.Min(entry.Goal, AchievementProgress.Get(entry.Id));
            string prefix = Words.Of(entry.Id == AchievementId.PurificationDay ? "한 판 최고 기록" : "진행도");
            _progressText.text = $"{prefix}  {score} / {entry.Goal}";
            _progressFill.fillAmount = score / (float)entry.Goal;
        }

        void Close()
        {
            if (!_window.activeSelf) return;
            _window.SetActive(false);
            UiSounds.Back();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_previousSelection != null && _previousSelection.activeInHierarchy
                    ? _previousSelection : null);
            _previousSelection = null;
        }

        void OnSceneChanged(Scene before, Scene after)
        {
            Close();
            if (_language == Words.Language) return;

            // 언어를 바꾸고 처음 여는 씬: 이 창은 씬이 바뀌어도 남으므로 새 언어로 다시 만들고, 아직 못 보여 준 알림을 넘긴다
            _instance = null;
            Install();
            if (_instance != null)
                foreach (var entry in _queued) _instance._queued.Enqueue(entry);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void OnUnlocked(AchievementCatalog.Entry entry)
        {
            _queued.Enqueue(entry);
            if (IsOpen) Select(_selected);
            ShowNextToast();
        }

        void OnCleared()
        {
            _queued.Clear();
            _toastRemaining = 0f;
            _toast.SetActive(false);
            if (IsOpen) Select(_selected);
        }

        void Update()
        {
            if (_window.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
            if (_toastRemaining > 0f)
            {
                _toastRemaining -= Time.unscaledDeltaTime;
                if (_toastRemaining <= 0f) _toast.SetActive(false);
            }
            ShowNextToast();
        }

        void ShowNextToast()
        {
            if (_queued.Count == 0 || _toastRemaining > 0f || IsOpen || SceneFader.IsBusy || CutscenePlayer.IsPlaying ||
                (_run != null && !_run.CanShowToast)) return;
            var entry = _queued.Dequeue();
            _toastIcon.sprite = entry.ColorIcon;
            _toastName.text = Words.Of(entry.Title);
            _toastRemaining = 2.5f;
            _toast.SetActive(true);
            UiSounds.Achievement();
        }
    }
}
