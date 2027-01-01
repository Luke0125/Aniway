using UnityEngine;

namespace AniWay
{
    /// <summary>포효에서 바깥으로 퍼지는 바람 고리. 바람 조각을 둥글게 세 겹 세우고 바깥으로 밀어낸다. 보이기만 한다.</summary>
    internal sealed class BearGustRing : MonoBehaviour
    {
        const int Kinds = 3, Rows = 3;
        const int Order = 11;                // 몸(10) 위로 지나간다
        const float StartRadius = 0.9f;
        const float RowGap = 0.9f;
        const float PieceGap = 0.85f;        // 둘레를 따라 조각 사이의 거리(m)
        const float Sway = 0.35f;            // 조각마다 안팎으로 어긋나는 거리(m)
        const float FadeFrom = 0.7f;         // 이때부터 조각이 한 단계씩 옅어진다

        SpritePieces _pieces;
        Sprite[] _art;
        Vector2 _center;
        float _radius, _seconds, _startedAt, _turn;

        internal static void Spread(Vector2 center, float radius, float seconds, Sprite[] art)
        {
            if (art.Length < Kinds * Rows) return;
            var ring = new GameObject("포효의 바람").AddComponent<BearGustRing>();
            ring._pieces = new SpritePieces(ring.transform);
            ring._art = art;
            ring._center = center;
            ring._radius = radius;
            ring._seconds = seconds;
            ring._startedAt = Time.time;
            ring._turn = Random.Range(0f, 360f);
        }

        void Update()
        {
            float t = (Time.time - _startedAt) / _seconds;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            float front = Mathf.Lerp(StartRadius, _radius, 1f - (1f - t) * (1f - t));   // 처음에 빠르게 퍼진다
            int fade = t > FadeFrom ? 1 : 0;
            _pieces.Begin();
            for (int row = 0; row < Rows && row + fade < Rows; row++) PutRow(front - row * RowGap, row, row + fade);
            _pieces.End();
        }

        void PutRow(float radius, int row, int strength)
        {
            if (radius < StartRadius * 0.5f) return;
            int count = Mathf.Max(8, Mathf.RoundToInt(2f * Mathf.PI * radius / PieceGap));
            for (int i = 0; i < count; i++)
            {
                float angle = _turn + (i + row * 0.5f) * 360f / count;
                float pick = Mathf.Repeat(Mathf.Sin((i + 1) * 12.9f + row * 7.3f) * 43758.5f, 1f);   // 조각마다 늘 같은 무작위 값
                Vector2 way = MathUtil.Rotate(Vector2.right, angle);
                _pieces.Put(_art[(int)(pick * Kinds) * Rows + strength], _center + way * (radius - Sway * Mathf.Repeat(pick * 7f, 1f)), Order, angle);
            }
        }
    }
}
