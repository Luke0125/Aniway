using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>무한 모드의 바퀴와 최고 기록. 사막을 넘으면 스테이지 씬을 다시 불러 다음 바퀴를 시작하는데, 씬이 바뀌면 사라지는 것
    /// (떠난 동물, 포만감, 버프, 습성, 축복, 음식, 기록)을 여기에 담아 다음 씬에 건넨다. HP는 보스를 넘을 때 가득 차므로 담지 않는다.
    /// 다음 씬의 StageLabFlow가 한 번 꺼내 쓰면 없어진다 → 다시 하기나 타이틀에서 새로 시작한 판은 늘 1바퀴부터다.</summary>
    internal sealed class EndlessRun
    {
        private const string BestKey = ProgressKey.Prefix + "Endless.BestRooms";

        private static EndlessRun _next;

        /// <summary>지금 몇 바퀴째인지. 기본 모드와 시험 씬에서는 늘 1.</summary>
        internal static int Round { get; private set; } = 1;
        /// <summary>이번 판을 시작하기 전의 최고 기록. 게임 오버 창에서 새 기록인지 볼 때 쓴다.</summary>
        internal static int BestBefore { get; private set; }
        /// <summary>한 판에서 가장 많이 비운 방의 수. 이 컴퓨터에 남는다.</summary>
        internal static int BestRooms => PlayerPrefs.GetInt(BestKey, 0);

        internal int FirstSeed { get; }
        internal int ClearedRooms { get; }
        internal float Seconds { get; }
        internal bool DeveloperUsed { get; }

        private readonly int _round, _slot, _food, _blessings, _killed, _purified;
        private readonly PlayerAnimalStatus[] _statuses = new PlayerAnimalStatus[RunSetup.PartySize];
        private readonly float[] _satiety = new float[RunSetup.PartySize];
        private readonly PlayerTraitKind _traits;
        private readonly List<PlayerFarewellRecord> _farewells;
        private readonly List<BuffData> _buffs;

        private EndlessRun(GameObject player, StageRunResult result, int firstSeed, int clearedRooms, bool developerUsed)
        {
            _round = Round + 1;
            FirstSeed = firstSeed;
            ClearedRooms = clearedRooms;
            DeveloperUsed = developerUsed;
            Seconds = result.ElapsedSeconds ?? 0f;
            _killed = result.Killed;
            _purified = result.Purified;

            var party = player.GetComponent<PlayerPartyController>();
            _slot = party.CurrentSlotIndex;
            for (int i = 0; i < _statuses.Length; i++)
            {
                PlayerAnimalState animal = party.GetState(i);
                if (animal == null) continue;
                _statuses[i] = animal.Status;
                _satiety[i] = animal.Satiety;
            }
            _farewells = new List<PlayerFarewellRecord>(player.GetComponent<PlayerFarewellController>().History);
            _traits = player.GetComponent<PlayerTraits>().InheritedTraits;
            _blessings = player.GetComponent<PlayerBlessings>().Count;
            _buffs = new List<BuffData>(player.GetComponent<PlayerBuffs>().Owned);
            _food = player.GetComponent<PlayerFoodPouch>().Count;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _next = null;
            Round = 1;
            BestBefore = 0;
        }

        /// <summary>스테이지 씬이 시작될 때 한 번 부른다. 이어 가는 판이면 넘겨받은 것을, 새 판이면 null을 돌려준다.</summary>
        internal static EndlessRun Begin()
        {
            EndlessRun carried = _next;
            _next = null;
            Round = carried != null ? carried._round : 1;
            if (carried == null) BestBefore = BestRooms;
            return carried;
        }

        /// <summary>다음 바퀴에 건넬 것을 담는다. 바로 이어서 씬을 다시 불러야 한다.</summary>
        internal static void Carry(GameObject player, StageRunResult result, int firstSeed, int clearedRooms, bool developerUsed) =>
            _next = new EndlessRun(player, result, firstSeed, clearedRooms, developerUsed);

        /// <summary>새 씬의 플레이어에게 돌려준다. 부품들의 Awake 뒤, Start 앞에 불러야 한다(Start가 동물의 모습과 버프 수치를 맞춘다).</summary>
        internal void Restore(GameObject player, StageRunResult result)
        {
            player.GetComponent<PlayerPartyController>().ContinueRun(_statuses, _satiety, _slot);
            player.GetComponent<PlayerFarewellController>().ContinueRun(_farewells);
            player.GetComponent<PlayerTraits>().SetInheritedTraits(_traits);
            player.GetComponent<PlayerBlessings>().ContinueRun(_blessings);
            player.GetComponent<PlayerBuffs>().ContinueRun(_buffs);
            player.GetComponent<PlayerFoodPouch>().ContinueRun(_food);
            result.ContinueRun(_killed, _purified, Seconds);
        }

        internal static void SaveBest(int clearedRooms)
        {
            if (clearedRooms <= BestRooms) return;
            PlayerPrefs.SetInt(BestKey, clearedRooms);
            PlayerPrefs.Save();
        }
    }
}
