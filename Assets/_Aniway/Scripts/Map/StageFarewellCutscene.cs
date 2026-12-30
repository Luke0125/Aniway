using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace AniWay
{
    /// <summary>작별 장면(약 8초). 보스 방의 열린 문 앞에 떠나는 동물과 남은 동물이 서고, 고른 방법에 따라 다르게 헤어진다.
    /// 귀향: 동물마다 다른 인사 → 작은 빛이 남은 동물에게 → 문으로 걸어가 한 번 돌아보고 빛 속으로.
    /// 포식: 누워서 눈을 감는다 → 몸이 제 속성의 빛으로 바뀌어 남은 동물에게 → 남은 동물이 빈자리에 고개를 숙인다.
    /// 작별의 결과(스킬·습성·축복·포만감)는 장면 전에 이미 정해져 있고 여기서는 보여 주기만 한다.
    /// 게임 시간이 멈춘 동안 나오므로 모두 실제 시간으로 잰다. 처음 1초가 지나면 건너뛸 수 있고, 건너뛰어도 같은 화면 전환으로 끝난다.
    /// 그림과 문장은 FarewellSceneData, 동물 하나는 FarewellActor, 띠와 글은 FarewellScreen이 맡는다.</summary>
    internal sealed class StageFarewellCutscene : IDisposable
    {
        // ── 화면
        private const float Zoom = 2f;                 // 1080p에서 그림 한 칸이 화면 2칸 → 4칸
        private const float Reveal = 0.35f;            // 선택 창에서 검은 화면으로 이어졌다가 장면이 밝아지는 시간
        private const float FadeToBlack = 0.18f, BlackHold = 0.10f, FadeFromBlack = 0.22f;
        private const float Settle = 1.1f;             // 처음에 화면이 살짝 내려와 자리 잡는 시간
        private const float LongestFrame = 0.1f;       // 잠깐 멈췄다 돌아와도 장면이 건너뛰지 않게
        private const float DoorInset = 0.5f;          // 문에서 화면 끝까지
        private const float ReturnDim = 0.32f, DevourDim = 0.80f;

        // ── 자리: 화면 가운데에서 문 쪽으로(x), 문의 높이에서 위로(y). 단위 m
        private static readonly Vector2 LeavingSpot = new Vector2(1.05f, 0f);
        private static readonly Vector2[] PairSpots = { new Vector2(-1.85f, 0.55f), new Vector2(-0.80f, -0.60f) };
        private static readonly Vector2 SingleSpot = new Vector2(-1.10f, 0f);

        // ── 귀향의 시각(초)
        private const float GreetAt = 0.8f;
        private const float GiftLead = 0.3f;           // 인사의 마지막 그림이 끝나기 조금 전에 빛이 떠오른다
        private const float GiftRise = 0.4f, GiftFlight = 0.7f;
        private const float SecondGift = 0.14f;        // 둘째 동물에게는 조금 늦게 닿는다
        private const float LeaveAfterGift = 0.75f;
        private const float LookBackSpot = 0.95f;      // 문 앞 이만큼에서 돌아본다(m)
        private const float LookBack = 0.8f, Turn = 0.14f;
        private const float LongestWalk = 1.8f;        // 화면이 넓어 문까지 멀어도 이 시간 안에 간다
        private const float IntoLight = 0.4f;
        private const float AfterLeaving = 0.5f;
        private const float AnswerSeconds = 1.2f;      // 남은 동물도 제 인사로 답한다

        // ── 포식의 시각(초)
        private const float RestAt = 0.8f, EyesShutAt = 1.1f, LieAt = 1.5f, DissolveAt = 2.1f;
        private const float DissolveFrame = 0.13f;
        private const float GatherAfter = 0.65f, SplitAfter = 1.35f, DevourFlight = 0.75f;
        private const float OpenMouth = 0.3f, Swallow = 0.4f, HeadUp = 0.85f;
        private const float BowAfter = 1.45f, BowSeconds = 1.55f;

        private readonly FarewellSceneData _data;
        private readonly FarewellSceneData.ElementArt _light;
        private readonly (Color32 Shadow, Color32 Body, Color32 Highlight) _palette;
        private readonly GameObject _root;
        private readonly FarewellScreen _screen;
        private readonly float _skipDelay;
        private readonly Action _giftArrived;
        private readonly bool _returning;

        private readonly StageLabExit _exit;
        private readonly Camera _camera;
        private readonly Vector3 _cameraStart;
        private readonly float _sizeStart, _size;
        private readonly Vector2 _view;
        private readonly Rect _roomView;
        private readonly Rigidbody2D _player;
        private readonly Vector2 _playerStart;
        private readonly Canvas _hud;
        private readonly bool _hudWasEnabled;
        private readonly Renderer[] _playerRenderers;
        private readonly bool[] _playerRenderingWasOff;

        private readonly FarewellActor _leaving;
        private readonly List<FarewellActor> _survivors = new List<FarewellActor>(2);
        private readonly List<FarewellActor> _depth = new List<FarewellActor>(3);
        private readonly CrownView.Kind _crownAfter;
        private readonly Vector2 _outward, _start, _threshold, _beyond, _friends;
        private readonly SpriteRenderer _dim, _door, _trace;
        private readonly SpriteRenderer[] _lights, _rings, _auras;
        private readonly Color _doorColor;
        private readonly float _walkSpeed, _firstWalk, _lastWalk;
        private readonly float _giftAt, _leaveAt, _bowAt, _end;
        private readonly float[] _arriveAt;
        private readonly Random _random = new Random(103);

        private float _elapsed, _before = -1f;         // 지금과 지난 프레임의 장면 시각
        private float _nextTrail, _nextDust;
        private float _shakeAt = float.NegativeInfinity, _shake;
        private float _blackout;
        private bool _gameplayShown;

        internal bool Finished { get; private set; }

        internal StageFarewellCutscene(PlayerFarewellRecord record, IReadOnlyList<PlayerFarewellRecord> history,
            PlayerPartyController party, StageLabRoom room, Rect roomView, Rigidbody2D player, Camera camera, Canvas hud, Action giftArrived)
        {
            _data = FarewellSceneData.Load();
            _returning = record.Method == PlayerAnimalStatus.Returned;
            _giftArrived = giftArrived;
            _exit = room.Exit;
            _camera = camera;
            _cameraStart = camera.transform.position;
            _sizeStart = camera.orthographicSize;
            _roomView = roomView;
            _player = player;
            _playerStart = player.position;
            _hud = hud;
            _hudWasEnabled = hud != null && hud.enabled;
            _playerRenderers = party.GetComponentsInChildren<Renderer>(true);
            _playerRenderingWasOff = new bool[_playerRenderers.Length];

            PlayerAnimalData chosen = party.GetState(record.SlotIndex).Data;
            _light = _data.Of(chosen.Element);
            _palette = AnimalFxData.InheritedSkillPalette(chosen.Element);
            Vector2 door = _exit.FarewellDoorPosition;
            _outward = door.x >= room.Center.x ? Vector2.right : Vector2.left;
            float aspect = camera.aspect;
            _size = Mathf.Min(_sizeStart / Zoom, roomView.height * 0.5f, roomView.width * 0.5f / aspect);
            float halfWidth = _size * aspect;
            float centerX = Mathf.Clamp(door.x - _outward.x * (halfWidth - DoorInset), roomView.xMin + halfWidth, roomView.xMax - halfWidth);
            // 아래 띠가 위 띠보다 두꺼운 만큼 내려다보아, 띠 사이의 가운데에 동물이 오게 한다
            float barShift = (FarewellScreen.BottomBar - FarewellScreen.TopBar) / 1080f * _size;
            _view = new Vector2(centerX, door.y + 0.40f - barShift);

            _root = new GameObject("Stage Farewell Cutscene");
            HitFxData hitFx = HitFxData.Load();
            Material flash = hitFx != null ? hitFx.FlashMaterial : null;
            Vector2 Spot(Vector2 spot) => new Vector2(centerX + _outward.x * spot.x, door.y + spot.y);
            bool towardFriends = _outward.x > 0f;
            _start = Spot(LeavingSpot);
            _leaving = new FarewellActor(party, chosen, _data, _root.transform, _start, towardFriends, flash);
            bool pair = party.SurvivingCount == 2;
            for (int i = 0; i < 3; i++)
                if (party.IsPlayable(i))
                    _survivors.Add(new FarewellActor(party, party.GetState(i).Data, _data, _root.transform,
                        Spot(pair ? PairSpots[Mathf.Min(_survivors.Count, 1)] : SingleSpot), !towardFriends, flash));
            _depth.Add(_leaving);
            _depth.AddRange(_survivors);
            foreach (FarewellActor friend in _survivors) _friends += friend.Ground / _survivors.Count;

            // 이번 작별은 이미 기록의 끝에 들어 있다 → 빛이 닿기 전까지는 그것을 뺀 왕관을 쓴다
            CrownView.Kind crownBefore = CrownView.After(history, history.Count - 1);
            _crownAfter = CrownView.After(history, history.Count);
            foreach (FarewellActor actor in _depth) actor.Crown = crownBefore;

            _dim = View("Dim", 12);
            _dim.sprite = _data.Dot;
            _door = View("Door light", 13);
            _door.sprite = _returning ? _data.DoorLight : null;
            _door.flipX = _outward.x < 0f;
            _door.transform.position = door + _outward * DoorInset;
            _doorColor = _data.DoorColor(record.Stage);
            _trace = View("Trace", 13);
            _trace.transform.position = _start;
            _lights = Views("Light", 60);
            _rings = Views("Arrival ring", 13);
            _auras = Views("Aura", 13);

            // 장면의 시각을 정한다
            _threshold = new Vector2(door.x - _outward.x * LookBackSpot, door.y);
            _beyond = new Vector2(door.x + _outward.x * 0.2f, door.y);
            float toThreshold = Vector2.Distance(_start, _threshold);
            _walkSpeed = Mathf.Max(chosen.MoveSpeed * 0.5f, toThreshold / LongestWalk);
            _firstWalk = toThreshold / _walkSpeed;
            _lastWalk = Vector2.Distance(_threshold, _beyond) / _walkSpeed;
            _arriveAt = new float[_survivors.Count];
            _giftAt = _returning ? GreetAt + _leaving.Art.LapSeconds + Length(_leaving.Art.Greeting) - GiftLead : DissolveAt + GatherAfter;
            float flightAt = _returning ? _giftAt + GiftRise : DissolveAt + SplitAfter;
            for (int i = 0; i < _arriveAt.Length; i++)
                _arriveAt[i] = flightAt + i * SecondGift + (_returning ? GiftFlight : DevourFlight);
            float lastArrival = _arriveAt[_arriveAt.Length - 1];
            _leaveAt = lastArrival + LeaveAfterGift;
            _bowAt = lastArrival + BowAfter;
            _end = _returning ? _leaveAt + _firstWalk + LookBack + _lastWalk + AfterLeaving : _bowAt + BowSeconds;

            FarewellSceneData.AnimalArt art = _leaving.Art;
            AnimalCardData card = art.Card;
            CutsceneData cutscene = CutsceneData.Load();
            _skipDelay = cutscene != null ? cutscene.SkipDelay : 1f;
            _screen = new FarewellScreen($"{chosen.DisplayName}  ·  {(_returning ? "귀향" : "포식")}", Accent(_returning),
                _returning ? art.ReturnLine : art.DevourLine, _returning ? art.LeaveLine : art.InheritLine,
                cutscene != null ? cutscene.Font : null,
                _returning ? (card != null ? card.TraitIcon : null, card != null ? "습성 · " + card.TraitName : "습성")
                    : (card != null ? card.SkillIcon : null, card != null ? "스킬 · " + card.SkillName : "스킬"),
                _returning ? (_data.BlessingIcon, "축복 +1") : (_data.SatietyIcon, "포만감 회복"));

            for (int i = 0; i < _playerRenderers.Length; i++)
            {
                _playerRenderingWasOff[i] = _playerRenderers[i].forceRenderingOff;
                _playerRenderers[i].forceRenderingOff = true;
            }
            if (_hud != null) _hud.enabled = false;
            Draw();
        }

        /// <summary>한 프레임 나아간다. 다 끝났으면 false.</summary>
        internal bool Tick()
        {
            if (_camera == null || _exit == null) return false;
            if (_elapsed >= _end) return TickBlackout();
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, LongestFrame);

            bool canSkip = _elapsed >= _skipDelay;
            _screen.ShowSkipHint(canSkip);
            if (canSkip && CutscenePlayer.SkipPressed())
            {
                _elapsed = _end;
                return TickBlackout();
            }
            Draw();
            return true;
        }

        // 귀향과 포식의 색은 결과 화면·게임 오버 기록과 같다
        private static Color Accent(bool returning) => returning ? new Color(0.57f, 0.89f, 0.72f) : new Color(1f, 0.64f, 0.5f);

        private void Draw()
        {
            float now = _elapsed;
            if (_returning) DrawReturn(now);
            else DrawDevour(now);
            DrawGift(now);

            Color dim = Color.black;
            dim.a = (_returning ? ReturnDim : DevourDim) * Ease((now - 0.2f) / 1.0f);
            _dim.color = dim;
            _screen.SetCurtain(1f - Ease(now / Reveal));
            float firstLine = Ease((now - (_returning ? GreetAt : RestAt) + 0.1f) / 0.4f);
            float secondLineAt = _returning ? _leaveAt : _arriveAt[0] + 0.25f;
            float secondLine = Ease((now - secondLineAt - 0.25f) / 0.4f);
            _screen.Draw(Ease((now - 0.3f) / 0.4f), firstLine * (1f - Ease((now - secondLineAt) / 0.25f)), secondLine,
                Ease((now - _arriveAt[0] - 0.2f) / 0.35f));

            // 아래에 선 동물이 앞에 그려진다. 한 마리가 기운 · 몸 · 왕관의 세 칸을 쓴다
            _depth.Sort((a, b) => b.Ground.y.CompareTo(a.Ground.y));
            for (int i = 0; i < _depth.Count; i++)
            {
                int order = 20 + i * 5;
                _depth[i].Apply(order);
                int survivor = _survivors.IndexOf(_depth[i]);
                if (survivor >= 0) _auras[survivor].sortingOrder = order - 1;
            }
            PlaceCamera(now);
            _before = now;
        }

        // ── 귀향

        private void DrawReturn(float now)
        {
            bool towardFriends = _outward.x > 0f;
            float greeting = now - GreetAt;
            float lap = _leaving.Art.LapSeconds;
            if (greeting > 0f && greeting < lap) RunAroundFriends(greeting / lap, lap);
            else if (now < _leaveAt)
            {
                _leaving.Ground = _start;
                _leaving.FacesLeft = towardFriends;
                _leaving.Walk(0f);
                if (greeting >= lap) Greet(_leaving, GreetAt + lap, now, _giftAt + GiftRise);
            }
            else WalkAway(now - _leaveAt);

            // 남은 동물은 떠나는 동물이 돌아볼 때 제 인사로 답한다
            float answerAt = _leaveAt + _firstWalk + Turn;
            foreach (FarewellActor friend in _survivors)
                if (now >= answerAt) Greet(friend, answerAt, now, answerAt + AnswerSeconds);

            Color light = _doorColor;
            light.a *= 0.55f * Ease((now - 0.2f) / 0.8f) + 0.35f * Ease((now - _leaveAt - _firstWalk - LookBack) / IntoLight);
            _door.color = light;
        }

        // 인사 그림을 차례로 보인다. 끝나면 until까지 마지막 그림으로 있는다
        private void Greet(FarewellActor actor, float startAt, float now, float until)
        {
            FarewellSceneData.Step[] steps = actor.Art.Greeting;
            if (steps.Length == 0 || now >= until) return;
            float at = startAt;
            for (int i = 0; i < steps.Length; i++)
            {
                if (now < at + steps[i].Seconds || i == steps.Length - 1)
                {
                    actor.Pose(actor.Art.Greet, steps[i].Frame);
                    if (steps[i].Thump != 0f && Passed(at)) Thump(actor, steps[i].Thump);
                    return;
                }
                at += steps[i].Seconds;
            }
        }

        private void RunAroundFriends(float progress, float seconds)
        {
            float turn = Mathf.Lerp(progress, Ease(progress), 0.5f) * Mathf.PI * 2f;
            Vector2 radius = new Vector2(Mathf.Abs(_start.x - _friends.x), 1.2f);
            Vector2 before = _leaving.Ground;
            // 문 쪽에서 출발해 친구들의 뒤로 돌아 앞으로 나온다
            _leaving.Ground = new Vector2(_friends.x + _outward.x * Mathf.Cos(turn) * radius.x, _start.y + Mathf.Sin(turn) * radius.y);
            if (Mathf.Abs(_leaving.Ground.x - before.x) > 0.0001f) _leaving.FacesLeft = _leaving.Ground.x < before.x;
            float length = Mathf.PI * 2f * Mathf.Sqrt((radius.x * radius.x + radius.y * radius.y) * 0.5f);
            _leaving.Walk(length / seconds);
            Dust(_leaving);
        }

        private void WalkAway(float since)
        {
            bool towardFriends = _outward.x > 0f;
            float lastWalkAt = _firstWalk + LookBack;
            if (since < _firstWalk)
            {
                _leaving.Ground = Vector2.Lerp(_start, _threshold, since / _firstWalk);
                _leaving.FacesLeft = !towardFriends;
                _leaving.Walk(_walkSpeed);
            }
            else if (since < lastWalkAt)
            {
                float looking = since - _firstWalk;
                _leaving.Ground = _threshold;
                _leaving.FacesLeft = looking > Turn && looking < LookBack - Turn ? towardFriends : !towardFriends;
                _leaving.Walk(0f);
            }
            else
            {
                float leaving = since - lastWalkAt;
                _leaving.Ground = Vector2.Lerp(_threshold, _beyond, leaving / _lastWalk);
                _leaving.FacesLeft = !towardFriends;
                _leaving.Walk(leaving < _lastWalk ? _walkSpeed : 0f);
                float fade = Mathf.Max(0f, leaving - (_lastWalk - IntoLight)) / IntoLight;
                Color tint = Color.Lerp(_doorColor, Color.white, 0.4f);
                tint.a = Ease(fade * 1.6f);
                _leaving.Tint(tint);
                _leaving.Alpha = 1f - Ease((fade - 0.4f) / 0.6f);
                _leaving.ShadowAlpha = 1f - Ease(fade);
            }
        }

        // ── 포식

        private void DrawDevour(float now)
        {
            FarewellSceneData.AnimalArt art = _leaving.Art;
            _leaving.CrownAlpha = 1f - Ease((now - RestAt) / 0.4f);
            float dissolving = now - DissolveAt;
            float dissolveSeconds = Mathf.Max(1, art.Dissolve.Length) * DissolveFrame;
            if (dissolving < 0f)
            {
                if (now >= RestAt) _leaving.Pose(art.Rest, now < EyesShutAt ? 0 : now < LieAt ? 1 : 2);
            }
            else
            {
                if (art.Dissolve.Length > 0) _leaving.Pose(art.Dissolve, (int)(dissolving / DissolveFrame));
                _leaving.Alpha = dissolving < dissolveSeconds ? 1f : 0f;
                _leaving.ShadowAlpha = 1f - Ease(dissolving / (dissolveSeconds * 0.7f));
                // 흩어진 빛이 한곳으로 모인다
                if (dissolving > 0.3f && now < DissolveAt + SplitAfter && Every(ref _nextDust, 0.03f))
                {
                    Vector2 from = _start + new Vector2(Between(-0.45f, 0.45f), Between(0.05f, 0.75f));
                    float life = Between(0.25f, 0.4f);
                    PixelBits.Emit(from, (LightHome - from) / life, 0f, life, _random.Next(1, 3), Pick(), true);
                }
            }

            // 남은 자국은 빛이 떠난 뒤에도 잠시 빛나다가, 고개를 숙이는 동안 꺼진다
            float traced = dissolving - 5f * DissolveFrame;
            Show(_trace, _light.Trace, traced <= 0f ? -1 : Mathf.Max(0, (int)((now - _bowAt - 0.45f) / 0.18f)));
            Color trace = Color.white;
            trace.a = Ease(traced / 0.4f);
            _trace.color = trace;

            for (int i = 0; i < _survivors.Count; i++)
            {
                FarewellActor friend = _survivors[i];
                float since = now - _arriveAt[i];
                if (now >= _bowAt) friend.Pose(friend.Art.Bow, now < _bowAt + 0.2f ? 0 : 1);
                else if (since > -OpenMouth && since < 0.06f) friend.Pose(friend.Art.Eat, 0);
                else if (since >= 0.06f && since < Swallow) friend.Pose(friend.Art.Eat, 1);
                else if (since >= Swallow && since < Swallow + HeadUp) friend.Pose(friend.Art.Eat, 2);
                Show(_auras[i], _light.Aura, since < 0.12f ? -1 : (int)((since - 0.12f) / 0.1f));
                _auras[i].transform.position = friend.Ground;
                Color white = Color.white;
                white.a = since < 0f ? 0f : 0.85f * (1f - Ease((since - 0.05f) / 0.2f)) * GameSettings.FlashStrength;
                friend.Tint(white);
            }
        }

        // ── 둘에 같은 것: 빛이 날아가 닿고, 왕관이 바뀐다

        private void DrawGift(float now)
        {
            float flight = _returning ? GiftFlight : DevourFlight;
            bool trail = Every(ref _nextTrail, 0.025f);
            for (int i = 0; i < _survivors.Count; i++)
            {
                FarewellActor friend = _survivors[i];
                float since = now - _arriveAt[i];
                bool flying = now >= _giftAt && since < 0f;
                Show(_lights[i], _light.Light, flying ? (int)((now - _giftAt) * 12f) : -1, true);
                if (flying)
                {
                    Vector2 at = LightAt(now, 1f + since / flight, friend);
                    _lights[i].transform.position = at;
                    if (trail)
                        PixelBits.Emit(at + new Vector2(Between(-0.06f, 0.06f), Between(-0.08f, 0.04f)),
                            new Vector2(Between(-0.15f, 0.15f), Between(-0.1f, 0.25f)), 0.5f, Between(0.25f, 0.5f), _random.Next(1, 3), Pick(), true);
                }

                Show(_rings[i], _light.Arrive, since < 0f ? -1 : (int)(since / 0.07f));
                _rings[i].transform.position = friend.Ground;
                if (since < 0f) continue;
                friend.Crown = _crownAfter;
                friend.CrownAlpha = Ease((since - (_returning ? 0.1f : Swallow)) / 0.25f);
                if (_returning)
                {
                    friend.Lift = 0.10f * Mathf.Sin(Mathf.Clamp01(since / 0.3f) * Mathf.PI);
                    if (since < 0.9f) friend.Pose(friend.Art.Eat, 2);
                }
                if (!Passed(_arriveAt[i])) continue;
                if (i == 0) _giftArrived?.Invoke();
                Shake(_returning ? 0.02f : 0.05f);
            }
        }

        // 빛이 모이는 자리: 귀향은 친구들 쪽 가슴 앞, 포식은 누운 자리 위
        private Vector2 LightHome => _returning ? _start + new Vector2(-_outward.x * 0.5f, 0.85f) : _start + new Vector2(0f, 0.95f);

        private Vector2 LightAt(float now, float progress, FarewellActor friend)
        {
            Vector2 home = LightHome + Vector2.up * (0.04f * Mathf.Sin(now * 6f));
            if (progress <= 0f)
                return _returning ? Vector2.Lerp(_start + new Vector2(-_outward.x * 0.2f, 0.45f), home, Ease((now - _giftAt) / GiftRise)) : home;
            float along = progress * progress * (3f - 2f * progress);
            Vector2 middle = Vector2.Lerp(home, friend.Mouth, 0.45f) + Vector2.up * 0.75f;
            return Vector2.Lerp(Vector2.Lerp(home, middle, along), Vector2.Lerp(middle, friend.Mouth, along), along);
        }

        // ── 작은 것들

        private bool Passed(float at) => _before < at && _elapsed >= at;

        // 장면 시각으로 interval마다 한 번 참
        private bool Every(ref float next, float interval)
        {
            if (_elapsed < next) return false;
            next = _elapsed + interval;
            return true;
        }

        private float Between(float low, float high) => Mathf.Lerp(low, high, (float)_random.NextDouble());

        private Color Pick() => _random.Next(3) == 0 ? _palette.Highlight : _palette.Body;

        private void Thump(FarewellActor actor, float x)
        {
            Shake(0.03f);
            Color32 color = AnimalFxData.InheritedSkillPalette(actor.Data.Element).Highlight;
            for (int i = 0; i < 9; i++)
                PixelBits.Emit(actor.At(x + Between(-5f, 5f), -2f), new Vector2(Between(-0.9f, 0.9f), Between(0.4f, 1.3f)), 3.5f,
                    Between(0.25f, 0.45f), _random.Next(1, 3), color, true);
        }

        private void Dust(FarewellActor actor)
        {
            if (!Every(ref _nextDust, 0.045f)) return;
            var color = new Color(0.86f, 0.84f, 0.78f, 0.8f);
            for (int i = 0; i < 2; i++)
                PixelBits.Emit(actor.At(Between(-10f, 2f), Between(-4f, 0f)), new Vector2(Between(-0.3f, 0.3f), Between(0.2f, 0.7f)), 0.8f,
                    Between(0.2f, 0.4f), _random.Next(1, 3), color, true);
        }

        private void Shake(float strength)
        {
            _shake = strength * GameSettings.ShakeStrength;
            _shakeAt = _elapsed;
        }

        private void PlaceCamera(float now)
        {
            float late = 1f - Mathf.Clamp01(now / Settle);
            float since = now - _shakeAt;
            Vector2 focus = _view + Vector2.up * (0.35f * late * late * late);
            if (since < 0.5f)
                focus += new Vector2(Mathf.Sin(since * 46f), 0.7f * Mathf.Cos(since * 57f)) * (_shake * Mathf.Exp(-since * 8f));
            Vector2 at = StageLabFlow.ClampView(_roomView, focus, _size, _camera.aspect);
            _camera.orthographicSize = _size;
            _camera.transform.position = new Vector3(at.x, at.y, _cameraStart.z);
            _dim.transform.position = at;
            if (_dim.sprite == null) return;
            Vector2 dot = _dim.sprite.bounds.size;
            _dim.transform.localScale = new Vector3((_size * _camera.aspect * 2f + 1f) / dot.x, (_size * 2f + 1f) / dot.y, 1f);
        }

        private SpriteRenderer View(string name, int order)
        {
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(_root.transform, false);
            view.sortingOrder = order;
            return view;
        }

        private SpriteRenderer[] Views(string name, int order)
        {
            var views = new SpriteRenderer[_survivors.Count];
            for (int i = 0; i < views.Length; i++) views[i] = View(name, order);
            return views;
        }

        // index가 0보다 작거나(아직) 그림 수를 넘으면(끝) 숨긴다. loop면 되풀이한다
        private static void Show(SpriteRenderer view, Sprite[] frames, int index, bool loop = false)
        {
            if (loop && index >= 0 && frames.Length > 0) index %= frames.Length;
            view.enabled = index >= 0 && index < frames.Length;
            if (view.enabled) view.sprite = frames[index];
        }

        private static float Length(FarewellSceneData.Step[] steps)
        {
            float seconds = 0f;
            foreach (FarewellSceneData.Step step in steps) seconds += step.Seconds;
            return seconds;
        }

        private static float Ease(float t) => TitleCard.Ease(t);

        // ── 끝

        // 검어졌다가 게임 화면으로 밝아진다. 끝나면 false
        private bool TickBlackout()
        {
            _screen.ShowSkipHint(false);
            _blackout += Time.unscaledDeltaTime;
            if (!_gameplayShown)
            {
                _screen.SetCurtain(Ease(_blackout / FadeToBlack));
                if (_blackout >= FadeToBlack)
                {
                    ShowGameplay();
                    _blackout = FadeToBlack;
                }
                return true;
            }

            float reveal = (_blackout - FadeToBlack - BlackHold) / FadeFromBlack;
            _screen.SetCurtain(1f - Ease(reveal));
            Finished = reveal >= 1f;
            return !Finished;
        }

        // 장면을 치우고 화면을 장면 전으로 되돌린다
        private void ShowGameplay()
        {
            if (_gameplayShown) return;
            _gameplayShown = true;
            if (_root != null) _root.SetActive(false);
            if (_player != null)
            {
                _player.position = _playerStart;
                Vector3 current = _player.transform.position;
                _player.transform.position = new Vector3(_playerStart.x, _playerStart.y, current.z);
                Physics2D.SyncTransforms();
            }
            if (_camera != null)
            {
                _camera.transform.position = _cameraStart;
                _camera.orthographicSize = _sizeStart;
            }
            for (int i = 0; i < _playerRenderers.Length; i++)
                if (_playerRenderers[i] != null)
                    _playerRenderers[i].forceRenderingOff = _playerRenderingWasOff[i];
            if (_hud != null) _hud.enabled = _hudWasEnabled;
        }

        public void Dispose()
        {
            ShowGameplay();
            if (_root != null) Object.Destroy(_root);
            _screen.Dispose();
        }
    }
}
