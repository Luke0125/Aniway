using UnityEngine;

namespace AniWay
{
    // Shows the hazard over its two-by-two footprint and pulses during the spawn warning.
    // 그림은 위험 칸보다 사방으로 0.5m 넓습니다. 밖으로 뻗은 줄기는 장식이고 판정은 Area(2×2m)만 씁니다.
    internal sealed class ContaminationZone : MonoBehaviour
    {
        private const float WarningSeconds = 1f;
        private const float FramesPerSecond = 8f;
        private static readonly Color WarningColor = new(1f, 0.72f, 0.95f);
        private SpriteRenderer _renderer;
        private float _beganAt;
        internal Rect Area { get; private set; }
        internal bool IsActive { get; private set; }
        internal bool WarningFinished => Time.time >= _beganAt + WarningSeconds;

        internal static ContaminationZone Spawn(Transform room, Rect area, Sprite sprite, Sprite[] frames)
        {
            var root = new GameObject("오염 구역", typeof(SpriteRenderer));
            root.transform.SetParent(room, false);
            root.transform.position = area.center;
            root.transform.localScale = new Vector3(area.width, area.height, 1f);
            var zone = root.AddComponent<ContaminationZone>();
            zone.Area = area;
            zone._beganAt = Time.time;
            zone._renderer = root.GetComponent<SpriteRenderer>();
            zone._renderer.sprite = sprite;
            zone._renderer.sortingOrder = -7;
            zone._renderer.flipX = (Mathf.FloorToInt(area.xMin / area.width) & 1) != 0;
            zone._renderer.flipY = (Mathf.FloorToInt(area.yMin / area.height) & 1) != 0;
            zone._renderer.color = WarningColor;
            // 여러 칸이 똑같이 움직이지 않도록 자리마다 다른 장면에서 시작합니다.
            if (frames.Length > 1)
                root.AddComponent<AmbientFrames>().Play(frames, FramesPerSecond,
                    Mathf.FloorToInt(area.xMin) * 3 + Mathf.FloorToInt(area.yMin) * 5);
            return zone;
        }

        internal void Activate()
        {
            IsActive = true;
            _renderer.color = Color.white;
        }

        private void Update()
        {
            if (IsActive) return;
            Color color = WarningColor;
            float elapsed = (Time.time - _beganAt) / WarningSeconds;
            float pulse = 0.5f + 0.5f * Mathf.Cos(elapsed * 4f * Mathf.PI);
            color.a = Mathf.Lerp(0.48f, 1f, pulse);
            _renderer.color = color;
        }
    }
}
