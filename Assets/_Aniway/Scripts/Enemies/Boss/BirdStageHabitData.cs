using UnityEngine;

namespace AniWay
{
    /// <summary>극락조의 습성 '무대 쓸기'의 값. 움직임은 BirdStageHabit이 한다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/극락조 패턴/무대 쓸기(습성)", fileName = "BirdStageHabit")]
    public sealed class BirdStageHabitData : ScriptableObject
    {
        [Tooltip("춤추는 무대의 반지름(m). 가운데는 방 바닥의 가운데다")]
        [Min(0.5f)] public float StageRadius = 4f;
        [Tooltip("싸움이 시작되고 이만큼(초) 지난 뒤부터 반응한다")]
        [Min(0f)] public float FirstDelay = 3f;
        [Tooltip("한 번 쓸러 오면 다시 반응하기까지(초)")]
        [Min(0f)] public float Cooldown = 15f;

        [Header("알아차림 → 달려옴 → 쓸기")]
        public string AlarmMotion = "Alarm";
        [Min(0f)] public float AlarmSeconds = 0.32f;
        public string RushMotion = "Dash";
        [Min(0.1f)] public float RushSpeed = 11f;
        [Tooltip("어질러진 자리에서 이만큼(m) 앞에 선다. 동물이 그 위에 서 있어도 닿지 않을 만큼")]
        [Min(0f)] public float StopDistance = 1.35f;
        [Tooltip("길이 막혀 못 가도 이 시간(초)이 지나면 그 자리에서 쓴다")]
        [Min(0.1f)] public float RushLimit = 1.6f;
        public string SweepMotion = "Sweep";
        [Min(0.1f)] public float SweepSeconds = 2f;
        [Tooltip("쓰는 동안 직접 받는 피해에 곱하는 값")]
        [Min(1f)] public float DamageTaken = 1.3f;

        [Header("그림")]
        [Tooltip("어질러진 자리. 그림의 장마다 모양이 다르고, 한 장을 골라 멈춰 둔다")]
        public FxSlot MessArt;
        [Min(1)] public int MessKinds = 3;
        public FxSlot DustArt;
        [Tooltip("깨끗해진 자리의 반짝임. 반응할 수 있는 동안 무대 곳곳에서도 이따금 반짝인다")]
        public FxSlot CleanArt;
        [Min(0.1f)] public float SparkleGap = 1.6f;
    }
}
