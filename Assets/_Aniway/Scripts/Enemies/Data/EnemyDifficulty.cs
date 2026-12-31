using UnityEngine;

namespace AniWay
{
    /// <summary>스테이지의 세기(밸런스표): 잡몹 HP 배율과 피해 배율을 한곳에 둔다. 스테이지마다 에셋이 하나씩 있고, 방의 웨이브가 자기 스테이지 것을 쓴다.
    /// 1스테이지는 1.0, 2스테이지는 HP ×1.2·피해 ×1.1, 3스테이지는 HP ×1.4·피해 ×1.2. 보스 공격에는 피해 배율을 곱하지 않는다. 플레이어가 고른 난이도(쉬움, 오염 단계)와 무한 모드의 배율은 RunDifficulty가 여기에 더 곱한다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/난이도", fileName = "EnemyDifficulty")]
    public class EnemyDifficulty : ScriptableObject
    {
        [Tooltip("잡몹 최대 HP에 곱한다(반올림)")]
        public float HpMultiplier = 1f;
        [Tooltip("잡몹 공격 피해에 곱한다(반올림). 보스에는 곱하지 않는다")]
        public float DamageMultiplier = 1f;
        [Tooltip("전투 방 웨이브마다 엘리트로 바꿀 마릿수(시험값). 보스 방 소환에는 쓰지 않는다")]
        [Min(0)] public int EliteCountPerWave;
    }
}
