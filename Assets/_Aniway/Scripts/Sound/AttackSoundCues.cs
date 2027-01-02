using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>적과 보스의 공격이 실제로 나가는 순간의 소리. 예고 소리(WorldSoundCues)와 짝이다: 예고를 듣고 피할 준비를 하고, 이 소리로 공격이 나갔음을 안다.
    /// 잡몹은 공격 그림이 나오는 알림(EnemyAttackFx.AnyStruck)과 탄의 알림을, 보스는 패턴 알림(BossBrain)을 듣는다. 어느 패턴이 무슨 소리인지는 SoundData의 BossAttacks에 있다.</summary>
    public sealed class AttackSoundCues : SoundCuePart
    {
        const float LongestOverlap = 0.25f;   // 예고 소리의 꼬리가 공격 소리와 겹쳐도 되는 길이(초)

        // 보스가 쏘고 던지는 것 → 그 패턴의 소리. 탄과 던진 것은 자기를 만든 패턴을 모르므로 프리팹·데이터로 찾는다
        readonly Dictionary<EnemyProjectile, BossAttackSounds> _byShot = new Dictionary<EnemyProjectile, BossAttackSounds>();
        readonly Dictionary<LobAttackData, BossAttackSounds> _byLob = new Dictionary<LobAttackData, BossAttackSounds>();

        protected override void OnWatch(GameObject player)
        {
            FindBossShots();
            EnemyAttackFx.AnyStruck += OnEnemyStruck;
            EnemyProjectile.AnyLaunched += OnLaunched;
            LobProjectile.AnyLanded += OnLanded;
            BossBrain.AnyTelegraphed += OnBossWarned;
            BossBrain.AnyAttackPerformed += OnBossAttacked;
            BossBrain.AnyFollowUpPerformed += OnBossFollowedUp;
            BossBrain.AnyHabitAct += OnBossHabit;
            BossBrain.AnyWallHit += OnBossWallHit;
            BossGroundZone.AnyMudBurst += OnMudBurst;
            UndoLater(() =>
            {
                EnemyAttackFx.AnyStruck -= OnEnemyStruck;
                EnemyProjectile.AnyLaunched -= OnLaunched;
                LobProjectile.AnyLanded -= OnLanded;
                BossBrain.AnyTelegraphed -= OnBossWarned;
                BossBrain.AnyAttackPerformed -= OnBossAttacked;
                BossBrain.AnyFollowUpPerformed -= OnBossFollowedUp;
                BossBrain.AnyHabitAct -= OnBossHabit;
                BossBrain.AnyWallHit -= OnBossWallHit;
                BossGroundZone.AnyMudBurst -= OnMudBurst;
            });
        }

        protected override void OnUnwatch()
        {
            _byShot.Clear();
            _byLob.Clear();
        }

        void FindBossShots()
        {
            foreach (BossAttackSounds sounds in Data.BossAttacks)
            {
                if (sounds.Pattern is BossDevicePattern device && device.ShotPrefab != null) _byShot[device.ShotPrefab] = sounds;
                if (sounds.Pattern is BossGasPattern gas && gas.Can != null) _byLob[gas.Can] = sounds;
                if (sounds.Pattern is BossAreaPattern area && area.Lob != null) _byLob[area.Lob] = sounds;
                if (sounds.Pattern is BearAvalanchePattern avalanche && avalanche.Lump != null) _byLob[avalanche.Lump] = sounds;
            }
        }

        void OnEnemyStruck(EnemyStrike strike, Element element, Vector2 at)
        {
            switch (strike)
            {
                case EnemyStrike.Swing: PlayAt(Data.EnemySwing, at); break;
                case EnemyStrike.Charge: PlayAt(Data.EnemyCharge, at); break;
                case EnemyStrike.Spit: PlayAt(Data.EnemySpit, at); break;
                case EnemyStrike.Throw: PlayAt(Data.EnemyThrow, at); break;
                default: PlayAt(BurstOf(element), at); break;
            }
        }

        SoundSlot BurstOf(Element element) => element switch
        {
            Element.Water => Data.EnemySplash,
            Element.Electric => Data.EnemyZap,
            _ => Data.EnemyFire,
        };

        // 탄: 경비 드론은 레이저, 보스 장치의 탄은 한 발마다 작게, 나머지 잡몹의 탄. 보스가 직접 쏘는 탄은 패턴 소리가 맡는다
        void OnLaunched(EnemyProjectile shot)
        {
            GameObject source = shot.Source;
            if (source == null) return;
            Vector2 at = shot.transform.position;
            if (source.GetComponent<GuardDroneVisual>() != null) PlayAt(Data.DroneLaser, at);
            else if (source.GetComponent<BossBrain>() == null) PlayAt(Data.EnemyShot, at);
            else
            {
                EnemyProjectile prefab = ProjectilePool.PrefabOf(shot);
                if (prefab != null && _byShot.TryGetValue(prefab, out BossAttackSounds sounds)) PlayAt(sounds.EachShot, at);
            }
        }

        void OnLanded(LobProjectile lob)
        {
            if (lob.Data != null && _byLob.TryGetValue(lob.Data, out BossAttackSounds sounds)) PlayAt(sounds.Landed, lob.LandPoint);
        }

        // 예고 소리는 공격마다 다르다: 바닥의 예고를 보지 못해도 무엇이 오는지 안다.
        // 앞 공격에서 곧바로 이어져 예고가 아주 짧은 공격(악어의 물어뜯기 뒤 데스롤)은 예고 소리가 공격 소리를 덮으므로 내지 않는다
        void OnBossWarned(BossBrain boss, BossPatternData pattern, BossCast cast, float seconds)
        {
            SoundSlot warn = Data.SoundsOf(pattern)?.Warn;
            if (warn != null && !warn.IsEmpty && warn.Clip.length <= seconds + LongestOverlap) PlayAt(warn, boss.Position);
        }

        void OnBossAttacked(BossBrain boss, BossPatternData pattern, BossCast cast) =>
            PlayAt(Data.SoundsOf(pattern)?.Strike, boss.Position);

        void OnBossFollowedUp(BossBrain boss, BossPatternData pattern, int strike)
        {
            BossAttackSounds sounds = Data.SoundsOf(pattern);
            if (sounds == null) return;
            PlayAt(strike >= 3 && !sounds.Third.IsEmpty ? sounds.Third : sounds.Second, boss.Position);
        }

        void OnBossHabit(BossBrain boss) => PlayAt(Data.HabitOf(boss.Data), boss.Position);

        void OnBossWallHit(BossBrain boss) => PlayAt(Data.WallHitOf(boss.Data), boss.Position);

        void OnMudBurst(BossGroundZone zone, BossAreaPattern pattern) =>
            PlayAt(Data.SoundsOf(pattern)?.Second, zone.transform.position);
    }
}
