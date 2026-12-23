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

        [SerializeField] private GameObject mapRoot;
        [SerializeField] private bool isBossSanctumScene;
        [SerializeField] private List<ValleyRoute.Step> steps = new List<ValleyRoute.Step>();
        [SerializeField] private List<MapPainting.WaterSpan> waters = new List<MapPainting.WaterSpan>();
        [SerializeField] private List<Mark> marks = new List<Mark>();

        private static readonly (string name, float x0, float x1, float y)[] Regions =
        {
            ("SAKURA COURTYARD", -20f, 78f, 4f), ("KOI LANTERNS", 78f, 302f, 6f), ("WATERFALL TEMPLE", 302f, 474f, 20f),
            ("BAMBOO PASS", 474f, 700f, 30f), ("PILLOW TOWN", 700f, 851f, 34f), ("MOONLIT SUMMIT", 948f, 985f, 50f), ("SUMMIT PATH", 851f, 930f, 42f)
        };
        private static readonly Color Gold = new Color(1f, 0.84f, 0.42f), Cyan = new Color(0.50f, 0.95f, 1f), Dim = new Color(0.62f, 0.66f, 0.80f, 0.75f);
        private const float MinZoom = 0.42f, MaxZoom = 2.4f, StartZoom = 1.55f;

        private RectTransform _content, _cat, _ring;
        private MapPainting _painting;
        private readonly List<Image> _icons = new List<Image>();
        private readonly List<Text> _regionLabels = new List<Text>();
        private readonly List<Image> _regionGlow = new List<Image>();
        private readonly Image[] _voiceIcons = new Image[5];
        private readonly Text[] _voiceNames = new Text[5];
        private Text _regionText, _progressText; private KeyLine _travelText, _keysText;
        private Font _font;
        private float _zoom = 1f, _openTime;
        private Vector2 _pan, _panTarget, _lastMouse;
        private bool _built, _dragging, _shownOnce;
        private int _selected = -1;

        public void SetData(GameObject root, bool bossScene, List<ValleyRoute.Step> route, List<MapPainting.WaterSpan> water, List<Mark> markList)
        {
            mapRoot = root; isBossSanctumScene = bossScene;
            steps = new List<ValleyRoute.Step>(route); waters = new List<MapPainting.WaterSpan>(water); marks = new List<Mark>(markList);
        }

        private void Start()
        {
            if (mapRoot != null && !_shownOnce) mapRoot.SetActive(false);
        }

        // ------------------------------------------------------------ construction
        private RectTransform Box(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(n).AddComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private Image Icon(string n, Transform parent, Vector2 anchor, Vector2 pos, float size, Sprite sprite, Color c)
        {
            var img = Box(n, parent, anchor, pos, Vector2.one * size).gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = c; img.raycastTarget = false;
            return img;
        }

        private Text Label(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string s, int fontSize, Color c, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Box(n, parent, anchor, pos, size).gameObject.AddComponent<Text>();
            t.font = _font; t.fontSize = fontSize; t.color = c; t.alignment = align; t.text = s; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0.05f, 0.8f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        private static Sprite SpriteFor(MarkKind k)
        {
            switch (k)
            {
                case MarkKind.Well: return ProceduralUiIcons.Diamond;
                case MarkKind.Voice: return ProceduralUiIcons.NoteGlyph;
                case MarkKind.Bell: return ProceduralUiIcons.BellGlyph;
                case MarkKind.Kitten: return ProceduralUiIcons.CatGlyph;
                case MarkKind.Gate: return ProceduralUiIcons.GateGlyph;
                default: return ProceduralUiIcons.SoftRing;
            }
        }

        private void Build()
        {
            if (_built) return;
            _built = true;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = mapRoot.transform; var mid = new Vector2(0.5f, 0.5f);

            _content = Box("MapContent", root, mid, Vector2.zero, Vector2.zero);
            for (int i = 0; i < Regions.Length; i++)
            {
                var r = Regions[i]; var c = MapPainting.Land[i]; c.a = 0f;
                var glow = Icon("Glow_" + i, _content, mid, MapPainting.ToMap((r.x0 + r.x1) * 0.5f, r.y + 2f), 10f, ProceduralUiIcons.SoftGlow, c);
                glow.rectTransform.sizeDelta = new Vector2((r.x1 - r.x0) * MapPainting.ScaleX * 1.7f + 200f, 760f);
                _regionGlow.Add(glow);
            }
            var paint = Box("Painting", _content, mid, Vector2.zero, Vector2.zero).gameObject;
            _painting = paint.AddComponent<MapPainting>(); _painting.raycastTarget = false; _painting.SetData(steps, waters);

            for (int i = 0; i < Regions.Length; i++)
            {
                var r = Regions[i]; var t = Label("Name_" + i, _content, mid, MapPainting.ToMap((r.x0 + r.x1) * 0.5f, r.y) + new Vector2(0f, i == 5 ? 172f : 198f), new Vector2(700f, 40f), r.name, 30, MapPainting.Rim[i]);
                t.fontStyle = FontStyle.Bold; _regionLabels.Add(t);
            }
            foreach (var m in marks)
            {
                float lift = m.kind == MarkKind.Kitten ? 24f : m.kind == MarkKind.Bell ? 14f : m.kind == MarkKind.Gate ? 32f : 26f, size = m.kind == MarkKind.Gate ? 50f : m.kind == MarkKind.Well ? 32f : 34f;
                _icons.Add(Icon($"Mark_{m.kind}", _content, mid, MapPainting.ToMap(m.x, m.y) + Vector2.up * lift, size, SpriteFor(m.kind), Color.white));
            }
            _ring = Icon("Selection", _content, mid, Vector2.zero, 62f, ProceduralUiIcons.SoftRing, Gold).rectTransform;
            _cat = Icon("Cat", _content, mid, Vector2.zero, 44f, ProceduralUiIcons.CatGlyph, new Color(1f, 0.95f, 0.84f)).rectTransform;

            // Fixed frame: header, five voices, legend.
            var topL = new Vector2(0f, 1f); var topR = new Vector2(1f, 1f); var bottom = new Vector2(0.5f, 0f);
            _regionText = Label("Region", root, topL, new Vector2(330f, -62f), new Vector2(560f, 50f), "", 38, new Color(1f, 0.95f, 0.90f), TextAnchor.MiddleLeft); _regionText.fontStyle = FontStyle.Bold;
            var rule = Icon("Rule", root, topL, new Vector2(240f, -94f), 10f, ProceduralUiIcons.WhiteRect, new Color(1f, 0.82f, 0.52f, 0.8f)); rule.rectTransform.sizeDelta = new Vector2(380f, 2f);
            _progressText = Label("Progress", root, topL, new Vector2(330f, -122f), new Vector2(560f, 30f), "", 20, new Color(0.82f, 0.86f, 0.96f), TextAnchor.MiddleLeft);
            string[] names = { "Do", "Re", "Mi", "Sol", "La" };
            for (int i = 0; i < 5; i++)
            {
                Vector2 p = new Vector2(-400f + i * 80f, -64f);
                _voiceIcons[i] = Icon("Voice_" + names[i], root, topR, p, 42f, ProceduralUiIcons.NoteGlyph, Gold);
                _voiceNames[i] = Label("VoiceName_" + names[i], root, topR, p + Vector2.down * 38f, new Vector2(80f, 26f), names[i], 18, Gold);
            }
            _travelText = UiKit.Box("Travel", root, bottom, new Vector2(0f, 120f), Vector2.zero).gameObject.AddComponent<KeyLine>();
            (MarkKind k, string s)[] legend = { (MarkKind.Well, "Spirit Well"), (MarkKind.Voice, "Lost Voice"), (MarkKind.Shrine, "Skill Shrine"), (MarkKind.Bell, "Golden Bell"), (MarkKind.Kitten, "Kitten"), (MarkKind.Gate, "Summit Gate") };
            for (int i = 0; i < legend.Length; i++)
            {
                float x = -560f + i * 210f; Icon("Legend", root, bottom, new Vector2(x, 74f), 26f, SpriteFor(legend[i].k), legend[i].k == MarkKind.Shrine ? Cyan : Gold);
                Label("LegendText", root, bottom, new Vector2(x + 110f, 74f), new Vector2(180f, 26f), legend[i].s, 18, new Color(0.84f, 0.88f, 0.96f), TextAnchor.MiddleLeft);
            }
            _keysText = UiKit.Box("Keys", root, bottom, new Vector2(0f, 30f), Vector2.zero).gameObject.AddComponent<KeyLine>();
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
            _painting.SetVerticesDirty();
            RefreshState();
            ApplyView();
        }

        private Vector2 CatOnMap()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return Vector2.zero;
            Vector3 p = gm.Player.transform.position;
            return isBossSanctumScene ? MapPainting.ToMap(966f, 50f) + new Vector2(Mathf.Lerp(-50f, 50f, Mathf.InverseLerp(-4f, 32f, p.x)), 24f) : MapPainting.ToMap(p.x, p.y) + Vector2.up * 24f;
        }

        private void CenterOnCat(bool instant)
        {
            _panTarget = -CatOnMap() * _zoom + Vector2.down * 20f;
            if (instant) _pan = _panTarget;
        }

        private bool IsKindled(Mark m) => m.id == "CourtyardWell" || ArpeggioSession.HasFlag("well_" + m.id) || (ArpeggioSession.HasCheckpoint && ArpeggioSession.CheckpointWellId == m.id);

        private void RefreshState()
        {
            var gm = GameManager.Instance; if (gm == null) return;
            var zone = gm.CurrentZone; int wells = 0, wellsLit = 0;
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i]; float seen = ArpeggioSession.Explored(m.x); Color c;
                switch (m.kind)
                {
                    case MarkKind.Well: bool lit = IsKindled(m); wells++; if (lit) { wellsLit++; seen = 1f; } c = lit ? Gold : new Color(0.60f, 0.82f, 0.96f, 0.85f); break;
                    case MarkKind.Shrine: c = gm.IsAbilityUnlocked((AbilityType)m.index) ? new Color(0.5f, 0.7f, 0.8f, 0.35f) : Cyan; break;
                    // A missing voice can be heard from far away, so it glimmers even in the dark.
                    case MarkKind.Voice: bool has = gm.HasNote((NoteId)m.index); c = Gold; if (has) c.a = 0.30f; else seen = Mathf.Max(seen, 0.55f); break;
                    case MarkKind.Bell: case MarkKind.Kitten: c = ArpeggioSession.HasFlag(m.id) ? Gold : new Color(0.75f, 0.78f, 0.92f, 0.75f); break;
                    default: c = gm.CollectedNoteCount >= 5 ? Gold : new Color(0.80f, 0.50f, 1f); break;
                }
                c.a *= seen; _icons[i].color = c; _icons[i].enabled = c.a > 0.02f;
            }
            int regions = 0;
            for (int i = 0; i < Regions.Length; i++)
            {
                bool known = gm.IsZoneDiscovered((SanctuaryZone)i); if (known) regions++;
                var c = MapPainting.Rim[i]; c.a = known ? 0.95f : 0f; _regionLabels[i].color = c;
                var g = MapPainting.Land[i]; g.a = known ? ((int)zone == i ? 0.42f : 0.26f) : 0.05f; _regionGlow[i].color = g;
            }
            NoteId[] order = { NoteId.Do, NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La };
            for (int i = 0; i < 5; i++) { var c = gm.HasNote(order[i]) ? Gold : new Color(0.55f, 0.58f, 0.74f, 0.45f); _voiceIcons[i].color = c; _voiceNames[i].color = c; }
            _regionText.text = Regions[(int)zone].name;
            _progressText.text = $"Regions {regions}/{Regions.Length}      Wells {wellsLit}/{wells}      Explored {Mathf.RoundToInt(ArpeggioSession.ExploredShare() * 100f)}%";
        }

        private void Update()
        {
            if (mapRoot == null || !mapRoot.activeSelf || !_built) return;
            ReadInput();
            ApplyView();

            float t = Time.unscaledTime;
            _cat.anchoredPosition = CatOnMap() + Vector2.up * (Mathf.Sin(t * 3f) * 3f);
            // Icons and names keep a readable size at every zoom.
            float keep = Mathf.Lerp(1f, 1f / _zoom, 0.62f);
            _cat.localScale = Vector3.one * keep * (1f + Mathf.Sin(t * 4f) * 0.06f);
            for (int i = 0; i < _icons.Count; i++)
            {
                bool calls = marks[i].kind == MarkKind.Voice && !GameManager.Instance.HasNote((NoteId)marks[i].index);
                _icons[i].rectTransform.localScale = Vector3.one * keep * (calls ? 1.15f + Mathf.Sin(t * 3.4f + i) * 0.14f : 1f);
            }
            foreach (var l in _regionLabels) l.rectTransform.localScale = Vector3.one * keep;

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
            float grow = Mathf.SmoothStep(0.94f, 1f, (Time.unscaledTime - _openTime) / 0.35f);
            _content.localScale = Vector3.one * (_zoom * grow);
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
                cursor = (now - new Vector2(Screen.width, Screen.height) * 0.5f) * unit;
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
            float limX = 2150f * _zoom, limY = 330f * _zoom;
            _panTarget = new Vector2(Mathf.Clamp(_panTarget.x, -limX, limX), Mathf.Clamp(_panTarget.y, -limY, limY));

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
            else _travelText.Set(best >= 0 ? $"{marks[best].label}     [E|A] Travel" : "Light Spirit Wells with [E] to travel between them.", 26, Gold);
        }
    }
}
