using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>게임 오버 창: 파티가 모두 전투 불능이 되면(PlayerPartyController의 GameOver 알림을 듣기만 한다) 잠깐 뒤에 뜬다. 다시하기 · 타이틀로.
    /// 뜨면 시간을 멈춘다 → 적이 멈추고, 머리 위 시험 표시(왼쪽 위 '전원 전투 불능' 안내 포함)가 DebugGui 규칙으로 숨는다.
    /// 일시정지 창과 같은 판·같은 캔버스를 쓴다. 이번 판의 기록(GameOverRecord)은 스테이지가 있는 씬에서만 나온다(시험 씬은 버튼만).</summary>
    public sealed class GameOverWindow : MonoBehaviour
    {
        [SerializeField] private MenuData _data;
        [Tooltip("켜고 끄는 화면(어두운 바탕 + 판 + 버튼)")]
        [SerializeField] private GameObject _window;
        [SerializeField] private Button _restart, _title;

        private PlayerPartyController _party;
        private PlayerHealth _health;
        private string _cause = "";

        public bool IsOpen { get; private set; }

        /// <summary>플레이어 몸체의 파티에서 게임 오버 알림을 받기 시작한다(PauseMenuHost가 부른다).</summary>
        public void Connect(GameObject player)
        {
            _party = player.GetComponent<PlayerPartyController>();
            _health = player.GetComponent<PlayerHealth>();
            if (_party != null) _party.GameOver += OnGameOver;
        }

        private void Awake()
        {
            _restart.onClick.AddListener(() => Leave(_data.FirstScene));   // 같은 파티(처음 고른 3마리)로 첫 스테이지부터
            _title.onClick.AddListener(() => Leave(_data.TitleScene));
            _window.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_party != null) _party.GameOver -= OnGameOver;
        }

        // 씬이 바뀌어 창이 사라질 때 멈춤을 풀어 둔다
        private void OnDisable()
        {
            if (IsOpen && Time.timeScale == 0f) Time.timeScale = 1f;
            IsOpen = false;
        }

        // 마지막 동물이 쓰러지는 모습을 잠깐 보여 준 뒤에 연다(게임 시간 기준)
        private void OnGameOver()
        {
            if (_health != null) _cause = GameOverRecord.Cause(_health.LastDamage);   // 창이 뜰 때는 때린 적이 이미 사라졌을 수 있다
            StartCoroutine(OpenAfterDelay());
        }

        private IEnumerator OpenAfterDelay()
        {
            yield return new WaitForSeconds(_data.GameOverDelay);
            if (IsOpen) yield break;
            IsOpen = true;
            Time.timeScale = 0f;
            _window.SetActive(true);
            var flow = FindFirstObjectByType<StageLabFlow>();
            TMP_Text heading = Heading();
            if (flow != null && flow.Result != null && heading != null)
                new GameOverRecord(heading).Show(flow, _party, _cause, _restart, _title);
        }

        // 판의 글자 중 버튼 글자가 아닌 것이 제목이다
        private TMP_Text Heading()
        {
            foreach (Transform child in _restart.transform.parent)
                if (child.TryGetComponent(out TMP_Text text)) return text;
            return null;
        }

        // 창과 멈춤은 그대로 둔 채 화면 전환을 시작한다. 시간은 SceneFader가 새 씬을 부르기 직전에 1로 되돌린다
        private void Leave(string scene)
        {
            if (!SceneFader.IsBusy) SceneFader.Load(scene);
        }
    }
}
