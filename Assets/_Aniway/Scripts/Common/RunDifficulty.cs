using UnityEngine;

namespace AniWay
{
    /// <summary>이번 판이 얼마나 어려운지. 기본 모드의 보통과 시험 씬에서는 모두 1배다. 무한 모드에서는 스테이지와 바퀴에 따라(EndlessRules), 기본 모드에서는 고른 난이도에 따라(StoryRules) 달라진다.
    /// 스테이지 난이도(EnemyDifficulty)와 엘리트 배율에 더 곱한다. 적은 나타날 때 HP 배율을 한 번 읽어 끝까지 쓰고, 나머지는 쓰는 순간에 읽는다.</summary>
    internal static class RunDifficulty
    {
        private static int _extraElites;
        private static float _mostElites;

        /// <summary>적과 보스의 최대 HP에 곱하는 배율.</summary>
        internal static float Hp { get; private set; } = 1f;
        /// <summary>플레이어가 받는 피해에 곱하는 배율.</summary>
        internal static float Damage { get; private set; } = 1f;
        /// <summary>보스의 최대 HP에 한 번 더 곱하는 배율.</summary>
        internal static float BossHp { get; private set; } = 1f;
        /// <summary>보스가 공격과 공격 사이에 쉬는 시간을 나누는 값.</summary>
        internal static float BossSpeed { get; private set; } = 1f;
        /// <summary>잡몹의 공격 재사용 대기에 곱하는 배율.</summary>
        internal static float AttackInterval { get; private set; } = 1f;
        /// <summary>적이 남아 있을 때 다음 웨이브를 기다려 주는 시간에 곱하는 배율.</summary>
        internal static float WaveWait { get; private set; } = 1f;
        /// <summary>오염 구역이 늘어나는 빠르기.</summary>
        internal static float ContaminationSpeed { get; private set; } = 1f;
        /// <summary>시간이 지나며 줄어드는 포만감에 곱하는 배율.</summary>
        internal static float Hunger { get; private set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            Hp = Damage = BossHp = BossSpeed = AttackInterval = WaveWait = ContaminationSpeed = Hunger = 1f;
            _extraElites = 0;
            _mostElites = 0f;
        }

        /// <summary>스테이지에 들어설 때 판의 흐름(StageLabFlow)이 부른다. 스테이지의 첫 방에는 적이 없어서 늘 적보다 먼저 정해진다.</summary>
        internal static void EnterStage(int stage)
        {
            Clear();
            if (RunSetup.IsEndless) UseEndless(stage);
            else if (RunSetup.Level != StoryLevel.Normal) UseStory(RunSetup.Level);
        }

        private static void UseEndless(int stage)
        {
            EndlessRules rules = EndlessRules.Load();
            int past = EndlessRun.Round - 1;   // 이미 돈 바퀴 수
            float stageHp = rules.StageHp.Length > 0 ? rules.StageHp[Mathf.Clamp(stage - 1, 0, rules.StageHp.Length - 1)] : 1f;
            Hp = stageHp * Mathf.Pow(rules.HpGrowth, past);
            Damage = Mathf.Pow(rules.DamageGrowth, past);
            _extraElites = rules.ElitesPerRound * past;
            _mostElites = rules.MostElites;
        }

        // 오염 단계의 규칙은 쌓인다
        private static void UseStory(int level)
        {
            StoryRules rules = StoryRules.Load();
            if (level < StoryLevel.Normal) Damage = rules.EasyDamage;
            if (level >= 1) ContaminationSpeed = rules.ContaminationSpeed;
            if (level >= 2) Hunger = rules.Hunger;
            if (level >= 3)
            {
                _extraElites = rules.ExtraElites;
                _mostElites = rules.MostElites;
            }
            if (level >= 4) WaveWait = rules.WaveWait;
            if (level >= 5)
            {
                BossSpeed = rules.BossSpeed;
                BossHp = rules.BossHp;
            }
            if (level >= 6)
            {
                AttackInterval = rules.AttackInterval;
                Damage = rules.Damage;
            }
        }

        /// <summary>한 웨이브의 엘리트 수. 스테이지에 정해진 수에 바퀴나 난이도로 늘어난 몫을 더한다. 늘어난 몫은 웨이브의 정해진 비율까지만 채운다.</summary>
        internal static int EliteCount(int stageCount, int waveSize)
        {
            int most = Mathf.Max(stageCount, Mathf.FloorToInt(waveSize * _mostElites));
            return Mathf.Min(stageCount + _extraElites, most);
        }
    }
}
