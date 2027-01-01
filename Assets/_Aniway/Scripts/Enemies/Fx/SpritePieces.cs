using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>작은 그림 조각 여럿을 늘어놓아 큰 모양을 만드는 도구(북극곰의 얼음길, 얼음 가시 물결, 포효의 바람).
    /// 그림을 늘리지 않으므로 픽셀 크기가 어디서나 같다.
    /// Begin → Put을 필요한 만큼 → End 순서로 부른다. 남는 조각은 지우지 않고 꺼 두었다가 다시 쓴다(오브젝트 풀링).</summary>
    internal sealed class SpritePieces
    {
        const float DepthPerMeter = 0.001f;   // 그리는 순서가 같으면 아래쪽 조각이 앞에 보이게

        readonly Transform _parent;
        readonly List<SpriteRenderer> _pieces = new List<SpriteRenderer>();
        int _used;

        internal SpritePieces(Transform parent) => _parent = parent;

        internal void Begin() => _used = 0;

        internal void Put(Sprite art, Vector2 at, int order, float angle = 0f)
        {
            if (art == null) return;
            if (_used == _pieces.Count) _pieces.Add(Make());
            SpriteRenderer piece = _pieces[_used++];
            piece.enabled = true;
            piece.sprite = art;
            piece.sortingOrder = order;
            piece.transform.SetPositionAndRotation(new Vector3(at.x, at.y, at.y * DepthPerMeter), Quaternion.Euler(0f, 0f, angle));
        }

        internal void End()
        {
            for (int i = _used; i < _pieces.Count; i++) _pieces[i].enabled = false;
        }

        SpriteRenderer Make()
        {
            var piece = new GameObject("조각").AddComponent<SpriteRenderer>();
            piece.transform.SetParent(_parent, false);
            return piece;
        }
    }
}
