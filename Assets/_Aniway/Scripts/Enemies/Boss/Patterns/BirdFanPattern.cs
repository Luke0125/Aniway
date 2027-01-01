using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>깃털 부채: 꽁지를 펼쳤다가 깃털을 부채꼴로 던진다. 격앙하면 동물을 다시 겨눠 조금 좁은 부채를 한 번 더 던진다.
    /// 두 번째에도 예고가 따로 있어서, 첫 부채를 피한 뒤 한 번 더 움직이면 된다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/극락조 패턴/깃털 부채", fileName = "Pattern_BirdFan")]
    public sealed class BirdFanPattern : BossVolleyPattern
    {
        [Header("격앙 — 한 번 더")]
        [Min(1)] public int SecondCount = 5;
        [Tooltip("가운데에서 가장 바깥 깃털까지의 각도(도). 깃털 사이의 간격은 첫 부채와 맞춘다")]
        public float SecondSideAngle = 13.3f;
        [Tooltip("두 번째 부채의 예고(초)")]
        [Min(EnemyAttackData.MinTelegraph)] public float SecondWarning = 0.6f;

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast) =>
            boss.IsEnraged ? ThrowAgain(boss) : null;

        IEnumerator ThrowAgain(BossBrain boss)
        {
            yield return new WaitForSeconds(Active);
            Vector2 way = (boss.TargetPosition - boss.Position).normalized;
            boss.BeginSequenceWarning(way);
            boss.PlayWindup(Motion, SecondWarning);
            ShowLines(boss, 0, boss.Position, way, SecondCount, SecondSideAngle);
            boss.FillTelegraphs(SecondWarning);
            yield return new WaitForSeconds(SecondWarning);

            boss.EndSequenceWarning();
            Fire(boss, boss.Position, way, SecondCount, SecondSideAngle, Damage);
            boss.PlayStrike(Motion);
            yield return new WaitForSeconds(Active);
        }
    }
}
