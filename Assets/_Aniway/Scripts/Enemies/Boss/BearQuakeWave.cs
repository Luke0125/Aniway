using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>바닥을 타고 바깥으로 퍼지는 얼음 가시 한 물결(북극곰의 충격파). 앞쪽 줄이 솟는 동안만 맞고, 지나간 줄은 부서져 사라진다.
    /// 한 물결에는 한 번만 맞는다. 대시로 지나치면 피한 것이다.</summary>
    internal sealed class BearQuakeWave : MonoBehaviour
    {
        const int Kinds = 3, FramesPerKind = 6;
        const int Order = 1;                  // 바닥의 예고(-1) 위, 몸(10) 아래
        const float FirstRow = 0.9f;          // 발밑에는 세우지 않는다(m)
        const float RowGap = 0.45f;
        const float SpikeGap = 0.42f;         // 한 줄 안에서 가시 사이의 거리(m)
        const float WallMargin = 0.15f;

        // 물결의 앞이 줄을 지나간 거리(m)마다 보일 그림: 솟기 2장, 다 솟음, 부서짐 3장
        static readonly float[] FrameEnds = { 0.1f, 0.35f, 0.85f, 1.15f, 1.5f, 1.9f };

        readonly List<IDamageable> _hits = new List<IDamageable>();
        readonly HashSet<IDamageable> _struck = new HashSet<IDamageable>();
        BearQuakePattern _pattern;
        SpritePieces _pieces;
        Vector2 _origin;
        Vector2[] _ways;
        DamageInfo _hit;
        LayerMask _targets;
        Rect _floor;
        float _front;

        internal static BearQuakeWave Launch(BossBrain boss, BearQuakePattern pattern, Vector2 origin, Vector2[] ways, DamageInfo hit)
        {
            var wave = new GameObject("얼음 가시 물결").AddComponent<BearQuakeWave>();
            wave._pieces = new SpritePieces(wave.transform);
            wave._pattern = pattern;
            wave._origin = origin;
            wave._ways = ways;
            wave._hit = hit;
            wave._targets = boss.TargetLayers;
            wave._floor = boss.Room != null ? boss.Room.Floor : new Rect(origin - Vector2.one * pattern.Radius, Vector2.one * pattern.Radius * 2f);
            return wave;
        }

        void Update()
        {
            _front += _pattern.Speed * Time.deltaTime;
            if (_front <= _pattern.Radius) Strike();
            bool left = false;
            _pieces.Begin();
            for (float row = FirstRow; row <= _pattern.Radius; row += RowGap)
            {
                int frame = FrameOf(_front - row);
                if (_front < row) left = true;
                if (frame < 0) continue;
                left = true;
                foreach (Vector2 way in _ways) PutRow(row, way, frame);
            }
            _pieces.End();
            if (!left) Destroy(gameObject);
        }

        void Strike()
        {
            foreach (Vector2 way in _ways)
            {
                HitScan.Sector(_origin, way, _front, _pattern.HalfAngle, _targets, _hits);
                foreach (IDamageable target in _hits)
                    if (Vector2.Distance(target.Position, _origin) >= _front - _pattern.Band && _struck.Add(target))
                        target.TakeDamage(_hit);
            }
        }

        static int FrameOf(float passed)
        {
            if (passed < 0f) return -1;
            for (int i = 0; i < FrameEnds.Length; i++)
                if (passed < FrameEnds[i]) return i;
            return -1;
        }

        void PutRow(float radius, Vector2 way, int frame)
        {
            float half = _pattern.HalfAngle;
            int count = Mathf.Max(1, Mathf.RoundToInt(2f * half * Mathf.Deg2Rad * radius / SpikeGap));
            for (int i = 0; i < count; i++)
            {
                // 가시마다 늘 같은 무작위 값으로 모양과 자리를 조금씩 흩뜨린다
                float pick = Mathf.Repeat(Mathf.Sin(i * 78.2f + radius * 12.9f + way.x * 5.1f) * 43758.5f, 1f);
                float angle = -half + (i + 0.5f + (pick - 0.5f) * 0.5f) * 2f * half / count;
                Vector2 at = _origin + MathUtil.Rotate(way, angle) * (radius + (Mathf.Repeat(pick * 9f, 1f) - 0.5f) * 0.2f);
                if (at.x < _floor.xMin + WallMargin || at.x > _floor.xMax - WallMargin ||
                    at.y < _floor.yMin + WallMargin || at.y > _floor.yMax - WallMargin) continue;
                int art = (int)(pick * Kinds) * FramesPerKind + frame;
                if (art < _pattern.SpikeArt.Length) _pieces.Put(_pattern.SpikeArt[art], at, Order);
            }
        }
    }
}
