using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>세계 쪽 소리: 적 맞음·강타·막힘·벽 충돌·지속 피해·약해짐·처치·정화 완료 · 공격 예고 · 드론 소환·폭발 ·
    /// 보스(등장·목소리·약해짐·쓰러짐, 기둥 정화) · 문 잠김·열림 · 웨이브·방 클리어 · 스테이지 시작 · HP가 적을 때 심장 소리. 적의 공용 알림(EnemyHealth·AttackTelegraph)과
    /// 지금 방의 보스 방 알림을 듣고, 알림이 없는 것(적 등장·웨이브·문 열림·기둥·스테이지 번호)은 매 프레임 본다. 플레이어가 없는 씬에서도 적 소리는 난다.</summary>
    public sealed class WorldSoundCues : SoundCuePart
    {
        readonly HashSet<EnemyHealth> _weakened = new HashSet<EnemyHealth>();   // 약해짐 소리는 적마다 한 번
        readonly HashSet<EnemyBrain> _seen = new HashSet<EnemyBrain>();         // 이미 본 적(드론 등장 소리는 처음 볼 때 한 번)
        StageLabFlow _flow;
        int _stage;
        BossRoom _room;
        StageLabExit _exit;
        bool _exitOpen;
        int _pillarsDone;
        bool _bossPurifying;
        float _nextPulse;
        RoomWaves _waves;       // 지금 방의 웨이브(전투 방이 아니면 null)
        int _wavesStarted;
        bool _wavesCleared;
        PlayerHealth _health;   // 플레이어가 없는 씬이면 null
        float _nextHeartbeat;

        protected override void OnWatch(GameObject player)
        {
            EnemyHealth.AnyDamageReported += OnDamage;
            EnemyHealth.AnyResolved += OnResolved;
            AttackTelegraph.AnyShown += OnTelegraph;
            UndoLater(() =>
            {
                EnemyHealth.AnyDamageReported -= OnDamage;
                EnemyHealth.AnyResolved -= OnResolved;
                AttackTelegraph.AnyShown -= OnTelegraph;
            });
            _weakened.Clear();
            _seen.Clear();
            _flow = FindAnyObjectByType<StageLabFlow>();
            if (_flow != null)
            {
                StageLabFlow flow = _flow;
                System.Action joined = () => Play(Data.Blessing);   // 무한 모드: 돌아온 동물의 빛이 닿아 합류하는 순간
                flow.EndingReached += OnEnding;
                flow.CompanionJoined += joined;
                UndoLater(() =>
                {
                    flow.EndingReached -= OnEnding;
                    flow.CompanionJoined -= joined;
                });
            }
            _health = player != null ? player.GetComponent<PlayerHealth>() : null;
            _nextHeartbeat = 0f;
            _stage = 0;
        }

        protected override void OnUnwatch()
        {
            WatchRoom(null);
            _flow = null;
            _exit = null;
            _waves = null;
            _health = null;
        }

        void OnDamage(EnemyDamageReport report)
        {
            Vector2 at = report.Enemy != null ? (Vector2)report.Enemy.transform.position : Vector2.zero;
            switch (report.Type)
            {
                case EnemyDamageReport.Kind.Guarded: PlayAt(Data.Blocked, at); break;
                case EnemyDamageReport.Kind.Direct:
                    // 격앙 보스가 줄여 받으면 평소 타격음 대신 막힘 소리(작게·짧게 몰리면 한 번)
                    if (BossDefense.Reduced(report)) PlayAt(Data.BossGuarded, at);
                    else if (report.Amount > 0) PlayAt(report.Amount >= Data.HeavyHitDamage ? Data.HitHeavy : Data.Hit, at);
                    break;
                default: PlayAt(report.Cause == StatusEffect.Knockback ? Data.WallHit : Data.DotTick, at); break;
            }
            // 처음 35% 아래로 내려간 순간(보스도 같은 소리). 보스는 1초 뒤 기둥이 생길 때 보스 방 알림이 boss_break를 따로 낸다
            if (report.Weakened && _weakened.Add(report.Enemy)) PlayAt(Data.Weaken, at);
        }

        void OnResolved(EnemyHealth enemy, bool purified)
        {
            if (enemy == null || enemy.GetComponent<BossBrain>() != null) return;   // 보스는 보스 방 알림이 맡는다
            Vector2 at = enemy.transform.position;
            if (enemy.GetComponent<GuardDroneVisual>() != null) PlayAt(Data.Explosion, at);
            else PlayAt(purified ? Data.Purified : Data.EnemyDie, at);
        }

        // 결말: 빛이 친구에게 닿으면 축복 소리, 집이 깨어나면 귀향 소리
        void OnEnding(StageEndingCutscene.Moment moment) =>
            Play(moment == StageEndingCutscene.Moment.Awakening ? Data.Homecoming : Data.Blessing);

        void OnTelegraph(AttackTelegraph telegraph) => PlayAt(Data.Telegraph, telegraph.transform.position);

        void LateUpdate()
        {
            if (!Watching) return;
            PollNewEnemies();
            if (_flow == null) return;
            int stage = _flow.StageNumber;
            if (stage != _stage && Time.timeScale > 0f && !SceneFader.IsBusy)
            {
                Play(Data.StageStart);   // 스테이지 이름(StageTitle)이 뜰 때: 화면이 밝아지고 안내 창이 닫힌 뒤
                _stage = stage;
            }
            StageLabRoom room = _flow.CurrentRoom;
            bool bossRoom = room != null && room.Boss != null;
            WatchRoom(bossRoom ? room.Boss : null);
            PollExit(room != null ? room.Exit : null);
            PollWaves(room != null ? room.Waves : null);
            PollBoss();
            PollHeartbeat();
        }

        // 새로 나타난 적: 잡몹은 '나타남', 경비 드론은 '소환' 소리. 드론은 보스가 한꺼번에 치울 때(Removed)의 '폭발'도 건다
        void PollNewEnemies()
        {
            foreach (EnemyBrain brain in EnemyBrain.All)
            {
                if (!_seen.Add(brain)) continue;
                Vector2 at = brain.transform.position;
                if (brain.GetComponent<GuardDroneVisual>() == null)
                {
                    PlayAt(Data.EnemyAppear, at);
                    continue;
                }
                PlayAt(Data.DroneSpawn, at);
                brain.GetComponent<EnemyHealth>().Removed += () => PlayAt(Data.Explosion, brain != null ? (Vector2)brain.transform.position : at);
            }
        }

        // 전투 방: 첫 웨이브가 시작되면 '문 잠김', 웨이브마다 '웨이브 시작', 모두 처리하면 '방 클리어'
        void PollWaves(RoomWaves waves)
        {
            if (waves != _waves)
            {
                _waves = waves;
                _wavesCleared = waves != null && waves.IsCleared;
                _wavesStarted = _wavesCleared ? waves.StartedWaves : 0;   // 들어온 그 프레임에 시작했어도 놓치지 않는다
            }
            if (waves == null) return;
            if (waves.StartedWaves > _wavesStarted)
            {
                if (_wavesStarted == 0) Play(Data.DoorLock);
                Play(Data.WaveStart);
                _wavesStarted = waves.StartedWaves;
            }
            if (waves.IsCleared && !_wavesCleared) Play(Data.RoomClear);
            _wavesCleared = waves.IsCleared;
        }

        // 싸우는 동안 지금 동물의 HP가 적으면 심장 소리. 적이 없는 곳과 멈춘 동안에는 내지 않는다
        void PollHeartbeat()
        {
            if (_health == null || Time.timeScale <= 0f || Time.time < _nextHeartbeat) return;
            bool fighting = (_waves != null && _waves.IsStarted && !_waves.IsCleared) ||
                (_room != null && _room.Boss != null && _room.Boss.Health.IsAlive);
            if (!fighting || !_health.IsAlive || _health.Hp > _health.MaxHp * Data.LowHpRatio) return;
            Play(Data.LowHp);
            _nextHeartbeat = Time.time + Data.LowHpInterval;
        }

        // 나가는 문: 문 그림이 닫힘 → 열림이 되면(방의 적이나 보스를 다 처리한 뒤) '문 열림'. 방이 바뀐 첫 프레임은 지금 상태만 기억한다
        void PollExit(StageLabExit exit)
        {
            if (exit != _exit)
            {
                _exit = exit;
                _exitOpen = exit != null && exit.LooksOpen;
                return;
            }
            if (exit == null || exit.LooksOpen == _exitOpen) return;
            _exitOpen = exit.LooksOpen;
            if (_exitOpen) Play(Data.DoorOpen);
        }

        // 방이 바뀌면 그 방의 보스 알림을 듣는다: 시작(등장 + 문 잠김) · 약해짐 · 처치·정화
        void WatchRoom(BossRoom room)
        {
            if (room == _room) return;
            if (_room != null)
            {
                _room.OnBossStarted.RemoveListener(OnBossStarted);
                _room.OnBossWeakened.RemoveListener(OnBossWeakened);
                _room.OnBossStunned.RemoveListener(OnBossStunned);
                _room.OnBossKilled.RemoveListener(OnBossDown);
                _room.OnBossPurified.RemoveListener(OnBossDown);
            }
            _room = room;
            _pillarsDone = 0;
            _bossPurifying = false;
            if (room == null) return;
            room.OnBossStarted.AddListener(OnBossStarted);
            room.OnBossWeakened.AddListener(OnBossWeakened);
            room.OnBossStunned.AddListener(OnBossStunned);
            room.OnBossKilled.AddListener(OnBossDown);
            room.OnBossPurified.AddListener(OnBossDown);
            if (room.Boss != null) OnBossStarted();   // 방에 들어온 그 프레임에 싸움이 먼저 시작됐으면 놓친 소리를 지금 낸다
        }

        void OnBossStarted()
        {
            Play(Data.BossIntro);
            Play(Data.DoorLock);   // 싸움이 시작되면 보스 방 문이 닫힌다(StageLabRoom.LockDoors)
            BossBrain boss = _room != null ? _room.Boss : null;
            BossFxData fx = boss != null ? boss.Settings.Fx : null;
            if (fx == null) return;
            if (fx.RisesFromGround) Play(Data.EmergeOf(boss.Data), 1f, fx.EntranceRiseAt);
            PlayVoice(fx.EntranceRoarAt);   // 포효하는 동작과 같은 때
        }

        void OnBossWeakened()
        {
            Play(Data.BossBreak);
            PlayVoice(0.35f);
        }

        void OnBossStunned() => PlayVoice(0.2f, 0.7f);

        // 보스의 목소리(등장·약해짐·기절). 큰 연출 소리와 겹치지 않게 조금 늦게 낸다
        void PlayVoice(float delay, float volume = 1f)
        {
            BossBrain boss = _room != null ? _room.Boss : null;
            if (boss != null) Play(Data.VoiceOf(boss.Data), volume, delay);
        }

        void OnBossDown() => Play(Data.BossDown);

        // 기둥 정화: 하나 끝날 때마다 '정화 완료', 기둥·본체를 정화하는 동안 시작·똑딱·끊김
        void PollBoss()
        {
            BossBrain boss = _room != null ? _room.Boss : null;
            if (boss == null) return;
            int done = 0;
            for (int i = 0; i < boss.PillarCount; i++)
                if (boss.Pillars.ProgressOf(i) >= 1f) done++;
            bool pillarJustDone = done > _pillarsDone;
            if (pillarJustDone) Play(Data.Purified);
            _pillarsDone = done;
            var channel = boss.GetComponent<BossPurifyChannel>();
            bool on = channel != null && channel.IsChanneling;
            PurifySounds(on, ref _bossPurifying, ref _nextPulse, !pillarJustDone && boss.Health.IsAlive);
        }
    }
}
