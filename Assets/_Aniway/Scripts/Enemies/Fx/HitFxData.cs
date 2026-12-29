using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>한 번 맞을 때의 세기: 얼마나 멈추고, 카메라와 맞은 몸이 얼마나 밀리나.</summary>
    [Serializable]
    public struct HitImpact
    {
        [Tooltip("게임이 멈추는 시간(초, 실제 시간). 0이면 멈추지 않는다")]
        [Min(0f)] public float Stop;
        [Tooltip("앞 멈춤이 끝나고 이만큼(초) 지나야 다시 멈춘다 — 빠른 연타가 끊겨 보이지 않게")]
        [Min(0f)] public float Gap;
        [Tooltip("카메라가 때린 쪽으로 밀리는 거리(m). 그림 1픽셀 = 1/48m = 약 0.02m")]
        [Min(0f)] public float Kick;
        [Tooltip("맞은 몸 그림이 때린 쪽 반대로 밀리는 거리(m)")]
        [Min(0f)] public float Recoil;
    }

    /// <summary>맞음 연출 값 한곳(적·플레이어 공통): 흰 실루엣 재질, 번쩍임 색·시간, 찌그러뜨림 비율·시간,
    /// 때리는 순간의 멈춤·카메라 밀림·몸 밀림, 맞은 자리의 불꽃. 모두 시험값이다(명세서에 없다).
    /// Resources 폴더(ScriptableObjects/Enemies/Resources)에 두고 코드가 이름으로 읽는다 → 씬·프리팹에 연결하지 않아도 된다.
    /// 메뉴 'AniWay → 맞음 연출 입히기'가 만든다. 코드를 고치지 않고 Inspector에서 바꾼다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/맞음 연출 데이터", fileName = ResourceName)]
    public class HitFxData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "HitFxData";

        [Tooltip("흰 실루엣 재질(SpriteFlash). 번쩍임이 안 보이면 SpriteFlash_Fallback으로 바꾼다. 비우면 번쩍임 없이 찌그러뜨림만 하고, 보스 덮개는 예전 둥근 원으로 그린다")]
        public Material FlashMaterial;

        [Header("맞음 — 적은 직접 피해·껍질 피해에만(상태 효과 틱에는 하지 않는다), 플레이어는 맞았을 때(무적이면 안 맞음)")]
        public Color FlashColor = new Color(1f, 1f, 1f, 0.9f);
        [Tooltip("번쩍임이 사라지는 시간(초)")]
        public float FlashSeconds = 0.08f;
        [Tooltip("맞은 순간의 크기 비율(가로, 세로). 1보다 크면 늘어나고 작으면 줄어든다")]
        public Vector2 Squash = new Vector2(1.15f, 0.85f);
        [Tooltip("원래 크기로 돌아오는 시간(초)")]
        public float SquashSeconds = 0.12f;

        [Header("때리는 순간 — 플레이어가 직접 때린 피해에만(화상·중독 같은 지속 피해는 멈추지도 밀리지도 않는다)")]
        [Tooltip("보통 공격")]
        public HitImpact Light = new HitImpact { Stop = 0.03f, Gap = 0.3f, Kick = 0.02f, Recoil = 0.05f };
        [Tooltip("센 공격(피해가 HeavyDamage 이상)")]
        public HitImpact Heavy = new HitImpact { Stop = 0.06f, Gap = 0.1f, Kick = 0.05f, Recoil = 0.09f };
        [Tooltip("이번 공격으로 정화할 수 있게 됐다(처음 약해짐)")]
        public HitImpact Weaken = new HitImpact { Stop = 0.09f, Kick = 0.05f, Recoil = 0.09f };
        [Tooltip("이번 공격으로 쓰러졌다")]
        public HitImpact Kill = new HitImpact { Stop = 0.08f, Kick = 0.06f, Recoil = 0.12f };
        [Min(1)] public int HeavyDamage = 20;
        [Tooltip("플레이어에서 이보다 먼(m) 적을 맞히면(날아간 공격) 멈춤과 카메라 밀림이 없다")]
        [Min(0f)] public float Reach = 3.2f;
        [Tooltip("카메라가 밀렸다 돌아오는 시간(초)")]
        public float KickSeconds = 0.14f;
        [Tooltip("몸 그림이 밀렸다 돌아오는 시간(초)")]
        public float RecoilSeconds = 0.13f;
        [Tooltip("보스 몸이 밀리는 정도(잡몹 = 1). 무거워 보이게 작게 둔다")]
        [Range(0f, 1f)] public float BossRecoil = 0.4f;

        [Header("플레이어가 맞아 HP가 줄었을 때 — 멈춤(초)·화면 떨림(초, m)")]
        public float HurtStop = 0.07f;
        public float HurtShakeSeconds = 0.2f;
        public float HurtShake = 0.06f;
        [Tooltip("이번에 맞아 그 동물이 쓰러졌을 때의 멈춤")]
        public float DownStop = 0.14f;
        public float DownShake = 0.11f;

        [Header("맞은 자리의 불꽃 — 공격 속성 순서(0 없음, 1 불, 2 물, 3 땅, 4 바람, 5 전기, 6 독). 빈 칸은 그 동물의 적중 그림이 따로 있다")]
        public FxSlot[] Sparks = new FxSlot[0];
        [Tooltip("센 공격·약해짐·처치일 때")]
        public FxSlot[] HeavySparks = new FxSlot[0];
        [Tooltip("같이 튀는 파편 수(보통 · 센 공격)")]
        [Range(0, 20)] public int LightBits = 4;
        [Range(0, 20)] public int HeavyBits = 9;

        /// <summary>공격 속성에 맞는 불꽃 칸. 없으면 null.</summary>
        internal FxSlot SparkOf(Element element, bool heavy)
        {
            FxSlot[] slots = heavy ? HeavySparks : Sparks;
            int index = (int)element;
            return slots != null && index >= 0 && index < slots.Length ? slots[index] : null;
        }

        /// <summary>Resources 폴더에서 이름으로 읽는다. 없으면 null. Unity가 한 번 읽은 에셋은 기억해 두므로 여러 번 불러도 같은 것이 온다.</summary>
        public static HitFxData Load() => Resources.Load<HitFxData>(ResourceName);
    }
}
