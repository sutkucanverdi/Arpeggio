using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Shoots the story inside the game itself: camera moves, wide-screen bars, lens blur, subtitles and music cues.
    /// The films are written in StoryFilms as plain lists of cues; every "yield" is a number of seconds on one running clock,
    /// so cuts stay on the beat of the lullaby.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class CinemaDirector : MonoBehaviour
    {
        public static CinemaDirector Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [SerializeField] private CinemaSet[] sets;
        [SerializeField] private VolumeProfile lens;
        [SerializeField] private Transform voice;
        /// <summary>A golden note for films shot in the real world.</summary>
        public Transform Voice => voice;

        public bool IsPlaying => _film != null || _closing;
        public bool CanPause => _film != null && !_closing;
        /// <summary>After a pause: the button that closed the menu skips nothing.</summary>
        public void Resume() { _stale = true; _hold = 0f; }
        /// <summary>Stops the film where it stands, because the player goes back to the title.</summary>
        public void Halt() { if (_film == null) return; _film = null; _done = null; _tweens.Clear(); _hint.alpha = 0f; ArpeggioMusicManager.Instance?.EndFilm(); }
        public CinemaSet Set { get; private set; }
        public Camera Cam { get; private set; }
        public float Clock => _clock;

        private class Tween { public float age, length; public Action<float> step; public bool cut; }
        private readonly List<Tween> _tweens = new List<Tween>();
        private readonly List<Renderer> _hidden = new List<Renderer>();
        private readonly List<Light> _hiddenLights = new List<Light>();

        private IEnumerator<float> _film; private Action _done; private bool _leaves, _inWorld, _closing;
        private float _clock, _next, _hold, _hintTime; private bool _stale; // a button that was already down when the film began skips nothing

        // camera
        private Vector3 _p0, _p1, _l0, _l1; private float _f0, _f1, _camAge, _camLength = 1f, _shake; private bool _even, _camLive;
        private MonoBehaviour _gameCamera; private Vector3 _homePos; private Quaternion _homeRot; private float _homeFov;
        private ParallaxBackdropRig _backdrop;

        // lens
        private Volume _volume; private DepthOfField _dof; private ColorAdjustments _grade; private Func<Vector3> _sharp; private float _lensLength;

        // screen
        private CanvasGroup _group, _hint; private RectTransform _canvas, _top, _bottom, _hold01; private Image _black; private Text _line, _title, _titleSub, _credits; private CanvasGroup _lineFade, _titleFade, _subFade;
        private float _bars, _barsTo, _blackNow, _lineAge, _lineLength; private Color _blackColor = Color.black;

        public void Configure(CinemaSet[] list, VolumeProfile profile, Transform goldNote) { sets = list; lens = profile; voice = goldNote; }

        private void Awake()
        {
            Instance = this; BuildScreen(); StoryPause.Make(this);
            _volume = gameObject.AddComponent<Volume>(); _volume.isGlobal = true; _volume.priority = 20f; _volume.weight = 0f;
            _volume.sharedProfile = lens; _volume.profile.TryGet(out _dof); _volume.profile.TryGet(out _grade);
        }

        private void OnDestroy() => Hush.Clear();

        private void BuildScreen()
        {
            var go = new GameObject("CinemaScreen"); go.transform.SetParent(transform, false); var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 400; _canvas = (RectTransform)go.transform;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920f, 1080f); sc.matchWidthOrHeight = 0.5f;
            _group = go.AddComponent<CanvasGroup>(); _group.blocksRaycasts = false; _group.interactable = false;
            _black = UiKit.Fill("Black", _canvas).gameObject.AddComponent<Image>(); _black.color = Color.clear;
            RectTransform Bar(string n, float y) { var r = UiKit.Fill(n, _canvas); r.anchorMin = new Vector2(0f, y); r.anchorMax = new Vector2(1f, y); r.pivot = new Vector2(0.5f, y); r.sizeDelta = Vector2.zero; r.gameObject.AddComponent<Image>().color = Color.black; return r; }
            _top = Bar("BarTop", 1f); _bottom = Bar("BarBottom", 0f);
            _line = UiKit.Label("Line", _canvas, new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(1420f, 110f), "", 35, UiKit.Ivory);
            _title = UiKit.Label("Title", _canvas, new Vector2(0.5f, 0.5f), new Vector2(0f, 226f), new Vector2(1600f, 130f), "", 96, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            _titleSub = UiKit.Label("TitleSub", _canvas, new Vector2(0.5f, 0.5f), new Vector2(0f, 146f), new Vector2(1600f, 50f), "", 36, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            _credits = UiKit.Label("Credits", _canvas, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300f, 1500f), "", 34, UiKit.Ivory); _credits.lineSpacing = 1.25f; _credits.transform.SetSiblingIndex(_top.GetSiblingIndex()); // rolls behind the bars
            _lineFade = _line.gameObject.AddComponent<CanvasGroup>(); _titleFade = _title.gameObject.AddComponent<CanvasGroup>(); _subFade = _titleSub.gameObject.AddComponent<CanvasGroup>();
            var h = UiKit.Box("Skip", _canvas, new Vector2(1f, 0f), new Vector2(-250f, 40f), new Vector2(440f, 40f)); _hint = h.gameObject.AddComponent<CanvasGroup>(); _hint.alpha = 0f;
            var k = UiKit.Box("Keys", h, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject.AddComponent<KeyLine>(); k.Set("[Esc] Pause       Hold [E] to skip", 21, UiKit.Soft);
            _hold01 = UiKit.Picture("Hold", h, new Vector2(0.5f, 0f), new Vector2(0f, -10f), new Vector2(190f, 3f), null, UiKit.Gold).rectTransform; _hold01.localScale = new Vector3(0f, 1f, 1f);
        }

        // ==================== PLAYING ====================
        public void Play(CutsceneId id, Action done) => Begin(StoryFilms.For(id, this), done, id == CutsceneId.Intro, false);

        /// <summary>A short look at a voice that came home. Shot around the real cat, right where it stands.</summary>
        public void PlayVoice(NoteId note, SamuraiCatController cat, Action done) => Begin(StoryFilms.VoiceComesHome(this, note, cat), done, false, true);

        private void Begin(IEnumerator<float> film, Action done, bool leavesScene, bool inWorld)
        {
            if (IsPlaying) { done?.Invoke(); return; }
            Time.timeScale = 1f; _film = film; _done = done; _leaves = leavesScene; _inWorld = inWorld; _clock = _next = _hold = 0f; _stale = GameInput.SkipHeld; _hintTime = 3.2f; _barsTo = 1f; _tweens.Clear(); _shake = 0f; _sharp = null;
            Cam = Camera.main; _homePos = Cam.transform.position; _homeRot = Cam.transform.rotation; _homeFov = Cam.fieldOfView; _camLive = false;
            _gameCamera = Cam.GetComponent<OriFollowCamera>(); if (_gameCamera == null) _gameCamera = Cam.GetComponent<TitleCamera>(); if (_gameCamera != null) _gameCamera.enabled = false;
            _backdrop = FindAnyObjectByType<ParallaxBackdropRig>(); SetGrade(0f, 0f); if (_dof != null) _dof.active = false; _volume.weight = 1f;
            if (inWorld) return;
            var gm = GameManager.Instance; Hide(gm.Player); Hide(gm.Boss);
        }

        private void Hide(Component who)
        {
            if (who == null) return;
            foreach (var r in who.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; _hidden.Add(r); }
            foreach (var l in who.GetComponentsInChildren<Light>()) if (l.enabled) { l.enabled = false; _hiddenLights.Add(l); }
        }

        private void Finish()
        {
            _film = null; _closing = false; if (voice != null) voice.gameObject.SetActive(false); _tweens.Clear(); _line.text = _title.text = _titleSub.text = _credits.text = string.Empty; _hint.alpha = 0f; _barsTo = 0f;
            var music = ArpeggioMusicManager.Instance; var done = _done; _done = null;
            if (_leaves) { music?.FilmMix(1.5f, 0f, 0f, 0f, 0f, 0f); done?.Invoke(); return; } // stays black until the next scene
            music?.EndFilm(); Hush.Clear(); _volume.weight = 0f; if (_dof != null) _dof.active = false;
            foreach (var r in _hidden) if (r != null) r.enabled = true; foreach (var l in _hiddenLights) if (l != null) l.enabled = true; _hidden.Clear(); _hiddenLights.Clear();
            if (!_inWorld)
            {
                foreach (var s in sets) if (!s.AlwaysOn) s.gameObject.SetActive(false);
                Set = null; _backdrop?.EndFilm(); AtmosphereManager.Instance?.SetFilmLight(null); Cam.transform.SetPositionAndRotation(_homePos, _homeRot);
            }
            if (_inWorld) { var m = GameManager.Instance.Player.GetComponent<CharacterMotion>(); m.act = CharacterMotion.Act.None; if (m.weapon != null) m.weapon.gameObject.SetActive(true); }
            Cam.fieldOfView = _homeFov; if (_gameCamera != null) { _gameCamera.enabled = true; if (!_inWorld) (_gameCamera as OriFollowCamera)?.SnapImmediate(); }
            if (!_inWorld || _blackNow > 0f) FadeTo(0f, 0.7f);
            done?.Invoke();
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f); if (StoryPause.Holds) return;
            if (_film != null)
            {
                _clock += dt; ReadSkip();
                while (_film != null && !_closing && _clock >= _next - 0.0001f)
                {
                    if (_film.MoveNext()) _next += Mathf.Max(0f, _film.Current); else { Finish(); break; }
                }
            }
            for (int i = 0; i < _tweens.Count; i++) { var t = _tweens[i]; t.age += dt; t.step(Mathf.Clamp01(t.age / t.length)); if (_tweens.Count <= i || _tweens[i] != t) break; }
            _tweens.RemoveAll(t => t.cut || t.age >= t.length);
            DrawScreen(dt);
        }

        private void ReadSkip()
        {
            bool held = GameInput.SkipHeld; if (_stale) { _stale = held; held = false; } if (GameInput.AnyDown) _hintTime = 2.6f;
            _hold = held ? _hold + Time.unscaledDeltaTime / 0.9f : 0f; if (held) _hintTime = Mathf.Max(_hintTime, 0.6f);
            if (_hold >= 1f) SkipNow();
        }

        public void SkipNow()
        {
            if (_film == null || _closing) return;
            _closing = true; _hintTime = 0f; ArpeggioMusicManager.Instance?.SetWind(0f); if (_inWorld) { Finish(); return; }
            _tweens.Clear(); FadeTo(1f, 0.45f); Over(0.5f, k => { if (k >= 1f) Finish(); });
        }

        private void LateUpdate()
        {
            if (_film == null || StoryPause.Holds) return;
            if (_camLive)
            {
                _camAge += Time.deltaTime; float k = Mathf.Clamp01(_camAge / _camLength); if (!_even) k = k * k * (3f - 2f * k);
                float n = Time.time; Vector3 breath = new Vector3(Mathf.PerlinNoise(n * 0.23f, 0f) - 0.5f, Mathf.PerlinNoise(0f, n * 0.27f) - 0.5f, 0f) * 0.07f;
                if (_shake > 0f) { _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 0.35f); if (GameSettings.Shake) breath += (Vector3)UnityEngine.Random.insideUnitCircle * _shake; }
                Vector3 pos = Vector3.Lerp(_p0, _p1, k) + breath, look = Vector3.Lerp(_l0, _l1, k);
                Cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up)); Cam.fieldOfView = Mathf.Lerp(_f0, _f1, k);
            }
            if (_dof != null && _dof.active && _sharp != null) { float far = Mathf.Max(0.6f, Vector3.Dot(_sharp() - Cam.transform.position, Cam.transform.forward)); _dof.focusDistance.value = far; _dof.focalLength.value = Mathf.Min(_lensLength, Mathf.Sqrt(720f * far)); } // stronger than this and the renderer blurs the actor too
            Hush.Apply();
        }

        private void DrawScreen(float dt)
        {
            _bars = Mathf.MoveTowards(_bars, _barsTo, dt * 1.6f); var size = _canvas.rect.size; float h = size.y * Mathf.Max(0f, 1f - size.x / size.y / 2.39f) * 0.5f * UiKit.Ease(_bars);
            _top.sizeDelta = _bottom.sizeDelta = new Vector2(0f, h);
            _black.color = new Color(_blackColor.r, _blackColor.g, _blackColor.b, _blackNow);
            if (_lineLength > 0f) { _lineAge += dt; float a = UiKit.Ease(_lineAge / 0.45f) * UiKit.Ease((_lineLength - _lineAge) / 0.40f); _lineFade.alpha = a; if (_lineAge >= _lineLength) { _lineLength = 0f; _line.text = string.Empty; } }
            _hintTime -= dt; _hint.alpha = Mathf.MoveTowards(_hint.alpha, _film != null && _hintTime > 0f ? 0.85f : 0f, dt * 3f); _hold01.localScale = new Vector3(Mathf.Clamp01(_hold), 1f, 1f);
        }

        // ==================== WORDS OF THE FILM LANGUAGE ====================
        /// <summary>Moves to another location. Positions in later shots are measured from it.</summary>
        public CinemaSet Go(string id)
        {
            foreach (var s in sets)
            {
                if (s.Id != id) { if (!s.AlwaysOn) s.gameObject.SetActive(false); continue; }
                Set = s; s.gameObject.SetActive(true);
            }
            if (Set == null || Set.Id != id) { Debug.LogError($"[CinemaDirector] No set called {id}"); return Set; }
            _backdrop?.BeginFilm(Set.Painting, Set.Tint, Set.Mirror, Set.transform.position); AtmosphereManager.Instance?.SetFilmLight(Set.Mood); return Set;
        }

        /// <summary>Camera from p0 (looking at l0) to p1 (looking at l1).</summary>
        public void Shot(float seconds, Vector3 p0, Vector3 l0, Vector3 p1, Vector3 l1, float fov, float fovEnd = -1f, bool even = false)
        {
            Vector3 o = Set != null && !_inWorld ? Set.transform.position : Vector3.zero; _p0 = o + p0; _l0 = o + l0; _p1 = o + p1; _l1 = o + l1; _f0 = fov; _f1 = fovEnd < 0f ? fov : fovEnd; _camLength = Mathf.Max(0.01f, seconds); _camAge = 0f; _even = even; _camLive = true;
        }

        public Tween0 Over(float seconds, Action<float> step) { var t = new Tween { length = Mathf.Max(0.01f, seconds), step = step }; _tweens.Add(t); return new Tween0(() => t.cut = true); }
        public readonly struct Tween0 { private readonly Action _stop; public Tween0(Action stop) => _stop = stop; public void Stop() => _stop?.Invoke(); }

        public void Say(string words, float seconds) { _line.text = UiKit.Shine(words); _lineAge = 0f; _lineLength = seconds; _lineFade.alpha = 0f; }

        public void Title(string big, string small, float seconds)
        {
            _title.text = big; _titleSub.text = UiKit.Shine(small);
            Over(seconds, k => { float s = k * seconds, a = UiKit.Ease(s / 0.8f) * UiKit.Ease((seconds - s) / 0.7f); _titleFade.alpha = _subFade.alpha = a; _title.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.03f, k); if (k >= 1f) _title.text = _titleSub.text = string.Empty; });
        }

        public void Credits(string words, float seconds)
        {
            _credits.text = UiKit.Shine(words); float tall = _credits.preferredHeight, screen = _canvas.rect.height;
            Over(seconds, k => { _credits.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-screen * 0.5f - tall * 0.5f, screen * 0.5f + tall * 0.5f, k)); if (k >= 1f) _credits.text = string.Empty; });
        }

        public void FadeTo(float black, float seconds) { _blackColor = Color.black; float from = _blackNow; if (seconds <= 0f) { _blackNow = black; return; } Over(seconds, k => _blackNow = Mathf.Lerp(from, black, k)); }
        public void Flash(Color c, float seconds) { _blackColor = c; _blackNow = c.a; Over(seconds, k => { _blackNow = c.a * (1f - UiKit.Ease(k)); if (k >= 1f) _blackColor = Color.black; }); }
        public void Shake(float power) { _shake = power; GameInput.Rumble(power * 3f, power * 2f, 0.35f); }

        /// <summary>Lens blur. Length 0 = everything sharp.</summary>
        public void Focus(Func<Vector3> sharp, float length = 85f) { _sharp = sharp; if (_dof == null) return; _dof.active = length > 0f; _lensLength = length; }
        public void SetGrade(float exposure, float saturation) { if (_grade == null) return; _grade.postExposure.value = 0.06f + exposure; _grade.saturation.value = 12f + saturation; }
    }
}
