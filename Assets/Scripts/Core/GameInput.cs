using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Arpeggio
{
    /// <summary>
    /// One place for every button in the game. Keyboard, mouse and Xbox controller work side by side;
    /// whichever was touched last decides which button names the screen shows.
    /// </summary>
    [DefaultExecutionOrder(-300)] // everybody else reads the result in the same frame
    public class GameInput : MonoBehaviour
    {
        // ==================== WHICH DEVICE ====================
        public static bool PadActive { get; private set; }
        public static event Action OnDeviceChanged;

        private static GameInput _runner; private static Vector2Int _nav, _held; private static float _repeat, _low, _high, _rumble;
        private static Keyboard Kb => Keyboard.current; private static Gamepad Pad => Gamepad.current; private static Mouse Ms => Mouse.current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { PadActive = false; OnDeviceChanged = null; _runner = null; _nav = _held = Vector2Int.zero; _repeat = _low = _high = _rumble = 0f; }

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
            if (p != null && PadTouched(p)) Use(true);

            // Menus: one step per push, then a steady walk while the stick is held.
            var dir = Vector2Int.zero;
            if (p != null)
            {
                Vector2 d = p.dpad.ReadValue(); if (d.sqrMagnitude < 0.2f) { d = p.leftStick.ReadValue(); if (d.magnitude < (_held == Vector2Int.zero ? 0.55f : 0.38f)) d = Vector2.zero; }
                if (d != Vector2.zero) dir = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2Int(d.x > 0f ? 1 : -1, 0) : new Vector2Int(0, d.y > 0f ? 1 : -1);
            }
            _nav = Vector2Int.zero;
            if (dir != _held) { _held = dir; _nav = dir; _repeat = 0.42f; }
            else if (dir != Vector2Int.zero && (_repeat -= dt) <= 0f) { _nav = dir; _repeat = 0.13f; }

            if (_rumble > 0f && (_rumble -= dt) <= 0f) StopRumble();
        }

        private static bool PadTouched(Gamepad p) =>
            p.buttonSouth.isPressed || p.buttonEast.isPressed || p.buttonWest.isPressed || p.buttonNorth.isPressed || p.startButton.isPressed || p.selectButton.isPressed
            || p.leftShoulder.isPressed || p.rightShoulder.isPressed || p.leftTrigger.isPressed || p.rightTrigger.isPressed || p.dpad.ReadValue().sqrMagnitude > 0.2f
            || p.leftStick.ReadValue().sqrMagnitude > 0.16f || p.rightStick.ReadValue().sqrMagnitude > 0.16f;

        // ==================== SMALL HELPERS ====================
        private static bool Down(ButtonControl b) => b != null && b.wasPressedThisFrame;
        private static bool Held(ButtonControl b) => b != null && b.isPressed;

        // ==================== PLAYING ====================
        /// <summary>-1 to 1. A light push on the stick walks, a full push runs.</summary>
        public static float Move
        {
            get
            {
                float x = 0f; if (Kb != null) { if (Held(Kb.dKey) || Held(Kb.rightArrowKey)) x += 1f; if (Held(Kb.aKey) || Held(Kb.leftArrowKey)) x -= 1f; }
                if (Pad == null || x != 0f) return x;
                float d = Pad.dpad.ReadValue().x; if (Mathf.Abs(d) > 0.4f) return Mathf.Sign(d);
                float s = Pad.leftStick.ReadValue().x, a = Mathf.Abs(s); return a < 0.25f ? 0f : Mathf.Sign(s) * Mathf.Lerp(0.42f, 1f, Mathf.InverseLerp(0.25f, 0.72f, a));
            }
        }

        public static bool JumpDown => Down(Kb?.spaceKey) || Down(Kb?.wKey) || Down(Kb?.upArrowKey) || Down(Pad?.buttonSouth);
        public static bool JumpHeld => Held(Kb?.spaceKey) || Held(Kb?.wKey) || Held(Kb?.upArrowKey) || Held(Pad?.buttonSouth);
        public static bool SlashDown => Down(Ms?.leftButton) || Down(Kb?.jKey) || Down(Pad?.buttonWest);
        public static bool ArcDown => Down(Ms?.rightButton) || Down(Kb?.kKey) || Down(Pad?.buttonEast);
        public static bool DashDown => Down(Kb?.leftShiftKey) || Down(Kb?.rightShiftKey) || Down(Kb?.lKey) || Down(Pad?.rightTrigger);
        public static bool SmashDown => Down(Kb?.qKey) || Down(Pad?.rightShoulder);
        public static bool UseDown => Down(Kb?.eKey) || Down(Pad?.buttonNorth);
        public static bool PauseDown => Down(Kb?.escapeKey) || Down(Pad?.startButton);
        public static bool MapDown => Down(Kb?.mKey) || Down(Kb?.tabKey) || Down(Pad?.selectButton);
        public static bool JournalDown => Down(Kb?.nKey) || Down(Pad?.leftShoulder);
        public static bool HelpDown => Down(Kb?.hKey);

        // ==================== MENUS AND TALKING ====================
        public static bool Up => Down(Kb?.wKey) || Down(Kb?.upArrowKey) || _nav.y > 0;
        public static bool DownStep => Down(Kb?.sKey) || Down(Kb?.downArrowKey) || _nav.y < 0;
        public static bool Left => Down(Kb?.aKey) || Down(Kb?.leftArrowKey) || _nav.x < 0;
        public static bool Right => Down(Kb?.dKey) || Down(Kb?.rightArrowKey) || _nav.x > 0;
        public static bool Confirm => Down(Kb?.enterKey) || Down(Kb?.spaceKey) || Down(Kb?.eKey) || Down(Pad?.buttonSouth);
        public static bool ConfirmHeld => Held(Kb?.enterKey) || Held(Kb?.eKey) || Held(Pad?.buttonSouth);
        public static bool Back => Down(Kb?.escapeKey) || Down(Pad?.buttonEast) || Down(Pad?.startButton);
        public static bool NextLine => Confirm || UseDown || Down(Ms?.leftButton);
        public static bool SkipTalk => Down(Kb?.escapeKey) || Down(Pad?.buttonEast);

        public static bool SkipHeld => Held(Kb?.eKey) || Held(Kb?.escapeKey) || Held(Kb?.spaceKey) || Held(Kb?.enterKey) || Held(Ms?.leftButton)
            || Pad != null && (Held(Pad.buttonSouth) || Held(Pad.buttonEast) || Held(Pad.buttonWest) || Held(Pad.buttonNorth) || Held(Pad.startButton));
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
        /// <summary>The five holes from left to right lie in the same order under the thumbs: left, right, X, A, B.</summary>
        public static bool Hole(int lane)
        {
            switch (lane)
            {
                case 0: return Down(Kb?.dKey) || Down(Kb?.digit1Key) || Down(Pad?.dpad.left) || Down(Pad?.leftStick.left);
                case 1: return Down(Kb?.fKey) || Down(Kb?.digit2Key) || Down(Pad?.dpad.right) || Down(Pad?.leftStick.right);
                case 2: return Down(Kb?.spaceKey) || Down(Kb?.digit3Key) || Down(Pad?.buttonWest);
                case 3: return Down(Kb?.jKey) || Down(Kb?.digit4Key) || Down(Pad?.buttonSouth);
                default: return Down(Kb?.kKey) || Down(Kb?.digit5Key) || Down(Pad?.buttonEast);
            }
        }
        public static readonly string[] HoleKeys = { "[D|Left]", "[F|Right]", "[Space|X]", "[J|A]", "[K|B]" };
        public static bool PlayOn => Down(Kb?.spaceKey) || Down(Kb?.enterKey) || Down(Pad?.buttonSouth);
        public static bool PlayAgain => Down(Kb?.rKey) || Down(Pad?.buttonNorth);
        /// <summary>The old altar melody: 1 2 3 4, or the four directions of the pad.</summary>
        public static int AltarNote => Down(Kb?.digit1Key) ? 0 : Down(Kb?.digit2Key) ? 1 : Down(Kb?.digit3Key) ? 2 : Down(Kb?.digit4Key) ? 3 : -1;

        // ==================== FEELING IT IN THE HANDS ====================
        /// <summary>low = heavy motor, high = light motor, both 0 to 1.</summary>
        public static void Rumble(float low, float high, float seconds)
        {
            if (!PadActive || Pad == null || !GameSettings.Vibration) return;
            _low = Mathf.Clamp01(_rumble > 0f ? Mathf.Max(_low, low) : low); _high = Mathf.Clamp01(_rumble > 0f ? Mathf.Max(_high, high) : high); _rumble = Mathf.Max(_rumble, seconds); Pad.SetMotorSpeeds(_low, _high);
        }
        private static void StopRumble() { _rumble = _low = _high = 0f; foreach (var g in Gamepad.all) g.ResetHaptics(); }

        // ==================== WHAT THE SCREEN CALLS THEM ====================
        // Texts are written with keyboard names: "Press [E] to talk". "[Esc|B]" gives the controller name by hand.
        private static readonly Dictionary<string, string> PadNames = new Dictionary<string, string>
        {
            { "Space", "A" }, { "SPACE", "A" }, { "J", "X" }, { "LMB / J", "X" }, { "K", "B" }, { "RMB / K", "B" }, { "L", "RT" }, { "Shift / L", "RT" }, { "Q", "RB" }, { "E", "Y" },
            { "M", "View" }, { "N", "LB" }, { "Esc", "Menu" }, { "Enter", "A" }, { "R", "Y" }, { "C", "X" }
        };

        public static string Name(string token)
        {
            int bar = token.IndexOf('|'); if (bar >= 0) return PadActive ? token.Substring(bar + 1) : token.Substring(0, bar);
            return PadActive && PadNames.TryGetValue(token, out var n) ? n : token;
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
                b.Append(s, i, o - i).Append('[').Append(Name(s.Substring(o + 1, c - o - 1))).Append(']'); i = c + 1;
            }
            return b.ToString();
        }
    }
}
