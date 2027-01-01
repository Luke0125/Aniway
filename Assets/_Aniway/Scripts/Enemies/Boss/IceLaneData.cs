using UnityEngine;

namespace AniWay
{
    /// <summary>북극곰이 달려간 자리에 남는 얼음길의 값과 그림. 놓고 녹이는 일은 IceLane이 한다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/북극곰 패턴/얼음길", fileName = "BearIceLane")]
    public sealed class IceLaneData : ScriptableObject
    {
        [Tooltip("한 자리가 얼어 있는 시간(초). 다 되면 녹는다")]
        [Min(0.5f)] public float Seconds = 7f;
        [Tooltip("빙판으로 치는 폭의 절반(m)")]
        [Min(0.1f)] public float HalfWidth = 0.9f;
        [Tooltip("조각 사이의 거리(m)")]
        [Min(0.1f)] public float Spacing = 0.6f;

        [Header("빙판 위의 동물")]
        [Tooltip("걷는 속도가 바뀌는 빠르기(m/초²). 작을수록 미끄럽다")]
        [Min(1f)] public float Grip = 13f;
        [Tooltip("빙판 위에서 맞으면 밀려나는 거리에 곱하는 값")]
        [Min(1f)] public float PushMultiplier = 1.4f;

        [Header("그림 (모양 3가지 × 얼어붙기 4장 + 얼음 1장 + 녹기 4장)")]
        public Sprite[] Rims = new Sprite[0];
        public Sprite[] Faces = new Sprite[0];
        public Sprite[] Cores = new Sprite[0];
        public Sprite[] Shines = new Sprite[0];
        [Tooltip("긁힌 자국: 모양 3가지 × (또렷한 것, 옅은 것). 오른쪽이 달린 방향")]
        public Sprite[] Scratches = new Sprite[0];
        [Min(1f)] public float FreezeFramesPerSecond = 20f;
        [Min(1f)] public float MeltFramesPerSecond = 7f;
    }
}
