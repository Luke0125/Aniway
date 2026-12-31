using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>설정 창(소리·화면·조작키 탭). 타이틀에서 열고, 나중에 일시정지 화면에서도 같은 창(프리팹)을 연다.
    /// 열 때 지금 값을 기억 → 바꾸면 바로 반영(소리·화면·언어) → 취소(ESC도 같다)는 연 직전 값으로 되돌림, 확인은 저장(PlayerPrefs) → 초기화는 기본값.
    /// 음량은 −/+를 누를 때마다 MenuData.VolumeStep만큼, 화면 흔들림은 반씩, 해상도와 언어는 ◀ ▶로 한 칸씩 바뀐다. 플레이 시간 표시와 번쩍임 줄이기는 켜고 끈다.</summary>
    public class SettingsWindow : MonoBehaviour
    {
        const float ShakeStep = 0.5f;   // 100% → 50% → 0%

        [SerializeField] MenuData _data;
        [SerializeField] SettingsTabs _tabs;

        [Header("소리")]
        [SerializeField] VolumeStepper _master;
        [SerializeField] VolumeStepper _sfx;
        [SerializeField] VolumeStepper _bgm;

        [Header("화면")]
        [Tooltip("MenuData.Resolutions를 차례로 고른다")]
        [SerializeField] VolumeStepper _resolution;
        [SerializeField] OnOffButton _fullscreen;
        [SerializeField] OnOffButton _playTime;
        [SerializeField] VolumeStepper _shake;
        [SerializeField] OnOffButton _reduceFlash;
        [Tooltip("GameLanguage를 차례로 고른다")]
        [SerializeField] VolumeStepper _language;

        [Header("아래 버튼")]
        [SerializeField] Button _resetButton;
        [SerializeField] Button _cancelButton;
        [SerializeField] Button _confirmButton;
        [Tooltip("누르면 취소와 같다(ESC)")]
        [SerializeField] InputActionReference _backAction;

        SettingsSession _session;
        SettingsKeyList _keys;

        /// <summary>◀ ▶ 버튼이 있는 줄. 타이틀의 난이도 고르기가 이 버튼을 복사해 쓴다.</summary>
        internal VolumeStepper Arrows => _resolution;

        // 창은 꺼진 채로 시작하므로 처음 열 때(켜질 때) 한 번 연결한다
        void Awake()
        {
            _keys = GetComponentInChildren<SettingsKeyList>(true);
            _master.Minus.onClick.AddListener(() => Edit(s => { s.Master = Step(s.Master, -1); return s; }));
            _master.Plus.onClick.AddListener(() => Edit(s => { s.Master = Step(s.Master, +1); return s; }));
            _sfx.Minus.onClick.AddListener(() => Edit(s => { s.Sfx = Step(s.Sfx, -1); return s; }));
            _sfx.Plus.onClick.AddListener(() => Edit(s => { s.Sfx = Step(s.Sfx, +1); return s; }));
            _bgm.Minus.onClick.AddListener(() => Edit(s => { s.Bgm = Step(s.Bgm, -1); return s; }));
            _bgm.Plus.onClick.AddListener(() => Edit(s => { s.Bgm = Step(s.Bgm, +1); return s; }));
            _resolution.Minus.onClick.AddListener(() => Edit(s => { s.Resolution--; return s; }));   // 끝을 넘는 칸은 Edit이 막는다
            _resolution.Plus.onClick.AddListener(() => Edit(s => { s.Resolution++; return s; }));
            _fullscreen.Button.onClick.AddListener(() => Edit(s => { s.Fullscreen = !s.Fullscreen; return s; }));
            _playTime.Button.onClick.AddListener(() => Edit(s => { s.ShowPlayTime = !s.ShowPlayTime; return s; }));
            _shake.Minus.onClick.AddListener(() => Edit(s => { s.Shake = Mathf.Clamp01(s.Shake - ShakeStep); return s; }));
            _shake.Plus.onClick.AddListener(() => Edit(s => { s.Shake = Mathf.Clamp01(s.Shake + ShakeStep); return s; }));
            _reduceFlash.Button.onClick.AddListener(() => Edit(s => { s.ReduceFlash = !s.ReduceFlash; return s; }));
            _language.Minus.onClick.AddListener(() => Edit(s => { s.Language--; return s; }));   // 끝을 넘는 칸은 Edit이 막는다
            _language.Plus.onClick.AddListener(() => Edit(s => { s.Language++; return s; }));
            _resetButton.onClick.AddListener(ResetValues);
            _cancelButton.onClick.AddListener(Cancel);
            _confirmButton.onClick.AddListener(Confirm);
        }

        void OnEnable()
        {
            if (_backAction != null && _backAction.action != null) _backAction.action.Enable();
        }

        void OnDisable()
        {
            if (_backAction != null && _backAction.action != null) _backAction.action.Disable();
        }

        void Update()
        {
            if (_session == null || _backAction == null || _backAction.action == null || !_backAction.action.WasPressedThisFrame()) return;
            if (_keys == null || !_keys.CancelCapture()) Cancel();
        }

        public void Open()
        {
            _session = new SettingsSession(GameSettings.Load(_data), SettingsValues.Defaults(_data));
            gameObject.SetActive(true);
            UiSounds.Open();
            _keys?.BeginEdit();
            _tabs.Show(0);
            ShowValues();
        }

        // 값 하나를 바꾸고 바로 반영한다
        void Edit(Func<SettingsValues, SettingsValues> change)
        {
            if (_session == null) return;
            SettingsValues values = change(_session.Editing);
            values.Resolution = GameSettings.ClampResolution(values.Resolution, _data);
            values.Language = GameSettings.ClampLanguage(values.Language);
            _session.Editing = values;
            GameSettings.Apply(values, _data);
            ShowValues();
        }

        // 한 칸(예: 10%) 올리거나 내리고 0~100% 안에 둔다.
        // 칸 수로 반올림해서, 0.1을 여러 번 더할 때 생기는 아주 작은 오차(0.70000005 같은)가 쌓이지 않게 한다
        float Step(float volume, int direction)
        {
            float step = _data.VolumeStep;
            return Mathf.Clamp01(Mathf.Round(volume / step + direction) * step);
        }

        // 언어만은 지금 고른 것을 그대로 둔다(읽을 수 없는 화면이 되지 않게)
        void ResetValues()
        {
            GameLanguage language = _session.Editing.Language;
            _session.ResetToDefaults();
            _keys?.ResetToDefaults();
            Edit(s => { s.Language = language; return s; });
        }

        void Cancel()
        {
            GameSettings.Apply(_session.Opened, _data);
            Close();
        }

        void Confirm()
        {
            _keys?.CommitEdits();
            GameSettings.Save(_session.Editing);
            Close();
        }

        void Close()
        {
            _keys?.EndEdit();
            _session = null;
            gameObject.SetActive(false);
            UiSounds.Back();
        }

        void ShowValues()
        {
            SettingsValues v = _session.Editing;
            _master.Show(v.Master);
            _sfx.Show(v.Sfx);
            _bgm.Show(v.Bgm);
            Vector2Int size = _data.Resolutions[v.Resolution];
            _resolution.Show($"{size.x}×{size.y}", v.Resolution > 0, v.Resolution < GameSettings.LastResolution(_data));
            _fullscreen.Show(v.Fullscreen);
            _playTime.Show(v.ShowPlayTime);
            _shake.Show(v.Shake);
            _reduceFlash.Show(v.ReduceFlash);
            _language.Show(Words.NameOf(v.Language), v.Language > 0, v.Language < GameSettings.LastLanguage);
        }
    }
}
