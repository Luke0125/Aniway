using UnityEngine;

namespace AniWay
{
    /// <summary>문 그림이 닫힘과 열림 사이를 이어 움직이게 한다. StageLabExit이 문 그림을 바꿀 때 부른다.
    /// 막는 벽과 길찾기는 StageLabExit이 예전과 같은 순간에 바꾸고, 여기서는 그림만 뒤따라간다.
    /// 화면에 안 보이는 문과 사이 그림이 없는 문은 한 번에 바뀐다(씬을 여는 순간도 그렇다).</summary>
    [DisallowMultipleComponent]
    internal sealed class DoorMotion : MonoBehaviour
    {
        SpriteRenderer _marker;
        Sprite[] _opening;   // 닫힌 쪽부터 열린 쪽으로
        Sprite _target;      // 다 움직인 뒤의 그림
        bool _open;
        float _at;           // 지나온 장수. 0 = 닫힘, 전체 장수 = 열림
        float _speed;        // 초당 장수. 닫힐 때는 음수

        internal static void Show(SpriteRenderer marker, Sprite closed, Sprite target, bool open)
        {
            DoorMotion motion = marker.GetComponent<DoorMotion>();
            bool moving = motion != null && motion.enabled;
            // 같은 알림이 여러 번 온다(늪은 통로 하나에 문 그림이 둘이고, 서로의 문까지 함께 바꾼다)
            if (moving ? motion._open == open : marker.sprite == target) return;

            DoorMotionData data = Application.isPlaying && marker.isVisible ? DoorMotionData.Load() : null;
            Sprite[] opening = data != null ? data.OpeningOf(closed) : null;
            if (opening == null)
            {
                if (moving) motion.enabled = false;
                marker.sprite = target;
                return;
            }
            if (motion == null) motion = marker.gameObject.AddComponent<DoorMotion>();
            if (!moving) motion._at = open ? 0f : opening.Length;   // 움직이던 중이면 그 자리에서 되돌아간다
            motion._marker = marker;
            motion._opening = opening;
            motion._target = target;
            motion._open = open;
            motion._speed = open ? data.Fps : -data.Fps * data.ClosingSpeed;
            motion.enabled = true;
            motion.Draw();
        }

        void Update()
        {
            if (_marker == null || _opening == null) return;
            _at += _speed * Time.deltaTime;
            if (_open ? _at >= _opening.Length : _at <= 0f) enabled = false;   // OnDisable이 마지막 그림을 끼운다
            else Draw();
        }

        void Draw() => _marker.sprite = _opening[Mathf.Clamp((int)_at, 0, _opening.Length - 1)];

        void OnDisable()
        {
            if (_marker != null && _target != null) _marker.sprite = _target;
        }
    }
}
