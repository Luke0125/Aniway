using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>효과음을 내는 곳: 게임이 시작되면 스스로 하나 생기고(DontDestroyOnLoad) 소리 목소리(AudioSource) 몇 개를 돌려 쓴다.
    /// 모든 목소리는 믹서의 효과음 그룹으로 나가서 설정 창의 효과음 음량을 따른다.
    /// 같은 칸은 MinGap(기본 0.03초) 안에 한 번만 낸다 → 산탄 3발·여러 적이 한 프레임에 맞아도 소리가 겹쳐 커지지 않는다.
    /// 자리가 있는 소리(PlayAt)는 화면에서 왼쪽이면 왼쪽으로 치우쳐 들리고, 화면 밖이면 작게 들린다.</summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        const string ObjectName = "SfxPlayer (효과음 · 자동 생성)";
        const int Voices = 20;                // 동시에 낼 수 있는 소리 수. 다 쓰면 덜 중요한 소리 중 가장 오래된 것을 끊고 낸다
        const float EdgePan = 0.45f;          // 화면 왼쪽·오른쪽 끝에서 치우치는 정도(1이면 한쪽에서만 들린다)
        const float OffscreenVolume = 0.35f;  // 화면 끝에서 화면 반쪽만큼 더 나간 곳의 소리 크기

        static SfxPlayer _instance;

        readonly Dictionary<SoundSlot, float> _lastPlayed = new Dictionary<SoundSlot, float>();
        SoundData _data;
        AudioSource[] _voices;
        int[] _priorities;                    // 목소리마다 지금 내는 소리의 중요한 정도
        float[] _startedAt, _endsAt;          // 목소리마다 낸 때·끝나는 때(멈춤과 무관한 시간)

        /// <summary>소리 데이터. 효과음이 꺼져 있으면 null.</summary>
        internal static SoundData Data => _instance != null ? _instance._data : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            SoundData data = SoundData.Load();
            if (data == null)
            {
                Debug.LogWarning("SfxPlayer: Resources 폴더에 SoundData가 없어 효과음을 끈다. 메뉴 AniWay → 소리 데이터 만들기를 누른다");
                return;
            }
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SfxPlayer>();
            _instance.Prepare(data);
        }

        void Prepare(SoundData data)
        {
            _data = data;
            _voices = new AudioSource[Voices];
            _priorities = new int[Voices];
            _startedAt = new float[Voices];
            _endsAt = new float[Voices];
            for (int i = 0; i < Voices; i++)
            {
                AudioSource voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.outputAudioMixerGroup = data.SfxGroup;
                _voices[i] = voice;
            }
        }

        /// <summary>칸 하나를 화면 가운데 소리로 낸다. 파일이 비어 있으면 조용하다. 일시정지(시간 0) 중에도 난다(작별 창 등).</summary>
        public static void Play(SoundSlot slot, float volume = 1f, float delay = 0f)
        {
            if (_instance == null || slot == null || slot.IsEmpty) return;
            _instance.PlayNow(slot, volume, 0f, delay);
        }

        /// <summary>칸 하나를 월드의 그 자리에서 난 소리로 낸다(왼쪽·오른쪽, 화면 밖이면 작게).</summary>
        public static void PlayAt(SoundSlot slot, Vector2 at, float volume = 1f)
        {
            if (_instance == null || slot == null || slot.IsEmpty) return;
            Place(at, out float pan, out float loudness);
            _instance.PlayNow(slot, volume * loudness, pan, 0f);
        }

        static void Place(Vector2 at, out float pan, out float loudness)
        {
            pan = 0f;
            loudness = 1f;
            Camera camera = Camera.main;
            if (camera == null || !camera.orthographic) return;
            Vector2 from = at - (Vector2)camera.transform.position;
            float x = from.x / (camera.orthographicSize * camera.aspect), y = from.y / camera.orthographicSize;   // 화면 끝이 ±1
            pan = Mathf.Clamp(x, -1f, 1f) * EdgePan;
            loudness = Mathf.Lerp(1f, OffscreenVolume, Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - 1f);
        }

        void PlayNow(SoundSlot slot, float volume, float pan, float delay)
        {
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(slot, out float last) && now - last < slot.MinGap) return;
            int index = FindVoice(slot.Priority, now);
            if (index < 0) return;
            _lastPlayed[slot] = now;

            AudioClip clip = slot.Next();
            AudioSource voice = _voices[index];
            voice.Stop();
            voice.clip = clip;
            voice.volume = slot.Volume * volume;
            voice.panStereo = pan;
            voice.pitch = 1f + Random.Range(-slot.PitchJitter, slot.PitchJitter);
            if (delay > 0f) voice.PlayDelayed(delay);
            else voice.Play();

            _priorities[index] = slot.Priority;
            _startedAt[index] = now;
            _endsAt[index] = now + delay + clip.length / voice.pitch;
            if (slot.DuckMusic > 0f) MusicPlayer.Duck(slot.DuckMusic, delay + clip.length * 0.7f);
        }

        // 쉬는 목소리 → 없으면 덜 중요한 소리 중 가장 오래된 것. 모두 더 중요한 소리면 이번 소리를 내지 않는다(-1)
        int FindVoice(int priority, float now)
        {
            int found = -1;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (now >= _endsAt[i]) return i;
                if (_priorities[i] > priority) continue;
                if (found < 0 || _priorities[i] < _priorities[found] ||
                    (_priorities[i] == _priorities[found] && _startedAt[i] < _startedAt[found])) found = i;
            }
            return found;
        }
    }
}
