using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>나중에 열리는 맵의 기록. 그 스테이지의 첫 맵에서 보스를 정화하면 열린다(처치로는 열리지 않는다): 땅을 되살리면 다른 길에도 생명이 돌아온다.
    /// 업적처럼 이 컴퓨터에 남는다. 개발자 창을 쓴 판에서는 StageLabFlow가 부르지 않는다.</summary>
    internal static class MapUnlocks
    {
        private const string Prefix = ProgressKey.Prefix + "Map.";
        private const int Locked = 0, Waiting = 1, Visited = 2;

        /// <summary>새 맵이 열린 순간(알림용).</summary>
        internal static event Action<StageMap> Opened;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents() => Opened = null;

        internal static bool IsOpen(StageMap map) => StageMaps.IsFirst(map) || Read(map) != Locked;

        /// <summary>열렸지만 아직 한 번도 가 보지 않은 맵인지. 이런 맵은 다음 판에 꼭 나온다.</summary>
        internal static bool IsWaiting(StageMap map) => Read(map) == Waiting;

        /// <summary>보스를 정화했을 때. 그 스테이지의 다른 맵이 아직 잠겨 있으면 연다.</summary>
        internal static void OnBossPurified(StageMap map)
        {
            if (!(StageMaps.Second(StageMaps.StageOf(map)) is StageMap next) || IsOpen(next)) return;
            Write(next, Waiting);
            Opened?.Invoke(next);
        }

        /// <summary>맵에 들어섰을 때.</summary>
        internal static void Visit(StageMap map)
        {
            if (IsWaiting(map)) Write(map, Visited);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static void ClearForDeveloper()
        {
            for (int map = 0; map < StageMaps.Count; map++) PlayerPrefs.DeleteKey(Prefix + (StageMap)map);
            PlayerPrefs.Save();
        }
#endif

        private static int Read(StageMap map) => PlayerPrefs.GetInt(Prefix + map, Locked);

        private static void Write(StageMap map, int state)
        {
            PlayerPrefs.SetInt(Prefix + map, state);
            PlayerPrefs.Save();
        }
    }
}
