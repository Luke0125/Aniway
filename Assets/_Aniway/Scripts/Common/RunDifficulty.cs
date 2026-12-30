using UnityEngine;

namespace AniWay
{
    /// <summary>이번 판의 적이 얼마나 센지. 기본 모드와 시험 씬에서는 늘 1배이고, 무한 모드에서는 스테이지와 바퀴에 따라 커진다(EndlessRules).
    /// 스테이지 난이도(EnemyDifficulty)와 엘리트 배율에 더 곱한다. 적은 나타날 때 HP 배율을 한 번 읽어 끝까지 쓰고, 플레이어는 맞을 때 피해 배율을 읽는다.</summary>
    internal static class RunDifficulty
    {
        private static int _extraElites;
        private static float _mostElites;

        /// <summary>적과 보스의 최대 HP에 곱하는 배율.</summary>
        internal static float Hp { get; private set; } = 1f;
        /// <summary>플레이어가 받는 피해에 곱하는 배율.</summary>
        internal static float Damage { get; private set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            Hp = Damage = 1f;
            _extraElites = 0;
            _mostElites = 0f;
        }

        /// <summary>스테이지에 들어설 때 판의 흐름(StageLabFlow)이 부른다. 스테이지의 첫 방에는 적이 없어서 늘 적보다 먼저 정해진다.</summary>
        internal static void EnterStage(int stage)
        {
            Clear();
            if (!RunSetup.IsEndless) return;
            EndlessRules rules = EndlessRules.Load();
            int past = EndlessRun.Round - 1;   // 이미 돈 바퀴 수
            float stageHp = rules.StageHp.Length > 0 ? rules.StageHp[Mathf.Clamp(stage - 1, 0, rules.StageHp.Length - 1)] : 1f;
            Hp = stageHp * (1f + rules.HpPerRound * past);
            Damage = 1f + rules.DamagePerRound * past;
            _extraElites = rules.ElitesPerRound * past;
            _mostElites = rules.MostElites;
        }

        /// <summary>한 웨이브의 엘리트 수. 스테이지에 정해진 수에 바퀴마다 늘어난 몫을 더한다. 늘어난 몫은 웨이브의 정해진 비율까지만 채운다.</summary>
        internal static int EliteCount(int stageCount, int waveSize)
        {
            int most = Mathf.Max(stageCount, Mathf.FloorToInt(waveSize * _mostElites));
            return Mathf.Min(stageCount + _extraElites, most);
        }
    }
}
