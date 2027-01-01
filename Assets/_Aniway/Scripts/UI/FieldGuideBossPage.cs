using TMPro;
using UnityEngine;

namespace AniWay
{
    // 도감의 보스 탭: 맵마다 있는 보스와, 모든 보스에게 같은 규칙
    internal sealed partial class FieldGuideWindow
    {
        private void DrawBosses()
        {
            const float left = 176f, total = 1568f, gap = 20f;
            Panel(new Rect(147, 249, 1626, 718));
            FieldGuideEntries.Boss[] bosses = FieldGuideEntries.Bosses;
            float width = (total - gap * (bosses.Length - 1)) / bosses.Length;
            for (int i = 0; i < bosses.Length; i++) BossCard(bosses[i], left + i * (width + gap), width);

            Plate(_body, "공통 기믹", new Rect(176, 596, 1568, 340));
            Label(_body, "공통 기믹", new Rect(204, 600, 500, 47), 35, Gold);
            Rule(_body, 201, 648, 1518);
            Mechanic(659, "오염 기둥과 정화", "보스가 약해져 격앙에 들어가면 오염 기둥 3개가 나타납니다.\n기둥을 모두 정화하면 보스가 기절하고, 본체를 정화할 수 있습니다.",
                _art.Pillar, Purple);
            Mechanic(747, "격앙과 피해 감소", "격앙 상태에서는 보스가 받는 피해가 감소합니다.", _art.Defense, Gold);
            Mechanic(835, "경직 게이지", "기본 공격과 속박·마비·넉백으로 경직 게이지를 깎습니다.\n모두 닳으면 보스가 2초 동안 경직되고, 다음 게이지는 더 깁니다.", null, Gold);
        }

        // 아직 열리지 않은 맵의 보스는 그림자와 여는 방법만 보인다
        private void BossCard(FieldGuideEntries.Boss boss, float x, float width)
        {
            const float top = 277f, pillWidth = 240f;
            bool open = MapUnlocks.IsOpen(boss.Map);
            string name = open ? StageMaps.BossOf(boss.Map) : boss.HowToOpen;
            Transform card = Plate(_body, name, new Rect(x, top, width, 301)).transform;

            const int first = StageLabFlow.StageCount;   // 처음부터 열려 있는 맵은 스테이지마다 하나이고, 번호가 앞선다
            Sprite scene = open
                ? _art.Illustration("Bosses", (int)boss.Map, StageMaps.Count)
                : _art.Illustration("BossesLocked", (int)boss.Map - first, StageMaps.Count - first);
            Plate(card, "Illustration Border", new Rect(12, 12, width - 24, 188));
            var view = new Rect(14, 14, width - 28, 184);   // 그림을 늘이지 않고 가운데만 보여 준다
            float across = view.width / scene.rect.width, high = view.height / scene.rect.height;
            CroppedArt(card, "Illustration", view, scene, new Rect((1f - across) * .5f, (1f - high) * .2f, across, high));

            if (!open)
            {
                Label(card, name, new Rect(22, 208, width - 44, 82), 26, Soft, TextAlignmentOptions.Center, false);
                return;
            }
            Label(card, name, new Rect(12, 202, width - 24, 46), 34, Cream, TextAlignmentOptions.Center);
            Pill(boss.Region, x + (width - pillWidth) * .5f, top + 249, pillWidth, RegionColor(boss.Map), centered: true);
        }

        private static Color RegionColor(StageMap map) => map switch
        {
            StageMap.Lab => new Color32(185, 220, 233, 255),
            StageMap.Swamp => Mint,
            StageMap.Forest => Leaf,
            StageMap.Snow => Ice,
            _ => Gold
        };

        private void Mechanic(float y, string title, string text, Sprite icon, Color color)
        {
            Transform row = Plate(_body, title, new Rect(198, y, 1524, 78)).transform;
            if (icon != null) Art(row, "Icon", new Rect(25, 11, 56, 56), icon, true);
            else
            {
                Plate(row, "Empty gauge", new Rect(26, 35, 53, 14));
                Art(row, "Empty gauge track", new Rect(30, 40, 45, 4), null, tint: Bronze);
            }
            Label(row, title, new Rect(99, 0, 315, 78), 31, color);
            Art(row, "Divider", new Rect(436, 15, 1, 48), null, tint: Bronze);
            Label(row, text, new Rect(466, 3, 1032, 72), 27, Soft, bold: false);
        }
    }
}
