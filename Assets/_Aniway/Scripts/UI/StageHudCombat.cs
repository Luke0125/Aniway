using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 가운데의 전투 정보: 위쪽 웨이브 판 · 보스 체력·경직 막대(이름·상태, 격앙 전 35% 선) · 오염 기둥 3개, 화면 가운데 방 이름 띠,
    /// 정화 게이지, 화면 밖 적 화살표(네 방향, 그쪽 적 수), 화면 밖의 정화할 곳(HudPurifyMarks), 첫 판 안내 카드(HudHints).
    /// 띠는 줄 세우기(큐): 방에 들어가면 방 이름 → 웨이브가 시작되면 '웨이브 n' → 다 깨면 '방 클리어'를 차례로 1.5초씩 보인다.
    /// 띠가 떠 있는 동안은 띠 자리를 DebugGui에 알린다 → 띠와 겹치는 적 머리 위 표시(IMGUI — 캔버스보다 위에 그려진다)는 그리지 않는다.</summary>
    [DefaultExecutionOrder(220)]
    public sealed class StageHudCombat : MonoBehaviour
    {
        private const float BossNameWidth = 320f, BossNameShift = 6f;   // 이름판은 그림의 가운데보다 6칸 오른쪽에 있다

        [SerializeField] private StageLabFlow _flow;
        [SerializeField] private GameObject _player;
        [SerializeField] private Camera _camera;
        [SerializeField] private HudSkin _skin;
        [Header("웨이브")]
        [SerializeField] private GameObject _wavePanel;
        [SerializeField] private TMP_Text _waveTitle, _waveDetail;
        [Header("보스")]
        [SerializeField] private GameObject _bossPanel, _pillarPanel;
        [SerializeField] private TMP_Text _bossName;
        [SerializeField] private Image _bossFill, _staggerFill;
        [Tooltip("격앙 전에만 표시하는 35% 선. 보스 막대의 자식이다")]
        [SerializeField] private RectTransform _weakMarker;
        [SerializeField] private Image[] _pillars = new Image[0];
        [Header("방 이름 띠")]
        [SerializeField] private GameObject _banner;
        [SerializeField] private TMP_Text _bannerText;
        [SerializeField, Min(0f)] private float _bannerSeconds = 1.5f;
        [Header("정화 게이지")]
        [SerializeField] private GameObject _purifyPanel;
        [SerializeField] private Image _purifyFill;
        [Header("화면 밖 적: 왼쪽·오른쪽·위·아래")]
        [SerializeField] private GameObject[] _edgeMarks = new GameObject[0];
        [SerializeField] private TMP_Text[] _edgeCounts = new TMP_Text[0];
        // 카메라 여유·반투명(HudScreenBands·HudOcclusionFade)이 읽는 위쪽 판: 보스 체력바 · 기둥 칸 · 웨이브 띠 순서
        internal GameObject[] TopPanels => new[] { _bossPanel, _pillarPanel, _wavePanel };
        internal GameObject WavePanel => _wavePanel;
        internal RectTransform HintCard => _hints != null ? _hints.Card : null;

        private readonly int[] _offscreen = new int[4];
        private readonly Queue<System.Func<string>> _bannerQueue = new Queue<System.Func<string>>();
        private readonly Vector3[] _bannerCorners = new Vector3[4];
        private Canvas _canvas;
        private PlayerPurification _purification;
        private HudPurifyMarks _purifyMarks;
        private HudHints _hints;
        private StageTitle _stageTitle;
        private StageLabRoom _lastRoom;
        private int _shownStage;
        private int _shownWave;
        private bool _shownClear;
        private System.Func<string> _bannerWords;   // 지금 띠에 보이는 글
        private float _bannerUntil;

        private void Awake()
        {
            _purification = _player.GetComponent<PlayerPurification>();
            _canvas = _banner.GetComponentInParent<Canvas>().rootCanvas;
            _stageTitle = new StageTitle(_canvas.transform, _bannerText.font);
            // 보스 이름은 늘 한 줄: 긴 이름(영어)은 접히지 않고 글자가 작아진다. 이름판 안쪽 너비까지 쓴다
            _bossName.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform name = _bossName.rectTransform;
            name.sizeDelta = new Vector2(BossNameWidth, name.sizeDelta.y);
            name.anchoredPosition = new Vector2(BossNameShift, name.anchoredPosition.y);
            if (_edgeMarks.Length == 0) return;
            // 화면 밖 표시와 같은 묶음, 같은 그리기 순서에 코드로 만든다
            var layer = (RectTransform)_edgeMarks[0].transform.parent;
            int order = _edgeMarks[0].transform.GetSiblingIndex();
            _purifyMarks = new HudPurifyMarks(layer, order, _skin);
            _hints = gameObject.AddComponent<HudHints>();
            _hints.Build(layer, order, _skin, _waveTitle.font, _player, _flow, _camera);
        }

        private void OnDisable() => DebugGui.CoveredArea = Rect.zero;

        private void LateUpdate()
        {
            StageLabRoom room = _flow.CurrentRoom;
            RoomWaves waves = room.Waves;
            if (_lastRoom != room)
            {
                // 새 방: 앞 방의 띠는 지우고 방 이름부터 보인다. 새 스테이지의 첫 방은 큰 스테이지 이름과 함께,
                // 보스 방은 곧바로 시작하는 등장 장면의 카드에 보인다
                _lastRoom = room;
                _shownWave = 0;
                _shownClear = waves != null && waves.IsCleared;
                _bannerQueue.Clear();
                _bannerUntil = 0f;
                _stageTitle.Clear();
                if (_flow.StageNumber != _shownStage) _stageTitle.Show(_flow);
                else if (room.Boss == null) AnnounceRoom(room);
                _shownStage = _flow.StageNumber;
            }
            _stageTitle.Tick(Time.timeScale > 0f && !SceneFader.IsBusy && _canvas.enabled);

            bool active = waves != null && waves.IsStarted && !waves.IsCleared;
            _wavePanel.SetActive(active);
            if (active) ShowWave(waves);
            if (waves != null && waves.IsCleared && !_shownClear)
            {
                _shownClear = true;
                Announce(() => Words.Of("방 클리어"));
            }
            ShowBanner();

            var boss = room.Boss != null ? room.Boss.Boss : null;
            ShowBoss(boss);
            ShowPurify(boss);
            ShowEdges(room, active);
            _purifyMarks?.Show(boss, _camera);
        }

        private void ShowWave(RoomWaves waves)
        {
            _waveTitle.text = Words.Of("웨이브 {0}/{1}", waves.StartedWaves, waves.WaveCount);
            float? next = waves.NextWaveWarningRemaining;
            _waveDetail.text = Words.Of("남은 적 {0}", waves.RemainingEnemies) +
                (next.HasValue ? " · " + Words.Of("다음 웨이브 {0}초", Mathf.CeilToInt(next.Value)) : "");
            if (_shownWave == waves.StartedWaves) return;
            _shownWave = waves.StartedWaves;
            AnnounceWave(_shownWave);
        }

        private void AnnounceRoom(StageLabRoom room) => Announce(() => room.DisplayName);
        private void AnnounceWave(int wave) => Announce(() => Words.Of("웨이브 {0}", wave));

        // 띠의 글은 보이는 동안 계속 다시 적는다 → 그사이 언어를 바꿔도 따라간다
        private void Announce(System.Func<string> words)
        {
            if (!string.IsNullOrEmpty(words())) _bannerQueue.Enqueue(words);
        }

        // 지금 띠가 끝났고 기다리는 글이 있으면 다음 글을 보인다
        private void ShowBanner()
        {
            if (Time.time >= _bannerUntil && _bannerQueue.Count > 0)
            {
                _bannerWords = _bannerQueue.Dequeue();
                _bannerUntil = Time.time + _bannerSeconds;
            }
            _banner.SetActive(Time.time < _bannerUntil);
            if (_banner.activeSelf) _bannerText.text = _bannerWords();
            ShareBannerArea();
        }

        // 띠의 화면 자리를 IMGUI 좌표(왼쪽 위 0, 아래로 y 증가)로 바꿔 DebugGui에 알린다. 띠가 없으면 Rect.zero
        private void ShareBannerArea()
        {
            if (!_banner.activeSelf)
            {
                DebugGui.CoveredArea = Rect.zero;
                return;
            }
            ((RectTransform)_banner.transform).GetWorldCorners(_bannerCorners);   // 왼쪽 아래 · 왼쪽 위 · 오른쪽 위 · 오른쪽 아래
            Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, _bannerCorners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, _bannerCorners[2]);
            DebugGui.CoveredArea = Rect.MinMaxRect(min.x, Screen.height - max.y, max.x, Screen.height - min.y);
        }

        private void ShowBoss(BossBrain boss)
        {
            bool live = boss != null && boss.Health.IsAlive;
            _bossPanel.SetActive(live);
            if (!live) return;
            string state = boss.IsPermanentlyStunned ? Words.Of("기절") : boss.IsEnraged ? Words.Of("격앙") : boss.IsWeakened ? Words.Of("약해짐") : "";
            _bossName.text = Words.Of(boss.Data.DisplayName) + (state.Length > 0 ? " · " + state : "");
            _bossFill.fillAmount = boss.Health.Hp / (float)boss.Health.MaxHp;
            ShowStaggerGauge(boss);
            _weakMarker.gameObject.SetActive(!boss.IsEnraged);
            _weakMarker.anchorMin = _weakMarker.anchorMax = new Vector2(boss.Data.WeakenRatio, 0.5f);
            bool pillars = boss.IsWeakened && boss.PillarCount > 0;
            _pillarPanel.SetActive(pillars);
            if (!pillars) return;
            for (int i = 0; i < _pillars.Length; i++)
                _pillars[i].sprite = _skin.Pillar(i < boss.PillarCount ? boss.PillarProgress(i) : 0f);
        }

        private void ShowStaggerGauge(BossBrain boss)
        {
            if (_staggerFill == null) return;
            _staggerFill.transform.parent.gameObject.SetActive(!boss.IsPermanentlyStunned);
            EnemyStatus status = boss.Status;
            _staggerFill.fillAmount = status.GaugeNeed > 0f ? 1f - Mathf.Clamp01(status.Gauge / status.GaugeNeed) : 0f;
        }

        private void ShowPurify(BossBrain boss)
        {
            var channel = boss != null ? boss.GetComponent<BossPurifyChannel>() : null;
            bool bossChannel = channel != null && channel.IsChanneling;
            bool active = bossChannel || _purification.IsChanneling;
            _purifyPanel.SetActive(active);
            if (active) _purifyFill.fillAmount = bossChannel ? channel.Progress : _purification.Progress;
        }

        // 방 안에 있지만 화면 밖에 있는 적을 네 방향으로 센다(왼쪽·오른쪽·위·아래 중 더 많이 벗어난 쪽)
        private void ShowEdges(StageLabRoom room, bool active)
        {
            System.Array.Clear(_offscreen, 0, _offscreen.Length);
            if (active)
            {
                Vector2 center = room.Center;
                Vector2 half = room.SizeWithWalls * 0.5f;
                foreach (EnemyBrain enemy in EnemyBrain.All)
                {
                    if (enemy == null || !enemy.GetComponent<EnemyHealth>().IsAlive) continue;
                    Vector2 offset = enemy.Position - center;
                    if (Mathf.Abs(offset.x) > half.x || Mathf.Abs(offset.y) > half.y) continue;
                    Vector3 point = _camera.WorldToViewportPoint(enemy.Position);
                    float x = point.x - .5f;
                    float y = point.y - .5f;
                    if (Mathf.Abs(x) <= .5f && Mathf.Abs(y) <= .5f) continue;
                    int edge = Mathf.Abs(x) >= Mathf.Abs(y) ? (x < 0f ? 0 : 1) : (y > 0f ? 2 : 3);
                    _offscreen[edge]++;
                }
            }
            for (int i = 0; i < _edgeMarks.Length; i++)
            {
                _edgeMarks[i].SetActive(_offscreen[i] > 0);
                if (_offscreen[i] > 0) _edgeCounts[i].text = _offscreen[i].ToString();
            }
        }
    }
}
