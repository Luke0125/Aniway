using UnityEngine;

namespace AniWay
{
    /// <summary>이번 판에 지나갈 맵 셋. 스테이지 씬이 시작될 때 StageLabFlow가 한 번 정한다.
    /// 열린 맵이 둘인 스테이지는 판의 시드로 하나를 뽑고, 새로 열린 맵은 바로 다음 판에 꼭 나온다. 무한 모드는 바퀴마다 번갈아 나온다.
    /// 저장한 판에는 맵을 함께 적는다 → 이어 하는 사이에 새 맵이 열려도 하던 판의 길은 바뀌지 않는다.</summary>
    internal static class StageRoute
    {
        private const int SeedPart = 1900;   // RunSeed에 섞는 번호. 스테이지 번호를 더해 쓴다

        private static readonly StageMap[] Maps = new StageMap[StageLabFlow.StageCount];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int stage = 1; stage <= Maps.Length; stage++) UseFirst(stage);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ForcedForDeveloper = null;
#endif
        }

        internal static StageMap Of(int stage) => Maps[stage - 1];
        internal static string NameOf(int stage) => StageMaps.NameOf(Of(stage));

        /// <summary>판을 시작할 때 한 번. 이어 가는 판이면 저장한 맵(saved)을 그대로 쓴다. 맵을 적지 않던 때의 파일은 첫 맵들이다.</summary>
        internal static void Begin(RunSnapshot carried)
        {
            for (int stage = 1; stage <= Maps.Length; stage++)
                Maps[stage - 1] = carried != null ? Saved(carried.Maps, stage) : Choose(stage);
        }

        /// <summary>그 스테이지를 첫 맵으로 되돌린다(새 맵을 읽지 못했을 때).</summary>
        internal static void UseFirst(int stage) => Maps[stage - 1] = StageMaps.First(stage);

        /// <summary>저장한 판에서 그 스테이지에 나오는 맵.</summary>
        internal static StageMap Saved(int[] maps, int stage) => HasMaps(maps) ? (StageMap)maps[stage - 1] : StageMaps.First(stage);

        internal static int[] ToSave() => System.Array.ConvertAll(Maps, map => (int)map);

        /// <summary>저장한 맵으로 판을 이을 수 있는지. 맵을 적지 않던 때의 파일은 이을 수 있다.</summary>
        internal static bool IsUsable(int[] maps)
        {
            if (!HasMaps(maps)) return true;
            if (maps.Length != StageLabFlow.StageCount) return false;
            for (int stage = 1; stage <= maps.Length; stage++)
                if (!StageMaps.Fits(stage, maps[stage - 1])) return false;
            return true;
        }

        /// <summary>무한 모드의 다음 바퀴에 나올 맵: 이번 바퀴에 나오지 않은 쪽. 아직 열리지 않았으면 그대로.</summary>
        internal static int[] NextRound()
        {
            int[] next = ToSave();
            for (int stage = 1; stage <= next.Length; stage++)
            {
                StageMap first = StageMaps.First(stage);
                if (StageMaps.Second(stage) is StageMap second && MapUnlocks.IsOpen(second))
                    next[stage - 1] = (int)(Of(stage) == first ? second : first);
            }
            return next;
        }

        private static StageMap Choose(int stage)
        {
            StageMap first = StageMaps.First(stage);
            if (!(StageMaps.Second(stage) is StageMap second)) return first;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (ForcedForDeveloper is bool newMaps) return newMaps ? second : first;
#endif
            if (!MapUnlocks.IsOpen(second)) return first;
            return MapUnlocks.IsWaiting(second) || RunSeed.For(SeedPart + stage).Next(2) == 1 ? second : first;
        }

        private static bool HasMaps(int[] maps) => maps != null && maps.Length > 0;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>개발자 창이 정한 맵: 참이면 새 맵, 거짓이면 첫 맵, null이면 기록과 시드대로. 새로 시작하는 판부터 쓴다.</summary>
        internal static bool? ForcedForDeveloper { get; set; }
#endif
    }
}
