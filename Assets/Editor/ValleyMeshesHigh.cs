using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>Models for the high and deep places: things to climb, steps made of music, the lantern tower, cave life.</summary>
    public static partial class ValleyMeshes
    {
        private static readonly Color Gilt = Rgb(1f, 0.76f, 0.32f);

        /// <summary>Two roots with golden strings between them. Golden rungs always mean: this can be climbed. Air is at -x.</summary>
        public static Mesh ClimbRungs(float height, bool wood) => Get($"ClimbRungs_{height:F1}_{wood}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(Mathf.RoundToInt(height * 7f)); Color vine = wood ? Rgb(0.42f, 0.26f, 0.20f) : Rgb(0.30f, 0.34f, 0.26f);
            foreach (float z in new[] { -2.45f, 1.0f })
            {
                float off = R(g, 0f, 6f); var p = new List<Vector3>(); for (float y = -0.3f; y <= height + 0.2f; y += 0.35f) p.Add(new Vector3(-0.10f + Mathf.Sin(y * 1.3f + off) * 0.07f, y, z + Mathf.Sin(y * 0.9f + off) * 0.14f));
                pen.Ink(vine); pen.Tube(p, t => 0.13f - 0.04f * t, 8);
                for (float y = 0.4f; y < height; y += R(g, 0.5f, 1.1f)) { pen.Ink(wood ? Rgb(0.94f, 0.56f, 0.70f) : Rgb(0.42f, 0.62f, 0.34f), wood ? 0.10f : 0f); for (int k = 0; k < 3; k++) pen.Ellipsoid(new Vector3(-0.20f + R(g, -0.08f, 0.06f), y + R(g, -0.14f, 0.14f), z + R(g, -0.26f, 0.26f)), new Vector3(0.05f, 0.09f, 0.13f) * R(g, 0.8f, 1.5f), 7, 5); }
            }
            for (float y = 0.5f; y < height; y += 0.95f)
            {
                float sag = R(g, 0.02f, 0.07f); var r = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float t = i / 8f; r.Add(new Vector3(-0.22f, y - sag * 4f * t * (1f - t), Mathf.Lerp(-2.45f, 1.0f, t))); }
                pen.Ink(Gilt, 0.42f); pen.Tube(r, _ => 0.045f, 6); foreach (float z in new[] { -2.45f, 1.0f }) pen.Ellipsoid(new Vector3(-0.22f, y, z), new Vector3(0.09f, 0.09f, 0.11f), 8, 6);
            }
            return pen;
        });

        /// <summary>0 bamboo, 1 hanging root, 2 red lacquer mast. Golden rings where the paws go.</summary>
        public static Mesh ClimbPole(float height, int kind) => Get($"ClimbPole_{height:F1}_{kind}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(kind * 5 + 2); Color c = kind == 0 ? Rgb(0.44f, 0.60f, 0.26f) : kind == 1 ? Rgb(0.40f, 0.25f, 0.20f) : Rgb(0.72f, 0.20f, 0.17f); var p = new List<Vector3>(); int n = Mathf.CeilToInt(height * 3f);
            for (int i = 0; i <= n; i++) { float y = height * i / n; p.Add(new Vector3(kind == 1 ? Mathf.Sin(y * 1.1f) * 0.06f : 0f, y, kind == 1 ? Mathf.Cos(y * 0.8f) * 0.07f : 0f)); }
            pen.Tube(p, t => kind == 0 ? Mathf.Lerp(0.24f, 0.17f, t) * (Mathf.RoundToInt(t * n) % 4 == 0 ? 1.14f : 1f) : kind == 1 ? 0.17f + 0.04f * Mathf.Sin(t * height * 2.3f) : 0.20f, 12, t => { var k = c * (kind == 0 && Mathf.RoundToInt(t * n) % 4 == 0 ? 1.45f : 0.86f + 0.24f * MeshPen.Noise(new Vector3(1f, t * height, 2f))); k.a = 0f; return k; });
            for (float y = 0.5f; y < height; y += 0.95f) { pen.Ink(Gilt, 0.42f); pen.Lathe(new[] { new Vector2(0.20f, y - 0.05f), new Vector2(0.285f, y - 0.03f), new Vector2(0.285f, y + 0.03f), new Vector2(0.20f, y + 0.05f) }, 14); }
            if (kind == 1) for (int i = 0; i < 9; i++) { float y = R(g, 0.3f, height); pen.Ink(Rgb(0.96f, 0.60f, 0.74f), 0.12f); pen.Ellipsoid(new Vector3(R(g, -0.2f, 0.2f), y, -0.2f), new Vector3(0.10f, 0.08f, 0.10f), 8, 6); }
            if (kind == 2) { pen.Ink(Gilt, 0.15f); pen.Ellipsoid(new Vector3(0f, height + 0.10f, 0f), new Vector3(0.26f, 0.30f, 0.26f), 12, 9); }
            return pen;
        });

        /// <summary>A plain bamboo stem that carries a deck.</summary>
        public static Mesh ClimbPoleStem(float height) => Get($"Stem_{height:F0}", () => { var pen = new MeshPen(); int n = Mathf.RoundToInt(height * 2f); var p = new List<Vector3>(); for (int i = 0; i <= n; i++) p.Add(new Vector3(0f, height * i / n, 0f)); var c = Rgb(0.40f, 0.52f, 0.24f); pen.Tube(p, t => Mathf.RoundToInt(t * n) % 3 == 0 ? 0.25f : 0.21f, 10, t => c * (Mathf.RoundToInt(t * n) % 3 == 0 ? 1.4f : 0.9f)); return pen; });

        /// <summary>A flat drum that stands only while its half of the song plays.</summary>
        public static Mesh BeatStep(int group) => Get($"BeatStep_{group}", () =>
        {
            var pen = new MeshPen(); Color rim = group == 0 ? Rgb(1f, 0.42f, 0.34f) : Rgb(0.26f, 0.72f, 1f);
            pen.Lathe(new[] { new Vector2(0f, -0.62f), new Vector2(0.9f, -0.56f), new Vector2(1.42f, -0.30f), new Vector2(1.60f, -0.12f), new Vector2(1.58f, -0.02f) }, 30, false, y => { var c = MeshPen.Mix(rim * 0.30f, rim * 0.75f, (y + 0.6f) / 0.6f); c.a = 0.08f; return c; });
            pen.Ink(rim, 0.75f); pen.Lathe(new[] { new Vector2(1.58f, -0.10f), new Vector2(1.66f, -0.02f), new Vector2(1.58f, 0.02f), new Vector2(1.38f, 0.01f) }, 30); pen.Ink(Color.Lerp(rim, Rgb(0.92f, 0.84f, 0.72f), 0.55f) * 0.8f, 0.05f); pen.Lathe(new[] { new Vector2(1.40f, 0f), new Vector2(0f, 0.015f) }, 30);
            pen.Ink(rim, 0.6f); int marks = group == 0 ? 3 : 4; for (int k = 0; k < marks; k++) { float a = (k + 0.5f) / marks * Mathf.PI * 2f; pen.Ellipsoid(new Vector3(Mathf.Cos(a) * 0.72f, 0.02f, Mathf.Sin(a) * 0.72f), new Vector3(0.24f, 0.02f, 0.24f), 12, 4); }
            pen.Ink(Gilt, 0.2f); for (int k = 0; k < 16; k++) { float a = k / 16f * Mathf.PI * 2f; pen.Ellipsoid(new Vector3(Mathf.Cos(a) * 1.50f, -0.20f, Mathf.Sin(a) * 1.50f), Vector3.one * 0.07f, 6, 5); }
            return pen;
        });

        public static Mesh EchoCluster(int seed) => Get($"EchoCluster_{seed}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(seed + 60); Color a = seed % 2 == 0 ? Rgb(0.18f, 0.30f, 0.78f) : Rgb(0.46f, 0.24f, 0.74f), b = seed % 2 == 0 ? Rgb(0.60f, 0.90f, 1f) : Rgb(0.90f, 0.72f, 1f);
            for (int i = 0; i < 8; i++)
            {
                float an = i / 7f * Mathf.PI * 2f, h = i == 0 ? 2.3f : R(g, 0.8f, 1.6f), r = i == 0 ? 0.30f : R(g, 0.14f, 0.22f); pen.M = Matrix4x4.TRS(i == 0 ? Vector3.zero : new Vector3(Mathf.Cos(an) * 0.40f, 0f, Mathf.Sin(an) * 0.32f), Quaternion.Euler(Mathf.Sin(an) * 30f, 0f, i == 0 ? 5f : -Mathf.Cos(an) * 34f), Vector3.one);
                pen.Lathe(new[] { new Vector2(r * 0.6f, -0.15f), new Vector2(r, h * 0.55f), new Vector2(r * 0.8f, h * 0.82f), new Vector2(0f, h) }, 6, true, y => { var q = Color.Lerp(a, b, y / h); q.a = 0.26f; return q; });
            }
            return pen;
        });

        public static Mesh Dripstone(int seed) => Get($"Dripstone_{seed}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(seed + 11); for (int k = 0; k < 4; k++) { float h = k == 0 ? 3f : R(g, 1f, 2.2f), r = h * 0.15f; pen.M = Matrix4x4.Translate(new Vector3(k == 0 ? 0f : R(g, -0.9f, 0.9f), 0.2f, k == 0 ? 0f : R(g, -0.5f, 0.5f))); float s = R(g, 0f, 9f); var p = new List<Vector2>(); for (int i = 9; i >= 0; i--) { float t = i / 9f; p.Add(new Vector2(Mathf.Max(0f, r * Mathf.Pow(1f - t, 0.8f) * (1f + 0.22f * Mathf.Sin(t * 17f + s))), -h * t)); } pen.Lathe(p.ToArray(), 11, false, y => { var c = MeshPen.Mix(Rgb(0.44f, 0.46f, 0.62f), Rgb(0.24f, 0.26f, 0.42f), -y / h); return c; }); }
            return pen;
        });

        public static Mesh Mushrooms(int seed) => Get($"Mushrooms_{seed}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(seed + 23); Color cap = seed % 2 == 0 ? Rgb(0.20f, 0.72f, 0.82f) : Rgb(0.74f, 0.42f, 0.92f);
            for (int k = 0; k < 6; k++) { float h = R(g, 0.35f, 1.1f), r = h * R(g, 0.34f, 0.5f); pen.M = Matrix4x4.TRS(new Vector3(R(g, -0.9f, 0.9f), 0f, R(g, -0.5f, 0.5f)), Quaternion.Euler(R(g, -10f, 10f), 0f, R(g, -12f, 12f)), Vector3.one); pen.Ink(Rgb(0.80f, 0.84f, 0.92f), 0.10f); pen.Rod(Vector3.zero, new Vector3(0f, h, 0f), r * 0.24f, r * 0.17f, 8); pen.Lathe(new[] { new Vector2(r * 0.2f, h - 0.02f), new Vector2(r, h - 0.04f), new Vector2(r * 0.92f, h + r * 0.26f), new Vector2(r * 0.5f, h + r * 0.52f), new Vector2(0f, h + r * 0.60f) }, 14, false, y => { var c = Color.Lerp(cap * 1.2f, cap * 0.7f, (y - h) / (r * 0.6f)); c.a = 0.45f; return c; }); }
            return pen;
        });

        /// <summary>The Elder's heart: a closed blossom as tall as a cat.</summary>
        public static Mesh HeartBlossom => Get("HeartBlossom", () =>
        {
            var pen = new MeshPen(); for (int r = 0; r < 3; r++) for (int k = 0; k < 5; k++) { float a = (k + r * 0.5f) / 5f * 360f; pen.M = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(0f, 0f, 14f + r * 20f), Vector3.one); int q = r; pen.Ellipsoid(new Vector3(0.10f + r * 0.05f, -0.78f, 0f), new Vector3(0.20f, 0.72f, 0.40f), 14, 12, d => { var c = Color.Lerp(Rgb(0.96f, 0.36f, 0.56f), Rgb(1f, 0.82f, 0.88f), (1f - d.y) * 0.5f); c *= 0.85f; c.a = 0.08f; return c; }); }
            pen.M = Matrix4x4.identity; pen.Ink(Gilt, 0.8f); pen.Ellipsoid(new Vector3(0f, -1.42f, 0f), new Vector3(0.22f, 0.26f, 0.22f), 14, 10); pen.Ink(Rgb(0.42f, 0.26f, 0.20f)); pen.Rod(new Vector3(0f, -0.2f, 0f), new Vector3(0f, 1.6f, 0f), 0.13f, 0.09f, 9); return pen;
        });

        public static Mesh GreatLantern => Get("GreatLantern", () => { var pen = new MeshPen(); Lantern(pen, new Vector3(0f, 1.9f, 0f), 1.35f, Rgb(1f, 0.46f, 0.24f)); pen.Ink(Gilt, 0.3f); foreach (float y in new[] { -1.75f, 0.92f }) pen.Lathe(new[] { new Vector2(0.62f, y), new Vector2(0.80f, y + 0.08f), new Vector2(0.62f, y + 0.16f) }, 20); return pen; });

        /// <summary>One golden koto string wound on a spool.</summary>
        public static Mesh StringSpool => Get("StringSpool", () =>
        {
            var pen = new MeshPen(); pen.M = Matrix4x4.Rotate(Quaternion.Euler(78f, 0f, 14f)); for (int k = 0; k < 5; k++) { var c = new List<Vector3>(); for (int i = 0; i <= 26; i++) { float a = i / 26f * Mathf.PI * 2f; c.Add(new Vector3(Mathf.Cos(a) * (0.36f + k % 2 * 0.03f), (k - 2) * 0.055f, Mathf.Sin(a) * (0.36f + k % 2 * 0.03f))); } pen.Ink(Gilt, 0.70f); pen.Tube(c, _ => 0.030f, 6, null, false); }
            pen.Ink(Rgb(0.70f, 0.18f, 0.20f), 0.1f); foreach (float y in new[] { -0.17f, 0.17f }) { var c = new List<Vector3>(); for (int i = 0; i <= 26; i++) { float a = i / 26f * Mathf.PI * 2f; c.Add(new Vector3(Mathf.Cos(a) * 0.34f, y, Mathf.Sin(a) * 0.34f)); } pen.Tube(c, _ => 0.05f, 7, null, false); } return pen;
        });

        /// <summary>A bough the cat can run along. Its top is flat at y = 0; it grows from x = 0 to x = len.</summary>
        public static Mesh Bough(float len, float thick, bool right) => Get($"Bough_{len:F1}_{thick:F1}_{right}", () =>
        {
            var pen = new MeshPen(); float s = right ? 1f : -1f; var p = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float t = i / 14f; p.Add(new Vector3(s * Mathf.Lerp(-1.2f, len, t), -thick * Mathf.Lerp(1f, 0.55f, t) + 0.05f, Mathf.Sin(t * 5f) * 0.25f)); }
            pen.Tube(p, t => thick * Mathf.Lerp(1f, 0.55f, t), 14, t => { var c = MeshPen.Mix(Rgb(0.40f, 0.26f, 0.24f), Rgb(0.52f, 0.36f, 0.32f), 0.5f + 0.5f * MeshPen.Noise(new Vector3(t * len * 0.8f, 3f, 1f))); return c; }, true, 1.7f);
            for (int k = 0; k < pen.UV.Count; k++) pen.UV[k] = new Vector2(Mathf.Clamp01(pen.N[k].y * 0.8f), 0f);
            var g = new System.Random(Mathf.RoundToInt(len * 3f)); pen.Ink(Rgb(0.42f, 0.27f, 0.25f)); for (int k = 0; k < 5; k++) { float t = R(g, 0.25f, 1f); var b = new Vector3(s * t * len, -thick * 0.5f, R(g, -0.4f, 1.0f)); pen.Tube(new[] { b, b + new Vector3(s * R(g, 0.4f, 1.0f), R(g, 0.6f, 1.2f), R(g, 0.8f, 2f)), b + new Vector3(s * R(g, 1.2f, 2f), R(g, 1.4f, 2.6f), R(g, 1.6f, 3.4f)) }, q => Mathf.Lerp(0.18f, 0.04f, q), 7); }
            return pen;
        });

        /// <summary>Over the way in there is a lantern instead of a roof: whoever leaps over from the last house must land at the door, not above it.</summary>
        public static bool NoEave(int i, int side) => i == 0 && side < 0;

        /// <summary>The top of an eave, from the wall outwards. The cat walks on it, so it meets the floor behind it.</summary>
        public static Vector2[] EaveLine(float w, float storey, int i, int side)
        {
            var p = new Vector2[7]; for (int k = 0; k <= 6; k++) { float t = k / 6f; p[k] = new Vector2((side < 0 ? 0.1f : w - 0.1f) + side * (3.1f - i * 0.12f) * t, (i + 1) * storey - 1.25f * (1f - Mathf.Pow(1f - t, 1.6f))); } return p;
        }

        /// <summary>Lantern Tower, cut open towards the player. x runs 0..w, y = 0 is the ground floor. holes: open part of the floor above each storey.</summary>
        public static Mesh TowerCut(float w, float storey, Vector2[] holes) => Get("TowerCut", () =>
        {
            var pen = new MeshPen(); Color red = Rgb(0.72f, 0.20f, 0.16f), dark = Rgb(0.26f, 0.13f, 0.12f), tile = Rgb(0.22f, 0.34f, 0.46f); int n = holes.Length + 1; float top = n * storey, back = 3.3f; var g = new System.Random(9);
            pen.Ink(Rgb(0.44f, 0.42f, 0.50f), 0f, 0.2f); pen.Box(new Vector3(w * 0.5f, -3.2f, 0.4f), new Vector3(w + 5f, 6.4f, 6.4f), 0.25f);
            pen.Ink(dark * 0.9f); pen.Box(new Vector3(w * 0.5f, top * 0.5f, back + 0.25f), new Vector3(w, top, 0.4f));
            for (int i = 0; i < n; i++)
            {
                float y = i * storey; int bays = 6; float bay = (w - 2f) / bays;
                for (int b = 0; b < bays; b++) // paper windows glow on the back wall
                {
                    float x = 1f + (b + 0.5f) * bay; bool lit = (b * 7 + i * 3) % 5 != 0; pen.Ink(lit ? Rgb(1f, 0.68f, 0.36f) : Rgb(0.46f, 0.34f, 0.40f), lit ? 0.26f : 0f); pen.Box(new Vector3(x, y + storey * 0.52f, back), new Vector3(bay - 0.34f, storey * 0.62f, 0.10f));
                    pen.Ink(dark); for (int k = -1; k <= 1; k++) pen.Box(new Vector3(x + k * bay * 0.24f, y + storey * 0.52f, back - 0.08f), new Vector3(0.06f, storey * 0.62f, 0.06f)); for (int k = -2; k <= 2; k++) pen.Box(new Vector3(x, y + storey * 0.52f + k * storey * 0.13f, back - 0.08f), new Vector3(bay - 0.34f, 0.06f, 0.06f)); pen.Ink(red); pen.Box(new Vector3(x - bay * 0.5f, y + storey * 0.5f, back - 0.15f), new Vector3(0.28f, storey, 0.34f), 0.04f);
                }
                pen.Ink(red); pen.Box(new Vector3(w * 0.5f, y + storey - 0.95f, back - 0.2f), new Vector3(w - 1f, 0.32f, 0.36f), 0.04f);
                bool open(int side) => side < 0 ? i == 0 : i == n - 1; // the way in below, the way out above
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side < 0 ? 0.5f : w - 0.5f, from = open(side) ? y + 4.2f : y; pen.Ink(red * 0.86f); pen.Box(new Vector3(x, (from + y + storey) * 0.5f, 0.3f), new Vector3(1f, y + storey - from, 5.9f), 0.08f); pen.Ink(Gilt, 0.12f); pen.Box(new Vector3(x, y + storey - 0.62f, -2.72f), new Vector3(1.08f, 0.26f, 0.10f), 0.03f); if (open(side)) { pen.Ink(dark); pen.Box(new Vector3(x, from, -2.5f), new Vector3(1.2f, 0.4f, 0.5f), 0.05f); foreach (float z in new[] { -2.5f, 3.0f }) pen.Box(new Vector3(x, y + 2.1f, z), new Vector3(0.34f, 4.2f, 0.34f), 0.05f); }
                }
                if (i > 0) { var h = holes[i - 1]; foreach (var (a, b) in new[] { (1f, h.x), (h.y, w - 1f) }) { if (b - a < 0.05f) continue; pen.Ink(Wood * 0.9f); pen.Box(new Vector3((a + b) * 0.5f, y - 0.22f, 0.3f), new Vector3(b - a, 0.44f, 5.8f), 0.04f); pen.Ink(Wood * 1.25f); for (float x = a + 0.35f; x < b - 0.2f; x += 0.7f) pen.Box(new Vector3(x, 0.0f + y, 0.3f), new Vector3(0.62f, 0.03f, 5.7f)); pen.Ink(red); pen.Box(new Vector3((a + b) * 0.5f, y - 0.28f, -2.68f), new Vector3(b - a, 0.52f, 0.20f), 0.05f); for (float x = a + 0.6f; x < b; x += 1.6f) { pen.Ink(Gilt, 0.2f); pen.Ellipsoid(new Vector3(x, y - 0.28f, -2.80f), new Vector3(0.13f, 0.13f, 0.05f), 10, 6); } } }
                foreach (int side in new[] { -1, 1 }) // eaves
                {
                    float x0 = side < 0 ? 0.1f : w - 0.1f, y0 = y + storey - 0.13f, reach = 3.1f - i * 0.12f; if (i == n - 1) continue; int ribs = 0;
                    if (NoEave(i, side)) { pen.Ink(dark); pen.Box(new Vector3(x0 - 0.75f, y + 5.9f, -1.6f), new Vector3(1.7f, 0.16f, 0.16f), 0.03f); pen.Box(new Vector3(x0 - 0.2f, y + 5.5f, -1.6f), new Vector3(0.14f, 0.9f, 0.14f), 0.03f); Lantern(pen, new Vector3(x0 - 1.25f, y + 5.75f, -1.6f), 0.42f, Rgb(1f, 0.46f, 0.26f)); continue; }
                    for (float z = -3.3f; z <= 3.9f; z += 0.30f, ribs++) { var p = new List<Vector3>(); float lift = Mathf.Pow(Mathf.Abs(z - 0.3f) / 3.6f, 4f) * 0.45f; for (int k = 0; k <= 6; k++) { float t = k / 6f; p.Add(new Vector3(x0 + side * reach * t, y0 - 1.25f * (1f - Mathf.Pow(1f - t, 1.6f)) + lift * t, z)); } var c = tile * (ribs % 2 == 0 ? 1.15f : 0.7f); pen.Ink(c); pen.Tube(p, _ => ribs % 2 == 0 ? 0.13f : 0.10f, 6); }
                    pen.Ink(dark); pen.Box(new Vector3(x0 + side * reach * 0.96f, y0 - 1.36f, 0.3f), new Vector3(0.16f, 0.14f, 7.2f)); Lantern(pen, new Vector3(x0 + side * reach * 0.92f, y0 - 1.42f, -3.2f), 0.40f, Rgb(1f, 0.46f, 0.26f));
                }
                if (i < n - 1) foreach (float x in new[] { w * 0.25f, w * 0.75f }) Lantern(pen, new Vector3(x + R(g, -0.6f, 0.6f), y + storey - 1.1f, 1.9f), 0.42f, Rgb(1f, 0.54f, 0.28f));
            }
            pen.Ink(dark); pen.Box(new Vector3(w * 0.5f, top + 1.3f, back + 0.1f), new Vector3(w + 1.5f, 2.8f, 0.4f)); pen.Ink(red); pen.Box(new Vector3(w * 0.5f, top + 0.1f, 0.3f), new Vector3(w, 0.4f, 0.5f), 0.05f); for (float x = 1f; x < w; x += 2.3f) pen.Box(new Vector3(x, top + 0.25f, 0.3f), new Vector3(0.24f, 0.3f, 6f));
            var keep = pen.M; pen.M = Matrix4x4.Translate(new Vector3(w * 0.5f, top + 3.1f, 0.3f)); TiledRoof(pen, w + 6.5f, 4.9f, 3.0f, tile, tile * 0.6f); pen.Ink(Gilt, 0.15f); pen.Rod(Vector3.zero, new Vector3(0f, 3.4f, 0f), 0.18f, 0.03f, 9); for (int k = 0; k < 5; k++) pen.Ellipsoid(new Vector3(0f, 0.6f + k * 0.45f, 0f), new Vector3(0.44f - k * 0.06f, 0.08f, 0.44f - k * 0.06f), 12, 6); pen.M = keep; return pen;
        });
    }
}
