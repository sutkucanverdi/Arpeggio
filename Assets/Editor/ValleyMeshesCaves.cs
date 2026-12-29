using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>Models for the two crossings of the Echo Caves: the drum that rolled away, its stand, the stones it wakes, and the singing bridge with its lever.</summary>
    public static partial class ValleyMeshes
    {
        public const float DrumRadius = 1.15f;

        /// <summary>Its axis points at the camera, so it rolls along x like a wheel.</summary>
        public static Mesh GreatDrum => Get("GreatDrum", () =>
        {
            var pen = new MeshPen(); Color red = Rgb(0.46f, 0.11f, 0.09f), worn = Rgb(0.62f, 0.24f, 0.14f), iron = Rgb(0.16f, 0.14f, 0.17f), brass = Rgb(0.78f, 0.56f, 0.24f), hide = Rgb(0.90f, 0.80f, 0.62f), ink = Rgb(0.10f, 0.07f, 0.09f); const float D = 0.74f, r = DrumRadius;
            var turn = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)); pen.M = turn;
            // staves, a little uneven, dark in the seams
            const int staves = 20; for (int s = 0; s < staves; s++)
            {
                float a0 = s / (float)staves * Mathf.PI * 2f, a1 = (s + 1) / (float)staves * Mathf.PI * 2f; var at = new Vector3[9, 5]; float tone = 0.82f + 0.30f * Mathf.Abs(Mathf.Sin(s * 2.7f));
                for (int i = 0; i < 9; i++) { float y = Mathf.Lerp(-D, D, i / 8f), q = Mathf.Lerp(0.86f, r, Mathf.Cos(y / D * 1.35f)); for (int j = 0; j < 5; j++) { float a = Mathf.Lerp(a0, a1, j / 4f), edge = j == 0 || j == 4 ? 0.985f : 1f; at[i, j] = new Vector3(Mathf.Cos(a) * q * edge, y, Mathf.Sin(a) * q * edge); } }
                pen.Ink(red * tone).Lacquer(); int b0 = pen.V.Count; pen.Skin(at, (i, j) => { var c = Color.Lerp(red, worn, i is 4 or 3 or 5 ? 0.45f : 0.08f) * tone * (j == 0 || j == 4 ? 0.45f : 1f); c.a = 0f; return c; }, (i, j) => new Vector3(i * 0.2f, s * 1.7f + j * 0.12f, s), false);
                for (int k = b0; k < pen.V.Count; k++) { var v = pen.M.inverse.MultiplyPoint3x4(pen.V[k]); var o = pen.M.MultiplyVector(new Vector3(v.x, 0f, v.z)).normalized; if (Vector3.Dot(pen.N[k], o) < 0f) pen.N[k] = -pen.N[k]; }
            }
            foreach (float f in new[] { -1f, 1f })
            {
                pen.Ink(hide).Bone(); var hoop = new[] { new Vector2(0.905f, f * (D - 0.20f)), new Vector2(0.925f, f * (D - 0.16f)), new Vector2(0.90f, f * (D - 0.02f)), new Vector2(0.84f, f * (D + 0.03f)), new Vector2(0.55f, f * (D + 0.025f)), new Vector2(0f, f * (D + 0.02f)) }; if (f < 0f) System.Array.Reverse(hoop); pen.Lathe(hoop, 40);
                for (int ring = 0; ring < 2; ring++) for (int k = 0; k < 34; k++) { float a = (k + ring * 0.5f) / 34f * Mathf.PI * 2f, y = f * (D - 0.07f - ring * 0.085f), q = 0.925f; pen.Ink(k % 7 == 0 ? brass * 0.7f : brass, 0.04f); pen.Ellipsoid(new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q), Vector3.one * 0.034f, 6, 5); }
            }
            // iron rings to carry it by
            foreach (float s in new[] { -1f, 1f }) { pen.Ink(iron); pen.Ellipsoid(new Vector3(s * 1.15f, 0f, 0f), new Vector3(0.06f, 0.13f, 0.13f), 9, 6); var loop = new List<Vector3>(); for (int i = 0; i <= 18; i++) { float a = i / 18f * Mathf.PI * 2f; loop.Add(new Vector3(s * (1.19f + 0.02f * Mathf.Cos(a)), Mathf.Cos(a) * 0.17f, -0.17f + Mathf.Sin(a) * 0.17f)); } pen.Tube(loop, _ => 0.026f, 6, null, false); }
            // the three commas on both skins, painted by hand
            pen.Home(); foreach (float f in new[] { -1f, 1f }) for (int k = 0; k < 3; k++)
            {
                float a0 = k / 3f * Mathf.PI * 2f + 0.5f; var c = new List<Vector3>(); for (int i = 0; i <= 20; i++) { float t = i / 20f, a = a0 + t * 2.05f, q = Mathf.Lerp(0.27f, 0.62f, Mathf.Pow(t, 0.7f)); c.Add(new Vector3(Mathf.Cos(a) * q, Mathf.Sin(a) * q, f * (D + 0.030f))); }
                pen.Ink(ink); pen.Tube(c, t => Mathf.Lerp(0.205f, 0.012f, Mathf.Pow(t, 0.75f)), 12, null, true, 0.06f);
            }
            pen.Ink(hide * 0.72f); foreach (float f in new[] { -1f, 1f }) { var ring = new List<Vector3>(); for (int i = 0; i <= 40; i++) { float a = i / 40f * Mathf.PI * 2f; ring.Add(new Vector3(Mathf.Cos(a) * 0.74f, Mathf.Sin(a) * 0.74f, f * (D + 0.028f))); } pen.Tube(ring, _ => 0.012f, 5, null, false, 0.4f); }
            return pen;
        });

        /// <summary>Stands on y 0; the middle of the drum rests at y DrumRadius + 0.30.</summary>
        public static Mesh DrumStand => Get("DrumStand", () =>
        {
            var pen = new MeshPen(); Color wood = Rgb(0.34f, 0.21f, 0.15f), pale = Rgb(0.50f, 0.33f, 0.21f), brass = Rgb(0.78f, 0.56f, 0.24f), rope = Rgb(0.66f, 0.55f, 0.36f);
            foreach (float z in new[] { -0.46f, 0.46f })
            {
                var foot = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float x = Mathf.Lerp(-1.55f, 1.55f, i / 12f); foot.Add(new Vector3(x, 0.13f + Mathf.Pow(Mathf.Abs(x) / 1.55f, 4f) * 0.13f, z)); }
                pen.Ink(wood).Wood(); pen.Beam(foot, new[] { new Vector2(-0.12f, -0.13f), new Vector2(0.12f, -0.13f), new Vector2(0.12f, 0.10f), new Vector2(0.08f, 0.13f), new Vector2(-0.08f, 0.13f), new Vector2(-0.12f, 0.10f) });
                foreach (float s in new[] { -1f, 1f }) { pen.Ink(brass, 0.05f); pen.Box(new Vector3(s * 1.53f, 0.26f, z), new Vector3(0.10f, 0.30f, 0.28f), 0.03f); }
            }
            // two cheeks that hold the belly of the drum
            foreach (float s in new[] { -1f, 1f }) { var arc = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float a = Mathf.Lerp(24f, 58f, i / 10f) * Mathf.Deg2Rad; arc.Add(new Vector3(s * Mathf.Sin(a) * (DrumRadius + 0.13f), DrumRadius + 0.30f - Mathf.Cos(a) * (DrumRadius + 0.13f), 0f)); } pen.Ink(pale).Wood(); pen.Beam(arc, new[] { new Vector2(-0.62f, -0.10f), new Vector2(0.62f, -0.10f), new Vector2(0.62f, 0.10f), new Vector2(-0.62f, 0.10f) }); foreach (float z in new[] { -0.42f, 0.42f }) { pen.Ink(wood * 0.85f).Wood(); pen.Rod(new Vector3(s * 0.98f, 0.20f, z), new Vector3(s * 1.07f, 0.92f, z), 0.075f, 0.065f, 8); } }
            for (int k = 0; k < 3; k++) { pen.Ink(rope * (0.85f + 0.1f * k)).Wood(); var p = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float a = i / 14f * Mathf.PI * 2f; p.Add(new Vector3(1.09f + Mathf.Cos(a) * 0.11f, 0.86f + k * 0.055f, -0.42f + Mathf.Sin(a) * 0.11f)); } pen.Tube(p, _ => 0.028f, 6, null, false); }
            // the sticks wait beside it
            foreach (float s in new[] { 0f, 1f }) { pen.Ink(Rgb(0.80f, 0.62f, 0.40f)).Wood(); pen.Rod(new Vector3(-1.45f - s * 0.20f, 0.02f, -0.86f), new Vector3(-1.25f + s * 0.10f, 1.02f, -0.60f), 0.052f, 0.042f, 9); pen.Ellipsoid(new Vector3(-1.25f + s * 0.10f, 1.03f, -0.60f), Vector3.one * 0.052f, 8, 6); }
            return pen;
        });

        /// <summary>A step of stone that comes out of the water when the drum calls. Its top is y 0.</summary>
        public static Mesh DrumStone(int seed, float length) => Get($"DrumStone_{seed}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(seed * 37 + 5); Color stone = Rgb(0.40f, 0.42f, 0.56f), light = Rgb(0.60f, 0.62f, 0.74f), wet = Rgb(0.13f, 0.17f, 0.30f), rune = Rgb(0.50f, 0.86f, 1f); const int rows = 26, cols = 25; var at = new Vector3[rows, cols];
            for (int i = 0; i < rows; i++)
            {
                float t = i / (float)(rows - 1), y = -Mathf.Pow(t, 1.35f) * length, flare = i == 0 ? 0.90f : i == 1 ? 1f : Mathf.Lerp(1.0f, 0.74f, Mathf.SmoothStep(0f, 1f, t * 5f)) + t * 0.42f;
                for (int j = 0; j < cols; j++) { float a = j / (float)(cols - 1) * Mathf.PI * 2f; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); float sq = 1f / Mathf.Max(Mathf.Abs(d.x) * 0.92f, Mathf.Abs(d.z) * 0.92f, 0.76f), rough = i < 2 ? 0f : 0.13f * MeshPen.Noise(new Vector3(d.x * 1.6f + seed * 9f, y * 0.8f, d.z * 1.6f)) + 0.05f * MeshPen.Noise(new Vector3(d.x * 5f, y * 2.6f, d.z * 5f + seed)); at[i, j] = new Vector3(d.x * sq * 1.62f * (flare + rough), y + (i > 1 ? 0.05f * MeshPen.Noise(new Vector3(a * 2f, seed, 1f)) : 0f), d.z * sq * 1.22f * (flare + rough)); }
            }
            pen.Ink(stone, 0f, 0.35f).Stone(); pen.Skin(at, (i, j) => { float y = -at[i, j].y; var c = Color.Lerp(Color.Lerp(light, stone, y * 1.4f), wet, Mathf.InverseLerp(1.5f, length * 0.75f, y)) * (0.88f + 0.2f * MeshPen.Noise(at[i, j] * 1.7f)); c.a = 0f; return c; });
            var lid = new Vector2[] { new Vector2(0f, 0.02f) }; pen.Ink(light, 0f, 0.6f).Stone(); int m = pen.Vert(Vector3.up * 0.02f, Vector3.up); for (int j = 0; j < cols - 1; j++) pen.Tri(m, pen.Vert(at[0, j], Vector3.up), pen.Vert(at[0, j + 1], Vector3.up));
            // three commas cut into its face, still ringing
            for (int k = 0; k < 3; k++) { float a0 = k / 3f * Mathf.PI * 2f + 0.5f; var c = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float t = i / 12f, a = a0 + t * 2.0f, q = Mathf.Lerp(0.13f, 0.32f, Mathf.Pow(t, 0.7f)); float x = Mathf.Cos(a) * q, y = -1.02f + Mathf.Sin(a) * q; c.Add(new Vector3(x, y, Front(at, x, y) - 0.015f)); } pen.Ink(rune, 0.55f); pen.Tube(c, t => Mathf.Lerp(0.085f, 0.008f, t), 8, null, true, 0.3f); }
            for (int k = 0; k < 3; k++) { var line = new List<Vector3>(); float y0 = -2.0f - k * 0.55f; for (int i = 0; i <= 16; i++) { float x = Mathf.Lerp(-0.85f, 0.85f, i / 16f); float y = y0 + 0.05f * Mathf.Sin(x * 6f + k * 2f); line.Add(new Vector3(x, y, Front(at, x, y) - 0.005f)); } pen.Ink(rune * 0.8f, 0.30f - k * 0.08f); pen.Tube(line, t => 0.026f * Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.05f, 0.95f)), 5); }
            return pen;
        });

        /// <summary>How near the camera a skin comes at x, y.</summary>
        private static float Front(Vector3[,] at, float x, float y)
        {
            float best = 9f, z = -1f; for (int i = 0; i < at.GetLength(0); i++) for (int j = 0; j < at.GetLength(1); j++) { var p = at[i, j]; if (p.z > 0f) continue; float d = (p.x - x) * (p.x - x) + (p.y - y) * (p.y - y); if (d < best) { best = d; z = p.z; } } return z;
        }

        /// <summary>One sounding board of the bridge: hollowed below like the bars of a xylophone. Its top is y 0.</summary>
        public static Mesh MokkinBoard(int i, float half) => Get($"MokkinBoard_{i}", () =>
        {
            var pen = new MeshPen(); Color wood = Color.Lerp(Rgb(0.46f, 0.24f, 0.14f), Rgb(0.66f, 0.42f, 0.22f), i / 4f), end = wood * 0.55f; var tint = VoiceBell.Tints[i]; float deep = 1.12f - i * 0.07f;
            const int rows = 24; var top = new List<Vector3>(); for (int k = 0; k <= rows; k++) top.Add(new Vector3(Mathf.Lerp(-half, half, k / (float)rows), 0f, 0f)); int n = rows + 1; const int cols = 13; var at = new Vector3[n, cols];
            for (int r = 0; r < n; r++)
            {
                float x = top[r].x, u = Mathf.Abs(x) / half, thick = Mathf.Lerp(0.16f, 0.34f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 0.72f, u))); var ring = new[] { new Vector2(-1f, -0.5f), new Vector2(-0.98f, -0.08f), new Vector2(-0.92f, 0f), new Vector2(-0.45f, 0.015f), new Vector2(0f, 0.02f), new Vector2(0.45f, 0.015f), new Vector2(0.92f, 0f), new Vector2(0.98f, -0.08f), new Vector2(1f, -0.5f), new Vector2(0.94f, -1f), new Vector2(0f, -1f), new Vector2(-0.94f, -1f), new Vector2(-1f, -0.5f) };
                for (int c = 0; c < cols; c++) { var q = ring[c]; at[r, c] = new Vector3(x, q.y < -0.09f ? q.y * thick : q.y, q.x * deep); }
            }
            pen.Ink(wood).Wood(); pen.Skin(at, (r, c) => { var k = Color.Lerp(wood, end, Mathf.Pow(Mathf.Abs(at[r, c].x) / half, 14f)) * (0.90f + 0.18f * MeshPen.Noise(new Vector3(at[r, c].x * 0.7f, i * 3f, at[r, c].z * 4f))); k.a = 0f; return k; }, (r, c) => new Vector3(at[r, c].x, at[r, c].z * 1.2f, at[r, c].y + i * 5f));
            foreach (float s in new[] { -1f, 1f }) { pen.Ink(end).Wood(); pen.Face(new Vector3(s * half, 0f, -deep * 0.97f), new Vector3(s * half, 0f, deep * 0.97f), new Vector3(s * half, -0.33f, deep * 0.94f), new Vector3(s * half, -0.33f, -deep * 0.94f), new Vector3(s, 0f, 0f)); }
            // a painted band that lights up with its note, and the knots of the ropes
            pen.Ink(Color.Lerp(tint, Color.white, 0.1f) * 0.9f, 0.55f); foreach (float x in new[] { -0.16f, 0.16f }) pen.Box(new Vector3(x, 0.012f, 0f), new Vector3(0.10f, 0.03f, deep * 1.98f), 0.01f); pen.Box(new Vector3(0f, -0.10f, -deep - 0.004f), new Vector3(0.42f, 0.12f, 0.02f), 0.01f);
            foreach (float s in new[] { -1f, 1f }) { pen.Ink(Rgb(0.70f, 0.58f, 0.38f)).Wood(); foreach (float z in new[] { -0.72f, 0.72f }) { pen.Ellipsoid(new Vector3(s * (half - 0.22f), 0.05f, z), new Vector3(0.10f, 0.08f, 0.10f), 9, 6); pen.Rod(new Vector3(s * (half - 0.22f), 0.06f, z), new Vector3(s * (half - 0.12f), 0.02f, z - 0.16f), 0.03f, 0.02f, 6); } }
            return pen;
        });

        public static Mesh LeverFoot => Get("LeverFoot", () =>
        {
            var pen = new MeshPen(); Color stone = Rgb(0.44f, 0.45f, 0.58f), wood = Rgb(0.36f, 0.22f, 0.15f), iron = Rgb(0.20f, 0.18f, 0.22f), brass = Rgb(0.80f, 0.58f, 0.26f), rope = Rgb(0.66f, 0.55f, 0.36f);
            pen.Ink(stone, 0f, 0.4f).Stone(); pen.Box(new Vector3(0f, 0.10f, 0f), new Vector3(1.7f, 0.5f, 1.3f), 0.10f); pen.Ink(stone * 1.12f, 0f, 0.2f).Stone(); pen.Box(new Vector3(0f, 0.40f, 0f), new Vector3(1.35f, 0.18f, 1.02f), 0.05f);
            foreach (float z in new[] { -0.30f, 0.30f }) { pen.Ink(wood).Wood(); pen.Box(new Vector3(0f, 0.72f, z), new Vector3(0.62f, 0.58f, 0.14f), 0.05f); pen.Ink(brass, 0.05f); pen.Ellipsoid(new Vector3(0f, 0.78f, z + Mathf.Sign(z) * 0.09f), new Vector3(0.11f, 0.11f, 0.05f), 12, 6); }
            pen.Ink(iron); pen.Rod(new Vector3(0f, 0.78f, -0.40f), new Vector3(0f, 0.78f, 0.62f), 0.05f, 0.05f, 9);
            // a drum of rope behind it, that runs off into the dark
            pen.M = Matrix4x4.TRS(new Vector3(0f, 0.78f, 0.86f), Quaternion.Euler(90f, 0f, 0f), Vector3.one); pen.Ink(wood * 0.9f).Wood(); pen.Lathe(new[] { new Vector2(0f, -0.26f), new Vector2(0.44f, -0.26f), new Vector2(0.44f, -0.19f), new Vector2(0.27f, -0.19f), new Vector2(0.27f, 0.19f), new Vector2(0.44f, 0.19f), new Vector2(0.44f, 0.26f), new Vector2(0f, 0.26f) }, 22); pen.Home();
            for (int k = 0; k < 5; k++) { var p = new List<Vector3>(); for (int i = 0; i <= 20; i++) { float a = i / 20f * Mathf.PI * 2f; p.Add(new Vector3(Mathf.Cos(a) * 0.31f, 0.78f + Mathf.Sin(a) * 0.31f, 0.71f + k * 0.075f)); } pen.Ink(rope * (0.85f + 0.06f * k)).Wood(); pen.Tube(p, _ => 0.04f, 6, null, false); }
            pen.Ink(rope).Wood(); pen.Tube(new[] { new Vector3(0.31f, 0.80f, 0.86f), new Vector3(0.62f, 3.0f, 0.95f), new Vector3(1.2f, 6.6f, 1.1f) }, _ => 0.04f, 6); return pen;
        });

        /// <summary>Turns around y 0. A bar at y 1.46 for two paws, with gold at both ends.</summary>
        public static Mesh LeverArm => Get("LeverArm", () =>
        {
            var pen = new MeshPen(); Color wood = Rgb(0.52f, 0.32f, 0.19f), red = Rgb(0.74f, 0.17f, 0.14f), brass = Rgb(1f, 0.76f, 0.34f); pen.Ink(wood).Wood(); pen.Tube(new[] { new Vector3(0f, -0.10f, 0f), new Vector3(0f, 0.7f, 0f), new Vector3(0f, 1.52f, 0f) }, t => Mathf.Lerp(0.115f, 0.080f, t), 12);
            pen.Ink(brass, 0.10f); pen.Lathe(new[] { new Vector2(0.12f, -0.12f), new Vector2(0.20f, -0.06f), new Vector2(0.20f, 0.10f), new Vector2(0.12f, 0.16f) }, 16); pen.M = Matrix4x4.TRS(new Vector3(0f, 1.46f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one); pen.Ink(red); for (int k = 0; k < 7; k++) { float y = -0.2135f + k * 0.061f; pen.Lathe(new[] { new Vector2(0.046f, y), new Vector2(0.066f, y + 0.030f), new Vector2(0.046f, y + 0.061f) }, 12); } pen.Ink(brass, 0.42f); foreach (float s in new[] { -1f, 1f }) pen.Ellipsoid(new Vector3(0f, s * 0.222f, 0f), new Vector3(0.068f, 0.034f, 0.068f), 14, 8); pen.Home();
            pen.Ink(red); for (int k = 0; k < 3; k++) pen.Lathe(new[] { new Vector2(0.078f, 1.16f + k * 0.06f), new Vector2(0.108f, 1.19f + k * 0.06f), new Vector2(0.078f, 1.22f + k * 0.06f) }, 12); pen.Tube(new[] { new Vector3(0.07f, 1.28f, -0.03f), new Vector3(0.18f, 1.12f, -0.05f), new Vector3(0.14f, 0.86f, -0.04f), new Vector3(0.24f, 0.62f, -0.06f) }, t => 0.075f * (1f - 0.3f * t), 7, null, true, 0.3f); return pen;
        });
    }
}
