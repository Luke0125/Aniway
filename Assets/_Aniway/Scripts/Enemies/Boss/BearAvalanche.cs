using UnityEngine;

namespace AniWay
{
    /// <summary>눈사태가 이어지는 동안 눈덩이를 하나씩 떨어뜨린다. 보스가 기절하거나 쓰러지면 떨어지던 것까지 함께 없어진다(BossHazards).</summary>
    internal sealed class BearAvalanche : MonoBehaviour
    {
        BossBrain _boss;
        BearAvalanchePattern _pattern;
        System.Random _rng;   // 눈덩이 자리만 고른다 → 보스가 공격을 고르는 순서는 시드마다 그대로다
        float _endsAt, _nextAt;
        int _count;

        internal static BearAvalanche Begin(BossBrain boss, BearAvalanchePattern pattern)
        {
            var avalanche = new GameObject("눈사태").AddComponent<BearAvalanche>();
            avalanche._boss = boss;
            avalanche._pattern = pattern;
            avalanche._rng = new System.Random(boss.Rng.Next());
            avalanche._endsAt = Time.time + pattern.Seconds;
            avalanche._nextAt = Time.time;
            return avalanche;
        }

        void Update()
        {
            if (_boss == null || Time.time >= _endsAt)
            {
                Destroy(gameObject);
                return;
            }
            if (Time.time < _nextAt) return;
            _nextAt += _pattern.Gap;
            Drop(NextSpot());
        }

        void Drop(Vector2 land)
        {
            LobAttackData lump = _pattern.Lump;
            LobProjectile lob = Instantiate(lump.Prefab.GetComponent<LobProjectile>(), land, Quaternion.identity);
            lob.Landed += at => FrameFx.Spawn(_pattern.BurstArt, at);
            lob.Launch(lump, 1f, _boss.TargetLayers, land + Vector2.up * _pattern.FallHeight, land,
                warningElement: _boss.Data.Element, bossPreview: true);
            FrameFx.Spawn(_pattern.LumpArt, lob.Drop.position, follow: lob.Drop);
            _boss.Hazards.Add(lob.gameObject);
        }

        // 동물이 선 자리 → 그 둘레 → 방 아무 데나, 차례로
        Vector2 NextSpot()
        {
            int turn = _count++ % _pattern.AimEvery;
            Rect floor = _boss.Room.Floor;
            Vector2 target = _boss.TargetPosition;
            if (turn == 0) return Inside(floor, target);
            if (turn % 2 == 0)
                return Inside(floor, new Vector2(Mathf.Lerp(floor.xMin, floor.xMax, Next()), Mathf.Lerp(floor.yMin, floor.yMax, Next())));
            float distance = Mathf.Lerp(_pattern.AroundDistance.x, _pattern.AroundDistance.y, Next());
            return Inside(floor, target + MathUtil.Rotate(Vector2.right, Next() * 360f) * distance);
        }

        float Next() => (float)_rng.NextDouble();

        Vector2 Inside(Rect floor, Vector2 at)
        {
            float margin = _pattern.Lump.LandRadius;
            return new Vector2(Mathf.Clamp(at.x, floor.xMin + margin, floor.xMax - margin), Mathf.Clamp(at.y, floor.yMin + margin, floor.yMax - margin));
        }
    }
}
