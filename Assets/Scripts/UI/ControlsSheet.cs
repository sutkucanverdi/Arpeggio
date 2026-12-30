using UnityEngine;

namespace Arpeggio
{
    /// <summary>The list of controls. Shows the keyboard or the controller, whichever is in the player's hands, and changes while you look at it.</summary>
    public class ControlsSheet : MonoBehaviour
    {
        private RectTransform _all;
        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        private void OnEnable() { GameInput.OnDeviceChanged += Build; Build(); }
        private void OnDisable() => GameInput.OnDeviceChanged -= Build;

        private void Row(string keys, string words, float x, float y, float gap = 330f)
        {
            var k = UiKit.Box("K", _all, Mid, new Vector2(x, y), Vector2.zero).gameObject.AddComponent<KeyLine>(); k.Set(keys, 27, UiKit.Ivory); if (GameInput.PadActive && k.Width > 72f) ((RectTransform)k.transform).anchoredPosition += Vector2.left * (k.Width - 72f) * 0.5f; // written out names grow away from the words
            UiKit.Label("T", _all, Mid, new Vector2(x + gap, y), new Vector2(480f, 50f), words, 28, UiKit.Ivory, TextAnchor.MiddleLeft);
        }

        private void Build()
        {
            if (_all != null) Destroy(_all.gameObject); _all = UiKit.Fill("All", transform);
            if (GameInput.PadActive) Controller(); else Keyboard();
        }

        private void Keyboard()
        {
            (string k, string t)[] left = { ("[A] [D]", "Walk"), ("[W]", "Climb golden rungs"), ("[Space]", "Jump, and again in the air"), ("[L]", "Wind Dash"), ("[F]", "Hat: air glide, ground shield"), ("[E]", "Talk, save. Hold: listen"), ("[G]", "Call Do, it knows the way") }, right = { ("[J]", "Slash, gives Energy"), ("[K]", "Spirit Arc, 1 Energy"), ("[Q]", "Chord Smash, 2 Energy"), ("[Esc]", "Rest"), ("[H]", "This page"), ("[N]", "Notebook"), ("[M]", "Map and travel") };
            for (int i = 0; i < 7; i++) { Row(left[i].k, left[i].t, -460f, 186f - i * 64f); Row(right[i].k, right[i].t, 330f, 186f - i * 64f); }
            // The last line needs more room.
            var five = _all.GetComponentsInChildren<KeyLine>(); foreach (var k in five) if (k.Width > 200f) ((RectTransform)k.transform).anchoredPosition += Vector2.left * 60f;
            UiKit.Box("PadNote", _all, Mid, new Vector2(0f, -276f), Vector2.zero).gameObject.AddComponent<KeyLine>().Set("Every key can be changed in the Settings. An Xbox or PlayStation controller works too: just pick it up.", 23, UiKit.Soft);
        }

        private void Controller()
        {
            // The controller itself, with every button where the thumb finds it.
            const float S = 300f; var c = UiKit.Box("Pad", _all, Mid, new Vector2(0f, 4f), Vector2.zero);
            UiKit.Picture("Glow", c, Mid, Vector2.zero, new Vector2(900f, 640f), ProceduralUiIcons.SoftGlow, new Color(0.42f, 0.50f, 1f, 0.20f));
            UiKit.Picture("Body", c, Mid, Vector2.zero, Vector2.one * S * 2f, ProceduralUiIcons.PadBody, UiKit.Ivory);
            void At(string k, float x, float y, float h) { PadButtons.Draw(k, c, h, out var rt); rt.anchoredPosition = new Vector2(x, y) * S; }
            bool ps = PadButtons.PlayStation; float sx = ps ? -0.23f : -0.52f, sy = ps ? -0.13f : 0.17f, dx = ps ? -0.52f : -0.23f, dy = ps ? 0.17f : -0.13f; // stick and cross have changed places there
            At("LS", sx, sy, 74f); At("RS", 0.23f, -0.13f, 74f); At("Left", dx, dy, 74f); At("Right", dx, dy, 74f);
            At("A", 0.52f, 0.05f, 38f); At("B", 0.65f, 0.17f, 38f); At("X", 0.39f, 0.17f, 38f); At("Y", 0.52f, 0.29f, 38f); if (ps) { At("View", -0.17f, 0.31f, 24f); At("Menu", 0.17f, 0.31f, 24f); } else { At("View", -0.13f, 0.20f, 30f); At("Menu", 0.13f, 0.20f, 30f); }
            At("LB", -0.52f, 0.53f, 38f); At("RB", 0.52f, 0.53f, 38f); At("LT", -0.52f, 0.69f, 38f); At("RT", 0.52f, 0.69f, 38f);

            (string k, string t)[] left = { ("[|LS]", "Walk. Push fully to run"), ("[M]", "Map and travel"), ("[N]", "Notebook"), ("[Esc]", "Rest"), ("[|LS]", "Up on golden rungs: climb"), ("[F]", "Hat: air glide, ground shield"), ("[G]", "Press: call Do, the guide") }, right = { ("[Space]", "Jump, and again in the air"), ("[J]", "Slash, gives Energy"), ("[K]", "Spirit Arc, 1 Energy"), ("[E]", "Talk, save. Hold: listen"), ("[L]", "Wind Dash"), ("[Q]", "Chord Smash, 2 Energy") };
            for (int i = 0; i < left.Length; i++) Row(left[i].k, left[i].t, -800f, 184f - i * 66f, 290f);
            for (int i = 0; i < right.Length; i++) Row(right[i].k, right[i].t, 420f, 184f - i * 72f, 290f);
            UiKit.Box("Flute", _all, Mid, new Vector2(0f, -274f), Vector2.zero).gameObject.AddComponent<KeyLine>().Set("Hits that land on the beat of the song give back more Energy.", 26, UiKit.Ivory);
        }
    }
}
