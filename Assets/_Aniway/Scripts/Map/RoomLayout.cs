using UnityEngine;

namespace AniWay
{
    /// <summary>전투 방의 장애물 배치 하나: 바닥 그림, 장애물, 적이 나올 자리를 묶은 프리팹의 뿌리. RoomLayouts가 방마다 하나를 골라 놓는다.
    /// 원점은 방 바닥의 왼쪽 아래 모서리다 → 자식의 위치가 곧 방 안의 좌표(가로 0~24, 세로 0~14)다.</summary>
    [DisallowMultipleComponent]
    public sealed class RoomLayout : MonoBehaviour
    {
        private const float SpawnPointGizmoRadius = 0.4f;

        [Tooltip("Console에 적는 이름")]
        [SerializeField] private string _title;
        [Tooltip("이 오브젝트의 자식들이 적이 나올 자리다. 가장 큰 웨이브의 마릿수보다 많이 둔다")]
        [SerializeField] private Transform _spawnPoints;

        internal string Title => _title;
        internal Transform SpawnPoints => _spawnPoints;

        // 빈 오브젝트는 Scene 창에 안 보인다 → 이 배치를 고르면 적이 나올 자리를 노란 원으로 보여 준다
        private void OnDrawGizmosSelected()
        {
            if (_spawnPoints == null) return;
            Gizmos.color = Color.yellow;
            foreach (Transform point in _spawnPoints) Gizmos.DrawWireSphere(point.position, SpawnPointGizmoRadius);
        }
    }
}
