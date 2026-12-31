using UnityEngine;

namespace AniWay
{
    /// <summary>기본 모드의 난이도. 숫자 하나로 적는다: -1 쉬움, 0 보통, 1~6 오염 단계.
    /// 보통보다 낮지 않은 난이도로 집에 도착하면 그다음 단계가 열린다. 열린 단계, 마지막에 고른 난이도, 난이도마다 가장 빠른 기록은 이 컴퓨터에 남는다.
    /// 이번 판의 난이도는 RunSetup.Level이고, 그 난이도에서 무엇이 달라지는지는 RunDifficulty에 있다.</summary>
    internal static class StoryLevel
    {
        internal const int Easy = -1, Normal = 0, Last = 6;

        private const string OpenKey = ProgressKey.Prefix + "Story.OpenLevel";
        private const string ChosenKey = ProgressKey.Prefix + "Story.Level";
        private const string BestKey = ProgressKey.Prefix + "Story.BestSeconds.";

        // 난이도 고르기에 적는 한 줄. 차례는 쉬움, 보통, 오염 1~6단계
        private static readonly string[] Rules =
        {
            "받는 피해가 줄어듭니다",
            "처음이라면 이 난이도를 권합니다",
            "오염 구역이 더 빨리 번집니다",
            "포만감이 더 빨리 줄어듭니다",
            "웨이브마다 엘리트가 하나 더 나옵니다",
            "다음 웨이브가 더 빨리 옵니다",
            "보스가 덜 쉬고 더 오래 버팁니다",
            "적이 더 자주, 더 세게 공격합니다"
        };

        /// <summary>지금 고를 수 있는 가장 높은 난이도.</summary>
        internal static int Open
        {
            get
            {
                int open = PlayerPrefs.GetInt(OpenKey, Normal);
                // 난이도가 없던 때에 이미 결말을 본 사람에게는 1단계를 열어 둔다
                if (open < 1 && AchievementProgress.Get(AchievementId.ThreeEndings) > 0) open = 1;
                return Mathf.Clamp(open, Normal, Last);
            }
        }

        /// <summary>마지막에 고른 난이도. 새 단계가 열려도 저절로 올라가지 않는다.</summary>
        internal static int Chosen
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(ChosenKey, Normal), Easy, Open);
            set
            {
                if (value == PlayerPrefs.GetInt(ChosenKey, Normal)) return;
                PlayerPrefs.SetInt(ChosenKey, value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>이번 판에 덧붙여 보일 난이도 이름. 보통과 무한 모드에서는 빈 글이라 화면이 예전과 같다.</summary>
        internal static string ShownName => RunSetup.IsEndless || RunSetup.Level == Normal ? "" : NameOf(RunSetup.Level);

        internal static string NameOf(int level) =>
            level > Normal ? Words.Of("오염 {0}단계", level) : Words.Of(level == Normal ? "보통" : "쉬움");

        internal static string RuleOf(int level) => Words.Of(Rules[level - Easy]);

        /// <summary>그 난이도로 집에 도착한 가장 빠른 시간(초). 아직 없으면 0.</summary>
        internal static float BestSeconds(int level) => PlayerPrefs.GetFloat(BestKey + level, 0f);

        /// <summary>집에 도착했을 때 한 번 부른다. 기록을 남기고 다음 단계를 연 뒤, 결과 창에 덧붙일 한 줄을 돌려준다. 덧붙일 것이 없으면 빈 글이다.</summary>
        internal static string Finish(int level, float seconds)
        {
            float best = BestSeconds(level);
            bool faster = best > 0f && seconds < best;
            if (best <= 0f || faster) PlayerPrefs.SetFloat(BestKey + level, seconds);
            int next = level + 1;
            bool opens = level >= Normal && next <= Last && next > PlayerPrefs.GetInt(OpenKey, Normal);
            if (opens) PlayerPrefs.SetInt(OpenKey, next);
            PlayerPrefs.Save();

            if (opens) return Words.Of("오염 {0}단계가 열렸습니다", next);
            if (faster) return Words.Of("{0} · 가장 빠른 기록", NameOf(level));
            return level == Normal ? "" : Words.Of("난이도 · {0}", NameOf(level));
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static void OpenAllForDeveloper()
        {
            PlayerPrefs.SetInt(OpenKey, Last);
            PlayerPrefs.Save();
        }
#endif
    }
}
