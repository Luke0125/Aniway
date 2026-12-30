using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>한 스테이지의 버프 후보군. 보스를 처리하면(무한 모드에서는 전투 방을 비워도) 여기서 서로 다른 버프 OfferCount개를 무작위로 보여 준다.</summary>
    [CreateAssetMenu(menuName = "AniWay/Buffs/Stage Buff Pool", fileName = "BuffPool_Stage")]
    public class StageBuffPool : ScriptableObject
    {
        [Min(1)] public int Stage = 1;
        [Tooltip("한 번에 보여 줄 버프 수")]
        [Min(1)] public int OfferCount = 2;
        public BuffData[] Candidates = new BuffData[0];

        /// <summary>지금 낼 수 있는 후보를 result에 더한다. 이미 들어 있는 버프는 다시 넣지 않으므로 늘 서로 다른 버프가 나온다.</summary>
        internal void AddTo(List<BuffData> result, Predicate<BuffData> canOffer)
        {
            foreach (BuffData buff in Candidates)
                if (buff != null && !result.Contains(buff) && canOffer(buff)) result.Add(buff);
        }

        /// <summary>섞어서 앞에서 count개만 남긴다(부분 피셔–예이츠 섞기). 모든 후보가 뽑힐 확률은 같다.</summary>
        internal static void KeepRandom(List<BuffData> result, int count, System.Random random)
        {
            count = Mathf.Min(count, result.Count);
            for (int i = 0; i < count; i++)
            {
                // 아직 안 뽑힌 칸(i번부터 끝까지) 중 하나를 골라 i번 칸과 바꾼다
                int pick = random.Next(i, result.Count);
                (result[i], result[pick]) = (result[pick], result[i]);
            }
            result.RemoveRange(count, result.Count - count);
        }
    }
}
