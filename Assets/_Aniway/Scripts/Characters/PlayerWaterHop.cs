using UnityEngine;

namespace AniWay
{
    /// <summary>대시로 물을 건너는 동안 몸 그림을 띄워, 물 위를 미끄러지지 않고 뛰어넘는 것처럼 보이게 한다.
    /// 그림자는 물 위에 남는다(GroundShadow). 그림만 옮기고 판정과 속도는 바꾸지 않는다.</summary>
    [DefaultExecutionOrder(175)]
    [DisallowMultipleComponent]
    public sealed class PlayerWaterHop : MonoBehaviour
    {
        // 같은 높이에서 뛰어 같은 높이로 내려오는 포물선. 넓은 물일수록 오래 떠 있어서 더 높이 뜬다
        private const float Gravity = 11f;

        private PlayerDash _dash;
        private PlayerMovement _movement;
        private Transform _visual;
        private Vector3 _rest;
        private float _startedAt;
        private float _seconds;

        private void Awake()
        {
            _dash = GetComponent<PlayerDash>();
            _movement = GetComponent<PlayerMovement>();
            SpriteRenderer body = TryGetComponent(out PlayerPartyController party) ? party.BodyRenderer : null;
            // 도약과 같은 그림 부모를 띄운다. 스킬 동작은 그 아래의 몸 그림을 움직이므로 겹치지 않는다
            _visual = body != null ? body.transform.parent : null;
            if (_dash == null || _movement == null || _visual == null || _visual == transform)
            {
                enabled = false;
                return;
            }
            _rest = _visual.localPosition;
        }

        private void OnEnable()
        {
            if (_dash == null) return;
            _dash.DashStarted += Begin;
            _dash.DashEnded += Land;
        }

        private void Begin()
        {
            _startedAt = Time.time;
            _seconds = _movement.IsCrossingWater ? _movement.RemainingMotionTime : 0f;
        }

        private void LateUpdate()
        {
            if (_seconds <= 0f) return;
            float t = Mathf.Clamp(Time.time - _startedAt, 0f, _seconds);
            _visual.localPosition = _rest + Vector3.up * (0.5f * Gravity * t * (_seconds - t));
        }

        private void Land()
        {
            if (_seconds <= 0f) return;
            _seconds = 0f;
            _visual.localPosition = _rest;
        }

        private void OnDisable()
        {
            if (_dash != null)
            {
                _dash.DashStarted -= Begin;
                _dash.DashEnded -= Land;
            }
            Land();
        }
    }
}
