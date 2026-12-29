using UnityEngine;

namespace AniWay
{
    /// <summary>웨이브의 잡몹이 오염 웅덩이에서 솟아나오는 장면(약 0.35초). RoomWaves가 적을 내보낸 직후에 붙인다.
    /// 규칙은 그대로다: 적은 이미 나와 있어서 맞을 수 있고, 나온 뒤 0.5초(EnemyData.SpawnGrace) 동안은 공격하지 않는다. 이 장면은 그보다 먼저 끝난다.
    /// 몸 그림만 바꿔 끼운다. 자리와 크기는 건드리지 않으므로 맞음 찌그러짐·밀림, 엘리트의 크기와 부딪치지 않는다.
    /// 애니메이터가 이번 프레임의 그림을 쓴 뒤이면서, 그 그림을 베끼는 부품(엘리트 테두리·번쩍임 1000, 그림자 1100)보다 먼저 바꾼다.</summary>
    [DefaultExecutionOrder(900)]
    internal sealed class EnemyRise : MonoBehaviour
    {
        const int InFront = 2;   // 몸(+0)과 번쩍임 덮개(+1)보다 앞

        EnemyHealth _health;
        SpriteRenderer _body, _splash;
        Sprite[] _frames, _drops;
        float _fps, _startedAt;
        Vector3 _spot;

        /// <summary>enemy가 지금 자리에서 솟아나오게 한다. 엘리트 표시를 붙인 뒤에 부른다. 그림이 없는 적은 바로 보인다.</summary>
        internal static void Play(EnemyBrain enemy)
        {
            EnemySpawnData data = EnemySpawnData.Load();
            EnemySpawnData.Art art = data != null ? data.ArtOf(enemy.Data) : null;
            SpriteRenderer body = enemy.BodySprite;
            if (art == null || body == null) return;

            bool elite = enemy.TryGetComponent(out EliteEnemy _);
            var rise = enemy.gameObject.AddComponent<EnemyRise>();
            rise._health = enemy.GetComponent<EnemyHealth>();
            rise._body = body;
            rise._frames = elite ? art.EliteRise : art.Rise;
            rise._drops = elite ? data.EliteSplash : data.Splash;
            rise._fps = data.Fps;
            rise._startedAt = Time.time;
            rise._spot = enemy.transform.position;
            rise._splash = rise.MakeSplash();
            rise.LateUpdate();
        }

        // 적의 자식으로 둔다 → 사막에서 몸이 통째로 앞으로 정렬될 때도 몸 바로 앞에 그려진다
        SpriteRenderer MakeSplash()
        {
            var view = new GameObject("Rise Splash").AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform, false);
            view.sharedMaterial = _body.sharedMaterial;
            view.sortingLayerID = _body.sortingLayerID;
            view.sortingOrder = _body.sortingOrder + InFront;
            return view;
        }

        void LateUpdate()
        {
            int frame = (int)((Time.time - _startedAt) * _fps);
            // 솟는 도중에 쓰러지거나 정화되면 몸 그림은 마지막 장면(EnemyEnding)에 넘긴다
            if (frame < _frames.Length && _health.IsAlive) _body.sprite = _frames[frame];
            if (frame < _drops.Length)
            {
                _splash.sprite = _drops[frame];
                _splash.transform.position = _spot;   // 적이 걸어 나가도 튄 자리에 남는다
            }
            else _splash.enabled = false;

            if (frame < _frames.Length || frame < _drops.Length) return;
            Destroy(_splash.gameObject);
            Destroy(this);
        }
    }
}
