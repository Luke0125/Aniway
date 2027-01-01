namespace AniWay
{
    /// <summary>맵마다 정해진 것: 이름, 나오는 스테이지, 보스.
    /// 앞의 셋은 처음부터 열려 있고 씬에 놓여 있다. 그 뒤의 맵은 같은 스테이지의 첫 맵을 대신하는 프리팹(StageMapRooms)이라, 나오는 판에만 읽는다.</summary>
    internal static class StageMaps
    {
        // 모두 StageMap의 차례
        private static readonly string[] Names = { "실험실", "늪", "사막", "숲", "설산" };
        private static readonly int[] Stages = { 1, 2, 3, 2, 3 };
        private static readonly string[] Bosses = { "연구원", "오염된 악어", "오염된 전갈", "오염된 극락조", "오염된 북극곰" };

        internal static int Count => Names.Length;
        internal static string NameOf(StageMap map) => Words.Of(Names[(int)map]);
        internal static int StageOf(StageMap map) => Stages[(int)map];
        internal static string BossOf(StageMap map) => Words.Of(Bosses[(int)map]);

        /// <summary>처음부터 열려 있는 맵인지.</summary>
        internal static bool IsFirst(StageMap map) => (int)map < StageLabFlow.StageCount;

        /// <summary>그 스테이지에 처음부터 열려 있는 맵.</summary>
        internal static StageMap First(int stage) => (StageMap)(stage - 1);

        /// <summary>그 스테이지에서 첫 맵을 대신할 수 있는 맵. 첫 맵의 보스를 정화하면 열린다(MapUnlocks). 없으면 null.</summary>
        internal static StageMap? Second(int stage)
        {
            for (int map = StageLabFlow.StageCount; map < Count; map++)
                if (Stages[map] == stage) return (StageMap)map;
            return null;
        }

        /// <summary>저장한 숫자가 그 스테이지의 맵인지.</summary>
        internal static bool Fits(int stage, int map) => map >= 0 && map < Count && Stages[map] == stage;

        /// <summary>방 넷을 담은 프리팹의 이름(Resources 폴더).</summary>
        internal static string PrefabName(StageMap map) => $"StageMap{map}";
        /// <summary>맵을 나타내는 작은 그림의 이름(Resources 폴더).</summary>
        internal static string IconName(StageMap map) => $"MapIcon{map}";
        /// <summary>작별 창에서 다음 지역을 알리는 카드 그림의 이름(Resources 폴더). 처음부터 있는 맵의 카드는 작별 창이 가지고 있다.</summary>
        internal static string CardName(StageMap map) => $"MapCard{map}";
    }
}
