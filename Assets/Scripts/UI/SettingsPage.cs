using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// The settings: one page for sound and screen, one for the keys. Works with the mouse, the keyboard and the controller.
    /// Used by the title screen, the pause menu and the pause of the story.
    /// </summary>
    public class SettingsPage : MonoBehaviour
    {
        private class Line
        {
            public RectTransform rt, track, prev, next; public Text label, value; public Image fill, knob; public Func<string> show; public Action<int> step; public Func<float> get; public Action<float> set; public Action heard;
        }

        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private const float TrackW = 420f, CellW = 142f, RowStep = 70f, KeysTop = 156f;

        private Action _back; private RectTransform _body, _band; private int _tab, _row, _col, _drag = -1, _born; private float _hold, _sample, _said; private bool _slid;
        private readonly Image[] _tabLines = new Image[2]; private readonly Text[] _tabNames = new Text[2]; private readonly List<Line> _lines = new List<Line>();
        private readonly RectTransform[,] _cells = new RectTransform[KeyBinds.Count, KeyBinds.Slots]; private readonly Image[,] _faces = new Image[KeyBinds.Count, KeyBinds.Slots]; private readonly Text[] _names = new Text[KeyBinds.Count]; private readonly Text[] _buttons = new Text[2];
        private Text _message; private KeyLine _hint; private bool _wait; private int _waitFrom; private string _hinted = "";

        /// <summary>For tests.</summary>
        public int Tab => _tab; public bool Waiting => _wait; public RectTransform Cell(int action, int slot) => _cells[action, slot]; public RectTransform Track(int line) => _lines[line].track; public RectTransform Button(int i) => _buttons[i].rectTransform; public RectTransform TabName(int i) => _tabNames[i].rectTransform;

        public void Begin(Action back)
        {
            _back = back; _born = Time.frameCount;
            for (int i = 0; i < 2; i++)
            {
                _tabNames[i] = UiKit.Label("Tab", transform, Mid, new Vector2(i == 0 ? -210f : 210f, 270f), new Vector2(380f, 56f), i == 0 ? "Sound and screen" : "Key bindings", 33, UiKit.Soft, TextAnchor.MiddleCenter, true);
                _tabLines[i] = UiKit.Picture("Line", transform, Mid, new Vector2(i == 0 ? -210f : 210f, 238f), new Vector2(330f, 5f), ProceduralUiIcons.SoftGlow, UiKit.Gold);
            }
            _hint = UiKit.Box("Hint", transform, new Vector2(0.5f, 0f), new Vector2(0f, 42f), Vector2.zero).gameObject.AddComponent<KeyLine>(); Open(0);
        }

        private void OnEnable() => GameInput.OnDeviceChanged += Again;
        private void OnDisable() { GameInput.OnDeviceChanged -= Again; if (_wait) { _wait = false; KeyBinds.Listen(false); } GameSettings.Keep(); }
        private void Again() { if (_body != null && _tab == 1 && !_wait) for (int a = 0; a < KeyBinds.Count; a++) for (int s = 0; s < KeyBinds.Slots; s++) Fill(a, s); }

        // ==================== BUILDING ====================
        private void Open(int tab)
        {
            if (_body != null) Destroy(_body.gameObject); _lines.Clear(); _tab = tab; _row = _col = 0; _drag = -1; _wait = false; _body = UiKit.Fill("Tab_" + tab, transform); _hinted = "";
            _band = UiKit.Picture("Band", _body, Mid, Vector2.zero, new Vector2(1240f, 104f), ProceduralUiIcons.SoftGlow, new Color(1f, 0.62f, 0.24f, 0.17f)).rectTransform;
            _message = UiKit.Label("Message", _body, new Vector2(0.5f, 0f), new Vector2(0f, 158f), new Vector2(1300f, 36f), "", 25, UiKit.Gold); _said = 0f;
            if (tab == 0) Sound(); else Keys();
        }

        private void Sound()
        {
            Option("Language / Dil", () => Lang.Turkish ? "T\u00fcrk\u00e7e" : "English", _ => Lang.Turkish = !Lang.Turkish);
            Slider("Music", () => GameSettings.Music, v => GameSettings.Music = v, null);
            Slider("Effects", () => GameSettings.Effects, v => GameSettings.Effects = v, () => ArpeggioMusicManager.Instance?.PlayCrit());
            Option("Screen shake", () => GameSettings.Shake ? "On" : "Off", _ => GameSettings.Shake = !GameSettings.Shake);
            Option("Controller vibration", () => GameSettings.Vibration ? "On" : "Off", _ => { GameSettings.Vibration = !GameSettings.Vibration; GameInput.Rumble(0.5f, 0.5f, 0.25f); });
            Option("Controller buttons", () => GameSettings.PadLook == 1 ? "Xbox" : GameSettings.PadLook == 2 ? "PlayStation" : "Automatic", d => GameSettings.PadLook = (GameSettings.PadLook + d + 3) % 3);
            Option("Display", () => Screen.fullScreen ? "Fullscreen" : "Window", _ => GameSettings.ToggleFullscreen());
            Option("Picture quality", () => PictureQuality.Name, PictureQuality.Choose);
            _buttons[0] = _buttons[1] = Bottom("Back", 0f);
        }

        private Line Base(string name)
        {
            float y = 160f - _lines.Count * 64f; var l = new Line { rt = UiKit.Box("Line", _body, Mid, new Vector2(0f, y), new Vector2(1160f, 63f)) }; l.label = UiKit.Label("Name", l.rt, Mid, new Vector2(-330f, 0f), new Vector2(480f, 50f), name, 33, UiKit.Soft, TextAnchor.MiddleLeft, true); _lines.Add(l); return l;
        }

        private void Option(string name, Func<string> show, Action<int> step)
        {
            var l = Base(name); l.show = show; l.step = step; l.value = UiKit.Label("Value", l.rt, Mid, new Vector2(250f, 0f), new Vector2(330f, 50f), "", 32, UiKit.Ivory);
            l.prev = Arrow(l.rt, 250f - TrackW * 0.5f, "\u2039"); l.next = Arrow(l.rt, 250f + TrackW * 0.5f, "\u203a");
        }

        private static RectTransform Arrow(Transform parent, float x, string sign) => UiKit.Label("Arrow", parent, Mid, new Vector2(x, 5f), new Vector2(90f, 70f), sign, 56, UiKit.Gold, TextAnchor.MiddleCenter, false, true).rectTransform;

        private void Slider(string name, Func<float> get, Action<float> set, Action heard)
        {
            var l = Base(name); l.get = get; l.set = set; l.heard = heard; l.track = UiKit.Box("Track", l.rt, Mid, new Vector2(250f, 0f), new Vector2(TrackW, 60f)); UiKit.Picture("Back", l.track, Mid, Vector2.zero, new Vector2(TrackW + 20f, 24f), ProceduralUiIcons.Pill((int)TrackW + 20, 24, true), new Color(1f, 0.90f, 0.78f));
            l.fill = UiKit.Picture("Fill", l.track, Mid, Vector2.zero, new Vector2(TrackW, 10f), ProceduralUiIcons.Pill((int)TrackW, 10, false), UiKit.Gold); l.fill.type = Image.Type.Filled; l.fill.fillMethod = Image.FillMethod.Horizontal;
            l.knob = UiKit.Picture("Knob", l.track, Mid, Vector2.zero, Vector2.one * 34f, ProceduralUiIcons.PadDisc, UiKit.Ivory); l.value = UiKit.Label("Value", l.rt, Mid, new Vector2(530f, 0f), new Vector2(130f, 50f), "", 30, UiKit.Ivory, TextAnchor.MiddleCenter, false, true);
        }

        private Text Bottom(string name, float x) => UiKit.Label("Button", _body, new Vector2(0.5f, 0f), new Vector2(x, 104f), new Vector2(380f, 54f), name, 34, UiKit.Soft, TextAnchor.MiddleCenter, true);

        private void Keys()
        {
            for (int side = 0; side < 2; side++) for (int s = 0; s < KeyBinds.Slots; s++) UiKit.Label("Head", _body, Mid, new Vector2(CellX(side, s), KeysTop + 48f), new Vector2(CellW, 28f), s == 0 ? "Key" : s == 1 ? "Second key" : "Controller", 20, UiKit.Gold);
            for (int a = 0; a < KeyBinds.Count; a++)
            {
                int side = a / 7; float y = KeysTop - a % 7 * RowStep; _names[a] = UiKit.Label("Name", _body, Mid, new Vector2(CellX(side, 0) - 220f, y), new Vector2(280f, 44f), KeyBinds.Title((GameAction)a), 28, UiKit.Soft, TextAnchor.MiddleLeft);
                for (int s = 0; s < KeyBinds.Slots; s++) { _faces[a, s] = UiKit.Picture("Cell", _body, Mid, new Vector2(CellX(side, s), y), new Vector2(CellW - 8f, 58f), ProceduralUiIcons.Pill((int)CellW - 8, 58, true), new Color(0.62f, 0.66f, 0.84f, 0.55f)); _cells[a, s] = _faces[a, s].rectTransform; Fill(a, s); }
            }
            _buttons[0] = Bottom("Reset to defaults", -230f); _buttons[1] = Bottom("Back", 230f);
        }

        private static float CellX(int side, int slot) => (side == 0 ? -466f : 474f) + slot * CellW;

        private void Fill(int a, int s)
        {
            var cell = _cells[a, s]; if (cell == null) return; for (int i = cell.childCount - 1; i >= 0; i--) Destroy(cell.GetChild(i).gameObject); string code = KeyBinds.Code((GameAction)a, s);
            if (s == KeyBinds.PadSlot) { PadButtons.Draw(code == "" ? "LS" : code, cell, 40f, out var pad); if (code == "") pad.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.35f); }
            else if (code != "") UiKit.KeyCap(KeyBinds.Show(code), cell, 25, out _); else UiKit.Label("None", cell, Mid, Vector2.zero, new Vector2(CellW, 40f), "+", 28, new Color(0.72f, 0.76f, 0.88f, 0.45f), TextAnchor.MiddleCenter, false, true);
        }

        // ==================== USING ====================
        private int Rows => _tab == 0 ? _lines.Count : 7;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; if (_said > 0f && (_said -= dt) <= 0f) _message.text = ""; Look(dt); if (_wait) { Catch(); return; } if (Time.frameCount <= _born + 1) return;
            bool click = GameInput.Clicked(out Vector2 at); if (!GameInput.PadActive && Mouse(at, click, dt)) return;
            int step = GameInput.TabStep; if (step != 0) { Tick(); Open((_tab + step + 2) % 2); return; }
            if (GameInput.Back) { _back(); return; }
            if (GameInput.DownStep) { Tick(); _row = _row >= Rows ? 0 : _row + 1; if (_row == Rows && _tab == 1) _col = _col < 3 ? 0 : 1; else if (_row == 0 && _tab == 1) _col = _col > 1 ? 3 : _col * 3; }
            if (GameInput.Up) { Tick(); bool low = _row >= Rows; _row = _row == 0 ? Rows : _row - 1; if (_tab == 1) { if (low) _col = _col * 3; else if (_row == Rows) _col = _col < 3 ? 0 : 1; } }
            bool left = GameInput.Left, right = GameInput.Right, go = GameInput.Confirm;
            if (_row >= Rows) { if (_tab == 1 && (left || right)) { Tick(); _col = right ? 1 : 0; } if (go) Press(_tab == 0 ? 1 : Mathf.Clamp(_col, 0, 1)); return; }
            if (_tab == 1)
            {
                if (left || right) { Tick(); _col = (_col + (right ? 1 : 5)) % 6; } int a = _row + _col / 3 * 7, s = _col % 3; if (go) Ask(a, s); else if (GameInput.Erase) Empty(a, s); return;
            }
            var l = _lines[_row]; if (l.set == null) { if (left || right || go) { Tick(); l.step(left ? -1 : 1); } return; }
            // A push moves the knob by five, holding it down lets it glide.
            float want = GameInput.Move; if (left || right) { l.set(Mathf.Clamp01(Mathf.Round((l.get() + (right ? 0.05f : -0.05f)) * 20f) / 20f)); _hold = 0f; _slid = true; if (l.heard == null) Tick(); }
            else if (Mathf.Abs(want) > 0.3f) { _hold += dt; if (_hold > 0.35f) { l.set(Mathf.Clamp01(l.get() + Mathf.Sign(want) * dt * 0.7f)); _slid = true; } } else _hold = 0f;
            Sample(l, dt);
        }

        private bool Mouse(Vector2 at, bool click, float dt)
        {
            if (_drag >= 0)
            {
                var l = _lines[_drag]; if (!GameInput.ClickHeld) { _drag = -1; l.heard?.Invoke(); GameSettings.Keep(); return true; }
                RectTransformUtility.ScreenPointToLocalPointInRectangle(l.track, at, null, out var p); Slide(l, p.x); return true;
            }
            for (int i = 0; i < 2; i++) if (i != _tab && click && MenuUI.Hit(_tabNames[i].rectTransform, at)) { Tick(); Open(i); return true; }
            for (int i = _tab == 0 ? 1 : 0; i < 2; i++) if (MenuUI.Hit(_buttons[i].rectTransform, at)) { if (GameInput.PointerMoved || click) { _row = Rows; _col = i; } if (click) { Press(i); return true; } return false; }
            if (_tab == 0)
            {
                for (int i = 0; i < _lines.Count; i++)
                {
                    var l = _lines[i]; if (!MenuUI.Hit(l.rt, at)) continue; if (GameInput.PointerMoved || click) _row = i; if (!click) return false;
                    if (l.set == null) { Tick(); l.step(MenuUI.Hit(l.prev, at) ? -1 : 1); return true; }
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(l.track, at, null, out var p); if (Mathf.Abs(p.x) < TrackW * 0.5f + 26f) { _drag = i; Slide(l, p.x); } return true; // a quick tap on a touchpad is over before the next picture
                }
                return false;
            }
            for (int a = 0; a < KeyBinds.Count; a++) for (int s = 0; s < KeyBinds.Slots; s++) if (MenuUI.Hit(_cells[a, s], at)) { if (GameInput.PointerMoved || click) { _row = a % 7; _col = a / 7 * 3 + s; } if (click) { Ask(a, s); return true; } return false; }
            return false;
        }

        private static void Slide(Line l, float x) => l.set(Mathf.Round(Mathf.Clamp01(x / TrackW + 0.5f) * 100f) / 100f);
        private void Sample(Line l, float dt) { _sample -= dt; if (!_slid || _sample > 0f) return; _slid = false; _sample = 0.14f; l.heard?.Invoke(); }
        private static void Tick() => ArpeggioMusicManager.Instance?.PlayTick(3);
        private void Tell(string s, float seconds = 3.5f) { _message.text = s; _said = seconds; }

        private void Press(int button) { Tick(); if (_tab == 0 || button == 1) { _back(); return; } KeyBinds.Reset(); Again(); Tell("Every key is back where it was."); }

        // ==================== A NEW KEY ====================
        private void Ask(int a, int s)
        {
            if (s == KeyBinds.PadSlot && !KeyBinds.HasPad((GameAction)a)) { Tell("Walking and climbing always belong to the stick."); return; }
            if (s == KeyBinds.PadSlot && UnityEngine.InputSystem.Gamepad.current == null) { Tell("No controller is connected."); return; }
            Tick(); _row = a % 7; _col = a / 7 * 3 + s; _wait = true; _waitFrom = Time.frameCount; KeyBinds.Listen(true); Tell(s == KeyBinds.PadSlot ? "Press the new button on the controller" : "Press the new key or mouse button", 999f);
            var cell = _cells[a, s]; for (int i = cell.childCount - 1; i >= 0; i--) Destroy(cell.GetChild(i).gameObject); UiKit.Label("Wait", cell, Mid, Vector2.zero, new Vector2(CellW, 40f), ". . .", 32, UiKit.Gold, TextAnchor.MiddleCenter, true, true);
        }

        private void Catch()
        {
            if (Time.frameCount <= _waitFrom) return; int a = _row + _col / 3 * 7, s = _col % 3; var kb = UnityEngine.InputSystem.Keyboard.current; var pad = UnityEngine.InputSystem.Gamepad.current;
            bool away = kb != null && kb.escapeKey.wasPressedThisFrame || pad != null && pad.startButton.wasPressedThisFrame; string code = away ? "" : KeyBinds.Pressed(s == KeyBinds.PadSlot); if (!away && code == "") return;
            _wait = false; KeyBinds.Listen(false); if (away) { Tell("", 0.1f); Again(); return; }
            var poor = KeyBinds.Set((GameAction)a, s, code); Again(); if (poor.HasValue) { ArpeggioMusicManager.Instance?.PlayMiss(); Tell(Lang.T(KeyBinds.Title(poor.Value)) + ":  " + Lang.T("this is its only key. Give it another one first."), 5f); } else { ArpeggioMusicManager.Instance?.PlayTick(4); Tell("", 0.1f); }
        }

        private void Empty(int a, int s) { if (KeyBinds.Clear((GameAction)a, s)) { Tick(); Again(); } else if (s != KeyBinds.PadSlot && KeyBinds.Code((GameAction)a, s) != "") Tell("Every action keeps at least one key."); }

        // ==================== DRAWING ====================
        private void Look(float dt)
        {
            for (int i = 0; i < 2; i++) { _tabNames[i].color = Color.Lerp(_tabNames[i].color, i == _tab ? Color.white : UiKit.Soft, dt * 14f); var c = UiKit.Gold; c.a = i == _tab ? 1f : 0f; _tabLines[i].color = Color.Lerp(_tabLines[i].color, c, dt * 14f); }
            bool low = _row >= Rows; float k = Mathf.Min(1f, dt * 18f); Vector2 to;
            if (low) to = new Vector2(_tab == 0 ? 0f : _col == 0 ? -230f : 230f, 104f - ((RectTransform)transform).rect.height * 0.5f); else to = _tab == 0 ? _lines[_row].rt.anchoredPosition : new Vector2(CellX(_col / 3, 0) - 40f + CellW, KeysTop - _row * RowStep); _band.anchoredPosition = Vector2.Lerp(_band.anchoredPosition, to, k); _band.sizeDelta = Vector2.Lerp(_band.sizeDelta, new Vector2(low ? 520f : _tab == 0 ? 1300f : 940f, 108f), k);
            for (int i = _tab == 0 ? 1 : 0; i < 2; i++) { bool on = low && (_tab == 0 || _col == i); _buttons[i].color = Color.Lerp(_buttons[i].color, on ? Color.white : UiKit.Soft, k); _buttons[i].rectTransform.localScale = Vector3.Lerp(_buttons[i].rectTransform.localScale, Vector3.one * (on ? 1.07f : 1f), k); }
            string hint = _wait ? "[Esc|Menu]  Leave it as it was" : _tab == 0 ? "[Tab|RB]  Key bindings        [Esc|B]  Back" : "[Enter|A]  Change        [Del|X]  Empty        [Tab|RB]  Sound and screen        [Esc|B]  Back"; if (hint != _hinted) { _hinted = hint; _hint.Set(hint, 22, UiKit.Soft); }
            if (_tab == 0)
            {
                for (int i = 0; i < _lines.Count; i++)
                {
                    var l = _lines[i]; bool on = i == _row; l.label.color = Color.Lerp(l.label.color, on ? Color.white : UiKit.Soft, k);
                    if (l.set != null) { float v = l.get(); l.fill.fillAmount = v; l.knob.rectTransform.anchoredPosition = new Vector2((v - 0.5f) * TrackW, 0f); l.knob.rectTransform.localScale = Vector3.one * (_drag == i ? 1.22f : on ? 1.08f : 0.92f); l.value.text = Mathf.RoundToInt(v * 100f) + "%"; continue; }
                    l.value.text = l.show(); var c = UiKit.Gold; c.a = on ? 1f : 0.35f; l.prev.GetComponent<Text>().color = l.next.GetComponent<Text>().color = c;
                }
                return;
            }
            for (int a = 0; a < KeyBinds.Count; a++)
            {
                bool mine = !low && a % 7 == _row && a / 7 == _col / 3; _names[a].color = Color.Lerp(_names[a].color, mine ? Color.white : UiKit.Soft, k);
                for (int s = 0; s < KeyBinds.Slots; s++) { bool on = mine && _col % 3 == s; var c = on ? _wait ? new Color(1f, 0.76f, 0.30f, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 7f)) : UiKit.Gold : new Color(0.62f, 0.66f, 0.84f, 0.50f); _faces[a, s].color = Color.Lerp(_faces[a, s].color, c, k); _cells[a, s].localScale = Vector3.Lerp(_cells[a, s].localScale, Vector3.one * (on ? 1.07f : 1f), k); }
            }
        }
    }
}
