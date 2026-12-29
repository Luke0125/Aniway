using UnityEngine;

namespace AniWay
{
    /// <summary>소리 칸 하나: 어떤 파일을, 얼마나 크게, 높이를 얼마나 흔들어, 같은 소리를 몇 초 안에는 다시 내지 않을지.
    /// 파일이 여러 개면 낼 때마다 하나를 고르고, 바로 앞에 낸 파일은 다시 고르지 않는다 → 자주 나는 소리가 똑같이 되풀이되지 않는다.</summary>
    [System.Serializable]
    public class SoundSlot
    {
        public AudioClip Clip;
        [Tooltip("같은 순간의 다른 소리. Clip과 섞어 번갈아 낸다(비어 있으면 Clip만)")]
        public AudioClip[] Variations = new AudioClip[0];
        [Range(0f, 1f)] public float Volume = 1f;
        [Tooltip("높이(피치)를 1 ± 이 값 안에서 무작위로 — 같은 소리가 기계적으로 들리지 않게. 0이면 그대로")]
        [Range(0f, 0.3f)] public float PitchJitter;
        [Tooltip("이 시간(초) 안에 같은 칸이 또 불리면 한 번만 낸다(한 프레임에 몰릴 때)")]
        [Min(0f)] public float MinGap = 0.03f;
        [Tooltip("소리가 몰려 자리가 모자랄 때 남길 순서. 0 = 보통, 1 = 알아야 하는 소리(예고·보스 공격·맞음), 2 = 꼭 들려야 하는 소리")]
        [Range(0, 2)] public int Priority;
        [Tooltip("이 소리가 나는 동안 배경 음악을 줄이는 정도. 0 = 그대로, 0.6 = 음악을 40%만 남긴다")]
        [Range(0f, 0.9f)] public float DuckMusic;

        [System.NonSerialized] int _last = -1;

        internal bool IsEmpty => Clip == null;

        /// <summary>이번에 낼 파일. 여러 개면 바로 앞에 낸 것을 빼고 고른다.</summary>
        internal AudioClip Next()
        {
            int count = 1 + (Variations != null ? Variations.Length : 0);
            if (count == 1) return Clip;
            bool hasLast = _last >= 0 && _last < count;
            int pick = Random.Range(0, hasLast ? count - 1 : count);
            if (hasLast && pick >= _last) pick++;
            _last = pick;
            AudioClip clip = pick == 0 ? Clip : Variations[pick - 1];
            return clip != null ? clip : Clip;
        }
    }
}
