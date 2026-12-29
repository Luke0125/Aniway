using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>적과 보스의 마지막 장면. 정화와 처치가 한눈에 다르게 보이게 한다.
    /// 정화 = 빛이 발에서 머리로 올라가며 결정이 부서지고 원래 색의 동물로 돌아와, 제자리에서 웃다가 밝은 빛으로 흩어진다(약 1.2초).
    /// 처치 = 쓰러지는 그림을 끝까지 보인 뒤, 오염된 몸이 보랏빛 재로 부서진다(약 0.8초).
    /// 보스는 정화하는 동안 이미 오염이 걷혔으므로(BossFeedback) 웃는 장면부터 시작하고, 몸이 커서 알갱이도 더 많다.
    /// 규칙은 바꾸지 않는다: 충돌·음식·집계는 이미 끝난 뒤이고(EnemyHealth.Leave), 여기서는 몸 그림만 바꿔 끼우다가 오브젝트를 지운다.
    /// 그림과 빠르기는 EnemyEndingData에 있다.</summary>
    internal sealed class EnemyEnding : MonoBehaviour
    {
        // 정화 = 밝은 옥빛, 결정 조각 = 보라, 처치의 재 = 어두운 보라와 불티
        static readonly Color32[] Light = { new Color32(222, 255, 244, 255), new Color32(170, 255, 228, 255), new Color32(255, 244, 190, 255) };
        static readonly Color32[] Crystal = { new Color32(243, 196, 255, 255), new Color32(176, 75, 240, 255), new Color32(90, 31, 156, 255) };
        static readonly Color32[] Ash = { new Color32(176, 75, 240, 255), new Color32(107, 70, 128, 255), new Color32(74, 47, 94, 255) };

        SpriteRenderer _body;
        EnemyEndingData _data;
        EnemyEndingData.Art _art;
        EliteLook _elite;
        bool _boss;

        /// <summary>마지막 장면을 시작한다. 이 적의 그림이 없으면 false(부른 쪽이 예전 방식으로 흐리게 지운다).</summary>
        internal static bool Play(EnemyBrain enemy, bool purified)
        {
            EnemyEnding ending = Prepare(enemy.gameObject, enemy.BodySprite, enemy.Data);
            if (ending == null) return false;
            ending._elite = enemy.GetComponent<EliteLook>();
            // 처치된 몸은 쓰러지는 그림을 다 보여 준 뒤 재가 된다. 정화된 동물은 쓰러지지 않는다
            ending.Begin(purified, purified ? 0f : enemy.PlayDown());
            return true;
        }

        internal static bool Play(BossBrain boss, bool purified)
        {
            EnemyEnding ending = Prepare(boss.gameObject, boss.BodySprite, boss.Data);
            if (ending == null) return false;
            ending._boss = true;
            ending.Begin(purified, purified ? 0f : boss.PlayDown());
            return true;
        }

        static EnemyEnding Prepare(GameObject owner, SpriteRenderer body, EnemyData enemy)
        {
            if (body == null || body.transform == owner.transform) return null;
            EnemyEndingData data = EnemyEndingData.Load();
            EnemyEndingData.Art art = data != null ? data.ArtOf(enemy) : null;
            if (art == null) return null;

            var ending = owner.AddComponent<EnemyEnding>();
            ending._body = body;
            ending._data = data;
            ending._art = art;
            return ending;
        }

        void Begin(bool purified, float fall) => StartCoroutine(purified ? Purified() : Defeated(fall));

        // 보스는 몸이 가로세로 두 배라 알갱이를 두 배로 뿌린다
        int Amount(int bits) => _boss ? bits * 2 : bits;

        IEnumerator Purified()
        {
            bool elite = _elite != null;
            if (elite) _elite.enabled = false;   // 자홍 테두리와 오염 알갱이가 먼저 걷힌다
            _body.color = Color.white;           // 화상·중독 같은 상태 색도 함께 씻긴다

            Sprite[] reveal = _boss ? System.Array.Empty<Sprite>() : elite ? _art.EliteReveal : _art.Reveal;
            Vector3[] crystals = elite ? _art.EliteCrystals : _art.Crystals;
            Transform holder = elite && _body.transform.parent != transform ? _body.transform.parent : null;
            float bigger = holder != null ? holder.localScale.x : 1f;
            int broken = 0;
            float seconds = reveal.Length / _data.RevealFps;
            for (float age = 0f; age < seconds; age += Time.deltaTime)
            {
                float t = age / seconds;
                _body.sprite = reveal[Mathf.Min((int)(age * _data.RevealFps), reveal.Length - 1)];
                if (holder != null) ShrinkFromFeet(holder, Mathf.Lerp(bigger, 1f, Mathf.SmoothStep(0f, 1f, t)));   // 오염이 걷히며 원래 크기로
                while (broken < crystals.Length && crystals[broken].z <= t) Shatter(crystals[broken++]);
                yield return null;
            }
            if (holder != null) ShrinkFromFeet(holder, 1f);

            yield return Show(_art.Happy, _data.HappyFps);

            int motes = 0;
            seconds = _art.Dissolve.Length / _data.DissolveFps;
            for (float age = 0f; age < seconds; age += Time.deltaTime)
            {
                float t = age / seconds;
                _body.sprite = _art.Dissolve[Mathf.Min((int)(age * _data.DissolveFps), _art.Dissolve.Length - 1)];
                _body.color = new Color(1f, 1f, 1f, 1f - 0.8f * t * t);   // 발밑 그림자도 이 투명도를 따라 사라진다
                for (; motes < Amount(_data.Motes) * Mathf.Min(1f, t * 1.4f); motes++)
                    PixelBits.Emit(PointOnBody(0.1f + 0.8f * t), new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.6f, 1.1f)),
                        0f, Random.Range(0.35f, 0.6f), motes % 4 == 0 ? 3 : 2, Light[motes % Light.Length]);
                yield return null;
            }
            Destroy(gameObject);
        }

        IEnumerator Defeated(float fall)
        {
            _body.color = Color.white;
            if (fall > 0f) yield return new WaitForSeconds(fall);
            if (_body.TryGetComponent(out Animator animator)) animator.enabled = false;
            bool elite = _elite != null;
            if (elite) _elite.enabled = false;

            Sprite[] frames = elite ? _art.EliteAsh : _art.Ash;
            int embers = 0;
            float seconds = frames.Length / _data.AshFps;
            for (float age = 0f; age < seconds; age += Time.deltaTime)
            {
                float t = age / seconds;
                _body.sprite = frames[Mathf.Min((int)(age * _data.AshFps), frames.Length - 1)];
                _body.color = new Color(1f, 1f, 1f, 1f - 0.8f * t * t);
                for (; embers < Amount(_data.Embers) * Mathf.Min(1f, t * 1.3f); embers++)
                    PixelBits.Emit(PointOnBody(Random.Range(0.04f, 0.4f)), new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0.35f, 1f)),
                        -0.4f, Random.Range(0.4f, 0.7f), embers % 3 == 0 ? 2 : 1, Ash[embers % Ash.Length]);
                yield return null;
            }
            Destroy(gameObject);
        }

        IEnumerator Show(Sprite[] frames, float fps)
        {
            float seconds = frames.Length / fps;
            for (float age = 0f; age < seconds; age += Time.deltaTime)
            {
                _body.sprite = frames[Mathf.Min((int)(age * fps), frames.Length - 1)];
                yield return null;
            }
        }

        // 결정 하나가 위와 바깥쪽으로 부서져 튄다
        void Shatter(Vector3 crystal)
        {
            Transform art = _body.transform;
            float side = _body.flipX ? -1f : 1f;
            Vector2 at = art.TransformPoint(new Vector3(crystal.x * side, crystal.y, 0f));
            for (int i = 0; i < _data.ShardsPerCrystal; i++)
                PixelBits.Emit(at, new Vector2(Random.Range(-1.6f, 0.9f) * side, Random.Range(0.6f, 2.2f)), 7f,
                    Random.Range(0.35f, 0.6f), i == 0 ? 3 : 2, Crystal[Random.Range(0, Crystal.Length)]);
        }

        // 몸 상자 안의 한 점. height는 발끝 0 ~ 머리끝 1
        Vector2 PointOnBody(float height)
        {
            Bounds body = BodyBounds.Of(_body);
            return new Vector2(body.center.x + Random.Range(-0.42f, 0.42f) * body.size.x, body.min.y + height * body.size.y);
        }

        // 발끝을 바닥에 붙여 둔 채 크기만 바꾼다
        void ShrinkFromFeet(Transform holder, float scale)
        {
            Transform art = _body.transform;
            var foot = new Vector3(0f, _body.sprite.bounds.min.y, 0f);
            Vector3 before = art.TransformPoint(foot);
            holder.localScale = new Vector3(scale, scale, 1f);
            holder.position += before - art.TransformPoint(foot);
        }
    }
}
