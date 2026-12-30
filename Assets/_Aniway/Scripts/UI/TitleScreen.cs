using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>타이틀 화면(SFR-033): 게임 시작 · 설정 · 업적 · 종료. 게임 시작을 누르면 같은 판에서 모드를 고른다(TitleModeMenu).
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
        private TitleModeMenu _modes;
        private bool _guideWasOpen;

        void Awake()
        {
            _startButton.onClick.AddListener(OpenModes);
            _settingsButton.onClick.AddListener(OpenSettings);
            _quitButton.onClick.AddListener(Quit);
            if (_achievementsButton != null) _achievementsButton.onClick.AddListener(AchievementUi.Open);
            _guide = FieldGuideWindow.Install((RectTransform)transform, Vector2.one, new Vector2(-51f, -48f), 54f);
            _modes = new TitleModeMenu(new[] { _startButton, _settingsButton, _achievementsButton, _quitButton }, StartGame, CloseModes);
        }

        void OnEnable()
        {
            RunSetup.Clear();
            _modes.Show(false);
        }

        void OnDisable() => _guide?.Close();

        void Update()
        {
            // 도감도 ESC로 닫힌다. 도감을 닫은 바로 그 프레임에 모드 고르기까지 함께 닫지 않도록 앞 프레임도 본다
            bool guideOpen = _guide != null && _guide.IsOpen, guideJustOpen = guideOpen || _guideWasOpen;
            _guideWasOpen = guideOpen;
            if (guideJustOpen || !_modes.IsOpen) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) CloseModes();
        }

        void OpenModes()
        {
            if (!SceneFader.IsBusy) _modes.Show(true);
        }

        void CloseModes()
        {
            if (SceneFader.IsBusy) return;
            _modes.Show(false);
            UiSounds.Back();
        }

        void StartGame(RunMode mode)
        {
            if (SceneFader.IsBusy) return;
            RunSetup.SetMode(mode);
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
