using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>북극곰의 습성 '예민한 코'. 실제 북극곰은 아주 먼 곳의 먹이 냄새도 맡는다.
    /// 싸우는 동안 동물이 음식을 먹으면 하던 일을 멈추고 냄새를 맡은 뒤, 먹은 자리를 조금 지나칠 때까지 똑바로 달려든다.
    /// 그 안에 벽이 있으면 머리를 부딪혀 잠깐 기절하고, 그동안 피해를 더 받는다 → 벽 앞에서 먹고 비키면 빈틈이 생긴다.
    /// 한 번 달려들면 한동안 반응하지 않는다.</summary>
    [RequireComponent(typeof(BossBrain))]
    public sealed class BearNoseHabit : MonoBehaviour
    {
        [SerializeField] BearNoseHabitData _data;

        BossBrain _boss;
        PlayerFoodPouch _pouch;
        float _readyAt = float.PositiveInfinity;
        float _dazedUntil;
        bool _dazed;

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
            EndDaze();
        }

        // 보스가 쓰러지거나 기절하면 더는 반응하지 않는다
        void Retire() => enabled = false;

        void Listen(PlayerFoodPouch pouch)
        {
            if (_pouch != null) _pouch.Eaten -= OnEaten;
            _pouch = pouch;
            if (_pouch != null) _pouch.Eaten += OnEaten;
        }

        void Update()
        {
            if (_data == null || _boss.Current == BossBrain.State.Intro) return;
            if (_pouch == null && _boss.Target != null) Listen(_boss.Target.GetComponent<PlayerFoodPouch>());
            if (float.IsPositiveInfinity(_readyAt)) _readyAt = Time.time + _data.FirstDelay;
            if (!_dazed) return;
            if (_boss.Current != BossBrain.State.Stagger || Time.time >= _dazedUntil) EndDaze();
            else _boss.DamageTakenMultiplier = _data.DamageTaken;   // 그사이 경직 게이지가 차서 다시 비틀거려도 이어진다
        }

        void OnEaten()
        {
            if (Time.time < _readyAt) return;
            Vector2 at = _boss.TargetPosition;
            if (_boss.TryStartHabit(Chase(at))) _readyAt = Time.time + _data.Cooldown;
        }

        IEnumerator Chase(Vector2 food)
        {
            float wanted = Mathf.Min(_data.MaximumLength, Vector2.Distance(_boss.Position, food) + _data.PastFood);
            BossCast path = BearRun.Plan(_boss, _data.Rush, food, wanted);
            _boss.PlayPose(_data.SniffMotion, path.Dir, _data.SniffSeconds);
            _boss.ReportHabitAct();
            BearRun.Warn(_boss, _data.Rush, path);
            _boss.FillTelegraphs(_data.SniffSeconds);
            yield return Sniff(food + Vector2.up * _data.ScentHeight, _boss.Position + _data.Nose.Of(_boss.RenderedFacing));

            _boss.HideTelegraphs();
            _boss.ReportAttack(_data.Rush, path);
            yield return BearRun.Go(_boss, _data.Rush, path, _data.Speed);
            if (!BearRun.Crashes(_boss, _data.Rush, path))
            {
                yield return new WaitForSeconds(_data.LookAroundSeconds);
                yield break;
            }
            yield return BearRun.Crash(_boss, _data.Rush, path);
            _boss.Stun(_data.DazeSeconds, EnemyBrain.StunReason.WallHit);   // 습성 동작은 여기서 끝난다
            _boss.DamageTakenMultiplier = _data.DamageTaken;
            _dazedUntil = Time.time + _data.DazeSeconds;
            _dazed = true;
        }

        // 냄새를 맡는 동안: 냄새 가닥이 먹은 자리에서 코까지 차례로 피어난다 → 왜 달려드는지 눈에 보인다
        IEnumerator Sniff(Vector2 from, Vector2 nose)
        {
            int last = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, nose) / _data.ScentGap));
            int next = 0;
            for (float passed = 0f; passed < _data.SniffSeconds; passed += Time.deltaTime)
            {
                float along = _data.ScentSeconds > 0f ? passed / _data.ScentSeconds : 1f;
                for (; next <= last && next <= last * along; next++)
                    FrameFx.Spawn(_data.ScentArt, Vector2.Lerp(from, nose, (float)next / last), flipX: next % 2 == 1);
                yield return null;
            }
        }

        void EndDaze()
        {
            if (_dazed) _boss.DamageTakenMultiplier = 1f;
            _dazed = false;
        }
    }
}
