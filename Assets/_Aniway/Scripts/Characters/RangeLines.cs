using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>공격·스킬의 판정 범위를 가는 선(부채꼴·원·직선)으로 보여 주던 시험용 표시를 그릴지 정한다.
    /// 그 공격에 그림이 있으면 선은 그리지 않는다. 그림 칸이 비어 있을 때만 선이 대신 나온다.
    /// 그림과 판정이 맞는지 눈으로 볼 때는 AnimalFxData의 '범위 선 보이기'를 켠다(플레이 중에 켜도 바로 보인다).</summary>
    internal static class RangeLines
    {
        static AnimalFxData _data;   // 칸을 볼 데이터(Resources). 한 번 읽어 둔다

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _data = null;

        /// <summary>선을 그려야 하면 true. picture = 그 공격의 그림 칸.</summary>
        internal static bool Needed(Func<AnimalFxData, FxSlot> picture)
        {
            if (_data == null) _data = AnimalFxData.Load();
            if (_data == null || _data.ShowRangeLines) return true;
            FxSlot slot = picture(_data);
            return slot == null || slot.Prefab == null;
        }
    }
}
