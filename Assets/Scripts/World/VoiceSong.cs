using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// A voice is not picked up, it is listened to. While the player holds the button the cat raises its paws, the note comes closer and sings
    /// its phrase, and a staff of light winds around both. At the last tone everything opens, and only then the voice comes along.
    /// Letting go lets the song sink back; nothing is lost.
    /// </summary>
    public class VoiceSong : MonoBehaviour, IInteractable
    {
        // The same times as in Tools/make_voices.py: the phrase hurries towards its end.
        public const float Seconds = 3f, BloomSeconds = 1.7f;
        private static readonly float[] Steps = { 0f, 0.5f, 0.95f, 1.35f, 1.7f, 2f, 2.28f, 2.54f, 2.78f };
        private const float Reach = 2.7f, Turns = 2.35f, Tall = 3.5f; private const int Points = 96, Lines = 5;

        /// <summary>The voice the cat could listen to right now.</summary>
        public static VoiceSong Near { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => Near = null;

        private NoteId _note; private string _prompt; private Action _done; private Func<bool> _open; private Vector3 _home; private float _ground; private bool _film;
        private float _p, _bloom = -1f, _turn, _veil, _burst; private bool _near, _held; private int _sung; private SamuraiCatController _cat; private CharacterMotion _body;
        private Transform _fx; private LineRenderer[] _staff; private LineRenderer _ring, _ringBack; private Transform[] _notes; private float[] _pop; private Transform _halo, _halo2, _rays, _rays2; private Material _mStaff, _mNote, _mGlow, _mRay; private Image _shade; private Color _tint, _deep; private readonly Vector3[] _pts = new Vector3[Points];

        /// <summary>0 = nobody listens, 1 = the whole phrase was heard.</summary>
        public float Progress => _p;
        public bool Blooming => _bloom >= 0f;
        /// <summary>Where the note hangs while it is listened to, and how far it has come there.</summary>
        public Vector3 Above { get; private set; }
        public float Lift => UiKit.Ease(_p * 1.5f);
        /// <summary>The note itself becomes part of the light when the song opens.</summary>
        public float Size => _bloom < 0f ? 1f + 0.18f * _p : Mathf.Max(0f, _bloom < 0.35f ? 1.18f + 1.1f * UiKit.Ease(_bloom / 0.35f) : 2.28f * (1f - UiKit.Ease((_bloom - 0.35f) / (BloomSeconds - 0.55f))));

        /// <summary>film: a short film takes over the music afterwards.</summary>
        public static VoiceSong On(GameObject host, NoteId note, Vector3 home, float groundY, string prompt, bool film, Func<bool> open, Action done)
        {
            var s = host.AddComponent<VoiceSong>(); s._note = note; s._home = home; s._ground = groundY; s._prompt = prompt; s._film = film; s._open = open; s._done = done; s.Above = home;
            s._tint = VoiceBell.Tints[note == NoteId.Do ? 0 : (int)note + 1]; Color.RGBToHSV(s._tint, out float h, out float sat, out _); s._deep = Color.HSVToRGB(h, Mathf.Clamp01(sat * 1.5f), 1f); return s;
        }

        public void Interact(SamuraiCatController player) { } // holding does it

        private void OnDisable()
        {
            if (_p > 0f && _bloom < 0f) ArpeggioMusicManager.Instance?.EndFilm(); Free(); if (_near) Leave(); ArpeggioMusicManager.Instance?.Listen(_note, 0f, false); if (_fx != null) Destroy(_fx.gameObject);
            foreach (var m in new[] { _mStaff, _mNote, _mGlow, _mRay }) if (m != null) Destroy(m);
        }

        private void Leave() { _near = false; if (Near == this) Near = null; if (_cat != null) _cat.ClearNearbyInteractable(this); }

        private void Free()
        {
            if (!_held) return; _held = false; OriFollowCamera.Instance?.Release(); if (_cat == null) return;
            _cat.Listening = false; if (_body != null) { _body.act = CharacterMotion.Act.None; if (_body.weapon != null) _body.weapon.gameObject.SetActive(true); }
        }

        private void Update()
        {
            var gm = GameManager.Instance; float dt = Time.deltaTime; if (gm == null || gm.Player == null || dt <= 0f) return; if (_cat == null) { _cat = gm.Player; _body = _cat.GetComponent<CharacterMotion>(); }
            if (_bloom >= 0f) { Bloom(dt); return; }
            Vector3 c = _cat.transform.position; bool near = gm.IsGameplayActive && _open() && Mathf.Abs(c.x - _home.x) < Reach && Mathf.Abs(c.y - _ground) < 2.4f;
            if (near && (!_near || !_held && !_cat.Reaches(this))) { _near = true; Near = this; _cat.SetNearbyInteractable(this, _prompt); } else if (!near && _near) Leave();

            bool hold = _near && GameInput.UseHeld && (_held || _cat.IsGrounded && _cat.IsNearest(this));
            if (hold && !_held) Begin(c); else if (!hold && _held) { Free(); if (_near) _cat.SetNearbyInteractable(this, _prompt); }
            if (hold) _p = Mathf.Min(1f, _p + dt / Seconds); else if (_p > 0f) { _p = Mathf.Max(0f, _p - dt / 1.5f); if (_p <= 0f) { ArpeggioMusicManager.Instance?.EndFilm(); _sung = 0; } }
            if (_p <= 0f && _veil <= 0f) { if (_fx != null && _fx.gameObject.activeSelf) _fx.gameObject.SetActive(false); return; }

            var music = ArpeggioMusicManager.Instance; music?.Listen(_note, _p, hold);
            while (hold && _sung < Steps.Length && _p * Seconds >= Steps[_sung]) Sing(_sung++); if (!hold) while (_sung > 0 && _p * Seconds < Steps[_sung - 1]) _sung--;
            if (hold) GameInput.Rumble(0.03f + 0.12f * _p * _p, 0.06f + 0.26f * _p, 0.08f);
            Draw(dt, _p, 0f);
            if (_p >= 1f) Open();
        }

        private void Begin(Vector3 c)
        {
            _held = true; if (_fx == null) Build(); _fx.gameObject.SetActive(true); Above = new Vector3(c.x, c.y + 3.35f, 0f); if (_p <= 0f) _fx.position = c;
            _cat.Listening = true; _body.act = CharacterMotion.Act.Reach; if (_body.weapon != null) _body.weapon.gameObject.SetActive(false); GameManager.Instance.SetPrompt(string.Empty);
            OriFollowCamera.Instance?.Focus(new Vector3(c.x, c.y - 0.15f, 0f), 9.4f); ArpeggioMusicManager.Instance?.FilmMix(1.1f, 0.08f, 0f, 0f, 0f, 0f);
        }

        /// <summary>One tone of the phrase: a note lands on the staff.</summary>
        private void Sing(int i)
        {
            _pop[i] = 1f; var fx = GameFeelManager.Instance; if (fx == null) return; float k = i / (float)(Steps.Length - 1);
            fx.SpawnSoundRing(Above, new Color(_tint.r, _tint.g, _tint.b, 0.35f + 0.35f * k), 1.3f + 1.9f * k, 0.6f); fx.SpawnSparkBurst(On(Steps[i] / Seconds, i), _tint, 6 + i, 1.8f, 0.09f);
        }

        private void Open()
        {
            _bloom = 0f; _burst = 0f; var fx = GameFeelManager.Instance; var music = ArpeggioMusicManager.Instance; music?.Listen(_note, 1f, false); music?.PlayBloom(_note); OriFollowCamera.Instance?.Shake(0.10f, 0.30f); GameInput.Rumble(0.5f, 0.9f, 0.45f); if (fx == null) return;
            fx.SpawnSparkBurst(Above, _tint, 46, 8.5f, 0.17f); fx.SpawnSparkBurst(Above, UiKit.Gold, 26, 5f, 0.14f); fx.SpawnSoundRing(Above, _tint, 9f, 1.2f); fx.Petals(Above, 44, 6.5f); fx.Notes(Above, _tint, 7);
        }

        private void Bloom(float dt)
        {
            float was = _bloom; _bloom += dt; for (int i = 1; i <= 3; i++) if (was < i * 0.24f && _bloom >= i * 0.24f) GameFeelManager.Instance?.SpawnSoundRing(Above, i % 2 == 0 ? _tint : UiKit.Gold, 4f + i * 2.4f, 1f);
            Draw(dt, 1f, _bloom / BloomSeconds); if (_bloom < BloomSeconds) return;
            Free(); if (_near) Leave(); if (!_film) ArpeggioMusicManager.Instance?.EndFilm(); var done = _done; _done = null; enabled = false; if (_fx != null) Destroy(_fx.gameObject); done?.Invoke();
        }

        // ------------------------------------------------------------ the picture
        private static float Wide(float u) => Mathf.Lerp(1.95f, 1.30f, u);
        private float _open01;
        /// <summary>A place on the staff: u runs up the spiral, line is one of the five strings.</summary>
        private Vector3 On(float u, int line)
        {
            float a = u * Turns * Mathf.PI * 2f + _turn, r = Wide(u) * (1f + _open01 * 2.6f) + Mathf.Sin(a * 2f + _turn) * 0.06f; line %= Lines;
            return _fx.position + new Vector3(Mathf.Cos(a) * r, 0.18f + u * (Tall - 0.75f) + line * 0.135f + Mathf.Sin(u * 9f - _turn * 2.2f) * 0.07f + _open01 * 0.8f * (u - 0.3f), Mathf.Sin(a) * r * 0.75f);
        }

        private void Draw(float dt, float p, float bloom)
        {
            _turn -= dt * Mathf.Lerp(0.5f, 1.9f, p * p) * (1f + bloom); _open01 = 1f - Mathf.Pow(1f - bloom, 3f); float fade = 1f - UiKit.Ease((bloom - 0.25f) / 0.70f), seen = Mathf.Max(0.02f, p); var cam = Camera.main; Quaternion face = cam != null ? cam.transform.rotation : Quaternion.identity;
            if (_held && bloom <= 0f) _fx.position = Vector3.Lerp(_fx.position, new Vector3(Above.x, Above.y - 3.35f, 0f), dt * 8f);
            for (int l = 0; l < Lines; l++)
            {
                for (int i = 0; i < Points; i++) _pts[i] = On(seen * i / (Points - 1f), l); var line = _staff[l]; line.SetPositions(_pts);
                Color lo = _deep, hi = Color.Lerp(_tint, Color.white, 0.35f); lo.a = 0.10f * fade; hi.a = Mathf.Min(1f, p * 4f) * 0.85f * fade; line.startColor = lo; line.endColor = hi; line.widthMultiplier = 0.085f * (1f + 0.5f * bloom);
            }
            for (int i = 0; i < _notes.Length; i++)
            {
                float u = Steps[i] / Seconds; bool on = p >= u && p > 0f; _pop[i] = Mathf.MoveTowards(_pop[i], 0f, dt * 2.6f); var n = _notes[i]; if (n.gameObject.activeSelf != on) n.gameObject.SetActive(on); if (!on) continue;
                n.SetPositionAndRotation(On(u, i), face * Quaternion.Euler(0f, 0f, Mathf.Sin(_turn * 2f + i) * 9f)); n.localScale = Vector3.one * (0.46f * Mathf.Clamp01((p - u) * 14f + 0.25f) * (1f + 0.9f * _pop[i]) * fade);
            }
            Vector3 at = Vector3.Lerp(_home, Above, Lift), back = face * Vector3.forward * 0.5f; float beat = 1f + 0.05f * Mathf.Sin(Time.time * 7f), flash = bloom > 0f ? Mathf.Exp(-bloom * 5f) : 0f;
            _halo.SetPositionAndRotation(at + back, face); _halo.localScale = Vector3.one * ((1.6f + 2.6f * p) * beat + flash * 9f); _halo2.SetPositionAndRotation(at + back * 0.6f, face); _halo2.localScale = Vector3.one * (0.6f + 1.5f * p + flash * 3f);
            float turn = _turn * 24f; _rays.SetPositionAndRotation(at + back * 1.2f, face * Quaternion.Euler(0f, 0f, turn)); _rays2.SetPositionAndRotation(at + back * 1.3f, face * Quaternion.Euler(0f, 0f, 45f - turn * 0.7f)); float ray = p * p * 5.2f + _open01 * 7f; _rays.localScale = Vector3.one * ray; _rays2.localScale = Vector3.one * ray * 0.72f;
            Color g = _tint; g.a = (0.30f + 0.35f * p) * fade; _mGlow.SetColor("_Tint", g); g.a = 0.55f * p * p * fade; _mRay.SetColor("_Tint", g);
            // The ring says how much of the song is still to come.
            Ring(_ringBack, at, face, 1f, new Color(1f, 1f, 1f, 0.22f * Mathf.Min(1f, p * 6f) * (bloom > 0f ? 0f : 1f)), 0.05f, 1.02f); Ring(_ring, at, face, p, new Color(1f, 0.86f, 0.46f, (bloom > 0f ? fade * 0.8f : 1f) * Mathf.Min(1f, p * 8f)), 0.13f, 1.02f + _open01 * 3.4f);
            _veil = bloom > 0f ? fade : Mathf.MoveTowards(_veil, _held ? Mathf.Min(1f, p * 2.5f) : Mathf.Min(_veil, p * 2f), dt * 2f); _shade.color = new Color(0.02f, 0.01f, 0.10f, 0.92f * _veil);
        }

        private static readonly Vector3[] _arc = new Vector3[72];
        private static void Ring(LineRenderer line, Vector3 at, Quaternion face, float part, Color c, float w, float r)
        {
            for (int i = 0; i < _arc.Length; i++) { float a = Mathf.PI * 0.5f - part * i / (_arc.Length - 1f) * Mathf.PI * 2f; _arc[i] = at + face * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.25f); }
            line.SetPositions(_arc); line.startColor = line.endColor = c; line.widthMultiplier = w;
        }

        private static Texture2D _soft; private static Mesh _quad;
        /// <summary>A line that is bright in the middle and soft at its two sides, with no fading along it.</summary>
        private static Texture2D Soft()
        {
            if (_soft != null) return _soft; const int n = 32; _soft = new Texture2D(1, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "SoftLine" };
            for (int i = 0; i < n; i++) { float y = (i + 0.5f) / n * 2f - 1f; _soft.SetPixel(0, i, new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Exp(-y * y * 22f) + 0.28f * Mathf.Pow(1f - Mathf.Abs(y), 2f)))); } _soft.Apply(); return _soft;
        }

        private void Build()
        {
            _fx = new GameObject("VoiceSongLight").transform; _mStaff = GameFeelManager.FxMaterial(Soft(), 1.9f, 0.85f); _mNote = GameFeelManager.FxMaterial(ProceduralUiIcons.NoteGlyph.texture, 1.8f, 0.45f); _mGlow = GameFeelManager.FxMaterial(ProceduralUiIcons.SoftGlow.texture, 1.3f, 0.9f); _mRay = GameFeelManager.FxMaterial(ProceduralUiIcons.Star.texture, 1.6f, 1f); _mNote.SetColor("_Tint", Color.Lerp(_tint, Color.white, 0.35f));
            LineRenderer Line(string n, int count) { var l = new GameObject(n).AddComponent<LineRenderer>(); l.transform.SetParent(_fx, false); l.positionCount = count; l.useWorldSpace = true; l.sharedMaterial = _mStaff; l.textureMode = LineTextureMode.Stretch; l.alignment = LineAlignment.View; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.numCornerVertices = 2; return l; }
            if (_quad == null) { _quad = new Mesh { name = "FxQuad" }; _quad.SetVertices(new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) }); _quad.SetUVs(0, new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }); _quad.SetColors(new[] { Color.white, Color.white, Color.white, Color.white }); _quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0); _quad.RecalculateBounds(); }
            Transform Card(string n, Material m) { var g = new GameObject(n); g.transform.SetParent(_fx, false); g.AddComponent<MeshFilter>().sharedMesh = _quad; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform; }
            _staff = new LineRenderer[Lines]; for (int i = 0; i < Lines; i++) _staff[i] = Line("String", Points); _ringBack = Line("RingBack", _arc.Length); _ring = Line("Ring", _arc.Length);
            _notes = new Transform[Steps.Length]; _pop = new float[Steps.Length]; for (int i = 0; i < _notes.Length; i++) _notes[i] = Card("Tone", _mNote); _halo = Card("Halo", _mGlow); _halo2 = Card("Core", _mGlow); _rays = Card("Rays", _mRay); _rays2 = Card("Rays2", _mRay);
            var cv = new GameObject("Shade").AddComponent<Canvas>(); cv.transform.SetParent(_fx, false); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = -20; _shade = UiKit.Fill("Dark", cv.transform).gameObject.AddComponent<Image>(); _shade.sprite = Tunnel(); _shade.raycastTarget = false; _shade.color = Color.clear;
        }

        private static Sprite _tunnel;
        /// <summary>Night that closes in from the edges and leaves the middle clear.</summary>
        private static Sprite Tunnel()
        {
            if (_tunnel != null) return _tunnel; const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Tunnel" };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, d = Mathf.Sqrt(u * u * 1.5f + v * v * 0.75f); t.SetPixel(x, y, new Color(1f, 1f, 1f, UiKit.Ease(Mathf.InverseLerp(0.28f, 1.15f, d)))); }
            t.Apply(); return _tunnel = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
