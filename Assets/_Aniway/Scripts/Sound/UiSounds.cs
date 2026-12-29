namespace AniWay
{
    /// <summary>메뉴의 짧은 소리: 올림 · 창 열기·닫기 · 되돌릴 수 없는 선택 완료 · 업적. 누르는 '딸깍'은 ClickSound가 따로 낸다.
    /// 파일과 음량은 SoundData의 메뉴 칸에서 바꾼다. 멈춘 동안에도 난다.</summary>
    internal static class UiSounds
    {
        internal static void Hover() => Play(SfxPlayer.Data != null ? SfxPlayer.Data.UiHover : null);
        internal static void Open() => Play(SfxPlayer.Data != null ? SfxPlayer.Data.UiOpen : null);
        internal static void Back() => Play(SfxPlayer.Data != null ? SfxPlayer.Data.UiBack : null);
        internal static void Confirm() => Play(SfxPlayer.Data != null ? SfxPlayer.Data.UiConfirm : null);
        internal static void Achievement() => Play(SfxPlayer.Data != null ? SfxPlayer.Data.Achievement : null);

        static void Play(SoundSlot slot) => SfxPlayer.Play(slot);
    }
}
