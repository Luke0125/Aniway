using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace AniWay
{
    // 한 판에서만 필요한 기록을 보관하고 기존 전투 이벤트를 업적 달성으로 연결합니다.
    public sealed class AchievementRun : MonoBehaviour
    {
        static readonly string[] Animals = { "Fox", "Turtle", "Rhino", "Roadrunner", "Platypus", "Cobra" };
        readonly List<(UnityEvent source, UnityAction action)> _listeners = new();
        readonly Dictionary<RoomWaves, int> _purifiedByRoom = new();
        PlayerHealth _health;
        PlayerFarewellController _farewell;
        PlayerBlessings _blessings;
        PlayerPartyController _party;
        BossRoom _firstBoss, _activeBoss;
        int _consumed, _returned, _purified;
        bool _bossHit, _lostAnimal, _developerUsed, _finished;

        internal void Connect(StageLabRoom[] rooms)
        {
            _party = GetComponent<PlayerPartyController>();
            _health = GetComponent<PlayerHealth>();
            _farewell = GetComponent<PlayerFarewellController>();
            _blessings = GetComponent<PlayerBlessings>();
            AchievementUi.Track(this);
            _firstBoss = rooms[StageLabFlow.RoomsPerStage - 1].Boss;
            EnemyHealth.AnyResolved += OnEnemyResolved;
            _health.HitAccepted += OnHit;
            _party.Swapped += OnSwap;
            _farewell.Completed += OnFarewell;
            if (_blessings != null) _blessings.Triggered += OnBlessing;
            foreach (var room in rooms)
            {
                if (room.Boss != null) Listen(room.Boss.OnBossStarted, () => StartBoss(room.Boss));
                if (room.Waves != null) Listen(room.Waves.OnRoomCleared, () => FinishRoom(room.Waves));
            }
        }

        void Listen(UnityEvent source, UnityAction action)
        {
            source.AddListener(action);
            _listeners.Add((source, action));
        }

        void OnDestroy()
        {
            EnemyHealth.AnyResolved -= OnEnemyResolved;
            if (_health != null) _health.HitAccepted -= OnHit;
            if (_party != null) _party.Swapped -= OnSwap;
            if (_farewell != null) _farewell.Completed -= OnFarewell;
            if (_blessings != null) _blessings.Triggered -= OnBlessing;
            foreach (var (source, action) in _listeners) source.RemoveListener(action);
        }

        internal static void Record(GameObject source, AchievementId id)
        {
            if (source != null && source.TryGetComponent(out AchievementRun run)) run.Award(id);
        }

        internal void SaveTo(RunSnapshot run)
        {
            run.PurifiedFoes = _purified;
            run.LostAnimal = _lostAnimal;
            run.DeveloperUsed = _developerUsed;
        }

        /// <summary>이어 가는 판: 지금까지 센 것을 이어받는다. 작별은 먼저 되돌린 작별 기록에서 다시 센다.</summary>
        internal void ContinueRun(RunSnapshot run)
        {
            _purified = run.PurifiedFoes;
            _lostAnimal = run.LostAnimal;
            _developerUsed = run.DeveloperUsed;
            foreach (PlayerFarewellRecord record in _farewell.History) CountFarewell(record.Method);
        }

        internal void EnableDeveloperMode() => _developerUsed = true;
        internal bool DeveloperUsed => _developerUsed;
        /// <summary>결말 장면이 나오는 동안에는 알림을 미뤘다가 결과 창에서 보인다.</summary>
        internal bool HoldToasts { get; set; }
        internal bool CanShowToast => !HoldToasts && (_farewell == null || !_farewell.IsSelecting) &&
            (!TryGetComponent(out PlayerBuffs buffs) || !buffs.IsChoosing);

        void Award(AchievementId id, int value = 1, int bit = 0)
        {
            if (!_developerUsed && !_finished) AchievementProgress.Record(id, value, bit);
        }

        void StartBoss(BossRoom room)
        {
            _activeBoss = room;
            _bossHit = false;
        }

        void OnHit()
        {
            if (_activeBoss != null) _bossHit = true;
        }

        void OnSwap(int previous, int next, bool automatic)
        {
            if (automatic) _lostAnimal = true;
        }

        void OnBlessing() => Award(AchievementId.Warmth);

        void OnEnemyResolved(EnemyHealth enemy, bool purified)
        {
            if (enemy.gameObject.scene != gameObject.scene) return;
            if (enemy.TryGetComponent(out BossBrain boss) && boss.Room != null)
            {
                if (boss.Room == _firstBoss) Award(AchievementId.FirstEscape);
                if (purified) Award(AchievementId.FirstSeed);
                if (_activeBoss == boss.Room)
                {
                    if (!_bossHit) Award(AchievementId.Flawless);
                    _activeBoss = null;
                }
                return;
            }
            if (!purified || enemy.WaveRoom == null) return;
            Award(AchievementId.SavedBreath);
            Award(AchievementId.PurificationDay, ++_purified);
            RoomWaves room = enemy.WaveRoom;
            _purifiedByRoom.TryGetValue(room, out int count);
            _purifiedByRoom[room] = count + 1;
        }

        void FinishRoom(RoomWaves room)
        {
            if (_purifiedByRoom.TryGetValue(room, out int count) && count == room.PlannedEnemyCount)
                Award(AchievementId.PureRoom);
        }

        void OnFarewell(PlayerFarewellRecord record)
        {
            CountFarewell(record.Method);
            int animal = System.Array.IndexOf(Animals, record.AnimalId);
            if (animal >= 0) Award(AchievementId.SixFarewells, bit: 1 << animal);
            if (_consumed == 2) Award(AchievementId.Power);
            if (_returned == 2) Award(AchievementId.Heart);
            if (_consumed == 1 && _returned == 1) Award(AchievementId.CrossedChoice);
        }

        void CountFarewell(PlayerAnimalStatus method)
        {
            if (method == PlayerAnimalStatus.Consumed) _consumed++;
            else _returned++;
        }

        internal void Finish(int seeds, float? elapsedSeconds)
        {
            int ending = seeds == 0 ? 0 : seeds == StageLabFlow.StageCount ? 2 : 1;
            Award((AchievementId)((int)AchievementId.ChangedLand + ending));
            Award(AchievementId.ThreeEndings, bit: 1 << ending);
            if (!_lostAnimal) Award(AchievementId.Unbroken);
            if (elapsedSeconds is >= 0f and <= AchievementCatalog.FastReturnMinutes * 60f)
                Award(AchievementId.FastReturn);
            _finished = true;
        }
    }
}
