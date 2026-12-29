using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 첫 판 안내 다시 보기: 익힌 것으로 적어 둔 안내(PlayerPrefs)를 지운다. 게임을 시험할 때 쓴다.</summary>
    static class HintMenu
    {
        [MenuItem("AniWay/첫 판 안내 다시 보기")]
        static void Forget()
        {
            HudHints.Forget();
            Debug.Log("[첫 판 안내] 적어 둔 것을 지웠습니다. 다음 플레이부터 처음처럼 다시 뜹니다.");
        }
    }
}
