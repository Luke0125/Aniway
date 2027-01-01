using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>가면 분신의 세 마리(진짜 하나와 가짜 둘)를 무대에 세우고 움직인다. 값은 모두 BirdMaskPattern에 있다.
    /// 셋은 늘 한 원 위를 같은 간격으로 돈다. 하나라도 동물에게 막히면 셋이 함께 방향을 바꾼다 → 움직임만 보고는 진짜를 알 수 없다.
    /// 공격이 어떤 까닭으로든 끝나면(비틀거림·약해짐·무대 쓸기) 가짜를 치운다.</summary>
    [RequireComponent(typeof(BossBrain))]
    public sealed class BirdDecoys : MonoBehaviour
    {
        const int Birds = 3;
        const float TurnGap = 0.5f;       // 막혀서 방향을 바꾼 뒤 다시 바꾸기까지(초)
        const float BodyHeight = 0.35f;   // 몸 가운데는 기준점보다 이만큼(m) 위에 있다(연기와 터지는 그림의 자리)

        // 터진 가짜의 자리에서 곧 날아올 깃털
        sealed class Comeback
        {
            public int Slot;
            public Vector2 From, Way;
            public float FireAt;
        }

        readonly BirdDecoy[] _fakes = new BirdDecoy[Birds];   // 자리마다 하나. 진짜의 자리와 터진 자리는 비어 있다
        readonly List<BirdDecoy> _pool = new List<BirdDecoy>();
        readonly List<Comeback> _comebacks = new List<Comeback>();
        BossBrain _boss;
        EnemyHealth _health;
        EnemyStatus _status;
        BirdMaskPattern _show;   // 지금 하는 분신 공격. 안 하고 있으면 null
        Vector2 _center;
        int _real;               // 진짜가 선 자리의 번호
        float _angle;            // 0번 자리의 각도(도)
        float _turn;             // 도는 방향: 1 = 시계 반대, −1 = 시계
        float _turnedAt;

        void Awake()
        {
            _boss = GetComponent<BossBrain>();
            _health = GetComponent<EnemyHealth>();
            _status = GetComponent<EnemyStatus>();
        }

        void OnEnable() => _health.DamageReported += OnBossHit;

        void OnDisable()
        {
            _health.DamageReported -= OnBossHit;
            Finish(smoke: false);
        }

        void OnDestroy()
        {
            foreach (BirdDecoy fake in _pool)
                if (fake != null) Destroy(fake.gameObject);
        }

        // 공격이 끊기면 가짜도 함께 사라진다
        void LateUpdate()
        {
            if (_show != null && _boss.CurrentPattern != _show) Finish(smoke: true);
        }

        // 진짜를 찾았다. 화상·중독처럼 저절로 닳는 피해로는 들키지 않는다. 약해지는 한 방이면 보스가 스스로 멈춘다
        void OnBossHit(EnemyDamageReport report)
        {
            if (_show == null || FakesLeft == 0 || report.Weakened || report.Type == EnemyDamageReport.Kind.Status) return;
            _boss.Stun(_show.FoundStagger, EnemyBrain.StunReason.BossStagger);
        }

        int FakesLeft
        {
            get
            {
                int left = 0;
                foreach (BirdDecoy fake in _fakes)
                    if (fake != null) left++;
                return left;
            }
        }

        bool IsThere(int slot) => slot == _real || _fakes[slot] != null;
        Vector2 PlaceOf(int slot, float ahead = 0f) =>
            _center + MathUtil.Rotate(Vector2.right, _angle + ahead + slot * 360f / Birds) * _show.CircleRadius;

        Vector2 WayFrom(Vector2 from)
        {
            Vector2 way = _boss.TargetPosition - from;
            return way.sqrMagnitude > 0.0001f ? way.normalized : Vector2.down;
        }

        /// <summary>세 자리를 정하고 연기를 피운다. 몸은 연기가 다 가렸을 때 Play가 옮긴다.</summary>
        internal void Scatter(BirdMaskPattern show)
        {
            Finish(smoke: false);
            _show = show;
            _center = _boss.Room.Floor.center;
            // 동물이 있는 쪽의 양옆과 맞은편에 세운다 → 누구도 동물 위에 나타나지 않는다
            _angle = MathUtil.AngleOf(_boss.TargetPosition - _center) + 180f / Birds;
            _real = _boss.Rng.Next(Birds);
            _turn = _boss.Rng.Next(2) == 0 ? 1f : -1f;
            _turnedAt = 0f;
            _status.ShakeOff();   // 불이 붙은 채로 나타나면 바로 들킨다
            Smoke(_boss.Position);
            for (int i = 0; i < Birds; i++) Smoke(PlaceOf(i));
        }

        internal IEnumerator Play()
        {
            yield return new WaitForSeconds(_show.SwapAt);
            TakePlaces();
            yield return new WaitForSeconds(_show.ShowSeconds);

            // 시간이 다 되거나 가짜가 모두 터질 때까지 돈다. 예고한 깃털은 마저 나간다
            float endsAt = Time.time + _show.CircleSeconds;
            while ((Time.time < endsAt && FakesLeft > 0) || _comebacks.Count > 0)
            {
                PopHit(comeBack: true);
                FireComebacks();
                Circle();
                yield return null;
            }
            _boss.StopSequenceWalk();
            if (FakesLeft > 0) yield return Finale();
            Finish(smoke: true);
        }

        void TakePlaces()
        {
            _status.ShakeOff();   // 연기가 피는 동안에 다시 걸렸을 수 있다
            for (int i = 0; i < Birds; i++)
            {
                Vector2 at = PlaceOf(i), way = WayFrom(at);
                if (i == _real)
                {
                    _boss.MoveSequenceBody(at);
                    _boss.TurnTo(way);
                    _boss.PlayStrike(_show.Motion);
                    continue;
                }
                _fakes[i] = TakeFake();
                _fakes[i].Appear(at, way);
                _fakes[i].Strike(_show.Motion, way);   // 진짜와 같은 프레임에 같은 그림을 시작한다
            }
        }

        BirdDecoy TakeFake()
        {
            foreach (BirdDecoy fake in _pool)
                if (fake != null && !fake.isActiveAndEnabled) return fake;
            BirdDecoy made = BirdDecoy.Create(_boss);
            _pool.Add(made);
            return made;
        }

        void Circle()
        {
            float step = _turn * _show.CircleSpeed * Time.deltaTime / _show.CircleRadius * Mathf.Rad2Deg;
            if (IsBlocked(step))
            {
                bool canTurn = Time.time >= _turnedAt + TurnGap;
                if (canTurn)
                {
                    _turn = -_turn;
                    _turnedAt = Time.time;
                }
                step = canTurn ? -step : 0f;
            }
            _angle += step;
            for (int i = 0; i < Birds; i++)
            {
                Vector2 at = PlaceOf(i), way = MathUtil.Rotate(at - _center, 90f * _turn);
                if (i == _real) _boss.WalkSequenceBody(at, way);
                else if (_fakes[i] != null) _fakes[i].Walk(at, way);
            }
        }

        // 다가가는 쪽에 동물이 있으면 막힌 것이다. 멀어지는 쪽이면 몸이 닿아 있어도 막히지 않는다
        bool IsBlocked(float step)
        {
            for (int i = 0; i < Birds; i++)
            {
                if (!IsThere(i)) continue;
                Vector2 from = PlaceOf(i), to = PlaceOf(i, step);
                if (Vector2.Dot(to - from, _boss.TargetPosition - from) > 0f &&
                    Physics2D.OverlapCircle(to, _boss.Data.BodyRadius, _boss.TargetLayers) != null) return true;
            }
            return false;
        }

        // 맞은 가짜를 터뜨린다. comeBack이면 그 자리에서 깃털이 되돌아온다
        void PopHit(bool comeBack)
        {
            for (int i = 0; i < Birds; i++)
            {
                if (_fakes[i] == null || !_fakes[i].IsHit) continue;
                Vector2 at = PlaceOf(i);
                _fakes[i].Leave();
                _fakes[i] = null;
                FrameFx.Spawn(_show.PopArt, at + Vector2.up * BodyHeight);
                _boss.ReportFollowUp();
                HideLines(i);
                if (!comeBack || _show.Feathers == null) continue;
                Vector2 way = WayFrom(at);
                ShowLines(i, at, way, _show.PopWarning, followBody: false);
                _comebacks.Add(new Comeback { Slot = i, From = at, Way = way, FireAt = Time.time + _show.PopWarning });
            }
        }

        void FireComebacks()
        {
            for (int i = _comebacks.Count - 1; i >= 0; i--)
            {
                Comeback comeback = _comebacks[i];
                if (Time.time < comeback.FireAt) continue;
                _comebacks.RemoveAt(i);
                HideLines(comeback.Slot);
                Throw(comeback.From, comeback.Way);
                ReportThrow(comeback.From, comeback.Way);
            }
        }

        // 끝까지 못 찾았다: 남은 새가 모두 제자리에서 깃털을 던진다. 던지기 전에 맞은 가짜는 던지지 못한다
        IEnumerator Finale()
        {
            if (_show.Feathers == null) yield break;
            string motion = _show.Feathers.Motion;
            var ways = new Vector2[Birds];
            for (int i = 0; i < Birds; i++) ways[i] = WayFrom(PlaceOf(i));
            _boss.BeginSequenceWarning(ways[_real]);
            _boss.PlayWindup(motion, _show.FinaleWarning);
            for (int i = 0; i < Birds; i++)
            {
                if (!IsThere(i)) continue;
                ShowLines(i, PlaceOf(i), ways[i], _show.FinaleWarning, followBody: i == _real);
                if (i != _real) _fakes[i].Windup(motion, ways[i], _show.FinaleWarning);
            }

            float fireAt = Time.time + _show.FinaleWarning;
            while (Time.time < fireAt)
            {
                yield return null;
                PopHit(comeBack: false);
            }
            _boss.EndSequenceWarning(report: false);
            _boss.PlayStrike(motion);
            for (int i = 0; i < Birds; i++)
            {
                if (!IsThere(i)) continue;
                Throw(PlaceOf(i), ways[i]);
                if (i != _real) _fakes[i].Strike(motion, ways[i]);
            }
            ReportThrow(_boss.Position, ways[_real]);
            yield return new WaitForSeconds(_show.Active);
        }

        // 예고 선은 자리마다 제 몫이 따로 있다 → 두 자리의 깃털이 겹쳐 나와도 서로 지우지 않는다
        void ShowLines(int slot, Vector2 from, Vector2 way, float seconds, bool followBody)
        {
            int first = slot * _show.FeatherCount;
            _show.Feathers.ShowLines(_boss, first, from, way, _show.FeatherCount, _show.FeatherSideAngle, followBody);
            for (int i = first; i < first + _show.FeatherCount && i < _boss.Telegraphs.Length; i++) _boss.Telegraphs[i].FillOver(seconds);
        }

        void HideLines(int slot)
        {
            int first = slot * _show.FeatherCount;
            for (int i = first; i < first + _show.FeatherCount && i < _boss.Telegraphs.Length; i++) _boss.Telegraphs[i].Hide();
        }

        void Throw(Vector2 from, Vector2 way) =>
            _show.Feathers.Fire(_boss, from, way, _show.FeatherCount, _show.FeatherSideAngle, _show.FeatherDamage);

        void ReportThrow(Vector2 from, Vector2 way) =>
            _boss.ReportAttack(_show.Feathers, new BossCast { Origin = from, Aim = _boss.TargetPosition, Dir = way });

        void Smoke(Vector2 at) => FrameFx.Spawn(_show.SmokeArt, at + Vector2.up * BodyHeight);

        void Finish(bool smoke)
        {
            if (_show == null) return;
            for (int i = 0; i < Birds; i++)
            {
                if (_fakes[i] == null) continue;
                if (smoke) Smoke(_fakes[i].Position);
                _fakes[i].Leave();
                _fakes[i] = null;
            }
            _comebacks.Clear();
            _show = null;
        }
    }
}
