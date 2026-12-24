using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// World map on [M] / [Tab]. Shows the real valley as it is explored, what is still missing,
    /// and carries the cat between kindled Spirit Wells.
    /// </summary>
    public class OriWorldMapUI : MonoBehaviour
    {
        public enum MarkKind { Well, Shrine, Voice, Bell, Kitten, Gate }

        [Serializable]
        public struct Mark
        {
            public MarkKind kind;
            public float x, y;      // where it stands in the world
            public float travelY;   // wells: where the cat appears
            public string id;       // world flag, or well id
            public string label;
            public int index;       // ability or note
        }

        /// <summary>One painted piece of the world and the area it shows.</summary>
        [Serializable]
        public struct Tile { public Texture2D picture; public Rect area; }

        [SerializeField] private List<Tile> tiles = new List<Tile>();
        [SerializeField] private GameObject mapRoot;
        [SerializeField] private bool isBossSanctumScene;
        [SerializeField] private List<Mark> marks = new List<Mark>();
        [SerializeField] private List<Vector2> places = new List<Vector2>(); // everything that can be walked on, for the share explored

        private static readonly (string name, float x0, float x1, float y)[] Regions =
        {
            ("SAKURA COURTYARD", -20f, 78f, 4f), ("KOI LANTERNS", 78f, 302f, 6f), ("WATERFALL TEMPLE", 302f, 474f, 20f),
            ("BAMBOO PASS", 474f, 700f, 30f), ("PILLOW TOWN", 700f, 851f, 34f), ("MOONLIT SUMMIT", 948f, 985f, 98f), ("SUMMIT PATH", 868f, 930f, 36f),
            ("ELDER SAKURA", 50f, 88f, 26f), ("LANTERN TOWER", 226f, 254f, 14f), ("ECHO CAVES", 345f, 445f, -30f), ("BAMBOO CROWN", 655f, 690f, 46f), ("MOON WALL", 875f, 920f, 68f)
        };
        private static readonly Color Gold = new Color(1f, 0.80f, 0.40f), Dim = new Color(0.80f, 0.78f, 0.86f, 0.85f), Ink = new Color(0.10f, 0.04f, 0.08f), Paper = new Color(0.97f, 0.91f, 0.78f), Vermillion = new Color(0.80f, 0.20f, 0.16f), Indigo = new Color(0.16f, 0.36f, 0.60f);
        private const float MinZoom = 0.255f, MaxZoom = 2.1f, StartZoom = 1.45f, SheetW = 1720f, SheetH = 800f, SheetY = 44f;

        private RectTransform _content, _cat, _ring;
        private RectTransform _sheet, _rollL, _rollR; private Material _paper; private readonly List<Material> _inks = new List<Material>(); private Texture2D _seen; private CanvasGroup _written;
        private readonly List<Image> _icons = new List<Image>(), _glyphs = new List<Image>();
        private readonly List<Text> _regionLabels = new List<Text>();
        private readonly List<Image> _regionGlow = new List<Image>();
        private readonly Image[] _voiceIcons = new Image[5];
        private readonly Text[] _voiceNames = new Text[5];
        private Text _regionText, _progressText; private KeyLine _travelText, _keysText;
        private float _zoom = 1f, _openTime;
        private Vector2 _pan, _panTarget, _lastMouse;
        private bool _built, _dragging, _shownOnce;
        private int _selected = -1;

        public void SetData(GameObject root, bool bossScene, List<Tile> painting, List<Mark> markList, List<Vector2> spots)
        {
            mapRoot = root; isBossSanctumScene = bossScene;
            tiles = new List<Tile>(painting); marks = new List<Mark>(markList); places = new List<Vector2>(spots);
        }

        private void Start()
        {
            if (mapRoot != null && !_shownOnce) mapRoot.SetActive(false);
        }

        // ------------------------------------------------------------ construction
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        /// <summary>Ink on paper: serif letters with a pale edge instead of a shadow.</summary>
        private static Text Written(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string s, int fontSize, Color c, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = UiKit.Label(n, parent, anchor, pos, size, s, fontSize, c, align, true); t.horizontalOverflow = HorizontalWrapMode.Overflow; var sh = t.GetComponent<Shadow>(); sh.effectColor = new Color(0.10f, 0.04f, 0.08f, 0.55f); sh.effectDistance = new Vector2(0.9f, 0f); return t;
        }

        private static Sprite SpriteFor(MarkKind k, int index)
        {
            switch (k)
            {
                case MarkKind.Well: return ProceduralUiIcons.HeartGlyph; // the same sign as over the spring itself
                case MarkKind.Voice: return ProceduralUiIcons.NoteGlyph;
                case MarkKind.Bell: return ProceduralUiIcons.BellGlyph;
                case MarkKind.Kitten: return ProceduralUiIcons.CatGlyph;
                case MarkKind.Gate: return ProceduralUiIcons.GateGlyph;
                default: return index == (int)AbilityType.WindDash ? ProceduralUiIcons.DashGlyph : index == (int)AbilityType.SpiritArc ? ProceduralUiIcons.ArcGlyph : ProceduralUiIcons.SmashGlyph;
            }
        }

        /// <summary>A round stamp with a sign in it.</summary>
        private static (Image seal, Image sign) Stamp(Transform parent, Vector2 anchor, Vector2 pos, float size, Sprite sign, Color seal, Color ink)
        {
            var s = UiKit.Picture("Stamp", parent, anchor, pos, Vector2.one * size, ProceduralUiIcons.Seal, seal); return (s, UiKit.Picture("Sign", s.transform, Mid, Vector2.zero, Vector2.one * size * 0.60f, sign, ink));
        }

        private RawImage Sheet(string n, Transform parent, Vector2 pos, Vector2 size, Texture2D tex, float mode, out Material mat)
        {
            var r = UiKit.Box(n, parent, Mid, pos, size).gameObject.AddComponent<RawImage>(); r.raycastTarget = false; r.texture = tex != null ? tex : Texture2D.whiteTexture; mat = new Material(Shader.Find("Arpeggio/Map")); mat.SetFloat("_Mode", mode); mat.SetTexture("_Seen", _seen); r.material = mat; return r;
        }

        private void Build()
        {
            if (_built) return;
            _built = true;
            var root = mapRoot.transform; Vector2 bottom = new Vector2(0.5f, 0f), topL = new Vector2(0f, 1f), topR = new Vector2(1f, 1f);
            _seen = new Texture2D(256, 48, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp };

            // The table, and a hand scroll that opens on it
            UiKit.Picture("Lamp", root, Mid, new Vector2(0f, SheetY), new Vector2(2500f, 1500f), ProceduralUiIcons.SoftGlow, new Color(0.62f, 0.30f, 0.16f, 0.55f));
            UiKit.Picture("Under", root, Mid, new Vector2(0f, SheetY - 26f), new Vector2(SheetW + 240f, SheetH + 160f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0f, 0.70f));
            _sheet = UiKit.Box("Scroll", root, Mid, new Vector2(0f, SheetY), new Vector2(SheetW, SheetH)); _sheet.gameObject.AddComponent<RectMask2D>();
            Sheet("Paper", _sheet, Vector2.zero, new Vector2(SheetW, SheetH), null, 0f, out _paper);

            _content = UiKit.Box("MapContent", _sheet, Mid, Vector2.zero, Vector2.zero);
            for (int i = 0; i < Regions.Length; i++)
            {
                var r = Regions[i]; _regionGlow.Add(UiKit.Picture("Wash_" + i, _content, Mid, MapPainting.ToMap((r.x0 + r.x1) * 0.5f, r.y + 6f), new Vector2((r.x1 - r.x0) * MapPainting.Scale * 1.45f + 160f, i > 6 ? 420f : 760f), ProceduralUiIcons.SoftGlow, Color.clear));
            }
            foreach (var t in tiles)
            {
                Sheet("Painting", _content, MapPainting.ToMap(t.area.center.x, t.area.center.y), t.area.size * MapPainting.Scale, t.picture, 1f, out var ink); ink.SetVector("_Area", new Vector4(t.area.x, t.area.y, t.area.width, t.area.height)); ink.SetVector("_SeenArea", new Vector4(SeenFrom, SeenWide, SeenLow, SeenHigh)); _inks.Add(ink);
            }
            for (int i = 0; i < Regions.Length; i++) { var r = Regions[i]; _regionLabels.Add(Written("Name_" + i, _content, Mid, MapPainting.ToMap((r.x0 + r.x1) * 0.5f, r.y + (i == 5 ? 27f : i == 7 ? 26f : i == 8 ? 25f : i == 9 ? 32f : i == 10 ? 25f : i == 11 ? 14f : 31f)), new Vector2(700f, 50f), r.name, 34, Ink)); }
            foreach (var m in marks)
            {
                float lift = m.kind == MarkKind.Gate ? 40f : m.kind == MarkKind.Bell || m.kind == MarkKind.Kitten ? 24f : 34f, size = m.kind == MarkKind.Gate ? 56f : m.kind == MarkKind.Bell || m.kind == MarkKind.Kitten ? 38f : 46f;
                var (seal, sign) = Stamp(_content, Mid, MapPainting.ToMap(m.x, m.y) + Vector2.up * lift, size, SpriteFor(m.kind, m.index), Color.white, Ink); _icons.Add(seal); _glyphs.Add(sign);
            }
            _ring = UiKit.Picture("Selection", _content, Mid, Vector2.zero, Vector2.one * 74f, ProceduralUiIcons.RingGold, new Color(1f, 0.74f, 0.30f)).rectTransform;
            _cat = UiKit.Box("Cat", _content, Mid, Vector2.zero, Vector2.one * 78f); UiKit.Picture("Glow", _cat, Mid, Vector2.zero, Vector2.one * 150f, ProceduralUiIcons.SoftGlow, new Color(1f, 0.62f, 0.20f, 0.85f)); UiKit.Picture("Back", _cat, Mid, Vector2.zero, Vector2.one * 68f, ProceduralUiIcons.Disc, new Color(0.16f, 0.12f, 0.30f)); UiKit.Picture("Rim", _cat, Mid, Vector2.zero, Vector2.one * 78f, ProceduralUiIcons.RingGold, new Color(1f, 0.80f, 0.42f));
            var tip = UiKit.Picture("Tip", _cat, Mid, new Vector2(0f, -50f), Vector2.one * 34f, ProceduralUiIcons.StepGlyph, UiKit.Gold); tip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var face = UiKit.Box("Face", _cat, Mid, Vector2.zero, Vector2.one * 78f).gameObject.AddComponent<RawImage>(); face.texture = Resources.Load<Texture2D>("Ui/Portrait_KuroNeko"); face.raycastTarget = false; face.enabled = face.texture != null;

            // Written on the scroll: where we are, and the five voices
            _written = UiKit.Fill("Written", _sheet).gameObject.AddComponent<CanvasGroup>(); var on = _written.transform;
            UiKit.Picture("TitleWash", on, topL, new Vector2(300f, -66f), new Vector2(980f, 300f), ProceduralUiIcons.SoftGlow, new Color(0.96f, 0.89f, 0.74f, 0.95f)); UiKit.Picture("VoiceWash", on, topR, new Vector2(-230f, -60f), new Vector2(820f, 280f), ProceduralUiIcons.SoftGlow, new Color(0.96f, 0.89f, 0.74f, 0.95f));
            _regionText = Written("Region", on, topL, new Vector2(340f, -56f), new Vector2(560f, 60f), "", 46, Ink, TextAnchor.MiddleLeft);
            UiKit.Picture("Brush", on, topL, new Vector2(270f, -90f), new Vector2(460f, 12f), ProceduralUiIcons.Streak, new Color(0.72f, 0.18f, 0.14f, 0.95f));
            _progressText = UiKit.Label("Progress", on, topL, new Vector2(340f, -118f), new Vector2(560f, 30f), "", 22, new Color(0.22f, 0.12f, 0.14f), TextAnchor.MiddleLeft); _progressText.GetComponent<Shadow>().enabled = false;
            string[] names = { "Do", "Re", "Mi", "Sol", "La" };
            for (int i = 0; i < 5; i++)
            {
                Vector2 p = new Vector2(-392f + i * 80f, -58f); (_voiceSeals[i], _voiceIcons[i]) = Stamp(on, topR, p, 56f, ProceduralUiIcons.NoteGlyph, Vermillion, Paper); _voiceNames[i] = Written("VoiceName_" + names[i], on, topR, p + Vector2.down * 44f, new Vector2(80f, 28f), names[i], 20, Ink);
            }
            _rollL = UiKit.Picture("RollerLeft", root, Mid, Vector2.zero, new Vector2(66f, SheetH + 92f), ProceduralUiIcons.Roller, new Color(0.86f, 0.30f, 0.22f)).rectTransform; _rollR = UiKit.Picture("RollerRight", root, Mid, Vector2.zero, new Vector2(66f, SheetH + 92f), ProceduralUiIcons.Roller, new Color(0.86f, 0.30f, 0.22f)).rectTransform;

            _travelText = UiKit.Box("Travel", _sheet, bottom, new Vector2(0f, 40f), Vector2.zero).gameObject.AddComponent<KeyLine>(); UiKit.Picture("TravelBand", _sheet, bottom, new Vector2(0f, 40f), new Vector2(1150f, 110f), ProceduralUiIcons.SoftGlow, new Color(0.13f, 0.07f, 0.12f, 0.96f)).transform.SetSiblingIndex(_travelText.transform.GetSiblingIndex());
            (MarkKind k, string s)[] legend = { (MarkKind.Well, "Heal + save"), (MarkKind.Voice, "Lost Voice"), (MarkKind.Shrine, "New skill"), (MarkKind.Bell, "Golden Bell"), (MarkKind.Kitten, "Kitten"), (MarkKind.Gate, "Summit Gate") };
            for (int i = 0; i < legend.Length; i++)
            {
                float x = -610f + i * 218f; Stamp(root, bottom, new Vector2(x, 90f), 40f, SpriteFor(legend[i].k, (int)AbilityType.WindDash), SealOf(legend[i].k), Paper);
                UiKit.Label("LegendText", root, bottom, new Vector2(x + 122f, 90f), new Vector2(180f, 30f), legend[i].s, 21, UiKit.Ivory, TextAnchor.MiddleLeft);
            }
            _keysText = UiKit.Box("Keys", root, bottom, new Vector2(0f, 36f), Vector2.zero).gameObject.AddComponent<KeyLine>();
        }

        private const float SeenFrom = -40f, SeenWide = 1040f, SeenLow = -60f, SeenHigh = 190f; private readonly Image[] _voiceSeals = new Image[5];
        private static Color SealOf(MarkKind k) => k == MarkKind.Shrine ? Indigo : k == MarkKind.Bell ? new Color(0.78f, 0.52f, 0.12f) : k == MarkKind.Kitten ? new Color(0.62f, 0.34f, 0.62f) : k == MarkKind.Gate ? new Color(0.36f, 0.24f, 0.52f) : k == MarkKind.Voice ? new Color(0.90f, 0.60f, 0.10f) : Vermillion;

        /// <summary>The cat uncovers the painting as it travels. The summit opens when it gets there.</summary>
        private void PaintSeen()
        {
            bool top = isBossSanctumScene || ArpeggioSession.DiscoveredZones[(int)SanctuaryZone.BossSanctum]; var px = new Color32[256 * 48];
            for (int r = 0; r < 48; r++) for (int i = 0; i < 256; i++) { float x = SeenFrom + (i + 0.5f) / 256f * SeenWide, y = SeenLow + (r + 0.5f) / 48f * SeenHigh, v = x > 936f ? (top && y > 60f ? 1f : 0f) : ArpeggioSession.Explored(x, y); byte b = (byte)(v * 255f); px[r * 256 + i] = new Color32(b, b, b, 255); }
            _seen.SetPixels32(px); _seen.Apply(); _paper.SetVector("_SeenArea", new Vector4(SeenFrom, SeenWide, SeenLow, SeenHigh));
        }

        // ------------------------------------------------------------ showing
        public void SetMapVisible(bool visible)
        {
            _shownOnce = true;
            if (mapRoot == null) return;
            mapRoot.SetActive(visible);
            if (!visible) return;
            Build();
            _openTime = Time.unscaledTime; _zoom = StartZoom; _dragging = false; _selected = -1;
            CenterOnCat(true);
            PaintSeen();
            RefreshState();
            ApplyView();
        }

        private Vector2 CatOnMap()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return Vector2.zero;
            Vector3 p = gm.Player.transform.position;
            return isBossSanctumScene ? MapPainting.ToMap(Mathf.Clamp(p.x, -14f, 32f) + MapPainting.Summit.x, Mathf.Clamp(p.y, 0f, 12f) + MapPainting.Summit.y) + Vector2.up * 34f : MapPainting.ToMap(p.x, p.y) + Vector2.up * 34f;
        }

        private void CenterOnCat(bool instant)
        {
            _panTarget = -CatOnMap() * _zoom + Vector2.down * 50f;
            if (instant) _pan = _panTarget;
        }

        private bool IsKindled(Mark m) => m.id == "CourtyardWell" || ArpeggioSession.HasFlag("well_" + m.id) || (ArpeggioSession.HasCheckpoint && ArpeggioSession.CheckpointWellId == m.id);

        private float Share() { if (places.Count == 0) return 0f; int n = 0; foreach (var p in places) if (ArpeggioSession.Explored(p.x, p.y) > 0.5f) n++; return n / (float)places.Count; }

        private void RefreshState()
        {
            var gm = GameManager.Instance; if (gm == null) return;
            var zone = gm.CurrentZone; int wells = 0, wellsLit = 0;
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i]; float seen = ArpeggioSession.Explored(m.x, m.y), a = 1f; Color seal = SealOf(m.kind), sign = Paper; bool done;
                void Plain() { sign = seal * 0.9f; sign.a = 1f; seal = Paper; } // not yet found: only the outline of the seal
                switch (m.kind)
                {
                    case MarkKind.Well: done = IsKindled(m); wells++; if (done) { wellsLit++; seen = 1f; } else Plain(); break;
                    case MarkKind.Shrine: if (gm.IsAbilityUnlocked((AbilityType)m.index)) a = 0.45f; break;
                    // A missing voice can be heard from far away, so it shows even where the paper is empty.
                    case MarkKind.Voice: if (gm.HasNote((NoteId)m.index)) a = 0.40f; else seen = Mathf.Max(seen, 0.85f); break;
                    case MarkKind.Bell: case MarkKind.Kitten: if (!ArpeggioSession.HasFlag(m.id)) Plain(); break;
                    default: if (gm.CollectedNoteCount < 5) Plain(); seen = Mathf.Max(seen, 0.6f); break;
                }
                seal.a = sign.a = a * seen; _icons[i].color = seal; _glyphs[i].color = sign; _icons[i].enabled = _glyphs[i].enabled = seal.a > 0.02f;
            }
            int regions = 0;
            for (int i = 0; i < Regions.Length; i++)
            {
                bool known = gm.IsZoneDiscovered((SanctuaryZone)i); if (known) regions++;
                var c = Ink; c.a = known ? 1f : 0f; _regionLabels[i].color = c; _regionLabels[i].enabled = known;
                var g = MapPainting.Wash[i]; g.a = known ? ((int)zone == i ? 0.46f : 0.32f) : 0f; _regionGlow[i].color = g;
            }
            NoteId[] order = { NoteId.Do, NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La };
            for (int i = 0; i < 5; i++) { bool has = gm.HasNote(order[i]); _voiceSeals[i].color = has ? Vermillion : new Color(0.62f, 0.52f, 0.44f, 0.45f); _voiceIcons[i].color = has ? Paper : new Color(0.97f, 0.91f, 0.78f, 0.8f); var c = Ink; c.a = has ? 1f : 0.62f; _voiceNames[i].color = c; }
            _regionText.text = Regions[(int)zone].name;
            _progressText.text = $"Regions {regions}/{Regions.Length}      Springs {wellsLit}/{wells}      Explored {Mathf.RoundToInt(Share() * 100f)}%";
        }

        private void Update()
        {
            if (mapRoot == null || !mapRoot.activeSelf || !_built) return;
            ReadInput();
            ApplyView();

            float t = Time.unscaledTime;
            _cat.anchoredPosition = CatOnMap() + Vector2.up * ((92f + Mathf.Sin(t * 3f) * 3f) * _cat.localScale.x); // stands above its place, so it hides no sign
            // Icons and names keep a readable size at every zoom.
            float keep = Mathf.Lerp(1f, 1f / _zoom, 0.62f);
            _cat.localScale = Vector3.one * keep * (1f + Mathf.Sin(t * 4f) * 0.06f);
            for (int i = 0; i < _icons.Count; i++)
            {
                bool calls = marks[i].kind == MarkKind.Voice && !GameManager.Instance.HasNote((NoteId)marks[i].index);
                _icons[i].rectTransform.localScale = Vector3.one * keep * (calls ? 1.15f + Mathf.Sin(t * 3.4f + i) * 0.14f : 1f);
            }
            // Far out only the seven regions of the road are named; the high and deep places appear when looking closer.
            for (int i = 0; i < _regionLabels.Count; i++) { _regionLabels[i].rectTransform.localScale = Vector3.one * keep; if (i > 6) { var c = _regionLabels[i].color; c.a = Mathf.InverseLerp(0.50f, 0.75f, _zoom); _regionLabels[i].color = c; } }

            _ring.gameObject.SetActive(_selected >= 0);
            if (_selected >= 0)
            {
                _ring.anchoredPosition = _icons[_selected].rectTransform.anchoredPosition;
                _ring.localScale = Vector3.one * keep * (1f + Mathf.Sin(t * 5f) * 0.08f);
            }
        }

        private void ApplyView()
        {
            _pan = Vector2.Lerp(_pan, _panTarget, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            float open = UiKit.Ease((Time.unscaledTime - _openTime) / 0.55f), wide = Mathf.Lerp(60f, SheetW, 1f - (1f - open) * (1f - open)); _sheet.sizeDelta = new Vector2(wide, SheetH); _written.alpha = Mathf.Clamp01(open * 3f - 2f); _rollL.anchoredPosition = new Vector2(-wide * 0.5f - 14f, SheetY); _rollR.anchoredPosition = new Vector2(wide * 0.5f + 14f, SheetY);
            _content.localScale = Vector3.one * _zoom; float per = _zoom * MapPainting.Scale;
            _paper.SetVector("_Area", new Vector4(MapPainting.OriginX + (-SheetW * 0.5f - _pan.x) / per, MapPainting.OriginY + (-SheetH * 0.5f - _pan.y) / per, SheetW / per, SheetH / per));
            _content.anchoredPosition = _pan;
        }

        private void ReadInput()
        {
            var mouse = Mouse.current; var rootRt = (RectTransform)mapRoot.transform;
            float unit = rootRt.rect.width / Mathf.Max(1f, Screen.width); // screen pixels to canvas units
            Vector2 cursor = Vector2.zero; bool mouseMoved = false;
            if (mouse != null)
            {
                Vector2 now = mouse.position.ReadValue(); mouseMoved = (now - _lastMouse).sqrMagnitude > 0.5f;
                cursor = (now - new Vector2(Screen.width, Screen.height) * 0.5f) * unit - Vector2.up * SheetY;
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    float before = _zoom; _zoom = Mathf.Clamp(_zoom * (scroll > 0f ? 1.14f : 1f / 1.14f), MinZoom, MaxZoom);
                    _panTarget = cursor + (_panTarget - cursor) * (_zoom / before); _pan = _panTarget; // zoom towards the pointer
                }
                if (mouse.leftButton.wasPressedThisFrame) _dragging = true;
                if (!mouse.leftButton.isPressed) _dragging = false;
                if (_dragging) { _panTarget += (now - _lastMouse) * unit; _pan = _panTarget; }
                _lastMouse = now;
            }
            _keysText.Set(GameInput.PadActive ? "[LS]  Move        [RS]  Zoom        [X]  Back to the cat        [B]  Close" : "Drag or [WASD]  Move        [Wheel]  Zoom        [C]  Back to the cat        [M]  Close", 19, Dim);
            float z = GameInput.MapZoom; if (z != 0f) { float before = _zoom; _zoom = Mathf.Clamp(_zoom * Mathf.Pow(2.6f, z * Time.unscaledDeltaTime), MinZoom, MaxZoom); _panTarget *= _zoom / before; _pan = _panTarget; }
            _panTarget -= GameInput.MapPan * (1150f * Time.unscaledDeltaTime);
            if (GameInput.MapHome) CenterOnCat(false);
            float lim = 3300f * _zoom, limX = Mathf.Max(0f, lim - SheetW * 0.32f), limY = Mathf.Max(60f, 620f * _zoom);
            _panTarget = new Vector2(Mathf.Clamp(_panTarget.x, -limX - 40f, limX + 40f), Mathf.Clamp(_panTarget.y, -limY, limY));

            Select(cursor, mouseMoved);
            if (GameInput.MapTravel && _selected >= 0 && !isBossSanctumScene)
            {
                var m = marks[_selected];
                GameManager.Instance.TravelToWell(m.id, m.label, new Vector3(m.x, m.travelY, 0f));
            }
        }

        /// <summary>Picks the kindled well under the pointer, or the one nearest to the middle of the screen.</summary>
        private void Select(Vector2 cursor, bool mouseMoved)
        {
            int best = -1; float bestDist = 210f; int hover = -1; float hoverDist = 46f;
            for (int i = 0; i < marks.Count; i++)
            {
                if (marks[i].kind != MarkKind.Well || !IsKindled(marks[i])) continue;
                Vector2 at = _icons[i].rectTransform.anchoredPosition * _zoom + _pan;
                if (at.magnitude < bestDist) { bestDist = at.magnitude; best = i; }
                if ((at - cursor).magnitude < hoverDist) { hoverDist = (at - cursor).magnitude; hover = i; }
            }
            if (hover >= 0 && !GameInput.PadActive) best = hover;
            _selected = best;
            if (isBossSanctumScene) { _selected = -1; _travelText.Set("The Guardian's silence holds you here.", 26, Gold); }
            else _travelText.Set(best >= 0 ? $"{marks[best].label}     [E|A] Travel" : "Wake Spirit Springs with [E] to travel between them.", 26, Gold);
        }
    }
}
