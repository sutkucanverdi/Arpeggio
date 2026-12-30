using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The song of the five voices. The bridge to the summit is gone, and only the whole song can build it again.
    /// The cat plays its flute on a stage of stone, and the great bamboo flute of the temple answers it: five holes, one for every voice. Light comes to them
    /// from the moon: cover a hole when a light reaches it, and keep it covered for the long ones. The cat's breath runs through the bamboo to the covered hole.
    /// The flute is only heard while the player really plays it. Five parts, and every part wakes a bell and adds an instrument.
    /// The score is written in Tools/make_concert.py, which also makes the music, so the notes are always the melody.
    /// </summary>
    public class SummitConcert : MonoBehaviour, IInteractable
    {
        public const string DoneFlag = "song_road"; // kept from older saves
        public const float StartX = -68f, GateX = -0.6f, CenterX = -34f, Ground = -1.6f, StageEnd = -22f;
        public const float GoldPart = 0.80f; // this much of the song played breaks the Guardian's armor
        private const float BeatSeconds = 0.5f, Metres = 5.5f, StringGap = 1.0f, NearZ = -2.7f, FarZ = 26f, Height = Ground + 0.82f, CountIn = 8f, PartBeats = 32f, LastBeat = 171f, MouthX = -4.1f;
        private const float Perfect = 0.060f, Good = 0.165f, Miss = 0.028f, Stray = 0.008f; // whoever hits a little more than half of the notes is not interrupted

        public enum Stage { Closed, Waiting, Ready, Playing, Broken, Over }

        private class Note
        {
            public int part, lane; public float beat, hold; public int state; // 0 to come, 1 held now, 2 played, 3 missed
            public Transform body, tail; public Renderer face, tailFace; public float gone, let; public bool hit;
        }

        public static SummitConcert Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => Instance = null;

        [SerializeField] private VoiceBell[] bells;
        [SerializeField] private Transform[] bridge;
        [SerializeField] private Collider bridgeWalk, arenaDoor, edge;
        [SerializeField] private Vector3 start;
        [SerializeField] private Texture2D painting;
        [SerializeField] private GameObject greatFlute;

        public Stage Now { get; private set; }
        /// <summary>The cat stands in the arena and the way back is shut.</summary>
        public bool Arrived { get; private set; }
        public Vector3 StartPoint => start;
        public static Vector3 Spot => new Vector3(CenterX - 4.3f, Ground, 0f);

        // What the screen shows.
        public float Beat { get; private set; }
        public float Harmony { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public int Times => Streak >= 30 ? 4 : Streak >= 20 ? 3 : Streak >= 10 ? 2 : 1;
        public int Played { get; private set; }
        public int Total => _notes.Count;
        /// <summary>How much of the song so far was really played.</summary>
        public float Share { get { int seen = 0, hit = 0; foreach (var n in _notes) { if (n.beat > Beat + 0.5f && n.state == 0) break; if (n.state == 0) continue; seen++; if (n.hit) hit++; } return seen == 0 ? 1f : hit / (float)seen; } }
        public int Part { get; private set; }
        /// <summary>The beat of the first note, at the beginning and after a break: until then the screen counts.</summary>
        public float StartsAt { get; private set; } = CountIn;
        public int Breaks { get; private set; }
        public string Word { get; private set; } = ""; public int WordLane { get; private set; } public float WordAt { get; private set; } = -9f; public Color WordColor { get; private set; }
        public float PartAt { get; private set; } = -9f;
        public bool Playing => Now == Stage.Playing;
        public bool OnStage => Now == Stage.Ready || Now == Stage.Playing || Now == Stage.Broken;
        /// <summary>The strings are on the screen, and everything else steps back.</summary>
        public bool Shown => _root != null && _root.gameObject.activeSelf;
        public static float LaneX(int lane) => CenterX + (lane - 2) * StringGap;
        public static Vector3 Ring(int lane) => new Vector3(LaneX(lane), Height, NearZ);
        public bool Pressed(int lane) => _down[lane];
        /// <summary>For tests: when does the next note of a string come, in beats from now, and for how long is it held?</summary>
        public bool Coming(int lane, out float inBeats, out float hold) { foreach (var n in _notes) if (n.lane == lane && n.state <= 1) { inBeats = n.beat - Beat; hold = n.hold; return true; } inBeats = hold = 0f; return false; }

        private readonly List<Note> _notes = new List<Note>(); private readonly bool[] _down = new bool[5]; private readonly float[] _lit = new float[5]; private readonly Color[] _tints = new Color[5];
        private Transform _root; private Material _road, _noteMat, _tailMat, _ringMat; private readonly Transform[] _rings = new Transform[5], _caps = new Transform[5]; private Renderer _breath; private float _blow, _reach; private int _blown = 2; private readonly Renderer[] _ringFace = new Renderer[5], _capFace = new Renderer[5];
        private SamuraiCatController _cat; private CharacterMotion _body; private bool _near, _held; private float _lead = 1f, _ending; private int _firstOpen; private ConcertUI _ui; private MaterialPropertyBlock _mpb; private Light _stageLight;
        private static readonly int ColorId = Shader.PropertyToID("_Color"), GlowId = Shader.PropertyToID("_Glow");

        public void Configure(VoiceBell[] list, Transform[] stones, Collider walk, Collider door, Collider rim, Vector3 from, Texture2D sky, GameObject flute) { greatFlute = flute; bells = list; bridge = stones; bridgeWalk = walk; arenaDoor = door; edge = rim; start = from; painting = sky; }

        // ==================== BEFORE AND AFTER ====================
        private void Awake()
        {
            Instance = this; arenaDoor.enabled = false; bridgeWalk.enabled = false; edge.enabled = true; foreach (var p in bridge) p.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            // Whoever leaves in the middle (title screen, or the duel from the beginning) takes the song along: the music lives longer than this scene.
            var music = ArpeggioMusicManager.Instance; if (Instance == this && music != null && Now != Stage.Closed && !Arrived) { music.ConcertStop(0.3f); music.EndFilm(); }
            if (Instance == this) Instance = null; foreach (var m in new[] { _road, _noteMat, _tailMat, _ringMat }) if (m != null) Destroy(m);
        }

        /// <summary>The song was sung before: the bridge stands, and the arena is shut.</summary>
        public void Skip() { Now = Stage.Over; Arrived = true; arenaDoor.enabled = true; Span(true); foreach (var b in bells) b.Wake(false); }

        public void Open() { Now = Stage.Waiting; ArpeggioMusicManager.Instance?.FilmMix(0.7f, 0.45f, 0f, 0f, 0f, 0f); }

        private void Span(bool whole) { bridgeWalk.enabled = true; edge.enabled = false; if (whole) foreach (var p in bridge) p.gameObject.SetActive(true); }

        public void Interact(SamuraiCatController player)
        {
            if (Now != Stage.Waiting) return; Now = Stage.Ready; _cat.ClearNearbyInteractable(this); _near = false; _cat.Listening = true; ArpeggioMusicManager.Instance?.PlayShrineChime(); StartCoroutine(TakeStage());
        }

        private IEnumerator TakeStage()
        {
            for (float t = 0f; t < 1.3f && !_cat.StrollTo(Spot.x); t += Time.deltaTime) yield return null; // from far away the dark takes over the rest of the way
            ScreenFader.EnsureInstance().FadeAction(Enter, 0.30f, 0.45f);
        }

        private void Enter()
        {
            if (_root == null) Build(); _root.gameObject.SetActive(true); greatFlute.SetActive(true); Harmony = 0.6f; Beat = 0f; _cat.TeleportAndRestore(Spot + Vector3.up * 0.05f, _cat.LifeCells, _cat.EnergyCells); _cat.ShowSteady(); _cat.Listening = true; _body.act = CharacterMotion.Act.Flute; _body.sway = 1f; Flute(true); if (_body.weapon != null) _body.weapon.gameObject.SetActive(false);
            _cat.transform.rotation = Quaternion.Euler(0f, 128f, 0f); OriFollowCamera.Instance?.Hold(new Vector3(CenterX, Ground + 5.5f, -11.4f), Quaternion.Euler(15.5f, 0f, 0f)); Sky(true);
            ArpeggioMusicManager.Instance?.FilmMix(3f, 0f, 0f, 0f, 0f, 0f); ArpeggioMusicManager.Instance?.ConcertReady(); if (_ui == null) _ui = ConcertUI.Make(this);
        }

        private void Sky(bool on) { var rig = FindAnyObjectByType<ParallaxBackdropRig>(); if (rig == null) return; if (on) rig.BeginFilm(painting, new Color(0.86f, 0.84f, 1.02f), false, new Vector3(CenterX, Ground + 5.5f, -11.4f)); else rig.EndFilm(); }

        private void Flute(bool on) { var f = _body.head != null ? _body.head.Find("Flute") : null; if (f != null) f.gameObject.SetActive(on); }

        private void Leave()
        {
            _root.gameObject.SetActive(false); greatFlute.SetActive(false); _cat.Listening = false; _body.act = CharacterMotion.Act.None; _body.sway = 0f; Flute(false); if (_body.weapon != null) _body.weapon.gameObject.SetActive(true); Sky(false); OriFollowCamera.Instance?.LetGo();
        }

        // ==================== THE SONG ====================
        private void Begin()
        {
            Now = Stage.Playing; Played = Streak = BestStreak = Breaks = 0; Part = 0; StartsAt = CountIn; Harmony = 0.6f; _firstOpen = 0; _lead = 1f; PartAt = -9f; foreach (var n in _notes) { n.state = 0; n.let = 0f; n.hit = false; } Beat = 0f; ArpeggioMusicManager.Instance?.ConcertPlay(0f); GameManager.Instance?.NotifyStateChanged();
        }

        private void Update()
        {
            var gm = GameManager.Instance; float dt = Time.deltaTime; if (gm == null || gm.Player == null) return; if (_cat == null) { _cat = gm.Player; _body = _cat.GetComponent<CharacterMotion>(); }
            var music = ArpeggioMusicManager.Instance; bool halt = !gm.IsGameplayActive; if (_held != halt) { _held = halt; if (OnStage) music?.ConcertHold(halt); } if (halt || dt <= 0f) return;
            switch (Now)
            {
                case Stage.Waiting:
                    Vector3 c = _cat.transform.position; bool near = c.x > Spot.x - 3.4f && c.x < StageEnd && Mathf.Abs(c.y - Ground) < 2.4f; // from the first bell to the end of the stage: whoever walks on can still begin
                    if (near == _near && (!near || _cat.Reaches(this))) return; _near = near; // after a fall the cat has forgotten what was in reach
                    if (near) _cat.SetNearbyInteractable(this, "Press [E] to *play the song* of the five voices"); else _cat.ClearNearbyInteractable(this); break;
                case Stage.Ready: if (_root == null || !_root.gameObject.activeSelf) return; Keys(dt); Draw(dt); if (GameInput.StageReady && !ScreenFader.EnsureInstance().IsTransitioning) Begin(); break;
                case Stage.Playing: Run(dt, music); break;
                case Stage.Broken: Keys(dt); Draw(dt); break;
                case Stage.Over: if (!Arrived && _cat.transform.position.x > GateX && _cat.IsGrounded) StartCoroutine(Arrive()); break;
            }
        }

        private float Slack => Good * (Part == 0 ? 1.2f : 1f) * (1f + 0.18f * Mathf.Min(Breaks, 3)); // the first part is for warming up, and whoever has had to start again gets a little more time

        private void Run(float dt, ArpeggioMusicManager music)
        {
            float heard = music != null ? music.ConcertSeconds / BeatSeconds : Beat; Beat += dt / BeatSeconds; Beat = Mathf.Abs(heard - Beat) > 0.3f ? heard : Mathf.Lerp(Beat, heard, Mathf.Min(1f, dt * 6f));
            int part = Mathf.Clamp(Mathf.FloorToInt((Beat - CountIn) / PartBeats), Part, 4); if (part > Part) { Wake(Part); Part = part; } if (PartAt < 0f || part != _shownPart) { _shownPart = part; PartAt = Time.time; }
            Keys(dt); Judge(); music?.ConcertLead(_lead); Draw(dt);
            if (Harmony <= 0f && Breaks < 3) { StartCoroutine(BreakOff(music)); return; }
            if (Beat >= LastBeat) StartCoroutine(Finish(music));
        }
        private int _shownPart = -1;

        private void Keys(float dt)
        {
            for (int i = 0; i < 5; i++)
            {
                _down[i] = GameInput.StringHeld(i); if (GameInput.StringDown(i)) { _down[i] = true; Pluck(i); } bool holds = false; for (int k = _firstOpen; k < _notes.Count && _notes[k].beat < Beat + 1f; k++) if (_notes[k].lane == i && _notes[k].state == 1) holds = true;
                _lit[i] = Mathf.MoveTowards(_lit[i], holds ? 1f : _down[i] ? 0.35f : 0f, dt * (holds ? 12f : 4.5f));
            }
        }

        private void Pluck(int lane)
        {
            if (Now != Stage.Playing) { _lit[lane] = 1f; ArpeggioMusicManager.Instance?.PlayFlute(lane); return; }
            Note best = null; float off = 9f; for (int k = _firstOpen; k < _notes.Count; k++) { var n = _notes[k]; float d = (n.beat - Beat) * BeatSeconds; if (d > Slack) break; if (n.lane == lane && n.state == 0 && Mathf.Abs(d) < off) { off = Mathf.Abs(d); best = n; } }
            if (best == null || off > Slack)
            {
                if (Beat < StartsAt - 1f) { _lit[lane] = 0.8f; return; } Streak = 0; Harmony = Mathf.Max(0.01f, Harmony - Stray); _lit[lane] = 0.5f; ArpeggioMusicManager.Instance?.PlayDeadString(); return; // a string struck at nothing
            }
            bool perfect = off < Perfect; Played++; Streak++; BestStreak = Mathf.Max(BestStreak, Streak); Harmony = Mathf.Min(1f, Harmony + (perfect ? 0.026f : 0.018f) * (0.75f + 0.25f * Times)); _lead = 1f; _lit[lane] = 1.3f; best.state = best.hold > 0f ? 1 : 2; best.gone = Time.time; best.hit = true;
            Say(perfect ? "Perfect" : "Good", lane, perfect ? UiKit.Gold : UiKit.Ivory); Spark(lane, perfect ? 1f : 0.6f); GameInput.Rumble(0.10f, perfect ? 0.40f : 0.25f, 0.07f); if (Streak % 10 == 0 && Streak <= 30) ArpeggioMusicManager.Instance?.PlayEcho();
        }

        private void Judge()
        {
            for (int k = _firstOpen; k < _notes.Count; k++)
            {
                var n = _notes[k]; if (n.beat > Beat + 1f) break; float late = (Beat - n.beat) * BeatSeconds;
                if (n.state == 0 && late > Slack) { n.state = 3; n.gone = Time.time; Streak = 0; Harmony = Mathf.Max(0f, Harmony - Miss); _lead = 0f; Say("Missed", n.lane, new Color(1f, 0.45f, 0.50f)); }
                else if (n.state == 1)
                {
                    float left = (n.beat + n.hold - Beat) * BeatSeconds; if (left <= 0f) { n.state = 2; n.let = 1f; Harmony = Mathf.Min(1f, Harmony + 0.02f); Spark(n.lane, 0.8f); }
                    else if (!_down[n.lane] && (n.let += Time.deltaTime) > 0.20f) { n.state = left < 0.25f ? 2 : 3; if (n.state == 3) { _lead = 0f; Streak = 0; } }
                    else { if (_down[n.lane]) n.let = 0f; Harmony = Mathf.Min(1f, Harmony + Time.deltaTime * 0.010f); if (Random.value < Time.deltaTime * 26f) GameFeelManager.Instance?.SpawnSparkBurst(Ring(n.lane) + Vector3.up * 0.15f, _tints[n.lane], 1, 3.4f, 0.10f); }
                }
            }
            while (_firstOpen < _notes.Count && _notes[_firstOpen].state >= 2 && Beat > _notes[_firstOpen].beat + _notes[_firstOpen].hold + 1f) { Show(_notes[_firstOpen], false); _firstOpen++; }
        }

        private void Say(string word, int lane, Color c) { Word = word; WordLane = lane; WordAt = Time.time; WordColor = c; }

        private void Spark(int lane, float how)
        {
            var fx = GameFeelManager.Instance; if (fx == null) return; Vector3 at = Ring(lane) + Vector3.up * 0.2f; fx.Notes(at + Vector3.up * 0.2f, Color.Lerp(_tints[lane], Color.white, 0.25f), how >= 1f ? 2 : 1); fx.Notes(Spot + new Vector3(0.7f, 1.5f, 0f), Color.Lerp(_tints[lane], Color.white, 0.25f)); fx.SpawnSparkBurst(at, _tints[lane], Mathf.RoundToInt(12 * how), 4.5f + 2f * how, 0.11f); fx.SpawnSoundRing(at, _tints[lane], 0.9f + 0.6f * how, 0.28f); if (how >= 1f) fx.SpawnSparkBurst(at, Color.white, 4, 6.5f, 0.09f);
        }

        /// <summary>A part is over: its bell remembers its voice.</summary>
        private void Wake(int part) { if (part < 0 || part >= bells.Length || bells[part].IsAwake) return; bells[part].Wake(true); Vector3 at = bells[part].transform.position; var fx = GameFeelManager.Instance; fx?.SpawnSoundRing(at, _tints[part], 9f, 1.2f); fx?.SpawnSparkBurst(at, _tints[part], 40, 9f, 0.2f); fx?.Petals(at, 26, 6f); OriFollowCamera.Instance?.Shake(0.05f, 0.2f); }

        /// <summary>Silence has torn the song. It goes on from the beginning of the same part.</summary>
        private IEnumerator BreakOff(ArpeggioMusicManager music)
        {
            Now = Stage.Broken; Breaks++; Streak = 0; music?.ConcertStop(0.25f); music?.PlayHush(0.8f); OriFollowCamera.Instance?.Shake(0.14f, 0.3f); _body.act = CharacterMotion.Act.None; for (float t = 0f; t < 2.4f; t += Time.deltaTime) { yield return null; while (_held) yield return null; }
            float from = CountIn + Part * PartBeats; foreach (var n in _notes) if (n.beat >= from - 0.01f) { if (n.hit) Played--; n.hit = false; n.state = 0; n.let = 0f; }
            foreach (var n in _notes) Show(n, false); // the song goes back in time: nothing of what lay ahead may stay on the road
            _firstOpen = 0; while (_firstOpen < _notes.Count && _notes[_firstOpen].beat < from - 0.01f) { if (_notes[_firstOpen].state < 2) _notes[_firstOpen].state = 3; _firstOpen++; }
            Harmony = 0.6f; _lead = 1f; Beat = from - 6f; StartsAt = from; _body.act = CharacterMotion.Act.Flute; Now = Stage.Playing; music?.ConcertPlay(Beat * BeatSeconds); _shownPart = -1;
        }

        private IEnumerator Finish(ArpeggioMusicManager music)
        {
            Now = Stage.Over; Wake(4); for (int i = 0; i < 5; i++) _down[i] = false; bool gold = Played >= Total * GoldPart; ArpeggioSession.LastHarmonyHits = Played; ArpeggioSession.GoldHarmonyAchieved = gold; var fx = GameFeelManager.Instance; _ui?.Result(gold);
            for (int i = 0; i < 5; i++) { fx?.SpawnSoundRing(Ring(i) + Vector3.up, _tints[i], 5f + i, 1f); fx?.Petals(Ring(i) + Vector3.up, 12, 6f); yield return new WaitForSeconds(0.18f); }
            for (float t = 0f; t < 3.6f; t += Time.deltaTime) { Draw(Time.deltaTime); yield return null; }
            bool out_ = false; ScreenFader.EnsureInstance().FadeAction(() => { Leave(); out_ = true; }, 0.35f, 0.5f); while (!out_) yield return null; music?.ConcertStop(1f); if (_ui != null) Destroy(_ui.gameObject);
            music?.FilmMix(0.8f, 1f, 1f, 1f, 1f, 1f); _cat.Heal(10); _cat.GainEnergy(10); yield return new WaitForSeconds(0.9f); Span(false);
            GameManager.Instance?.ShowTitle(gold ? "GOLDEN HARMONY" : "THE WAY IS OPEN", gold ? "Every voice answered. Silence has no armor against this." : "The song has built the bridge again."); OriFollowCamera.Instance?.Shake(0.10f, 1.2f);
            for (int i = 0; i < bridge.Length; i++) { StartCoroutine(Grow(bridge[i])); music?.PlayChimeBounce(i); yield return new WaitForSeconds(0.16f); }
        }

        private static IEnumerator Grow(Transform p)
        {
            p.localScale = Vector3.one * 0.02f; p.gameObject.SetActive(true); GameFeelManager.Instance?.SpawnSparkBurst(p.position + Vector3.up * 0.4f, new Color(1f, 0.86f, 0.48f), 16, 5f, 0.13f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { float k = 1f - Mathf.Pow(1f - t, 3f); p.localScale = Vector3.one * Mathf.Max(0.02f, k + Mathf.Sin(t * Mathf.PI) * 0.12f); yield return null; }
            p.localScale = Vector3.one;
        }

        private IEnumerator Arrive() { Arrived = true; arenaDoor.enabled = true; ArpeggioMusicManager.Instance?.EndFilm(); GameManager.Instance.ConcertFinished(); yield break; }

        // ==================== WHAT IT LOOKS LIKE ====================
        private static Material Mat(int mode, bool solid)
        {
            var m = new Material(Resources.Load<Shader>("Shaders/ArpeggioStrings")); m.SetFloat("_Mode", mode); m.SetFloat("_Near", NearZ); m.SetFloat("_Far", FarZ); m.SetFloat("_Metres", Metres); m.SetFloat("_ZW", solid ? 1f : 0f); return m;
        }

        /// <summary>A round stone of light: rings of (radius, height, white, own light), from the outside to the middle.</summary>
        private static Mesh Round(string name, params Vector4[] rings)
        {
            const int n = 28; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (int r = 0; r < rings.Length; r++) for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Cos(a) * rings[r].x, rings[r].y, Mathf.Sin(a) * rings[r].x)); c.Add(new Color(rings[r].z, rings[r].w, 0f, 1f)); if (r == 0) continue; int p = (r - 1) * n + i, q = (r - 1) * n + (i + 1) % n; t.AddRange(new[] { p, p + n, q, q, p + n, q + n }); }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        private void Build()
        {
            _root = new GameObject("Strings").transform; _root.SetParent(transform, false); _mpb = new MaterialPropertyBlock(); _road = Mat(0, false); _road.renderQueue = 3010; _tailMat = Mat(1, false); _tailMat.renderQueue = 3020; _ringMat = Mat(1, true); _ringMat.renderQueue = 3030; _noteMat = Mat(1, true); _noteMat.renderQueue = 3040;
            for (int i = 0; i < 5; i++) { Color.RGBToHSV(VoiceBell.Tints[i], out float h, out float s, out _); _tints[i] = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.45f), 1f); }
            float half = StringGap * 2.5f, z0 = NearZ; var quad = new Mesh { name = "Road" }; quad.SetVertices(new[] { new Vector3(-half, 0f, z0), new Vector3(half, 0f, z0), new Vector3(half, 0f, FarZ), new Vector3(-half, 0f, FarZ) }); quad.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }); quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0); quad.RecalculateNormals(); quad.RecalculateBounds();
            Renderer Thing(string n, Mesh mesh, Material mat, Vector3 at) { var g = new GameObject(n); g.transform.SetParent(_root, false); g.transform.position = at; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r; }
            Thing("Road", quad, _road, new Vector3(CenterX, Height, 0f));
            var ring = Round("Ring", new Vector4(0.56f, -0.16f, 0f, 0f), new Vector4(0.50f, 0f, 0f, 0f), new Vector4(0.49f, 0.12f, 0.25f, 0f), new Vector4(0.42f, 0.14f, 0.45f, 0f), new Vector4(0.36f, 0.03f, 0f, 0f)); var cap = Round("Cap", new Vector4(0.35f, 0.02f, 0f, 0f), new Vector4(0.30f, 0.07f, 0.05f, 0f), new Vector4(0.001f, 0.09f, 0.2f, 0f));
            var stone = Round("Note", new Vector4(0.42f, 0f, 0f, 0f), new Vector4(0.43f, 0.10f, 0f, 0f), new Vector4(0.36f, 0.20f, 0.10f, 0f), new Vector4(0.24f, 0.23f, 0.15f, 0f), new Vector4(0.22f, 0.24f, 0.95f, 0f), new Vector4(0.001f, 0.28f, 1f, 0f)); var strip = new Mesh { name = "Tail" };
            strip.SetVertices(new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 0f, 1f), new Vector3(-0.5f, 0f, 1f) }); strip.SetColors(new[] { new Color(0.25f, 0.4f, 0f, 1f), new Color(0.25f, 0.4f, 0f, 1f), new Color(0.05f, 0.4f, 0f, 1f), new Color(0.05f, 0.4f, 0f, 1f) }); strip.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0); strip.RecalculateNormals(); strip.RecalculateBounds();
            for (int i = 0; i < 5; i++) { _ringFace[i] = Thing("Ring_" + i, ring, _ringMat, Ring(i)); _rings[i] = _ringFace[i].transform; _capFace[i] = Thing("Cap_" + i, cap, _ringMat, Ring(i)); _caps[i] = _capFace[i].transform; }
            _breath = Thing("Breath", strip, _tailMat, new Vector3(CenterX + MouthX, Height + 0.035f, NearZ)); _breath.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            foreach (var row in Resources.Load<TextAsset>("Music/Concert").text.Split('\n'))
            {
                if (row.Length < 5 || row[0] == '#') continue; var q = row.Trim().Split(' '); float F(int k) => float.Parse(q[k], CultureInfo.InvariantCulture); var n = new Note { part = (int)F(0), beat = F(1), lane = (int)F(2), hold = F(3) };
                n.face = Thing("Note", stone, _noteMat, Vector3.zero); n.body = n.face.transform; if (n.hold > 0f) { n.tailFace = Thing("Held", strip, _tailMat, Vector3.zero); n.tail = n.tailFace.transform; } Show(n, false); _notes.Add(n);
            }
            _stageLight = new GameObject("StageLight").AddComponent<Light>(); _stageLight.transform.SetParent(_root, false); _stageLight.transform.position = Spot + new Vector3(1.6f, 3.2f, -2.8f); _stageLight.type = LightType.Point; _stageLight.range = 9f; _stageLight.color = new Color(1f, 0.82f, 0.56f); _stageLight.intensity = 3.2f; _stageLight.shadows = LightShadows.None;
        }

        private static void Show(Note n, bool on) { if (n.body.gameObject.activeSelf != on) n.body.gameObject.SetActive(on); if (n.tail != null && n.tail.gameObject.activeSelf != on) n.tail.gameObject.SetActive(on); }

        private void Paint(Renderer r, Color c, float glow) { _mpb.SetColor(ColorId, c); _mpb.SetFloat(GlowId, glow); r.SetPropertyBlock(_mpb); }

        private void Draw(float dt)
        {
            float beat = Beat, pulse = Mathf.Exp(-6f * Mathf.Repeat(beat, 1f)); _road.SetFloat("_Beat", beat); _road.SetFloat("_Mood", Mathf.InverseLerp(0.15f, 0.5f, Harmony)); var tints = new Vector4[5]; for (int i = 0; i < 5; i++) tints[i] = _tints[i].linear; Shader.SetGlobalVectorArray("_StringColor", tints); Shader.SetGlobalFloatArray("_StringLit", _lit);
            for (int i = 0; i < 5; i++)
            {
                float d = _down[i] ? 1f : 0f; _caps[i].position = Ring(i) + Vector3.down * (0.05f * d); Paint(_ringFace[i], _tints[i], 0.75f + 0.25f * pulse + 0.9f * _lit[i]); Paint(_capFace[i], Color.Lerp(_tints[i] * 0.07f, _tints[i], Mathf.Clamp01(Mathf.Max(_lit[i], i < _blown ? 0.30f * _blow : 0f))).WithAlpha(1f), 0.8f + 1.3f * _lit[i]); _rings[i].localScale = Vector3.one * (1f + 0.10f * Mathf.Clamp01(_lit[i]));
            }
            // The breath: a light inside the bamboo, from the mouth to the hole that sounds.
            int far = -1; for (int i = 0; i < 5; i++) if (_lit[i] > 0.3f) far = i; if (far >= 0) _blown = far; _blow = Mathf.MoveTowards(_blow, far >= 0 ? 1f : 0f, dt * (far >= 0 ? 14f : 5f)); float want = (_blown - 2) * StringGap - MouthX - 0.34f; _reach = far < 0 ? _reach : Mathf.MoveTowards(_blow < 0.2f ? 0f : _reach, want, dt * 46f);
            _breath.enabled = _blow > 0.01f; _breath.transform.localScale = new Vector3((0.19f + 0.04f * Mathf.Sin(Time.time * 34f)) * _blow, 1f, Mathf.Max(0.01f, _reach)); Paint(_breath, Color.Lerp(_tints[_blown], Color.white, 0.35f).WithAlpha(0.75f * _blow), 1.5f);
            if (_stageLight != null) _stageLight.intensity = 2.6f + 1.4f * pulse * Harmony; if (Now == Stage.Ready) return;
            float seen = (FarZ - NearZ) / Metres;
            for (int k = _firstOpen; k < _notes.Count; k++)
            {
                var n = _notes[k]; float ahead = n.beat - beat; if (ahead > seen) { if (n.body.gameObject.activeSelf) Show(n, false); if (ahead > seen + 6f) break; continue; }
                float since = Time.time - n.gone; bool head = n.state == 0 || n.state == 1 || n.state == 3 && ahead > -0.8f; if (n.body.gameObject.activeSelf != head) n.body.gameObject.SetActive(head); var c = _tints[n.lane]; float z = NearZ + ahead * Metres;
                if (head) { n.body.position = new Vector3(LaneX(n.lane), Height + 0.03f - (n.state == 3 ? since * since * 5f : 0f), n.state == 1 ? NearZ : z); Paint(n.face, n.state == 3 ? new Color(0.32f, 0.30f, 0.40f, Mathf.Clamp01(1f - since * 2.4f)) : c, n.state == 1 ? 1.7f + 0.4f * Mathf.Sin(Time.time * 30f) : 1.1f + 0.25f * pulse); }
                if (n.tail == null) continue; float from = n.state == 1 ? 0f : Mathf.Max(ahead, 0f), to = ahead + n.hold; bool tail = to > from && n.state != 2; if (n.tail.gameObject.activeSelf != tail) n.tail.gameObject.SetActive(tail); if (!tail) continue;
                to = Mathf.Min(to, seen); n.tail.position = new Vector3(LaneX(n.lane), Height + 0.045f, NearZ + from * Metres); n.tail.localScale = new Vector3(n.state == 1 ? 0.34f + 0.05f * Mathf.Sin(Time.time * 40f) : 0.24f, 1f, Mathf.Max(0.01f, (to - from) * Metres)); Paint(n.tailFace, (n.state == 3 ? new Color(0.30f, 0.28f, 0.38f) : c).WithAlpha(n.state == 3 ? 0.35f : 0.85f), n.state == 1 ? 1.9f : 0.9f);
            }
        }
    }

    public static class ColorMore { public static Color WithAlpha(this Color c, float a) { c.a = a; return c; } }
}
