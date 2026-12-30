namespace AniWay
{
    /// <summary>설정 값 한 벌. 구조체라 대입하면 복사된다 → 창을 열 때의 값을 따로 기억해 두기 쉽다.</summary>
    public struct SettingsValues
    {
        public float Master;       // 전체 음량 0~1
        public float Sfx;          // 효과음 0~1
        public float Bgm;          // 배경음 0~1
        public int Resolution;     // MenuData.Resolutions의 몇 번째 칸
        public bool Fullscreen;
        public bool ShowPlayTime;
        public float Shake;        // 화면 흔들림 0~1
        public bool ReduceFlash;   // 번쩍임 줄이기
        public GameLanguage Language;   // 다음에 여는 씬부터 쓰는 언어

        public static SettingsValues Defaults(MenuData data) => new SettingsValues
        {
            Master = data.DefaultMaster,
            Sfx = data.DefaultSfx,
            Bgm = data.DefaultBgm,
            Resolution = data.DefaultResolution,
            Fullscreen = data.DefaultFullscreen,
            Shake = 1f,
            Language = Words.Preferred,
        };
    }
}
