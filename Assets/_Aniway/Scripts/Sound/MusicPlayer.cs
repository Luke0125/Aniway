using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>배경 음악: 게임이 시작되면 스스로 하나 생긴다(DontDestroyOnLoad). 매 프레임 '지금 틀 곡'을 고르고, 바뀌면 두 목소리로 엇갈려(크로스페이드) 바꾼다.
    /// 곡 고르기: 타이틀 씬 → 타이틀 / 스테이지 → 실험실·늪·사막(1·2·3스테이지) / 보스 방에서 싸우는 동안 → 보스 /
    /// 마지막(3스테이지) 보스를 끝낸 뒤 → 엔딩 / 게임 오버 → 줄어들어 멈춤. 믹서의 배경 음악 그룹으로 나가 설정 창 음량을 따른다.
    /// 스테이지와 보스의 곡은 파일이 둘이다: 늘 나오는 소리와 싸울 때만 얹는 소리(북). 둘을 같은 순간에 시작해 함께 돌리고, 얹는 소리는 크기만 바꾼다
    /// → 곡이 끊기지 않은 채 싸움이 시작되면 북이 붙고 끝나면 빠진다.</summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        const string ObjectName = "MusicPlayer (배경 음악 · 자동 생성)";
        const string TitleScene = "Title";
        const int LastStage = 3;
        const float DuckInSeconds = 0.08f, DuckOutSeconds = 0.9f;   // 끝까지 줄이는 데 / 되돌리는 데 걸리는 시간
        const double StartDelay = 0.15;        // 두 소리를 같은 순간에 시작하려고 조금 뒤로 예약하는 시간(초)
        const float LoadTimeout = 5f;          // 두 파일이 다 읽히기를 기다리는 가장 긴 시간(초)
        const float Inaudible = 0.001f;        // 크기를 0으로 두면 유니티가 그 소리를 쉬게 할 수 있다 → 들리지 않을 만큼만 남긴다
        const float LengthTolerance = 0.01f;   // 두 파일의 길이가 이보다(초) 다르면 반복할수록 박자가 어긋나므로 얹지 않는다

        /// <summary>곡 하나를 트는 자리: 늘 나오는 소리와 싸울 때만 얹는 소리(없는 곡이면 비어 있다).</summary>
        sealed class Deck
        {
            public AudioSource Base, Fight;
            public float Level;        // 곡의 크기(엇갈려 바꾸기만 반영). 줄이기(duck)는 따로 곱한다
            public float FightLevel;   // 얹은 정도(0 = 안 들림, 1 = 다 얹음)

            public void Apply(float duck)
            {
                Base.volume = Level * duck;
                Fight.volume = Mathf.Max(Inaudible, Level * FightLevel * duck);
            }

            public void Stop()
            {
                Base.Stop();
                Fight.Stop();
            }
        }

        static MusicPlayer _instance;

        SoundData _data;
        Deck _current, _previous;          // 지금 커지는 곡 / 줄어드는 곡
        float _fade = 1f, _fadeSeconds = 1f, _previousStart;
        float _duck = 1f, _duckTo = 1f, _duckUntil;     // 큰 소리가 나는 동안 곱하는 값. 설정 창의 음량(믹서)과는 따로다
        AudioClip _playing;
        bool _started;
        bool _waiting;                     // 두 파일이 다 읽히기를 기다리는 중
        float _giveUpAt;
        bool _deviceChanged;

        StageLabFlow _flow;
        PlayerPartyController _party;
        BossRoom _room;            // 지금 방의 보스 방(없으면 null)
        bool _bossStarted, _bossDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null) return;
            SoundData data = SoundData.Load();
            if (data == null) return;   // 경고는 SfxPlayer가 한 번 낸다
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<MusicPlayer>();
            _instance._data = data;
            _instance._current = _instance.NewDeck(go);
            _instance._previous = _instance.NewDeck(go);
            _instance.FindScene();
        }

        Deck NewDeck(GameObject go) => new Deck { Base = Voice(go), Fight = Voice(go) };

        AudioSource Voice(GameObject go)
        {
            AudioSource voice = go.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = true;
            voice.volume = 0f;
            voice.priority = 0;   // 소리가 몰려도 음악은 끊지 않는다(0이 가장 중요)
            voice.outputAudioMixerGroup = _data.BgmGroup;
            return voice;
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            AudioSettings.OnAudioConfigurationChanged += OnDeviceChanged;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            AudioSettings.OnAudioConfigurationChanged -= OnDeviceChanged;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindScene();

        // 헤드폰을 꽂거나 뽑아 소리 장치가 바뀌면 나던 소리가 멈출 수 있다 → 다음 프레임에 확인해서 다시 튼다
        void OnDeviceChanged(bool deviceWasChanged) => _deviceChanged = true;

        void FindScene()
        {
            _flow = FindAnyObjectByType<StageLabFlow>();
            _party = FindAnyObjectByType<PlayerPartyController>();
            WatchRoom(null);
        }

        void Update()
        {
            AudioClip want = ChooseTrack();
            if (!_started || want != _playing)
            {
                bool gameOver = _party != null && _party.IsGameOver;
                StartFade(want, gameOver ? _data.GameOverFadeSeconds : _data.CrossfadeSeconds);
            }
            if (_deviceChanged)
            {
                _deviceChanged = false;
                if (_playing != null && !_waiting && !_current.Base.isPlaying) Begin();
            }
            if (_waiting) StartTogether();
            AdvanceFade(Time.unscaledDeltaTime);   // 일시정지(시간 0) 중에도 바뀐다
            AdvanceFight(Time.unscaledDeltaTime);
            AdvanceDuck(Time.unscaledDeltaTime);
            _current.Apply(_duck);
            _previous.Apply(_duck);
        }

        /// <summary>큰 소리(보스 등장·약해짐·쓰러짐 등)가 잘 들리게 seconds초 동안 음악을 줄인다. depth 0.6 = 40%만 남긴다.</summary>
        internal static void Duck(float depth, float seconds)
        {
            if (_instance == null) return;
            float now = Time.unscaledTime;
            float to = 1f - Mathf.Clamp01(depth);
            _instance._duckTo = now < _instance._duckUntil ? Mathf.Min(_instance._duckTo, to) : to;
            _instance._duckUntil = Mathf.Max(_instance._duckUntil, now + seconds);
        }

        // 줄일 때는 빠르게, 돌아올 때는 천천히
        void AdvanceDuck(float dt)
        {
            bool on = Time.unscaledTime < _duckUntil;
            _duck = Mathf.MoveTowards(_duck, on ? _duckTo : 1f, dt / (on ? DuckInSeconds : DuckOutSeconds));
        }

        AudioClip ChooseTrack()
        {
            if (CutscenePlayer.IsPlaying) return null;   // 컷씬 중엔 배경 음악을 멈춘다(끝나면 다시 고른다)
            if (_flow == null) return SceneManager.GetActiveScene().name == TitleScene ? _data.MusicTitle : null;
            if (_party != null && _party.IsGameOver) return null;
            StageLabRoom room = _flow.CurrentRoom;
            WatchRoom(room != null ? room.Boss : null);
            if (_room != null)
            {
                bool done = _bossDone || (_bossStarted && _room.Boss == null);   // 개발자 건너뛰기는 알림 없이 보스를 지운다
                if (_bossStarted && !done) return _data.MusicBoss;
                if (done && _flow.StageNumber >= LastStage && !RunSetup.IsEndless) return _data.MusicEnding;   // 무한 모드에는 결말이 없다
            }
            switch (_flow.StageNumber)
            {
                case 1: return _data.MusicLab;
                case 2: return _data.MusicSwamp;
                default: return _data.MusicDesert;
            }
        }

        // 방이 바뀌면 그 방의 보스 시작·끝 알림을 듣는다(보스 방이 아니면 null)
        void WatchRoom(BossRoom room)
        {
            if (room == _room) return;
            if (_room != null)
            {
                _room.OnBossStarted.RemoveListener(OnBossStarted);
                _room.OnBossKilled.RemoveListener(OnBossDone);
                _room.OnBossPurified.RemoveListener(OnBossDone);
            }
            _room = room;
            _bossStarted = room != null && room.Boss != null;
            _bossDone = false;
            if (room == null) return;
            room.OnBossStarted.AddListener(OnBossStarted);
            room.OnBossKilled.AddListener(OnBossDone);
            room.OnBossPurified.AddListener(OnBossDone);
        }

        void OnBossStarted() => _bossStarted = true;
        void OnBossDone() => _bossDone = true;

        /// <summary>북을 얹을 때인가: 전투 방은 첫 웨이브부터 방을 비울 때까지, 보스 곡은 보스가 격앙한 동안.</summary>
        bool IsFighting()
        {
            if (_flow == null || _playing == null) return false;
            if (_playing == _data.MusicBoss)
            {
                BossBrain boss = _room != null ? _room.Boss : null;
                return boss != null && boss.IsEnraged && !boss.IsPermanentlyStunned;
            }
            StageLabRoom room = _flow.CurrentRoom;
            RoomWaves waves = room != null ? room.Waves : null;
            return waves != null && waves.StartedWaves > 0 && !waves.IsCleared;
        }

        AudioClip FightLayerOf(AudioClip music)
        {
            AudioClip layer = music == null ? null
                : music == _data.MusicLab ? _data.FightLab
                : music == _data.MusicSwamp ? _data.FightSwamp
                : music == _data.MusicDesert ? _data.FightDesert
                : music == _data.MusicBoss ? _data.FightBoss : null;
            if (layer == null || Mathf.Abs(layer.length - music.length) <= LengthTolerance) return layer;
            Debug.LogWarning($"MusicPlayer: {layer.name}의 길이({layer.length:0.###}초)가 {music.name}({music.length:0.###}초)과 달라 얹지 않는다", layer);
            return null;
        }

        // 지금 곡을 '줄어드는 쪽'으로 넘기고, 다른 자리에서 새 곡을 0에서 키운다(next가 null이면 줄어들기만)
        void StartFade(AudioClip next, float seconds)
        {
            _started = true;
            _playing = next;
            (_current, _previous) = (_previous, _current);
            _previousStart = _previous.Level;
            _current.Stop();
            _current.Base.clip = next;
            _current.Fight.clip = FightLayerOf(next);
            _current.Level = 0f;
            _current.FightLevel = IsFighting() ? 1f : 0f;
            Begin();
            _fadeSeconds = Mathf.Max(0.01f, seconds);
            _fade = 0f;
        }

        // 지금 곡을 처음부터 튼다. 얹는 소리가 있으면 두 파일이 다 읽힌 뒤에 함께 시작한다
        void Begin()
        {
            _waiting = false;
            if (_playing == null) return;
            if (_current.Fight.clip == null)
            {
                _current.Base.Play();
                return;
            }
            Load(_current.Base.clip);
            Load(_current.Fight.clip);
            _waiting = true;
            _giveUpAt = Time.unscaledTime + LoadTimeout;
            StartTogether();
        }

        // 같은 순간으로 예약한다 → 박자가 어긋나지 않는다
        void StartTogether()
        {
            bool ready = IsRead(_current.Base.clip) && IsRead(_current.Fight.clip);
            if (!ready && Time.unscaledTime < _giveUpAt) return;
            _waiting = false;
            double at = AudioSettings.dspTime + StartDelay;
            _current.Base.PlayScheduled(at);
            _current.Fight.PlayScheduled(at);
        }

        static void Load(AudioClip clip)
        {
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }

        static bool IsRead(AudioClip clip) => clip.loadState == AudioDataLoadState.Loaded || clip.loadState == AudioDataLoadState.Failed;

        void AdvanceFight(float dt)
        {
            bool on = IsFighting();
            if (on && _current.FightLevel <= 0f) Align();
            float seconds = on ? _data.FightInSeconds : _data.FightOutSeconds;
            _current.FightLevel = Mathf.MoveTowards(_current.FightLevel, on ? 1f : 0f, dt / Mathf.Max(0.01f, seconds));
        }

        // 함께 시작했으니 보통은 이미 맞다. 어떤 까닭으로든 어긋났으면 얹기 직전, 아직 들리지 않을 때 맞춘다
        void Align()
        {
            AudioSource main = _current.Base, fight = _current.Fight;
            if (_waiting || fight.clip == null || !main.isPlaying) return;
            if (!fight.isPlaying) fight.Play();
            int before = main.timeSamples, at = fight.timeSamples, after = main.timeSamples;
            if (at != before && at != after) fight.timeSamples = main.timeSamples;
        }

        void AdvanceFade(float dt)
        {
            if (_fade >= 1f)
            {
                if (_playing != null) _current.Level = _data.MusicVolume;   // 플레이 중에 Inspector에서 음량을 바꿔도 바로 들리게
                return;
            }
            _fade = Mathf.Min(1f, _fade + dt / _fadeSeconds);
            _current.Level = _playing != null ? _data.MusicVolume * _fade : 0f;
            _previous.Level = _previousStart * (1f - _fade);
            if (_fade >= 1f) _previous.Stop();
        }
    }
}
