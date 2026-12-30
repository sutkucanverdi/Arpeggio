using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Adaptive soundtrack. One 36-second lullaby is split into five synchronized stems:
    /// piano and cello always play, and each recovered voice (Re, Mi, Sol, La) adds its instrument for good.
    /// Every region has a theme of its own on the same clock (72 seconds): first its own melody, then the lullaby
    /// over the region's instruments, sung by the voices found so far. In that first half every voice has a part of its own as well
    /// (Voice_*), so whoever is brought home is heard at once and everywhere. Drums join while raiders are after the cat.
    /// Near the Guardian all of it gives way to the duel track.
    /// </summary>
    public class ArpeggioMusicManager : MonoBehaviour
    {
        public static ArpeggioMusicManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        [Header("Mix Settings")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.30f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.48f;
        private float SfxLevel => sfxVolume * GameSettings.Effects * 1.25f;
        [SerializeField] private float bossProximityStartDist = 38f;
        [SerializeField] private float bossProximityFullDist = 14f;

        private const double BeatSeconds = 0.75, DuelBeatSeconds = 0.5; // the lullaby is 80 beats a minute, the duel 120
        private double _songStartDsp;
        private AudioSource _baseSource;
        private readonly AudioSource[] _layerSources = new AudioSource[4];
        private AudioSource _duelSource;
        private AudioSource _sfxSource;
        private AudioSource _highSource;
        private readonly AudioClip[] _tones = new AudioClip[5];
        private AudioClip _missClip, _successClip, _hushClip;

        private readonly bool[] _unlockedLayers = new bool[4];
        private AudioListener _listener;
        private bool _bossDefeated;
        private bool _victoryPlayed;

        public bool IsMuted { get; private set; }

        // Warm Japanese/Major Pentatonic scale for harmonic movement
        private static readonly float[] MovementScale = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 659.25f };

        // Balance between the stems, relative to musicVolume.
        private const float BaseMix = 2.2f, LayerMix = 2.7f, StemGain = 0.45f /* the stem files are recorded 7 dB louder than the piano, so a new voice can be heard over a whole region */, DuelMix = 1.3f, ToneGain = 1.8f, RegionMix = 1.85f, BattleMix = 1.55f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            AudioListener.volume = 1f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false; _sfxSource.ignoreListenerPause = true; // menus can be heard while a film rests
            _sfxSource.spatialBlend = 0f;

            _highSource = gameObject.AddComponent<AudioSource>();
            _highSource.playOnAwake = false;
            _highSource.spatialBlend = 0f;
            _highSource.pitch = 2f; // one octave up

            _songStartDsp = AudioSettings.dspTime + 0.25;
            _baseSource = CreateLoopSource("Stem0_PianoCello");
            _layerSources[0] = CreateLoopSource("Stem1_Flute");
            _layerSources[1] = CreateLoopSource("Stem2_Viola");
            _layerSources[2] = CreateLoopSource("Stem3_Strings");
            _layerSources[3] = CreateLoopSource("Stem4_Harp");
            _duelSource = CreateLoopSource("Stem5_Duel");
            _battleSource = CreateLoopSource("Layer_Battle"); _doSource = CreateLoopSource("Voice_Do");
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Region_" + i); go.transform.SetParent(transform, false); _regionSources[i] = Quiet(go); _muffle[i] = go.AddComponent<AudioLowPassFilter>(); _muffle[i].lowpassResonanceQ = 1f;
                for (int k = 0; k < 4; k++) _voiceParts[i, k] = Quiet(gameObject);
            }

            // Same order as NoteId.
            string[] tones = { "Re", "Mi", "Sol", "La", "Do" };
            for (int i = 0; i < tones.Length; i++) _tones[i] = LoadClip("Tone_" + tones[i]);
            _missClip = LoadClip("Sfx_Miss");
            _successClip = LoadClip("Sfx_Success");
        }

        private static AudioClip LoadClip(string clipName)
        {
            var clip = Resources.Load<AudioClip>("Music/" + clipName);
            if (clip == null) Debug.LogError($"[ArpeggioMusicManager] Missing audio clip Resources/Music/{clipName}");
            return clip;
        }

        private static AudioSource Quiet(GameObject on) { var s = on.AddComponent<AudioSource>(); s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f; return s; }

        /// <summary>All stems start on the same audio clock tick, so they stay in time when they fade in.</summary>
        private AudioSource CreateLoopSource(string clipName)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = LoadClip(clipName); if (src.clip != null) src.clip.LoadAudioData();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private bool _begun;
        private float _nextCheck;

        /// <summary>
        /// The song begins once every stem is in memory, and from then on the clock follows what is really heard:
        /// a slow start or a sleeping window must never put the beat somewhere else than the music.
        /// </summary>
        private bool KeepTime()
        {
            if (!_begun)
            {
                foreach (var s in new[] { _baseSource, _layerSources[0], _layerSources[1], _layerSources[2], _layerSources[3], _duelSource, _battleSource, _doSource }) if (s.clip != null && s.clip.loadState == AudioDataLoadState.Loading) { _songStartDsp = AudioSettings.dspTime + 0.25; return false; }
                _begun = true; RestartSong(0.2f); return true;
            }
            if (Time.unscaledTime < _nextCheck || _baseSource.clip == null || !_baseSource.isPlaying) return true; _nextCheck = Time.unscaledTime + 1f;
            double played = AudioSettings.dspTime - _songStartDsp; if (played < 0.5) return true;
            double off = (played - _baseSource.timeSamples / (double)_baseSource.clip.frequency) % Half; if (off > Half / 2) off -= Half; else if (off < -Half / 2) off += Half;
            if (System.Math.Abs(off) > 0.06) { _songStartDsp += off; if (_regionSources[_regionAt].isPlaying) StartRegion(_regionSources[_regionAt]); }
            return true;
        }

        /// <summary>Where the song is now. Below zero while it waits to begin.</summary>
        public float SongSeconds => (float)(AudioSettings.dspTime - _songStartDsp);

        /// <summary>Seconds until the next beat of the lullaby (80 beats per minute).</summary>
        public float SecondsToNextBeat()
        {
            double played = AudioSettings.dspTime - _songStartDsp;
            if (played < 0) return (float)-played;
            return (float)(BeatSeconds - played % BeatSeconds);
        }

        private void Update()
        {
            if (_listener == null) { _listener = FindAnyObjectByType<AudioListener>(); if (_listener != null && _listener.GetComponent<MasterLimiter>() == null) _listener.gameObject.AddComponent<MasterLimiter>(); }
            TickListen(); TickConcert(); if (!KeepTime()) return;
            if (UpdateFilm()) return;
            float bossTension = ComputeBossProximityTension();
            float peaceFactor = _victoryPlayed ? 1.1f : 1f - Mathf.InverseLerp(0.05f, 0.45f, bossTension); // the two are never sung over each other

            var gm = GameManager.Instance; bool title = gm != null && gm.SceneRole == ArpeggioSceneRole.MainMenu;
            string theme = gm == null || title || _victoryPlayed ? null : Themes[(int)gm.CurrentZone];
            _holding = Mathf.MoveTowards(_holding, _held ? 0.12f : 1f, Time.unscaledDeltaTime * (_held ? 1.4f : 0.6f)); peaceFactor *= _holding;
            TickFeature(); UpdateRegion(theme, musicVolume * GameSettings.Music * 1.25f * RegionMix * peaceFactor);
            UpdateBattle(gm, peaceFactor);
            _lullaby = Mathf.MoveTowards(_lullaby, theme == null || RegionSeconds() >= Half ? 1f : 0f, Time.unscaledDeltaTime * 3f);

            _baseLevel = Mathf.MoveTowards(_baseLevel, musicVolume * GameSettings.Music * 1.25f * BaseMix * peaceFactor, Time.unscaledDeltaTime * 0.7f);
            _baseSource.volume = Mathf.Min(1f, _baseLevel) * _lullaby * Behind(-1);

            for (int i = 0; i < 4; i++)
            {
                float target = (_unlockedLayers[i] || _victoryPlayed) ? musicVolume * GameSettings.Music * 1.25f * LayerMix * peaceFactor * (_regionName != "" ? 1f : StemGain) : title ? musicVolume * GameSettings.Music * 1.25f * LayerMix * StemGain * 0.8f : 0f;
                _layerLevels[i] = Mathf.MoveTowards(_layerLevels[i], target, Time.unscaledDeltaTime * 0.8f);
                _layerSources[i].volume = Mathf.Min(1f, _layerLevels[i] * Behind(i)) * _lullaby;
            }

            float targetBossVol = (_bossDefeated || _victoryPlayed || _duelHushed) ? 0f : musicVolume * GameSettings.Music * 1.25f * DuelMix * Mathf.InverseLerp(0.35f, 1f, bossTension);
            _duelSource.volume = Mathf.MoveTowards(_duelSource.volume, targetBossVol, Time.unscaledDeltaTime * 1.1f);
        }

        // --- One theme per region. Two sources, so that one can leave while the next comes in.
        private const float Half = 36f, Round = 72f;
        private static readonly string[] Themes = { "Courtyard", "Koi", "Falls", "Bamboo", "Pillow", "Moon", "Moon", "Elder", "Tower", "Caves", "Bamboo", "Moon" }; // same order as SanctuaryZone
        private readonly AudioSource[] _regionSources = new AudioSource[2];
        private readonly float[] _layerLevels = new float[4];
        private AudioSource _battleSource;
        private ResourceRequest _regionLoad;
        private readonly AudioSource[,] _voiceParts = new AudioSource[2, 4]; private readonly ResourceRequest[] _partLoad = new ResourceRequest[4]; private readonly float[] _partLevel = new float[4]; private readonly AudioLowPassFilter[] _muffle = new AudioLowPassFilter[2];
        private readonly float[] _regionLevel = new float[2]; private AudioSource _doSource; private float _doLevel; private const float PartMix = 0.92f, DoMix = 1.25f;
        private string _regionName = "", _wanted = "";
        private float _baseLevel, _lullaby, _wantedFor, _battleUntil = -9f, _shift;
        private int _regionAt;

        /// <summary>The theme that plays now, for tests and the pause menu.</summary>
        public string RegionTheme => _regionName;
        public bool InBattle => Time.time < _battleUntil;

        /// <summary>Where the region's 72 seconds are now. The second half is the lullaby.</summary>
        private float RegionSeconds(double ahead = 0.0) { double t = (AudioSettings.dspTime + ahead - _songStartDsp + _shift) % Round; return (float)(t < 0 ? t + Round : t); }

        private void UpdateRegion(string theme, float level)
        {
            theme ??= "";
            if (theme != _wanted) { _wanted = theme; _wantedFor = 0f; } else _wantedFor += Time.unscaledDeltaTime;
            // Someone who only looks around the corner does not change the music.
            if (_regionName != _wanted && _regionLoad == null && (_regionName == "" || _wantedFor > 1.2f))
            {
                _regionName = _wanted; if (_wanted != "") _regionLoad = Resources.LoadAsync<AudioClip>("Music/Region_" + _wanted);
                _regionAt = 1 - _regionAt; // the old theme is now the one that fades out
            }
            if (_regionLoad != null && _regionLoad.isDone && _regionLevel[_regionAt] <= 0.001f)
            {
                var clip = _regionLoad.asset as AudioClip;
                if (clip == null) { Debug.LogError($"[ArpeggioMusicManager] Missing audio clip Resources/Music/Region_{_regionName}"); _regionLoad = null; }
                else if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                else if (clip.loadState == AudioDataLoadState.Failed) _regionLoad = null;
                else if (clip.loadState == AudioDataLoadState.Loaded) { _regionLoad = null; Quit(_regionAt); _regionSources[_regionAt].clip = clip; StartRegion(_regionSources[_regionAt]); }
            }
            for (int i = 0; i < 2; i++)
            {
                var s = _regionSources[i]; bool on = i == _regionAt && _regionLoad == null && _regionName != "";
                float now = _regionLevel[i] = Mathf.MoveTowards(_regionLevel[i], on ? Mathf.Min(1f, level) : 0f, Time.unscaledDeltaTime * (on ? 0.45f : 0.6f)); s.volume = now * Behind(-1);
                if (!on && now <= 0f && s.isPlaying) Quit(i);
            }
            UpdateParts(level);
        }

        /// <summary>A theme leaves together with its four voices. Whoever crosses three regions quickly must not hear a voice of the first one in the third.</summary>
        private void Quit(int i) { _regionSources[i].Stop(); _regionSources[i].clip = null; for (int k = 0; k < 4; k++) { _voiceParts[i, k].Stop(); _voiceParts[i, k].clip = null; } }

        // --- What a voice does for the world. Silence has put a blanket over every region's song; each voice that comes home
        //     lifts it a little and adds an instrument of its own. While it is new, everybody else plays behind it.
        private int _feature = -1; private float _featureLeft, _behind;
        /// <summary>Re, Mi, Sol, La = 0 to 3, the drum of Do = 4.</summary>
        public void Feature(int voice) { _feature = voice; _featureLeft = 11f; if (voice < 4) _partLevel[voice] = 0f; else _doLevel = 0f; }
        public int Featured => _featureLeft > 0f ? _feature : -1;
        private void TickFeature() { if (_featureLeft > 0f) _featureLeft -= Time.unscaledDeltaTime; _behind = Mathf.MoveTowards(_behind, _featureLeft > 0f ? 1f : 0f, Time.unscaledDeltaTime * (_featureLeft > 0f ? 1.6f : 0.4f)); }
        private float Behind(int voice) => Mathf.Lerp(1f, voice == _feature ? 1.45f : 0.42f, _behind);

        private void UpdateParts(float level)
        {
            var at = _regionSources[_regionAt]; int home = 0; for (int k = 0; k < 4; k++) if (_unlockedLayers[k]) home++;
            float open = home >= 4 ? 22000f : 3300f * Mathf.Pow(1.5f, home); foreach (var m in _muffle) m.cutoffFrequency = Mathf.Lerp(m.cutoffFrequency, open, Time.unscaledDeltaTime * 0.8f);
            for (int k = 0; k < 4; k++)
            {
                var s = _voiceParts[_regionAt, k];
                if (_unlockedLayers[k] && _regionLoad == null && at.clip != null && at.isPlaying && s.clip == null)
                {
                    if (_partLoad[k] == null) { _partName[k] = _regionName; _partLoad[k] = Resources.LoadAsync<AudioClip>($"Music/Voice_{_regionName}_{k}"); }
                    else if (_partLoad[k].isDone)
                    {
                        var clip = _partLoad[k].asset as AudioClip; if (clip != null && _partName[k] == _regionName && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                        if (clip == null || _partName[k] != _regionName || clip.loadState == AudioDataLoadState.Failed) { if (clip == null) Debug.LogError($"[ArpeggioMusicManager] Missing audio clip Resources/Music/Voice_{_partName[k]}_{k}"); _partLoad[k] = null; }
                        else if (clip.loadState == AudioDataLoadState.Loaded) { _partLoad[k] = null; s.clip = clip; Join(s); }
                    }
                }
                _partLevel[k] = Mathf.MoveTowards(_partLevel[k], _unlockedLayers[k] ? 1f : 0f, Time.unscaledDeltaTime * 0.6f);
                for (int i = 0; i < 2; i++) _voiceParts[i, k].volume = Mathf.Min(1f, _regionLevel[i] * PartMix * _partLevel[k] * Behind(k));
            }
            bool drum = ArpeggioSession.HasFlag(DoStoneBridge.Flag); _doLevel = Mathf.MoveTowards(_doLevel, drum && _regionName != "" && level > 0f ? 1f : 0f, Time.unscaledDeltaTime * 0.6f); _doSource.volume = Mathf.Min(1f, Mathf.Max(0f, level) * DoMix * _doLevel * Behind(4));
        }
        private readonly string[] _partName = new string[4];

        /// <summary>Joins at the very moment the song has reached, so every theme is always in time.</summary>
        private void StartRegion(AudioSource s)
        {
            Join(s); int i = s == _regionSources[0] ? 0 : 1; for (int k = 0; k < 4; k++) Join(_voiceParts[i, k]);
        }
        private void Join(AudioSource s)
        {
            if (s.clip == null) return; double at = System.Math.Max(AudioSettings.dspTime + 0.12, _songStartDsp);
            s.Stop(); s.timeSamples = (int)(RegionSeconds(at - AudioSettings.dspTime) * s.clip.frequency) % s.clip.samples; s.PlayScheduled(at);
        }

        private void UpdateBattle(GameManager gm, float peace)
        {
            bool chased = false;
            if (gm != null && gm.IsGameplayActive) { foreach (var e in BeastEnemyController.All) if (e.IsHunting) { chased = true; break; } chased |= SpiritChaser.Hunting; }
            if (chased) _battleUntil = Time.time + 2.5f;
            float target = Time.time < _battleUntil && !_victoryPlayed ? musicVolume * GameSettings.Music * 1.25f * BattleMix * peace : 0f;
            _battleSource.volume = Mathf.MoveTowards(_battleSource.volume, Mathf.Min(1f, target), Time.unscaledDeltaTime * (target > 0f ? 0.9f : 0.35f));
        }

        // --- The duel in two movements. The second one is a semitone higher, and so is every sound in it, so nothing clashes.
        private const float Semitone = 1.0594631f;
        private float _key = 1f;
        private double _duelStartDsp;
        private bool _duelHushed;

        /// <summary>Which of the two is really heard. Blows follow that one.</summary>
        private bool DuelLeads => _duelSource.volume > 0.05f && _duelSource.volume > _baseSource.volume && _duelSource.volume > _regionSources[_regionAt].volume;
        private double Step => (DuelLeads ? DuelBeatSeconds : BeatSeconds) / _key;

        /// <summary>The short pulse for things that come one after another: a beat of the duel, or half a beat of the lullaby.</summary>
        public float Beat => (float)(DuelLeads ? Step : Step * 0.5);

        /// <summary>Waits at least this long and then until the next beat (or half beat), so that blows land in time.</summary>
        public float UntilBeat(float atLeast, bool half)
        {
            double step = Step * (half ? 0.5 : 1.0), at = AudioSettings.dspTime + atLeast - (_key > 1f ? _duelStartDsp : _songStartDsp);
            return at <= 0 ? atLeast : atLeast + (float)((step - at % step) % step);
        }

        public void HushDuel() { _duelHushed = true; SetWind(0.55f); }

        public void RaiseDuel()
        {
            _duelHushed = false; SetWind(0f); SetKey(Semitone); _duelStartDsp = AudioSettings.dspTime + 0.05;
            _duelSource.Stop(); _duelSource.volume = musicVolume * GameSettings.Music * 1.25f * DuelMix; _duelSource.PlayScheduled(_duelStartDsp);
        }

        private void SetKey(float key) { _key = key; _duelSource.pitch = key; _sfxSource.pitch = key; _highSource.pitch = 2f * key; foreach (var v in _voices) if (v != null) v.pitch = key; }

        /// <summary>Back to the lullaby's own key, all stems in time again.</summary>
        private void EndDuelKey() { bool raised = _key != 1f; if (_duelHushed) SetWind(0f); _duelHushed = false; if (!raised) return; SetKey(1f); RestartSong(0.05f); }

        // --- The song on the summit: the melody and the band on two tracks, so the melody can fall silent when a note is missed.
        private AudioSource _concertLead, _concertBand; private float _leadWant = 1f, _leadNow = 1f, _concertFade = 1f, _concertDown; private double _concertStart; private bool _concertOn;
        private const float ConcertMix = 2.4f, HeardLate = 0.045f; // what is mixed now leaves the speakers a moment later
        public void ConcertReady()
        {
            if (_concertLead == null) { _concertLead = CreateLoopSource("Concert_Lead"); _concertBand = CreateLoopSource("Concert_Band"); _concertLead.loop = _concertBand.loop = false; }
        }
        public void ConcertPlay(float from)
        {
            ConcertReady(); _concertOn = true; _concertHeld = false; _concertFade = 1f; _concertDown = 0f; _leadWant = _leadNow = 1f; _concertStart = AudioSettings.dspTime + 0.15; _concertFrom = from;
            foreach (var s in new[] { _concertLead, _concertBand }) { s.Stop(); if (s.clip == null) continue; s.timeSamples = Mathf.Clamp((int)(from * s.clip.frequency), 0, s.clip.samples - 1); s.PlayScheduled(_concertStart); }
        }
        private float _concertFrom;
        /// <summary>Which second of the song is heard now.</summary>
        public float ConcertSeconds { get { if (_concertBand == null || _concertBand.clip == null) return 0f; double wait = _concertStart - AudioSettings.dspTime; return (wait > 0 ? _concertFrom - (float)wait : _concertBand.timeSamples / (float)_concertBand.clip.frequency) - HeardLate; } }
        public void ConcertLead(float level) => _leadWant = level;
        private bool _concertHeld;
        public void ConcertHold(bool on) { if (_concertLead == null || !_concertOn) return; _concertHeld = on; foreach (var s in new[] { _concertLead, _concertBand }) if (on) s.Pause(); else s.UnPause(); }
        public void ConcertStop(float seconds)
        {
            _concertOn = false; _concertDown = 1f / Mathf.Max(0.05f, seconds); if (!_concertHeld) return;
            _concertHeld = false; _concertFade = 0f; _concertLead.Stop(); _concertBand.Stop(); // left from the pause menu: there is nothing to fade
        }
        private void TickConcert()
        {
            if (_concertLead == null) return; float level = Mathf.Min(1f, musicVolume * GameSettings.Music * 1.25f * ConcertMix); _concertFade = Mathf.MoveTowards(_concertFade, 0f, Time.unscaledDeltaTime * _concertDown); _leadNow = Mathf.MoveTowards(_leadNow, _leadWant, Time.unscaledDeltaTime * (_leadWant > _leadNow ? 40f : 9f));
            _concertBand.volume = level * _concertFade; _concertLead.volume = level * _concertFade * _leadNow; if (!_concertOn && _concertFade <= 0f && _concertBand.isPlaying) { _concertLead.Stop(); _concertBand.Stop(); }
        }
        /// <summary>A string struck when there was nothing to play.</summary>
        public void PlayDeadString() => Play(_missClip, 0.45f);

        // --- Films play the same stems, one by one.
        private float[] _film;
        private float _filmRate = 1f;
        private AudioSource _wind;
        private float _windTarget;

        /// <summary>piano, flute, viola, strings, harp, duel: 0..1. Rate = change per second.</summary>
        public void FilmMix(float rate, float piano, float flute, float viola, float strings, float harp, float duel = 0f)
        {
            _filmRate = rate; _film = new[] { piano, flute, viola, strings, harp, duel };
        }

        /// <summary>The film leaves its song behind: the region takes it up in the lullaby half, not in the middle of another melody.</summary>
        public void EndFilm()
        {
            _windTarget = 0f; if (_film == null) return; _film = null; _baseLevel = _baseSource.volume; for (int i = 0; i < 4; i++) _layerLevels[i] = _layerSources[i].volume;
            if (RegionSeconds() < Half) { _shift = Half - _shift; StartRegion(_regionSources[_regionAt]); }
        }

        private bool _held; private float _holding = 1f;
        /// <summary>The song holds its breath while something is about to happen.</summary>
        public void Hold(bool on) => _held = on;

        /// <summary>Lonely air, for when there is no song.</summary>
        public void SetWind(float level)
        {
            _windTarget = level;
            if (_wind != null || level <= 0f) return;
            const int seconds = 6; int n = SR * seconds, fade = SR; var data = new float[n + fade]; var rng = new System.Random(7); float a = 0f, b = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SR; a += ((float)rng.NextDouble() * 2f - 1f - a) * 0.045f; b += (a - b) * 0.09f;
                data[i] = b * 3.4f * (0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI / seconds * 2f + 0.6f));
            }
            for (int i = 0; i < fade; i++) data[i] = Mathf.Lerp(data[n + i], data[i], i / (float)fade); // seamless loop
            var loop = new float[n]; System.Array.Copy(data, loop, n);
            _wind = gameObject.AddComponent<AudioSource>(); _wind.clip = MakeClip("Wind", loop); _wind.loop = true; _wind.volume = 0f; _wind.spatialBlend = 0f; _wind.Play();
        }

        // --- Master Toker's one stroke has sounds of its own; the low bed lies under them until the blade falls.
        private AudioSource _bed; private bool _bedOn;
        public void PlayStrike(string part, float level = 1f) => Sfx("strike_" + part, level);
        public void StrikeBed(bool on)
        {
            _bedOn = on; if (!on) return; if (_bed == null) { _bed = gameObject.AddComponent<AudioSource>(); _bed.playOnAwake = false; _bed.spatialBlend = 0f; _bed.clip = Bank("strike_bed"); }
            _bed.volume = Mathf.Clamp01(SfxLevel * 0.85f); _bed.Play();
        }
        private void TickBed()
        {
            if (_bed == null || !_bed.isPlaying && Time.timeScale > 0f && !_bedOn) return; if (Time.timeScale == 0f) { _bed.Pause(); return; } _bed.UnPause(); // the pause menu holds its breath too
            if (!_bedOn && (_bed.volume = Mathf.MoveTowards(_bed.volume, 0f, Time.unscaledDeltaTime * 12f)) <= 0f) _bed.Stop();
        }

        /// <summary>Every stem starts again from the first bar, together.</summary>
        public void RestartSong(float delay = 0.1f)
        {
            _songStartDsp = AudioSettings.dspTime + delay; _shift = 0f; _baseLevel = 0f; for (int i = 0; i < 4; i++) _layerLevels[i] = 0f;
            foreach (var s in new[] { _baseSource, _layerSources[0], _layerSources[1], _layerSources[2], _layerSources[3], _duelSource, _battleSource, _doSource }) { s.Stop(); s.volume = 0f; s.PlayScheduled(_songStartDsp); }
            for (int i = 0; i < 2; i++) { _regionLevel[i] = 0f; _regionSources[i].volume = 0f; if (_regionSources[i].clip != null) StartRegion(_regionSources[i]); }
        }

        /// <summary>A door of air closing: the moment a voice is taken.</summary>
        public void PlayHush(float level = 1f)
        {
            if (_hushClip != null) { Play(_hushClip, 1.6f * level); return; }
            int n = Mathf.RoundToInt(SR * 1.5f); var data = new float[n]; float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; phase += 2f * Mathf.PI * Mathf.Lerp(92f, 34f, Mathf.Clamp01(t * 1.6f)) / SR;
                data[i] = (Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f)) * Mathf.Clamp01(t / 0.012f) * Mathf.Exp(-t * 3.1f) * 0.75f;
            }
            _hushClip = MakeClip("Hush", data); Play(_hushClip, 1.6f * level);
        }

        private bool UpdateFilm()
        {
            TickBed();
            if (_wind != null) _wind.volume = Mathf.MoveTowards(_wind.volume, _windTarget * GameSettings.Effects, Time.unscaledDeltaTime * 0.5f);
            if (_film == null) return false;
            float level = musicVolume * GameSettings.Music * 1.25f, step = Time.unscaledDeltaTime * _filmRate;
            _baseSource.volume = Mathf.MoveTowards(_baseSource.volume, level * BaseMix * _film[0], step);
            for (int i = 0; i < 4; i++) _layerSources[i].volume = Mathf.MoveTowards(_layerSources[i].volume, level * LayerMix * StemGain * _film[i + 1], step);
            _duelSource.volume = Mathf.MoveTowards(_duelSource.volume, level * DuelMix * _film[5], step);
            _lullaby = 1f; UpdateRegion(_regionName, 0f); _battleSource.volume = Mathf.MoveTowards(_battleSource.volume, 0f, step);
            return true;
        }

        private float ComputeBossProximityTension()
        {
            if (_bossDefeated || _victoryPlayed) return 0f;
            var gm = GameManager.Instance;
            if (gm == null || gm.SceneRole == ArpeggioSceneRole.MainMenu) return 0f;

            if (gm.Boss != null && !gm.Boss.IsDead)
            {
                if (gm.Boss.IsActive) return 1f;
                if (gm.Player == null) return 0.65f;

                float bossDist = Mathf.Abs(gm.Boss.transform.position.x - gm.Player.transform.position.x);
                float prox = 1f - Mathf.InverseLerp(bossProximityFullDist, bossProximityStartDist, bossDist);
                return gm.SceneRole == ArpeggioSceneRole.BossSanctum ? Mathf.Max(0.60f, prox) : prox;
            }

            if (gm.Gate != null && gm.Player != null)
            {
                float gateDist = Vector2.Distance(gm.Gate.transform.position, gm.Player.transform.position); // the foot of the moon wall is not yet the summit
                return (1f - Mathf.InverseLerp(5f, 14f, gateDist)) * 0.75f;
            }

            return 0f;
        }

        public void SyncWithSession()
        {
            _bossDefeated = false;
            _victoryPlayed = false;
            EndDuelKey();
            for (int i = 0; i < _unlockedLayers.Length; i++)
                _unlockedLayers[i] = ArpeggioSession.NotesInSack[i];
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        public void UnlockNoteLayer(int index)
        {
            if (index >= 0 && index < _unlockedLayers.Length)
                _unlockedLayers[index] = true;
        }

        public void SetBossDefeated() { _bossDefeated = true; EndDuelKey(); }

        public void PlayNoteTone(NoteId note, float volScale = 1f)
        {
            Play(_tones[Mathf.Clamp((int)note, 0, 4)], volScale * ToneGain);
        }

        public void PlayChimeBounce(int stepIndex)
        {
            // Climbs Do, Re, Mi, Sol, La, then repeats an octave higher.
            stepIndex = Mathf.Max(0, stepIndex);
            int step = stepIndex % 5;
            var clip = _tones[step == 0 ? (int)NoteId.Do : step - 1];
            if (clip != null) (stepIndex >= 5 ? _highSource : _sfxSource).PlayOneShot(clip, SfxLevel * ToneGain);
        }

        /// <summary>One metre of climbing plucks the next note of the scale, quietly.</summary>
        public void PlayRung(int stepIndex)
        {
            int step = stepIndex % 5; var clip = _tones[step == 0 ? (int)NoteId.Do : step - 1]; if (clip != null) (stepIndex >= 5 ? _highSource : _sfxSource).PlayOneShot(clip, SfxLevel * ToneGain * 0.42f);
        }

        // ==================== EFFECTS ====================
        // Made by Tools/make_sfx.py and tuned to the lullaby. Every effect gets its own voice, so its pitch can vary a little.
        private readonly AudioSource[] _voices = new AudioSource[14];
        private readonly Dictionary<string, AudioClip> _bank = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        private int _voiceAt, _comboNote, _echoNote, _turn; private float _comboAt = -9f, _echoAt = -9f;

        private void Sfx(string name, float volume, float vary = 0f)
        {
            float now = Time.unscaledTime; if (_lastPlayed.TryGetValue(name, out float at) && now >= at && now - at < 0.035f) return; _lastPlayed[name] = now; // three raiders hit at once are one sound, not three times as loud
            if (!_bank.TryGetValue(name, out var clip)) { clip = Resources.Load<AudioClip>("Sfx/" + name); if (clip == null) Debug.LogError($"[ArpeggioMusicManager] Missing audio clip Resources/Sfx/{name}"); _bank[name] = clip; }
            if (clip == null) return; int i = _voiceAt = (_voiceAt + 1) % _voices.Length;
            if (_voices[i] == null) { _voices[i] = gameObject.AddComponent<AudioSource>(); _voices[i].playOnAwake = false; _voices[i].ignoreListenerPause = true; _voices[i].spatialBlend = 0f; }
            var v = _voices[i]; v.Stop(); v.clip = clip; v.pitch = _key * (1f + Random.Range(-vary, vary)); v.volume = Mathf.Clamp01(SfxLevel * volume); v.Play();
        }
        private int Next(int count) => _turn++ % count;

        /// <summary>Is this moment on a beat of the song that is playing now?</summary>
        public bool InTime(float slack = 0.095f)
        {
            double step = Step, t = AudioSettings.dspTime - (_key > 1f ? _duelStartDsp : _songStartDsp); if (t < 0) return false;
            double off = t % step; return off < slack || step - off < slack;
        }

        // ---- the cat
        public void PlayHarmonicJump(bool isDoubleJump) => Sfx(isDoubleJump ? "jump_2" : "jump", 0.95f);
        public void PlayLand(float force) => Sfx("land", Mathf.Lerp(0.35f, 1.1f, force), 0.05f);
        public void PlayStep() => Sfx("step_" + Next(4), 0.85f, 0.06f);
        public void PlayKatanaSlash(int comboStep) => Sfx("slash_" + (comboStep == 0 ? 0 : comboStep), 0.80f, 0.04f);
        public void PlayGrab() => Sfx("land", 0.45f, 0.10f);
        public void PlayGust() => Sfx("dash", 0.34f, 0.16f);
        public void PlayWindDash() => Sfx("dash", 1f, 0.02f);
        public void PlaySpiritArc() => Sfx("arc", 0.95f);
        public void PlayChordSmash() => Sfx("smash", 1.25f);
        public void PlayDissonance() => Sfx("hurt", 1.1f);
        public void PlayDeflect() => Sfx("deflect", 1.15f);
        public void PlayCrit() => Sfx("crit", 0.80f);

        /// <summary>Every blow that lands plays the next note of the scale: a long combo is a melody.</summary>
        public void PlayEnemyHit(bool heavy = false)
        {
            Sfx(heavy ? "hit_heavy" : "hit_" + Next(4), heavy ? 1.15f : 1f, 0.05f);
            if (Time.time - _comboAt > 1.6f) _comboNote = 0; _comboAt = Time.time; int n = _comboNote++ % 8; Sfx("koto_" + (n < 5 ? n : 8 - n), 0.72f);
        }

        // ---- the raiders
        public void PlayAlert() => Sfx("alert", 0.70f);
        public void PlayReady(bool low) => Sfx(low ? "ready_low" : "ready", 0.75f);
        public void PlayRaiderSwing(int kind) => Sfx("raider_" + kind, 0.90f, 0.05f);
        public void PlayBow() => Sfx("bow", 0.95f, 0.03f);
        public void PlayArrowHit() => Sfx("arrow_hit", 0.60f, 0.06f);
        public void PlayRoar(float level = 1f) => Sfx("roar", 1.2f * level, 0.05f);
        /// <summary>One hole of the great flute, tried before the song.</summary>
        public void PlayFlute(int hole) => Sfx("fue_" + hole, 0.85f, 0f);
        public void PlaySnap() => Sfx("snap", 1f, 0.06f);
        /// <summary>The great drum of the caves, higher with every beat.</summary>
        public void PlayTaiko(int beat, float level) => Sfx("taiko_" + Mathf.Clamp(beat, 0, 2), 1.2f * level);
        public void PlayRumble(float level) => Sfx("rumble", Mathf.Lerp(0.35f, 1f, level), 0.06f);
        public void PlayLever() => Sfx("lever", 1f);
        /// <summary>A board of the singing bridge.</summary>
        public void PlayBoard(int i) => Sfx("board_" + Mathf.Clamp(i, 0, 4), 0.95f);
        public void PlaySplinter() => Sfx("splinter", 1.2f, 0.03f);
        public void PlaySlam() => Sfx("slam", 1.15f, 0.03f);
        public void PlayShieldClang() => Sfx("block_" + Next(3), 0.90f, 0.01f);
        public void PlayGuardBreak() => Sfx("break", 1.2f);
        public void PlayEnemyFall() => Sfx("fall_" + Next(3), 0.95f);

        // ---- rewards
        public void PlayShrineChime() => Play(_successClip, 0.9f);
        public void PlayMiss() => Play(_missClip, 1.2f);
        public void PlayGateUnseal() => Sfx("gate", 1.1f);
        public void PlayVictoryArpeggio() { _victoryPlayed = true; Sfx("victory", 1.2f); }
        public void PlayEcho() { if (Time.time - _echoAt > 0.8f) _echoNote = 0; _echoAt = Time.time; int n = _echoNote++ % 8; Sfx("echo_" + (n < 5 ? n : 8 - n), 0.55f); }
        // ---- a voice that is listened to: the phrase stands wherever the player has got to, so it can wait and go on
        private AudioSource _listen; private float _listenLevel; private bool _listenOn;
        private AudioClip Bank(string name) { if (!_bank.TryGetValue(name, out var clip)) { clip = Resources.Load<AudioClip>("Sfx/" + name); if (clip == null) Debug.LogError($"[ArpeggioMusicManager] Missing audio clip Resources/Sfx/{name}"); _bank[name] = clip; } return clip; }
        public void Listen(NoteId note, float part, bool on)
        {
            if (_listen == null) { if (!on) return; _listen = gameObject.AddComponent<AudioSource>(); _listen.playOnAwake = false; _listen.spatialBlend = 0f; _listen.volume = 0f; }
            if (on && !_listenOn)
            {
                var clip = Bank("listen_" + note.ToString().ToLowerInvariant()); if (clip == null) return; _listen.clip = clip; _listen.time = Mathf.Clamp(part * clip.length, 0f, clip.length - 0.05f); _listen.Play(); Bank("bloom_" + note.ToString().ToLowerInvariant());
            }
            _listenOn = on;
        }
        public void PlayBloom(NoteId note) { _listenOn = false; Sfx("bloom_" + note.ToString().ToLowerInvariant(), 1.75f); }
        private void TickListen()
        {
            if (_listen == null || !_listen.isPlaying) return; _listenLevel = Mathf.MoveTowards(_listenLevel, _listenOn ? 1f : 0f, Time.unscaledDeltaTime * (_listenOn ? 12f : 4f)); _listen.volume = Mathf.Clamp01(SfxLevel * 1.9f) * _listenLevel; if (!_listenOn && _listenLevel <= 0f) _listen.Stop();
        }

        public void PlayTick(int i) => Play(_tones[Mathf.Abs(i) % _tones.Length], 0.55f);

        /// <summary>Soft babble while someone talks: short plucks from the lullaby's own scale.</summary>
        public void PlayVoice(int seed)
        {
            int k = Mathf.Abs(seed * 7 + seed / 3) % 5; if (_babble[k] == null) _babble[k] = SynthesizeKotoNote("Voice" + k, MovementScale[k] * 0.75f, 0.10f, 0.30f);
            _sfxSource.PlayOneShot(_babble[k], SfxLevel * 0.30f);
        }
        private readonly AudioClip[] _babble = new AudioClip[5];

        private void Play(AudioClip clip, float scale) { if (clip != null) _sfxSource.PlayOneShot(clip, SfxLevel * scale); }

        private const int SR = 22050;
        private static AudioClip SynthesizeKotoNote(string name, float freq, float dur, float amp)
        {
            var data = new float[Mathf.RoundToInt(SR * dur)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SR, env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 4.5f) * Mathf.Clamp01((dur - t) / 0.012f), w = 2f * Mathf.PI * freq * t;
                data[i] = (Mathf.Sin(w) * 0.65f + Mathf.Sin(w * 2f) * 0.25f * Mathf.Exp(-t * 7f) + Mathf.Sin(w * 3f) * 0.10f * Mathf.Exp(-t * 11f)) * env * amp;
            }
            return MakeClip(name, data);
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
