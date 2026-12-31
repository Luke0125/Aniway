using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace AniWay
{
    /// <summary>도감의 '규칙' 쪽: 싸움 밖에서 한 판을 좌우하는 네 가지(포만감 · 교대 · 작별 · 결말)를 한 화면에 모은다.
    /// 바뀔 수 있는 수치는 적지 않고, 키 이름은 조작 설정에서 읽는다(바꾼 키도 그대로 나온다).</summary>
    internal sealed partial class FieldGuideWindow
    {
        private static readonly Vector2 RuleCardSize = new(802, 348);

        private void DrawRules()
        {
            PictureRule(new Vector2(147, 249), "포만감", "RuleSatiety",
                Point("*시간이 지나거나 스킬을 쓰면* 줄어듭니다.\n싸우는 동물은 쉬는 동물보다 빨리 줄어듭니다."),
                Point("*0이 되면* 이동과 공격이 절반으로 약해지고,\n스킬을 쓸 수 없습니다."),
                Point("{0} *음식 먹기* — 남은 동물이 나눠 먹습니다.\n음식은 적을 처치하거나 정화하면 나옵니다.", Key("Player/EatFood")));
            PictureRule(new Vector2(971, 249), "교대", "RuleSwap",
                Point("{0} · {1} · {2} *교대하기* — 나온 동물이 가까운 적에게\n속성 공격을 하고, 잠깐 움직이지 못합니다.",
                    Key("Player/Swap1"), Key("Player/Swap2"), Key("Player/Swap3")),
                Point("*체력과 포만감*은 동물마다 따로입니다.\n지친 동물은 뒤로 물리고 다른 동물로 싸우세요."),
                Point("*쓰러지면* 다른 동물이 이어서 싸웁니다.\n쓰러진 동물은 보스를 이기면 다시 일어납니다."));
            DrawFarewellRule(new Vector2(147, 619));
            DrawEndingRule(new Vector2(971, 619));
        }

        private Transform RuleCard(Vector2 at, string title, string summary = null)
        {
            Transform card = Art(_body, title, new Rect(at, RuleCardSize), _art.Menu.CardNormal, sliced: true).transform;
            Label(card, title, new Rect(30, 14, 400, 56), 38, Gold);
            Rule(card, 27, 74, 748);
            if (summary != null) Label(card, summary, new Rect(30, 80, 745, 44), 24, Soft, bold: false);
            return card;
        }

        private void PictureRule(Vector2 at, string title, string picture, params string[] lines)
        {
            const float top = 95, step = 77;
            Transform card = RuleCard(at, title);
            Transform frame = Plate(card, "Illustration Border", new Rect(30, top, 244, 226)).transform;
            Art(frame, "Illustration", new Rect(2, 2, 240, 222), _art.Image(picture));
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) Rule(card, 296, top + step * i - 3, 479);
                Label(card, lines[i], new Rect(296, top + step * i, 479, 72), 24, Soft, bold: false);
            }
        }

        private void DrawFarewellRule(Vector2 at)
        {
            Transform card = RuleCard(at, "작별", Point(RunSetup.IsEndless
                ? "1·2스테이지의 보스를 이기면 한 마리와 작별합니다. *다음 바퀴에 돌아옵니다.*"
                : "1·2스테이지의 보스를 이기면 한 마리와 작별합니다. *되돌릴 수 없습니다.*"));
            FarewellChoice(card, 128, "포식", _art.Menu.FarewellPillDevour, new Color32(255, 124, 121, 255),
                Point("떠난 동물의 *스킬*을 이어받습니다. ({0} 스킬 바꾸기)\n맞은 적에게 지금 동물의 속성 효과도 걸립니다.", Key("Player/CycleSkill")));
            FarewellChoice(card, 228, "귀향", _art.Menu.FarewellPillReturn, new Color32(136, 213, 255, 255),
                Point("떠난 동물의 *습성*을 남은 동물 모두가 이어받습니다.\n쓰러질 피해를 한 번 막는 축복도 하나 얻습니다."));
        }

        private void FarewellChoice(Transform card, float y, string title, Sprite pill, Color color, string text)
        {
            Transform row = Plate(card, title, new Rect(27, y, 748, 92)).transform;
            var badge = new Rect(18, 28, 173, 35);
            Art(row, "Pill", badge, pill);
            Label(row, title, new Rect(38, 28, 133, 35), 26, color, TextAlignmentOptions.Center);
            Art(row, "Divider", new Rect(208, 14, 1, 64), null, tint: Bronze);
            Label(row, text, new Rect(228, 3, 510, 86), 24, Soft, bold: false);
        }

        private void DrawEndingRule(Vector2 at)
        {
            Transform card = RuleCard(at, "결말",
                Point("보스를 정화하면 씨앗을 얻습니다. *씨앗의 수*에 따라 결말이 달라집니다."));
            EndingRule(card, 27, 0, 0, "0개", "새로 지은 집");
            EndingRule(card, 281, 1, 2, "1~2개", "함께 사는 집");
            EndingRule(card, 535, 3, 3, "3개", "되찾은 집");
        }

        // least부터 most까지의 씨앗이면 이 결말이다. 있어도 되고 없어도 되는 씨앗은 흐리게 그린다.
        private void EndingRule(Transform card, float x, int least, int most, string count, string ending)
        {
            Transform column = Plate(card, ending, new Rect(x, 128, 240, 192)).transform;
            for (int i = 0; i < 3; i++)
            {
                var mark = new Rect(18 + 68 * i, 16, 68, 66);
                Art(column, "Empty seed", mark, _art.Hud.JourneyEmpty);
                if (i < most) Art(column, "Seed", mark, _art.Hud.JourneySeed, tint: new Color(1f, 1f, 1f, i < least ? 1f : .4f));
            }
            Label(column, count, new Rect(0, 88, 240, 42), 27, Mint, TextAlignmentOptions.Center);
            Label(column, ending, new Rect(12, 132, 216, 44), 29, Cream, TextAlignmentOptions.Center);
        }

        private string Key(string action) => $"<b><color=#FFFFFF>{_art.KeyName(action)}</color></b>";

        // 글을 지금 언어로 바꾸고, *별표*로 감싼 말을 노랗게 칠한 뒤 값을 넣는다. 노랗게 할 말의 자리는 언어마다 번역표에서 고른다
        private static string Point(string text, params object[] values) =>
            string.Format(Regex.Replace(Words.Of(text), @"\*(.+?)\*", "<color=#FFD28A>$1</color>"), values);
    }
}
