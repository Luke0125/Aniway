using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    public sealed class StageRunResult : MonoBehaviour
    {
        private const float AppearSeconds = 0.35f;   // 결말 장면 위로 창이 나타나는 시간
        private const float PanelDrop = -35f;        // 그때 '함께했던 동물' 칸의 아래를 카드의 기록 칸 아래에 맞춘다
        private const float CardLeft = 40f;          // 결말 장면이 뒤에 보일 때 카드를 이만큼 띄워 왼쪽에 붙인다(오른쪽의 집과 동물을 비워 둔다)
        private const float PaintedDim = 0.7f, PaintedShade = 0.32f, SceneShade = 0.12f;

        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _title;
        [SerializeField] private Image _endingCard, _endingBackground;
        [SerializeField] private Sprite[] _endingCards, _endingBackgrounds;
        [SerializeField] private TMP_Text[] _records;
        [SerializeField] private TMP_FontAsset _headingFont, _bodyFont;
        [SerializeField] private StageHudProgress _progress;
        private PlayerFarewellController _farewell;
        private StageHudParty _partyHud;
        private RectTransform _farewellPanel;
        private int _killed, _purified;
        private bool _open;
        private bool _overScene;                     // 뒤에 결말 장면이 살아 움직이고 있다
        private CanvasGroup _appearing;
        private float _previousTimeScale;
        private TMP_Text _endingTitle, _endingDescription, _endingLegacy, _levelNote;

        private static readonly (string title, string description, string legacy, Color32 color)[] EndingCopy =
        {
            ("새로 지은 집", "실험이 남긴 힘으로, 변한 땅에 새 질서를 세웠습니다.", "떠나온 것 · 옛 숲", new Color32(248, 225, 163, 255)),
            ("함께 사는 집", "되살아난 땅과 변한 땅에서, 함께 살아갑니다.", "떠나온 것 · 온전한 한쪽", new Color32(223, 241, 226, 255)),
            ("되찾은 집", "땅은 실험 전의 모습으로 돌아왔습니다.", "떠나온 것 · 동료에게 받은 스킬·습성", new Color32(211, 249, 241, 255))
        };


        internal float? ElapsedSeconds => _progress != null ? _progress.ElapsedSeconds : null;
        internal int Killed => _killed;
        internal int Purified => _purified;
        /// <summary>'플레이 기록' 칸의 오른쪽 위에 금색으로 덧붙이는 한 줄: 새로 열린 난이도, 가장 빠른 기록, 이번 판의 난이도. 비어 있으면 적지 않는다.</summary>
        internal string LevelNote { private get; set; } = "";

        /// <summary>씨앗 수에 맞는 결말 장면을 차리고, 이야기가 끝나면 받은 함수로 결과 창을 연다
        /// (참 = 장면을 뒤에 두고, 거짓 = 그림 배경으로). 차리지 못하면 거짓을 돌려준다. StageLabFlow가 넣는다.</summary>
        internal System.Func<int, System.Action<bool>, bool> PlayEnding { get; set; }

        private void Awake()
        {
            _farewell = _input.GetComponent<PlayerFarewellController>();
            _partyHud = FindFirstObjectByType<StageHudParty>(FindObjectsInactive.Include);
            _title.onClick.AddListener(() => SceneFader.Load("Title"));
        }

        // 이어 가는 판: 지금까지의 기록에 이어서 셉니다.
        internal void ContinueRun(int killed, int purified, float seconds)
        {
            _killed = killed;
            _purified = purified;
            if (_progress != null) _progress.ContinueRun(seconds);
        }

        private void OnEnable() => EnemyHealth.AnyResolved += RecordEnemy;

        private void RecordEnemy(EnemyHealth enemy, bool purified)
        {
            if (_open || enemy.gameObject.scene != gameObject.scene) return;
            if (purified) _purified++;
            else _killed++;
        }

        internal void Open(int seeds)
        {
            if (_open) return;
            _open = true;
            _previousTimeScale = Time.timeScale;
            _input.SetGameplayBlocked(this, true);
            Time.timeScale = 0f;
            // 화면이 검은 동안 결말 장면을 차린다. 장면이 없으면 그림 배경의 결과 창이 바로 나온다
            SceneFader.Switch(() =>
            {
                if (PlayEnding == null || !PlayEnding(seeds, overScene => ShowResult(seeds, overScene))) ShowResult(seeds, false);
            });
        }

        private void ShowResult(int seeds, bool overScene)
        {
            _overScene = overScene;
            int ending = seeds == 0 ? 0 : seeds == 3 ? 2 : 1;
            if (_endingCard != null)
            {
                _endingCard.sprite = _endingCards[ending];
                UpdateEndingCopy(ending);
                _endingBackground.sprite = _endingBackgrounds[ending];
                _endingBackground.enabled = !overScene && _endingBackground.sprite != null;
                if (_endingBackground.enabled && _endingBackground.TryGetComponent(out AspectRatioFitter fitter))
                    fitter.aspectRatio = _endingBackground.sprite.rect.width / _endingBackground.sprite.rect.height;
                int consumed = 0, returned = 0;
                if (_farewell != null)
                    foreach (var entry in _farewell.History)
                    {
                        if (entry.Method == PlayerAnimalStatus.Consumed) consumed++;
                        if (entry.Method == PlayerAnimalStatus.Returned) returned++;
                    }
                int seconds = Mathf.FloorToInt(ElapsedSeconds ?? 0f);
                _records[0].text = consumed.ToString();
                _records[1].text = returned.ToString();
                _records[2].text = $"{seconds / 60:00}:{seconds % 60:00}";
                _records[3].text = _killed.ToString();
                _records[4].text = _purified.ToString();
            }
            ShowFarewellPanel();
            Dim(_panel, overScene ? 0f : PaintedDim);
            Transform shade = _panel.transform.Find("EndingShade");
            if (shade != null) Dim(shade.gameObject, overScene ? SceneShade : PaintedShade);
            if (_appearing == null && !_panel.TryGetComponent(out _appearing)) _appearing = _panel.AddComponent<CanvasGroup>();
            _appearing.alpha = overScene ? 0f : 1f;
            _panel.SetActive(true);
        }

        private static void Dim(GameObject cover, float alpha)
        {
            if (!cover.TryGetComponent(out Image image)) return;
            Color color = image.color;
            color.a = alpha;
            image.color = color;
        }

        private void UpdateEndingCopy(int ending)
        {
            if (_endingTitle == null)
            {
                _endingTitle = AddCardText("Ending title", 179.5f, 87f, 290f, 36f, _headingFont);
                _endingDescription = AddCardText("Ending description", 179.5f, 120f, 320f, 17f, _bodyFont);
                _endingLegacy = AddCardText("Ending legacy", 179.5f, 134f, 320f, 16f, _bodyFont);
                _endingLegacy.color = new Color32(205, 186, 165, 255);

                AddCardText("작별 기록", 80f, 159f, 90f, 22f, _headingFont);
                AddCardText("플레이 기록", 80f, 249f, 90f, 22f, _headingFont);
                AddCardText("포식 횟수", 58f, 181.5f, 148f, 21f, _bodyFont, true);
                AddCardText("귀향 횟수", 58f, 208f, 148f, 21f, _bodyFont, true);
                AddCardText("총 플레이 시간", 58f, 270.5f, 148f, 21f, _bodyFont, true);
                AddCardText("처치한 적", 58f, 298f, 148f, 21f, _bodyFont, true);
                AddCardText("정화한 적", 58f, 325f, 148f, 21f, _bodyFont, true);
                _levelNote = AddCardText("Level note", 229f, 237f, 186f, 22f, _headingFont);
                _levelNote.alignment = TextAlignmentOptions.Right;
                _levelNote.color = new Color32(255, 210, 138, 255);

                foreach (TMP_Text record in _records)
                    if (_bodyFont != null) record.font = _bodyFont;

                TMP_Text titleButton = AddText((RectTransform)_title.transform, "타이틀 화면으로", 26f,
                    Color.white, new Vector2(344f, 48f), Vector2.zero);
                if (_headingFont != null) titleButton.font = _headingFont;
            }

            var copy = EndingCopy[ending];
            _endingTitle.text = Words.Of(copy.title);
            _endingTitle.color = copy.color;
            _endingDescription.text = Words.Of(copy.description);
            _endingLegacy.text = Words.Of(copy.legacy);
            _levelNote.text = LevelNote;
        }

        // Positions are measured in the original card artwork (359 × 422).
        // The Canvas Scaler sizes both the card and these live TMP labels.
        private TMP_Text AddCardText(string content, float x, float y, float width, float fontSize,
            TMP_FontAsset font, bool leftAligned = false)
        {
            const float artworkScale = 700f / 359f;
            if (leftAligned) x += width * .5f;
            var text = AddText(_endingCard.rectTransform, content, fontSize,
                new Color32(249, 238, 216, 255), new Vector2(width * artworkScale, fontSize * 1.5f),
                new Vector2(x - 179.5f, 211f - y) * artworkScale);
            if (font != null) text.font = font;
            text.alignment = leftAligned ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            text.fontSizeMin = fontSize;
            text.enableAutoSizing = false;
            UiLabels.FitTranslated(text);
            return text;
        }

        private void ShowFarewellPanel()
        {
            if (_endingCard == null) return;
            RectTransform card = _endingCard.rectTransform;
            card.anchorMin = card.anchorMax = card.pivot = Vector2.one * .5f;
            PlaceCard();
            if (_farewellPanel != null)
            {
                _farewellPanel.gameObject.SetActive(false);
                Destroy(_farewellPanel.gameObject);
                _farewellPanel = null;
            }
            if (_partyHud == null || _farewell == null || _farewell.History.Count == 0) return;

            const float width = 318f;
            const float rowHeight = 185f;
            var panel = AddImage(card, "Farewell portraits", new Color(.085f, .060f, .056f, .98f),
                new Vector2(width, 84f + _farewell.History.Count * rowHeight), Vector2.zero);
            _farewellPanel = panel.rectTransform;
            _farewellPanel.anchorMin = _farewellPanel.anchorMax = new Vector2(1f, .5f);
            _farewellPanel.pivot = new Vector2(0f, .5f);
            _farewellPanel.anchoredPosition = new Vector2(24f, _overScene ? PanelDrop : 0f);
            panel.sprite = Resources.Load<Sprite>("FarewellResultFrame");
            if (panel.sprite != null)
            {
                panel.color = Color.white;
                panel.type = Image.Type.Sliced;
            }
            FitFarewellPanel();
            AddText(_farewellPanel, "함께했던 동물", 30f, new Color(1f, .87f, .64f),
                new Vector2(290f, 44f), new Vector2(0f, _farewellPanel.sizeDelta.y * .5f - 34f));

            int index = 0;
            foreach (PlayerFarewellRecord entry in _farewell.History)
            {
                AnimalCardData data = _partyHud.CardById(entry.AnimalId);
                bool returned = entry.Method == PlayerAnimalStatus.Returned;
                Color accent = returned ? new Color(.57f, .89f, .72f) : new Color(1f, .64f, .50f);
                float y = _farewellPanel.sizeDelta.y * .5f - 66f - rowHeight * (index++ + .5f);
                // 칸에 바탕을 깔면 틀의 아래쪽 모서리 무늬를 가린다
                var row = (RectTransform)new GameObject("Farewell entry", typeof(RectTransform)).transform;
                Place(row, _farewellPanel, new Vector2(282f, 164f), new Vector2(0f, y));
                AddImage(row, "Method accent", accent, new Vector2(3f, 136f), new Vector2(-132f, 0f));
                Sprite portrait = data != null ? data.Portrait ?? data.SelectionPortrait : null;
                if (portrait != null) AddFace(row, entry.AnimalId, portrait, accent);

                string name = data != null && data.Animal != null ? data.Animal.DisplayName : entry.AnimalId;
                AddText(row, name, 25f, new Color(1f, .95f, .84f),
                    new Vector2(130f, 39f), new Vector2(72f, 19f));
                AddText(row, returned ? "귀향|떠난 동물" : "포식|떠난 동물", 23f, accent,
                    new Vector2(130f, 35f), new Vector2(72f, -21f));
            }
        }

        private void LateUpdate()
        {
            if (!_open) return;
            if (_appearing != null && _appearing.alpha < 1f)
                _appearing.alpha = Mathf.MoveTowards(_appearing.alpha, 1f, Time.unscaledDeltaTime / AppearSeconds);
            if (_endingCard == null) return;
            PlaceCard();
            if (_farewellPanel != null) FitFarewellPanel();
        }

        // 그림 배경이면 가운데, 결말 장면이 뒤에 있으면 왼쪽
        private void PlaceCard()
        {
            RectTransform card = _endingCard.rectTransform;
            float x = _overScene && card.parent is RectTransform overlay
                ? Mathf.Min(0f, CardLeft + (card.rect.width - overlay.rect.width) * .5f) : 0f;
            card.anchoredPosition = new Vector2(x, 0f);
        }

        private void FitFarewellPanel()
        {
            RectTransform card = _endingCard.rectTransform;
            if (!(card.parent is RectTransform overlay)) return;
            float maxRight = overlay.rect.width * .5f - 12f;
            float space = maxRight - card.anchoredPosition.x - card.rect.width * .5f - 24f;
            _farewellPanel.localScale = Vector3.one * Mathf.Clamp01(space / _farewellPanel.rect.width);
        }

        private static void AddFace(RectTransform row, string animalId, Sprite portrait, Color accent)
        {
            var border = AddImage(row, "Portrait frame", Color.Lerp(new Color(.48f, .30f, .20f), accent, .48f),
                new Vector2(126f, 126f), new Vector2(-62f, 0f)).rectTransform;
            var window = AddImage(border, "Portrait crop", new Color(.10f, .071f, .075f),
                new Vector2(120f, 120f), Vector2.zero).rectTransform;
            window.gameObject.AddComponent<RectMask2D>();

            // Center the crop on the face, in pixels from the top-left of each HUD portrait.
            var focus = animalId.ToLowerInvariant() switch
            {
                "cobra" => new Vector3(28f, 15f, 33f),
                "fox" => new Vector3(35f, 16f, 34f),
                "platypus" => new Vector3(35f, 32f, 30f),
                "rhino" => new Vector3(39f, 21f, 34f),
                "roadrunner" => new Vector3(33f, 16f, 34f),
                "turtle" => new Vector3(40f, 23f, 30f),
                _ => new Vector3(portrait.rect.width * .5f, portrait.rect.height * .5f, portrait.rect.height)
            };
            Vector2 size = portrait.rect.size;
            float scale = window.rect.width / focus.z;
            Vector2 offset = new Vector2(size.x * .5f - focus.x, focus.y - size.y * .5f) * scale;
            Image face = AddImage(window, "Animal face", Color.white, size * scale, offset);
            face.sprite = portrait;
            face.preserveAspect = true;
        }

        private static Image AddImage(RectTransform parent, string name, Color color, Vector2 size, Vector2 at)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            Place(image.rectTransform, parent, size, at);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text AddText(RectTransform parent, string content, float fontSize, Color color, Vector2 size, Vector2 at)
        {
            var text = new GameObject(content, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            Place(text.rectTransform, parent, size, at);
            text.font = _records[0].font;
            text.text = Words.Of(content);
            text.fontSize = fontSize;
            text.fontSizeMin = 17f;
            text.fontSizeMax = fontSize;
            text.enableAutoSizing = true;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(RectTransform rect, RectTransform parent, Vector2 size, Vector2 at)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = size;
            rect.anchoredPosition = at;
        }

        private void OnDisable()
        {
            EnemyHealth.AnyResolved -= RecordEnemy;
            if (!_open) return;
            _open = false;
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
            if (_input != null) _input.SetGameplayBlocked(this, false);
        }
    }
}
