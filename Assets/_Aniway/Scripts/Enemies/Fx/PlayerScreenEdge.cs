using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>플레이어 상태에 따라 화면 가장자리에 까는 빛: 체력이 낮거나 배고플 때의 경고(붉은·주황)와, 회복했을 때의 민트빛.
    /// 경고는 CombatOverlay(막대·숫자보다 아래)에, 회복은 자기 캔버스(정렬 −1)에 그린다. EnemyHpBars가 만들고 매 프레임 부른다.</summary>
    internal sealed class PlayerScreenEdge
    {
        readonly PlayerHealth _player;
        readonly PlayerSatiety _satiety;
        readonly float _lowHpThreshold;
        readonly Texture2D _warningEdge;
        Texture2D _recoveryEdge;
        RawImage _recoveryWash;
        float _recoveryStarted = float.NegativeInfinity;

        internal PlayerScreenEdge(PlayerHealth player, PlayerSatiety satiety, float lowHpThreshold)
        {
            _player = player;
            _satiety = satiety;
            _lowHpThreshold = lowHpThreshold;
            _warningEdge = CreateWarningEdge();
        }

        internal void Dispose()
        {
            Object.Destroy(_warningEdge);
            if (_recoveryEdge != null) Object.Destroy(_recoveryEdge);
            if (_recoveryWash != null) Object.Destroy(_recoveryWash.transform.parent.gameObject);
        }

        /// <summary>회복한 순간. 민트빛이 한 번 번진다.</summary>
        internal void PlayRecovery()
        {
            _recoveryStarted = Time.unscaledTime;
            if (_recoveryWash != null) return;

            var overlay = new GameObject("HP Recovery Screen Wash", typeof(RectTransform), typeof(Canvas));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1;   // 전투 화면 위, 파티 카드와 메뉴 아래에 그립니다.
            _recoveryEdge = CreateRecoveryEdge();
            _recoveryWash = new GameObject("Mint Glow", typeof(RectTransform)).AddComponent<RawImage>();
            RectTransform rect = _recoveryWash.rectTransform;
            rect.SetParent(overlay.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _recoveryWash.texture = _recoveryEdge;
            _recoveryWash.raycastTarget = false;
            _recoveryWash.enabled = false;
        }

        /// <summary>회복 빛을 이번 프레임의 세기로 맞춘다.</summary>
        internal void Tick()
        {
            if (_recoveryWash == null) return;
            float heal = RecoveryStrength();
            _recoveryWash.enabled = heal > 0f && !DebugGui.Hidden && _player != null && _player.IsAlive;
            if (_recoveryWash.enabled) _recoveryWash.color = new Color(.46f, 1f, .81f, .43f * heal);
        }

        /// <summary>체력이 낮거나 배고프면 이번 프레임의 경고를 그린다.</summary>
        internal void DrawWarning(CombatOverlay overlay)
        {
            if (_player == null || !_player.IsAlive) return;

            float hpRatio = (float)_player.Hp / _player.MaxHp;
            bool lowHp = _lowHpThreshold > 0f && hpRatio <= _lowHpThreshold;
            bool hungry = _satiety != null && _satiety.isActiveAndEnabled && _satiety.Current <= 0f;
            if (!lowHp && !hungry) return;

            float pulse = .5f + .5f * Mathf.Sin(Time.time * 4.2f);
            float alpha = lowHp ? Mathf.Lerp(.4f, .85f, 1f - hpRatio / _lowHpThreshold) : .30f + .30f * pulse;
            // 경고와 회복 색이 겹치면 경고를 잠시 줄여 회복을 알아보기 쉽게 합니다.
            alpha *= 1f - .75f * RecoveryStrength();
            Color hungerTint = new Color(.87f, .30f, .065f, alpha);
            Color lowHpTint = new Color(.78f, .015f, .035f, alpha);
            overlay.Edge(_warningEdge, lowHp ? Color.Lerp(lowHpTint, hungerTint, hungry ? .35f * pulse : 0f) : hungerTint);
        }

        float RecoveryStrength()
        {
            float age = Time.unscaledTime - _recoveryStarted;
            return Mathf.Clamp01(age / .07f) * (1f - Mathf.SmoothStep(0f, 1f, (age - .07f) / .53f));
        }

        static Texture2D CreateWarningEdge()
        {
            const int size = 64;
            var edge = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int nearest = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                float alpha = Mathf.Clamp01(1f - nearest / 7f);
                edge.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
            edge.Apply(false, true);
            return edge;
        }

        static Texture2D CreateRecoveryEdge()
        {
            const int size = 64;
            var edge = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            {
                float height = y / (size - 1f);
                float bottom = 1f - Mathf.SmoothStep(0f, 1f, height / .20f);
                for (int x = 0; x < size; x++)
                {
                    float width = x / (size - 1f);
                    float distance = Mathf.Min(width, 1f - width);
                    float side = 1f - Mathf.SmoothStep(0f, 1f, distance / .115f);
                    float alpha = Mathf.Max(.78f * bottom, side * Mathf.Lerp(.45f, .07f, height));
                    edge.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            edge.Apply(false, true);
            return edge;
        }
    }
}
