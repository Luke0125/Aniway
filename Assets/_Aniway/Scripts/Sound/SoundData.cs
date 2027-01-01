using UnityEngine;
using UnityEngine.Audio;

namespace AniWay
{
    /// <summary>소리 데이터 한 곳: 순간(칸)마다 파일 몇 가지·음량·높이 흔들기·중요도, 보스 공격과 목소리, 배경 음악과 싸울 때 얹는 소리, 믹서 그룹. 모두 시험값이라 Inspector에서 바꾼다.
    /// Resources 폴더에 두어 이름으로 읽는다(SfxPlayer·MusicPlayer·SoundCues). 파일은 메뉴 AniWay → 소리 데이터 만들기가 이름으로 채운다.</summary>
    [CreateAssetMenu(menuName = "AniWay/소리 데이터", fileName = ResourceName)]
    public class SoundData : ScriptableObject
    {
        public const string ResourceName = "SoundData";

        public static SoundData Load() => Resources.Load<SoundData>(ResourceName);

        [Header("믹서 — 설정 창의 효과음·배경 음악 음량을 따른다")]
        public AudioMixerGroup SfxGroup;
        public AudioMixerGroup BgmGroup;

        [Header("배경 음악")]
        public AudioClip MusicTitle;
        public AudioClip MusicLab, MusicSwamp, MusicDesert, MusicForest, MusicSnow, MusicBoss, MusicEnding;
        [Tooltip("싸울 때만 위의 곡에 얹는 소리(북). 위의 곡과 길이가 똑같아야 한다. 비우면 얹지 않는다. 보스 곡은 보스가 격앙한 동안 얹는다")]
        public AudioClip FightLab, FightSwamp, FightDesert, FightForest, FightSnow, FightBoss;
        [Tooltip("배경 음악 기본 크기(효과음보다 작게)")]
        [Range(0f, 1f)] public float MusicVolume = 0.45f;
        [Tooltip("곡을 바꿀 때 엇갈려 바꾸는 시간(초)")]
        [Min(0f)] public float CrossfadeSeconds = 1f;
        [Tooltip("게임 오버 때 음악이 줄어들어 멈추는 시간(초)")]
        [Min(0f)] public float GameOverFadeSeconds = 1.5f;
        [Tooltip("싸움이 시작될 때 얹는 소리가 커지는 시간(초)")]
        [Min(0f)] public float FightInSeconds = 0.8f;
        [Tooltip("싸움이 끝난 뒤 얹은 소리가 빠지는 시간(초)")]
        [Min(0f)] public float FightOutSeconds = 2.5f;

        [Header("규칙")]
        [Tooltip("적에게 준 직접 피해가 이 값 이상이면 '강타' 소리")]
        [Min(1)] public int HeavyHitDamage = 20;
        [Tooltip("정화하는 동안 '똑딱' 소리 간격(초)")]
        [Min(0.05f)] public float PurifyPulseInterval = 0.25f;

        [Tooltip("지금 동물의 HP가 이 비율 아래면 싸우는 동안 심장 소리를 낸다. 0이면 끈다")]
        [Range(0f, 1f)] public float LowHpRatio = 0.25f;
        [Tooltip("심장 소리 간격(초)")]
        [Min(0.3f)] public float LowHpInterval = 1.1f;
        [Tooltip("교대 공격: 들어온 동물의 스킬 소리를 이만큼 작게 낸다")]
        [Range(0f, 1f)] public float SwapAttackVolume = 0.55f;

        [Header("기본 공격")]
        public SoundSlot AttackFox = Jittered(), AttackRhino = Jittered(), AttackCobra = Jittered();
        public SoundSlot AttackTurtle = Jittered(), AttackRoadrunner = Jittered(), AttackPlatypus = Jittered();

        [Header("맞음·처치")]
        public SoundSlot Hit = Jittered();
        [Tooltip("직접 피해가 HeavyHitDamage 이상")]
        public SoundSlot HitHeavy = Jittered();
        public SoundSlot PlayerHurt = new SoundSlot();
        public SoundSlot EnemyDie = new SoundSlot();
        [Tooltip("잡몹이 처음 약해질 때(정화 가능)")]
        public SoundSlot Weaken = new SoundSlot();
        [Tooltip("화상·중독 지속 피해")]
        public SoundSlot DotTick = new SoundSlot { MinGap = 0.15f };

        [Header("이동·교대·예고")]
        public SoundSlot Dash = new SoundSlot();
        [Tooltip("큰길달리기새 습성(대시 2연속)이 있을 때의 대시")]
        public SoundSlot WindStepDash = new SoundSlot();
        public SoundSlot Swap = new SoundSlot();
        [Tooltip("적·보스가 공격 예고를 보이기 시작할 때")]
        public SoundSlot Telegraph = new SoundSlot { MinGap = 0.1f };

        [Header("상성 순간")]
        [Tooltip("껍질에 막힘")]
        public SoundSlot Blocked = new SoundSlot();
        [Tooltip("격앙으로 피해가 줄어든 보스를 직접 때림 — 평소 타격음 대신(껍질 막힘과 같은 소리, 조금 작게)")]
        public SoundSlot BossGuarded = new SoundSlot { Volume = 0.8f, PitchJitter = 0.06f, MinGap = 0.08f };
        [Tooltip("껍질을 뚫음 — 아직 표시가 없어 연결하지 않았다(칸만)")]
        public SoundSlot Pierce = new SoundSlot();
        [Tooltip("감지 파동 마비로 공격 예고가 끊김")]
        public SoundSlot Cancel = new SoundSlot();
        [Tooltip("대지 돌진 속박")]
        public SoundSlot Bind = new SoundSlot();
        [Tooltip("넉백으로 벽에 부딪힘")]
        public SoundSlot WallHit = new SoundSlot();

        [Header("고유 스킬·보호막")]
        public SoundSlot FoxLeap = new SoundSlot(), FoxLand = new SoundSlot();
        public SoundSlot RhinoCharge = new SoundSlot(), RhinoSlam = new SoundSlot();
        public SoundSlot WindGather = new SoundSlot(), PlatypusZap = new SoundSlot();
        public SoundSlot CobraFang = new SoundSlot();
        [Tooltip("독니가 부딪혀 터짐")]
        public SoundSlot CobraPop = new SoundSlot();
        public SoundSlot TurtleShield = new SoundSlot(), ShieldHit = new SoundSlot(), ShieldBreak = new SoundSlot();

        [Header("플레이어 상태·조작")]
        public SoundSlot Heal = new SoundSlot { MinGap = 0.25f };
        [Tooltip("HP가 적을 때의 심장 소리(LowHpRatio·LowHpInterval)")]
        public SoundSlot LowHp = new SoundSlot();
        [Tooltip("Q·E로 스킬을 바꿀 때")]
        public SoundSlot SkillSelect = new SoundSlot();
        [Tooltip("스킬을 눌렀지만 아직 쓸 수 없을 때(재사용 대기·포만감 부족)")]
        public SoundSlot Deny = new SoundSlot { MinGap = 0.2f };

        [Header("정화·음식")]
        public SoundSlot PurifyStart = new SoundSlot(), PurifyPulse = new SoundSlot(), PurifyCancel = new SoundSlot();
        [Tooltip("잡몹 정화 완료·기둥 하나 정화 완료")]
        public SoundSlot Purified = new SoundSlot();
        public SoundSlot Eat = new SoundSlot(), Pickup = new SoundSlot();

        [Header("방·보스·드론")]
        [Tooltip("전투 방·보스 방 문이 닫힐 때 / 나가는 문이 열릴 때")]
        public SoundSlot DoorLock = new SoundSlot(), DoorOpen = new SoundSlot();
        public SoundSlot StageStart = new SoundSlot();
        [Tooltip("웨이브가 시작될 때마다")]
        public SoundSlot WaveStart = new SoundSlot();
        [Tooltip("전투 방의 적을 모두 처리했을 때")]
        public SoundSlot RoomClear = new SoundSlot();
        [Tooltip("잡몹이 나타날 때(여럿이 한꺼번에 나와도 짧은 간격으로 몇 번만)")]
        public SoundSlot EnemyAppear = new SoundSlot { MinGap = 0.09f };
        public SoundSlot BossIntro = new SoundSlot();
        [Tooltip("보스 약해짐(35%)")]
        public SoundSlot BossBreak = new SoundSlot();
        [Tooltip("보스 처치·정화")]
        public SoundSlot BossDown = new SoundSlot();
        public SoundSlot DroneSpawn = new SoundSlot();
        [Tooltip("드론 파괴(쓰러뜨림·보스가 치움)")]
        public SoundSlot Explosion = new SoundSlot();

        [Header("잡몹 공격이 나가는 순간 — 예고 소리와 짝")]
        [Tooltip("할퀴기·뿔 휘두르기·쪼기")]
        public SoundSlot EnemySwing = new SoundSlot();
        [Tooltip("돌진")]
        public SoundSlot EnemyCharge = new SoundSlot();
        [Tooltip("독니·전기 산탄 같은 날아가는 탄")]
        public SoundSlot EnemyShot = new SoundSlot();
        [Tooltip("독액 뿜기")]
        public SoundSlot EnemySpit = new SoundSlot();
        [Tooltip("물방울 던지기")]
        public SoundSlot EnemyThrow = new SoundSlot();
        [Tooltip("범위 공격이 터지는 순간: 불 / 물 / 전기")]
        public SoundSlot EnemyFire = new SoundSlot(), EnemySplash = new SoundSlot(), EnemyZap = new SoundSlot();
        public SoundSlot DroneLaser = new SoundSlot();

        [Header("보스 공격 — 패턴마다 한 칸")]
        public BossAttackSounds[] BossAttacks = new BossAttackSounds[0];
        [Tooltip("보스의 목소리: 싸움이 시작될 때, 약해질 때, 기절할 때")]
        public BossVoiceSounds[] BossVoices = new BossVoiceSounds[0];

        [Header("메뉴")]
        public SoundSlot UiHover = new SoundSlot();
        public SoundSlot UiOpen = new SoundSlot(), UiBack = new SoundSlot();
        [Tooltip("버프·작별·출발처럼 되돌릴 수 없는 선택을 마쳤을 때")]
        public SoundSlot UiConfirm = new SoundSlot();
        public SoundSlot Achievement = new SoundSlot();

        [Header("작별·게임 오버")]
        public SoundSlot Devour = new SoundSlot(), Homecoming = new SoundSlot(), Blessing = new SoundSlot();
        public SoundSlot GameOver = new SoundSlot();

        /// <summary>그 패턴의 소리 묶음. 없으면 null(조용하다).</summary>
        internal BossAttackSounds SoundsOf(BossPatternData pattern)
        {
            if (pattern == null) return null;
            foreach (BossAttackSounds sounds in BossAttacks)
                if (sounds.Pattern == pattern) return sounds;
            return null;
        }

        internal SoundSlot VoiceOf(EnemyData boss) => VoicesOf(boss)?.Voice;
        internal SoundSlot EmergeOf(EnemyData boss) => VoicesOf(boss)?.Emerge;
        internal SoundSlot HabitOf(EnemyData boss) => VoicesOf(boss)?.Habit;
        internal SoundSlot WallHitOf(EnemyData boss) => VoicesOf(boss)?.WallHit;

        private BossVoiceSounds VoicesOf(EnemyData boss)
        {
            foreach (BossVoiceSounds voices in BossVoices)
                if (voices.Boss == boss && boss != null) return voices;
            return null;
        }

        // 자주 나는 소리(기본 공격·맞음)는 높이를 조금씩 흔든다(0.92~1.08)
        static SoundSlot Jittered() => new SoundSlot { PitchJitter = 0.08f };
    }
}
