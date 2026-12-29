using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>문이 열리는 사이 그림(DoorMotion이 쓴다). 닫힌 그림마다 한 칸이고, 여기에 없는 문은 예전처럼 한 번에 바뀐다.
    /// Resources 폴더(ScriptableObjects/Map/Resources)에 두고 코드가 이름으로 읽는다 → 씬의 문 12개에 따로 연결하지 않아도 된다.</summary>
    [CreateAssetMenu(menuName = "AniWay/맵/문 그림 데이터", fileName = ResourceName)]
    public sealed class DoorMotionData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "DoorMotionData";

        /// <summary>문 하나의 그림.</summary>
        [Serializable]
        public sealed class Door
        {
            [Tooltip("StageLabExit의 Closed Sprite와 같은 그림")]
            public Sprite Closed;
            [Tooltip("닫힌 쪽부터 열린 쪽으로. 닫힐 때는 거꾸로 보인다")]
            public Sprite[] Opening;
        }

        [Tooltip("그림을 넘기는 빠르기(초당 장수)")]
        [Min(1f)] public float Fps = 20f;
        [Tooltip("닫힐 때 몇 배로 빠르게")]
        [Min(1f)] public float ClosingSpeed = 1.7f;
        public Door[] Doors = new Door[0];

        /// <summary>이 문이 열리는 그림. 없으면 null.</summary>
        internal Sprite[] OpeningOf(Sprite closed)
        {
            if (closed == null) return null;
            foreach (Door door in Doors)
                if (door != null && door.Closed == closed && door.Opening != null && door.Opening.Length > 0) return door.Opening;
            return null;
        }

        public static DoorMotionData Load() => Resources.Load<DoorMotionData>(ResourceName);
    }
}
