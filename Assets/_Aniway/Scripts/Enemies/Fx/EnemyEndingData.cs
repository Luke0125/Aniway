using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>적과 보스의 마지막 장면 그림(정화·처치). 동물마다 한 칸이고, 여기에 없는 적(드론)은 예전처럼 흐려지며 사라진다.
    /// Resources 폴더(ScriptableObjects/Enemies/Resources)에 두고 코드가 이름으로 읽는다 → 프리팹에 연결하지 않아도 된다.
    /// 모든 그림은 그 적의 다른 그림과 기준점이 같아서 몸 그림 자리에 그대로 바꿔 끼운다.
    /// 보스는 정화 1(Reveal)을 본체를 정화하는 진행도에 맞춰 보이고(BossFeedback), 엘리트와 결정 칸은 비워 둔다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/정화·처치 마지막 장면 데이터", fileName = ResourceName)]
    public sealed class EnemyEndingData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "EnemyEndingData";

        /// <summary>동물 하나의 그림.</summary>
        [Serializable]
        public sealed class Art
        {
            [Tooltip("어느 적의 그림인가")]
            public EnemyData Enemy;
            [Tooltip("정화 1: 빛이 발에서 머리로 올라가며 오염이 걷힌다")]
            public Sprite[] Reveal;
            [Tooltip("정화 1의 엘리트 그림(걷힌 뒤에는 보통 적과 같은 원래 모습이다)")]
            public Sprite[] EliteReveal;
            [Tooltip("정화 2: 원래 모습으로 돌아와 웃는다")]
            public Sprite[] Happy;
            [Tooltip("정화 3: 그 자리에서 빛으로 흩어진다")]
            public Sprite[] Dissolve;
            [Tooltip("처치: 쓰러진 몸이 재가 되어 부서진다")]
            public Sprite[] Ash;
            public Sprite[] EliteAsh;
            [Tooltip("몸에 돋은 결정의 자리(몸 기준점에서 x·y m)와 빛이 그 높이를 지나는 때(z, 걷히는 그림의 0~1)")]
            public Vector3[] Crystals;
            public Vector3[] EliteCrystals;
        }

        [Header("그림을 넘기는 빠르기(초당 장수)")]
        [Min(1f)] public float RevealFps = 24f;
        [Min(1f)] public float HappyFps = 10f;
        [Min(1f)] public float DissolveFps = 24f;
        [Min(1f)] public float AshFps = 20f;

        [Header("튀는 조각의 수")]
        [Tooltip("결정 자리 하나에서 부서져 나오는 조각")]
        [Range(0, 8)] public int ShardsPerCrystal = 3;
        [Tooltip("빛으로 흩어질 때 올라가는 알갱이")]
        [Range(0, 60)] public int Motes = 26;
        [Tooltip("재가 될 때 올라가는 불티")]
        [Range(0, 60)] public int Embers = 34;

        public Art[] Animals = new Art[0];

        /// <summary>이 적의 그림. 없으면 null.</summary>
        internal Art ArtOf(EnemyData enemy)
        {
            if (enemy == null) return null;
            foreach (Art art in Animals)
                if (art != null && art.Enemy == enemy) return art;
            return null;
        }

        public static EnemyEndingData Load() => Resources.Load<EnemyEndingData>(ResourceName);
    }
}
