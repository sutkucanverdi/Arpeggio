using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>Shared look of every screen: fonts, colors, small builders.</summary>
    public static class UiKit
    {
        public static readonly Color Gold = new Color(1f, 0.76f, 0.30f), Ivory = new Color(0.97f, 0.96f, 0.93f), Soft = new Color(0.72f, 0.76f, 0.88f, 0.90f), Night = new Color(0.012f, 0.016f, 0.050f, 1f), Ember = new Color(1f, 0.60f, 0.20f);
        private static Font _body, _title;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _body = _title = null; _shined.Clear(); }

        // Fonts that come with Windows, with safe fallbacks elsewhere.
        public static Font Body => _body != null ? _body : (_body = Font.CreateDynamicFontFromOSFont(new[] { "Candara", "Optima", "Segoe UI", "Arial" }, 32));
        public static Font Title => _title != null ? _title : (_title = Font.CreateDynamicFontFromOSFont(new[] { "Constantia", "Palatino Linotype", "Georgia", "Times New Roman" }, 64));

        public static RectTransform Box(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(n).AddComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Fill(string n, Transform parent)
        {
            var rt = new GameObject(n).AddComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Picture(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Sprite s, Color c)
        {
            var i = Box(n, parent, anchor, pos, size).gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; return i;
        }

        public static Text Label(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string s, int fontSize, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool title = false, bool raw = false)
        {
            var t = Box(n, parent, anchor, pos, size).gameObject.AddComponent<LangText>(); t.Raw = raw;
            t.font = title ? Title : Body; t.fontSize = fontSize; t.color = c; t.alignment = align; t.text = s; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0.04f, 0.85f); sh.effectDistance = new Vector2(1.6f, -1.8f);
            return t;
        }

        /// <summary>Draws one key of the keyboard and returns the width it needs.</summary>
        public static float KeyCap(string k, Transform parent, int size, out RectTransform rt)
        {
            float h = size * 1.5f, w = Mathf.Max(h, k.Length * size * 0.62f * (k.Length > 6 ? 0.80f : 1f) + size * 0.75f);
            var cap = Picture("Key", parent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h), ProceduralUiIcons.KeyCap, Color.white); cap.type = Image.Type.Sliced; cap.pixelsPerUnitMultiplier = 64f / h; rt = cap.rectTransform;
            Label("K", cap.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, size * 0.02f), new Vector2(w, h), k, Mathf.RoundToInt(size * (k.Length > 1 ? 0.72f : 0.94f)), Ivory, TextAnchor.MiddleCenter, false, true).horizontalOverflow = HorizontalWrapMode.Overflow; return w;
        }

        /// <summary>*word* becomes gold, and [key] gets the name on the device in use.</summary>
        public static string Shine(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty; string done = Gild(GameInput.Words(Lang.T(s)));
            if (_shined.Count > 600) _shined.Clear(); _shined[done] = s; return done;
        }
        private static readonly Dictionary<string, string> _shined = new Dictionary<string, string>();
        /// <summary>Texts that went through Shine are translated already; the source lets them change their language later.</summary>
        public static bool WasShined(string s, out string source) { source = null; return s != null && _shined.TryGetValue(s, out source); }

        private static string Gild(string s)
        {
            if (s.IndexOf('*') < 0) return s;
            var b = new StringBuilder(); bool on = false;
            foreach (char ch in s) { if (ch == '*') { b.Append(on ? "</color>" : "<color=#FFC24D>"); on = !on; } else b.Append(ch); }
            if (on) b.Append("</color>");
            return b.ToString();
        }

        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }

    /// <summary>A centered line that can hold round key caps: "Press [E] to talk to *Toma*".</summary>
    public class KeyLine : MonoBehaviour
    {
        private readonly List<GameObject> _parts = new List<GameObject>();
        private string _shown;
        public float Width { get; private set; }
        public bool KeysOnly;
        private string _asked; private int _askedSize; private Color _askedColor;

        private void OnEnable() { GameInput.OnDeviceChanged += Again; Lang.Changed += Again; Again(); }
        private void OnDisable() { GameInput.OnDeviceChanged -= Again; Lang.Changed -= Again; }
        private void Again() { if (_asked != null) Set(_asked, _askedSize, _askedColor); }

        public void Set(string s, int size, Color color)
        {
            _asked = s; _askedSize = size; _askedColor = color; string key = s + size + GameInput.PadActive + PadButtons.PlayStation + Lang.Turkish + KeyBinds.Revision; if (key == _shown) return; _shown = key;
            foreach (var p in _parts) Destroy(p); _parts.Clear(); Width = 0f;
            if (string.IsNullOrEmpty(s)) return;
            s = GameInput.Sticks(Lang.T(s)); var items = new List<(RectTransform rt, float w)>(); bool gold = false; int i = 0;
            while (i < s.Length)
            {
                if (s[i] == '[')
                {
                    int e = s.IndexOf(']', i); if (e < 0) e = s.Length - 1;
                    string k = GameInput.Name(s.Substring(i + 1, e - i - 1)); i = e + 1;
                    if (GameInput.PadActive) { float pw = PadButtons.Draw(k, transform, size * 1.55f, out var pad); items.Add((pad, pw)); _parts.Add(pad.gameObject); if (KeysOnly) break; continue; }
                    float w = UiKit.KeyCap(k, transform, size, out var cap); items.Add((cap, w)); _parts.Add(cap.gameObject); if (KeysOnly) break; continue;
                }
                int n = i; while (n < s.Length && s[n] != '[' && s[n] != '*') n++;
                if (n > i && !KeysOnly)
                {
                    var t = UiKit.Label("T", transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, size * 1.4f), s.Substring(i, n - i), size, gold ? UiKit.Gold : color, TextAnchor.MiddleCenter, false, true); t.horizontalOverflow = HorizontalWrapMode.Overflow;
                    float w = Measure(t, s.Substring(i, n - i)); t.rectTransform.sizeDelta = new Vector2(w, size * 1.4f); items.Add((t.rectTransform, w)); _parts.Add(t.gameObject);
                }
                if (n < s.Length && s[n] == '*') { gold = !gold; n++; }
                i = n;
            }
            float gap = 0f; foreach (var it in items) Width += it.w + gap;
            float x = -Width * 0.5f; foreach (var it in items) { it.rt.anchoredPosition = new Vector2(x + it.w * 0.5f, 0f); x += it.w + gap; }
        }

        // preferredWidth drops spaces at the ends, which matter between two parts.
        private static float Measure(Text t, string s)
        {
            t.text = "|" + s + "|"; float a = t.preferredWidth; t.text = "||"; float b = t.preferredWidth; t.text = s; return a - b;
        }
    }
}
