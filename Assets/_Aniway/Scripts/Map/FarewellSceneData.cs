using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>작별 장면의 그림. 동물마다 인사하는 순서가 다르고, 빛은 떠나는 동물의 속성을 따른다.
    /// Resources 폴더(ScriptableObjects/Map/Resources)에 두고 장면이 이름으로 읽는다. 무엇이 언제 나오는지는 StageFarewellCutscene이 정한다.
    /// 빈 칸이 있어도 장면은 나온다(그 동작이나 빛만 빠지고 평소 그림이 보인다).</summary>
    [CreateAssetMenu(menuName = "AniWay/맵/작별 장면 데이터", fileName = ResourceName)]
    public sealed class FarewellSceneData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "FarewellSceneData";

        /// <summary>인사 동작의 한 토막.</summary>
        [Serializable]
        public struct Step
        {
            [Tooltip("Greet의 몇 번째 그림인가(0부터)")]
            public int Frame;
            [Tooltip("그 그림을 보이는 시간(초)")]
            [Min(0.01f)] public float Seconds;
            [Tooltip("이 그림이 나오는 순간 바닥을 두드린다: 오른쪽을 볼 때 몸 가운데에서 먼지가 이는 자리까지(그림 픽셀). 0이면 두드리지 않는다")]
            public float Thump;
        }

        /// <summary>동물 하나의 동작 그림.</summary>
        [Serializable]
        public sealed class AnimalArt
        {
            [Tooltip("이 동물의 카드. 스킬·습성의 이름과 아이콘을 여기서 읽는다")]
            public AnimalCardData Card;

            [Header("귀향의 인사")]
            [Tooltip("인사하기 전에 남은 동물들의 둘레를 한 바퀴 달리는 시간(초). 0이면 달리지 않는다")]
            [Min(0f)] public float LapSeconds;
            public Step[] Greeting = new Step[0];

            [Header("그림")]
            public Sprite[] Greet = new Sprite[0];
            [Tooltip("포식: 자리에 눕는다")]
            public Sprite[] Rest = new Sprite[0];
            [Tooltip("포식: 누운 몸이 발끝부터 빛으로 바뀐다")]
            public Sprite[] Dissolve = new Sprite[0];
            [Tooltip("남은 동물: 입을 벌린다 · 삼킨다 · 고개를 든다")]
            public Sprite[] Eat = new Sprite[0];
            [Tooltip("남은 동물: 고개를 숙인다")]
            public Sprite[] Bow = new Sprite[0];
            [Tooltip("입을 벌린 그림에서 입의 자리: 오른쪽을 볼 때 두 발 사이에서 잰 그림 픽셀")]
            public Vector2 Mouth = new Vector2(14f, 25f);
        }

        /// <summary>속성 하나의 빛.</summary>
        [Serializable]
        public sealed class ElementArt
        {
            public Element Element;
            [Tooltip("날아가는 빛(되풀이한다)")]
            public Sprite[] Light = new Sprite[0];
            [Tooltip("빛이 닿은 발밑의 고리")]
            public Sprite[] Arrive = new Sprite[0];
            [Tooltip("포식: 삼킨 동물의 몸을 감싸고 솟는 기운")]
            public Sprite[] Aura = new Sprite[0];
            [Tooltip("포식: 떠난 자리에 남아 꺼지는 자국")]
            public Sprite[] Trace = new Sprite[0];
        }

        public AnimalArt[] Animals = new AnimalArt[0];
        public ElementArt[] Elements = new ElementArt[0];

        [Header("같이 쓰는 그림")]
        [Tooltip("열린 문에서 바닥으로 비치는 빛(흰색). 색은 문 너머의 맵을 따른다")]
        public Sprite DoorLight;
        [Tooltip("문 너머의 맵마다 빛의 색. StageMap의 차례(실험실, 늪, 사막, 숲, 설산)")]
        public Color[] DoorColors = new Color[0];
        [Tooltip("방을 어둡게 덮을 때 늘려 쓰는 흰 점")]
        public Sprite Dot;
        public Sprite BlessingIcon;
        public Sprite SatietyIcon;

        private static FarewellSceneData _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _loaded = null;

        /// <summary>데이터 에셋. 없으면 경고 한 번 뒤 빈 데이터로 돌아간다 → 장면은 평소 그림만으로 나온다.</summary>
        internal static FarewellSceneData Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<FarewellSceneData>(ResourceName);
            if (_loaded != null) return _loaded;
            Debug.LogWarning("[작별] FarewellSceneData 에셋이 없어 인사 동작과 빛 없이 장면을 보입니다.");
            _loaded = CreateInstance<FarewellSceneData>();
            return _loaded;
        }

        internal AnimalArt Of(PlayerAnimalData animal)
        {
            foreach (AnimalArt art in Animals)
                if (art != null && art.Card != null && art.Card.Animal == animal) return art;
            return new AnimalArt();
        }

        internal ElementArt Of(Element element)
        {
            foreach (ElementArt art in Elements)
                if (art != null && art.Element == element) return art;
            return new ElementArt();
        }

        internal Color DoorColor(StageMap map) =>
            DoorColors.Length > 0 ? DoorColors[Mathf.Clamp((int)map, 0, DoorColors.Length - 1)] : Color.white;

        /// <summary>frames의 index번째 그림. 넘치면 마지막 그림, 비어 있으면 null.</summary>
        internal static Sprite Frame(Sprite[] frames, int index) =>
            frames != null && frames.Length > 0 ? frames[Mathf.Clamp(index, 0, frames.Length - 1)] : null;

        /// <summary>frames의 index번째 그림을 보인다. 0보다 작거나(아직) 그림 수를 넘으면(끝) 숨긴다. loop면 되풀이한다.</summary>
        internal static void Show(SpriteRenderer view, Sprite[] frames, int index, bool loop = false)
        {
            if (loop && index >= 0 && frames.Length > 0) index %= frames.Length;
            view.enabled = index >= 0 && index < frames.Length;
            if (view.enabled) view.sprite = frames[index];
        }
    }
}
