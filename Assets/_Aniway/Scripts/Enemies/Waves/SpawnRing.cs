using UnityEngine;

namespace AniWay
{
    /// <summary>적이 나올 자리의 바닥 표시. 앞쪽 그림을 예고 시간에 고르게 나눠 보이므로, 고리가 다 조여드는 순간에 적이 나온다.
    /// 잡몹 = 오염 웅덩이가 열린다 / 엘리트 = 더 크고 자홍빛이며 둘레에 결정이 돋는다 / 드론 = 청록 고리가 차오르는 전송 표시.
    /// 적이 나온 뒤에는 짧게 닫히고 스스로 지워진다. 그림만 보이고 판정은 없다. 솟아나오는 몸은 EnemyRise가 맡는다.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpawnRing : MonoBehaviour
    {
        /// <summary>무엇이 나올 자리인가.</summary>
        public enum Look { Enemy, Elite, Drone }

        [Header("그림 (앞쪽 = 예고, 나머지 = 나온 뒤 닫힘)")]
        [SerializeField] Sprite[] _enemy = new Sprite[0];
        [SerializeField] Sprite[] _elite = new Sprite[0];
        [SerializeField] Sprite[] _drone = new Sprite[0];
        [Tooltip("앞에서부터 몇 장이 예고 그림인가. 예고 시간이 바뀌어도 이만큼이 그 시간에 꼭 맞게 늘어난다")]
        [SerializeField, Min(1)] int _warnFrames = 16;
        [Tooltip("적이 나온 뒤 닫히는 그림을 넘기는 빠르기(초당 장수)")]
        [SerializeField, Min(1f)] float _closeFps = 20f;

        SpriteRenderer _view;
        Sprite[] _frames;
        float _startedAt, _seconds;

        /// <summary>seconds 동안 예고하고, 이어서 닫히는 그림을 보인 뒤 스스로 지운다.</summary>
        public void Play(float seconds, Look look = Look.Enemy)
        {
            _view = GetComponent<SpriteRenderer>();
            _frames = look == Look.Elite ? _elite : look == Look.Drone ? _drone : _enemy;
            _startedAt = Time.time;
            _seconds = Mathf.Max(0.01f, seconds);
            Destroy(gameObject, _seconds + Mathf.Max(0, _frames.Length - _warnFrames) / _closeFps);
            Show(0f);
        }

        void Update()
        {
            if (_frames != null) Show(Time.time - _startedAt);
        }

        void Show(float age)
        {
            if (_frames.Length == 0) return;
            int frame = age < _seconds
                ? Mathf.Min((int)(age / _seconds * _warnFrames), _warnFrames - 1)
                : _warnFrames + (int)((age - _seconds) * _closeFps);
            _view.sprite = _frames[Mathf.Min(frame, _frames.Length - 1)];
        }
    }
}
