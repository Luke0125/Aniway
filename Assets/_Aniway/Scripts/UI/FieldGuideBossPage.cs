using TMPro;
using UnityEngine;

namespace AniWay
{
    // 도감의 보스 탭: 왼쪽에서 고르면, 모든 보스에게 같은 규칙이나 그 보스의 공격·습성·대응 팁이 오른쪽에 나온다
    internal sealed partial class FieldGuideWindow
    {
        private const string UnknownName = "???";

        private int _boss;   // 0은 공통 규칙, 1부터 FieldGuideBosses.All의 차례

        private void DrawBosses()
        {
            Split();
            BossRow(0, "공통 규칙", "모든 보스", _art.Pillar);
            FieldGuideBosses.Boss[] bosses = FieldGuideBosses.All;
            for (int i = 0; i < bosses.Length; i++)
            {
                bool met = MapUnlocks.IsOpen(bosses[i].Map);
                BossRow(i + 1, met ? bosses[i].ShortName : UnknownName, met ? bosses[i].Region : StageOnly(bosses[i].Map),
                    _art.Illustration("BossFaces", (int)bosses[i].Map, StageMaps.Count), met ? Color.white : Color.black);
            }

            if (_boss == 0) DrawBossRules();
            else if (MapUnlocks.IsOpen(bosses[_boss - 1].Map)) DrawBoss(bosses[_boss - 1]);
            else DrawUnknownBoss(bosses[_boss - 1]);
        }

        private void BossRow(int row, string title, string detail, Sprite icon, Color? tint = null) =>
            ChooseRow(title, detail, icon, new Rect(171, 289 + 106 * row, 351, 84), _boss == row, () => { _boss = row; DrawPage(); }, tint);

        // ── 보스 하나 ──

        private void DrawBoss(FieldGuideBosses.Boss boss)
        {
            const float left = 608f, top = 350f, width = 1125f, height = 455f, gap = 10f, column = (width - gap) * .5f;
            Heading(StageMaps.BossOf(boss.Map), boss.Region, RegionColor(boss.Map), 240);
            int count = boss.Moves.Length, rows = (count + 1) / 2;
            float high = (height - gap * (rows - 1)) / rows;
            for (int i = 0; i < count; i++)
            {
                bool wide = i == count - 1 && i % 2 == 0;   // 홀수로 남은 마지막 것은 한 줄을 다 쓴다
                var area = new Rect(left + i % 2 * (column + gap), top + i / 2 * (high + gap), wide ? width : column, high);
                MoveCard(boss.Moves[i], area, _art.Illustration($"BossAttacks{boss.Map}", i, count), wide);
            }
            LineItem(new Rect(left, 815, width, 54), "격앙하면", boss.Enraged, Purple);
            LineItem(new Rect(left, 877, width, 54), "대응 팁", boss.Tip, Gold);
        }

        // 공격 하나: 왼쪽에 그 공격의 실제 장면, 오른쪽에 이름과 설명
        private void MoveCard(FieldGuideBosses.Move move, Rect area, Sprite scene, bool wide)
        {
            const float frame = 3f, narrow = 10f / 7f, margin = 15f;
            Color color = move.IsHabit ? Mint : Cream;
            Transform card = Plate(_body, move.Name, area).transform;
            float shape = scene.rect.width / scene.rect.height, high = area.height - frame * 2f;
            var view = new Rect(frame, frame, high * (wide ? shape : Mathf.Min(shape, narrow)), high);
            CroppedArt(card, "Illustration", view, scene, CenterOf(scene, view));

            float x = view.xMax + margin, across = area.width - x - margin;
            if (move.IsHabit)
                Label(card, "습성", new Rect(x, 9, across, 36), 22, color, TextAlignmentOptions.MidlineRight, false);
            Label(card, move.Name, new Rect(x, 9, across, 36), 28, color);
            Label(card, move.Text, new Rect(x, 48, across, area.height - 55), 23, Soft, TextAlignmentOptions.TopLeft, false)
                .textWrappingMode = TextWrappingModes.Normal;
        }

        // 그림을 늘이지 않고, 칸의 비율에 맞는 가운데만 보여 준다
        private static Rect CenterOf(Sprite scene, Rect view)
        {
            float share = view.width / view.height * scene.rect.height / scene.rect.width;
            return share < 1f ? new Rect((1f - share) * .5f, 0f, share, 1f) : new Rect(0f, (1f - 1f / share) * .5f, 1f, 1f / share);
        }

        // 아직 열리지 않은 맵의 보스는 그림자와 만나는 방법만 보인다
        private void DrawUnknownBoss(FieldGuideBosses.Boss boss)
        {
            const int first = StageLabFlow.StageCount;   // 처음부터 열려 있는 맵은 스테이지마다 하나이고, 번호가 앞선다
            Heading(UnknownName, StageOnly(boss.Map), Soft, 150);
            Banner(new Rect(608, 350, 1125, 311), _art.Illustration("BossesLocked", (int)boss.Map - first, StageMaps.Count - first));
            Label(_body, boss.HowToOpen, new Rect(608, 690, 1125, 120), 34, Soft, TextAlignmentOptions.Center, false);
        }

        // 맵의 이름을 숨기고 몇 스테이지인지만 적는다
        private static string StageOnly(StageMap map) => Words.Of("{0}스테이지", StageMaps.StageOf(map));

        private static Color RegionColor(StageMap map) => map switch
        {
            StageMap.Lab => new Color32(185, 220, 233, 255),
            StageMap.Swamp => Mint,
            StageMap.Forest => Leaf,
            StageMap.Snow => Ice,
            _ => Gold
        };

        // ── 모든 보스에게 같은 규칙 ──

        private void DrawBossRules()
        {
            Heading("공통 규칙", "모든 보스", Gold, 150);
            FlowCard(0, "HP 깎기", "공격해서 보스의 HP를 깎습니다.", Cream);
            FlowCard(1, "격앙", "약해진 보스가 강해지고, 오염 기둥 3개가 솟습니다.", Purple);
            FlowCard(2, "기둥 정화", Words.Of("기둥 가까이 서서 {0} 키를 누르고 있습니다.", Key("Player/Purify")), Mint);
            FlowCard(3, "보스 정화", "기둥을 모두 정화하면 보스가 기절합니다. 이때 정화하면 씨앗을 얻습니다.", Mint);

            Mechanic(668, "오염 기둥", "정화하는 동안 움직이거나 맞으면 끊깁니다.\n끊겨도 진행한 만큼은 천천히 줄어듭니다.", _art.Pillar, Purple);
            Mechanic(758, "처치와 정화", "격앙한 보스는 받는 피해가 줄어듭니다.\n기둥을 모두 정화하기 전에 HP가 0이 되면 처치로 끝나, 씨앗을 얻지 못합니다.", _art.Defense, Gold);
            Mechanic(848, "경직 게이지", "기본 공격과 속박·마비·넉백으로 경직 게이지를 깎습니다.\n모두 닳으면 보스가 2초 동안 경직되고, 다음 게이지는 더 깁니다.", null, Gold);
        }

        // 보스전의 차례를 실제 장면 네 장으로 보여 준다
        private void FlowCard(int step, string title, string text, Color color)
        {
            const int count = 4;
            const float width = 272f, gap = (1125f - width * count) / (count - 1);
            var view = new Rect(3, 3, width - 6, 149);
            Transform card = Plate(_body, title, new Rect(608 + step * (width + gap), 350, width, 303)).transform;
            Sprite scene = _art.Illustration("BossFlow", step, count);
            CroppedArt(card, "Illustration", view, scene, CenterOf(scene, view));
            Label(card, title, new Rect(14, 160, width - 28, 40), 28, color);
            Label(card, text, new Rect(14, 202, width - 24, 94), 23, Soft, TextAlignmentOptions.TopLeft, false)
                .textWrappingMode = TextWrappingModes.Normal;
            if (step > 0) Label(_body, "›", new Rect(608 + step * (width + gap) - gap - 7, 390, gap + 14, 60), 44, Gold, TextAlignmentOptions.Center);
        }

        private void Mechanic(float y, string title, string text, Sprite icon, Color color)
        {
            Transform row = Plate(_body, title, new Rect(608, y, 1125, 83)).transform;
            if (icon != null) Art(row, "Icon", new Rect(22, 14, 56, 56), icon, true);
            else
            {
                Plate(row, "Empty gauge", new Rect(23, 35, 53, 14));
                Art(row, "Empty gauge track", new Rect(27, 40, 45, 4), null, tint: Bronze);
            }
            Label(row, title, new Rect(95, 0, 170, 83), 29, color);
            Art(row, "Divider", new Rect(276, 15, 1, 53), null, tint: Bronze);
            Label(row, text, new Rect(298, 3, 810, 77), 24, Soft, bold: false);
        }
    }
}
