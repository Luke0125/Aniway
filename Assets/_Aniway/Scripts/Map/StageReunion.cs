using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace AniWay
{
    /// <summary>무한 모드: 지난 바퀴에 떠났던 동물이 다음 바퀴의 첫 방에서 기다리고 있다가 합류하는 모습(4초 남짓).
    /// 제 인사를 하고 제 속성의 빛이 되어 플레이어에게 간다. 조작을 막지 않고, 플레이어가 다른 방으로 가면 바로 끝난다.
    /// 동물은 판을 이을 때 이미 돌아와 있고(RunSnapshot.ForNextRound) 여기서는 보여 주기만 한다. 게임 시간으로 재서 일시정지하면 같이 멈춘다.
    /// 그림은 작별 장면의 것(FarewellSceneData)을 그대로 쓴다.</summary>
    internal sealed class StageReunion : IDisposable
    {
        // 플레이어가 시작하는 자리에서 잰 두 자리(m). 첫 방의 이 둘레에는 장애물이 없다
        private static readonly Vector2[] Spots = { new Vector2(1.9f, 0.9f), new Vector2(1.7f, -1.1f) };
        private static readonly Vector2 Chest = new Vector2(0f, 0.6f);
        private const float FirstGreeting = 0.7f, Stagger = 0.35f;   // 둘째는 조금 늦게 인사한다
        private const float Turning = 0.4f;        // 몸이 빛으로 바뀌는 시간
        private const float Flight = 0.6f;
        private const float LongestFrame = 0.1f;   // 불러오느라 길어진 첫 프레임이 인사를 건너뛰지 않게

        private sealed class Guest
        {
            internal FarewellActor Actor;
            internal FarewellSceneData.ElementArt Art;
            internal (Color32 Shadow, Color32 Body, Color32 Highlight) Palette;
            internal SpriteRenderer Light, Ring;
            internal float GreetAt, NextTrail;
            internal bool Joined;
        }

        private readonly GameObject _root = new GameObject("Stage Reunion");
        private readonly List<Guest> _guests = new List<Guest>(2);
        private readonly int _order;               // 플레이어의 몸을 그리는 순서
        private readonly Action _joined;
        private readonly Random _random = new Random(107);
        private float _now, _before = -1f;

        /// <param name="slots">돌아온 동물의 칸</param>
        /// <param name="joined">빛이 플레이어에게 닿을 때마다 부른다(소리)</param>
        internal StageReunion(IReadOnlyList<int> slots, PlayerPartyController party, IReadOnlyList<PlayerFarewellRecord> gifts,
            Vector2 start, Action joined)
        {
            _order = party.BodyRenderer.sortingOrder;
            _joined = joined;
            FarewellSceneData data = FarewellSceneData.Load();
            HitFxData hitFx = HitFxData.Load();
            for (int i = 0; i < slots.Count && i < Spots.Length; i++)
            {
                PlayerAnimalData animal = party.GetState(slots[i]).Data;
                _guests.Add(new Guest
                {
                    Actor = new FarewellActor(party, animal, data, _root.transform, start + Spots[i], true,
                        hitFx != null ? hitFx.FlashMaterial : null) { Crown = CrownView.After(gifts, gifts.Count, slots[i]) },
                    Art = data.Of(animal.Element),
                    Palette = AnimalFxData.InheritedSkillPalette(animal.Element),
                    Light = View("Light", _order + 20),
                    Ring = View("Arrival ring", _order - 5),
                    GreetAt = FirstGreeting + i * Stagger,
                });
            }
            Tick(start);
        }

        /// <summary>한 프레임 나아간다. player는 플레이어의 발밑. 모두 합류했으면 false.</summary>
        internal bool Tick(Vector2 player)
        {
            if (!SceneFader.IsBusy) _now += Mathf.Min(Time.deltaTime, LongestFrame);   // 화면이 밝아진 뒤부터 잰다
            bool going = false;
            foreach (Guest guest in _guests) going |= Draw(guest, player);
            _before = _now;
            return going;
        }

        private bool Draw(Guest guest, Vector2 player)
        {
            FarewellActor actor = guest.Actor;
            float leaveAt = guest.GreetAt + actor.GreetingSeconds;
            float since = _now - leaveAt;           // 인사를 마치고 빛이 되기 시작한 뒤로 흐른 시간
            actor.Walk(0f);
            actor.Greet(guest.GreetAt, _before, _now, leaveAt + Turning);
            Color glow = Color.white;
            glow.a = TitleCard.Ease(since / Turning * 1.6f) * GameSettings.FlashStrength;
            actor.Tint(glow);
            actor.Alpha = 1f - TitleCard.Ease((since / Turning - 0.4f) / 0.6f);
            actor.ShadowAlpha = actor.Alpha;
            actor.Apply(_order + (actor.Ground.y < player.y ? 3 : -3));   // 한 마리가 몸과 왕관의 두 칸을 쓴다

            float flown = (since - Turning * 0.5f) / Flight;
            bool flying = flown > 0f && flown < 1f;
            FarewellSceneData.Show(guest.Light, guest.Art.Light, flying ? (int)(_now * 12f) : -1, true);
            if (flying)
            {
                Vector2 at = Vector2.Lerp(actor.Ground, player, flown * flown) + Chest + Vector2.up * (0.5f * Mathf.Sin(flown * Mathf.PI));
                guest.Light.transform.position = at;
                if (_now >= guest.NextTrail)
                {
                    guest.NextTrail = _now + 0.025f;
                    PixelBits.Emit(at, new Vector2(Between(-0.3f, 0.3f), Between(-0.2f, 0.4f)), 0.5f, Between(0.25f, 0.5f), _random.Next(1, 3),
                        _random.Next(3) == 0 ? guest.Palette.Highlight : guest.Palette.Body);
                }
            }

            float arrived = since - Turning * 0.5f - Flight;
            FarewellSceneData.Show(guest.Ring, guest.Art.Arrive, arrived < 0f ? -1 : (int)(arrived / 0.07f));
            guest.Ring.transform.position = player;
            if (arrived >= 0f && !guest.Joined)
            {
                guest.Joined = true;
                _joined?.Invoke();
            }
            return arrived < guest.Art.Arrive.Length * 0.07f;
        }

        private float Between(float low, float high) => Mathf.Lerp(low, high, (float)_random.NextDouble());

        private SpriteRenderer View(string name, int order)
        {
            var view = new GameObject(name).AddComponent<SpriteRenderer>();
            view.transform.SetParent(_root.transform, false);
            view.sortingOrder = order;
            return view;
        }

        public void Dispose()
        {
            if (_root != null) Object.Destroy(_root);
        }
    }
}
