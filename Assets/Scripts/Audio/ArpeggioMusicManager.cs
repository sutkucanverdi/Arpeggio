using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Adaptive Japanese-pentatonic & Arpeggio soundtrack engine:
    /// - 4 harmonic layers unlock permanently as each Sacred Note enters the cat's backpack sack.
    /// - Smooth distance-based Boss Proximity Tension crossfade as the player approaches Shogun Kurokiba.
    /// - Harmonic movement SFX (jumps, double-jumps, chime bounces, katana slashes play musical scale notes).
    /// </summary>
    public class ArpeggioMusicManager : MonoBehaviour
    {
        public static ArpeggioMusicManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        [Header("Mix Settings")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.30f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.48f;
        [SerializeField] private float bossProximityStartDist = 38f;
        [SerializeField] private float bossProximityFullDist = 14f;

        private AudioSource _baseDroneSource;
        private readonly AudioSource[] _layerSources = new AudioSource[4];
        private AudioSource _bossTensionSource;
        private AudioSource _sfxSource;

        private readonly bool[] _unlockedLayers = new bool[4];
        private bool _bossDefeated;
        private bool _victoryPlayed;
        private int _comboNoteStep;

        public bool IsMuted { get; private set; }

        // Sacred Notes: C4 (Do), E4 (Mi), G4 (Sol), B4 (Si)
        private static readonly float[] SacredFreqs = { 261.63f, 329.63f, 392.00f, 493.88f };
        // Warm Japanese/Major Pentatonic scale for harmonic movement
        private static readonly float[] MovementScale = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 659.25f };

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
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            // Synchronized 8-second adaptive layers matching Group 6 Brief:
            // Start: near-silent subterranean wind/pad
            // Note 1 (Do): Bamboo Flute | Note 2 (Mi): Taiko Drums | Note 3 (Sol): Koto | Note 4 (Si): Temple Chimes
            _baseDroneSource = CreateLoopSource(BuildSoftPadLoop("BaseQuietWind", new[] { 130.81f, 196.00f, 164.81f, 146.83f }, 2.0f, 0.10f), musicVolume * 0.25f);
            _layerSources[0] = CreateLoopSource(BuildFluteLoop("Layer0_BambooFlute", new[] { 523.25f, 0f, 659.25f, 587.33f, 523.25f, 0f, 392.00f, 440.00f }, 1.0f, 0.28f), 0f);
            _layerSources[1] = CreateLoopSource(BuildBossHeartbeatLoop("Layer1_TaikoDrums", 8.0f), 0f);
            _layerSources[2] = CreateLoopSource(BuildPluckLoop("Layer2_Koto", new[] { 261.63f, 329.63f, 392.00f, 523.25f, 392.00f, 329.63f, 293.66f, 392.00f, 261.63f, 329.63f, 440.00f, 392.00f, 329.63f, 293.66f, 261.63f, 0f }, 0.5f, 0.34f), 0f);
            _layerSources[3] = CreateLoopSource(BuildPluckLoop("Layer3_TempleChimes", new[] { 523.25f, 659.25f, 783.99f, 987.77f, 783.99f, 659.25f, 523.25f, 0f, 587.33f, 783.99f, 987.77f, 1046.5f, 987.77f, 783.99f, 659.25f, 0f }, 0.5f, 0.22f), 0f);
            _bossTensionSource = CreateLoopSource(BuildBossHeartbeatLoop("BossTension", 8.0f), 0f);
        }

        private AudioSource CreateLoopSource(AudioClip clip, float initialVol)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = initialVol;
            src.Play();
            return src;
        }

        private void Update()
        {
            float bossTension = ComputeBossProximityTension();
            float peaceFactor = _victoryPlayed ? 1.18f : Mathf.Lerp(1f, 0.14f, bossTension);

            _baseDroneSource.volume = Mathf.MoveTowards(_baseDroneSource.volume, musicVolume * 0.72f * peaceFactor, Time.deltaTime * 0.7f);

            for (int i = 0; i < 4; i++)
            {
                float target = (_unlockedLayers[i] || _victoryPlayed) ? musicVolume * 0.65f * peaceFactor : 0f;
                _layerSources[i].volume = Mathf.MoveTowards(_layerSources[i].volume, target, Time.deltaTime * 0.8f);
            }

            float targetBossVol = (_bossDefeated || _victoryPlayed) ? 0f : musicVolume * 1.05f * bossTension;
            _bossTensionSource.volume = Mathf.MoveTowards(_bossTensionSource.volume, targetBossVol, Time.deltaTime * 1.1f);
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
                float gateDist = Mathf.Abs(gm.Gate.transform.position.x - gm.Player.transform.position.x);
                float gateProx = 1f - Mathf.InverseLerp(bossProximityFullDist, bossProximityStartDist, gateDist);
                return gateProx * 0.68f;
            }

            return 0f;
        }

        public void SyncWithSession()
        {
            _bossDefeated = false;
            _victoryPlayed = false;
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

        public void SetBossDefeated() => _bossDefeated = true;

        public void PlayNoteTone(NoteId note, float volScale = 1f)
        {
            float f = SacredFreqs[Mathf.Clamp((int)note, 0, 3)];
            var clip = SynthesizeKotoNote($"Note_{note}", f, 0.85f, 0.52f);
            _sfxSource.PlayOneShot(clip, sfxVolume * volScale);
        }

        public void PlayChimeBounce(int stepIndex)
        {
            float f = SacredFreqs[Mathf.Clamp(stepIndex % 4, 0, 3)] * (stepIndex >= 4 ? 2f : 1f);
            var clip = SynthesizeKotoNote($"Bounce_{stepIndex}", f, 0.65f, 0.56f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 0.95f);
        }

        public void PlayHarmonicJump(bool isDoubleJump)
        {
            float f = isDoubleJump ? 659.25f : 392.00f;
            var clip = SynthesizeKotoNote(isDoubleJump ? "DoubleJump" : "Jump", f, 0.24f, isDoubleJump ? 0.34f : 0.20f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 0.72f);
        }

        public void PlayKatanaSlash(int comboStep)
        {
            float f = MovementScale[(comboStep + _comboNoteStep++) % MovementScale.Length];
            var clip = SynthesizeSlashChime($"Slash_{comboStep}", f, 0.16f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 0.75f);
        }

        public void PlayWindDash()
        {
            var clip = SynthesizeBreathSweep("WindDash", 320f, 780f, 0.22f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 0.78f);
        }

        public void PlaySpiritArc()
        {
            var clip = SynthesizeKotoNote("SpiritArc", 783.99f, 0.30f, 0.42f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 0.8f);
        }

        public void PlayChordSmash()
        {
            var clip = SynthesizeChord("ChordSmash", new[] { 130.81f, 261.63f, 329.63f, 392.00f }, 0.62f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayShrineChime()
        {
            var clip = SynthesizeArpeggio("Shrine", new[] { 261.63f, 329.63f, 392.00f, 523.25f }, 0.11f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 0.9f);
        }

        public void PlayGateUnseal()
        {
            var clip = SynthesizeArpeggio("GateUnseal", new[] { 261.63f, 329.63f, 392.00f, 493.88f, 523.25f }, 0.14f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayVictoryArpeggio()
        {
            _victoryPlayed = true;
            var clip = SynthesizeArpeggio("Victory", new[] { 261.63f, 329.63f, 392.00f, 493.88f, 523.25f, 659.25f, 783.99f, 1046.5f }, 0.15f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 1.05f);
        }

        public void PlayEnemyHit()
        {
            var clip = SynthesizeBreathSweep("Hit", 260f, 110f, 0.11f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 0.7f);
        }

        public void PlayShieldClang()
        {
            var clip = SynthesizeKotoNote("Clang", 185f, 0.18f, 0.45f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 0.85f);
        }

        public void PlayDissonance()
        {
            var clip = SynthesizeChord("Dissonance", new[] { 155.56f, 164.81f, 220f, 233.08f }, 0.45f);
            _sfxSource.PlayOneShot(clip, sfxVolume * 0.85f);
        }

        // --- Warm Procedural Synthesis (Smooth Overtones, Never Harsh) ---
        private const int SR = 22050;

        private static AudioClip BuildSoftPadLoop(string name, float[] notes, float noteDur, float amp)
        {
            int samplesPerNote = Mathf.RoundToInt(SR * noteDur);
            int total = samplesPerNote * notes.Length;
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float f = notes[n];
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = i / (float)SR;
                    float env = Mathf.Sin(Mathf.PI * (i / (float)samplesPerNote));
                    float s = Mathf.Sin(2f * Mathf.PI * f * t) * 0.7f
                            + Mathf.Sin(2f * Mathf.PI * (f * 2f) * t) * 0.2f
                            + Mathf.Sin(2f * Mathf.PI * (f * 1.5f) * t) * 0.1f;
                    data[n * samplesPerNote + i] = s * env * amp;
                }
            }
            return MakeClip(name, data);
        }

        private static AudioClip BuildPluckLoop(string name, float[] notes, float noteDur, float amp)
        {
            int samplesPerNote = Mathf.RoundToInt(SR * noteDur);
            int total = samplesPerNote * notes.Length;
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float f = notes[n];
                if (f <= 1f) continue;
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = i / (float)SR;
                    float attack = Mathf.Clamp01(t / 0.012f);
                    float decay = Mathf.Exp(-t * 5.2f);
                    float s = Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f
                            + Mathf.Sin(2f * Mathf.PI * (f * 2f) * t) * 0.25f * Mathf.Exp(-t * 8f)
                            + Mathf.Sin(2f * Mathf.PI * (f * 3f) * t) * 0.10f * Mathf.Exp(-t * 12f);
                    data[n * samplesPerNote + i] = s * attack * decay * amp;
                }
            }
            return MakeClip(name, data);
        }

        private static AudioClip BuildFluteLoop(string name, float[] notes, float noteDur, float amp)
        {
            int samplesPerNote = Mathf.RoundToInt(SR * noteDur);
            int total = samplesPerNote * notes.Length;
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float f = notes[n];
                if (f <= 1f) continue;
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = i / (float)SR;
                    float u = i / (float)samplesPerNote;
                    float env = Mathf.Sin(Mathf.PI * u);
                    float vibrato = 1f + 0.008f * Mathf.Sin(2f * Mathf.PI * 5.2f * t);
                    float s = Mathf.Sin(2f * Mathf.PI * f * vibrato * t) * 0.85f
                            + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.15f;
                    data[n * samplesPerNote + i] = s * env * amp;
                }
            }
            return MakeClip(name, data);
        }

        private static AudioClip BuildBossHeartbeatLoop(string name, float duration)
        {
            int total = Mathf.RoundToInt(SR * duration);
            float[] data = new float[total];
            float beatDur = 0.5f; // 120 BPM tense taiko + dark drone
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)SR;
                float beatT = t % beatDur;
                int beatIdx = Mathf.FloorToInt(t / beatDur);
                // Taiko thump on beats 0, 2, 3 (syncopated samurai drum)
                float drum = 0f;
                if (beatIdx % 4 == 0 || beatIdx % 4 == 2 || beatIdx % 8 == 7)
                {
                    float pitch = Mathf.Lerp(115f, 52f, Mathf.Clamp01(beatT * 6f));
                    drum = Mathf.Sin(2f * Mathf.PI * pitch * beatT) * Mathf.Exp(-beatT * 11f) * 0.52f;
                }
                // Low ominous minor drone (C2 + Eb2 subtle tension)
                float drone = (Mathf.Sin(2f * Mathf.PI * 65.41f * t) * 0.25f
                             + Mathf.Sin(2f * Mathf.PI * 77.78f * t) * 0.12f)
                             * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.5f * t));
                data[i] = Mathf.Clamp(drum + drone, -0.9f, 0.9f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip SynthesizeKotoNote(string name, float freq, float dur, float amp)
        {
            int total = Mathf.RoundToInt(SR * dur);
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 4.5f);
                float s = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                        + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f * Mathf.Exp(-t * 7f)
                        + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.10f * Mathf.Exp(-t * 11f);
                data[i] = s * env * amp;
            }
            return MakeClip(name, data);
        }

        private static AudioClip SynthesizeSlashChime(string name, float freq, float dur)
        {
            int total = Mathf.RoundToInt(SR * dur);
            float[] data = new float[total];
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Exp(-t * 16f);
                float chime = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.45f;
                float air = ((float)rng.NextDouble() * 2f - 1f) * 0.20f * Mathf.Exp(-t * 22f);
                data[i] = (chime + air) * env;
            }
            return MakeClip(name, data);
        }

        private static AudioClip SynthesizeBreathSweep(string name, float f0, float f1, float dur)
        {
            int total = Mathf.RoundToInt(SR * dur);
            float[] data = new float[total];
            float phase = 0f;
            for (int i = 0; i < total; i++)
            {
                float u = i / (float)total;
                float f = Mathf.Lerp(f0, f1, u);
                phase += 2f * Mathf.PI * f / SR;
                float env = Mathf.Sin(Mathf.PI * u);
                data[i] = Mathf.Sin(phase) * env * 0.42f;
            }
            return MakeClip(name, data);
        }

        private static AudioClip SynthesizeChord(string name, float[] freqs, float dur)
        {
            int total = Mathf.RoundToInt(SR * dur);
            float[] data = new float[total];
            float inv = 1f / Mathf.Max(1, freqs.Length);
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 3.8f);
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[k] * t);
                data[i] = sum * inv * env * 0.65f;
            }
            return MakeClip(name, data);
        }

        private static AudioClip SynthesizeArpeggio(string name, float[] freqs, float stepDur)
        {
            int stepSamples = Mathf.RoundToInt(SR * stepDur);
            int tail = Mathf.RoundToInt(SR * 0.65f);
            int total = stepSamples * freqs.Length + tail;
            float[] data = new float[total];
            for (int n = 0; n < freqs.Length; n++)
            {
                int start = n * stepSamples;
                float f = freqs[n];
                for (int i = 0; i < tail && start + i < total; i++)
                {
                    float t = i / (float)SR;
                    float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 4.5f);
                    data[start + i] += (Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.18f) * env * 0.45f;
                }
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
