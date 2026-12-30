using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>결말 장면의 그림과 자리. 씨앗 수에 따라 집 셋(새로 지은 집 · 함께 사는 집 · 되찾은 집) 가운데 하나가 나온다.
    /// 자리는 모두 배경 그림의 픽셀이다: 왼쪽 위가 (0, 0), 오른쪽과 아래로 갈수록 커진다. 그림 편집기에 보이는 숫자를 그대로 적으면 된다.
    /// Resources 폴더(ScriptableObjects/Map/Resources)에 두고 결말이 시작될 때만 읽는다. 무엇이 언제 나오는지는 StageEndingCutscene이 정한다.</summary>
    [CreateAssetMenu(menuName = "AniWay/맵/결말 장면 데이터", fileName = ResourceName)]
    public sealed class EndingSceneData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "EndingSceneData";

        /// <summary>마지막 동물이 지나는 자리. 발이 딛는 곳이다.</summary>
        [Serializable]
        public struct Step
        {
            public Vector2 At;
            [Tooltip("앞의 자리에서 여기까지 걷지 않고 뛰어서 건넌다(징검돌)")]
            public bool Hop;
        }

        /// <summary>배경 위에서 계속 움직이는 조각: 물과 폭포, 숨 쉬는 작은 동물.</summary>
        [Serializable]
        public sealed class Layer
        {
            [Tooltip("되풀이하는 그림. 같은 그림을 여러 번 넣으면 그만큼 오래 보인다")]
            public Sprite[] Frames = new Sprite[0];
            [Tooltip("그림 한 장을 보이는 시간(초)")]
            [Min(0.02f)] public float Seconds = 0.12f;
            [Tooltip("그림의 왼쪽 위가 놓이는 자리")]
            public Vector2 At;
        }

        /// <summary>집이 깨어나기 전에 덮고 있는 어두운 조각: 불 꺼진 창, 빛을 잃은 수정, 오므린 꽃.</summary>
        [Serializable]
        public sealed class Shade
        {
            public Sprite Sprite;
            [Tooltip("그림의 왼쪽 위가 놓이는 자리")]
            public Vector2 At;
            [Tooltip("집이 깨어나고 몇 초 뒤에 걷히는가")]
            [Min(0f)] public float Delay;
        }

        /// <summary>결말 하나.</summary>
        [Serializable]
        public sealed class Home
        {
            [Tooltip("찾기 쉽게 적어 두는 이름. 화면에는 나오지 않는다")]
            public string Name;
            public Sprite Picture;
            public Layer[] Moving = new Layer[0];
            public Shade[] Asleep = new Shade[0];

            [Header("자리")]
            [Tooltip("마지막 동물이 지나는 자리. 처음은 서 있는 곳, 끝은 집 앞")]
            public Step[] Path = new Step[0];
            [Tooltip("여기까지 와서 멈추고 집을 바라본다(Path의 몇 번째인가, 0부터)")]
            [Min(0)] public int LookFrom;
            [Tooltip("먼저 떠난 두 동물의 자리")]
            public Vector2[] Friends = new Vector2[0];
            [Tooltip("보스 셋의 자리. 정화했으면 어린나무, 처치했으면 수정이 자란다")]
            public Vector2[] Bosses = new Vector2[0];
            [Tooltip("모두의 빛이 모이는 발자국 문양의 가운데")]
            public Vector2 Heart;
            [Tooltip("켜지는 문양. 빛이 닿을 때마다 한 장씩: 왼쪽 발가락, 오른쪽 발가락, 발바닥까지 모두")]
            public Sprite[] Emblem = new Sprite[0];
            [Tooltip("화면 가운데의 처음 자리와 마지막 자리. 그림 밖으로는 나가지 않는다")]
            public Vector2 ViewFrom, ViewTo;
        }

        /// <summary>포식한 동물이 남기는 꽃.</summary>
        [Serializable]
        public sealed class Flower
        {
            public Element Element;
            public Sprite[] Frames = new Sprite[0];
        }

        [Tooltip("씨앗 0개 · 1~2개 · 3개 차례")]
        public Home[] Homes = new Home[0];

        [Header("같이 쓰는 그림 (자라는 것은 0~5가 자람, 6~7이 되풀이)")]
        public Flower[] Flowers = new Flower[0];
        public Sprite[] Tree = new Sprite[0];
        public Sprite[] Crystal = new Sprite[0];
        [Tooltip("날갯짓 한 번(회색조). 색은 함께한 동물의 속성에서 입힌다")]
        public Sprite[] Butterfly = new Sprite[0];
        [Tooltip("문양에 모이는 둥근 빛(흰색). 뒤로 갈수록 크다")]
        public Sprite[] Glow = new Sprite[0];

        /// <summary>데이터 에셋. 없으면 경고하고 null → 장면 없이 바로 결과 창이 열린다.</summary>
        internal static EndingSceneData Load()
        {
            var data = Resources.Load<EndingSceneData>(ResourceName);
            if (data == null) Debug.LogWarning("[결말] EndingSceneData 에셋이 없어 장면 없이 결과 창을 엽니다.");
            return data;
        }

        /// <summary>씨앗 수에 맞는 집. 결과 창·업적과 같은 나눔이다(0개 · 1~2개 · 3개). 없으면 null.</summary>
        internal Home Of(int seeds)
        {
            int index = seeds <= 0 ? 0 : seeds >= 3 ? 2 : 1;
            return index < Homes.Length ? Homes[index] : null;
        }

        internal Sprite[] FlowerOf(Element element)
        {
            foreach (Flower flower in Flowers)
                if (flower != null && flower.Element == element) return flower.Frames;
            return Array.Empty<Sprite>();
        }
    }
}
