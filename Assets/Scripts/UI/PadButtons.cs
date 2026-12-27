using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>Pictures of the Xbox controller's buttons, in the colors printed on them.</summary>
    public static class PadButtons
    {
        private static readonly Color Dark = new Color(0.10f, 0.11f, 0.17f, 0.96f);

        public static bool Face(string k, out Color c)
        {
            switch (k)
            {
                case "A": c = new Color(0.36f, 0.72f, 0.30f); return true;
                case "B": c = new Color(0.88f, 0.30f, 0.27f); return true;
                case "X": c = new Color(0.22f, 0.50f, 0.92f); return true;
                case "Y": c = new Color(0.94f, 0.70f, 0.16f); return true;
                default: c = Dark; return false;
            }
        }

        /// <summary>Draws one button of height h and returns the width it needs.</summary>
        public static float Draw(string k, Transform parent, float h, out RectTransform rt)
        {
            var mid = new Vector2(0.5f, 0.5f);
            Text Letter(Transform at, string s, float size) { var t = UiKit.Label("K", at, mid, new Vector2(0f, h * 0.015f), new Vector2(h * 2f, h), s, Mathf.RoundToInt(size), Color.white, TextAnchor.MiddleCenter, false, true); t.fontStyle = FontStyle.Bold; t.horizontalOverflow = HorizontalWrapMode.Overflow; return t; }
            if (Face(k, out var color))
            {
                var disc = UiKit.Picture("Pad" + k, parent, mid, Vector2.zero, Vector2.one * h, ProceduralUiIcons.PadDisc, color); Letter(disc.transform, k, h * 0.62f); rt = disc.rectTransform; return h;
            }
            switch (k)
            {
                case "LS": case "RS":
                    var ring = UiKit.Picture("Stick", parent, mid, Vector2.zero, Vector2.one * h, ProceduralUiIcons.PadStick, UiKit.Ivory); Letter(ring.transform, k.Substring(0, 1), h * 0.46f); rt = ring.rectTransform; return h;
                case "Left": case "Right": case "Up": case "Down":
                    var cross = UiKit.Picture("Cross", parent, mid, Vector2.zero, Vector2.one * h * 1.06f, ProceduralUiIcons.PadCross, new Color(0.72f, 0.76f, 0.88f, 0.55f)); rt = cross.rectTransform;
                    var arm = UiKit.Picture("Arm", rt, mid, Vector2.zero, Vector2.one * h * 1.06f, ProceduralUiIcons.PadArm, Color.white); arm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, k == "Right" ? 0f : k == "Up" ? 90f : k == "Left" ? 180f : 270f); return h * 1.06f;
                case "View": case "Menu":
                    var disc = UiKit.Picture("PadSmall", parent, mid, Vector2.zero, Vector2.one * h, ProceduralUiIcons.KeyCap, Color.white); rt = disc.rectTransform;
                    UiKit.Picture("Icon", rt, mid, Vector2.zero, Vector2.one * h * 0.62f, k == "View" ? ProceduralUiIcons.PadView : ProceduralUiIcons.PadMenu, Color.white); return h;
                default: // LB RB LT RT and anything written out
                    float w = Mathf.Max(h * 1.42f, h * (0.5f + 0.42f * k.Length)); var cap = UiKit.Picture("Shoulder", parent, mid, Vector2.zero, new Vector2(w, h * 0.92f), ProceduralUiIcons.KeyCap, UiKit.Ivory); cap.type = Image.Type.Sliced; cap.pixelsPerUnitMultiplier = 64f / (h * 0.92f);
                    Letter(cap.transform, k, h * 0.52f); rt = cap.rectTransform; return w;
            }
        }
    }
}
