using UnityEngine;

namespace AniWay
{
    /// <summary>가진 버프 한 가지와 받은 횟수. 기본 모드에서는 늘 1이고, 무한 모드에서는 같은 버프를 또 받아 쌓는다.
    /// 크기와 글은 받은 횟수에 맞춘 것이다(어떻게 쌓이는지는 BuffData가 정한다) → 효과를 쓰는 코드는 몇 번 받았는지 몰라도 된다.</summary>
    public sealed class BuffStack
    {
        public BuffData Data { get; }
        public int Count { get; internal set; } = 1;

        internal BuffStack(BuffData data) => Data = data;

        public BuffStat Stat => Data.Stat;
        public Sprite Icon => Data.Icon;
        public float Amount => Data.AmountAt(Count);
        public int BonusDamage => Data.BonusDamageAt(Count);
        public float Radius => Data.Radius;
        public float Angle => Data.Angle;
        public float Cooldown => Data.Cooldown;

        /// <summary>한국어 이름. 피해 기록과 Console에 쓴다. 화면에는 ShownName을 보인다.</summary>
        public string DisplayName => Data.DisplayName;
        public string ShownName => NameAt(Data, Count);
        public string Description => Data.DescriptionAt(Count);
        public string AmountText => Data.AmountTextAt(Count);

        /// <summary>화면에 보일 이름. 둘 이상이면 뒤에 횟수를 붙인다. 예: 튼튼한 체질 ×2</summary>
        internal static string NameAt(BuffData buff, int count) =>
            count > 1 ? $"{Words.Of(buff.DisplayName)} ×{count}" : Words.Of(buff.DisplayName);
    }
}
