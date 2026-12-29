using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>잡몹이 오염 웅덩이에서 솟아나오는 그림(EnemyRise가 쓴다). 동물마다 한 칸이고, 여기에 없는 적은 예전처럼 바로 보인다
    /// (드론은 자기 등장 그림이 따로 있고, 보스는 등장 장면이 따로 있다).
    /// Resources 폴더(ScriptableObjects/Enemies/Resources)에 두고 코드가 이름으로 읽는다 → 프리팹에 연결하지 않아도 된다.
    /// 몸 그림은 그 적의 다른 그림과 칸 크기·기준점이 같아서 그대로 바꿔 끼운다. 바닥의 웅덩이는 SpawnRing 프리팹에 있다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/등장 그림 데이터", fileName = ResourceName)]
    public sealed class EnemySpawnData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "EnemySpawnData";

        /// <summary>동물 하나의 그림.</summary>
        [Serializable]
        public sealed class Art
        {
            [Tooltip("어느 적의 그림인가")]
            public EnemyData Enemy;
            [Tooltip("웅덩이에서 솟아올라 오염이 흘러내리는 그림. 마지막 장은 서 있는 그림과 같다")]
            public Sprite[] Rise;
            public Sprite[] EliteRise;
        }

        [Tooltip("그림을 넘기는 빠르기(초당 장수). 나온 직후 무해 시간(EnemyData.SpawnGrace)보다 짧게 끝나야 한다")]
        [Min(1f)] public float Fps = 20f;
        [Tooltip("몸 앞으로 튀는 오염")]
        public Sprite[] Splash = new Sprite[0];
        public Sprite[] EliteSplash = new Sprite[0];
        public Art[] Animals = new Art[0];

        /// <summary>이 적의 그림. 없으면 null.</summary>
        internal Art ArtOf(EnemyData enemy)
        {
            if (enemy == null) return null;
            foreach (Art art in Animals)
                if (art != null && art.Enemy == enemy) return art;
            return null;
        }

        public static EnemySpawnData Load() => Resources.Load<EnemySpawnData>(ResourceName);
    }
}
