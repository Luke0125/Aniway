using UnityEngine;

namespace AniWay
{
    /// <summary>보스 공격 하나의 소리. 순간마다 칸이 따로 있고, 빈 칸은 조용하다.</summary>
    [System.Serializable]
    public class BossAttackSounds
    {
        public BossPatternData Pattern;
        [Tooltip("예고가 시작될 때(잠수처럼 준비 동작에 소리가 있는 공격)")]
        public SoundSlot Warn = new SoundSlot();
        [Tooltip("공격이 나갈 때")]
        public SoundSlot Strike = new SoundSlot();
        [Tooltip("이어지는 두 번째 공격(엇갈린 집게, 모래 분출, 진흙 폭발)")]
        public SoundSlot Second = new SoundSlot();
        [Tooltip("이어지는 세 번째 공격(꼬리 찍기의 마지막). 비어 있으면 두 번째와 같다")]
        public SoundSlot Third = new SoundSlot();
        [Tooltip("장치가 쏘는 탄 한 발마다")]
        public SoundSlot EachShot = new SoundSlot();
        [Tooltip("던진 것이 떨어질 때(가스통, 진흙)")]
        public SoundSlot Landed = new SoundSlot();
    }

    [System.Serializable]
    public class BossVoiceSounds
    {
        public EnemyData Boss;
        public SoundSlot Voice = new SoundSlot();
        [Tooltip("등장할 때 땅에서 솟는 소리. 비우면 내지 않는다")]
        public SoundSlot Emerge = new SoundSlot();
        [Tooltip("습성 동작의 소리(극락조의 무대 쓸기, 북극곰의 냄새 맡기). 비우면 내지 않는다")]
        public SoundSlot Habit = new SoundSlot();
        [Tooltip("달리다가 벽에 부딪히는 소리(북극곰). 비우면 내지 않는다")]
        public SoundSlot WallHit = new SoundSlot();
    }
}
