using UnityEngine;

namespace AniWay
{
    /// <summary>버프 하나: 화면에 보일 글(이름·효과·대상·분류)과 그림·추천 동물, 바꾸는 수치 종류와 크기.
    /// 카드의 설명 '최대 HP 증가 +20%'는 Effect와 Amount로 만든다 → Inspector에서 수치만 바꿔도 보이는 글과 실제 적용이 어긋나지 않는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/Buffs/Buff", fileName = "Buff_")]
    public class BuffData : ScriptableObject
    {
        private const string NewValueColor = "#FFC84D";   // 카드에서 새로 바뀔 수치의 색

        public string DisplayName = "버프";
        [Tooltip("효과 설명. 수치는 적지 않는다(카드에 Amount로 붙는다). {0}은 받은 횟수로 바뀐다(추가 탄환 {0}발)")]
        public string Effect = "효과";
        [Tooltip("누구에게 걸리는지. 1스테이지 버프는 모두 파티 전체")]
        public string Target = "파티 전체";
        [Tooltip("카드 그림. 비워 두면 카드의 빈 그림 칸 색으로 보인다")]
        public Sprite Icon;
        [Tooltip("카드의 분류(기본공격·스킬·생존)")]
        public BuffCategory Category;
        [Tooltip("잘 맞는 동물(추천). 버프 창에는 지금 파티에서 살아 있는 동물만 보인다")]
        public PlayerAnimalData[] Recommended = new PlayerAnimalData[0];
        public BuffStat Stat;
        [Tooltip("크기. 0.2 = 20%")]
        [Range(0f, 1f)] public float Amount = 0.2f;
        [Min(0)] public int BonusDamage;
        [Min(0f)] public float Radius;
        [Range(0f, 360f)] public float Angle;
        [Min(0f)] public float Cooldown;
        [Tooltip("무한 모드에서 이 버프를 몇 번까지 받을 수 있는지. 기본 모드에서는 이 값과 상관없이 한 번")]
        [Min(1)] public int MostCopies = 5;

        /// <summary>줄이는 버프(재사용 대기·포만감 비용)인지. 카드에 −로 보인다.</summary>
        public bool Lowers => Stat is BuffStat.SkillCooldown or BuffStat.SkillCost or BuffStat.SlowHunger
            or BuffStat.QuickDodge or BuffStat.AlternatingSkills;

        // ── 같은 버프를 여러 번 받았을 때(무한 모드). copies가 1이면 모두 위에 적힌 값 그대로다

        /// <summary>copies번 받았을 때의 크기. 늘리는 버프는 받은 만큼 더하고, 줄이는 버프는 남은 것에서 다시 줄인다(15% 두 번 = 28%)
        /// → 아무리 받아도 0이 되지 않는다. 추가 탄환과 도탄은 한 발의 피해가 그대로이고 발수와 횟수가 늘어난다.</summary>
        internal float AmountAt(int copies)
        {
            if (copies <= 1 || Stat is BuffStat.SplitShot or BuffStat.Ricochet) return Amount;
            if (Lowers) return 1f - Mathf.Pow(1f - Amount, copies);
            float sum = Amount * copies;
            return Stat == BuffStat.OverflowShield ? Mathf.Min(1f, sum) : sum;   // 넘친 포만감보다 많은 보호막은 주지 않는다
        }

        /// <summary>copies번 받았을 때의 고정 수치(피해·회복량·보호막의 최대). 집중 사냥의 이 칸은 '몇 번까지 세는지'라서 늘지 않는다.</summary>
        internal int BonusDamageAt(int copies) => Stat == BuffStat.FocusedHunt ? BonusDamage : BonusDamage * copies;

        /// <summary>효과 + 수치. 예: 최대 HP 증가 +20%</summary>
        public string Description => DescriptionAt(1);
        internal string DescriptionAt(int copies) => Describe(copies, copies);

        /// <summary>이미 owned번 받은 버프를 또 고를 때 카드에 적는 글. 달라지는 수치만 '전 → 후'로 적는다. 예: 최대 HP 증가 +20% → +40%</summary>
        internal string DescriptionOfNext(int owned) => Describe(owned, owned + 1);

        /// <summary>수치만 적은 글. 예: +20%, −15%</summary>
        internal string AmountTextAt(int copies) => Stat switch
        {
            BuffStat.SplitShot or BuffStat.FollowThrough or BuffStat.Ricochet or BuffStat.OverflowShield => $"{AmountAt(copies):0%}",
            BuffStat.ReserveDash => Words.Of("2회"),
            BuffStat.HuntingFlow => Words.Of("초기화"),
            BuffStat.ShieldPulse or BuffStat.VenomBurst or BuffStat.PurificationReward => $"{BonusDamageAt(copies)}",
            _ => $"{(Lowers ? "−" : "+")}{Mathf.RoundToInt(AmountAt(copies) * 100f)}%",
        };

        private string Describe(int from, int to)
        {
            string Change(System.Func<int, string> textAt)
            {
                string before = textAt(from), after = textAt(to);
                return before == after ? after : $"{before} → <color={NewValueColor}>{after}</color>";
            }
            string effect = Words.Of(Effect, Change(copies => $"{copies}")), amount = Change(AmountTextAt);
            return Stat switch
            {
                BuffStat.SplitShot => Words.Of("{0} · 탄 피해 {1}", effect, amount),
                BuffStat.FollowThrough => Words.Of("{0} · 피해 {1} · 범위 {2:0.#}m", effect, amount, Radius),
                BuffStat.HuntingFlow => effect,
                // 큰길달리기새 습성(대시 2연속)과 같이 있으면 연속 3번(PlayerDash.ChainMax)
                BuffStat.ReserveDash => Words.Of("{0} · 최대 {1} · 큰길달리기새 습성과 함께면 3회", effect, amount),
                BuffStat.ShieldPulse => Words.Of("{0} · 피해 {1} · 반경 {2:0.#}m", effect, amount, Radius),
                BuffStat.VenomBurst => Words.Of("{0} · 피해 {1} · 재사용 {2:0.#}초", effect, amount, Cooldown),
                BuffStat.PurificationReward => $"{effect} · HP +{amount}",
                BuffStat.Ricochet => Words.Of("{0} · 피해 {1} · {2:0.#}m", effect, amount, Radius),
                BuffStat.FocusedHunt => Words.Of("{0} · 적중당 {1} · 최대 +{2}", effect, amount,
                    Change(copies => $"{AmountAt(copies) * BonusDamage:0%}")),
                BuffStat.LongThreat => Words.Of("{0} · {1:0.#}m 이상 · 피해 {2}", effect, Radius, amount),
                BuffStat.ClosePressure => Words.Of("{0} · {1:0.#}m · 피해 {2}", effect, Radius, amount),
                BuffStat.OverflowShield => Words.Of("{0} · {1} · 최대 {2} · {3:0.#}초", effect, amount,
                    Change(copies => $"{BonusDamageAt(copies)}"), Cooldown),
                _ => $"{effect} {amount}",
            };
        }

        /// <summary>카드 분류 알약 안의 글자</summary>
        public string CategoryName => Category switch
        {
            BuffCategory.BasicAttack => Words.Of("기본공격"),
            BuffCategory.Skill => Words.Of("스킬"),
            BuffCategory.Survival => Words.Of("생존"),
            _ => "",
        };
    }
}
