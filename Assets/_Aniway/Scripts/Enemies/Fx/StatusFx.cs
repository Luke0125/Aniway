using UnityEngine;

namespace AniWay
{
    internal enum StatusFxKind
    {
        Heal, SlowMud, SlowCorruption, Burn, Wet, Stun, Knockback, AttackDown, SatietyDepleted, Blessing, PurifyChannel, PurifyFade, Charm
    }

    /// <summary>상태 효과 그림을 꺼내 보여 준다. 그림은 동물과 같은 크기 기준(1m = 48픽셀)으로 그렸으므로 늘리지 않고 제 크기로 쓴다.
    /// 몸이 두 배인 보스는 크게 그린 그림(이름 끝이 Big)을 쓰고, 그림을 1.3배로 키운 엘리트만 몸과 같은 배율로 키운다.</summary>
    internal static class StatusFx
    {
        private static readonly FxSlot[] Slots = new FxSlot[((int)StatusFxKind.Charm + 1) * 2];

        /// <summary>big은 보스용 큰 그림이다. 화상·젖음·기절·정화에만 있다.</summary>
        internal static FxSlot Get(StatusFxKind kind, bool big = false)
        {
            int index = (int)kind * 2 + (big ? 1 : 0);
            return Slots[index] ??= new FxSlot { Prefab = Resources.Load<FrameFx>("StatusEffects/" + kind + (big ? "Big" : "")) };
        }

        /// <summary>몸 그림에 걸린 배율(엘리트 1.3, 나머지 1). 몸을 담은 부모에서 재므로 찌그러지는 연출에 흔들리지 않는다.</summary>
        internal static float ScaleOf(SpriteRenderer body)
        {
            Transform holder = body != null ? body.transform.parent : null;
            return holder != null ? Mathf.Abs(holder.lossyScale.x) : 1f;
        }

        internal static FrameFx Play(StatusFxKind kind, Vector2 at, float size, float opacity = 1f,
            Transform follow = null, bool unscaledTime = false)
        {
            Vector2 offset = follow != null ? at - (Vector2)follow.position : Vector2.zero;
            return FrameFx.Spawn(Get(kind), at, follow: follow, scaleMultiplier: size, followOffset: offset,
                colorOverride: new Color(1f, 1f, 1f, opacity), unscaledTime: unscaledTime);
        }
    }

    // 유지 효과는 같은 풀 인스턴스를 쓰고 상태가 끝나면 짧게 흐려집니다.
    internal struct StatusFxLoop
    {
        private FrameFx _current;
        private float _visibility;
        internal bool IsVisible => _current != null;

        internal void Refresh(StatusFxKind kind, bool active, Transform owner, Vector2 at, float size,
            float opacity, float fadeOut = 0.16f, SpriteRenderer sortRelativeTo = null, bool behind = false, bool big = false)
        {
            if (_current == null || !_current.IsFollowing(owner))
            {
                if (!active) return;
                _current = FrameFx.Spawn(StatusFx.Get(kind, big), at, follow: owner, scaleMultiplier: size,
                    followOffset: at - (Vector2)owner.position, colorOverride: new Color(1f, 1f, 1f, 0f));
                if (_current == null) return;
                _visibility = 0f;
            }
            float seconds = active ? 0.08f : fadeOut;
            _visibility = Mathf.MoveTowards(_visibility, active ? 1f : 0f, Time.deltaTime / seconds);
            if (!active && _visibility <= 0f)
            {
                Stop(owner);
                return;
            }
            _current.MoveFollowOffset(at - (Vector2)owner.position);
            _current.SetOpacity(opacity * _visibility);
            if (sortRelativeTo != null)
                _current.SortRelativeTo(sortRelativeTo, behind ? -1 : 1, behind ? owner : null);
        }

        internal void Stop(Transform owner)
        {
            if (_current != null && _current.IsFollowing(owner)) _current.Stop();
            _current = null;
            _visibility = 0f;
        }
    }
}
