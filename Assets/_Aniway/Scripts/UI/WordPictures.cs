using System;
using TMPro;
using UnityEngine;

namespace AniWay
{
    /// <summary>한국어가 그려져 있는 그림들의 목록(Resources의 WordPictures.asset). 한국어가 아닐 때 ScreenWords가
    /// 글자를 지운 그림으로 바꾸고 그 자리에 번역한 글을 얹는다. 글자를 그린 그림을 새로 만들면 여기에도 적는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/UI/Word Pictures", fileName = "WordPictures")]
    public sealed class WordPictures : ScriptableObject
    {
        public const string ResourceName = "WordPictures";

        [Tooltip("그림 위에 얹는 글의 글꼴")]
        public TMP_FontAsset Font;
        public Entry[] Entries = new Entry[0];

        [Serializable]
        public struct Entry
        {
            [Tooltip("한국어가 그려진 원래 그림")]
            public Sprite Korean;
            [Tooltip("글자를 지운 그림. 비워 두면 그림을 끄고 글만 보인다")]
            public Sprite Blank;
            public Line[] Lines;
        }

        [Serializable]
        public struct Line
        {
            [Tooltip("그려져 있던 한국어(번역표에서 찾는 말)")]
            public string Text;
            [Tooltip("글자 칸. 그림의 왼쪽 위에서 잰 자리와 크기(그림의 픽셀)")]
            public Rect Area;
            [Tooltip("글자 크기(그림의 픽셀). 칸보다 길면 줄어든다")]
            public float Size;
            public Color Color;
            public TextAlignmentOptions Alignment;
        }
    }
}
