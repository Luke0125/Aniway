using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>깃털 부채: 꽁지를 펼쳤다가 깃털을 부채꼴로 던지고, 동물을 다시 겨눠 좁은 부채를 한 번 더 던진다.
    /// 격앙하면 두 번째 부채가 넓어진다. 두 번째에도 예고가 따로 있어서, 첫 부채를 피한 뒤 한 번 더 움직이면 된다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/극락조 패턴/깃털 부채", fileName = "Pattern_BirdFan")]
    public sealed class BirdFanPattern : BossVolleyPattern
    {
        [Header("한 번 더 던지는 좁은 부채")]
        [Tooltip("격앙 전의 깃털 수. 0이면 던지지 않는다")]
        [Min(0)] public int SecondCount;
        [Tooltip("격앙한 뒤의 깃털 수")]
        [Min(0)] public int EnragedSecondCount = 5;
        [Tooltip("두 번째 부채의 예고(초)")]
        [Min(EnemyAttackData.MinTelegraph)] public float SecondWarning = 0.6f;

        internal override IEnumerator FinishSequence(BossBrain boss, BossCast cast)
        {
            int count = boss.IsEnraged ? EnragedSecondCount : SecondCount;
            return count > 0 ? ThrowAgain(boss, count) : null;
        }

        IEnumerator ThrowAgain(BossBrain boss, int count)
        {
            // 깃털 사이의 간격은 첫 부채와 같다
            float side = Count > 1 ? SideAngle * 2f / (Count - 1) * (count - 1) * 0.5f : 0f;
            yield return new WaitForSeconds(Active);
            Vector2 way = (boss.TargetPosition - boss.Position).normalized;
            boss.BeginSequenceWarning(way);
            boss.PlayWindup(Motion, SecondWarning);
            ShowLines(boss, 0, boss.Position, way, count, side);
            boss.FillTelegraphs(SecondWarning);
            yield return new WaitForSeconds(SecondWarning);

            boss.EndSequenceWarning();
            Fire(boss, boss.Position, way, count, side, Damage);
            boss.PlayStrike(Motion);
            yield return new WaitForSeconds(Active);
        }
    }
}
