namespace AniWay
{
    /// <summary>도감의 보스 탭에 적는 글: 보스마다 쓰는 공격과 습성, 격앙했을 때, 대응 팁.
    /// 공격의 차례는 그림 띠 Resources/FieldGuide/BossAttacks{맵}의 칸 차례와 같다. 바뀔 수 있는 수치는 적지 않는다.</summary>
    internal static class FieldGuideBosses
    {
        internal readonly struct Move
        {
            internal readonly string Name, Text;
            internal readonly bool IsHabit;   // 습성: 플레이어의 행동이나 시간에 반응해 따로 일어나는 것
            internal Move(string name, string text, bool isHabit = false) { Name = name; Text = text; IsHabit = isHabit; }
        }

        internal readonly struct Boss
        {
            internal readonly StageMap Map;
            internal readonly string ShortName, Region, Enraged, Tip, HowToOpen;   // HowToOpen: 나중에 열리는 맵의 보스만
            internal readonly Move[] Moves;
            internal Boss(StageMap map, string shortName, string region, Move[] moves, string enraged, string tip, string howToOpen = null)
            {
                Map = map;
                ShortName = shortName;
                Region = region;
                Moves = moves;
                Enraged = enraged;
                Tip = tip;
                HowToOpen = howToOpen;
            }
        }

        // 보스 탭의 차례(스테이지 차례)
        internal static readonly Boss[] All =
        {
            new(StageMap.Lab, "연구원", "1스테이지 · 실험실", new Move[]
                {
                    new("주사기 투척", "주사기 세 개를 부채꼴로 던집니다. 옆으로 비켜 피하세요."),
                    new("탄막 장치", "방에 장치를 놓습니다. 장치는 잠시 돌면서 세 방향으로 탄을 쏩니다."),
                    new("오염 가스통", "가스통을 던져 바닥에 가스를 남깁니다. 안에 있으면 계속 피해를 받습니다."),
                    new("경비 드론", "경비 드론을 불러 함께 싸웁니다. 드론은 붉은 선으로 예고한 뒤 레이저를 쏩니다.")
                },
                "탄막 장치를 두 곳에 놓습니다.",
                "드론부터 처치하세요. 장치에서 멀어질수록 탄 사이가 넓어집니다."),
            new(StageMap.Swamp, "악어", "2스테이지 · 늪지대", new Move[]
                {
                    new("물어뜯기", "정면을 부채꼴로 크게 뭅니다."),
                    new("꼬리치기", "등 뒤를 꼬리로 친 뒤, 물어뜯기와 데스롤로 이어 갑니다."),
                    new("데스롤", "물고 늘어져 움직이지 못하게 하고 출혈을 줍니다. 교대하면 풀려납니다."),
                    new("매복", "땅속으로 들어가 발밑에서 솟아오릅니다. 바닥의 진흙도 함께 터집니다."),
                    new("진흙 덩어리", "진흙을 던져 바닥에 장판을 남깁니다. 위에 서 있으면 느려집니다.")
                },
                "물어뜯을 때 앞으로 뛰어들고, 움직임이 빨라집니다.",
                "데스롤에 잡히면 바로 교대하세요. 매복이 보이면 진흙에서 벗어나세요."),
            new(StageMap.Forest, "극락조", "2스테이지 · 숲", new Move[]
                {
                    new("깃털 부채", "깃털을 부채꼴로 던지고, 다시 겨눠 한 번 더 던집니다."),
                    new("철사 꼬리 채찍", "긴 꼬리로 앞쪽 세 방향을 차례로 휩씁니다."),
                    new("깜짝 구애", "날아와 바로 옆에 내려앉습니다. 닿으면 피해를 받고 곧바로 홀립니다."),
                    new("구애의 춤", "빛의 고리 안에 있으면 홀려서 극락조 쪽으로 걸어갑니다."),
                    new("가면 분신", "연기 속에서 셋으로 나뉩니다. 발밑에 그림자가 있는 쪽이 진짜입니다."),
                    new("무대 쓸기", "무대 위에서 스킬을 쓰면 치우러 달려옵니다. 치우는 동안 받는 피해가 늘어납니다.", isHabit: true)
                },
                "더 가까이 다가오고, 깃털과 춤의 빛이 늘어납니다.",
                "홀리면 바로 대시하거나 교대하세요. 날아올 때는 원이 멈춘 뒤에 벗어나세요.",
                "오염된 악어를 정화하면\n만날 수 있습니다."),
            new(StageMap.Desert, "전갈", "3스테이지 · 사막", new Move[]
                {
                    new("엇갈리는 집게", "양쪽 집게로 한 번씩, 좌우를 번갈아 벱니다."),
                    new("부채꼴 독침", "꼬리에서 독침을 부채꼴로 쏘고, 방향을 조금 틀어 한 번 더 쏩니다."),
                    new("모래 가르기", "땅속으로 줄을 따라 지나가고, 잠시 뒤 그 줄이 터집니다."),
                    new("꼬리 세 번 찍기", "꼬리로 발밑을 세 번 찍습니다. 마지막은 넓고, 찍은 뒤 빈틈이 큽니다."),
                    new("모래 파도", "방을 가로지르는 모래 파도를 일으킵니다. 닿으면 피해를 받습니다.", isHabit: true)
                },
                "모래 파도가 방 전체를 쓸고 갑니다. 대시로 통과하세요.",
                "꼬리가 땅에 박혀 있는 동안이 가장 좋은 반격 기회입니다."),
            new(StageMap.Snow, "북극곰", "3스테이지 · 설산", new Move[]
                {
                    new("휘두르기", "앞발로 세 번 휘두르며 다가옵니다. 마지막은 넓고 세게 밀어냅니다."),
                    new("빙판 돌진", "예고한 줄로 달려와 밀쳐 냅니다. 지나간 자리는 얼어붙습니다."),
                    new("포효", "크게 울부짖어 주변을 밀어냅니다. 맞으면 곧바로 돌진이 이어집니다."),
                    new("충격파", "땅을 내리찍어 세 갈래 충격파를 보냅니다. 갈래 사이가 안전합니다."),
                    new("눈사태", "격앙하면 하늘에서 눈덩이를 떨어뜨립니다."),
                    new("예민한 코", "싸우는 동안 음식을 먹으면 냄새를 맡고 달려옵니다. 벽에 부딪히면 기절합니다.", isHabit: true)
                },
                "돌진이 두 번 이어지고, 충격파도 한 번 늘어납니다.",
                "벽을 등지고 있다가 옆으로 피하면, 곰이 벽에 부딪혀 기절합니다.",
                "오염된 전갈을 정화하면\n만날 수 있습니다.")
        };
    }
}
