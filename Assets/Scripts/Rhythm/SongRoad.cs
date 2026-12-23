using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The broken way to the summit. Kuro-Neko plays the lullaby by running it: every stone is a note, its height is
    /// the pitch, and every landing falls on a beat. The song never waits; whoever falls is carried on by the wind.
    /// </summary>
    public class SongRoad : MonoBehaviour
    {
        public const string DoneFlag = "song_road";
        public enum Kind { Stone, Orb, Bell }

        [System.Serializable]
        public class Note
        {
            public Kind kind; public float at, len; public int pitch; public Transform body;
            [System.NonSerialized] public int state; // 0 to come, 1 played, 2 missed
            [System.NonSerialized] public Vector3 home; [System.NonSerialized] public LineRenderer rim; [System.NonSerialized] public float lit;
        }

        // ---- The score. Beats, 80 a minute. Four phrases of twelve beats, each one higher up the mountain.
        public const float BeatSeconds = 0.75f, Stride = 6.9f, EndX = -9f, EndY = 2.4f, HalfStone = 1.9f, Beats = 48f;
        public static readonly float[] Pitch = { 0f, 1.1f, 2.2f, 3.5f, 4.6f, 5.7f, 7.6f };
        private static readonly float[] PhraseY = { -10.4f, -7.4f, -4.4f, -1.2f };

        /// <summary>kind, beat, pitch, length in beats</summary>
        public static readonly (Kind k, float at, int pitch, float len)[] Score = Write();

        private static (Kind, float, int, float)[] Write()
        {
            var s = new List<(Kind, float, int, float)>(); float b = 0f;
            void S(float at, int p, float len = 0f) => s.Add((Kind.Stone, b + at, p, len));
            void O(float at, int p) => s.Add((Kind.Orb, b + at, p, 0f));
            void B(float at, int p) => s.Add((Kind.Bell, b + at, p, 0f));
            // 1: only steps
            S(0, 0); S(1, 1); S(2, 2); S(3, 3, 1); S(5, 2); S(6, 1); S(7, 0); S(8, 1); S(9, 2); S(10, 1, 1);
            // 2: notes in the air, on the half beats
            b = 12; S(0, 0); O(0.5f, 3); S(1, 1); O(1.5f, 4); S(2, 2); O(2.5f, 5); S(3, 1, 1); S(5, 1); O(5.5f, 4); S(6, 2); O(6.5f, 5); S(7, 3, 1); S(9, 2); O(9.5f, 5); S(10, 1, 1);
            // 3: bells for the blade, never on the beat that needs a jump
            b = 24; S(0, 0, 2); B(1, 2); B(1.5f, 3); S(3, 1); S(4, 2, 2); B(5, 4); B(5.5f, 3); S(7, 1); S(8, 0, 3); B(9, 1); B(9.5f, 2); B(10, 3); B(10.5f, 4);
            // 4: everything, and two leaps that need both jumps
            b = 36; S(0, 0); B(0.5f, 3); S(1, 1); B(1.5f, 4); S(2, 2); O(3, 6); S(4, 3, 1); B(4.5f, 4); S(6, 1); B(6.5f, 4); S(7, 2); S(8, 2); O(9, 6); S(10, 4, 1); B(10.5f, 5);
            return s.ToArray();
        }

        public static float X(float beat) => EndX - (Beats - beat) * Stride;
        public static float Base(float beat) => beat >= Beats ? EndY : PhraseY[Mathf.Clamp(Mathf.FloorToInt(beat / 12f), 0, 3)];
        private static float SmoothBase(float beat)
        {
            float p = Mathf.Clamp(beat / 12f - 0.5f, 0f, 3f); int i = Mathf.Min(2, Mathf.FloorToInt(p)); return Mathf.Lerp(PhraseY[i], PhraseY[i + 1], p - i);
        }
        /// <summary>Top of a stone, or the middle of a note in the air.</summary>
        public static float Y((Kind k, float at, int pitch, float len) n) => Y(n.k, n.at, n.pitch);
        private static float Y(Kind k, float at, int pitch)
        {
            if (k == Kind.Stone) return Base(at) + Pitch[pitch];
            foreach (var s in Score) if (s.k == Kind.Stone && s.at <= at && at < s.at + Mathf.Max(1f, s.len + 0.6f) + (k == Kind.Orb && pitch == 6 ? 1f : 0f)) { float top = Y(s); if (k == Kind.Bell) return at > s.at + s.len ? top + 2.9f : top + 1.15f; if (at < s.at + 1.01f) return top + (pitch == 6 ? 5.7f : 3.35f); }
            return Base(at) + Pitch[pitch];
        }

        /// <summary>Bells between two stones hang free and are struck in the middle of a jump.</summary>
        public static bool InAir((Kind k, float at, int pitch, float len) n)
        {
            if (n.k != Kind.Bell) return false; float end = -1f; foreach (var s in Score) if (s.k == Kind.Stone && s.at <= n.at) end = s.at + s.len; return n.at > end;
        }

        private static readonly Color[] Paints = { new Color(1f, 0.52f, 0.42f), new Color(1f, 0.72f, 0.36f), new Color(1f, 0.92f, 0.46f), new Color(0.52f, 0.94f, 0.66f), new Color(0.50f, 0.80f, 1f), new Color(0.86f, 0.66f, 1f), new Color(1f, 0.66f, 0.88f) };

        [SerializeField] private List<Note> notes = new List<Note>();
        [SerializeField] private Vector3 start;
        [SerializeField] private Collider arenaDoor;
        [SerializeField] private Light[] countLamps;

        public static SongRoad Instance { get; private set; }
        public bool Playing { get; private set; }
        public bool Waiting { get; private set; }
        public Vector3 StartPoint => start;
        public float Beat { get; private set; }
        public int Hits { get; private set; }
        public int Passed { get; private set; }
        public int Streak { get; private set; }
        public int Total => notes.Count;
        public IReadOnlyList<Note> Notes => notes;
        public int GoldNeeds => Mathf.CeilToInt(notes.Count * 0.8f);

        private SamuraiCatController _cat;
        private readonly LineRenderer[] _staff = new LineRenderer[5];
        private Transform _guide; private Transform _seat; private bool _carried, _armed = true;
        private Vector3 _from; private float _fromBeat; private Note _target;
        private int _tick; private float _pulse, _saidAt; private Note _aim; private float _aimOff, _pressed = -99f; // the stone this jump is meant for, and how far off the beat it began

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public void Configure(List<Note> score, Vector3 startPoint, Collider door, Light[] lamps) { notes = score; start = startPoint; arenaDoor = door; countLamps = lamps; }

        private void Awake()
        {
            Instance = this; arenaDoor.enabled = false; // the road leads through here until the song is over
            foreach (var n in notes) { n.home = n.body.localPosition; n.state = 0; n.body.gameObject.SetActive(false); }
            foreach (var l in countLamps) l.intensity = 0f;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; if (_cat != null) { _cat.Jumped -= OnJump; _cat.LandFirst = null; } AudioListener.pause = false; }

        public void Skip() { arenaDoor.enabled = true; foreach (var n in notes) n.body.gameObject.SetActive(false); enabled = false; }

        public void Open(SamuraiCatController cat)
        {
            _cat = cat; _cat.Jumped += OnJump; _cat.LandFirst = Early; Waiting = true; _seat = new GameObject("Seat").transform; _seat.SetParent(transform, false);
            for (int i = 0; i < 5; i++) _staff[i] = Line("Staff_" + i, transform, 0.07f, new Color(1f, 0.86f, 0.58f, 0.36f), true);
            _guide = new GameObject("Guide").transform; _guide.SetParent(transform, false);
            var glow = new GameObject("Glow").AddComponent<SpriteRenderer>(); glow.transform.SetParent(_guide, false); glow.sprite = ProceduralUiIcons.SoftGlow; glow.color = new Color(1f, 0.86f, 0.46f, 0.95f); glow.sortingOrder = 6; glow.transform.localScale = Vector3.one * (1.5f / glow.sprite.bounds.size.x);
            var core = new GameObject("Core").AddComponent<SpriteRenderer>(); core.transform.SetParent(_guide, false); core.sprite = ProceduralUiIcons.GlowOrb; core.color = new Color(1f, 0.98f, 0.86f, 1f); core.sortingOrder = 7; core.transform.localScale = Vector3.one * (0.42f / core.sprite.bounds.size.x);
            var tail = _guide.gameObject.AddComponent<TrailRenderer>(); tail.sharedMaterial = GameFeelManager.FxMaterial(ProceduralUiIcons.Streak.texture, 1.5f, 0.8f); tail.time = 0.45f; tail.startWidth = 0.5f; tail.endWidth = 0.05f; tail.startColor = new Color(1f, 0.80f, 0.36f, 0.75f); tail.endColor = new Color(1f, 0.60f, 0.30f, 0f);
            _guide.gameObject.SetActive(false);
            foreach (var n in notes) if (n.kind == Kind.Stone)
            {
                n.rim = Line("Rim", n.body, 0.30f, Paints[n.pitch], false); float r = HalfStone - 0.12f + n.len * Stride;
                n.rim.useWorldSpace = false; n.rim.positionCount = 2; n.rim.SetPosition(0, new Vector3(-HalfStone + 0.12f, -0.06f, -1.52f)); n.rim.SetPosition(1, new Vector3(r, -0.06f, -1.52f));
            }
            DrawStaff(X(-4f));
        }

        private static LineRenderer Line(string name, Transform parent, float width, Color c, bool fade)
        {
            var l = new GameObject(name).AddComponent<LineRenderer>(); l.transform.SetParent(parent, false); l.sharedMaterial = GameFeelManager.FxMaterial(ProceduralUiIcons.WhiteRect.texture, 1.2f, 0.7f);
            l.widthMultiplier = width; l.numCapVertices = 3; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
            if (fade) { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(c.a, 0.25f), new GradientAlphaKey(c.a, 0.62f), new GradientAlphaKey(0f, 1f) }); l.colorGradient = g; }
            else l.startColor = l.endColor = c;
            return l;
        }

        private void Update()
        {
            var gm = GameManager.Instance; var music = ArpeggioMusicManager.Instance; if (_cat == null || gm == null || music == null) return;
            _pulse = Mathf.MoveTowards(_pulse, 0f, Time.deltaTime * 2.4f);
            if (Playing)
            {
                bool hold = !gm.IsGameplayActive; if (AudioListener.pause != hold) AudioListener.pause = hold; if (hold) return; // a pause also stops the song
                float heard = music.SongSeconds / BeatSeconds; Beat += Time.deltaTime / BeatSeconds; Beat = Mathf.Abs(heard - Beat) > 0.25f ? heard : Mathf.Lerp(Beat, heard, Time.deltaTime * 5f);
                Run(gm, music);
            }
            else if (Waiting)
            {
                float x = _cat.transform.position.x; if (x < X(-4f) - 1f) _armed = true;
                if (_armed && x >= X(-4f) && gm.IsGameplayActive) Begin(music);
            }
            DrawStaff(_cat.transform.position.x);
        }

        private void Begin(ArpeggioMusicManager music)
        {
            Playing = true; Waiting = false; _armed = false; Beat = -4f; _tick = -5; Hits = Passed = Streak = 0;
            foreach (var n in notes) { n.state = 0; n.lit = 0f; n.body.gameObject.SetActive(false); }
            music.RestartSong(4f * BeatSeconds); music.FilmMix(1.4f, 0.55f, 0f, 0f, 0f, 0f);
            _guide.gameObject.SetActive(true); _guide.position = GuideAt(-3f); _guide.GetComponent<TrailRenderer>().Clear(); if (OriFollowCamera.Instance != null) OriFollowCamera.Instance.Wide = 1f;
            GameManager.Instance?.NotifyStateChanged();
        }

        private void Run(GameManager gm, ArpeggioMusicManager music)
        {
            int tick = Mathf.FloorToInt(Beat);
            if (tick != _tick)
            {
                _tick = tick; _pulse = 1f;
                if (tick < 0 && tick >= -4) { music.PlayTick(tick == -1 ? 3 : 0); int i = tick + 4; if (i < countLamps.Length) { countLamps[i].intensity = 9f; GameFeelManager.Instance?.SpawnSoundRing(countLamps[i].transform.position, new Color(1f, 0.80f, 0.40f), 2.2f, 0.4f); } }
                if (tick >= 0 && tick % 12 == 0) Orchestra(tick / 12, music);
                Teach(gm);
            }
            Vector3 p = _cat.transform.position; float ideal = X(Beat), behind = ideal - p.x;
            // Holding the direction is enough to stay with the song: the wind helps a little, it never plays.
            _cat.Pace = Mathf.Clamp(1f + behind * 0.14f, 0.80f, 1.28f);

            if (_carried) Carry();
            else if (Beat < 0f && behind > 9f) { Cancel(music); return; }
            else if (Beat > 0f && (p.y < Lowest(Beat) - 5.5f || behind > 10f)) Lift(p);

            foreach (var n in notes) Tend(n, p);
            _guide.position = Vector3.Lerp(_guide.position, GuideAt(Beat + 1f), 1f - Mathf.Exp(-Time.deltaTime * 26f));
            if (Beat >= Beats - 0.05f && !_carried && p.x > EndX - 1f && _cat.IsGrounded || Beat > Beats + 2.5f) Finish(gm, music);
        }

        /// <summary>Every phrase brings one more instrument, if the last one was played well enough to call it.</summary>
        private void Orchestra(int phrase, ArpeggioMusicManager music)
        {
            float share = Passed == 0 ? 1f : Hits / (float)Passed; float On(int i) => phrase >= i && share >= 0.5f ? 0.62f : 0f;
            music.FilmMix(0.9f, 0.62f, On(1), On(2), On(3), On(3));
        }

        private void Teach(GameManager gm)
        {
            string s = Beat < 0f ? "*Run* with the song and [Space|A] on every beat. Follow the light." : Beat < 5f ? "Every stone is a note. Land on it *on the beat*." : Beat >= 9f && Beat < 15f ? "Notes in the air ring *between* the beats. Jump high." : Beat >= 21f && Beat < 28f ? "Bells wait for your blade: [J|X] on the beat." : Beat >= 33f && Beat < 40f ? "The highest notes need *both jumps*." : string.Empty;
            gm.SetHint(this, s);
        }

        private static float Lowest(float beat) => Mathf.Min(Base(Mathf.Max(0f, beat - 0.6f)), Base(beat + 0.6f));

        private void Tend(Note n, Vector3 p)
        {
            float to = n.at - Beat; bool stone = n.kind == Kind.Stone;
            bool show = to < 3.4f && -to < n.len + 1.7f; if (n.body.gameObject.activeSelf != show) n.body.gameObject.SetActive(show); if (!show) { if (to < 0f && n.state == 0) Miss(n); return; }
            float rise = UiKit.Ease((3.4f - to) / 0.8f), sink = Mathf.Clamp01((-to - n.len - 0.9f) / 0.8f); n.lit = Mathf.MoveTowards(n.lit, 0f, Time.deltaTime * 1.5f);
            Vector3 at = n.home;
            if (stone)
            {
                at.y += -3.2f * (1f - rise) - 5f * sink * sink - 0.10f * n.lit; n.body.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, rise);
                float near = Mathf.Clamp01(1f - Mathf.Abs(to)), a = n.state == 1 ? 0.75f + n.lit * 0.5f : n.state == 2 ? 0.10f : 0.35f + near * 0.55f; Color c = n.state == 1 ? Color.Lerp(Paints[n.pitch], new Color(1f, 0.86f, 0.44f), 0.4f) : Paints[n.pitch]; c.a = a * rise * (1f - sink); n.rim.startColor = n.rim.endColor = c; n.rim.widthMultiplier = 0.24f + n.lit * 0.42f + near * 0.08f;
            }
            else { at.y += Mathf.Sin(Time.time * 2.6f + n.at) * 0.07f; float s = rise * (n.state == 0 ? 1f + 0.12f * _pulse : n.kind == Kind.Orb ? n.lit : 1f); n.body.localScale = Vector3.one * Mathf.Max(0.001f, s); if (n.kind == Kind.Orb) n.body.localRotation = Quaternion.Euler(0f, Time.time * 90f + n.at * 40f, 0f); else n.body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 22f) * 24f * n.lit); }
            n.body.localPosition = at; if (n.state != 0) return;

            float off = Mathf.Abs(to) * BeatSeconds;
            if (stone && !_carried)
            {
                bool on = _cat.IsGrounded && Mathf.Abs(p.y - n.home.y) < 0.6f && p.x > n.home.x - HalfStone - 0.4f && p.x < n.home.x + HalfStone + n.len * Stride + 0.4f;
                if (on && _aim == n) Landed();
                else if (on && _aim == null) { if (off < 0.28f) Hit(n, false); else if (to < 0f) Miss(n); }
            }
            else if (n.kind == Kind.Orb && !_carried && ((Vector2)(p + Vector3.up * 0.9f - n.home)).sqrMagnitude < 1.7f * 1.7f) Hit(n, true);
            if (n.state == 0 && -to * BeatSeconds > 0.34f) Miss(n);
        }

        /// <summary>
        /// Every jump lasts exactly until the next stone's beat, so the song is played by pressing on the beat.
        /// How well the note sounds depends on when the jump began.
        /// </summary>
        private void OnJump(bool second)
        {
            if (!Playing || _carried) return; if (!second) Landed(); /* landing and leaving in one frame is a landing too */ Note from = null, next = null; foreach (var n in notes) if (n.kind == Kind.Stone) { if (n.at <= Beat + 0.42f) from = n; else { next = n; break; } }
            float at = next != null ? next.at : Beats, land = next != null ? next.home.y : EndY, time = (at - Beat) * BeatSeconds, speed = second ? 12.2f : 13.4f;
            if (!second && next != null) { float leave = from != null ? Mathf.Max(from.at + from.len, next.at - 2f) : next.at - 1f; _aim = next; float when = Beat - _pressed < 0.45f ? _pressed : Beat; _pressed = -99f; _aimOff = Mathf.Abs(leave - when) * BeatSeconds; }
            if (time > 1.02f || time < 0.36f) return; _cat.Shape(2f * (speed * time - (land - _cat.transform.position.y)) / (time * time));
        }

        /// <summary>A press just before touching down belongs to the next jump, it is not a second jump in the air.</summary>
        private bool Early()
        {
            if (!Playing || _carried || _aim == null || (_aim.at - Beat) * BeatSeconds > 0.24f) return false; _pressed = Beat; return true;
        }

        private void Landed()
        {
            var n = _aim; _aim = null; if (n == null || n.state != 0) return; float to = (n.at - Beat) * BeatSeconds;
            if (Mathf.Abs(to) < 0.36f && Mathf.Abs(_cat.transform.position.y - n.home.y) < 1.2f && _aimOff < 0.21f) Hit(n, _aimOff < 0.10f); else if (to < 0.2f) { Miss(n); n.lit = 0.4f; }
        }

        /// <summary>The blade found a bell.</summary>
        public void Struck(Transform bell)
        {
            foreach (var n in notes) if (n.body == bell && n.state == 0) { float off = Mathf.Abs(n.at - Beat) * BeatSeconds; if (off < 0.30f) Hit(n, off < 0.15f); }
        }

        private void Hit(Note n, bool perfect)
        {
            n.state = 1; n.lit = 1f; Hits++; Passed++; Streak++;
            ArpeggioMusicManager.Instance?.PlayChimeBounce(n.kind == Kind.Orb ? n.pitch + 2 : n.pitch); var fx = GameFeelManager.Instance; Vector3 at = n.kind == Kind.Stone ? new Vector3(_cat.transform.position.x, n.home.y + 0.1f, 0f) : n.home; Color c = perfect ? new Color(1f, 0.84f, 0.42f) : Paints[n.pitch];
            fx?.SpawnSoundRing(at, c, perfect ? 3.0f : 1.9f, 0.4f); fx?.SpawnSparkBurst(at, c, perfect ? 10 : 5, 4f, 0.12f); if (perfect) fx?.Notes(at + Vector3.up * 0.6f, c); if (n.kind == Kind.Bell) { fx?.Petals(at, 5, 3f); GameInput.Rumble(0.1f, 0.4f, 0.08f); }
        }

        private void Miss(Note n) { n.state = 2; Passed++; Streak = 0; }

        // ---- the wind
        private void Lift(Vector3 p)
        {
            foreach (var n in notes) if (n.kind == Kind.Stone && n.len >= 1f && n.at > Beat + 1.7f) { _target = n; break; } else _target = null;
            _carried = true; _aim = null; _from = p; _fromBeat = Beat; _seat.position = p; _cat.BeginCarried(_seat); ArpeggioMusicManager.Instance?.PlayWindDash();
        }

        private void Carry()
        {
            float to = _target != null ? _target.at : Beats + 0.2f; Vector3 end = _target != null ? _target.home : new Vector3(EndX + 1f, EndY + 0.1f, 0f); float u = Mathf.Clamp01((Beat - _fromBeat) / Mathf.Max(0.2f, to - _fromBeat)), e = UiKit.Ease(u);
            Vector3 q = Vector3.Lerp(_from, end, e); q.x = Mathf.Lerp(_from.x, end.x, u); q.y = Mathf.Lerp(_from.y, end.y, e) + Mathf.Sin(u * Mathf.PI) * 3f; _seat.position = q;
            if (Time.time - _saidAt > 0.07f) { _saidAt = Time.time; GameFeelManager.Instance?.Petals(q + new Vector3(-0.6f, 0.5f + Mathf.Sin(Time.time * 9f) * 0.8f, 0f), 2, 1.8f); }
            if (u < 1f) return;
            _carried = false; _cat.EndCarried(end + Vector3.up * 0.1f); _cat.ShowSteady(); if (_target != null && _target.state == 0) Miss(_target);
        }

        private void Cancel(ArpeggioMusicManager music)
        {
            Playing = false; Waiting = true; _cat.Pace = 1f; _guide.gameObject.SetActive(false); foreach (var l in countLamps) l.intensity = 0f; foreach (var n in notes) n.body.gameObject.SetActive(false);
            music.EndFilm(); music.RestartSong(0.1f); if (OriFollowCamera.Instance != null) OriFollowCamera.Instance.Wide = 0f; GameManager.Instance?.SetHint(this, "Go back to the first lamp and *run with the light*."); GameManager.Instance?.NotifyStateChanged();
        }

        private void Finish(GameManager gm, ArpeggioMusicManager music)
        {
            foreach (var n in notes) { if (n.state == 0) Miss(n); n.body.gameObject.SetActive(false); }
            Playing = false; Waiting = false; _cat.Pace = 1f; AudioListener.pause = false; _guide.gameObject.SetActive(false); foreach (var l in _staff) l.enabled = false; arenaDoor.enabled = true; if (OriFollowCamera.Instance != null) OriFollowCamera.Instance.Wide = 0f; gm.SetHint(this, string.Empty); music.EndFilm();
            enabled = false; gm.SongRoadFinished(Hits, Hits >= GoldNeeds);
        }

        // ---- the light that runs one beat ahead and shows when to jump
        private Vector3 GuideAt(float beat)
        {
            Note a = null, b = null; bool high = false;
            foreach (var n in notes) { if (n.kind == Kind.Stone) { if (n.at <= beat) a = n; else { b = n; break; } } }
            float x = X(beat); Vector3 B(Note n) => n.home + Vector3.up * 0.55f; if (a == null) return new Vector3(x, start.y + 0.9f, -0.3f);
            if (beat <= a.at + a.len) return new Vector3(x, B(a).y, -0.3f);
            float e0 = a.at + a.len, e1 = b != null ? b.at : Beats, y1 = b != null ? B(b).y : EndY + 0.6f, u = Mathf.Clamp01((beat - e0) / Mathf.Max(0.01f, e1 - e0)); foreach (var n in notes) if (n.kind == Kind.Orb && n.pitch == 6 && n.at > e0 && n.at < e1) high = true;
            return new Vector3(x, Mathf.Lerp(B(a).y, y1, u) + 4f * u * (1f - u) * (high ? 4.8f : 2.7f), -0.3f);
        }

        /// <summary>Five golden lines, like the ones music is written on. They breathe with the beat.</summary>
        private void DrawStaff(float x)
        {
            const int count = 74; const float step = 1f; float from = Mathf.Floor(x) - 24f;
            for (int i = 0; i < 5; i++)
            {
                var l = _staff[i]; if (l == null) return; if (l.positionCount != count) l.positionCount = count; l.widthMultiplier = 0.06f + 0.05f * _pulse;
                for (int k = 0; k < count; k++)
                {
                    float px = from + k * step, beat = Beats - (EndX - px) / Stride;
                    l.SetPosition(k, new Vector3(px, SmoothBase(beat) + 0.4f + i * 1.25f + Mathf.Sin(px * 0.16f - Time.time * 1.1f + i * 0.35f) * (0.24f + 0.20f * _pulse), 2.4f));
                }
            }
        }
    }
}
