using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>동물이 머리에 쓴 왕관 그림. 어떤 왕관인지는 다른 동물에게서 이어받은 것으로 정해지고, 자리는 몸 그림의 프레임마다 머리를 따라간다.
    /// 플레이어의 몸(PlayerCrownDisplay)과 작별 장면의 몸(FarewellActor)이 같이 쓴다.</summary>
    internal sealed class CrownView
    {
        internal enum Kind { None, Predation1, Predation2, Homecoming1, Homecoming2, Coexistence }

        // 밑단 높이는 PNG 피벗에서 왕관 띠의 가운데 밑면까지 잰 픽셀입니다.
        private static readonly (string Name, int RightWidth, int LeftWidth, int RightBand, int LeftBand, float Size)[] Art =
        {
            default,
            ("Predation_1", 212, 210, 23, 25, 1f),
            ("Predation_2", 308, 308, 39, 37, 1.22f),
            ("Homecoming_1", 246, 238, 25, 22, 1f),
            ("Homecoming_2", 332, 326, 33, 33, 1.22f),
            ("Coexistence", 310, 308, 39, 35, 1.22f),
        };

        private static readonly Sprite[,] Sprites = new Sprite[Art.Length, 2];
        private static readonly bool[,] Loaded = new bool[Art.Length, 2];
        private readonly Transform _anchor;
        private readonly SpriteRenderer _body;
        private readonly SpriteRenderer _visual;
        private Sprite _headFrame;
        private Vector2 _headPosition;
        private bool _hasHead;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => System.Array.Clear(Loaded, 0, Loaded.Length);

        /// <param name="anchor">몸 그림의 자식. 머리 자리로 옮기고 그 아래에 왕관 그림을 만든다</param>
        internal CrownView(Transform anchor, SpriteRenderer body)
        {
            _anchor = anchor;
            _body = body;
            var visual = new GameObject("CrownVisual");
            visual.transform.SetParent(anchor, false);
            _visual = visual.AddComponent<SpriteRenderer>();
            _visual.sharedMaterial = body.sharedMaterial;
            _visual.enabled = false;
        }

        /// <summary>처음부터 count번째까지의 작별로 정해지는 왕관. slot은 왕관을 쓸 동물의 칸이다.
        /// 무한 모드에서는 떠났던 동물도 돌아와 왕관을 쓰는데, 제가 남긴 것은 세지 않는다.</summary>
        internal static Kind After(IReadOnlyList<PlayerFarewellRecord> gifts, int count, int slot = -1)
        {
            int predation = 0, homecoming = 0;
            for (int i = 0; i < count && i < gifts.Count; i++)
            {
                if (gifts[i].SlotIndex == slot) continue;
                if (gifts[i].Method == PlayerAnimalStatus.Consumed) predation++;
                else if (gifts[i].Method == PlayerAnimalStatus.Returned) homecoming++;
            }
            if (predation > 0 && homecoming > 0) return Kind.Coexistence;
            if (predation > 0) return predation == 1 ? Kind.Predation1 : Kind.Predation2;
            if (homecoming > 0) return homecoming == 1 ? Kind.Homecoming1 : Kind.Homecoming2;
            return Kind.None;
        }

        internal void Hide()
        {
            if (_visual != null) _visual.enabled = false;
        }

        /// <summary>몸이 지금 보이는 프레임의 머리에 왕관을 씌운다. 머리 자리를 모르는 그림이면 숨긴다.</summary>
        internal void Show(Kind crown, string animalId, float alpha)
        {
            if (_headFrame != _body.sprite)
            {
                _headFrame = _body.sprite;
                _hasHead = PlayerCrownAnchors.TryGetPosition(_headFrame, out _headPosition);
            }
            if (crown == Kind.None || !_hasHead)
            {
                _visual.enabled = false;
                return;
            }

            bool mirroredParent = _body.transform.lossyScale.x < 0f;
            bool left = _body.flipX ^ mirroredParent;
            Sprite sprite = GetSprite(crown, left);
            _visual.enabled = sprite != null;
            if (sprite == null) return;

            _anchor.localPosition = new Vector3(_body.flipX ? -_headPosition.x : _headPosition.x, _headPosition.y, 0f);
            if (_visual.sprite != sprite) _visual.sprite = sprite;
            _visual.flipX = mirroredParent;
            _visual.color = new Color(1f, 1f, 1f, alpha);
            _visual.sortingLayerID = _body.sortingLayerID;
            _visual.sortingOrder = _body.sortingOrder + 1;
            var art = Art[(int)crown];
            // 머리는 프레임에 맞춰 움직이고 왕관 너비는 동물과 왕관 종류에 고정합니다.
            float desiredWidth = PlayerCrownAnchors.WorldWidth(animalId) * art.Size;
            float unitsPerPixel = desiredWidth / (left ? art.LeftWidth : art.RightWidth);
            float scale = unitsPerPixel * sprite.pixelsPerUnit;
            _visual.transform.localScale = new Vector3(scale, scale, 1f);
            // 크기가 달라져도 띠가 머리에서 뜨지 않도록 PNG 자체의 여백을 보정합니다.
            _visual.transform.localPosition = Vector3.down * ((left ? art.LeftBand : art.RightBand) * unitsPerPixel);
        }

        private static Sprite GetSprite(Kind crown, bool left)
        {
            int style = (int)crown;
            int direction = left ? 1 : 0;
            if (!Loaded[style, direction])
            {
                string suffix = left ? "_Left" : "_Right";
                Sprites[style, direction] = Resources.Load<Sprite>("AniWayCrowns/" + Art[style].Name + suffix);
                Loaded[style, direction] = true;
            }
            return Sprites[style, direction];
        }
    }
}
