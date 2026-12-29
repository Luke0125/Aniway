using UnityEngine;

namespace AniWay
{
    // 배경 그림 여러 장을 정한 빠르기로 되풀이해 보여 줍니다(환풍기·배양액·화면·오염 구역).
    // 그림만 바꾸며 충돌과 판정에는 관여하지 않습니다.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class AmbientFrames : MonoBehaviour
    {
        [SerializeField] private Sprite[] _frames = new Sprite[0];
        [SerializeField, Min(1f)] private float _framesPerSecond = 8f;
        [SerializeField, Min(0)] private int _firstFrame;
        private SpriteRenderer _renderer;
        private int _shown = -1;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        // 실행 중에 만든 그림(오염 구역)이 장면 묶음을 넘겨받을 때 부릅니다.
        internal void Play(Sprite[] frames, float framesPerSecond, int firstFrame)
        {
            _frames = frames;
            _framesPerSecond = Mathf.Max(1f, framesPerSecond);
            _firstFrame = Mathf.Abs(firstFrame);
            _shown = -1;
        }

        private void Update()
        {
            // 화면 밖의 배경은 바꾸지 않습니다. 시각으로 장면을 고르므로 다시 보일 때 어긋나지 않습니다.
            if (_frames.Length == 0 || !_renderer.isVisible) return;
            int step = (int)(Time.timeAsDouble * _framesPerSecond % _frames.Length);
            int index = (_firstFrame + step) % _frames.Length;
            if (index == _shown || _frames[index] == null) return;
            _shown = index;
            _renderer.sprite = _frames[index];
        }
    }
}
