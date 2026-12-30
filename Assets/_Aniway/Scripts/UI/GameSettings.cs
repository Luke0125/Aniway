using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>설정 저장·불러오기(PlayerPrefs — 게임을 껐다 켜도 남는 작은 저장소)와 화면·소리에 적용하기.</summary>
    public static class GameSettings
    {
        const string Prefix = "AniWay.Settings.";
        const float MinDecibels = -80f;     // 믹서에서 소리가 안 들리는 값
        const float ReducedFlash = 0.35f;   // '번쩍임 줄이기'를 켰을 때의 진하기

        private static bool? _appliedShowPlayTime;
        private static float? _shakeStrength;
        private static bool? _reduceFlash;
        public static bool ShowPlayTime => _appliedShowPlayTime ?? PlayerPrefs.GetInt(Prefix + "ShowPlayTime", 0) == 1;

        /// <summary>화면 흔들림의 세기 0~1. ScreenShake가 곱한다.</summary>
        public static float ShakeStrength => _shakeStrength ??= PlayerPrefs.GetFloat(Prefix + "Shake", 1f);
        /// <summary>'번쩍임 줄이기'를 켰는가. 보스는 깜빡이는 대신 옅은 색을 칠해 둔다.</summary>
        public static bool ReduceFlash => _reduceFlash ??= PlayerPrefs.GetInt(Prefix + "ReduceFlash", 0) == 1;
        /// <summary>번쩍임의 진하기 0~1. 번쩍이는 색의 투명도에 곱한다.</summary>
        public static float FlashStrength => ReduceFlash ? ReducedFlash : 1f;
        /// <summary>저장된 언어. 고른 적이 없으면 컴퓨터의 언어를 따른다. 화면에 쓰는 언어는 Words.Language다.</summary>
        public static GameLanguage Language => ClampLanguage((GameLanguage)PlayerPrefs.GetInt(Prefix + "Language", (int)Words.Preferred));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntime()
        {
            _appliedShowPlayTime = null;
            _shakeStrength = null;
            _reduceFlash = null;
        }

        // 첫 씬의 글이 만들어지기 전에
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartLanguage() => ScreenWords.Use(Language);

        public static SettingsValues Load(MenuData data)
        {
            SettingsValues defaults = SettingsValues.Defaults(data);
            return new SettingsValues
            {
                Master = PlayerPrefs.GetFloat(Prefix + "Master", defaults.Master),
                Sfx = PlayerPrefs.GetFloat(Prefix + "Sfx", defaults.Sfx),
                Bgm = PlayerPrefs.GetFloat(Prefix + "Bgm", defaults.Bgm),
                Resolution = ClampResolution(PlayerPrefs.GetInt(Prefix + "Resolution", defaults.Resolution), data),
                Fullscreen = PlayerPrefs.GetInt(Prefix + "Fullscreen", defaults.Fullscreen ? 1 : 0) == 1,
                ShowPlayTime = PlayerPrefs.GetInt(Prefix + "ShowPlayTime", 0) == 1,
                Shake = PlayerPrefs.GetFloat(Prefix + "Shake", defaults.Shake),
                ReduceFlash = PlayerPrefs.GetInt(Prefix + "ReduceFlash", 0) == 1,
                Language = Language,
            };
        }

        public static void Save(SettingsValues values)
        {
            PlayerPrefs.SetFloat(Prefix + "Master", values.Master);
            PlayerPrefs.SetFloat(Prefix + "Sfx", values.Sfx);
            PlayerPrefs.SetFloat(Prefix + "Bgm", values.Bgm);
            PlayerPrefs.SetInt(Prefix + "Resolution", values.Resolution);
            PlayerPrefs.SetInt(Prefix + "Fullscreen", values.Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "ShowPlayTime", values.ShowPlayTime ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "Shake", values.Shake);
            PlayerPrefs.SetInt(Prefix + "ReduceFlash", values.ReduceFlash ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Language", (int)values.Language);
            ApplyComfort(values);
            PlayerPrefs.Save();
        }

        /// <summary>값을 바로 반영한다. 소리는 믹서의 공개 칸, 화면은 해상도·전체 화면, 언어는 떠 있는 글까지.
        /// 전체 화면은 테두리 없는 전체 화면(FullScreenWindow)이라, 화면 비율이 16:9가 아니면 Unity가 검은 띠를 붙인다.</summary>
        public static void Apply(SettingsValues values, MenuData data)
        {
            ApplyComfort(values);
            ScreenWords.Use(values.Language);
            if (data.Mixer != null)
            {
                data.Mixer.SetFloat(data.MasterParameter, ToDecibels(values.Master));
                data.Mixer.SetFloat(data.SfxParameter, ToDecibels(values.Sfx));
                data.Mixer.SetFloat(data.BgmParameter, ToDecibels(values.Bgm));
            }
            Vector2Int size = data.Resolutions[ClampResolution(values.Resolution, data)];
            FullScreenMode mode = values.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            SceneFader.ApplyDisplay(size, mode);
        }

        // 게임 코드가 매 프레임 읽는 값(플레이 시간 표시·흔들림·번쩍임)
        static void ApplyComfort(SettingsValues values)
        {
            _appliedShowPlayTime = values.ShowPlayTime;
            _shakeStrength = values.Shake;
            _reduceFlash = values.ReduceFlash;
        }

        public static GameLanguage ClampLanguage(GameLanguage language) =>
            (GameLanguage)Mathf.Clamp((int)language, 0, (int)LastLanguage);

        /// <summary>언어 목록의 마지막 칸.</summary>
        public static GameLanguage LastLanguage => (GameLanguage)(Enum.GetValues(typeof(GameLanguage)).Length - 1);

        public static int ClampResolution(int index, MenuData data) => Mathf.Clamp(index, 0, LastResolution(data));

        /// <summary>고를 수 있는 가장 큰 해상도의 칸. 처음 해상도보다 큰 것은 모니터에 들어갈 때만 고를 수 있다
        /// (창 모드에서 창이 모니터보다 커지면 설정 창의 버튼까지 화면 밖으로 나간다).</summary>
        public static int LastResolution(MenuData data)
        {
            int last = Mathf.Clamp(data.DefaultResolution, 0, data.Resolutions.Length - 1);
            while (last + 1 < data.Resolutions.Length && FitsMonitor(data.Resolutions[last + 1])) last++;
            return last;
        }

        // 맥의 레티나 화면에서는 Display.main이 실제 픽셀의 절반을 알려 줄 때가 있다. 바탕 화면의 해상도도 읽어 큰 쪽을 모니터 크기로 본다
        static bool FitsMonitor(Vector2Int size)
        {
            Resolution desktop = Screen.currentResolution;
            return size.x <= Mathf.Max(Display.main.systemWidth, desktop.width)
                && size.y <= Mathf.Max(Display.main.systemHeight, desktop.height);
        }

        // 막대 값(0~1)을 믹서의 데시벨로. 소리 크기는 로그로 느끼므로 20 × log10을 쓴다. 예: 0.5 → 약 −6dB
        static float ToDecibels(float volume) => volume <= 0.0001f ? MinDecibels : Mathf.Max(MinDecibels, 20f * Mathf.Log10(volume));
    }
}
