using UnityEngine;

namespace AniWay
{
    /// <summary>이번 판의 무작위를 정하는 숫자 하나(시드). 적 구성과 나오는 자리·엘리트, 보스의 공격 순서, 버프 후보, 오염 구역의 자리가 여기서 나온다
    /// → 판마다 다르고, 같은 시드를 넣으면 같은 판이 다시 나온다(버그를 다시 볼 때).
    /// 방과 보스는 저마다 정해 둔 번호(Seed 칸)를 이 시드에 섞어 자기 난수를 따로 만든다 → 한 방에서 몇 번을 뽑든 다른 방은 달라지지 않는다.
    /// 판을 시작하지 않은 시험 씬에서는 0이다. 그때는 정해 둔 번호만 써서 늘 같은 결과가 나온다.</summary>
    public static class RunSeed
    {
        private const int Limit = 1000000;   // 여섯 자리까지: Console에서 보고 옮겨 적기 쉽게

        public static int Value { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Value = 0;

        /// <summary>판을 시작할 때 한 번 부른다. fixedSeed가 0이면 새로 뽑고, 아니면 그 시드로 같은 판을 다시 만든다.</summary>
        public static void Begin(int fixedSeed) =>
            Value = fixedSeed > 0 ? fixedSeed : new System.Random().Next(1, Limit);

        /// <summary>판의 한 부분(방·보스·보상)이 쓸 난수. part는 그 부분만의 번호.</summary>
        public static System.Random For(int part) => new System.Random(Value == 0 ? part : Mix(Value, part));

        // System.Random은 시드가 비슷하면 첫 값도 비슷하다 → 두 숫자의 비트를 고르게 뒤섞어 방끼리 닮지 않게 한다
        static int Mix(int seed, int part)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u ^ (uint)part * 0x85EBCA77u;
                h = (h ^ (h >> 15)) * 0x2C1B3C6Du;
                h = (h ^ (h >> 12)) * 0x297A2D39u;
                return (int)(h ^ (h >> 15));
            }
        }
    }
}
