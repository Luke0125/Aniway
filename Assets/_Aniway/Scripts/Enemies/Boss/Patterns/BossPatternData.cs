using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>보스 패턴 하나의 공통 틀(전략 패턴). 두뇌(BossBrain)는 패턴이 무엇인지 모르고 '예고 → 공격 → 회복'만 돌린다.
    /// 잡몹 공격(EnemyAttackData)과 같은 생각이지만, 보스는 예고 그림이 여럿이고 공격이 방에 자리를 잡아서 틀을 따로 둔다.</summary>
    public abstract class BossPatternData : ScriptableObject
    {
        public string PatternName = "패턴";
        [Tooltip("몸 동작 이름. 컨트롤러에서 '이름 + Windup + 방향'(예고)과 '이름 + 방향'(타격) 그림을 찾는다. 비우면 몸은 그대로 서 있다")]
        public string Motion = "";

        [Header("시간(초)")]
        [Tooltip("예고 시간. 일반 공격의 최소 예고는 0.4초입니다.")]
        public float Telegraph = 0.8f;
        public float Active = 0.2f;
        [Min(0f)] public float ReuseSeconds;
        [Tooltip("공격 뒤 멈춰 있는 시간. 격앙 때 짧아진다")]
        public float Recover = 0.6f;

        [Header("고르기")]
        public float Weight = 2f;
        [Tooltip("플레이어가 가까울 때 비중이 늘어난다")]
        public bool PreferNear;
        [Tooltip("플레이어가 멀 때 비중이 늘어난다")]
        public bool PreferFar;
        [Tooltip("보스 몸 폭의 직선이 장애물에 막혀 있으면(가려져 있으면) 이 거리(m) 안에서만 고른다. 음수면 제한 없음, 0이면 가려졌을 때는 고르지 않는다")]
        public float HiddenRange = -1f;
        [Tooltip("플레이어가 이 거리(m) 안에 있을 때만 고른다. 음수면 제한 없음")]
        public float MaxRange = -1f;
        [Tooltip("동물이 기둥을 정화하는 동안 비중에 곱하는 값. 1보다 크면 정화를 막으러 자주 고른다")]
        [Min(0f)] public float WhilePurifying = 1f;

        internal virtual float MinimumTelegraph => EnemyAttackData.MinTelegraph;
        internal float TelegraphSeconds => Mathf.Max(MinimumTelegraph, Telegraph);
        /// <summary>공격이 나간 뒤 실제로 맞기까지의 시간(초). 예고 안쪽이 예고 시간 + 이 시간 동안 차올라 맞는 순간에 한 번 꽉 찬다(가스통은 날아가는 시간)</summary>
        internal virtual float HitDelay => 0f;
        /// <summary>준비 동작에 쓰는 시간(초). 보통은 예고 내내다. 예고 안에서 몸이 먼저 떠나는 공격(극락조의 깜짝 구애)은 그때까지만 쓴다.</summary>
        internal virtual float WindupSeconds(float telegraphSeconds) => telegraphSeconds;

        void OnValidate() => Telegraph = TelegraphSeconds;

        /// <summary>지금 고를 수 있나. 막혀 있거나 이미 돌고 있으면 false.</summary>
        public virtual bool CanUse(BossBrain boss) => true;

        /// <summary>조준을 고정하고 예고를 그린다. 조준은 공격까지 그대로 쓴다.</summary>
        public abstract BossCast ShowTelegraph(BossBrain boss);

        /// <summary>예고하는 seconds 동안 몸이 할 일. 딱 그만큼 걸려야 한다. 없으면 null이고, 두뇌가 그 자리에서 기다린다.</summary>
        internal virtual IEnumerator DuringTelegraph(BossBrain boss, BossCast cast, float seconds) => null;

        /// <summary>실제 공격. 예고가 끝난 순간 한 번 부른다.</summary>
        public abstract void Perform(BossBrain boss, BossCast cast);

        /// <summary>첫 타격 뒤에 이어지는 동작. 없으면 null이고, 두뇌가 Active만큼 기다린다.</summary>
        internal virtual IEnumerator FinishSequence(BossBrain boss, BossCast cast) => null;

        /// <summary>예고 안쪽을 seconds 동안 채운다. 보통은 모두 한꺼번에 꽉 찬다. 차례로 나가는 공격(극락조의 꼬리)은 나가는 순서대로 다르게 채운다.</summary>
        internal virtual void FillTelegraphs(BossBrain boss, float seconds) => boss.FillTelegraphs(seconds);

        /// <summary>공격이 나갈 때 예고를 치운다. 차례로 나가는 공격은 아직 안 나간 쪽을 남긴다.</summary>
        internal virtual void HideTelegraphs(BossBrain boss) => boss.HideTelegraphs();

        // 탄 값 묶음. 보스 공격에는 난이도 배율을 곱하지 않는다. 탄속만 보스마다 정한 배율을 곱한다
        protected ProjectileShot MakeShot(BossBrain boss, int damage, float speed, float range) => new ProjectileShot
        {
            Speed = speed * boss.Settings.ProjectileSpeedMultiplier,
            MaxDistance = range,
            Damage = damage,
            Element = boss.Data.Element,
            AttackName = PatternName,
            Source = boss.gameObject,
            TargetLayers = boss.TargetLayers,
            WallLayers = boss.WallLayers,
        };
    }
}
