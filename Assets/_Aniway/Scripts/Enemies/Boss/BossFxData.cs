using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>보스 연출 값 한곳: 몸 색, 35% 순간·격앙·기절·정화·처치 때의 색·시간·크기·글자. 모두 시험값이다(명세서에 없다).
    /// 코드를 고치지 않고 Inspector에서 바꾼다. 보스 데이터(BossData.Fx)가 이 에셋을 가리킨다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 연출 데이터", fileName = "BossFx_Researcher")]
    public class BossFxData : ScriptableObject
    {
        [Header("그림·글꼴·입력")]
        [Tooltip("퍼지는 고리 그림(가운데가 빈 원)")]
        public Sprite RingSprite;
        [Tooltip("꽉 찬 원 그림(오라·덮개·처치 번쩍임)")]
        public Sprite DiscSprite;
        [Tooltip("기절 별 그림(네모를 45° 돌려 마름모로 쓴다). 보스 연출 그림(BossMomentArt)에 별이 있으면 그쪽을 쓴다")]
        public Sprite StarSprite;
        public TMP_FontAsset Font;
        [Tooltip("정화 키 이름을 읽어 올 입력 설정(PlayerControls)")]
        public InputActionAsset Controls;
        public string PurifyAction = "Player/Purify";

        [Header("등장 — 방에 들어온 뒤 싸움이 시작되기 전(움직이지도 맞지도 않는 동안). 보이는 것만 바꾼다")]
        [Tooltip("켜면 땅속에서 솟는다(악어·전갈). 끄면 등을 보이고 서 있다가 돌아선다(연구원)")]
        public bool RisesFromGround;
        [Tooltip("솟는 때(초). 카메라가 보스에 닿는 때(BossEntranceScene)와 맞춘다")]
        [Min(0f)] public float EntranceRiseAt = 0.45f;
        [Tooltip("솟는 순간 터지는 진흙·모래")]
        public FxSlot EntranceBurst = new FxSlot();
        public float EntranceShakeSeconds = 0.25f;
        [Tooltip("흔들림 크기(m)")]
        public float EntranceShakeAmplitude = 0.16f;
        [Tooltip("포효를 시작하는 때(초). 끝나는 때는 무적이 풀리는 때(BossData.IntroSeconds)와 같다. 목소리도 이때 난다")]
        [Min(0f)] public float EntranceRoarAt = 0.8f;
        public float RoarShakeSeconds = 0.55f;
        public float RoarShakeAmplitude = 0.07f;

        [Header("땅속을 드나들 때 발밑에 번지는 색(진하기는 코드가 정한다)")]
        public Color BurrowPoolColor = new Color(0.09f, 0.16f, 0.12f);
        public Color BurrowRippleColor = new Color(0.40f, 0.51f, 0.27f);

        [Header("몸 색 — 오염 색(탁한 초록회색). 상태 효과 색은 이 위에 섞인다")]
        public Color BodyColor = new Color(0.47f, 0.55f, 0.42f);
        [Tooltip("상태 효과의 색을 몸에 섞는 정도(StatusRules의 Tint Strength)에 곱한다. 흰 몸은 줄여야 한다 — 그대로 두면 불이 붙은 흰 곰이 갈색 곰으로 보인다")]
        [Range(0f, 1f)] public float StatusTint = 1f;

        [Header("35% 순간(1초 무적 전환)")]
        [Tooltip("무적인 동안 흰 덮개가 이 간격(초)으로 켜졌다 꺼진다. 0.17보다 짧으면 1초에 3번 넘게 번쩍여 빛에 민감한 사람에게 위험하다")]
        [Min(0.17f)] public float FlashBlinkSeconds = 0.17f;
        public Color FlashColor = new Color(1f, 1f, 1f, 0.85f);
        public float WeakenShakeSeconds = 0.35f;
        [Tooltip("흔들림 크기(m)")]
        public float WeakenShakeAmplitude = 0.25f;
        public Color WeakenColor = new Color(0.8f, 0.45f, 1f);
        [Tooltip("퍼지는 고리의 끝 반지름(m)")]
        public float WeakenRingRadius = 3f;
        public string WeakenText = "약해짐!";

        [Header("격앙 — 붉은 몸 둘레와 방어 강화")]
        [Tooltip("격앙 중 보스 오른쪽 위에 표시하는 방어 강화 그림")]
        public Sprite DefenseBadge;
        [Tooltip("몸 둘레를 두르는 밝은 줄과 불티의 색")]
        public Color AuraColor = new Color(1f, 0.34f, 0.2f, 0.6f);
        [Tooltip("맥박이 커질 때 바깥에 더해지는 어두운 줄의 색")]
        public Color AuraEdgeColor = new Color(0.47f, 0.06f, 0.11f);
        [Tooltip("1초에 몇 번 맥박치는지")]
        public float AuraPulsePerSecond = 1f;
        [Tooltip("몸 뒤 원의 크기(작을 때·클 때). 실루엣 재질(HitFxData)이 없어 둘레를 못 그릴 때만 쓴다")]
        public float AuraScaleMin = 1.15f;
        public float AuraScaleMax = 1.35f;
        [Tooltip("작아졌을 때의 진하기(커졌을 때를 1로 본 비율)")]
        [Range(0f, 1f)] public float AuraMinAlpha = 0.5f;

        [Header("기둥")]
        public Color PillarAppearColor = new Color(0.62f, 0.3f, 0.85f);
        public Color PillarDoneColor = new Color(0.6f, 0.9f, 1f);
        public float PillarRingRadius = 1.5f;
        [Tooltip("{0} 자리에 정화 키 이름이 들어간다")]
        public string PillarPrompt = "[{0}] 정화";
        [Tooltip("기둥 밑둥에서 안내 글자까지의 높이(m). 유리관 바로 아래에 두어 깨끗해지는 모습을 가리지 않는다")]
        public float PillarPromptHeight = 0.45f;
        [Tooltip("기둥 안내 글자 크기(TextMeshPro 크기 — 10이면 약 1m)")]
        public float PillarPromptSize = 3.2f;

        [Header("영구 기절")]
        [Tooltip("기절한 몸 위의 회색 덮개")]
        public Color StunTint = new Color(0.55f, 0.55f, 0.6f, 0.5f);
        public Color StarColor = new Color(1f, 0.88f, 0.3f);
        public int StarCount = 3;
        [Tooltip("별 한 변(m)")]
        public float StarSize = 0.22f;
        [Tooltip("별이 도는 원의 반지름(m)")]
        public float StarOrbitRadius = 0.55f;
        [Tooltip("1초에 몇 바퀴 도는지")]
        public float StarTurnsPerSecond = 0.7f;
        [Tooltip("도는 원의 세로를 이 비율로 눌러 위에서 비스듬히 본 모양으로")]
        [Range(0.1f, 1f)] public float StarOrbitFlatten = 0.35f;
        [Tooltip("몸 가장자리에서 별까지의 높이(m)")]
        public float StarHeight = 0.3f;
        [Tooltip("쓰러진 머리 위로 별을 옮기는 거리(m). x는 보는 쪽이 +")]
        public Vector2 StarOffset;
        public float StunShakeSeconds = 0.25f;
        public float StunShakeAmplitude = 0.15f;
        public float StunRingRadius = 2f;
        public string StunText = "기절";
        [Tooltip("{0} 자리에 정화 키 이름이 들어간다")]
        public string BodyPrompt = "[{0}] 길게 눌러 정화";

        [Header("정화 중·정화 완료")]
        [Tooltip("{0} 자리에 진행도(%)가 들어간다")]
        public string PurifyingText = "정화 중 {0}%";
        [Tooltip("정화가 끝나 갈수록 덮개가 이 색이 된다(기둥과 같은 하늘색)")]
        public Color CleanColor = new Color(0.6f, 0.9f, 1f, 0.85f);
        public string PurifiedText = "정화 완료";
        public float PurifiedShakeSeconds = 0.25f;
        public float PurifiedShakeAmplitude = 0.15f;

        [Header("처치")]
        public Color KilledColor = new Color(0.8f, 0.45f, 1f);
        public Color KilledFlashColor = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("처치 순간 흰 원의 크기(몸 반지름에 곱함)와 시간(초)")]
        public float KilledFlashScale = 1.6f;
        public float KilledFlashSeconds = 0.25f;
        public string KilledText = "처치";
        public float KilledShakeSeconds = 0.5f;
        public float KilledShakeAmplitude = 0.4f;

        [Header("마무리 공통")]
        public int FinishRingCount = 2;
        [Tooltip("고리끼리의 시작 간격(초)")]
        public float FinishRingGap = 0.15f;
        public float FinishRingRadius = 4f;
        [Tooltip("고리가 다 퍼지는 시간(초)")]
        public float RingSeconds = 0.6f;

        [Header("글자")]
        [Tooltip("글자 크기(TextMeshPro 크기 — 10이면 약 1m)")]
        public float TextSize = 4.5f;
        public Color TextColor = Color.white;
        [Tooltip("몸 가장자리에서 안내 글자까지의 높이(m)")]
        public float TextHeight = 1.1f;
        [Tooltip("몸 가장자리에서 잠깐 뜨는 글자까지의 높이(m)")]
        public float PopupHeight = 0.55f;
        [Tooltip("잠깐 뜨는 글자(약해짐!·처치·정화 완료)가 보이는 시간(초)과 떠오르는 높이(m)")]
        public float PopupSeconds = 1.5f;
        public float PopupRise = 0.6f;

        /// <summary>확인한 조작키에서 정화 안내에 사용할 이름을 읽습니다.</summary>
        public string PurifyKeyName()
        {
            string path = HudKeyLabel.BindingPath(Controls, PurifyAction);
            return path == null ? Words.Of("미지정") : InputControlPath.ToHumanReadableString(path,
                InputControlPath.HumanReadableStringOptions.OmitDevice);
        }
    }
}
