using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>보스 등장 장면: 방에 들어서면 카메라가 보스에게 가서 등장 동작과 이름을 보이고 플레이어에게 돌아온다(약 2초).
    /// 장면 동안 조작을 막고 플레이어를 지키며, 싸움은 장면이 끝난 뒤 시작한다(BossBrain.IntroRoutine).
    /// Space·Enter·클릭으로 건너뛰면 카메라만 먼저 돌아오고, 보스가 움직이지 않는 시간(BossData.IntroSeconds)은 그대로다.
    /// 게임 시간으로 재서 일시정지하면 같이 멈춘다. 카메라 자리는 StageLabFlow가 정하고 여기서는 두 자리 사이를 잇는다.</summary>
    internal sealed class BossEntranceScene : IDisposable
    {
        private const int SortingOrder = 10;        // HUD(0) 위, 일시정지·설정·도감 창 아래
        private const float PanIn = 0.5f;
        private const float LeaveAt = 1.65f;        // 포효가 끝나는 때(BossData.IntroSeconds = 1.6초)
        private const float PanOut = 0.45f;
        private const float SkipPanOut = 0.3f;
        private const float SkipDelay = 0.6f;       // 들어오면서 누르던 대시·공격이 장면을 넘기지 않게
        private const float Zoom = 1.5f;            // 1080p에서 그림 한 칸이 화면 2칸 → 3칸
        private const float NameAt = 0.4f;
        private const float BarHeight = 96f;
        private static readonly Vector2 LookOffset = new Vector2(-1.7f, 0.55f);   // 보스를 오른쪽에 두고 왼쪽에 이름을 쓴다

        private readonly BossBrain _boss;
        private readonly MonoBehaviour _owner;
        private readonly PlayerInputReader _input;
        private readonly PlayerInvulnerability _protection;
        private readonly Canvas _hud;
        private readonly bool _hudWasEnabled;
        private readonly GameObject _overlay;
        private readonly RectTransform _topBar, _bottomBar;
        private readonly TitleCard _card;
        private readonly TextMeshProUGUI _skipHint;
        private float _elapsed;
        private float _leaveAt = LeaveAt;
        private float _panOut = PanOut;
        private bool _wasPaused;

        internal BossEntranceScene(BossBrain boss, int stage, string stageName, MonoBehaviour owner, Rigidbody2D player, Canvas hud)
        {
            _boss = boss;
            _boss.InEntranceScene = true;
            _owner = owner;
            _input = player.GetComponent<PlayerInputReader>();
            _protection = player.GetComponent<PlayerInvulnerability>();
            if (_input != null) _input.SetGameplayBlocked(owner, true);
            _hud = hud;
            _hudWasEnabled = hud != null && hud.enabled;
            if (_hud != null) _hud.enabled = false;

            CutsceneData cutscene = CutsceneData.Load();
            TMP_FontAsset font = cutscene != null ? cutscene.Font : null;
            _overlay = new GameObject("Boss entrance", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = _overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = _overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _card = new TitleCard(_overlay.transform, false, -40f, stage, $"{stage}스테이지 · {stageName}", boss.Data.DisplayName, null, font);
            _topBar = Bar("Top bar", 1f);
            _bottomBar = Bar("Bottom bar", 0f);
            _skipHint = CutsceneScreen.CreateSkipHint(_overlay.transform, font);
            Draw();
        }

        /// <summary>한 프레임 나아간다. 끝났거나 보스가 사라졌으면 false.</summary>
        internal bool Tick()
        {
            if (_boss == null || _boss.Current != BossBrain.State.Intro) return false;
            bool paused = Time.timeScale <= 0f;
            // 일시정지 창을 닫은 누름이 장면까지 넘기지 않게, 멈춰 있던 바로 다음 프레임의 누름은 받지 않는다
            if (!paused && !_wasPaused && CanSkip && CutscenePlayer.SkipPressed())
            {
                _leaveAt = _elapsed;
                _panOut = SkipPanOut;
            }
            _wasPaused = paused;
            _elapsed += Time.deltaTime;
            if (_protection != null) _protection.GrantProtection(0.1f);
            Draw();
            return _elapsed < _leaveAt + _panOut;
        }

        /// <summary>플레이어를 비추는 자리(position·height)를 보스를 비추는 자리 쪽으로 옮긴다. 두 자리가 모두 방 안이라 그 사이도 방 안이다.</summary>
        internal void Frame(Rect area, float aspect, ref Vector2 position, ref float height)
        {
            float closeUp = height / Zoom;
            Vector2 boss = StageLabFlow.ClampView(area, (Vector2)_boss.transform.position + LookOffset, closeUp, aspect);
            position = Vector2.Lerp(position, boss, Weight);
            height = Mathf.Lerp(height, closeUp, Weight);
        }

        public void Dispose()
        {
            if (_boss != null) _boss.InEntranceScene = false;
            if (_input != null) _input.SetGameplayBlocked(_owner, false);
            if (_hud != null) _hud.enabled = _hudWasEnabled;
            _card.Dispose();
            if (_overlay != null) Object.Destroy(_overlay);
        }

        private bool CanSkip => _elapsed >= SkipDelay && _elapsed < _leaveAt;

        // 0 = 플레이어, 1 = 보스
        private float Weight => Ease(_elapsed / PanIn) * (1f - Ease((_elapsed - _leaveAt) / _panOut));

        private static float Ease(float t) => TitleCard.Ease(t);

        private void Draw()
        {
            float bars = BarHeight * Weight;
            _topBar.sizeDelta = _bottomBar.sizeDelta = new Vector2(0f, bars);
            float since = _elapsed - NameAt;
            _card.Draw(Ease(since / 0.22f) * (1f - Ease((_elapsed - _leaveAt) / (_panOut * 0.6f))), since);
            _skipHint.enabled = CanSkip;
        }

        private RectTransform Bar(string name, float edge)
        {
            var bar = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            bar.color = Color.black;
            bar.raycastTarget = false;
            RectTransform rect = bar.rectTransform;
            rect.SetParent(_overlay.transform, false);
            rect.anchorMin = new Vector2(0f, edge);
            rect.anchorMax = new Vector2(1f, edge);
            rect.pivot = new Vector2(0.5f, edge);
            rect.anchoredPosition = rect.sizeDelta = Vector2.zero;
            return rect;
        }
    }
}
