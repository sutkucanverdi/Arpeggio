using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// What the player sees while playing: life, energy, skills, voices, echoes, the guiding line at the top,
    /// quest news, region titles and the Guardian's bar. Builds itself.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the camera, so the key sits still above the cat
    public class OriHudUI : MonoBehaviour
    {
        private const int MaxCells = 10; private const float LineY = -150f; // where the guiding line stands: below the edge of the screen, where the eye is
        private CanvasGroup _group, _topGroup, _zoneGroup, _questGroup;
        private readonly Image[] _ring = new Image[4], _glyph = new Image[4], _voice = new Image[5]; private RectTransform _badge, _face; private KotoStrings _strings; private Image _badgeGlow; private float _hop;
        /// <summary>One bead of Life or Energy. It jumps when it fills and bursts when it is lost.</summary>
        private class Cell
        {
            public RectTransform root; private Image _fill, _flash, _burst; private Color _color; private bool _on; private float _pop, _lost, _level;
            public Cell(string name, Transform parent, Vector2 size, Color color, Sprite full, Sprite empty)
            {
                _color = color; Vector2 mid = new Vector2(0.5f, 0.5f), s = size, round = Vector2.one * size.y; root = UiKit.Box(name, parent, new Vector2(0f, 1f), Vector2.zero, s); root.pivot = new Vector2(0.5f, 0.94f);
                _flash = UiKit.Picture("Flash", root, mid, Vector2.zero, round * 2.1f, ProceduralUiIcons.SoftGlow, Color.clear); UiKit.Picture("Out", root, mid, Vector2.zero, s, empty, new Color(0.66f, 0.68f, 0.86f, 0.92f)); _fill = UiKit.Picture("Light", root, mid, Vector2.zero, s, full, color);
                _burst = UiKit.Picture("Burst", root, mid, Vector2.zero, round, ProceduralUiIcons.SoundRing, Color.clear);
            }
            public void Set(bool on, bool silent) { if (on == _on) return; _on = on; if (silent) _level = on ? 1f : 0f; else if (on) _pop = 1f; else _lost = 1f; }
            public void Tick(float dt, float beat, Vector2 at, float swing)
            {
                _level = Mathf.MoveTowards(_level, _on ? 1f : 0f, dt * 7f); _pop = Mathf.MoveTowards(_pop, 0f, dt * 3.2f); _lost = Mathf.MoveTowards(_lost, 0f, dt * 2.6f);
                var c = Color.Lerp(_color, Color.white, Mathf.Max(_pop, _lost) * 0.7f); c.a = _level; _fill.color = c; _fill.rectTransform.localScale = Vector3.one * (1f + 0.30f * _pop + 0.10f * beat); root.anchoredPosition = at;
                c = _color; c.a = Mathf.Max(0.09f * _level, Mathf.Max(_pop * 0.75f, beat * 0.6f)); _flash.color = c; c = Color.Lerp(_color, Color.white, 0.6f); c.a = _lost * 0.95f; _burst.color = c; _burst.rectTransform.localScale = Vector3.one * (0.6f + 1.7f * (1f - _lost)); root.localRotation = Quaternion.Euler(0f, 0f, swing + Mathf.Sin(_lost * 30f) * _lost * 22f);
            }
        }
        private readonly Cell[] _life = new Cell[MaxCells], _energy = new Cell[MaxCells]; private Image _pain; private float _painNow, _bossShown = 1f, _bossPop, _bossHold; private int _lifeWas = -1, _energyWas = -1;
        private GameObject _boss; private RectTransform _bossBar; private Image _bossFill, _bossGhost, _bossTip, _bossLineBand, _toastBand, _topBand; private readonly Image[] _armor = new Image[2]; private KeyLine _bossLine, _toast; private Text _echo, _zoneTitle, _zoneLine, _questKind, _questTitle, _questGoal;
        private Image _echoOrb; private KeyLine _top, _catKey; private RectTransform _catKeyRt, _questRt;
        private string _prompt = "", _hint = ""; private CanvasGroup _toastFade; private float _toastTime, _zoneAge = 99f, _questAge = 99f, _echoShown, _echoPulse, _calm = 1f;

        private const float QuestX = -346f; private readonly Image[] _spark = new Image[26]; private Image _questFlash, _questRule, _questSweep; private float _dread;
        private static readonly NoteId[] Scale = { NoteId.Do, NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La };
        private static readonly Color Life = new Color(1f, 0.66f, 0.32f), Energy = new Color(0.40f, 0.86f, 1f);

        private void Awake()
        {
            _group = gameObject.AddComponent<CanvasGroup>(); _group.blocksRaycasts = false;
            Vector2 bot = new Vector2(0.5f, 0f), top = new Vector2(0.5f, 1f), tl = new Vector2(0f, 1f), tr = new Vector2(1f, 1f);
            var pain = UiKit.Fill("Pain", transform); pain.offsetMin = Vector2.one * -20f; pain.offsetMax = Vector2.one * 20f; _pain = pain.gameObject.AddComponent<Image>(); _pain.sprite = ProceduralUiIcons.Vignette; _pain.raycastTarget = false; _pain.color = Color.clear;
            // The cat's crest. Two koto strings run out of it: lanterns of life hang on the first, stones of energy on the second.
            UiKit.Picture("Shade", transform, tl, new Vector2(230f, -110f), new Vector2(1000f, 460f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0f, 0.05f, 0.62f)).transform.SetAsFirstSibling();
            _strings = UiKit.Box("Strings", transform, tl, Vector2.zero, Vector2.zero).gameObject.AddComponent<KotoStrings>(); _strings.raycastTarget = false;
            for (int i = 0; i < MaxCells; i++)
            {
                _energy[i] = new Cell("Energy", transform, new Vector2(44f, 58f), Energy, ProceduralUiIcons.Gem, ProceduralUiIcons.GemOut);
                _life[i] = new Cell("Life", transform, new Vector2(66f, 76f), Life, ProceduralUiIcons.Lantern, ProceduralUiIcons.LanternOut);
            }
            Vector2 mid2 = new Vector2(0.5f, 0.5f); _badge = UiKit.Box("Crest", transform, tl, Crest, Vector2.one * 176f);
            _badgeGlow = UiKit.Picture("Glow", _badge, mid2, Vector2.zero, Vector2.one * 300f, ProceduralUiIcons.SoftGlow, new Color(1f, 0.60f, 0.30f, 0.35f)); UiKit.Picture("Back", _badge, mid2, Vector2.zero, Vector2.one * 154f, ProceduralUiIcons.Disc, new Color(0.10f, 0.08f, 0.22f, 0.96f)); UiKit.Picture("Moon", _badge, mid2, new Vector2(16f, 14f), Vector2.one * 170f, ProceduralUiIcons.SoftGlow, new Color(0.66f, 0.56f, 1f, 0.50f));
            UiKit.Picture("Rim", _badge, mid2, Vector2.zero, Vector2.one * 176f, ProceduralUiIcons.RingGold, new Color(1f, 0.80f, 0.42f)); var face = Resources.Load<Texture2D>("Ui/Portrait_KuroNeko"); _face = UiKit.Fill("Face", _badge); var raw = _face.gameObject.AddComponent<RawImage>(); raw.texture = face; raw.raycastTarget = false; raw.enabled = face != null;
            for (int i = 0; i < 5; i++) { float a = (212f + i * 29f) * Mathf.Deg2Rad; Vector2 at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 82f; UiKit.Picture("VoiceBack", _badge, mid2, at, Vector2.one * 33f, ProceduralUiIcons.Disc, new Color(0.10f, 0.07f, 0.18f, 0.98f)); UiKit.Picture("VoiceRim", _badge, mid2, at, Vector2.one * 37f, ProceduralUiIcons.RingGold, new Color(0.96f, 0.76f, 0.42f)); _voice[i] = UiKit.Picture("Voice", _badge, mid2, at, new Vector2(21f, 22f), ProceduralUiIcons.NoteGlyph, UiKit.Gold); }
            Sprite[] g = { ProceduralUiIcons.SlashGlyph, ProceduralUiIcons.DashGlyph, ProceduralUiIcons.ArcGlyph, ProceduralUiIcons.SmashGlyph };
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = new Vector2(226f + i * 56f, -212f); UiKit.Picture("SkillBack", transform, tl, at, Vector2.one * 46f, ProceduralUiIcons.Disc, new Color(0.09f, 0.08f, 0.20f, 0.90f)); _ring[i] = UiKit.Picture("Skill", transform, tl, at, Vector2.one * 52f, ProceduralUiIcons.RingGold, Color.white); _glyph[i] = UiKit.Picture("Glyph", _ring[i].transform, mid2, Vector2.zero, Vector2.one * 28f, g[i], Color.white);
            }

            UiKit.Picture("EchoGlow", transform, tr, new Vector2(-84f, -58f), Vector2.one * 128f, ProceduralUiIcons.SoftGlow, new Color(1f, 0.52f, 0.12f, 0.55f));
            _echoOrb = UiKit.Picture("EchoOrb", transform, tr, new Vector2(-84f, -58f), Vector2.one * 54f, ProceduralUiIcons.EchoGlyph, new Color(1f, 0.74f, 0.30f));
            _echo = UiKit.Label("EchoCount", transform, tr, new Vector2(-84f, -108f), new Vector2(160f, 36f), "0", 30, UiKit.Gold);

            // Guiding line, top center
            var line = UiKit.Box("TopLine", transform, top, new Vector2(0f, LineY), new Vector2(1500f, 90f)); _topGroup = line.gameObject.AddComponent<CanvasGroup>(); _topGroup.alpha = 0f;
            _topBand = UiKit.Picture("Band", line, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 150f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.02f, 0.93f));
            _top = UiKit.Box("Line", line, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject.AddComponent<KeyLine>();
            _catKeyRt = UiKit.Box("CatKey", transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); _catKey = _catKeyRt.gameObject.AddComponent<KeyLine>(); _catKey.KeysOnly = true;
            _toastBand = UiKit.Picture("ToastBand", transform, top, new Vector2(0f, LineY - 84f), new Vector2(1300f, 120f), ProceduralUiIcons.SoftGlow, Color.clear);
            _toast = UiKit.Box("Toast", transform, top, new Vector2(0f, LineY - 84f), Vector2.zero).gameObject.AddComponent<KeyLine>(); _toastFade = _toast.gameObject.AddComponent<CanvasGroup>(); _toastFade.alpha = 0f;

            // Region title
            var z = UiKit.Box("ZoneTitle", transform, new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(1400f, 200f)); _zoneGroup = z.gameObject.AddComponent<CanvasGroup>(); _zoneGroup.alpha = 0f;
            UiKit.Picture("Band", z, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 330f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.03f, 0.62f));
            _zoneTitle = UiKit.Label("Name", z, new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(1400f, 90f), "", 66, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            UiKit.Picture("Rule", z, new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(420f, 3f), ProceduralUiIcons.SoftGlow, new Color(1f, 0.82f, 0.50f));
            _zoneLine = UiKit.Label("Line", z, new Vector2(0.5f, 0.5f), new Vector2(0f, -58f), new Vector2(1300f, 40f), "", 28, new Color(0.96f, 0.90f, 0.86f));

            // Quest news: no box, only words that slide in from the side in a shower of light
            Vector2 mr = new Vector2(1f, 0.5f), qm = new Vector2(0.5f, 0.5f); _questRt = UiKit.Box("QuestNews", transform, new Vector2(1f, 0.70f), new Vector2(QuestX, 0f), new Vector2(600f, 180f)); _questGroup = _questRt.gameObject.AddComponent<CanvasGroup>(); _questGroup.alpha = 0f;
            UiKit.Picture("Shade", _questRt, qm, new Vector2(70f, 0f), new Vector2(980f, 330f), ProceduralUiIcons.SoftGlow, new Color(0.03f, 0.01f, 0.09f, 0.50f));
            _questFlash = UiKit.Picture("Flash", _questRt, qm, new Vector2(90f, 8f), new Vector2(820f, 300f), ProceduralUiIcons.SoftGlow, Color.clear);
            _questRule = UiKit.Picture("Rule", _questRt, mr, new Vector2(0f, -17f), new Vector2(10f, 7f), ProceduralUiIcons.Streak, new Color(1f, 0.82f, 0.46f)); _questRule.rectTransform.pivot = mr;
            _questKind = UiKit.Label("Kind", _questRt, qm, new Vector2(0f, 60f), new Vector2(600f, 34f), "", 27, UiKit.Gold, TextAnchor.MiddleRight);
            _questTitle = UiKit.Label("Title", _questRt, qm, new Vector2(0f, 16f), new Vector2(600f, 54f), "", 44, UiKit.Ivory, TextAnchor.MiddleRight, true);
            _questGoal = UiKit.Label("Goal", _questRt, qm, new Vector2(0f, -54f), new Vector2(600f, 70f), "", 28, UiKit.Ivory, TextAnchor.UpperRight);
            foreach (var (t, small) in new[] { (_questTitle, 28), (_questGoal, 21) }) { t.resizeTextForBestFit = true; t.resizeTextMinSize = small; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; }
            foreach (var t in new[] { _questKind, _questTitle, _questGoal }) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.03f, 0f, 0.07f, 0.62f); o.effectDistance = new Vector2(1.5f, -1.5f); }
            _questSweep = UiKit.Picture("Sweep", _questRt, qm, Vector2.zero, new Vector2(190f, 96f), ProceduralUiIcons.SoftGlow, Color.clear);
            for (int i = 0; i < _spark.Length; i++) _spark[i] = UiKit.Picture("Spark", _questRt, qm, Vector2.zero, Vector2.one * 34f, i % 5 == 4 ? ProceduralUiIcons.NoteGlyph : ProceduralUiIcons.Star, Color.clear);

            // Guardian
            var boss = UiKit.Box("Boss", transform, top, new Vector2(0f, -62f), new Vector2(760f, 90f)); _boss = boss.gameObject;
            UiKit.Picture("Band", boss, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(1500f, 300f), ProceduralUiIcons.SoftGlow, new Color(0.02f, 0f, 0.05f, 0.94f));
            UiKit.Label("BossName", boss, new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(760f, 46f), "Guardian of Silence", 38, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            var mid = new Vector2(0.5f, 0.5f); _bossBar = UiKit.Box("Bar", boss, mid, new Vector2(0f, -10f), new Vector2(708f, 26f));
            UiKit.Picture("Frame", _bossBar, mid, Vector2.zero, new Vector2(708f, 26f), ProceduralUiIcons.Pill(708, 26, true), new Color(1f, 0.90f, 0.78f));
            _bossGhost = BossFill("Ghost", new Color(1f, 0.92f, 0.78f, 0.90f)); _bossFill = BossFill("Fill", new Color(0.86f, 0.36f, 0.94f));
            _bossTip = UiKit.Picture("Tip", _bossBar, mid, Vector2.zero, new Vector2(30f, 54f), ProceduralUiIcons.SoftGlow, Color.clear);
            UiKit.Picture("Half", _bossBar, mid, Vector2.zero, new Vector2(16f, 34f), ProceduralUiIcons.Diamond, new Color(1f, 0.90f, 0.66f));
            for (int i = 0; i < 2; i++) _armor[i] = UiKit.Picture("Armor", boss, new Vector2(0.5f, 0.5f), new Vector2((i * 2 - 1) * 376f, -10f), Vector2.one * 50f, ProceduralUiIcons.Cell, new Color(0.80f, 0.56f, 1f));
            _bossLineBand = UiKit.Picture("LineBand", boss, new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(900f, 96f), ProceduralUiIcons.SoftGlow, new Color(0.02f, 0f, 0.05f, 1f));
            _bossLine = UiKit.Box("Line", boss, new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), Vector2.zero).gameObject.AddComponent<KeyLine>(); _boss.SetActive(false);
        }

        private static readonly Vector2 Crest = new Vector2(122f, -122f); private const float LifeY = -58f, EnergyY = -146f;

        /// <summary>Two strings that really swing: a blow plucks the upper one, spending energy the lower one.</summary>
        public class KotoStrings : MaskableGraphic
        {
            public float LifeEnd = 480f, EnergyEnd = 430f; private float _a, _b;
            public void Pluck(bool life, float how) { if (life) _a = Mathf.Max(_a, how); else _b = Mathf.Max(_b, how); }
            private float Sway(float u, float amp, float speed) => Mathf.Sin(u * Mathf.PI) * (amp * 11f * Mathf.Sin(Time.unscaledTime * speed) + 1.2f * Mathf.Sin(Time.unscaledTime * 1.6f + u * 5f)) - Mathf.Sin(u * Mathf.PI) * 7f;
            public Vector2 At(bool life, float x) { float x0 = 186f, x1 = life ? LifeEnd : EnergyEnd, u = Mathf.InverseLerp(x0, x1, x); return new Vector2(x, (life ? LifeY + 14f : EnergyY + 12f) + Sway(u, life ? _a : _b, life ? 46f : 60f)); }
            private void Update() { _a = Mathf.MoveTowards(_a, 0f, Time.unscaledDeltaTime * 1.5f); _b = Mathf.MoveTowards(_b, 0f, Time.unscaledDeltaTime * 2.2f); SetVerticesDirty(); }
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear(); foreach (bool life in new[] { true, false }) for (int pass = 0; pass < 2; pass++)
                {
                    float x0 = 186f, x1 = life ? LifeEnd : EnergyEnd, w = pass == 0 ? 3.4f : 1.1f; Color c = pass == 0 ? new Color(0.05f, 0.02f, 0.08f, 0.55f) : life ? new Color(1f, 0.84f, 0.56f) : new Color(0.74f, 0.94f, 1f); const int n = 26; int s = vh.currentVertCount;
                    for (int i = 0; i <= n; i++) { float u = i / (float)n; var p = At(life, Mathf.Lerp(x0, x1, u)); c.a = (pass == 0 ? 0.55f : 1f) * Mathf.Clamp01((1f - u) * 7f); vh.AddVert(p + Vector2.up * w, c, Vector2.zero); vh.AddVert(p + Vector2.down * w, c, Vector2.zero); if (i > 0) { int k = s + i * 2; vh.AddTriangle(k - 2, k, k + 1); vh.AddTriangle(k - 2, k + 1, k - 1); } }
                }
            }
        }

        /// <summary>Hangs every lantern and stone on its string.</summary>
        private void Hang(float dt, float beat)
        {
            var cat = GameManager.Instance.Player; int lives = cat != null ? cat.MaxLifeCells : 5, stones = cat != null ? cat.MaxEnergyCells : 5; float ls = Mathf.Min(56f, 420f / Mathf.Max(1, lives - 1)), es = Mathf.Min(44f, 370f / Mathf.Max(1, stones - 1)), t = Time.unscaledTime;
            _strings.LifeEnd = 236f + (lives - 1) * ls + 54f; _strings.EnergyEnd = 226f + (stones - 1) * es + 46f;
            for (int i = 0; i < MaxCells; i++) { _life[i].Tick(dt, i == 0 ? beat : 0f, _strings.At(true, 236f + i * ls), Mathf.Sin(t * 1.5f + i * 0.9f) * 3.2f); _energy[i].Tick(dt, 0f, _strings.At(false, 226f + i * es), Mathf.Sin(t * 1.9f + i * 1.3f) * 2.6f); }
            _hop = Mathf.MoveTowards(_hop, 0f, dt * 2.2f); _badge.anchoredPosition = Crest + new Vector2(Mathf.Sin(t * 58f), Mathf.Cos(t * 47f)) * (_hop * 8f); _face.localScale = Vector3.one * (1f + 0.05f * beat + 0.06f * _hop); _badgeGlow.color = new Color(1f, Mathf.Lerp(0.60f, 0.16f, Mathf.Max(beat, _hop)), 0.26f, 0.30f + 0.55f * Mathf.Max(beat, _hop));
        }

        private Image BossFill(string n, Color c) { var i = UiKit.Picture(n, _bossBar, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(692f, 12f), ProceduralUiIcons.Pill(692, 12, false), c); i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; return i; }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null) { gm.OnStateChanged += Refresh; gm.OnSubtleToast += Toast; gm.OnPromptChanged += Prompt; gm.OnHintChanged += Hint; gm.OnZoneTitle += Zone; _group.alpha = gm.IsGameplayActive ? 1f : 0f; }
            Quests.OnChanged += QuestNews; GameInput.OnDeviceChanged += Refresh; _echoShown = ArpeggioSession.Echoes; Refresh();
        }

        private void OnDestroy()
        {
            var gm = GameManager.Instance; Quests.OnChanged -= QuestNews; GameInput.OnDeviceChanged -= Refresh;
            if (gm != null) { gm.OnStateChanged -= Refresh; gm.OnSubtleToast -= Toast; gm.OnPromptChanged -= Prompt; gm.OnHintChanged -= Hint; gm.OnZoneTitle -= Zone; }
        }

        private void Prompt(string s) { _prompt = s ?? ""; Guide(); }
        private void Hint(string s) { _hint = s ?? ""; Guide(); }
        private void Guide() { if (_top == null) return; string s = _prompt.Length > 0 ? _prompt : _hint; if (s.Length > 0) { _top.Set(s, 36, UiKit.Ivory); if (_top.Width > 1240f) _top.Set(s, Mathf.FloorToInt(36f * 1240f / _top.Width), UiKit.Ivory); _top.transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(Mathf.Max(0f, 560f - (960f - _top.Width * 0.5f)), LineY); _topBand.rectTransform.sizeDelta = new Vector2(_top.Width * 1.5f + 260f, 170f); } _catKey.Set(_prompt, 24, UiKit.Ivory); }
        private void Toast(string s, float t) { _toast.Set(s, 28, new Color(1f, 0.93f, 0.78f)); _toastTime = t; _toastBand.rectTransform.sizeDelta = new Vector2(_toast.Width * 1.5f + 200f, 120f); }
        /// <summary>How much of a region's name is on screen right now.</summary>
        public float TitleShown => _zoneGroup.alpha;
        private void Zone(string a, string b) { _zoneTitle.text = a; _zoneLine.text = b; _zoneAge = 0f; }

        // The road's next step: when it changes, after coming back to a saved journey, and for whoever stands still and wonders.
        private string _road = ""; private float _roadCheck, _still, _sinceRoad = 99f; private Vector3 _stood;
        private void Road(GameManager gm, float dt)
        {
            if (!gm.IsGameplayActive || gm.SceneRole != ArpeggioSceneRole.MountainSanctuary || gm.Player == null) return;
            _sinceRoad += dt; var at = gm.Player.transform.position; if ((at - _stood).sqrMagnitude > 0.25f) { _stood = at; _still = 0f; } else _still += dt;
            if ((_roadCheck -= dt) > 0f || _questAge < 6.5f || _zoneAge < 5f || _prompt.Length > 0) return; _roadCheck = 0.5f;
            var m = Quests.Main(); bool news = m.goal != _road; if (!news && !(_still > 12f && _sinceRoad > 40f)) return;
            _road = m.goal; _sinceRoad = 0f; _questKind.text = "THE ROAD"; _questTitle.text = m.title; _questGoal.text = UiKit.Shine(m.goal); _questAge = 0f;
        }

        /// <summary>The news slides in from the right and swings to a stop, light runs over the words and sparks fly off; then it is quiet until it leaves.</summary>
        private void QuestLight()
        {
            float a = _questAge; if (a > 6.2f) { _questGroup.alpha = 0f; return; }
            float u = Mathf.Clamp01(a / 0.62f) - 1f, come = 1f + 2.2f * u * u * u + 1.2f * u * u, go = UiKit.Ease((a - 5.2f) / 0.6f); // a little too far, and back
            _questGroup.alpha = UiKit.Ease(a / 0.25f) * (1f - go) * _calm; _questRt.anchoredPosition = new Vector2(QuestX + (1f - come) * 720f + go * 260f, 0f);
            _questFlash.color = new Color(1f, 0.88f, 0.56f, 0.62f * UiKit.Ease(a / 0.30f) * Mathf.Exp(-Mathf.Max(0f, a - 0.35f) * 2.6f));
            _questRule.rectTransform.sizeDelta = new Vector2(620f * UiKit.Ease((a - 0.35f) / 0.6f), 7f); float w = Mathf.Clamp01((a - 0.45f) / 0.75f); _questSweep.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(320f, 320f - Mathf.Min(600f, _questTitle.preferredWidth + 60f), w), 16f); _questSweep.color = new Color(1f, 0.95f, 0.78f, 0.55f * Mathf.Sin(w * Mathf.PI));
            for (int i = 0; i < _spark.Length; i++)
            {
                float r1 = Mathf.Repeat(i * 0.618f, 1f), r2 = Mathf.Repeat(i * 0.377f + 0.21f, 1f), t = (a - 0.22f - r1 * 0.55f) / (0.8f + r2 * 0.7f); if (t <= 0f || t >= 1f) { if (_spark[i].enabled) _spark[i].enabled = false; continue; }
                _spark[i].enabled = true; float ang = (r2 * 2f - 1f) * 1.2f + (i % 2 == 0 ? Mathf.PI * 0.5f : -Mathf.PI * 0.5f), far = (70f + 90f * r1) * (1f - (1f - t) * (1f - t)); var rt = _spark[i].rectTransform;
                rt.anchoredPosition = new Vector2(290f - 540f * Mathf.Repeat(i * 0.731f, 1f) + Mathf.Cos(ang) * far, 8f + Mathf.Sin(ang) * far - 46f * t * t); rt.localScale = Vector3.one * ((0.7f + 1.1f * r2) * (1f - t * 0.6f)); rt.localRotation = Quaternion.Euler(0f, 0f, i % 5 == 4 ? 14f * Mathf.Sin(a * 5f + i) : a * 120f + i * 40f);
                var c = i % 3 == 0 ? Color.white : new Color(1f, 0.80f, 0.40f); c.a = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f)); _spark[i].color = c;
            }
        }

        private void QuestNews(Quest q, string kind)
        {
            bool done = kind == "Quest complete", fresh = kind == "New quest";
            _questKind.text = done ? "QUEST COMPLETE" : fresh ? "NEW QUEST" : "QUEST"; _questTitle.text = q.title;
            _questGoal.text = done ? UiKit.Shine($"*+{q.echoes}* echoes" + (string.IsNullOrEmpty(q.bonusText) ? "" : $"      *{q.bonusText}*")) : UiKit.Shine(fresh ? Quests.GoalText(q) : kind);
            _questAge = 0f; Refresh();
        }

        private void Update()
        {
            var gm = GameManager.Instance; if (gm == null) return; float dt = Time.unscaledDeltaTime;
            _group.alpha = Mathf.MoveTowards(_group.alpha, gm.IsGameplayActive && !(SummitConcert.Instance != null && SummitConcert.Instance.Shown) ? 1f : 0f, dt * 5f);
            _calm = Mathf.MoveTowards(_calm, gm.Player != null && gm.Player.Listening ? 0f : 1f, dt * 4f); // while a voice sings, words wait
            _topGroup.alpha = Mathf.MoveTowards(_topGroup.alpha, _calm > 0.99f && (_prompt.Length > 0 || _hint.Length > 0) && !_boss.activeSelf ? 1f : 0f, dt * 6f);
            if (_toastTime > 0f) _toastTime -= dt; float ta = Mathf.Clamp01(_toastTime / 0.5f) * _calm; _toastFade.alpha = ta; _toastBand.color = new Color(0f, 0f, 0.03f, 0.80f * ta); // the group also fades the gold words
            // Down to the last bead: it beats like a heart, and so does the edge of the screen.
            var cat = gm.Player; bool last = cat != null && cat.LifeCells == 1 && cat.MaxLifeCells > 1; float h = Time.unscaledTime % 0.75f, beat = last ? Mathf.Exp(-h * 9f) + 0.6f * (h > 0.19f ? Mathf.Exp(-(h - 0.19f) * 9f) : 0f) : 0f;
            Hang(dt, beat);
            _painNow = Mathf.MoveTowards(_painNow, 0f, dt * 2.2f); _dread = Mathf.MoveTowards(_dread, SpiritChaser.Hunting ? 1f : 0f, dt * 1.4f); // the dragon hunts: a faint red breathes in from the edges
            _pain.color = new Color(0.96f, 0.10f, 0.24f, Mathf.Max(_painNow * 0.34f, last ? 0.05f + 0.10f * beat : 0f, UiKit.Ease(_dread) * (0.30f + 0.08f * Mathf.Sin(Time.unscaledTime * 3.2f)))); _pain.enabled = _pain.color.a > 0.004f;
            if (_boss.activeSelf && gm.Boss != null)
            {
                float want = (float)gm.Boss.CurrentHp / Mathf.Max(1, gm.Boss.MaxHp); if (want < _bossShown - 0.0005f && _bossPop <= 0.4f) { _bossPop = 1f; _bossHold = 0.35f; } if (want > _bossShown) _bossGhost.fillAmount = want;
                _bossShown = want > _bossShown ? want : Mathf.MoveTowards(_bossShown, want, dt * 1.6f); _bossFill.fillAmount = _bossShown; _bossPop = Mathf.MoveTowards(_bossPop, 0f, dt * 4.5f); if ((_bossHold -= dt) < 0f) _bossGhost.fillAmount = Mathf.Max(_bossShown, Mathf.MoveTowards(_bossGhost.fillAmount, _bossShown, dt * 0.22f));
                _bossBar.localScale = new Vector3(1f + _bossPop * 0.012f, 1f + _bossPop * 0.22f, 1f); _bossTip.rectTransform.anchoredPosition = new Vector2(-346f + 692f * _bossShown, 0f); var tip = Color.Lerp(_bossFill.color, Color.white, 0.6f); tip.a = _bossShown > 0.01f && _bossShown < 0.995f ? 0.55f + 0.45f * _bossPop : 0f; _bossTip.color = tip;
            }
            _zoneAge += dt; _zoneGroup.alpha = UiKit.Ease(_zoneAge / 0.9f) * UiKit.Ease((5f - _zoneAge) / 1.2f) * _calm;
            Road(gm, dt); _questAge += dt; QuestLight();

            if (!Mathf.Approximately(_echoShown, ArpeggioSession.Echoes)) { _echoShown = Mathf.MoveTowards(_echoShown, ArpeggioSession.Echoes, dt * Mathf.Max(30f, Mathf.Abs(ArpeggioSession.Echoes - _echoShown) * 5f)); _echoPulse = 1f; }
            _echoPulse = Mathf.MoveTowards(_echoPulse, 0f, dt * 2.5f); _echo.text = Mathf.RoundToInt(_echoShown).ToString();
            _echoOrb.rectTransform.localScale = Vector3.one * (1f + _echoPulse * 0.28f + Mathf.Sin(Time.unscaledTime * 2.3f) * 0.04f); _echoOrb.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 24f);
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance; var cam = Camera.main; if (gm == null || gm.Player == null || cam == null) return;
            Vector3 v = cam.WorldToViewportPoint(gm.Player.transform.position + Vector3.up * 2.55f); var area = ((RectTransform)transform).rect;
            _catKeyRt.anchoredPosition = new Vector2((v.x - 0.5f) * area.width, (v.y - 0.5f) * area.height + Mathf.Sin(Time.time * 4f) * 4f);
        }

        public void Refresh()
        {
            var gm = GameManager.Instance; if (gm == null) return; var cat = gm.Player;
            if (cat != null) for (int i = 0; i < MaxCells; i++)
            {
                _life[i].root.gameObject.SetActive(i < cat.MaxLifeCells); _energy[i].root.gameObject.SetActive(i < cat.MaxEnergyCells); bool first = _lifeWas < 0; _life[i].Set(i < cat.LifeCells, first); _energy[i].Set(i < cat.EnergyCells, first);
            }
            if (cat != null) { if (_lifeWas >= 0 && cat.LifeCells < _lifeWas) { _painNow = 1f; _hop = 1f; } if (cat.LifeCells != _lifeWas) _strings.Pluck(true, cat.LifeCells < _lifeWas ? 1f : 0.35f); if (cat.EnergyCells != _energyWas) _strings.Pluck(false, 0.6f); _lifeWas = cat.LifeCells; _energyWas = cat.EnergyCells; }
            for (int i = 0; i < 4; i++) { bool on = gm.IsAbilityUnlocked((AbilityType)i); _ring[i].color = on ? new Color(1f, 0.80f, 0.44f) : new Color(0.44f, 0.44f, 0.58f, 0.55f); _glyph[i].color = on ? Color.white : new Color(0.6f, 0.64f, 0.74f, 0.22f); }
            for (int i = 0; i < 5; i++) _voice[i].color = gm.HasNote(Scale[i]) ? UiKit.Gold : new Color(0.86f, 0.88f, 1f, 0.24f);
            var b = gm.Boss; bool show = b != null && b.IsActive && !b.IsDead; _boss.SetActive(show); if (!show) return;
            _bossFill.color = b.HasShield ? new Color(0.52f, 0.42f, 0.74f) : b.SecondMovement ? new Color(1f, 0.30f, 0.52f) : new Color(0.86f, 0.42f, 0.98f); for (int i = 0; i < 2; i++) _armor[i].gameObject.SetActive(b.ShieldHp > i * 2); _bossLine.Set(b.CurrentDeckStatus ?? "", 27, UiKit.Ivory); _bossLineBand.enabled = !string.IsNullOrEmpty(b.CurrentDeckStatus); _bossLineBand.rectTransform.sizeDelta = new Vector2(_bossLine.Width * 1.9f + 240f, 130f);
        }
    }
}
