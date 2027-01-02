using UnityEngine;

namespace AniWay
{
    /// <summary>보스가 날아서 자리를 옮기는 동안(극락조의 깜짝 구애)의 몸과 그림.
    /// 몸은 벽·물·플레이어와 부딪히지 않고 지나가고 그림만 떠 보인다(발밑 그림자는 바닥에 남는다). 나는 동안에도 공격은 맞는다.
    /// 도중에 끊기면 그 자리에 떨어진다. 몸이 들어가지 않는 자리였으면 마지막으로 지난 빈자리로 돌아간다.</summary>
    [DisallowMultipleComponent]
    internal sealed class BossFlight : MonoBehaviour
    {
        const float FallSpeed = 10f;   // 도중에 끊겼을 때 그림이 떨어지는 빠르기(m/초)

        BossBrain _boss;
        Collider2D _body;
        LayerMask _excluded;   // 날기 전부터 몸이 지나치던 층
        Vector2 _lastFree;     // 마지막으로 지난, 몸이 들어가는 자리
        float _height;
        bool _flying;

        void Awake()
        {
            _boss = GetComponent<BossBrain>();
            _body = GetComponent<Collider2D>();
        }

        /// <summary>날아오른다. 내려앉을 때까지 무엇에도 걸리지 않는다.</summary>
        internal void TakeOff()
        {
            if (_flying) return;
            _flying = true;
            _lastFree = _boss.Position;
            _excluded = _body.excludeLayers;
            _body.excludeLayers = _excluded.value | _boss.GroundObstacleLayers.value | _boss.TargetLayers.value;
        }

        /// <summary>바닥의 자리(at)와 떠 있는 높이(m)를 정한다.</summary>
        internal void MoveTo(Vector2 at, float height)
        {
            if (IsFree(at)) _lastFree = at;
            _boss.MoveSequenceBody(at);
            Lift(height);
        }

        /// <summary>내려앉는다. 도중에 끊길 때도 부른다. 날고 있지 않으면 아무 일도 없다.</summary>
        internal void Land()
        {
            if (!_flying) return;
            _flying = false;
            _body.excludeLayers = _excluded;
            if (!IsFree(_boss.Position)) _boss.MoveSequenceBody(_lastFree);
        }

        /// <summary>몸이 벽·장애물·물에 걸리지 않고 들어가는 자리인가.</summary>
        internal bool IsFree(Vector2 at) =>
            Physics2D.OverlapCircle(at, _boss.Data.BodyRadius, _boss.GroundObstacleLayers) == null;

        // 떠 있는 채로 끊겼으면 그림이 짧게 떨어진다
        void Update()
        {
            if (!_flying && _height > 0f) Lift(Mathf.Max(0f, _height - FallSpeed * Time.deltaTime));
        }

        void Lift(float height)
        {
            _height = height;
            if (_boss.BodySprite != null) _boss.BodySprite.transform.localPosition = new Vector3(0f, height, 0f);
        }
    }
}
