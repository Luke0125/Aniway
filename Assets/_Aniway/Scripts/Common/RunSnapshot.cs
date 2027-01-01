using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AniWay
{
    /// <summary>한 판의 지금 모습: 모드와 동물, 어느 방까지 왔는지, 동물의 상태와 얻은 것, 기록.
    /// 무한 모드의 다음 바퀴로 넘어갈 때와 판을 저장할 때(RunSave) 같은 것을 쓴다. 싸움 사이에만 만들므로 싸우는 동안의 것(적, 대기 시간, 보호막)은 담지 않는다.
    /// 다음에 열리는 스테이지 씬이 한 번 꺼내 쓰면 없어진다 → 다시 하기나 타이틀에서 새로 시작한 판은 늘 처음부터다.
    /// JSON으로 적으므로 칸은 모두 public이다. 칸의 뜻이 바뀌면 CurrentVersion을 올린다(번호가 다른 파일은 이어 할 수 없다).</summary>
    [Serializable]
    internal sealed class RunSnapshot
    {
        internal const int CurrentVersion = 1;
        private const int Full = 9999;   // 가득. 이어받는 쪽이 그 동물의 최대치로 자른다

        [Serializable]
        internal struct Farewell
        {
            public int Stage, Slot;
            public string Animal;
            public PlayerAnimalStatus Method;

            internal Farewell(PlayerFarewellRecord record)
            {
                Stage = record.Stage;
                Slot = record.SlotIndex;
                Animal = record.AnimalId;
                Method = record.Method;
            }

            internal PlayerFarewellRecord ToRecord() => new PlayerFarewellRecord(Stage, Slot, Animal, Method);
        }

        [Serializable]
        internal struct Drop
        {
            public Vector2 Position;
            public bool Purified;
        }

        public int Version;
        public RunMode Mode;
        public int Level;              // 기본 모드의 난이도(StoryLevel). 난이도가 없던 때의 파일에는 이 칸이 없어서 0 = 보통이 된다
        public string[] Party, Foes;   // 동물의 AnimalId. 파티는 고른 순서(번호키 1·2·3)

        public int[] Maps;             // 스테이지마다 나오는 맵(StageMap). 이 칸이 없던 때의 파일에서는 비어 있고, 그때는 첫 맵들이다
        public int FirstSeed, Round, BestBefore;
        public int Room;               // 이어서 시작할 방(0부터). 이 방까지는 모두 지나온 방이다
        public int RewardRoom;         // 비웠지만 아직 보상을 고르지 않은 방(무한 모드). 없으면 -1
        public int FinishedStage;      // 보스 방의 보상과 작별까지 마친 스테이지
        public bool[] BossPurified;    // 스테이지마다 보스를 정화로 넘었는지
        public bool SwampTipShown, DeveloperUsed;

        public int Slot;
        public PlayerAnimalStatus[] Statuses;
        public int[] Hp;
        public float[] Satiety;
        public Farewell[] Farewells;       // 이번 바퀴의 작별
        public Farewell[] PastFarewells;   // 지난 바퀴의 작별(무한 모드). 동물은 돌아왔지만 이어받은 것은 남아 있다. 이 칸이 없던 때의 파일에서는 비어 있다
        public int[] Reunited;             // 이번 바퀴에 돌아온 동물의 칸. 첫 방에서 합류하는 모습(StageReunion)에만 쓴다
        public PlayerTraitKind Traits;
        public int Blessings, Food;
        public string[] Buffs;         // 버프 에셋의 이름. 얻은 순서
        public Drop[] Drops;           // 바닥에 남은 음식

        public int Killed, Purified, ClearedRooms;
        public float Seconds, RoundStartedAt;
        public int PurifiedFoes;       // 업적용: 이번 판에 정화한 잡몹
        public bool LostAnimal;        // 업적용: 쓰러진 동물이 있었는지

        private static RunSnapshot _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _next = null;

        /// <summary>다음에 열릴 스테이지 씬에 건넨다. 바로 이어서 씬을 불러야 한다.</summary>
        internal void HandOver() => _next = this;

        /// <summary>스테이지 씬이 시작될 때 한 번 꺼낸다. 새 판이면 null.</summary>
        internal static RunSnapshot Take()
        {
            RunSnapshot run = _next;
            _next = null;
            return run;
        }

        /// <summary>플레이어가 가진 것과 기록을 담는다. 방과 진행은 StageLabFlow가 채운다.</summary>
        internal static RunSnapshot Of(GameObject player, StageRunResult result)
        {
            var party = player.GetComponent<PlayerPartyController>();
            var farewell = player.GetComponent<PlayerFarewellController>();
            var pouch = player.GetComponent<PlayerFoodPouch>();
            PlayerAnimalState[] animals = Enumerable.Range(0, RunSetup.PartySize).Select(party.GetState).ToArray();
            return new RunSnapshot
            {
                Version = CurrentVersion,
                Mode = RunSetup.Mode,
                Level = RunSetup.Level,
                Party = RunSetup.Party.Select(animal => animal.AnimalId).ToArray(),
                Foes = RunSetup.Foes.Select(animal => animal.AnimalId).ToArray(),
                Maps = StageRoute.ToSave(),
                Round = EndlessRun.Round,
                BestBefore = EndlessRun.BestBefore,
                Slot = party.CurrentSlotIndex,
                Statuses = animals.Select(animal => animal?.Status ?? PlayerAnimalStatus.Available).ToArray(),
                Hp = animals.Select(animal => animal?.Hp ?? 0).ToArray(),
                Satiety = animals.Select(animal => animal?.Satiety ?? 0f).ToArray(),
                Farewells = farewell.History.Select(record => new Farewell(record)).ToArray(),
                PastFarewells = farewell.Gifts.Take(farewell.Gifts.Count - farewell.History.Count)
                    .Select(record => new Farewell(record)).ToArray(),
                Traits = player.GetComponent<PlayerTraits>().InheritedTraits,
                Blessings = player.GetComponent<PlayerBlessings>().Count,
                Buffs = player.GetComponent<PlayerBuffs>().Owned
                    .SelectMany(buff => Enumerable.Repeat(buff.Data.name, buff.Count)).ToArray(),
                Food = pouch.Count,
                Drops = pouch.Drops.ToArray(),
                Killed = result.Killed,
                Purified = result.Purified,
                Seconds = result.ElapsedSeconds ?? 0f,
            };
        }

        /// <summary>새 씬의 플레이어에게 돌려준다. 부품들의 Awake 뒤, Start 앞에 불러야 한다(Start가 동물의 모습과 버프 수치를 맞춘다).
        /// HP와 바닥의 음식은 그 뒤에 StageLabFlow가 마저 맞춘다.</summary>
        internal void Restore(GameObject player, StageRunResult result)
        {
            player.GetComponent<PlayerPartyController>().ContinueRun(Statuses, Satiety, Slot);
            player.GetComponent<PlayerFarewellController>().ContinueRun(Records(Farewells), Records(PastFarewells));
            player.GetComponent<PlayerTraits>().SetInheritedTraits(Traits);
            player.GetComponent<PlayerBlessings>().ContinueRun(Blessings);
            player.GetComponent<PlayerBuffs>().ContinueRun(Buffs);
            player.GetComponent<PlayerFoodPouch>().ContinueRun(Food);
            result.ContinueRun(Killed, Purified, Seconds);
        }

        private static PlayerFarewellRecord[] Records(Farewell[] farewells) =>
            farewells == null ? Array.Empty<PlayerFarewellRecord>() : farewells.Select(farewell => farewell.ToRecord()).ToArray();

        /// <summary>무한 모드: 얻은 것과 기록은 그대로 들고 다음 바퀴의 첫 방에서 시작하게 고친다.
        /// 떠난 동물은 HP와 포만감이 가득 찬 모습으로 돌아온다. 그 동물에게서 이어받은 스킬·습성·축복은 그대로 남는다.</summary>
        internal RunSnapshot ForNextRound()
        {
            Reunited = Farewells.Select(farewell => farewell.Slot).ToArray();
            for (int i = 0; i < Statuses.Length; i++)
            {
                if (Statuses[i] == PlayerAnimalStatus.Available) continue;
                Statuses[i] = PlayerAnimalStatus.Available;
                Hp[i] = Full;
                Satiety[i] = Full;
            }
            PastFarewells = PastFarewells == null ? Farewells : PastFarewells.Concat(Farewells).ToArray();
            Farewells = Array.Empty<Farewell>();
            Maps = StageRoute.NextRound();
            Round++;
            Room = 0;
            RewardRoom = -1;
            FinishedStage = 0;
            BossPurified = new bool[StageLabFlow.StageCount];
            Drops = Array.Empty<Drop>();
            RoundStartedAt = Seconds;
            SwampTipShown = true;   // 늪의 안내는 첫 바퀴에서 봤다
            return this;
        }

        /// <summary>파일에서 읽은 판을 이어 해도 되는지. 깨진 파일이나 다른 버전의 파일로 시작해 게임이 멈추는 일을 막는다.</summary>
        internal bool IsUsable()
        {
            const int size = RunSetup.PartySize;
            if (Version != CurrentVersion || Party?.Length != size || Foes?.Length != size ||
                Party.Concat(Foes).Distinct().Count() != size * 2 ||
                Statuses?.Length != size || Hp?.Length != size || Satiety?.Length != size || BossPurified?.Length != StageLabFlow.StageCount ||
                Farewells == null || Buffs == null || Drops == null || !StageRoute.IsUsable(Maps)) return false;
            int rooms = StageLabFlow.StageCount * StageLabFlow.RoomsPerStage;
            if (Level < StoryLevel.Easy || Level > StoryLevel.Last || Round < 1 || Room < 0 || Room >= rooms || RewardRoom < -1 || RewardRoom > Room) return false;
            // 다음 스테이지에 들어섰으면 앞 스테이지는 마친 것이고, 넘지 않은 보스의 스테이지를 마칠 수는 없다
            if (FinishedStage < Room / StageLabFlow.RoomsPerStage || FinishedStage > (Room + 1) / StageLabFlow.RoomsPerStage) return false;
            return Statuses.Where((status, i) => status == PlayerAnimalStatus.Available && Hp[i] > 0).Any();
        }
    }
}
