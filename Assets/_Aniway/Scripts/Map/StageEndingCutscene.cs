using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace AniWay
{
    /// <summary>결말 장면(약 15초). 마지막까지 남은 동물이 집에 닿아, 먼저 떠난 두 동물을 다시 만난다.
    /// 걸어와서 아직 잠든 집을 바라본다 → 돌을 딛고 건너간다 → 이고 온 왕관이 두 빛으로 갈라져 친구에게 돌아간다
    /// (귀향한 동물은 먼저 와서 기다리고 있고, 포식한 동물은 빛의 몸으로 잠깐 나타나 인사한 뒤 그 자리에 꽃을 남긴다)
    /// → 모두의 빛이 발자국 문양에 모여 하나씩 켜진다 → 집이 깨어난다 → 보스 셋의 자리에 어린나무(정화)나 수정(처치)이 자란다 → 모두 집 앞에 눕는다.
    /// 이야기가 끝나면 결과 창이 열리고, 장면은 창 뒤에서 계속 움직인다.
    /// 어느 결말인지와 기록과 업적은 장면 전에 이미 정해져 있고 여기서는 보여 주기만 한다.
    /// 게임 시간이 멈춘 동안 나오므로 모두 실제 시간으로 잰다. 처음 1초가 지나면 건너뛸 수 있다.
    /// 방들에서 멀리 떨어진 자리에 배경을 펴고 카메라만 옮긴다. 그림과 자리는 EndingSceneData, 동물 하나는 FarewellActor가 맡는다.</summary>
    internal sealed class StageEndingCutscene : IDisposable
    {
        // ── 화면
        private const float PixelsPerUnit = 48f;
        private const float HalfHeight = 135f / PixelsPerUnit;   // 그림 270칸 높이를 비춘다 → 1080p에서 그림 한 칸이 화면 4칸(작별 장면과 같다)
        private const float HalfWidth = 240f / PixelsPerUnit;    // 16:9보다 좁은 화면에서도 이 너비를 지킨다(위아래를 더 비춘다)
        private const float LeastHalfHeight = 2.6f;              // 아주 넓은 화면(32:9)에서도 이보다 당겨 비추지 않고, 그림이 모자란 양옆을 검게 가린다
        private const float FarAway = 200f;            // 방들보다 이만큼 위에 배경을 편다(m)
        private const float LongestFrame = 0.1f;       // 잠깐 멈췄다 돌아와도 장면이 건너뛰지 않게
        private const float BarHeight = 96f;           // 이야기 동안의 위아래 검은 띠(1080p 기준 px)
        private const float PanLead = 0.4f, PanSeconds = 2.4f;
        private const int MenuOrder = 500;             // 이보다 아래의 화면 표시(HUD, 화면 가장자리)는 장면 동안 숨긴다

        // ── 그리는 순서. 동물과 자라는 것은 발이 아래에 있을수록 앞에 온다(Order)
        private const int PictureOrder = -100, MovingOrder = -90, AsleepOrder = -80, GlowOrder = -70, EmblemOrder = -60;
        private const int RingOrder = 14, ButterflyOrder = 1780, LightOrder = 1800;

        // ── 시각(초)
        private const float WalkAt = 0.2f, LongestWalk = 2f;
        private const float Look = 1.4f;               // 집을 바라보는 시간
        private const float NoticeAfter = 0.7f;        // 바라본 지 이만큼 뒤에 기다리던 친구가 알아본다
        private const float TurnHop = 0.3f;
        private const float HopSeconds = 0.42f, HopRest = 0.05f, HopHeight = 0.42f;
        private const float GreetAfter = 0.2f;
        private const float GiftLead = 0.3f;           // 인사의 마지막 그림이 끝나기 조금 전에 왕관이 풀린다
        private const float CrownFade = 0.35f, GiftRise = 0.45f, GiftFlight = 0.75f, SecondGift = 0.45f;
        private const float HeadUp = 0.9f;
        private const float BodyForms = 0.5f, BodyStays = 0.2f, BodyFades = 0.7f;
        private const float SoulFlight = 0.95f, NextSoul = 0.32f;
        private const float Awakening = 1.5f, ShadeLifts = 0.6f;
        private const float WaveSeconds = 1.1f, WaveReach = 8f;   // 깨어나는 빛의 고리가 퍼지는 시간과 거리(m)
        private const float GrowthFrame = 0.11f, SwayFrame = 0.55f;
        private const float FlowersAfter = 0.35f, BossesAfter = 0.7f, NextGrowth = 0.28f;
        private const float RestAfter = 1.7f, RestFrame = 0.4f;
        private const float EndAfter = 3.6f;

        private static readonly Color Dusk = new Color(0.62f, 0.66f, 0.86f);              // 깨어나기 전에 배경에 입히는 색
        private static readonly Color DuskOnBody = new Color(0.17f, 0.19f, 0.40f, 0.30f); // 그동안 동물에게 드리운 그늘
        private static readonly Color HeartColor = new Color(1f, 0.91f, 0.66f);
        private static readonly int[] Sway = { 5, 6, 5, 7 };
        // 나비가 맴도는 자리: 첫 친구의 자리에서 잰 배경 픽셀
        private static readonly Vector2[] ButterflySpots =
        {
            new Vector2(-46f, -58f), new Vector2(34f, -74f), new Vector2(72f, -34f), new Vector2(6f, -104f), new Vector2(-84f, -28f), new Vector2(98f, -84f)
        };

        private sealed class Traveller
        {
            internal FarewellActor Actor;
            internal FarewellSceneData.ElementArt Light;
            internal (Color32 Shadow, Color32 Body, Color32 Highlight) Palette;
            internal SpriteRenderer Soul;                       // 집으로 가는 빛
            internal float SoulAt;

            internal bool IsFriend, Returned;
            internal SpriteRenderer Gift, Ring, Aura;           // 왕관에서 온 빛과 닿은 자리
            internal float NoticeAt, ArriveAt, DoneAt, NextBit;
        }

        private readonly EndingSceneData _data;
        private readonly EndingSceneData.Home _home;
        private readonly FarewellSceneData _art;
        private readonly PlayerPartyController _party;
        private readonly Camera _camera;
        private readonly Vector3 _cameraStart;
        private readonly float _sizeStart;
        private readonly Canvas _window;
        private readonly Action _whenFinished;
        private readonly List<Canvas> _hidden = new List<Canvas>();
        private readonly List<(SpriteRenderer View, EndingSceneData.Layer Layer)> _moving = new List<(SpriteRenderer, EndingSceneData.Layer)>();
        private readonly List<(SpriteRenderer View, float Delay)> _asleep = new List<(SpriteRenderer, float)>();
        private readonly List<(SpriteRenderer View, Sprite[] Frames, float At, Color32 Color)> _growing = new List<(SpriteRenderer, Sprite[], float, Color32)>();
        private readonly List<SpriteRenderer> _butterflies = new List<SpriteRenderer>();
        private readonly List<Traveller> _all = new List<Traveller>(3);
        private readonly Random _random = new Random(107);

        private GameObject _root, _overlay;
        private SpriteRenderer _picture, _heart, _emblem;
        private RawImage _shade;
        private Texture2D _shadeTexture;
        private RectTransform _topBar, _bottomBar, _leftBar, _rightBar;
        private TextMeshProUGUI _skipHint;
        private float _skipDelay = 1f;

        private Rect _area;                            // 배경이 놓인 자리(m)
        private float _size;
        private Vector2[] _path;
        private float[] _legAt, _legEnd;
        private float _firstSpeed, _speed;
        private float _lookAt, _greetAt, _giftAt, _gatherAt, _awakeAt, _restAt, _end;
        private Traveller _last;

        private float _elapsed, _before = -1f;         // 지금과 지난 프레임의 장면 시각
        private float _nextTrail, _nextSpark, _nextMote;
        private bool _skipping, _finished;

        /// <summary>빛이 친구에게 닿는 순간과 집이 깨어나는 순간(소리용).</summary>
        internal enum Moment { Reunion, Awakening }
        internal event Action<Moment> Reached;

        private StageEndingCutscene(EndingSceneData data, EndingSceneData.Home home, PlayerPartyController party, Camera camera,
            Canvas window, Action whenFinished)
        {
            _data = data;
            _home = home;
            _art = FarewellSceneData.Load();
            _party = party;
            _camera = camera;
            _cameraStart = camera.transform.position;
            _sizeStart = camera.orthographicSize;
            _window = window;
            _whenFinished = whenFinished;
        }

        /// <summary>장면을 차린다. 화면이 검을 때 부른다. 데이터가 없거나 차리다가 오류가 나면 모두 되돌리고 null → 장면 없이 결과 창이 열린다.</summary>
        /// <param name="farewells">먼저 떠난 동물들의 작별 기록(차례대로)</param>
        /// <param name="purified">스테이지마다 보스를 정화했는지</param>
        /// <param name="window">장면 위에 열릴 결과 창(이것은 숨기지 않는다)</param>
        /// <param name="whenFinished">이야기가 끝나거나 건너뛰어 결과 창을 열 때 한 번 부른다</param>
        internal static StageEndingCutscene Create(int seeds, PlayerPartyController party, IReadOnlyList<PlayerFarewellRecord> farewells,
            IReadOnlyList<bool> purified, Camera camera, Canvas window, Action whenFinished)
        {
            if (camera == null || !camera.orthographic) return null;
            EndingSceneData data = EndingSceneData.Load();
            EndingSceneData.Home home = data != null ? data.Of(seeds) : null;
            if (home == null || home.Picture == null || home.Path.Length == 0) return null;

            var scene = new StageEndingCutscene(data, home, party, camera, window, whenFinished);
            try
            {
                scene.Build(farewells, purified);
                return scene;
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                scene.Dispose();
                return null;
            }
        }

        // ── 차리기

        private void Build(IReadOnlyList<PlayerFarewellRecord> farewells, IReadOnlyList<bool> purified)
        {
            Vector2 picture = _home.Picture.rect.size / PixelsPerUnit;
            var middle = new Vector2(_cameraStart.x, _cameraStart.y + FarAway);
            _area = new Rect(middle - picture * 0.5f, picture);

            _root = new GameObject("Stage Ending Cutscene");
            _picture = View("Picture", PictureOrder);
            _picture.sprite = _home.Picture;
            // 배경 그림의 피벗이 어디든 자리에 꼭 맞게
            _picture.transform.position = middle - (Vector2)_home.Picture.bounds.center;
            foreach (EndingSceneData.Layer layer in _home.Moving)
            {
                if (layer.Frames.Length == 0) continue;
                SpriteRenderer view = View("Moving", MovingOrder + _moving.Count);
                view.transform.position = At(layer.At);
                _moving.Add((view, layer));
            }
            foreach (EndingSceneData.Shade shade in _home.Asleep)
            {
                SpriteRenderer view = View("Asleep", AsleepOrder);
                view.sprite = shade.Sprite;
                view.transform.position = At(shade.At);
                _asleep.Add((view, shade.Delay));
            }

            PlanWalk();
            HitFxData hitFx = HitFxData.Load();
            Material flash = hitFx != null ? hitFx.FlashMaterial : null;
            _last = Bring(_party.CurrentState.Data, _path[0], false, flash);
            _last.Actor.Crown = CrownView.After(farewells, farewells.Count);
            float met = Meet(farewells, flash);
            PlanAwakening(met);
            Plant(purified);

            _heart = View("Heart", GlowOrder);
            _emblem = View("Emblem", EmblemOrder);
            _heart.transform.position = _emblem.transform.position = At(_home.Heart);
            for (int i = 0; i < ButterflySpots.Length; i++) _butterflies.Add(View("Butterfly", ButterflyOrder));
            BuildOverlay();
            HideScreens();
            Draw();
        }

        // 걸음과 뜀의 시각을 앞에서부터 이어 붙인다
        private void PlanWalk()
        {
            _path = Array.ConvertAll(_home.Path, step => At(step.At));
            int legs = _path.Length - 1, look = Mathf.Clamp(_home.LookFrom, 0, legs);
            _speed = Mathf.Clamp(_party.CurrentState.Data.MoveSpeed * 0.5f, 2f, 3f);
            float first = 0f;
            for (int i = 0; i < look; i++) first += Vector2.Distance(_path[i], _path[i + 1]);
            _firstSpeed = Mathf.Max(_speed, first / LongestWalk);

            _legAt = new float[legs];
            _legEnd = new float[legs];
            float at = WalkAt;
            _lookAt = at;
            for (int i = 0; i < legs; i++)
            {
                if (i == look)
                {
                    _lookAt = at;
                    at += Look;
                }
                bool hop = _home.Path[i + 1].Hop;
                _legAt[i] = at;
                at += hop ? HopSeconds : Vector2.Distance(_path[i], _path[i + 1]) / (i < look ? _firstSpeed : _speed);
                _legEnd[i] = at;
                if (hop) at += HopRest;
            }
            if (look == legs) _lookAt = at;
            _greetAt = at + GreetAfter;
        }

        private Traveller Bring(PlayerAnimalData animal, Vector2 ground, bool facesLeft, Material flash)
        {
            var one = new Traveller
            {
                Actor = new FarewellActor(_party, animal, _art, _root.transform, ground, facesLeft, flash),
                Light = _art.Of(animal.Element),
                Palette = AnimalFxData.InheritedSkillPalette(animal.Element),
                Soul = View("Soul", LightOrder)
            };
            _all.Add(one);
            return one;
        }

        // 먼저 떠난 동물들. 돌려주는 값은 마지막 만남이 끝나는 시각
        private float Meet(IReadOnlyList<PlayerFarewellRecord> farewells, Material flash)
        {
            _giftAt = _greetAt + _last.Actor.GreetingSeconds - GiftLead;
            float met = _giftAt + GiftRise;
            for (int i = 0; i < farewells.Count && i < _home.Friends.Length; i++)
            {
                Traveller friend = Bring(_party.GetState(farewells[i].SlotIndex).Data, At(_home.Friends[i]), false, flash);
                friend.IsFriend = true;
                friend.Returned = farewells[i].Method != PlayerAnimalStatus.Consumed;
                friend.Gift = View("Gift", LightOrder);
                friend.Ring = View("Arrival ring", RingOrder);
                friend.Aura = View("Aura", Order(friend.Actor.Ground) - 1);
                friend.Ring.transform.position = friend.Aura.transform.position = friend.Actor.Ground;
                friend.NoticeAt = _lookAt + NoticeAfter + i * 0.25f;
                friend.ArriveAt = _giftAt + GiftRise + GiftFlight + i * SecondGift;
                friend.DoneAt = friend.ArriveAt + (friend.Returned ? HeadUp : BodyForms + friend.Actor.GreetingSeconds + BodyStays);
                met = Mathf.Max(met, friend.DoneAt);
            }
            return met;
        }

        private void PlanAwakening(float met)
        {
            _gatherAt = met;
            for (int i = 0; i < _all.Count; i++) _all[i].SoulAt = _gatherAt + i * NextSoul;
            _awakeAt = _all[_all.Count - 1].SoulAt + SoulFlight;
            _restAt = _awakeAt + RestAfter;
            _end = _awakeAt + EndAfter;
        }

        // 집이 깨어난 뒤에 자라는 것들: 포식한 동물의 꽃, 보스 셋의 어린나무나 수정
        private void Plant(IReadOnlyList<bool> purified)
        {
            foreach (Traveller friend in _all)
                if (friend.IsFriend && !friend.Returned)
                    Plant(_data.FlowerOf(friend.Actor.Data.Element), friend.Actor.Ground, _awakeAt + FlowersAfter + _growing.Count * NextGrowth, friend.Palette.Highlight);
            for (int i = 0; i < purified.Count && i < _home.Bosses.Length; i++)
                Plant(purified[i] ? _data.Tree : _data.Crystal, At(_home.Bosses[i]), _awakeAt + BossesAfter + i * NextGrowth,
                    purified[i] ? new Color32(214, 250, 150, 255) : new Color32(220, 178, 255, 255));
        }

        private void Plant(Sprite[] frames, Vector2 ground, float at, Color32 color)
        {
            SpriteRenderer view = View("Growing", Order(ground) + 3);
            view.transform.position = ground;
            _growing.Add((view, frames, at, color));
        }

        private void BuildOverlay()
        {
            _overlay = new GameObject("Ending overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = _overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = _window != null ? _window.sortingOrder - 1 : 0;   // 결과 창은 이 위에 열린다
            var scaler = _overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = _overlay.transform;

            _shadeTexture = FarewellScreen.Shade();
            _shade = FarewellScreen.Cover(new GameObject("Shade", typeof(RectTransform)).AddComponent<RawImage>(), root);
            _shade.texture = _shadeTexture;
            _topBar = CutsceneScreen.Bar(root, "Top bar", 1f);
            _bottomBar = CutsceneScreen.Bar(root, "Bottom bar", 0f);
            _leftBar = CutsceneScreen.Bar(root, "Left bar", 0f);
            _rightBar = CutsceneScreen.Bar(root, "Right bar", 1f);

            CutsceneData cutscene = CutsceneData.Load();
            if (cutscene != null) _skipDelay = cutscene.SkipDelay;
            _skipHint = CutsceneScreen.CreateSkipHint(root, cutscene != null ? cutscene.Font : null);
            _skipHint.alignment = TextAlignmentOptions.MidlineRight;
            _skipHint.rectTransform.anchorMin = _skipHint.rectTransform.anchorMax = new Vector2(0.97f, 0f);
            _skipHint.rectTransform.pivot = new Vector2(1f, 0.5f);
            _skipHint.rectTransform.anchoredPosition = new Vector2(0f, BarHeight * 0.5f);
            _skipHint.enabled = false;
        }

        // 전투 화면의 표시(HUD, 낮은 HP의 붉은 가장자리, HP 막대)는 결과 창 뒤에서도 보이면 안 된다 → 장면이 없어질 때까지 숨긴다
        private void HideScreens()
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || !canvas.enabled || canvas == _window || canvas.gameObject == _overlay) continue;
                bool inFront = canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.sortingOrder >= MenuOrder;
                if (inFront || canvas.renderMode == RenderMode.WorldSpace) continue;
                canvas.enabled = false;
                _hidden.Add(canvas);
            }
        }

        // ── 나아가기

        /// <summary>한 프레임 나아간다. 이야기가 끝난 뒤에도 매 프레임 부른다(결과 창 뒤에서 계속 움직인다).</summary>
        internal void Tick()
        {
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, LongestFrame);
            if (!_finished)
            {
                bool canSkip = _elapsed >= _skipDelay && _elapsed < _end && !_skipping && !SceneFader.IsBusy;
                _skipHint.enabled = canSkip && _elapsed < _awakeAt;   // 집이 깨어난 뒤에는 그림만 보인다(건너뛰기는 그대로 된다)
                if (canSkip && CutscenePlayer.SkipPressed()) Skip();
                else if (_elapsed >= _end && !_skipping) Finish();
            }
            Draw();
        }

        // 검어진 동안 마지막 모습으로 건너가고 결과 창을 연다
        private void Skip()
        {
            _skipping = true;
            _skipHint.enabled = false;
            SceneFader.Switch(() =>
            {
                if (_root == null) return;
                _elapsed = Mathf.Max(_elapsed, _end);
                _before = _elapsed;                    // 건너뛴 순간들의 소리와 조각은 내지 않는다
                try { Draw(); }
                catch (Exception error) { Debug.LogException(error); }   // 여기서 멈추면 화면이 검은 채로 남는다
                Finish();
            });
        }

        private void Finish()
        {
            if (_finished) return;
            _finished = true;
            _skipHint.enabled = false;
            _whenFinished?.Invoke();
        }

        private void Draw()
        {
            float now = _elapsed;
            float awake = Ease((now - _awakeAt) / Awakening);
            DrawPicture(now, awake);
            DrawLast(now);
            bool trail = Every(ref _nextTrail, 0.03f);
            foreach (Traveller one in _all)
            {
                if (one.IsFriend) DrawFriend(one, now, trail);
                DrawSoul(one, now, trail);
            }
            foreach (Traveller one in _all)
            {
                float resting = now - _restAt;
                if (resting >= 0f && (!one.IsFriend || one.Returned)) one.Actor.Pose(one.Actor.Art.Rest, (int)(resting / RestFrame));
                if (!one.IsFriend || one.Returned)
                {
                    Color dusk = DuskOnBody;
                    dusk.a *= 1f - awake;
                    one.Actor.Tint(dusk);
                }
                one.Actor.Apply(Order(one.Actor.Ground));
            }
            DrawHeart(now, awake);
            DrawGrowing(now);
            DrawButterflies(now);
            DrawMotes(now);

            float opened = Ease((now - _awakeAt - 0.1f) / 0.9f);
            _topBar.sizeDelta = _bottomBar.sizeDelta = new Vector2(0f, BarHeight * (1f - opened));
            _shade.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.3f, awake));
            PlaceCamera(now);
            _before = now;
        }

        private void DrawPicture(float now, float awake)
        {
            Color tint = Color.Lerp(Dusk, Color.white, awake);
            _picture.color = tint;
            foreach (var (view, layer) in _moving)
            {
                view.sprite = layer.Frames[(int)(now / layer.Seconds) % layer.Frames.Length];
                view.color = tint;
            }
            foreach (var (view, delay) in _asleep)
            {
                Color shade = tint;
                shade.a = 1f - Ease((now - _awakeAt - delay) / ShadeLifts);
                view.color = shade;
                view.enabled = shade.a > 0f;
            }
        }

        // ── 마지막까지 남은 동물

        private void DrawLast(float now)
        {
            FarewellActor actor = _last.Actor;
            int leg = 0;
            while (leg < _legAt.Length && now >= _legEnd[leg]) leg++;
            actor.Lift = 0f;
            actor.ShadowAlpha = 1f;
            if (leg < _legAt.Length && now >= _legAt[leg])
            {
                Vector2 from = _path[leg], to = _path[leg + 1];
                float along = (now - _legAt[leg]) / (_legEnd[leg] - _legAt[leg]);
                bool hop = _home.Path[leg + 1].Hop;
                actor.Ground = Vector2.Lerp(from, to, along);
                if (Mathf.Abs(to.x - from.x) > 0.01f) actor.FacesLeft = to.x < from.x;
                actor.Walk(hop ? _speed : leg < _home.LookFrom ? _firstSpeed : _speed);
                if (hop)
                {
                    actor.Lift = HopHeight * 4f * along * (1f - along);
                    actor.ShadowAlpha = 1f - 0.55f * Mathf.Sin(along * Mathf.PI);
                }
            }
            else
            {
                actor.Ground = _path[leg];
                actor.Walk(0f);
                actor.FacesLeft = false;
            }
            for (int i = 0; i < _legAt.Length; i++)
                if (_home.Path[i + 1].Hop && Passed(_legEnd[i])) Dust(_path[i + 1]);

            Greet(_last, _greetAt, now, _giftAt + GiftRise);
            actor.CrownAlpha = 1f - Ease((now - _giftAt) / CrownFade);
            if (now >= _giftAt + GiftRise && now < _giftAt + GiftRise + GiftFlight + HeadUp) actor.Pose(actor.Art.Eat, 2);
        }

        // ── 먼저 떠난 동물

        private void DrawFriend(Traveller friend, float now, bool trail)
        {
            FarewellActor actor = friend.Actor;
            float since = now - friend.ArriveAt;
            DrawGift(friend, now, trail);
            FarewellSceneData.Show(friend.Ring, friend.Light.Arrive, since < 0f ? -1 : (int)(since / 0.07f));
            if (friend.Returned) DrawWaiting(friend, now, since);
            else DrawMemory(friend, now, since);
            if (friend == _all[1] && Passed(friend.ArriveAt)) Reached?.Invoke(Moment.Reunion);
            actor.Walk(0f);
        }

        // 귀향: 집 쪽을 보고 있다가 알아보고 폴짝 뛰며 돌아선다 → 제 인사 → 다 건너오면 고개를 숙인다 → 빛을 돌려받는다
        private void DrawWaiting(Traveller friend, float now, float since)
        {
            FarewellActor actor = friend.Actor;
            float noticed = now - friend.NoticeAt;
            actor.FacesLeft = noticed >= TurnHop * 0.5f;
            float turning = Mathf.Clamp01(noticed / TurnHop), receiving = Mathf.Clamp01(since / TurnHop);
            actor.Lift = 0.14f * Mathf.Sin(turning * Mathf.PI) + 0.10f * Mathf.Sin(receiving * Mathf.PI);

            float greetAt = friend.NoticeAt + TurnHop + 0.05f;
            Greet(friend, greetAt, now, greetAt + actor.GreetingSeconds);
            float nodding = now - _greetAt - 0.4f;
            if (nodding >= 0f && nodding < 0.9f) actor.Pose(actor.Art.Bow, nodding < 0.2f || nodding > 0.7f ? 0 : 1);
            if (since >= 0f && since < HeadUp) actor.Pose(actor.Art.Eat, 2);
        }

        // 포식: 빛이 닿은 자리에서 제 속성의 빛으로 된 몸이 나타나 인사하고, 빛은 집으로 간다
        private void DrawMemory(Traveller friend, float now, float since)
        {
            FarewellActor actor = friend.Actor;
            float leaving = now - friend.SoulAt;
            actor.FacesLeft = true;
            actor.ShadowAlpha = 0f;
            actor.Alpha = 0.88f * Ease(since / BodyForms) * (1f - Ease(leaving / BodyFades));
            actor.Lift = 0.05f + 0.03f * Mathf.Sin(now * 3f);
            Color light = Color.Lerp(friend.Palette.Highlight, friend.Palette.Body, Ease(since / BodyForms));
            light.a = Mathf.Lerp(1f, 0.62f, Ease(since / (BodyForms * 1.6f)));
            actor.Tint(light);
            FarewellSceneData.Show(friend.Aura, friend.Light.Aura, since < 0f ? -1 : (int)(since / 0.1f));
            float greetAt = friend.ArriveAt + BodyForms;
            if (since >= 0f && now < greetAt) actor.Pose(actor.Art.Greet, 0);
            Greet(friend, greetAt, now, greetAt + actor.GreetingSeconds);

            if (actor.Alpha <= 0f || !Every(ref friend.NextBit, leaving > 0f ? 0.03f : 0.14f)) return;
            PixelBits.Emit(actor.Ground + new Vector2(Between(-0.45f, 0.45f), Between(0.05f, 0.8f)), new Vector2(Between(-0.1f, 0.1f), Between(0.25f, 0.7f)), -0.4f,
                Between(0.4f, 0.8f), _random.Next(1, 3), Pick(friend), true);
        }

        // 왕관이 풀린 빛: 머리 위로 떠올랐다가 친구에게 날아간다
        private void DrawGift(Traveller friend, float now, bool trail)
        {
            bool flying = now >= _giftAt && now < friend.ArriveAt;
            FarewellSceneData.Show(friend.Gift, friend.Light.Light, flying ? (int)((now - _giftAt) * 12f) : -1, true);
            if (!flying) return;
            FarewellActor last = _last.Actor;
            Vector2 crown = last.At(last.Art.Mouth.x - 5f, last.Art.Mouth.y + 14f);
            float side = friend == _all[1] ? 0.24f : -0.24f;
            Vector2 above = crown + new Vector2(side, 0.42f + 0.03f * Mathf.Sin(now * 6f));
            Vector2 target = friend.Returned ? friend.Actor.Mouth : friend.Actor.Ground + Vector2.up * 0.45f;
            float flight = 1f - (friend.ArriveAt - now) / GiftFlight;
            Vector2 at = flight <= 0f ? Vector2.Lerp(crown, above, Ease((now - _giftAt) / GiftRise)) : Arc(above, target, 0.55f, flight);
            friend.Gift.transform.position = at;
            if (trail) Trail(friend, at);
        }

        // 저마다의 빛이 집의 문양으로 모인다
        private void DrawSoul(Traveller one, float now, bool trail)
        {
            float flight = (now - one.SoulAt) / SoulFlight;
            bool flying = flight >= 0f && flight < 1f;
            FarewellSceneData.Show(one.Soul, one.Light.Light, flying ? (int)(flight * SoulFlight * 12f) : -1, true);
            if (!flying) return;
            Vector2 at = Arc(one.Actor.At(0f, 26f), At(_home.Heart), 0.7f, flight);
            one.Soul.transform.position = at;
            if (trail) Trail(one, at);
        }

        // ── 집이 깨어난다

        private void DrawHeart(float now, float awake)
        {
            // 빛이 하나씩 닿을 때마다 문양이 한 부분씩 켜지고, 다 모이면 환해졌다가 은은하게 남는다
            float gathered = 0f;
            int arrived = 0;
            foreach (Traveller one in _all)
            {
                float at = one.SoulAt + SoulFlight;
                gathered += Ease((now - at) / 0.15f) / _all.Count;
                if (now < at) continue;
                arrived++;
                if (!Passed(at)) continue;
                for (int i = 0; i < 8; i++)
                    PixelBits.Emit(At(_home.Heart), Around() * Between(0.3f, 1.1f), 0.4f, Between(0.3f, 0.6f), _random.Next(1, 3), Pick(one), true);
            }
            FarewellSceneData.Show(_emblem, _home.Emblem, arrived == 0 ? -1 : Mathf.CeilToInt(arrived * 3f / _all.Count) - 1);

            float since = now - _awakeAt;
            float flare = since < 0f ? 0f : Mathf.Exp(-since * 2.2f);
            int size = Mathf.Min((int)(gathered * 1.5f + flare * 2.5f), _data.Glow.Length - 1);
            FarewellSceneData.Show(_heart, _data.Glow, gathered > 0f ? size : -1);
            Color glow = HeartColor;
            glow.a = gathered * (Mathf.Lerp(0.34f, 0.15f, awake) + 0.04f * Mathf.Sin(now * 1.7f) + 0.3f * flare);
            _heart.color = glow;

            DrawWave(since);
            if (!Passed(_awakeAt)) return;
            Reached?.Invoke(Moment.Awakening);
            for (int i = 0; i < 44; i++)
                PixelBits.Emit(At(_home.Heart), Around() * Between(0.6f, 2.6f), 0.6f, Between(0.6f, 1.3f), _random.Next(1, 4),
                    i % 3 == 0 ? HeartColor : Pick(_all[i % _all.Count]), true);
        }

        // 깨어나는 빛이 문양에서 둥글게 퍼진다. 고리가 지나는 자리가 반짝인다
        private void DrawWave(float since)
        {
            float along = since / WaveSeconds;
            if (along < 0f || along >= 1f || !Every(ref _nextSpark, 0.016f)) return;
            for (int i = 0; i < 7; i++)
            {
                Vector2 way = Around();
                PixelBits.Emit(At(_home.Heart) + way * (WaveReach * along), way * 1.2f, 0f, Between(0.18f, 0.4f), _random.Next(1, 4),
                    i % 3 == 0 ? Pick(_all[i % _all.Count]) : HeartColor, true);
            }
        }

        private void DrawGrowing(float now)
        {
            foreach (var (view, frames, at, color) in _growing)
            {
                float since = now - at;
                int index = since < 0f ? -1 : (int)(since / GrowthFrame);
                if (index > 5) index = Sway[(int)((since - 6f * GrowthFrame) / SwayFrame) % Sway.Length];
                FarewellSceneData.Show(view, frames, index);
                if (!Passed(at + 4f * GrowthFrame)) continue;
                for (int i = 0; i < 10; i++)
                    PixelBits.Emit((Vector2)view.transform.position + new Vector2(Between(-0.2f, 0.2f), Between(0.1f, 0.5f)),
                        new Vector2(Between(-0.8f, 0.8f), Between(0.3f, 1.2f)), 1.6f, Between(0.35f, 0.7f), _random.Next(1, 3), color, true);
            }
        }

        private void DrawButterflies(float now)
        {
            if (_data.Butterfly.Length == 0) return;
            Vector2 middle = _home.Friends.Length > 0 ? _home.Friends[0] : _home.Heart;
            for (int i = 0; i < _butterflies.Count; i++)
            {
                SpriteRenderer view = _butterflies[i];
                float shown = Ease((now - _awakeAt - 0.9f - i * 0.18f) / 0.6f);
                view.enabled = shown > 0f;
                if (!view.enabled) continue;
                float time = now * (0.55f + 0.06f * i) + i * 2.1f;
                Vector2 at = middle + ButterflySpots[i] + new Vector2(20f * Mathf.Sin(time) + 7f * Mathf.Sin(time * 2.7f), 9f * Mathf.Sin(time * 1.6f + i) + 4f * Mathf.Sin(time * 4.3f));
                view.transform.position = At(at);
                view.flipX = Mathf.Cos(time) < 0f;
                float beat = Mathf.Repeat(now * 1.1f + i * 0.37f, 1f);          // 몇 번 치고 잠깐 미끄러진다
                view.sprite = _data.Butterfly[beat > 0.72f ? 0 : (int)(beat * 14f) % _data.Butterfly.Length];
                Color color = Color.Lerp(_all[i % _all.Count].Palette.Highlight, Color.white, 0.25f);
                color.a = shown;
                view.color = color;
            }
        }

        // 깨어난 집 둘레에 떠오르는 작은 빛
        private void DrawMotes(float now)
        {
            if (now < _awakeAt || !Every(ref _nextMote, 0.17f)) return;
            Vector2 view = _camera.transform.position;
            var at = new Vector2(view.x + Between(-1f, 1f) * _size * _camera.aspect, view.y + Between(-0.95f, 0.35f) * _size);
            PixelBits.Emit(at, new Vector2(Between(-0.08f, 0.08f), Between(0.1f, 0.28f)), 0f, Between(1.6f, 2.8f), _random.Next(1, 3), new Color(1f, 0.95f, 0.7f, 0.85f), true);
        }

        // ── 작은 것들

        // 배경 그림의 픽셀 → 게임 속 자리
        private Vector2 At(Vector2 pixel) => new Vector2(_area.xMin + pixel.x / PixelsPerUnit, _area.yMax - pixel.y / PixelsPerUnit);

        private int Order(Vector2 ground) => 20 + Mathf.RoundToInt((_area.yMax - ground.y) * PixelsPerUnit) * 5;

        private static Vector2 Arc(Vector2 from, Vector2 to, float height, float t)
        {
            float along = t * t * (3f - 2f * t);
            Vector2 middle = Vector2.Lerp(from, to, 0.45f) + Vector2.up * height;
            return Vector2.Lerp(Vector2.Lerp(from, middle, along), Vector2.Lerp(middle, to, along), along);
        }

        private void Greet(Traveller one, float startAt, float now, float until)
        {
            float thump = one.Actor.Greet(startAt, _before, now, until);
            if (thump == 0f) return;
            for (int i = 0; i < 9; i++)
                PixelBits.Emit(one.Actor.At(thump + Between(-5f, 5f), -2f), new Vector2(Between(-0.9f, 0.9f), Between(0.4f, 1.3f)), 3.5f,
                    Between(0.25f, 0.45f), _random.Next(1, 3), one.Palette.Highlight, true);
        }

        private void Trail(Traveller one, Vector2 at) =>
            PixelBits.Emit(at + new Vector2(Between(-0.06f, 0.06f), Between(-0.08f, 0.04f)), new Vector2(Between(-0.15f, 0.15f), Between(-0.1f, 0.25f)), 0.5f,
                Between(0.25f, 0.5f), _random.Next(1, 3), Pick(one), true);

        private void Dust(Vector2 ground)
        {
            var color = new Color(0.86f, 0.88f, 0.94f, 0.8f);
            for (int i = 0; i < 6; i++)
                PixelBits.Emit(ground + new Vector2(Between(-0.2f, 0.2f), Between(-0.05f, 0.03f)), new Vector2(Between(-0.7f, 0.7f), Between(0.2f, 0.7f)), 2f,
                    Between(0.2f, 0.4f), _random.Next(1, 3), color, true);
        }

        private void PlaceCamera(float now)
        {
            FitView();
            float along = Mathf.Clamp01((now - Mathf.Max(0.3f, _lookAt - PanLead)) / PanSeconds);
            along = along * along * along * (along * (along * 6f - 15f) + 10f);
            Vector2 from = Clamp(At(_home.ViewFrom)), to = Clamp(At(_home.ViewTo));
            Vector2 at = Vector2.Lerp(from, to, along);
            _camera.orthographicSize = _size;
            _camera.transform.position = new Vector3(at.x, at.y, _cameraStart.z);
        }

        // 화면 모양에 맞춰 비추는 크기를 정한다. 장면 도중에 창 크기가 바뀌어도 맞는다
        private void FitView()
        {
            float aspect = _camera.aspect;
            _size = Mathf.Min(Mathf.Max(HalfHeight, HalfWidth / aspect), _area.height * 0.5f, Mathf.Max(_area.width * 0.5f / aspect, LeastHalfHeight));
            float spare = Mathf.Max(0f, 0.5f - _area.width * 0.25f / (_size * aspect));   // 그림이 모자란 한쪽의 너비(화면 너비 = 1)
            _leftBar.anchorMin = Vector2.zero;
            _leftBar.anchorMax = new Vector2(spare, 1f);
            _rightBar.anchorMin = new Vector2(1f - spare, 0f);
            _rightBar.anchorMax = Vector2.one;
        }

        private Vector2 Clamp(Vector2 view)
        {
            Vector2 at = StageLabFlow.ClampView(_area, view, _size, _camera.aspect);
            if (_size * _camera.aspect > _area.width * 0.5f) at.x = _area.center.x;
            return at;
        }

        private bool Passed(float at) => _before < at && _elapsed >= at;

        // 장면 시각으로 interval마다 한 번 참
        private bool Every(ref float next, float interval)
        {
            if (_elapsed < next) return false;
            next = _elapsed + interval;
            return true;
        }

        private Vector2 Around()
        {
            float turn = Between(0f, Mathf.PI * 2f);
            return new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
        }

        private float Between(float low, float high) => Mathf.Lerp(low, high, (float)_random.NextDouble());

        private Color Pick(Traveller one) => _random.Next(3) == 0 ? one.Palette.Highlight : one.Palette.Body;

        private static float Ease(float t) => TitleCard.Ease(t);

        private SpriteRenderer View(string name, int order)
        {
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(_root.transform, false);
            view.sortingOrder = order;
            return view;
        }

        public void Dispose()
        {
            if (_root != null)
            {
                _root.SetActive(false);
                Object.Destroy(_root);
            }
            if (_overlay != null)
            {
                _overlay.SetActive(false);
                Object.Destroy(_overlay);
            }
            if (_shadeTexture != null) Object.Destroy(_shadeTexture);
            foreach (Canvas canvas in _hidden)
                if (canvas != null) canvas.enabled = true;
            _hidden.Clear();
            if (_camera == null) return;
            _camera.transform.position = _cameraStart;
            _camera.orthographicSize = _sizeStart;
        }
    }
}
