using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>보스가 보는 방향. 그림과 동작 이름의 끝말로도 쓴다.</summary>
    internal enum BossFacing { Front, Back, Left, Right }

    /// <summary>보스의 몸 동작. 공격마다 준비(예고) → 타격을, 그 밖에 약해짐·비틀거림·기절·쓰러짐을 재생하고, 끝나면 걷기·대기로 돌려준다.
    /// 그림은 컨트롤러의 상태 이름 '동작 + 방향'으로 찾는다(BiteWindupLeft, BiteLeft). 그 방향이 없으면 한쪽만 그린 그림을 쓴다:
    /// 앞모습(Front), 그것도 없으면 옆모습(Right)을 보는 쪽으로 뒤집는다. 동작 이름이 비었거나 그림이 없으면 아무 일도 하지 않고 지금 그림을 둔다.
    /// 타격에 이어지는 그림(…Hold)이 있으면 회복이 끝날 때까지 되풀이하고 …End로 마무리한다(전갈이 땅에 박힌 꼬리를 뽑는 장면).
    /// 보이는 것만 바꾼다. 맞는 때와 범위는 패턴이 정한다.</summary>
    internal sealed class BossMotion
    {
        const string WindupSuffix = "Windup", HoldSuffix = "Hold", EndSuffix = "End";

        readonly Animator _animator;
        readonly SpriteRenderer _body;
        AnimationClip[] _clips = Array.Empty<AnimationClip>();
        RuntimeAnimatorController _clipsFrom;
        string _action;       // 지금 동작의 이름(방향을 뺀 것)
        string _next;         // 끝나면 이어서 되풀이할 동작
        float _endsAt;
        float _holdUntil;     // …Hold를 끝낼 시각
        bool _holding;
        bool _lingering;      // …Hold 그림이 나오는 중
        float _endLength;     // 그 뒤에 붙는 …End의 길이
        bool _playing;

        /// <summary>지금 그림의 방향. 한쪽만 그린 그림이면 부탁한 방향과 다를 수 있다.</summary>
        internal BossFacing Facing { get; private set; }

        internal BossMotion(Animator animator, SpriteRenderer body)
        {
            _animator = animator;
            _body = body;
        }

        /// <summary>네 방향 가운데 가장 가까운 쪽. 방향이 없으면 지금 보는 쪽.</summary>
        internal static BossFacing FacingOf(Vector2 way, BossFacing current)
        {
            if (way.sqrMagnitude <= 0.0001f) return current;
            return Mathf.Abs(way.x) > Mathf.Abs(way.y)
                ? (way.x < 0f ? BossFacing.Left : BossFacing.Right)
                : (way.y > 0f ? BossFacing.Back : BossFacing.Front);
        }

        /// <summary>준비 동작. seconds(예고 시간)에 맞춰 늘여 보여 주고, 공격이 나갈 때까지 마지막 자세로 버틴다.</summary>
        internal void Windup(string action, BossFacing facing, bool left, float seconds)
        {
            if (string.IsNullOrEmpty(action) || seconds <= 0f) return;
            Begin(action, WindupSuffix, facing, left, seconds, float.PositiveInfinity);
        }

        /// <summary>타격 동작. 회복에 들어간 뒤까지 이어지고, 끝나면 걷기·대기로 돌아간다.</summary>
        internal void Strike(string action, BossFacing facing, bool left)
        {
            if (string.IsNullOrEmpty(action)) return;
            if (Begin(action, "", facing, left, 0f, 0f)) _holding = Find(action + HoldSuffix, facing, out _, out _) != null;
            else Stop();   // 준비 동작만 있고 타격 그림이 없으면 준비 자세로 굳지 않게 한다
        }

        /// <summary>타격 뒤 이어지는 그림(…Hold)이 있으면 이 시각에 딱 맞춰 마무리한다. 회복이 시작될 때 부른다.
        /// 이미 버티는 중이면(극락조가 홀린 동물을 노려볼 때) 새 시각에 맞춰 다시 잡는다.</summary>
        internal void HoldUntil(float time)
        {
            _holdUntil = time;
            if (_lingering) _endsAt = time - _endLength;
        }

        /// <summary>공격이 아닌 동작을 seconds 동안 보여 준다. 되풀이하는 그림이면 그대로 되풀이하고, 아니면 길이를 맞춘다.</summary>
        internal void Pose(string action, BossFacing facing, bool left, float seconds)
        {
            if (seconds > 0f) Begin(action, "", facing, left, seconds, Time.time + seconds);
        }

        /// <summary>들어가는 그림(…In)을 한 번 보인 뒤, 다른 동작이 올 때까지 되풀이한다(영구 기절).</summary>
        internal void PoseForever(string action, BossFacing facing, bool left)
        {
            if (Begin(action, "In", facing, left, 0f, 0f)) _next = action;
            else Begin(action, "", facing, left, 0f, float.PositiveInfinity);
        }

        /// <summary>쓰러지는 동작. 마지막 그림에서 멈춘다. 걸리는 시간(초)을 돌려주고, 그림이 없으면 0이다.</summary>
        internal float Down(BossFacing facing, bool left)
        {
            _animator.enabled = true;   // 행동이 끝날 때 멈춰 둔 것을 잠깐 다시 켠다(BossBrain.OnDied)
            if (Begin("Down", "", facing, left, 0f, float.PositiveInfinity))
                return Find("Down", facing, out _, out _).length;
            _animator.enabled = false;
            return 0f;
        }

        /// <summary>땅속에서 솟는 동안: 멈춰 있는 준비 동작의 마지막 그림(웅크림)으로 넘긴다.</summary>
        internal void ShowLastPicture()
        {
            if (_playing && Find(_action, Facing, out string state, out _) != null) Show(state, 0.99f);
        }

        /// <summary>매 프레임 LateUpdate에서 부른다. 동작이 아직 나오는 중이면 true(걷기·대기로 바꾸지 않는다).</summary>
        internal bool Tick()
        {
            if (!_playing || Time.time < _endsAt) return _playing;
            bool left = _body != null && _body.flipX;
            if (_next != null)
            {
                string action = _next;
                return Begin(action, "", Facing, left, 0f, float.PositiveInfinity);
            }
            if (_holding)
            {
                string strike = _action;
                AnimationClip end = Find(strike + EndSuffix, Facing, out _, out _);
                float endLength = end != null ? end.length : 0f;
                float leaveAt = _holdUntil - endLength;
                if (Time.time < leaveAt && Begin(strike, HoldSuffix, Facing, left, 0f, leaveAt))
                {
                    _action = strike;      // 끝나면 …End를 찾을 수 있게 타격 이름을 그대로 둔다
                    _holding = true;
                    _lingering = true;     // 버티는 동안 HoldUntil이 다시 오면 끝나는 때를 옮긴다
                    _endLength = endLength;
                    return true;
                }
                if (end != null && Time.time < _holdUntil) return Begin(strike, EndSuffix, Facing, left, _holdUntil - Time.time, _holdUntil);
            }
            Stop();
            return false;
        }

        /// <summary>동작을 끊는다. 다음 그림(걷기·대기나 새 동작)은 부른 쪽이 정한다.</summary>
        internal void Stop()
        {
            _playing = _holding = _lingering = false;
            _next = null;
            _holdUntil = 0f;
            _animator.speed = 1f;
        }

        // endsAt 0 = 그림의 길이만큼. seconds 0 = 원래 빠르기로
        bool Begin(string action, string suffix, BossFacing facing, bool left, float seconds, float endsAt)
        {
            if (!_animator.isActiveAndEnabled) return false;
            AnimationClip clip = Find(action + suffix, facing, out string state, out BossFacing drawn);
            if (clip == null) return false;

            _next = null;
            _holding = _lingering = false;
            _playing = true;
            _action = action + suffix;
            _endsAt = endsAt > 0f ? endsAt : Time.time + clip.length;
            bool mirrored = drawn == BossFacing.Right && facing != BossFacing.Right && left;
            Facing = mirrored ? BossFacing.Left : drawn;
            if (_body != null) _body.flipX = mirrored;
            _animator.speed = seconds > 0f && !clip.isLooping ? clip.length / seconds : 1f;
            Show(state, 0f);
            return true;
        }

        // 동작 이름과 방향으로 그림을 찾는다. 뒤집어 쓰는 옆모습은 Left를 부탁해도 Right 그림이 나온다
        AnimationClip Find(string action, BossFacing facing, out string state, out BossFacing drawn)
        {
            drawn = facing;
            state = action + facing;
            if (!Has(state))
            {
                drawn = BossFacing.Front;
                state = action + drawn;
            }
            if (!Has(state))
            {
                drawn = BossFacing.Right;
                state = action + drawn;
            }
            if (!Has(state)) return null;

            RuntimeAnimatorController controller = _animator.runtimeAnimatorController;
            if (controller != _clipsFrom)
            {
                _clipsFrom = controller;
                _clips = controller.animationClips;
            }
            foreach (AnimationClip clip in _clips)
                if (clip != null && clip.length > 0f && clip.name.EndsWith("_" + state, StringComparison.Ordinal)) return clip;
            return null;
        }

        /// <summary>그림을 바로 이번 프레임에 바꾼다. 뒤집기(flipX)와 그림이 한 프레임 어긋나 반대쪽을 보는 일을 막는다.</summary>
        internal void Show(string state, float progress)
        {
            _animator.Play(Hash(state), 0, progress);
            _animator.Update(0f);
        }

        bool Has(string state) => _animator.HasState(0, Hash(state));

        static int Hash(string state) => Animator.StringToHash("Base Layer." + state);
    }
}
