using System.Collections.Generic;

namespace AniWay
{
    /// <summary>웨이브 하나에 어떤 적이 몇 마리 나올지 정한다.
    /// 방의 첫 웨이브: 적 3종이 한 마리씩 먼저 들어가고, 나머지는 무작위로 채운다 → 이번 판의 적을 모두 보고 시작한다.
    /// 그다음 웨이브: 처음부터 무작위로 뽑되 한 종은 절반까지만 → '코뿔소 둘과 여우 둘'처럼 판마다 다른 싸움이 된다.
    /// 어느 쪽이든 마지막에 순서를 섞는다(어느 자리에 누가 나올지).</summary>
    public static class WaveComposer
    {
        /// <param name="wave">방의 몇 번째 웨이브인지(0부터)</param>
        public static List<EnemyBrain> Compose(EnemyBrain[] foes, int count, int wave, System.Random rng)
        {
            var enemies = new List<EnemyBrain>(count);
            var made = new int[foes.Length];
            void Add(int kind)
            {
                made[kind]++;
                enemies.Add(foes[kind]);
            }

            if (wave == 0)
                for (int kind = 0; kind < foes.Length && enemies.Count < count; kind++) Add(kind);
            int most = foes.Length > 1 ? (count + 1) / 2 : count;   // 한 종이 차지할 수 있는 수. 다섯 마리면 셋까지
            while (enemies.Count < count)
            {
                int kind = rng.Next(foes.Length);
                if (made[kind] < most) Add(kind);   // 이미 절반을 채운 종이면 다시 뽑는다
            }
            Shuffle(enemies, rng);
            return enemies;
        }

        /// <summary>피셔-예이츠 섞기: 뒤에서부터 한 칸씩, 자기 앞쪽(자기 포함)의 무작위 칸과 맞바꾼다.</summary>
        public static void Shuffle<T>(IList<T> items, System.Random rng)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T swap = items[i];
                items[i] = items[j];
                items[j] = swap;
            }
        }
    }
}
