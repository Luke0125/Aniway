using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>플레이어와 같은 공격 자세를 적의 예고 이후 재생하고, 끝나거나 취소되면 걷기·대기로 돌린다.
    /// 맞음(Hurt)·비틀거림(Stagger)·쓰러짐(Down)도 여기서 재생한다. 그 그림이 없는 동물은 지금 자세 그대로 둔다.</summary>
    internal sealed class EnemyAttackMotion
    {
        readonly Animator _animator;
        RuntimeAnimatorController _clipsFrom;                    // _clips를 읽어 온 원래 컨트롤러
        AnimationClip[] _clips = Array.Empty<AnimationClip>();
        bool _playing;
        float _endsAt;

        internal EnemyAttackMotion(Animator animator) => _animator = animator;

        internal void PlayWindup(EnemyAttackData attack, float duration, bool isFollowupCharge)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || attack == null || duration <= 0f) return;
            const string followupAction = "MoveAttackFollowupWindup";
            AnimationClip clip = isFollowupCharge ? ClipFor(followupAction) : null;
            string action = attack.MovesBody ? "MoveAttackWindup" : "AttackWindup";
            if (clip != null) action = followupAction;
            else if (attack is BurstAttackData && ClipFor("BurstAttackWindup") is AnimationClip burstWindup)
            {
                action = "BurstAttackWindup";
                clip = burstWindup;
            }
            else if (attack is ShellAttackData && ClipFor("ShellAttackWindup") is AnimationClip shellWindup)
            {
                action = "ShellAttackWindup";
                clip = shellWindup;
            }
            else clip = ClipFor(action);
            if (clip == null) return;

            // The attack coroutine owns the switch to the attack state. Hold the last
            // sprite if the coroutine resumes a frame after the windup clip ends.
            PlayClip(action, clip, duration, float.PositiveInfinity);
        }

        internal void Play(EnemyAttackData attack)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || attack == null) return;
            string action = attack.MovesBody ? "MoveAttack" : "Attack";
            AnimationClip clip;
            if (attack is BurstAttackData && ClipFor("BurstAttack") is AnimationClip burst)
            {
                action = "BurstAttack";
                clip = burst;
            }
            else if (attack is ShellAttackData && ClipFor("ShellAttack") is AnimationClip shell)
            {
                action = "ShellAttack";
                clip = shell;
            }
            else clip = ClipFor(action);
            if (clip == null)
            {
                action = "Attack";
                clip = ClipFor(action);
            }
            if (clip == null) return;

            float duration = attack switch
            {
                ChargeAttackData charge => charge.Duration,
                LeapAttackData leap => leap.Duration,
                _ => clip.length,
            };
            PlayClip(action, clip, duration, Time.time + Mathf.Max(0.01f, duration));
        }

        /// <summary>맞음·비틀거림처럼 공격이 아닌 짧은 동작을 duration초 동안 보여 준다.</summary>
        internal void PlayPose(string action, float duration)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || duration <= 0f) return;
            AnimationClip clip = ClipFor(action);
            if (clip != null) PlayClip(action, clip, duration, Time.time + duration);
        }

        /// <summary>쓰러지는 동작. 마지막 그림에서 멈춰 사라질 때까지 둔다. 걸리는 시간(초)을 돌려주고, 그림이 없으면 0이다.</summary>
        internal float PlayDown()
        {
            if (_animator == null) return 0f;
            _animator.enabled = true;   // 행동이 끝날 때 멈춰 둔 것을 잠깐 다시 켠다(EnemyBrain.OnDied)
            AnimationClip clip = _animator.isActiveAndEnabled ? ClipFor("Down") : null;
            if (clip == null)
            {
                _animator.enabled = false;
                return 0f;
            }
            PlayClip("Down", clip, clip.length, float.PositiveInfinity);
            _playing = false;           // 뒤에 Stop이 불려도 일어선 그림으로 돌아가지 않는다
            return clip.length;
        }

        void PlayClip(string action, AnimationClip clip, float duration, float endsAt)
        {
            _playing = true;
            _endsAt = endsAt;
            _animator.speed = clip.length / Mathf.Max(0.01f, duration);
            _animator.Play(Animator.StringToHash("Base Layer." + action), 0, 0f);
        }

        // 상태 이름으로 원래 컨트롤러의 클립을 찾고, 엘리트처럼 덮어쓰기 컨트롤러면 실제로 재생되는 덮은 클립을 돌려준다.
        // 엘리트는 나온 뒤에 컨트롤러가 바뀌므로 그때그때 지금 컨트롤러를 본다. 재생 속도를 클립 길이로 정해서,
        // 덮은 클립(엘리트 여우 도약 0.667초)의 길이를 써야 그림이 끝까지 재생된다
        AnimationClip ClipFor(string action)
        {
            if (!_animator.HasState(0, Animator.StringToHash("Base Layer." + action))) return null;
            RuntimeAnimatorController controller = _animator.runtimeAnimatorController;
            var overrides = controller as AnimatorOverrideController;
            RuntimeAnimatorController source = overrides != null ? overrides.runtimeAnimatorController : controller;
            if (source != _clipsFrom)
            {
                _clipsFrom = source;
                _clips = source != null ? source.animationClips : Array.Empty<AnimationClip>();
            }
            foreach (AnimationClip clip in _clips)
            {
                if (clip == null || clip.length <= 0f || !clip.name.EndsWith("_" + action, StringComparison.Ordinal)) continue;
                AnimationClip played = overrides != null ? overrides[clip] : null;
                return played != null && played.length > 0f ? played : clip;
            }
            return null;
        }

        internal void Tick(bool moving)
        {
            if (_playing && Time.time >= _endsAt) Stop(moving);
        }

        internal void Stop(bool moving)
        {
            if (!_playing) return;
            _playing = false;
            if (_animator == null) return;
            _animator.speed = 1f;
            if (!_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null) return;
            int state = Animator.StringToHash(moving ? "Base Layer.Walk" : "Base Layer.Idle");
            if (_animator.HasState(0, state)) _animator.Play(state, 0, 0f);
        }
    }
}
