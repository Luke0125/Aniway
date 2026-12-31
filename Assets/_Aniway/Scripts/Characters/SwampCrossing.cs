namespace AniWay
{
    /// <summary>이동하는 몸이 늪의 물을 만났을 때 어떻게 하는가.</summary>
    public enum SwampCrossing
    {
        /// <summary>물가에서 막힌다(대지 돌진).</summary>
        Blocked,
        /// <summary>물 위를 지나가고, 목표점이 물 위면 가까운 쪽 물가에 내린다(도약).</summary>
        NearestShore,
        /// <summary>물 위를 지나가고, 목표점이 물 위면 아무리 넓어도 건너편 물가까지 간다(대시).</summary>
        FarShore,
    }
}
