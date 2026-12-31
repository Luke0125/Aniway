using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>타이틀 화면(SFR-033): 게임 시작 · 설정 · 업적 · 종료. 게임 시작을 누르면 같은 판에서 하던 판을 잇거나 새 판의 모드와 난이도를 고른다(TitleStartMenu).
    /// 타이틀에 들어오면 지난 판의 선택(RunSetup)을 지운다.</summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] Button _startButton;
        [SerializeField] Button _settingsButton;
        [SerializeField] Button _quitButton;
        [SerializeField] Button _achievementsButton;
        [SerializeField] GameObject _selectScreen;
        [SerializeField] SettingsWindow _settingsWindow;
        private FieldGuideWindow _guide;
        private TitleStartMenu _start;
        private AnimalSelectScreen _select;
        private RunSnapshot _saved;   // 하던 판. 없으면 null
        private bool _guideWasOpen;

        void Awake()
        {
            _startButton.onClick.AddListener(OpenStart);
            _settingsButton.onClick.AddListener(OpenSettings);
            _quitButton.onClick.AddListener(Quit);
            if (_achievementsButton != null) _achievementsButton.onClick.AddListener(AchievementUi.Open);
            _guide = FieldGuideWindow.Install((RectTransform)transform, Vector2.one, new Vector2(-51f, -48f), 54f);
            _select = _selectScreen.GetComponent<AnimalSelectScreen>();
            _start = new TitleStartMenu(new[] { _startButton, _settingsButton, _achievementsButton, _quitButton }, _settingsWindow.Arrows,
                ContinueRun, StartGame, Back);
        }

        void OnEnable()
        {
            RunSetup.Clear();
            _start.Close();
        }

        void OnDisable() => _guide?.Close();

        void Update()
        {
            // 도감도 ESC로 닫힌다. 도감을 닫은 바로 그 프레임에 이 판까지 뒤로 가지 않도록 앞 프레임도 본다
            bool guideOpen = _guide != null && _guide.IsOpen, guideJustOpen = guideOpen || _guideWasOpen;
            _guideWasOpen = guideOpen;
            if (guideJustOpen || !_start.IsOpen) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back();
        }

        void OpenStart()
        {
            if (SceneFader.IsBusy) return;
            _saved = RunSave.Read();
            if (_saved != null && !_select.Knows(_saved)) _saved = null;
            _start.Open(_saved);
        }

        void Back()
        {
            if (SceneFader.IsBusy) return;
            _start.Back();
            UiSounds.Back();
        }

        void ContinueRun()
        {
            if (!SceneFader.IsBusy) _select.Continue(_saved);
        }

        void StartGame(RunMode mode, int level)
        {
            if (SceneFader.IsBusy) return;
            RunSetup.SetMode(mode, level);
            if (mode == RunMode.Story) StoryLevel.Chosen = level;
            SceneFader.Switch(() =>
            {
                _selectScreen.SetActive(true);
                gameObject.SetActive(false);
                // 영상이 옅어질 때 바로 동물 선택 화면이 보이도록 먼저 화면을 바꿉니다.
                CutscenePlayer.PlayOpeningOnce(null);
            });
        }

        void OpenSettings()
        {
            if (!SceneFader.IsBusy) _settingsWindow.Open();
        }

        // 빌드에서는 게임을 끄고, 에디터에서는 플레이를 멈춘다
        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
