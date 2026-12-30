using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>설정 창 내용 판 세 개(소리·화면·조작키)를 만든다. 에디터 전용.
    /// 소리 탭은 내용 그림 위에 버튼을, 화면 탭은 판·◆·선만 있는 그림 위에 글자와 버튼을 놓고, 조작키 탭은 글자와 버튼을 스크롤 목록에 넣는다.
    /// 자리는 그림에서 잰 값이고 내용 판 가운데가 (0, 0)이다. 그림이 없으면 상자에 줄 이름·◆·선을 임시로 그린다.
    /// 그림은 1080p에서 정수 픽셀에 오게 놓는다(ArtImage) → 그래서 판·줄은 그림 없는 빈 칸으로 정수 자리에 두고, 그림은 그 자식으로 둔다.</summary>
    static class SettingsPageLayout
    {
        static readonly float[] RowY = { 154f, 59f, -38f };                  // 소리 그림의 세 줄(◆ 높이, 정수 칸으로)
        static readonly float[] ScreenRowY = { 200f, 120f, 40f, -40f, -120f, -200f };   // 화면 그림의 여섯 줄
        const float ScreenRowHeight = 80f;

        const float MinusX = 117f, ValueX = 239.5f, PlusX = 358f;          // 소리: − 값 +
        static readonly Vector2 SmallBox = new Vector2(58f, 37f);
        const float ToggleX = 339f;
        static readonly Vector2 ToggleBox = new Vector2(85f, 56f);
        const float KeyRowHeight = 56f, KeyX = 286f, KeyFontSize = 26f;
        static readonly Vector2 KeySize = new Vector2(204f, 41f);
        static readonly Vector2 KeyScrollSize = new Vector2(840f, 486f);
        const float MouseMargin = 5f;

        // 그림이 없을 때만 쓰는 임시 줄
        const float BulletX = -376f, LabelLeft = -337f, RowWidth = 806f, LabelSize = 28f, KeyLabelSize = 30f, FooterY = -255f;
        static readonly Color Gold = new Color(0.86f, 0.6f, 0.26f);
        static readonly Color LineColor = new Color(0.86f, 0.6f, 0.26f, 0.35f);
        static readonly Color PageFace = new Color(0.1f, 0.075f, 0.07f);
        static readonly Color BoxFace = new Color(0.3f, 0.2f, 0.14f);          // 그림 없는 버튼·칸
        static readonly Color ButtonRest = new Color(0.88f, 0.88f, 0.88f);     // 평소는 살짝 어둡게 → 마우스를 올리면 원래 밝기

        // 스크롤 목록의 순서: (표시 이름, 행동, 묶음 안의 키). 현재 키는 실행 중에 읽는다.
        static readonly (string Label, string Action, string Part)[] KeyRows =
        {
            ("이동 위", "Player/Move", "up"), ("이동 왼쪽", "Player/Move", "left"),
            ("이동 아래", "Player/Move", "down"), ("이동 오른쪽", "Player/Move", "right"),
            ("기본 공격", "Player/Attack", ""), ("스킬 사용", "Player/Skill", ""), ("대시", "Player/Dash", ""),
            ("스킬 순환", "Player/CycleSkill", ""), ("정화", "Player/Purify", ""), ("음식 먹기", "Player/EatFood", ""),
            ("교대 1", "Player/Swap1", ""), ("교대 2", "Player/Swap2", ""), ("교대 3", "Player/Swap3", ""),
            ("도움말", "Player/Help", ""),
        };

        /// <summary>탭 하나의 내용 판: 정수 자리의 빈 칸 + 자식 그림 'Art'(그림 원래 크기). 그림이 없으면 상자 + 금색 테두리.</summary>
        public static Transform Page(Transform window, string name, Vector2 center, Sprite art, Vector2 box)
        {
            RectTransform page = UiFactory.Rect(window, name, center, art != null ? TitleScreenLayout.NativeSize(art) : box);
            Image image = ArtImage(page, "Art", Vector2.zero, page.sizeDelta, art);
            if (art != null) return page;
            image.color = PageFace;
            UiFactory.Frame(image.transform, "Border", UiAssetBuilder.LoadOrCreateFrame(), 0.75f, Gold);
            return page;
        }

        /// <summary>소리: 전체 음량·효과음·배경음 줄마다 − 값 +.</summary>
        public static VolumeStepper[] Sound(Transform page, TMP_FontAsset font, MenuSkin skin)
        {
            bool inArt = skin.ContentSound != null;
            string[] names = { "Master", "Sfx", "Bgm" };
            string[] labels = { "전체 음량", "효과음", "배경음" };
            var steppers = new VolumeStepper[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                steppers[i] = Stepper(Row(page, names[i], RowY[i], 96f, inArt, labels[i], LabelSize, font), "−", "+", "80%", 130f, font, skin);
            }
            return steppers;
        }

        // 줄 하나에 − 값 + 를 놓는다
        static VolumeStepper Stepper(RectTransform row, string lower, string raise, string first, float valueWidth, TMP_FontAsset font, MenuSkin skin)
        {
            Vector2 small = SizeOf(skin.SmallButton, SmallBox);
            Button minus = ArtButton(row, "Minus", new Vector2(MinusX, 0f), small, skin.SmallButton, lower, font, 28f);
            TextMeshProUGUI value = UiFactory.Label(row, "Value", first, font, 28f, new Vector2(ValueX, 0f), new Vector2(valueWidth, 40f), TextAlignmentOptions.Center, UiFactory.Text, true);
            Button plus = ArtButton(row, "Plus", new Vector2(PlusX, 0f), small, skin.SmallButton, raise, font, 28f);
            var stepper = row.gameObject.AddComponent<VolumeStepper>();
            var so = new SerializedObject(stepper);
            UiPrefabBuilder.Set(so, "_minus", minus);
            UiPrefabBuilder.Set(so, "_plus", plus);
            UiPrefabBuilder.Set(so, "_value", value);
            so.ApplyModifiedPropertiesWithoutUndo();
            return stepper;
        }

        /// <summary>화면 탭의 조절 부품. 위에서부터 줄 순서다.</summary>
        internal struct ScreenRows
        {
            public VolumeStepper Resolution, Shake, Language;
            public OnOffButton Fullscreen, PlayTime, ReduceFlash;
        }

        /// <summary>화면: 해상도 ◀ ▶, 전체 화면 on/off, 플레이 시간 표시 on/off, 화면 흔들림 − +, 번쩍임 줄이기 on/off, 언어 ◀ ▶.</summary>
        internal static ScreenRows Screen(Transform page, TMP_FontAsset font, MenuSkin skin)
        {
            return new ScreenRows
            {
                Resolution = Stepper(ScreenRow(page, "Resolution", 0, "해상도(16:9)", null, font, skin), "◀", "▶", "1920×1080", 176f, font, skin),
                Fullscreen = OnOff(ScreenRow(page, "Fullscreen", 1, "전체 화면", null, font, skin), font, skin),
                PlayTime = OnOff(ScreenRow(page, "PlayTime", 2, "플레이 시간 표시", "이번 판의 플레이 시간을 게임 화면에 표시합니다.", font, skin), font, skin),
                Shake = Stepper(ScreenRow(page, "Shake", 3, "화면 흔들림", "때리거나 맞을 때 화면이 흔들리는 세기입니다.", font, skin), "−", "+", "100%", 130f, font, skin),
                ReduceFlash = OnOff(ScreenRow(page, "ReduceFlash", 4, "번쩍임 줄이기", "맞을 때와 보스가 약해질 때의 번쩍임이 옅어집니다.", font, skin), font, skin),
                Language = Stepper(ScreenRow(page, "Language", 5, "언어 (Language)", "게임 중에 바꾸면 다음 판이나 타이틀부터 바뀝니다.", font, skin), "◀", "▶", "한국어", 176f, font, skin),
            };
        }

        // 화면 탭의 줄: 그림(판·◆·선) 위에 이름을 쓰고, 설명이 있으면 이름을 조금 올리고 아래에 쓴다
        static RectTransform ScreenRow(Transform page, string name, int index, string text, string description, TMP_FontAsset font, MenuSkin skin)
        {
            RectTransform row = Row(page, name, ScreenRowY[index], ScreenRowHeight, skin.ContentScreen != null, text, LabelSize, font);
            Transform label = row.Find("Label");
            if (label == null)
                label = UiFactory.Label(row, "Label", text, font, LabelSize, new Vector2(LabelLeft + 200f, 0f), new Vector2(400f, ScreenRowHeight), TextAlignmentOptions.Left, UiFactory.Text, true).transform;
            if (description == null) return row;
            ((RectTransform)label).anchoredPosition += new Vector2(0f, 12f);
            UiFactory.Label(row, "Description", description, font, 17f,
                new Vector2(LabelLeft + 220f, -20f), new Vector2(440f, 24f), TextAlignmentOptions.Left, UiFactory.SubText);
            return row;
        }

        /// <summary>조작키: 가려진 줄은 마우스 휠 또는 오른쪽 스크롤 막대로 볼 수 있다.</summary>
        public static void Keys(Transform page, TMP_FontAsset font, MenuSkin skin, InputActionAsset controls)
        {
            ScrollRect scroll = MakeKeyScroll(page);
            var keys = new TMP_Text[KeyRows.Length];
            var mice = new Image[KeyRows.Length];
            for (int i = 0; i < KeyRows.Length; i++)
            {
                RectTransform row = Row(scroll.content, "Key" + i, -KeyRowHeight * (i + .5f), KeyRowHeight,
                    false, KeyRows[i].Label, KeyLabelSize, font);
                row.anchorMin = row.anchorMax = new Vector2(.5f, 1f);

                Button box = ArtButton(row, "KeyBox", new Vector2(KeyX, 0f), KeySize, skin.KeyButton, "", font, KeyFontSize);
                keys[i] = UiFactory.Label(box.transform, "Key", "", font, KeyFontSize, Vector2.zero, Vector2.zero,
                    TextAlignmentOptions.Center, UiFactory.Text);
                UiPrefabBuilder.Fill((RectTransform)keys[i].transform);
                keys[i].margin = new Vector4(8f, 0f, 8f, 0f);

                Vector2 mouse = SizeOf(skin.MouseLeft, new Vector2(14f, 20f));
                mice[i] = ArtImage(box.transform, "Mouse", Vector2.zero, mouse * ((KeySize.y - 2f * MouseMargin) / mouse.y), skin.MouseLeft);
                mice[i].enabled = false;
            }
            if (skin.ContentKeys == null)
                UiFactory.Label(page, "Footer", "ESC : 일시정지 / 변경 취소", font, 22f,
                    new Vector2(0f, FooterY), new Vector2(420f, 32f), TextAlignmentOptions.Center, UiFactory.Text, true);

            var so = new SerializedObject(page.gameObject.AddComponent<SettingsKeyList>());
            UiPrefabBuilder.Set(so, "_controls", controls);
            UiPrefabBuilder.Set(so, "_mouseLeft", skin.MouseLeft);
            UiPrefabBuilder.Set(so, "_mouseRight", skin.MouseRight);
            UiPrefabBuilder.Set(so, "_scroll", scroll);
            SerializedProperty rows = so.FindProperty("_rows");
            rows.arraySize = KeyRows.Length;
            for (int i = 0; i < KeyRows.Length; i++)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Action").stringValue = KeyRows[i].Action;
                row.FindPropertyRelative("Part").stringValue = KeyRows[i].Part;
                row.FindPropertyRelative("Key").objectReferenceValue = keys[i];
                row.FindPropertyRelative("Mouse").objectReferenceValue = mice[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static ScrollRect MakeKeyScroll(Transform page)
        {
            // 기존 테두리와 ESC 안내를 살리고, 그림에 박힌 줄은 스크롤 바탕으로 덮습니다.
            Image background = UiFactory.Box(page, "KeyScroll", new Vector2(0f, 25f), KeyScrollSize,
                new Color32(30, 19, 21, 255));
            ScrollRect scroll = background.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 42f;

            RectTransform viewport = UiFactory.Stretch(background.transform, "Viewport");
            viewport.offsetMin = new Vector2(6f, 6f);
            viewport.offsetMax = new Vector2(-26f, -6f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiFactory.Rect(viewport, "Content", Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1f);
            content.sizeDelta = new Vector2(0f, KeyRows.Length * KeyRowHeight);
            scroll.viewport = viewport;
            scroll.content = content;

            Image track = UiFactory.Box(background.transform, "Scrollbar", new Vector2(409f, 0f),
                new Vector2(12f, KeyScrollSize.y - 12f), new Color32(69, 45, 32, 255));
            Image handle = UiFactory.Stretch(track.transform, "Handle").gameObject.AddComponent<Image>();
            handle.color = Gold;
            Scrollbar bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.targetGraphic = handle;
            bar.handleRect = handle.rectTransform;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            bar.SetValueWithoutNotify(1f);
            scroll.verticalScrollbar = bar;
            return scroll;
        }

        // 줄 하나(가운데가 (0, 0)) — 버튼을 이 안에 붙인다. 그림에 줄 이름·◆·선이 없을 때만 임시로 그린다
        static RectTransform Row(Transform page, string name, float y, float height, bool inArt, string text, float labelSize, TMP_FontAsset font)
        {
            RectTransform row = UiFactory.Rect(page, name, new Vector2(0f, y), new Vector2(RowWidth, height));
            if (inArt) return row;
            Image bullet = UiFactory.Box(row, "Bullet", new Vector2(BulletX, 0f), new Vector2(14f, 14f), Gold);
            bullet.raycastTarget = false;
            bullet.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);   // 네모를 45° 돌려 ◆
            UiFactory.Label(row, "Label", text, font, labelSize, new Vector2(LabelLeft + 200f, 0f), new Vector2(400f, height), TextAlignmentOptions.Left, UiFactory.Text, true);
            UiFactory.Box(row, "Line", new Vector2(0f, -height / 2f), new Vector2(RowWidth, 2f), LineColor).raycastTarget = false;
            return row;
        }

        static OnOffButton OnOff(Transform row, TMP_FontAsset font, MenuSkin skin)
        {
            Button button = ArtButton(row, "OnOff", new Vector2(ToggleX, 0f), SizeOf(skin.ToggleOn, ToggleBox), skin.ToggleOn, "on", font, 30f);
            var onOff = button.gameObject.AddComponent<OnOffButton>();
            var so = new SerializedObject(onOff);
            UiPrefabBuilder.Set(so, "_face", button.targetGraphic);
            UiPrefabBuilder.Set(so, "_label", button.GetComponentInChildren<TMP_Text>());
            UiPrefabBuilder.Set(so, "_onSprite", skin.ToggleOn);
            UiPrefabBuilder.Set(so, "_offSprite", skin.ToggleOff);
            so.ApplyModifiedPropertiesWithoutUndo();
            return onOff;
        }

        /// <summary>그림 버튼: 그림(없으면 임시 상자) + 글자(비우면 글자 없음). 마우스를 올리면 밝아지고 누르면 어두워진다(색 곱하기).
        /// MenuButton을 붙여 클릭 소리를 내고, 누른 뒤 선택 표시를 지운다.</summary>
        public static Button ArtButton(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite, string text, TMP_FontAsset font, float fontSize)
        {
            Image face = ArtImage(parent, name, position, size, sprite);
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonRest;
            colors.selectedColor = ButtonRest;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            button.colors = colors;
            face.gameObject.AddComponent<MenuButton>();
            if (string.IsNullOrEmpty(text)) return button;
            TextMeshProUGUI label = UiFactory.Label(face.transform, "Label", text, font, fontSize, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, UiFactory.Text, true);
            UiPrefabBuilder.Fill((RectTransform)label.transform);
            return button;
        }

        /// <summary>그림 한 장(마우스를 가로채지 않음). 그림이 없으면 임시 상자 색. 자리는 PixelSnap으로 반 칸까지 옮긴다.</summary>
        public static Image ArtImage(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite)
        {
            Image image = UiFactory.Box(parent, name, PixelSnap(position, size), size, sprite != null ? Color.white : BoxFace);
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>1080p에서 그림의 1px이 화면 1px에 딱 맞게, 그림 왼쪽 위 모서리가 정수 칸에 오도록 가운데를 반 칸(0.5)까지 옮긴다.
        /// 예: 너비 1139(홀수) 그림은 가운데가 0.5칸에 있어야 왼쪽 끝이 정수다. 반 칸에 걸치면 Unity가 1px 늘이거나 흐리게 그려 선이 삐뚤어 보인다.
        /// 부모의 가운데가 정수 칸일 때 맞는다(창·내용 판·줄은 정수 자리의 빈 칸).</summary>
        public static Vector2 PixelSnap(Vector2 center, Vector2 size) =>
            new Vector2(Mathf.Round(center.x - size.x / 2f) + size.x / 2f, Mathf.Round(center.y - size.y / 2f) + size.y / 2f);

        /// <summary>그림이 있으면 그림 원래 크기(1px = 1920×1080 화면의 1칸), 없으면 임시 상자 크기.</summary>
        public static Vector2 SizeOf(Sprite sprite, Vector2 box) => sprite != null ? TitleScreenLayout.NativeSize(sprite) : box;
    }
}
