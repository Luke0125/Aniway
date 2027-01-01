using System.Text;
using UnityEngine;

namespace AniWay
{
    /// <summary>악어 데스롤에 잡혀 있는 동안 플레이어 머리 위에 '교대로 탈출 [2][3]'을 띄운다. 극락조에게 홀린 동안에는 대시로도 풀리므로,
    /// 대시할 수 있으면 '대시로 탈출 [Shift]'를 대신 띄운다. 데스롤은 교대하면 풀리는데, 화면 구석 상태 줄의 작은 글자만으로는 놓치기 쉬워서 보고 있는 곳(머리 위)에 보인다.
    /// 지금 교대할 수 있는 동물(살아 있고 조작 중이 아닌 칸)의 키만 적고, 키 이름은 입력 설정에서 읽는다(키를 바꿔도 맞게).
    /// 교대 재사용 대기 중이면 남은 시간을 같이 적는다. 플레이어 쪽 HUD(StageHudParty)가 시작할 때 플레이어에 붙인다.
    /// 글자는 전투 표시 화면(CombatOverlay)에 그린다.</summary>
    [DefaultExecutionOrder(1110)]   // 머리 위 HP 막대(EnemyHpBars 1100)가 이번 프레임의 자리를 정한 뒤에 그 위에 놓는다
    public sealed class DeathRollSwapHint : MonoBehaviour
    {
        static readonly string[] SwapActions = { "Player/Swap1", "Player/Swap2", "Player/Swap3" };
        static readonly Color TextColor = new Color(1f, 0.85f, 0.4f);
        const int FontSize = 22;
        const float AboveHead = 0.35f;   // 머리 위끝에서 이만큼(m) 위에 띄운다

        readonly StringBuilder _keys = new StringBuilder();
        PlayerBossEffects _effects;
        PlayerPartyController _party;
        PlayerInputReader _input;
        PlayerDash _dash;

        void Awake()
        {
            _effects = GetComponent<PlayerBossEffects>();
            _party = GetComponent<PlayerPartyController>();
            _input = GetComponent<PlayerInputReader>();
            _dash = GetComponent<PlayerDash>();
        }

        void LateUpdate()
        {
            if (DebugGui.Hidden || _effects == null || _party == null || _input == null ||
                !(_effects.HasDeathRoll || _effects.IsCharmed)) return;
            string text = Escape();
            if (text == null) return;   // 빠져나갈 길이 없으면 띄우지 않는다
            Camera cam = Camera.main;
            SpriteRenderer body = _party.BodyRenderer;
            CombatOverlay overlay = cam != null && body != null ? CombatOverlay.Get(cam) : null;
            if (overlay == null) return;

            overlay.Word(text, Place(cam, body), FontSize, TextColor);
        }

        // 지금 빠져나갈 수 있는 길. 없으면 null
        string Escape()
        {
            if (!_effects.HasDeathRoll && _dash != null && _dash.CooldownRemaining <= 0f)
                return Words.Of("대시로 탈출 {0}", "[" + _input.KeyName("Player/Dash") + "]");
            string keys = SwapKeys();
            if (keys.Length == 0) return null;   // 교대할 동물이 없다
            string text = Words.Of("교대로 탈출 {0}", keys);
            float wait = _party.ManualCooldownRemaining;
            return wait > 0f ? text + " · " + Words.Of("{0:0.0}초 뒤", wait) : text;
        }

        // 머리 위 HP 막대가 그려져 있으면 그 틀 바로 위에, 없으면 몸 그림 위끝 위에 놓는다(화면 픽셀, 위로 갈수록 y가 크다)
        static Vector2 Place(Camera cam, SpriteRenderer body)
        {
            Rect bar = EnemyHpBars.PlayerBarArea;
            if (bar.width > 0f) return new Vector2(bar.center.x, bar.yMax + (FontSize * 0.6f + 4f) * DebugGui.Scale);
            Bounds bounds = BodyBounds.Of(body);
            return cam.WorldToScreenPoint(new Vector2(bounds.center.x, bounds.max.y + AboveHead));
        }

        // 지금 바꿀 수 있는 칸의 키만 [2][3]처럼 붙인다
        string SwapKeys()
        {
            _keys.Clear();
            for (int i = 0; i < SwapActions.Length; i++)
                if (i != _party.CurrentSlotIndex && _party.IsPlayable(i))
                    _keys.Append('[').Append(_input.KeyName(SwapActions[i])).Append(']');
            return _keys.ToString();
        }
    }
}
