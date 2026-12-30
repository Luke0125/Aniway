using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>게임 안 ESC 일시정지 창(게임 메뉴): 계속하기 · 설정 · 다시하기 · 타이틀로. 열려 있을 때 ESC를 한 번 더 눌러도 계속한다.
    /// 여는 동안 게임 시간을 멈추고(적·재사용 대기·포만감 포함) 이동·공격 입력을 잠근다. 버프·작별 창과 같은 방식이다.
    /// 다른 창(버프·작별)이 떠 있거나, 게임 오버이거나, 화면 전환 중이면 ESC를 무시한다.
    /// 다시하기·타이틀로는 확인 창(ConfirmWindow)에서 하던 판이 어떻게 되는지 알리고 한 번 더 묻는다. 그때의 ESC는 '취소'다.
    /// 타이틀로 나갈 때는 판을 저장하고 나간다. 싸우는 중이면 저장하지 않으므로, 앞서 저장한 대로 이 방에 들어오기 전부터 이어진다.
    /// 게임 창을 떠났다 돌아오면(다른 프로그램으로 넘어감) 이 창이 열려 있다 → 돌아오자마자 맞지 않는다.
    /// 설정 창이 떠 있을 때의 ESC는 설정 창이 '취소'로 쓴다 → 이 창이 먼저 실행되게 해서(DefaultExecutionOrder) 같은 ESC로 일시정지까지 풀리지 않게 한다.
    /// PlayerBase의 PauseMenuHost가 씬이 시작될 때 만들고 Connect로 플레이어를 넘긴다.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private MenuData _data;
        [Tooltip("켜고 끄는 화면(어두운 바탕 + 판 + 버튼)")]
        [SerializeField] private GameObject _window;
        [SerializeField] private Button _resume, _settings, _restart, _title, _achievements;
        [SerializeField] private SettingsWindow _settingsWindow;
        [Tooltip("일시정지 키(메뉴 입력의 Pause = ESC)")]
        [SerializeField] private InputActionReference _pauseAction;

        private PlayerInputReader _input;
        private PlayerPartyController _party;
        private PlayerBuffs _buffs;
        private PlayerFarewellController _farewell;
        private StageLabFlow _flow;   // 시험 씬에는 없다
        private FieldGuideWindow _guide;
        private ConfirmWindow _confirm;
        private float _previousTimeScale = 1f;
        private bool _leftGame;   // 게임 창을 떠났고, 아직 일시정지 창을 열지 않았다

        public bool IsOpen { get; private set; }

        /// <summary>플레이어 몸체(PlayerBase)의 부품을 읽어 둔다. 상태는 읽기만 하고, 입력 잠금만 공개된 함수로 건다.</summary>
        public void Connect(GameObject player)
        {
            _input = player.GetComponent<PlayerInputReader>();
            _party = player.GetComponent<PlayerPartyController>();
            _buffs = player.GetComponent<PlayerBuffs>();
            _farewell = player.GetComponent<PlayerFarewellController>();
            _flow = FindFirstObjectByType<StageLabFlow>();
            var panel = (RectTransform)_resume.transform.parent;
            _guide = FieldGuideWindow.Install(panel, Vector2.one, new Vector2(-107f, -118f), 48f, player);
        }

        private void Awake()
        {
            _resume.onClick.AddListener(Close);
            if (_achievements != null) _achievements.onClick.AddListener(AchievementUi.Open);
            _settings.onClick.AddListener(() => _settingsWindow.Open());
            _window.SetActive(false);
            _confirm = new ConfirmWindow(_window, _restart, _title, BackToMenu);
            // 다시하기 = 같은 파티(처음 고른 3마리)로 첫 스테이지부터
            _restart.onClick.AddListener(() => Ask(Words.Of("다시 시작할까요?"),
                Words.Of("지금까지의 진행은 사라지고\n1스테이지부터 시작합니다"), Words.Of("다시 시작"), _data.FirstScene));
            _title.onClick.AddListener(() => Ask(Words.Of("타이틀로 나갈까요?"), LeavingMessage(), Words.Of("나가기"), _data.TitleScene));
        }

        private void OnEnable()
        {
            if (_pauseAction != null && _pauseAction.action != null) _pauseAction.action.Enable();
        }

        // 씬이 바뀌어 창이 사라질 때도 멈춤·입력 잠금을 풀어 둔다
        private void OnDisable()
        {
            if (_pauseAction != null && _pauseAction.action != null) _pauseAction.action.Disable();
            Close();
        }

        // 게임은 창을 떠나면 저절로 멈추지만, 돌아오면 바로 이어진다 → 떠난 것을 기억했다가 Update에서 창을 연다.
        // 에디터에서는 Inspector를 누를 때마다 열리게 되므로 하지 않는다
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !Application.isEditor) _leftGame = true;
        }

        private void Update()
        {
            if (SceneFader.IsBusy) return;
            if (_leftGame)
            {
                _leftGame = false;
                if (!IsOpen && CanOpen()) Open();
            }
            bool pausePressed = _pauseAction != null && _pauseAction.action?.WasPressedThisFrame() == true;
            bool guideOpen = _guide != null && _guide.IsOpen;
            bool helpPressed = _input != null && _input.HelpShortcutTriggered(allowPrimaryClick: !IsOpen && !guideOpen);
            if (guideOpen)
            {
                if (pausePressed || helpPressed) _guide.Close();
                return;
            }

            if (helpPressed && _guide != null)
            {
                if (IsOpen)
                {
                    if (!SubmenuIsOpen) _guide.Open();
                }
                else if (CanOpen() && (_input == null || !_input.GameplayBlocked)) _guide.Open(pauseGameplay: true);
                return;
            }

            if (!pausePressed) return;
            if (!IsOpen)
            {
                if (CanOpen()) Open();
            }
            else if (_confirm.IsOpen) BackToMenu();
            else if (!SubmenuIsOpen) Close();
        }

        private bool SubmenuIsOpen => _settingsWindow.gameObject.activeSelf || AchievementUi.IsOpen || _confirm.IsOpen;

        // 다른 창이 시간을 멈춰 두었거나(버프·작별), 게임 오버이거나, 화면 전환 중이면 열지 않는다
        private bool CanOpen() =>
            !SceneFader.IsBusy && Time.timeScale > 0f
            && (_party == null || !_party.IsGameOver)
            && (_buffs == null || !_buffs.IsChoosing)
            && (_farewell == null || !_farewell.IsSelecting);

        private void Open()
        {
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (_input != null) _input.SetGameplayBlocked(this, true);
            IsOpen = true;
            _window.SetActive(true);
            UiSounds.Open();
        }

        private void Close()
        {
            if (_guide != null) _guide.Close();
            if (!IsOpen) return;
            IsOpen = false;
            if (isActiveAndEnabled) UiSounds.Back();   // 씬이 바뀌어 꺼질 때는 조용히
            _confirm.Close();
            _window.SetActive(false);
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
            if (_input != null) _input.SetGameplayBlocked(this, false);
        }

        private string LeavingMessage()
        {
            if (_flow != null && _flow.CanSave) return Words.Of("지금까지의 진행을 저장합니다\n다음에 이어서 할 수 있습니다");
            if (_flow != null && _flow.IsFighting && RunSetup.HasSelection) return Words.Of("싸우는 중에는 저장되지 않습니다\n이 방에 들어오기 전부터 이어집니다");
            return Words.Of("지금까지의 진행은\n저장되지 않습니다");
        }

        private void Ask(string title, string message, string confirm, string scene)
        {
            _window.SetActive(false);
            _confirm.Open(title, message, confirm, () => Leave(scene));
        }

        private void BackToMenu()
        {
            _confirm.Close();
            _window.SetActive(true);
        }

        // 다시하기·타이틀로: 확인 창과 멈춤은 그대로 둔 채 화면 전환을 시작한다 → 어두워지는 동안 게임이 움직이지 않는다.
        // 시간은 SceneFader가 새 씬을 부르기 직전에 1로 되돌린다
        private void Leave(string scene)
        {
            if (SceneFader.IsBusy) return;
            if (scene == _data.TitleScene && _flow != null) _flow.SaveIfSafe();
            SceneFader.Load(scene);
        }
    }
}
