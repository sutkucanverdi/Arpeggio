using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Arpeggio
{
    /// <summary>
    /// One place for every button in the game. Keyboard, mouse and an Xbox or PlayStation controller work side by side;
    /// whichever was touched last decides which button names the screen shows.
    /// </summary>
    [DefaultExecutionOrder(-300)] // everybody else reads the result in the same frame
    public class GameInput : MonoBehaviour
    {
        // ==================== WHICH DEVICE ====================
        public static bool PadActive { get; private set; }
        public static event Action OnDeviceChanged;

        private static bool _signs; private static GameInput _runner; private static Vector2Int _nav, _held; private static float _repeat, _low, _high, _rumble;
        private static Keyboard Kb => Keyboard.current; private static Gamepad Pad => Gamepad.current; private static Mouse Ms => Mouse.current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { PadActive = _signs = false; OnDeviceChanged = null; _runner = null; _nav = _held = Vector2Int.zero; _repeat = _low = _high = _rumble = 0f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot() { if (_runner != null) return; var go = new GameObject("_GameInput"); DontDestroyOnLoad(go); _runner = go.AddComponent<GameInput>(); }

        private void OnEnable() => InputSystem.onDeviceChange += DeviceChanged;
        private void OnDisable() { InputSystem.onDeviceChange -= DeviceChanged; StopRumble(); Cursor.visible = true; }
        private void OnApplicationFocus(bool focus) { if (!focus) StopRumble(); }

        private static void DeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad)) return; var gm = GameManager.Instance;
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected) gm?.ShowSubtleToast("Controller connected", 2.4f);
            if (change != InputDeviceChange.Removed && change != InputDeviceChange.Disconnected || !PadActive) return;
            Use(false); if (gm != null && gm.IsGameplayActive) MenuUI.Instance?.OpenPause(); // batteries die in the worst moments
        }

        private static void Use(bool pad) { if (PadActive == pad) return; PadActive = pad; Cursor.visible = !pad; if (!pad) StopRumble(); OnDeviceChanged?.Invoke(); }

        private void Update()
        {
            var p = Pad; float dt = Time.unscaledDeltaTime;
            if (Kb != null && Kb.anyKey.wasPressedThisFrame || Ms != null && (Ms.leftButton.wasPressedThisFrame || Ms.rightButton.wasPressedThisFrame || Ms.delta.ReadValue().sqrMagnitude > 16f)) Use(false);
            if (p != null && PadTouched(p)) Use(true); if (PadButtons.PlayStation != _signs) { _signs = !_signs; NamesChanged(); }

            // Menus: one step per push, then a steady walk while the stick is held.
            var dir = Vector2Int.zero;
            if (p != null)
            {
                Vector2 d = p.dpad.ReadValue(); if (d.sqrMagnitude < 0.2f) { d = p.leftStick.ReadValue(); if (d.magnitude < (_held == Vector2Int.zero ? 0.55f : 0.38f)) d = Vector2.zero; }
                if (d != Vector2.zero) dir = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2Int(d.x > 0f ? 1 : -1, 0) : new Vector2Int(0, d.y > 0f ? 1 : -1);
            }
            _nav = Vector2Int.zero; if (KeyBinds.Quiet) { _held = dir; _repeat = 0.42f; dir = _held; }
            if (dir != _held) { _held = dir; _nav = dir; _repeat = 0.42f; }
            else if (dir != Vector2Int.zero && (_repeat -= dt) <= 0f) { _nav = dir; _repeat = 0.13f; }

            if (_rumble > 0f && (_rumble -= dt) <= 0f) StopRumble();
        }

        private static bool PadTouched(Gamepad p) =>
            p.buttonSouth.isPressed || p.buttonEast.isPressed || p.buttonWest.isPressed || p.buttonNorth.isPressed || p.startButton.isPressed || p.selectButton.isPressed
            || p.leftShoulder.isPressed || p.rightShoulder.isPressed || p.leftTrigger.isPressed || p.rightTrigger.isPressed || p.dpad.ReadValue().sqrMagnitude > 0.2f
            || p.leftStick.ReadValue().sqrMagnitude > 0.16f || p.rightStick.ReadValue().sqrMagnitude > 0.16f;

        // ==================== SMALL HELPERS ====================
        private static bool Down(ButtonControl b) => b != null && b.wasPressedThisFrame && !KeyBinds.Quiet;
        private static bool Held(ButtonControl b) => b != null && b.isPressed && !KeyBinds.Quiet;
        /// <summary>The player has moved a button: every name on the screen is drawn again.</summary>
        public static void NamesChanged() => OnDeviceChanged?.Invoke();

        // ==================== PLAYING ====================
        /// <summary>-1 to 1. The further the stick is pushed, the faster the cat goes: slow steps, a walk, and near the edge a run.</summary>
        public static float Move
        {
            get
            {
                float x = (KeyBinds.KeyHeld(GameAction.Right) ? 1f : 0f) - (KeyBinds.KeyHeld(GameAction.Left) ? 1f : 0f); if (Pad == null || x != 0f) return x;
                float d = Pad.dpad.ReadValue().x; if (Mathf.Abs(d) > 0.4f) return Mathf.Sign(d);
                Vector2 s = Pad.leftStick.ReadValue(); float most = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y)), a = most < 0.01f ? 0f : Mathf.Abs(s.x) * s.magnitude / most; // a full push at a slant still runs
                if (a < 0.18f) return 0f; return Mathf.Sign(s.x) * (a < 0.62f ? Mathf.Lerp(0.17f, 0.42f, Mathf.InverseLerp(0.18f, 0.62f, a)) : Mathf.Lerp(0.42f, 1f, Mathf.InverseLerp(0.62f, 0.90f, a)));
            }
        }

        public static bool JumpDown => KeyBinds.Down(GameAction.Jump) || KeyBinds.Down(GameAction.Climb);
        public static bool JumpHeld => KeyBinds.Held(GameAction.Jump) || KeyBinds.Held(GameAction.Climb);
        /// <summary>Up and down along something the cat holds on to: -1 to 1.</summary>
        public static float Climb
        {
            get
            {
                float y = (KeyBinds.KeyHeld(GameAction.Climb) ? 1f : 0f) - (KeyBinds.KeyHeld(GameAction.Lower) ? 1f : 0f); if (Pad == null || y != 0f) return y;
                float d = Pad.dpad.ReadValue().y; if (Mathf.Abs(d) > 0.4f) return Mathf.Sign(d); float s = Pad.leftStick.ReadValue().y; return Mathf.Abs(s) < 0.42f ? 0f : Mathf.Sign(s) * Mathf.InverseLerp(0.30f, 0.80f, Mathf.Abs(s));
            }
        }
        /// <summary>Letting go of a wall: only the jump button, because W climbs.</summary>
        public static bool LeapDown => KeyBinds.Down(GameAction.Jump);
        /// <summary>The straw hat: a parachute in the air, a shield on the ground, for as long as it is held.</summary>
        public static bool GlideDown => KeyBinds.Down(GameAction.Hat);
        public static bool GlideHeld => KeyBinds.Held(GameAction.Hat);
        /// <summary>Calls Do, the little note that knows the way.</summary>
        public static bool GuideDown => KeyBinds.Down(GameAction.Guide);
        public static bool SlashDown => KeyBinds.Down(GameAction.Slash);
        public static bool ArcDown => KeyBinds.Down(GameAction.Arc);
        public static bool DashDown => KeyBinds.Down(GameAction.Dash);
        public static bool SmashDown => KeyBinds.Down(GameAction.Smash);
        public static bool UseDown => KeyBinds.Down(GameAction.Use);
        /// <summary>Listening to a voice: the same button, for as long as it is held.</summary>
        public static bool UseHeld => KeyBinds.Held(GameAction.Use);
        public static bool PauseDown => Down(Kb?.escapeKey) || Down(Pad?.startButton);
        public static bool MapDown => KeyBinds.Down(GameAction.Map);
        public static bool JournalDown => KeyBinds.Down(GameAction.Journal);
        public static bool HelpDown => Down(Kb?.hKey) && KeyBinds.Free("H");

        // ==================== MENUS AND TALKING ====================
        public static bool Up => Down(Kb?.wKey) || Down(Kb?.upArrowKey) || KeyBinds.MenuDown(GameAction.Climb) || _nav.y > 0;
        public static bool DownStep => Down(Kb?.sKey) || Down(Kb?.downArrowKey) || KeyBinds.MenuDown(GameAction.Lower) || _nav.y < 0;
        public static bool Left => Down(Kb?.aKey) || Down(Kb?.leftArrowKey) || KeyBinds.MenuDown(GameAction.Left) || _nav.x < 0;
        public static bool Right => Down(Kb?.dKey) || Down(Kb?.rightArrowKey) || KeyBinds.MenuDown(GameAction.Right) || _nav.x > 0;
        /// <summary>From one tab of a page to the next.</summary>
        public static int TabStep => Down(Kb?.tabKey) || Down(Pad?.rightShoulder) ? 1 : Down(Pad?.leftShoulder) ? -1 : 0;
        public static bool Confirm => Down(Kb?.enterKey) || Down(Kb?.spaceKey) || Down(Kb?.eKey) || Down(Pad?.buttonSouth);
        public static bool ConfirmHeld => Held(Kb?.enterKey) || Held(Kb?.eKey) || Held(Pad?.buttonSouth);
        public static bool Back => Down(Kb?.escapeKey) || Down(Pad?.buttonEast) || Down(Pad?.startButton);
        public static bool Erase => Down(Kb?.deleteKey) || Down(Kb?.xKey) || Down(Pad?.buttonWest);
        public static bool NextLine => Confirm || UseDown || Down(Ms?.leftButton);
        /// <summary>Leaves the singing stones.</summary>
        public static bool LeaveStones => Down(Kb?.escapeKey) || Down(Pad?.buttonEast);
        public static bool SkipTalk => Down(Pad?.buttonEast);

        public static bool SkipHeld => UseHeld || Held(Kb?.eKey) || Held(Kb?.spaceKey) || Held(Kb?.enterKey) || Held(Ms?.leftButton)
            || Pad != null && (Held(Pad.buttonSouth) || Held(Pad.buttonEast) || Held(Pad.buttonWest) || Held(Pad.buttonNorth));
        public static bool AnyDown => Kb != null && Kb.anyKey.wasPressedThisFrame || Down(Ms?.leftButton)
            || Pad != null && (Down(Pad.buttonSouth) || Down(Pad.buttonEast) || Down(Pad.buttonWest) || Down(Pad.buttonNorth) || Down(Pad.startButton) || Down(Pad.selectButton));

        // ==================== MAP ====================
        public static Vector2 MapPan
        {
            get
            {
                Vector2 d = Vector2.zero; if (Kb != null) { if (Held(Kb.dKey) || Held(Kb.rightArrowKey)) d.x += 1f; if (Held(Kb.aKey) || Held(Kb.leftArrowKey)) d.x -= 1f; if (Held(Kb.wKey) || Held(Kb.upArrowKey)) d.y += 1f; if (Held(Kb.sKey) || Held(Kb.downArrowKey)) d.y -= 1f; }
                if (Pad != null) { Vector2 s = Pad.leftStick.ReadValue(); if (s.magnitude > 0.2f) d += s; d += Pad.dpad.ReadValue(); } return Vector2.ClampMagnitude(d, 1.42f);
            }
        }
        /// <summary>1 = closer, -1 = farther, for as long as it is held.</summary>
        public static float MapZoom { get { if (Pad == null) return 0f; float s = Pad.rightStick.ReadValue().y; return Mathf.Abs(s) > 0.25f ? s : 0f; } }
        public static bool MapHome => Down(Kb?.cKey) || Down(Pad?.buttonWest);
        public static bool MapTravel => Down(Kb?.eKey) || Down(Kb?.enterKey) || Down(Pad?.buttonSouth);

        // ==================== FLUTE ====================
        /// <summary>The old altar melody: 1 2 3 4, or the four directions of the pad.</summary>
        public static int AltarNote => Down(Kb?.digit1Key) ? 0 : Down(Kb?.digit2Key) ? 1 : Down(Kb?.digit3Key) ? 2 : Down(Kb?.digit4Key) ? 3 : -1;

        // ==================== SINGING STONES ====================
        public static bool StonePlay => Confirm || Down(Kb?.jKey) || Down(Pad?.buttonWest);
        public static bool StoneReplay => Down(Kb?.rKey) || Down(Pad?.buttonNorth);
        /// <summary>1 to 5 play a stone directly: 0 to 4, or -1.</summary>
        public static int StoneNumber => AltarNote >= 0 ? AltarNote : Down(Kb?.digit5Key) ? 4 : -1;
        // ==================== THE SONG ON THE SUMMIT ====================
        /// <summary>The five strings, from the left to the right: Do, Re, Mi, Sol, La. The number keys work as well.</summary>
        public static readonly string[] StringKeys = { "D|LB", "F|X", "Space|A", "J|B", "K|RB" };
        private static ButtonControl KeyOf(int i) => Kb == null ? null : i == 0 ? Kb.dKey : i == 1 ? Kb.fKey : i == 2 ? Kb.spaceKey : i == 3 ? Kb.jKey : Kb.kKey;
        private static ButtonControl DigitOf(int i) => Kb == null ? null : i == 0 ? Kb.digit1Key : i == 1 ? Kb.digit2Key : i == 2 ? Kb.digit3Key : i == 3 ? Kb.digit4Key : Kb.digit5Key;
        private static ButtonControl PadOf(int i) => Pad == null ? null : i == 0 ? Pad.leftShoulder : i == 1 ? Pad.buttonWest : i == 2 ? Pad.buttonSouth : i == 3 ? Pad.buttonEast : Pad.rightShoulder;
        public static bool StringDown(int i) => Down(KeyOf(i)) || Down(DigitOf(i)) || Down(PadOf(i));
        public static bool StringHeld(int i) => Held(KeyOf(i)) || Held(DigitOf(i)) || Held(PadOf(i));
        public static bool StageReady => Down(Kb?.enterKey) || Down(Kb?.numpadEnterKey) || Down(Pad?.buttonNorth);

        public static bool Clicked(out Vector2 at) { at = Ms != null ? Ms.position.ReadValue() : Vector2.zero; return Down(Ms?.leftButton); }
        public static bool ClickHeld => Held(Ms?.leftButton);
        public static bool PointerMoved => Ms != null && Ms.delta.ReadValue().sqrMagnitude > 0f;

        // ==================== FEELING IT IN THE HANDS ====================
        /// <summary>low = heavy motor, high = light motor, both 0 to 1.</summary>
        public static void Rumble(float low, float high, float seconds)
        {
            if (!PadActive || Pad == null || !GameSettings.Vibration) return;
            _low = Mathf.Clamp01(_rumble > 0f ? Mathf.Max(_low, low) : low); _high = Mathf.Clamp01(_rumble > 0f ? Mathf.Max(_high, high) : high); _rumble = Mathf.Max(_rumble, seconds); Pad.SetMotorSpeeds(_low, _high);
        }
        private static void StopRumble() { _rumble = _low = _high = 0f; foreach (var g in Gamepad.all) g.ResetHaptics(); }

        // ==================== WHAT THE SCREEN CALLS THEM ====================
        // Texts are written with the keyboard names a fresh game has: "Press [E] to talk". KeyBinds knows which button that is today. "[Esc|B]" gives the controller name by hand.
        private static readonly Dictionary<string, string> PadNames = new Dictionary<string, string>
        {
            { "Esc", "Menu" }, { "Enter", "A" }, { "R", "Y" }, { "C", "X" }
        };

        public static string Name(string token)
        {
            int bar = token.IndexOf('|'); if (bar >= 0) return PadActive ? token.Substring(bar + 1) : token.Substring(0, bar);
            if (KeyBinds.Of(token, out var a)) return KeyBinds.Name(token, a, PadActive); return PadActive && PadNames.TryGetValue(token, out var n) ? n : token;
        }

        /// <summary>Two walking keys become one stick.</summary>
        public static string Sticks(string s) => PadActive ? s.Replace("[A] [D]", "[A|LS]").Replace("[W] [S]", "[W|LS]") : s;

        /// <summary>For plain text lines, where a key is only a word in brackets.</summary>
        public static string Words(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('[') < 0) return s; s = Sticks(s); var b = new StringBuilder(); int i = 0;
            while (i < s.Length)
            {
                int o = s.IndexOf('[', i), c = o < 0 ? -1 : s.IndexOf(']', o); if (c < 0) { b.Append(s, i, s.Length - i); break; }
                b.Append(s, i, o - i).Append('[').Append(PadActive ? PadButtons.Says(Name(s.Substring(o + 1, c - o - 1))) : Name(s.Substring(o + 1, c - o - 1))).Append(']'); i = c + 1;
            }
            return b.ToString();
        }
    }
}
