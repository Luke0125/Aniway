using UnityEngine;

namespace AniWay
{
    /// <summary>작별 장면에 선 동물 하나. 발이 딛는 자리(Ground)를 옮기면 몸과 그림자와 왕관이 같이 움직인다.
    /// 서 있기와 걷기는 게임의 애니메이션을 그대로 쓰고, 인사하거나 눕거나 삼키는 동안에만 그 동작의 그림으로 바꿔 끼운다.
    /// 장면이 매 프레임 자세를 정한 뒤 Apply를 부른다(애니메이션이 몸 그림을 바꾼 다음).</summary>
    internal sealed class FarewellActor
    {
        private const float Pixel = 1f / 48f;      // 그림 48픽셀 = 1m
        private static readonly int Moving = Animator.StringToHash("Moving");

        private readonly Transform _ground;
        private readonly SpriteRenderer _body;
        private readonly Vector3 _bodyPosition;
        private readonly Color _color;
        private readonly Animator _animator;
        private readonly SpriteFlash _flash;
        private readonly GroundShadow _shadow;
        private readonly CrownView _crown;
        private Sprite _pose;

        internal PlayerAnimalData Data { get; }
        internal FarewellSceneData.AnimalArt Art { get; }
        internal CrownView.Kind Crown { get; set; }
        internal float CrownAlpha { get; set; } = 1f;
        internal float Alpha { get; set; } = 1f;
        internal float ShadowAlpha { get; set; } = 1f;
        /// <summary>바닥에서 뛰어오른 높이(m). 그림자는 바닥에 남는다.</summary>
        internal float Lift { get; set; }

        internal FarewellActor(PlayerPartyController party, PlayerAnimalData data, FarewellSceneData scene,
            Transform stage, Vector2 ground, bool facesLeft, Material flash)
        {
            Data = data;
            Art = scene.Of(data);
            _ground = new GameObject(data.AnimalId + " ground").transform;
            _ground.SetParent(stage, false);
            _ground.position = ground;
            _body = party.CreateFarewellBody(data, _ground, ground);
            _bodyPosition = _body.transform.localPosition;
            _color = _body.color;
            _animator = _body.GetComponent<Animator>();
            _flash = SpriteFlash.On(_body, flash);
            _shadow = GroundShadow.Follow(_body, _ground);
            var anchor = new GameObject("CrownAnchor").transform;
            anchor.SetParent(_body.transform, false);
            _crown = new CrownView(anchor, _body);
            FacesLeft = facesLeft;
        }

        internal Vector2 Ground
        {
            get => _ground.position;
            set => _ground.position = new Vector3(value.x, value.y, _ground.position.z);
        }

        internal bool FacesLeft
        {
            get => _body.flipX;
            set => _body.flipX = value;
        }

        internal Vector2 Mouth => At(Art.Mouth.x, Art.Mouth.y);

        /// <summary>오른쪽을 볼 때 두 발 사이에서 (x, y)픽셀 떨어진 자리. 왼쪽을 보면 뒤집힌다.</summary>
        internal Vector2 At(float x, float y) => Ground + new Vector2(FacesLeft ? -x : x, y) * Pixel;

        /// <summary>이번 프레임에 보일 동작의 그림. 부르지 않은 프레임에는 애니메이션의 그림이 보인다.</summary>
        internal void Pose(Sprite[] frames, int index) => _pose = FarewellSceneData.Frame(frames, index);

        /// <summary>제 인사 한 번에 걸리는 시간(초).</summary>
        internal float GreetingSeconds
        {
            get
            {
                float seconds = 0f;
                foreach (FarewellSceneData.Step step in Art.Greeting) seconds += step.Seconds;
                return seconds;
            }
        }

        /// <summary>startAt에 시작한 인사의 그림을 차례로 보인다. 끝나면 until까지 마지막 그림으로 있는다.
        /// 지난 프레임(before)과 지금(now) 사이에 발을 굴렀으면 그 자리(두 발 사이에서 잰 픽셀)를, 아니면 0을 돌려준다.</summary>
        internal float Greet(float startAt, float before, float now, float until)
        {
            FarewellSceneData.Step[] steps = Art.Greeting;
            if (now < startAt || now >= until) return 0f;
            float at = startAt;
            for (int i = 0; i < steps.Length; i++)
            {
                if (now < at + steps[i].Seconds || i == steps.Length - 1)
                {
                    Pose(Art.Greet, steps[i].Frame);
                    return before < at ? steps[i].Thump : 0f;
                }
                at += steps[i].Seconds;
            }
            return 0f;
        }

        /// <summary>제자리에 선다(0) 또는 그 빠르기(m/s)로 걷는 그림을 보인다. 발놀림은 게임에서의 이동속도에 맞춘다.</summary>
        internal void Walk(float speed)
        {
            if (_animator == null) return;
            _animator.SetBool(Moving, speed > 0f);
            _animator.speed = speed > 0f && Data.MoveSpeed > 0f ? speed / Data.MoveSpeed : 1f;
        }

        internal void Tint(Color color)
        {
            if (_flash != null) _flash.SetTint(color);
        }

        /// <summary>정한 자세를 화면에 옮긴다. order는 그리는 순서(왕관과 번쩍임이 바로 위를 쓴다).</summary>
        internal void Apply(int order)
        {
            if (_pose != null) _body.sprite = _pose;
            _pose = null;
            _body.sortingOrder = order;
            _body.transform.localPosition = _bodyPosition + Vector3.up * Lift;
            Color color = _color;
            color.a *= Alpha;
            _body.color = color;
            if (_shadow != null) _shadow.Fade = ShadowAlpha;
            _crown.Show(Crown, Data.AnimalId, CrownAlpha * Alpha);
        }
    }
}
