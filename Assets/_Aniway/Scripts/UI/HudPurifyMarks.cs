using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>화면 밖에 있는 '정화할 곳'의 방향 표시: 약해진 보스의 남은 오염 기둥(진행도 그림)과, 영구 기절한 보스의 몸.
    /// 그 자리에서 가장 가까운 화면 가장자리에 그림을 놓고 화살표가 그쪽을 가리킨다. 둘레의 HUD 칸은 피한다. 화면에 들어오면 사라진다.
    /// StageHudCombat이 하나 만들어 매 프레임 부른다. 읽기만 하고 게임은 바꾸지 않는다.</summary>
    internal sealed class HudPurifyMarks
    {
        // 표시가 다니는 네모를 화면 가장자리에서 띄우는 거리(1920×1080 기준): 버프 줄·음식 판(왼쪽 아래), 보스 막대·기둥 칸(위)을 피한다
        const float StoryLeftInset = 146f, EndlessLeftInset = 192f;   // 무한 모드는 버프 칸이 두 줄이다
        const float RightInset = 90f, BottomInset = 345f, TopInset = 312f;
        const float SkillCornerWidth = 240f, SkillCornerHeight = 435f;   // 오른쪽 아래의 스킬 원 묶음
        const float FadeRange = 0.05f;     // 화면 밖으로 이만큼(화면 크기의 비율) 나가면 다 보인다
        const float MarkGap = 74f;         // 두 표시가 겹치지 않게 띄우는 거리
        const float ArrowGap = 4f, ArrowPush = 4f, ArrowTurns = 0.8f;   // 화살표가 바깥으로 밀렸다 돌아오는 폭과 초당 횟수
        static readonly Vector2 PillarSize = new Vector2(29.6f, 52.8f), PlateSize = new Vector2(48f, 61.6f);
        static readonly Vector2 BossSize = new Vector2(49.2f, 48f), ArrowSize = new Vector2(36.8f, 41.6f);

        static float LeftInset => RunSetup.IsEndless ? EndlessLeftInset : StoryLeftInset;

        sealed class Mark
        {
            internal RectTransform Root, Arrow;
            internal Image Plate, Icon;
            internal CanvasGroup Group;
        }

        readonly RectTransform _parent;
        readonly int _siblingIndex;
        readonly HudSkin _skin;
        readonly List<Mark> _marks = new List<Mark>();
        int _shown;

        /// <summary>parent: 화면 전체를 덮는 HUD 묶음. siblingIndex: 그 안에서 그릴 순서(다른 화면 밖 표시와 같은 자리).</summary>
        internal HudPurifyMarks(RectTransform parent, int siblingIndex, HudSkin skin)
        {
            _parent = parent;
            _siblingIndex = siblingIndex;
            _skin = skin;
        }

        internal void Show(BossBrain boss, Camera camera)
        {
            _shown = 0;
            if (boss != null && boss.Health.IsAlive && camera != null)
            {
                if (boss.IsPermanentlyStunned) Point(camera, boss.Position, _skin.RoomBoss, BossSize, false);
                else if (boss.IsWeakened)
                    for (int i = 0; i < boss.PillarCount; i++)
                        if (boss.PillarProgress(i) < 1f)
                            Point(camera, boss.PillarPosition(i), _skin.Pillar(boss.PillarProgress(i)), PillarSize, true);
            }
            for (int i = _shown; i < _marks.Count; i++) _marks[i].Root.gameObject.SetActive(false);
        }

        // plate: 그림 뒤에 판을 깐다(보스 그림에는 판이 들어 있다)
        void Point(Camera camera, Vector2 target, Sprite icon, Vector2 iconSize, bool plate)
        {
            Vector2 view = camera.WorldToViewportPoint(target);
            float outside = Mathf.Max(Mathf.Max(-view.x, view.x - 1f), Mathf.Max(-view.y, view.y - 1f));
            if (outside <= 0f) return;

            Vector2 screen = _parent.rect.size;
            Vector2 at = Vector2.Scale(view, screen);
            Vector2 place = KeepApart(Inside(at, screen), screen);
            Vector2 direction = (at - place).normalized;

            Mark mark = Next();
            mark.Root.anchoredPosition = place;
            mark.Group.alpha = Mathf.Clamp01(outside / FadeRange);
            mark.Plate.enabled = plate;
            mark.Icon.sprite = icon;
            mark.Icon.rectTransform.sizeDelta = iconSize;
            float push = ArrowPush * 0.5f * (1f - Mathf.Cos(Time.unscaledTime * ArrowTurns * 2f * Mathf.PI));
            mark.Arrow.anchoredPosition = direction * (EdgeDistance((plate ? PlateSize : iconSize) * 0.5f, direction) + ArrowGap + ArrowSize.x * 0.5f + push);
            mark.Arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        // 그 자리에서 가장 가까운, HUD 칸을 피한 곳
        static Vector2 Inside(Vector2 at, Vector2 screen)
        {
            var place = new Vector2(Mathf.Clamp(at.x, LeftInset, screen.x - RightInset), Mathf.Clamp(at.y, BottomInset, screen.y - TopInset));
            if (place.x > screen.x - SkillCornerWidth) place.y = Mathf.Max(place.y, SkillCornerHeight);
            return place;
        }

        // 먼저 놓은 표시와 겹치면 화면 가운데 쪽으로 가장자리를 따라 비킨다
        Vector2 KeepApart(Vector2 place, Vector2 screen)
        {
            bool side = place.x <= LeftInset || place.x >= screen.x - RightInset;
            for (int i = 0; i < _shown; i++)
            {
                if ((_marks[i].Root.anchoredPosition - place).sqrMagnitude >= MarkGap * MarkGap) continue;
                if (side) place.y += place.y > screen.y * 0.5f ? -MarkGap : MarkGap;
                else place.x += place.x > screen.x * 0.5f ? -MarkGap : MarkGap;
            }
            return place;
        }

        // 그림(네모) 가운데에서 그 방향 가장자리까지의 거리
        static float EdgeDistance(Vector2 half, Vector2 direction) => Mathf.Min(
            half.x / Mathf.Max(0.001f, Mathf.Abs(direction.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(direction.y)));

        Mark Next()
        {
            if (_shown == _marks.Count) _marks.Add(Build());
            Mark mark = _marks[_shown++];
            mark.Root.gameObject.SetActive(true);
            return mark;
        }

        Mark Build()
        {
            var root = new GameObject("OffscreenPurify", typeof(RectTransform), typeof(CanvasGroup));
            var mark = new Mark { Root = (RectTransform)root.transform, Group = root.GetComponent<CanvasGroup>() };
            mark.Root.SetParent(_parent, false);
            mark.Root.SetSiblingIndex(_siblingIndex);
            mark.Root.anchorMin = mark.Root.anchorMax = Vector2.zero;
            mark.Root.sizeDelta = Vector2.zero;
            mark.Group.blocksRaycasts = mark.Group.interactable = false;
            mark.Plate = Picture("Plate", mark.Root);
            mark.Plate.sprite = _skin.MarkPlate;
            mark.Plate.rectTransform.sizeDelta = PlateSize;
            mark.Icon = Picture("Icon", mark.Root);
            Image arrow = Picture("Arrow", mark.Root);
            arrow.sprite = _skin.ArrowPurify;
            mark.Arrow = arrow.rectTransform;
            mark.Arrow.sizeDelta = ArrowSize;
            return mark;
        }

        static Image Picture(string name, RectTransform parent)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.raycastTarget = false;
            return image;
        }
    }
}
