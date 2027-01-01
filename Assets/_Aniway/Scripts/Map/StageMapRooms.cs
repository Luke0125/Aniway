using UnityEngine;

namespace AniWay
{
    /// <summary>나중에 열리는 맵의 프리팹 뿌리(Resources의 StageMap+맵 이름). 방 넷을 들고 있다.
    /// 방의 자리, 바닥 크기, 문 높이가 같은 스테이지의 첫 맵과 똑같다 → 방만 바꿔 끼우면 카메라, 문, 앞뒤 스테이지의 방은 그대로 맞는다.
    /// 이 프리팹의 원점은 씬의 원점이다.</summary>
    [DisallowMultipleComponent]
    public sealed class StageMapRooms : MonoBehaviour
    {
        [Tooltip("시작 방, 전투 방 1, 전투 방 2, 보스 방. 첫 맵의 방과 같은 차례다")]
        [SerializeField] private StageLabRoom[] _rooms = new StageLabRoom[0];

        /// <summary>이번 판의 길(StageRoute)대로 rooms의 방을 바꿔 끼운다. 방을 쓰기 전에 StageLabFlow가 한 번 부른다.
        /// 대신한 방은 꺼 둔다. 프리팹을 읽지 못하면 첫 맵으로 진행한다.</summary>
        internal static void Place(StageLabRoom[] rooms, Transform parent)
        {
            for (int stage = 1; stage <= StageLabFlow.StageCount; stage++)
            {
                StageMap map = StageRoute.Of(stage);
                if (map == StageMaps.First(stage)) continue;
                var prefab = Resources.Load<StageMapRooms>(StageMaps.PrefabName(map));
                if (prefab == null || prefab._rooms.Length != StageLabFlow.RoomsPerStage)
                {
                    Debug.LogError($"[맵] {StageMaps.PrefabName(map)} 프리팹을 읽지 못해 {stage}스테이지를 첫 맵으로 진행합니다.");
                    StageRoute.UseFirst(stage);
                    continue;
                }
                int first = (stage - 1) * StageLabFlow.RoomsPerStage;
                for (int i = 0; i < StageLabFlow.RoomsPerStage; i++) rooms[first + i].gameObject.SetActive(false);
                if (StageMaps.First(stage) == StageMap.Swamp) HideSwampTiles();
                if (StageMaps.First(stage) == StageMap.Desert) StopDesertSorting();
                StageMapRooms placed = Instantiate(prefab, parent);
                placed.name = prefab.name;
                for (int i = 0; i < StageLabFlow.RoomsPerStage; i++) rooms[first + i] = placed._rooms[i];
            }
            // 스테이지의 첫 방은 앞 스테이지 보스 방의 문으로 들어온다. 맵이 바뀌면 그 문도 바뀐다
            for (int i = StageLabFlow.RoomsPerStage; i < rooms.Length; i += StageLabFlow.RoomsPerStage)
                rooms[i].ConnectEntrance(rooms[i - 1].Exit);
        }

        // 늪의 땅과 물은 네 방이 함께 쓰는 타일맵이라 방 밖에 따로 있다
        private static void HideSwampTiles()
        {
            var tiles = FindFirstObjectByType<SwampAuthoredTilemap>();
            if (tiles != null) tiles.gameObject.SetActive(false);
        }

        // 사막의 앞뒤 정렬은 방 네 개의 자리를 통째로 맡는다. 같은 자리에 놓이는 새 맵의 그림까지 바꾸지 않게 쉬게 한다
        private static void StopDesertSorting()
        {
            var sorting = FindFirstObjectByType<DesertDepthSorting>();
            if (sorting != null) sorting.enabled = false;
        }
    }
}
