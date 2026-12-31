using TMPro;
using UnityEngine;

namespace AniWay
{
    /// <summary>스테이지에 들어서면 가운데 위쪽에 스테이지 이름과 첫 방 이름을 크게 보인다(약 2.7초). 조작을 막지 않는다.
    /// 화면 전환, 안내 창, 작별 장면이 끝날 때까지 기다렸다가 나오고, 다른 방으로 넘어가면 바로 지운다.
    /// 게임 시간으로 재서 일시정지하면 같이 멈춘다.</summary>
    internal sealed class StageTitle
    {
        private const float FadeIn = 0.35f, Hold = 1.8f, FadeOut = 0.5f;
        private const float Height = 190f;   // 화면 가운데보다 위: 걸어가는 플레이어를 가리지 않게

        private readonly Transform _hud;
        private readonly TMP_FontAsset _font;
        private TitleCard _card;
        private StageLabFlow _flow;
        private bool _waiting;
        private float _startedAt;

        internal StageTitle(Transform hud, TMP_FontAsset font)
        {
            _hud = hud;
            _font = font;
        }

        internal void Show(StageLabFlow flow)
        {
            Clear();
            _flow = flow;
            _waiting = true;
        }

        internal void Clear()
        {
            _waiting = false;
            if (_card != null) _card.Dispose();
            _card = null;
        }

        /// <param name="ready">플레이어가 화면을 보고 있는가(창이나 장면이 가리지 않는가)</param>
        internal void Tick(bool ready)
        {
            if (_waiting && ready)
            {
                _waiting = false;
                _startedAt = Time.time;
                _card = new TitleCard(_hud, true, Height, _flow.StageNumber, Place, () => _flow.StageName, () => _flow.CurrentRoom.DisplayName, _font);
            }
            if (_card == null) return;

            float since = Time.time - _startedAt;
            if (since >= FadeIn + Hold + FadeOut) Clear();
            else _card.Draw(TitleCard.Ease(since / FadeIn) * (1f - TitleCard.Ease((since - FadeIn - Hold) / FadeOut)), since);
        }

        private string Place()
        {
            if (RunSetup.IsEndless) return $"{Words.Of("무한 모드")}  ·  {Words.Of("{0}바퀴", EndlessRun.Round)}";
            string stage = Words.Of("{0}스테이지", _flow.StageNumber), level = StoryLevel.ShownName;
            return level.Length > 0 ? $"{level}  ·  {stage}" : stage;
        }
    }
}
