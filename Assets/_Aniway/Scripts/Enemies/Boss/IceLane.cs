using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>북극곰이 달려간 자리에 남는 얼음길. 다치지는 않는다. 위에서는 걸음이 미끄러지고(PlayerMovement) 맞으면 더 멀리 밀려나며
    /// (PlayerBossEffects), 북극곰은 더 멀리 달린다(BearRushPattern). 지나간 순서대로 얼고, 시간이 지나면 같은 순서로 녹는다.</summary>
    internal sealed class IceLane : MonoBehaviour
    {
        const int Kinds = 3, FramesPerKind = 9, FrozenFrame = 4;
        const int FirstSlippery = 2, LastSlippery = 6;      // 이 그림들이 보이는 동안만 빙판이다
        const int ScratchesPerKind = 2;
        // 바닥(-12)과 움직이는 바닥 그림(-11) 위, 그림자(-2)와 공격 예고(-1) 아래.
        // 겹친 얼음길이 하나로 이어져 보이게, 조각마다가 아니라 층마다 순서를 나눈다
        const int RimOrder = -10, FaceOrder = -9, CoreOrder = -8, ScratchOrder = -7, ShineOrder = -6;

        struct Patch
        {
            public Vector2 At;
            public float BornAt;
            public int Kind;
        }

        static readonly List<IceLane> Lanes = new List<IceLane>();

        readonly List<Patch> _patches = new List<Patch>();
        IceLaneData _data;
        SpritePieces _pieces;
        Vector2 _origin, _way;
        float _angle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Lanes.Clear();

        /// <summary>origin에서 way 쪽으로 뻗을 얼음길을 놓기 시작한다. 달린 만큼 ReachTo로 늘린다.</summary>
        internal static IceLane Lay(IceLaneData data, Vector2 origin, Vector2 way)
        {
            if (data == null) return null;
            var lane = new GameObject("얼음길").AddComponent<IceLane>();
            lane._data = data;
            lane._origin = origin;
            lane._way = way.normalized;
            lane._angle = MathUtil.AngleOf(way);
            lane.ReachTo(0f);
            return lane;
        }

        internal void ReachTo(float distance)
        {
            while (_patches.Count * _data.Spacing <= distance)
                _patches.Add(new Patch
                {
                    At = _origin + _way * (_patches.Count * _data.Spacing),
                    BornAt = Time.time,
                    Kind = Random.Range(0, Kinds),
                });
        }

        /// <summary>at이 빙판이면 그 값과 녹는 시각을 돌려준다.</summary>
        internal static bool TryFind(Vector2 at, out IceLaneData data, out float meltsAt)
        {
            data = null;
            meltsAt = 0f;
            foreach (IceLane lane in Lanes)
                foreach (Patch patch in lane._patches)
                {
                    int frame = lane.FrameOf(patch);
                    if (frame < FirstSlippery || frame > LastSlippery) continue;
                    if ((at - patch.At).sqrMagnitude > lane._data.HalfWidth * lane._data.HalfWidth) continue;
                    data = lane._data;
                    meltsAt = Mathf.Max(meltsAt, patch.BornAt + lane._data.Seconds);
                }
            return data != null;
        }

        void Awake() => _pieces = new SpritePieces(transform);
        void OnEnable() => Lanes.Add(this);
        void OnDisable() => Lanes.Remove(this);

        // 다 녹았으면 -1
        int FrameOf(Patch patch)
        {
            float age = Time.time - patch.BornAt;
            if (age < _data.Seconds) return Mathf.Min(FrozenFrame, (int)(age * _data.FreezeFramesPerSecond));
            int frame = FrozenFrame + 1 + (int)((age - _data.Seconds) * _data.MeltFramesPerSecond);
            return frame < FramesPerKind ? frame : -1;
        }

        void Update()
        {
            bool left = false;
            _pieces.Begin();
            foreach (Patch patch in _patches)
            {
                int frame = FrameOf(patch);
                if (frame < 0) continue;
                left = true;
                int art = patch.Kind * FramesPerKind + frame;
                Put(_data.Rims, art, patch.At, RimOrder);
                Put(_data.Faces, art, patch.At, FaceOrder);
                Put(_data.Cores, art, patch.At, CoreOrder);
                Put(_data.Shines, art, patch.At, ShineOrder);
                if (frame < FirstSlippery || frame > LastSlippery) continue;
                bool faint = frame < 3 || frame > 5;
                Put(_data.Scratches, patch.Kind * ScratchesPerKind + (faint ? 1 : 0), patch.At, ScratchOrder, _angle);
            }
            _pieces.End();
            if (!left) Destroy(gameObject);
        }

        void Put(Sprite[] art, int index, Vector2 at, int order, float angle = 0f)
        {
            if (index < art.Length) _pieces.Put(art[index], at, order, angle);
        }
    }
}
