using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>극락조의 습성 '무대 쓸기'. 실제 극락조 가운데에도 춤추기 전에 땅의 잎을 치워 무대를 만드는 새가 있다.
    /// 무대 위에서 스킬을 쓰면 자리가 어질러지고, 극락조는 하던 공격을 멈추고 달려와 그 자리를 쓴다. 쓰는 동안은 피해를 더 받는다.
    /// 반응할 수 있는 동안에는 무대가 이따금 반짝인다. 한 번 쓸고 나면 한동안 반응하지 않는다.</summary>
    [RequireComponent(typeof(BossBrain))]
    public sealed class BirdStageHabit : MonoBehaviour
    {
        [SerializeField] BirdStageHabitData _data;

        // 막히면 차례로 시도하는 방향(도)
        static readonly float[] Detours = { 0f, 35f, -35f, 70f, -70f };

        BossBrain _boss;
        PlayerSkillController _skills;
        float _readyAt = float.PositiveInfinity;
        float _sparkleAt;
        FrameFx _mess, _dust;
        Vector2 _messAt;

        void Awake() => _boss = GetComponent<BossBrain>();

        void OnEnable()
        {
            _boss.PermanentlyStunned += Retire;
            _boss.Killed += Retire;
            _boss.Purified += Retire;
        }

        void OnDisable()
        {
            _boss.PermanentlyStunned -= Retire;
            _boss.Killed -= Retire;
            _boss.Purified -= Retire;
            Listen(null);
            StopDust();
            if (_mess != null) _mess.Stop();
            _mess = null;
        }

        // 보스가 쓰러지거나 기절하면 더는 반응하지 않는다
        void Retire() => enabled = false;

        void Listen(PlayerSkillController skills)
        {
            if (_skills != null) _skills.SkillUsed -= OnSkillUsed;
            _skills = skills;
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
        }

        Vector2 Stage => _boss.Room.Floor.center;
        bool IsReady => Time.time >= _readyAt && _boss.Current != BossBrain.State.Transition;

        void Update()
        {
            if (_data == null || _boss.Room == null || _boss.Current == BossBrain.State.Intro) return;
            if (_skills == null && _boss.Target != null) Listen(_boss.Target.GetComponent<PlayerSkillController>());
            if (float.IsPositiveInfinity(_readyAt)) _readyAt = Time.time + _data.FirstDelay;
            if (!_boss.IsInHabit) StopDust();   // 쓸다가 비틀거리거나 약해졌다
            if (!IsReady) return;
            CleanMess();                        // 그때 못 치운 자리
            if (Time.time < _sparkleAt) return;
            _sparkleAt = Time.time + _data.SparkleGap;
            FrameFx.Spawn(_data.CleanArt, Stage + Random.insideUnitCircle * (_data.StageRadius * 0.8f));
        }

        void OnSkillUsed(PlayerSkillBehaviour skill)
        {
            if (!IsReady) return;
            Vector2 at = _boss.TargetPosition;
            if (Vector2.Distance(at, Stage) > _data.StageRadius || !_boss.TryStartHabit(Sweep(at))) return;
            _readyAt = Time.time + _data.Cooldown;
            _messAt = at;
            _mess = FrameFx.Spawn(_data.MessArt, at);
            if (_mess != null) _mess.SetFixedFrame(Random.Range(0, _data.MessKinds));
        }

        IEnumerator Sweep(Vector2 mess)
        {
            _boss.PlayPose(_data.AlarmMotion, mess - _boss.Position, _data.AlarmSeconds);
            yield return new WaitForSeconds(_data.AlarmSeconds);

            // 스킬로 달려든 동물이 바로 앞에 붙어 있어도 제자리에서 쓸지 않게, 달리는 동안은 몸을 지나친다
            _boss.PassThroughTarget(true);
            _boss.PlayPose(_data.RushMotion, mess - _boss.Position, _data.RushLimit);
            float until = Time.time + _data.RushLimit;
            while (Time.time < until && Vector2.Distance(_boss.Position, mess) > _data.StopDistance)
            {
                float length = _data.RushSpeed * Time.deltaTime;
                Vector2 next = Step(mess, length);
                if (length > 0f && next == _boss.Position) break;   // 사방이 막혔다
                _boss.MoveSequenceBody(next);
                yield return null;
            }
            _boss.PassThroughTarget(false);

            _boss.DamageTakenMultiplier = _data.DamageTaken;
            _boss.PlayPose(_data.SweepMotion, mess - _boss.Position, _data.SweepSeconds);
            _boss.ReportHabitAct();
            _dust = FrameFx.Spawn(_data.DustArt, mess);
            yield return new WaitForSeconds(_data.SweepSeconds);
            _boss.DamageTakenMultiplier = 1f;
            StopDust();
            CleanMess();
        }

        // 기둥에 막히면 조금 비켜서 간다
        Vector2 Step(Vector2 goal, float length)
        {
            Vector2 from = _boss.Position, way = (goal - from).normalized;
            foreach (float turn in Detours)
            {
                Vector2 to = _boss.FindStepEnd(from, from + MathUtil.Rotate(way, turn) * length, includeTargets: false);
                if ((to - from).sqrMagnitude >= length * length * 0.25f) return to;
            }
            return from;
        }

        void StopDust()
        {
            if (_dust != null) _dust.Stop();
            _dust = null;
        }

        void CleanMess()
        {
            if (_mess == null) return;
            _mess.Stop();
            _mess = null;
            FrameFx.Spawn(_data.CleanArt, _messAt);
        }
    }
}
