using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Arpeggio
{
    /// <summary>Everything the player may put on another button.</summary>
    public enum GameAction { Left, Right, Climb, Lower, Jump, Hat, Dash, Slash, Arc, Smash, Use, Guide, Journal, Map }

    /// <summary>
    /// Which button does what. Every action has three places: two for the keyboard and the mouse, one for the controller.
    /// Menus, Esc and the start button always stay as they are, so nobody can lock themselves out.
    /// </summary>
    public static class KeyBinds
    {
        public const int Count = 14, Slots = 3, PadSlot = 2;
        // Keyboard names are those of the Key enum, except for the pairs (Shift, Ctrl, Alt) and the mouse. Controller names are printed on the controller.
        private static readonly string[,] Defaults =
        {
            { "A", "LeftArrow", "" }, { "D", "RightArrow", "" }, { "W", "UpArrow", "" }, { "S", "DownArrow", "" },
            { "Space", "", "A" }, { "F", "", "LT" }, { "L", "Shift", "RT" }, { "J", "Mouse1", "X" }, { "K", "Mouse2", "B" }, { "Q", "", "RB" },
            { "E", "", "Y" }, { "G", "", "RS" }, { "N", "", "LB" }, { "M", "Tab", "View" }
        };
        /// <summary>The letter under which the texts of the game know an action.</summary>
        private static readonly string[] Tokens = { "A", "D", "W", "S", "Space", "F", "L", "J", "K", "Q", "E", "G", "N", "M" };
        private static readonly string[] Titles = { "Walk left", "Walk right", "Climb up, jump", "Climb down", "Jump", "Hat: glide, shield", "Wind Dash", "Slash", "Spirit Arc", "Chord Smash", "Talk, listen, use", "Call Do", "Notebook", "Map" };
        private static readonly string[] PadCodes = { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "LS", "RS", "View" };

        private static string[,] _now; private static readonly Dictionary<string, Key> _keys = new Dictionary<string, Key>(); private static int _loudAt = -1; private static bool _listening;
        /// <summary>Goes up with every change, so that drawn key names know when they are old.</summary>
        public static int Revision { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _now = null; Revision = 0; _listening = false; _loudAt = -1; }

        private static string Pref(int a) => "arpeggio_bind_" + (GameAction)a;
        private static string[,] Now
        {
            get
            {
                if (_now != null) return _now; _now = (string[,])Defaults.Clone();
                for (int a = 0; a < Count; a++) { var saved = PlayerPrefs.GetString(Pref(a), "").Split(','); if (saved.Length == Slots) for (int s = 0; s < Slots; s++) _now[a, s] = Known(saved[s], s) ? saved[s] : Defaults[a, s]; }
                return _now;
            }
        }

        private static bool Known(string code, int slot) => code == "" || (slot == PadSlot ? Array.IndexOf(PadCodes, code) >= 0 : code == "Shift" || code == "Ctrl" || code == "Alt" || code.StartsWith("Mouse") && code.Length == 6 && code[5] >= '1' && code[5] <= '5' || Enum.TryParse(code, out Key _));

        public static string Title(GameAction a) => Titles[(int)a];
        public static string Code(GameAction a, int slot) => Now[(int)a, slot];
        public static bool HasPad(GameAction a) => Defaults[(int)a, PadSlot] != "";
        public static bool IsDefault { get { for (int a = 0; a < Count; a++) for (int s = 0; s < Slots; s++) if (Now[a, s] != Defaults[a, s]) return false; return true; } }

        // ==================== READING ====================
        /// <summary>While the settings wait for a new key, that key must not do anything else.</summary>
        public static bool Quiet => _listening || Time.frameCount <= _loudAt;
        public static void Listen(bool on) { _listening = on; if (!on) _loudAt = Time.frameCount + 1; }

        public static bool Down(GameAction a) { if (Quiet) return false; for (int s = 0; s < Slots; s++) if (Any(Now[(int)a, s], s == PadSlot, true)) return true; return false; }
        public static bool Held(GameAction a) { if (Quiet) return false; for (int s = 0; s < Slots; s++) if (Any(Now[(int)a, s], s == PadSlot, false)) return true; return false; }
        /// <summary>Keys only: walking and climbing with the controller belongs to the stick.</summary>
        public static bool KeyHeld(GameAction a) => !Quiet && (Any(Now[(int)a, 0], false, false) || Any(Now[(int)a, 1], false, false));
        /// <summary>For menus: a walking key also walks through a menu, unless menus use that key for something else.</summary>
        public static bool MenuDown(GameAction a) { if (Quiet) return false; for (int s = 0; s < PadSlot; s++) { string c = Now[(int)a, s]; if (c != "Space" && c != "Enter" && c != "E" && c != "X" && !c.StartsWith("Mouse") && Any(c, false, true)) return true; } return false; }
        /// <summary>A key with a fixed job loses it when the player gives it another one.</summary>
        public static bool Free(string code) { for (int a = 0; a < Count; a++) for (int s = 0; s < PadSlot; s++) if (Now[a, s] == code) return false; return true; }

        private static bool Any(string code, bool pad, bool down)
        {
            if (code == "") return false; if (pad) return Is(PadButton(code), down); var kb = Keyboard.current;
            if (code[0] == 'M' && code.StartsWith("Mouse")) { var m = Mouse.current; return m != null && Is(code[5] == '1' ? m.leftButton : code[5] == '2' ? m.rightButton : code[5] == '3' ? m.middleButton : code[5] == '4' ? m.backButton : m.forwardButton, down); }
            if (kb == null) return false; if (code == "Shift") return Is(kb.leftShiftKey, down) || Is(kb.rightShiftKey, down); if (code == "Ctrl") return Is(kb.leftCtrlKey, down) || Is(kb.rightCtrlKey, down); if (code == "Alt") return Is(kb.leftAltKey, down) || Is(kb.rightAltKey, down);
            if (!_keys.TryGetValue(code, out var key)) _keys[code] = key = Enum.TryParse(code, out Key k) ? k : Key.None; return key != Key.None && Is(kb[key], down);
        }

        private static bool Is(ButtonControl b, bool down) => b != null && (down ? b.wasPressedThisFrame : b.isPressed);

        private static ButtonControl PadButton(string code)
        {
            var p = Gamepad.current; if (p == null) return null;
            switch (code) { case "A": return p.buttonSouth; case "B": return p.buttonEast; case "X": return p.buttonWest; case "Y": return p.buttonNorth; case "LB": return p.leftShoulder; case "RB": return p.rightShoulder; case "LT": return p.leftTrigger; case "RT": return p.rightTrigger; case "LS": return p.leftStickButton; case "RS": return p.rightStickButton; case "View": return p.selectButton; default: return null; }
        }

        // ==================== NAMES ====================
        /// <summary>Does this word in a text stand for an action?</summary>
        public static bool Of(string token, out GameAction a)
        {
            if (token == "SPACE") token = "Space"; else if (token == "LMB / J") token = "J"; else if (token == "RMB / K") token = "K"; else if (token == "Shift" || token == "Shift / L") token = "L";
            int i = Array.IndexOf(Tokens, token); a = (GameAction)Mathf.Max(0, i); return i >= 0;
        }

        /// <summary>The name of the button that does what the token stands for.</summary>
        public static string Name(string token, GameAction a, bool pad)
        {
            if (pad) return HasPad(a) ? Code(a, PadSlot) : "LS"; string first = Code(a, 0), second = Code(a, 1); if (second != "" && (a == GameAction.Slash || a == GameAction.Arc || a == GameAction.Dash)) return Show(second); // the mouse and Shift lie better in the hand
            string code = first == token || second == token ? token : first != "" ? first : second; return Show(code);
        }

        /// <summary>What is printed on a key.</summary>
        public static string Show(string code)
        {
            switch (code)
            {
                case "LeftArrow": return "\u2190"; case "RightArrow": return "\u2192"; case "UpArrow": return "\u2191"; case "DownArrow": return "\u2193"; case "Mouse1": return Lang.T("Left click"); case "Mouse2": return Lang.T("Right click"); case "Mouse3": return Lang.T("Wheel click"); case "Mouse4": return Lang.T("Mouse 4"); case "Mouse5": return Lang.T("Mouse 5");
                case "Backspace": return "Back"; case "CapsLock": return "Caps"; case "PageUp": return "PgUp"; case "PageDown": return "PgDn"; case "Delete": return "Del"; case "Insert": return "Ins"; case "NumpadEnter": return "Num Enter"; case "NumpadPlus": return "Num +"; case "NumpadMinus": return "Num -"; case "NumpadMultiply": return "Num *"; case "NumpadDivide": return "Num /"; case "NumpadPeriod": return "Num ,";
            }
            if (code.StartsWith("Digit")) return code.Substring(5); if (code.StartsWith("Numpad")) return "Num " + code.Substring(6); if (code.Length == 0 || code.Length > 1 && !Printed(code)) return code;
            // Letters and signs sit in other places on other keyboards; the keyboard itself knows what is printed there.
            var kb = Keyboard.current; if (kb == null || !Enum.TryParse(code, out Key k)) return code; string s = kb[k].displayName; if (string.IsNullOrEmpty(s) || s.Length > 2 || s[0] < '!') return code; return s == "i" ? "\u0130" : s == "\u0131" ? "I" : s.ToUpper(CultureInfo.InvariantCulture);
        }
        private static bool Printed(string code) => code == "Backquote" || code == "Quote" || code == "Semicolon" || code == "Comma" || code == "Period" || code == "Slash" || code == "Backslash" || code == "LeftBracket" || code == "RightBracket" || code == "Minus" || code == "Equals" || code.StartsWith("OEM");

        // ==================== CHANGING ====================
        /// <summary>The button that was pressed in this frame, or nothing. Esc and Start never count: they lead out.</summary>
        public static string Pressed(bool pad)
        {
            if (pad) { foreach (var c in PadCodes) if (Is(PadButton(c), true)) return c; return ""; }
            var m = Mouse.current; if (m != null) for (int i = 1; i <= 5; i++) if (Any("Mouse" + i, false, true)) return "Mouse" + i;
            var kb = Keyboard.current; if (kb == null) return ""; if (Any("Shift", false, true)) return "Shift"; if (Any("Ctrl", false, true)) return "Ctrl"; if (Any("Alt", false, true)) return "Alt";
            foreach (var k in kb.allKeys) if (k != null && k.wasPressedThisFrame && k.keyCode != Key.Escape && k.keyCode != Key.LeftMeta && k.keyCode != Key.RightMeta && k.keyCode != Key.ContextMenu && k.keyCode != Key.PrintScreen && k.keyCode != Key.IMESelected) return k.keyCode.ToString(); return "";
        }

        /// <summary>
        /// Gives an action a button. If another action had it, the two change places. Returns the action that would be left with nothing, and then changes nothing.
        /// </summary>
        public static GameAction? Set(GameAction a, int slot, string code)
        {
            int at = (int)a; string old = Now[at, slot]; if (old == code) return null; int from = slot == PadSlot ? PadSlot : 0, to = slot == PadSlot ? PadSlot : PadSlot - 1;
            for (int b = 0; b < Count; b++) for (int s = from; s <= to; s++)
            {
                if (Now[b, s] != code) continue;
                if (b != at && old == "" && !(s != PadSlot && Now[b, 1 - s] != "")) return (GameAction)b; Now[b, s] = old;
            }
            Now[at, slot] = code; Keep(); return null;
        }

        /// <summary>Empties a place. The last key of an action stays.</summary>
        public static bool Clear(GameAction a, int slot) { if (slot == PadSlot || Now[(int)a, slot] == "" || Now[(int)a, 1 - slot] == "") return false; Now[(int)a, slot] = ""; Keep(); return true; }

        public static void Reset() { for (int a = 0; a < Count; a++) PlayerPrefs.DeleteKey(Pref(a)); PlayerPrefs.Save(); _now = null; Changed(); }

        private static void Keep() { for (int a = 0; a < Count; a++) PlayerPrefs.SetString(Pref(a), $"{Now[a, 0]},{Now[a, 1]},{Now[a, 2]}"); PlayerPrefs.Save(); Changed(); }
        private static void Changed() { Revision++; GameInput.NamesChanged(); }
    }
}
