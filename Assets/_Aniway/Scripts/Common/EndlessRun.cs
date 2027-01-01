using UnityEngine;

namespace AniWay
{
    /// <summary>무한 모드의 바퀴와 최고 기록. 세 번째 보스를 넘으면 StageLabFlow가 스테이지 씬을 다시 불러 다음 바퀴를 시작하고, 얻은 것은 RunSnapshot이 들고 간다.</summary>
    internal static class EndlessRun
    {
        private const string BestKey = ProgressKey.Prefix + "Endless.BestRooms";

        /// <summary>지금 몇 바퀴째인지. 기본 모드와 시험 씬에서는 늘 1.</summary>
        internal static int Round { get; private set; } = 1;
        /// <summary>이번 판을 시작하기 전의 최고 기록. 게임 오버 창에서 새 기록인지 볼 때 쓴다.</summary>
        internal static int BestBefore { get; private set; }
        /// <summary>한 판에서 가장 많이 비운 방의 수. 이 컴퓨터에 남는다.</summary>
        internal static int BestRooms => PlayerPrefs.GetInt(BestKey, 0);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Round = 1;
            BestBefore = 0;
        }

        /// <summary>스테이지 씬이 시작될 때 한 번 부른다. 이어 가는 판이면 그 판의 바퀴를 잇고, 새 판(null)이면 1바퀴부터다.</summary>
        internal static void Begin(RunSnapshot carried)
        {
            Round = carried != null ? carried.Round : 1;
            BestBefore = carried != null ? carried.BestBefore : BestRooms;
        }

        internal static void SaveBest(int clearedRooms)
        {
            if (clearedRooms <= BestRooms) return;
            PlayerPrefs.SetInt(BestKey, clearedRooms);
            PlayerPrefs.Save();
        }
    }
}
