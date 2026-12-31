namespace AniWay
{
    /// <summary>
    /// 이 컴퓨터에 쌓이는 진행 기록(업적, 첫 판 안내, 무한 모드 최고 기록, 열린 난이도와 가장 빠른 기록)을 적는 이름의 앞부분.
    /// 기록은 빌드 파일에 들어가지 않고 컴퓨터마다 남는다(PlayerPrefs) → 처음 받은 사람은 늘 빈 기록으로 시작한다.
    /// 다만 개발하던 컴퓨터에는 에디터와 예전 빌드에서 쌓은 기록이 남아 있다. 이름을 나눠 서로 보이지 않게 한다.
    /// 설정(소리·화면·키)은 진행 기록이 아니라서 나누지 않는다.
    /// 게임을 출시한 뒤에는 정식 빌드의 이름을 바꾸지 않는다. 바꾸면 모든 사람의 업적이 사라진다.
    /// </summary>
    internal static class ProgressKey
    {
#if UNITY_EDITOR
        internal const string Prefix = "AniWay.";
#elif DEVELOPMENT_BUILD
        internal const string Prefix = "AniWay.Dev.";
#else
        internal const string Prefix = "AniWay.Play.";
#endif
    }
}
