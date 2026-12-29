using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>The temple gate, the hollow dragon of the Bamboo Pass and the stakes the raiders put across the road.</summary>
    public static partial class ValleyMeshes
    {
        private static float Along(float[] xs, float[] ys, float x)
        {
            if (x <= xs[0]) return ys[0]; for (int i = 0; i < xs.Length - 1; i++) if (x <= xs[i + 1]) { float t = Mathf.InverseLerp(xs[i], xs[i + 1], x); return Mathf.Lerp(ys[i], ys[i + 1], t * t * (3f - 2f * t)); }
            return ys[ys.Length - 1];
        }

        // ---------------------------------------------------------------- temple gate
        /// <summary>A wooden gate that has stood in the rain: tapered pillars on stone feet, a tie beam wedged through them, a double lintel with a roof, a twisted straw rope.</summary>
        public static Mesh Torii => Get("Torii", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(41); Color red = Rgb(0.66f, 0.17f, 0.10f), sun = Rgb(0.80f, 0.29f, 0.16f), grime = Rgb(0.30f, 0.12f, 0.10f), black = Rgb(0.13f, 0.11f, 0.13f), stone = Rgb(0.52f, 0.50f, 0.54f), gold = Rgb(0.80f, 0.60f, 0.26f);
            foreach (float s in new[] { -1f, 1f })
            {
                // foot
                pen.Ink(stone, 0f, 0.45f).Stone(); pen.At(new Vector3(s * 3.06f, 0f, 0f)); pen.Lathe(new[] { new Vector2(0.86f, -0.9f), new Vector2(0.88f, -0.02f), new Vector2(0.82f, 0.10f), new Vector2(0.70f, 0.20f), new Vector2(0.62f, 0.32f), new Vector2(0.44f, 0.36f) }, 20); pen.Home();
                // pillar: a trunk that leans in and thins a little
                Vector3 Core(float y) => new Vector3(s * (3.06f - 0.055f * y), y, 0f); var body = new List<Vector3>(); for (int i = 0; i <= 12; i++) body.Add(Core(Mathf.Lerp(0.2f, 6.35f, i / 12f)));
                pen.Ink(red).Lacquer(); pen.Tube(body, t => Mathf.Lerp(0.385f, 0.315f, t) + 0.018f * Mathf.Sin(t * 3.1f), 22, t => Color.Lerp(Color.Lerp(grime, red, Mathf.Clamp01(t * 3.2f)), sun, Mathf.Clamp01(t * 1.5f - 0.6f)), false);
                // black sleeve against the wet, held by two iron rings
                pen.Ink(black).Lacquer(); pen.Tube(new[] { Core(0.24f), Core(1.08f), Core(1.12f) }, t => t > 0.9f ? 0.40f : 0.435f, 22, null, false); pen.Ink(Rgb(0.30f, 0.28f, 0.31f)).Lacquer(); foreach (float y in new[] { 0.48f, 1.04f }) pen.Tube(new[] { Core(y - 0.05f), Core(y - 0.03f), Core(y + 0.03f), Core(y + 0.05f) }, t => t < 0.1f || t > 0.9f ? 0.43f : 0.462f, 22, null, false);
                // collar under the lintel
                pen.Ink(black).Lacquer(); pen.At(Core(6.28f)); pen.Lathe(new[] { new Vector2(0.31f, 0f), new Vector2(0.44f, 0.05f), new Vector2(0.50f, 0.13f), new Vector2(0.50f, 0.24f), new Vector2(0.30f, 0.26f) }, 22); pen.Home();
                // wedges that hold the tie beam
                pen.Ink(Rgb(0.42f, 0.26f, 0.17f)).Wood(); foreach (float d in new[] { -1f, 1f }) { pen.At(Core(5.31f) + new Vector3(d * 0.43f, 0f, 0f), new Vector3(0f, 0f, d * 5f)); pen.Box(Vector3.zero, new Vector3(0.20f, 0.13f, 0.30f), 0.02f); } pen.Home();
            }
            // tie beam, through both pillars and out on the other side
            pen.Ink(red).Lacquer(); Vector2[] tie = { new Vector2(-0.15f, -0.22f), new Vector2(0.15f, -0.22f), new Vector2(0.17f, -0.20f), new Vector2(0.17f, 0.20f), new Vector2(0.15f, 0.22f), new Vector2(-0.15f, 0.22f), new Vector2(-0.17f, 0.20f), new Vector2(-0.17f, -0.20f) };
            pen.Beam(new[] { new Vector3(-3.72f, 5.0f, 0f), new Vector3(-1.2f, 5.0f, 0f), new Vector3(1.2f, 5.0f, 0f), new Vector3(3.72f, 5.0f, 0f) }, tie); pen.Ink(gold).Lacquer(); foreach (float s in new[] { -1f, 1f }) { pen.Box(new Vector3(s * 3.74f, 5.0f, 0f), new Vector3(0.10f, 0.50f, 0.40f), 0.03f); pen.Ellipsoid(new Vector3(s * 3.80f, 5.0f, 0f), new Vector3(0.05f, 0.09f, 0.09f), 10, 6); }
            // lintel: a lower beam, an upper beam and a small roof, all rising at their ends
            float Rise(float x) => 0.50f * Mathf.Pow(Mathf.Abs(x) / 4.5f, 2.6f); List<Vector3> Bow(float half, float y) { var p = new List<Vector3>(); for (int i = 0; i <= 26; i++) { float x = Mathf.Lerp(-half, half, i / 26f); p.Add(new Vector3(x, y + Rise(x), 0f)); } return p; }
            Vector2[] Bar(float w, float h, float slant) => new[] { new Vector2(-w, -h), new Vector2(w, -h), new Vector2(w + slant, h), new Vector2(-w - slant, h) };
            pen.Ink(red).Lacquer(); pen.Beam(Bow(4.02f, 6.72f), Bar(0.22f, 0.17f, 0.02f)); pen.Ink(sun).Lacquer(); pen.Beam(Bow(4.36f, 7.05f), Bar(0.27f, 0.16f, 0.05f));
            pen.Ink(black).Lacquer(); pen.Beam(Bow(4.52f, 7.27f), new[] { new Vector2(-0.46f, -0.05f), new Vector2(0.46f, -0.05f), new Vector2(0.47f, 0.03f), new Vector2(0.10f, 0.19f), new Vector2(-0.10f, 0.19f), new Vector2(-0.47f, 0.03f) }); pen.Ink(Rgb(0.24f, 0.21f, 0.24f)).Lacquer(); pen.Tube(Bow(4.56f, 7.47f), _ => 0.075f, 10);
            pen.Ink(gold).Lacquer(); foreach (float s in new[] { -1f, 1f }) { pen.Box(new Vector3(s * 4.40f, 7.05f + Rise(4.4f), 0f), new Vector3(0.09f, 0.36f, 0.64f), 0.03f); pen.Box(new Vector3(s * 4.06f, 6.72f + Rise(4.06f), 0f), new Vector3(0.09f, 0.38f, 0.50f), 0.03f); }
            // post and framed plaque, leaning towards whoever comes
            pen.Ink(red).Lacquer(); pen.Box(new Vector3(0f, 5.88f, 0f), new Vector3(0.34f, 1.34f, 0.26f), 0.03f); pen.At(new Vector3(0f, 5.92f, -0.30f), new Vector3(-9f, 0f, 0f)); pen.Ink(black).Lacquer(); pen.Box(Vector3.zero, new Vector3(0.72f, 1.02f, 0.07f), 0.02f);
            pen.Ink(gold).Lacquer(); foreach (float s in new[] { -1f, 1f }) { pen.Box(new Vector3(s * 0.38f, 0f, -0.03f), new Vector3(0.09f, 1.18f, 0.13f), 0.03f); pen.Box(new Vector3(0f, s * 0.54f, -0.03f), new Vector3(0.92f, 0.10f, 0.13f), 0.03f); }
            pen.Ink(Rgb(1f, 0.80f, 0.40f), 0.10f); pen.Ellipsoid(new Vector3(-0.09f, -0.20f, -0.06f), new Vector3(0.14f, 0.10f, 0.03f), 12, 8); pen.Rod(new Vector3(0.03f, -0.18f, -0.06f), new Vector3(0.03f, 0.30f, -0.06f), 0.028f, 0.024f, 6); pen.Tube(new[] { new Vector3(0.03f, 0.30f, -0.06f), new Vector3(0.13f, 0.20f, -0.06f), new Vector3(0.19f, 0.08f, -0.06f) }, t => 0.040f * (1f - t) + 0.008f, 6); pen.Home(); // a single note
            // straw rope: three strands turning round each other, thick in the middle
            Vector3 Sag(float t) { float u = t * 2f - 1f; return new Vector3(u * 2.62f, 4.42f - 0.52f * (1f - u * u), -0.36f); } Color straw = Rgb(0.66f, 0.54f, 0.33f);
            for (int k = 0; k < 3; k++) { var strand = new List<Vector3>(); for (int i = 0; i <= 96; i++) { float t = i / 96f, a = t * 60f + k * Mathf.PI * 2f / 3f, r = 0.035f + 0.075f * Mathf.Sin(t * Mathf.PI); strand.Add(Sag(t) + new Vector3(0f, Mathf.Cos(a) * r, Mathf.Sin(a) * r)); } int kk = k; pen.Ink(straw).Wood(); pen.Tube(strand, t => 0.030f + 0.062f * Mathf.Sin(t * Mathf.PI), 7, t => straw * (0.86f + 0.10f * kk)); }
            foreach (float s in new[] { -1f, 1f }) { pen.Ink(straw * 0.8f).Wood(); pen.Tube(new[] { Sag(s < 0 ? 0f : 1f) + new Vector3(s * 0.02f, 0f, 0f), new Vector3(s * 2.80f, 4.46f, -0.24f), new Vector3(s * 2.82f, 4.44f, 0.1f) }, _ => 0.045f, 6); }
            foreach (float t in new[] { 0.22f, 0.5f, 0.78f }) for (int k = 0; k < 9; k++) { var p = Sag(t) + new Vector3((k - 4) * 0.016f, -0.06f, R(g, -0.05f, 0.05f)); float len = R(g, 0.40f, 0.58f); pen.Ink(straw * R(g, 0.72f, 1.12f)).Wood(); pen.Tube(new[] { p, p + new Vector3((k - 4) * 0.016f, -len * 0.5f, 0f), p + new Vector3((k - 4) * 0.034f + R(g, -0.02f, 0.02f), -len, R(g, -0.03f, 0.03f)) }, u => 0.022f * (1f - 0.5f * u), 5); }
            // folded paper, every fold turned the other way
            foreach (float t in new[] { 0.36f, 0.64f }) { Vector3 p = Sag(t) + new Vector3(0f, -0.08f, -0.06f); for (int k = 0; k < 4; k++) { float side = k % 2 == 0 ? 1f : -1f; pen.At(p + new Vector3(0.10f * k - 0.12f, -0.12f - 0.19f * k, -0.01f * k), new Vector3(0f, side * 26f, -13f)); pen.Ink(Rgb(0.93f, 0.91f, 0.86f) * (k % 2 == 0 ? 1f : 0.86f), 0.05f); pen.Box(Vector3.zero, new Vector3(0.24f, 0.25f, 0.012f)); } pen.Home(); }
            return pen;
        });

        // ---------------------------------------------------------------- hollow dragon, looking along +x
        private static readonly float[] _hx = { -1.45f, -0.95f, -0.40f, 0.05f, 0.40f, 0.72f, 1.10f, 1.50f, 1.80f, 2.02f, 2.14f };
        private static readonly float[] _hTop = { 0.62f, 0.76f, 0.84f, 0.80f, 0.68f, 0.44f, 0.35f, 0.34f, 0.42f, 0.32f, 0.16f }, _hLow = { -0.62f, -0.62f, -0.46f, -0.26f, -0.15f, -0.12f, -0.13f, -0.12f, -0.07f, -0.02f, 0.05f }, _hWide = { 0.60f, 0.70f, 0.78f, 0.68f, 0.52f, 0.39f, 0.33f, 0.33f, 0.31f, 0.23f, 0.10f };

        private static void Tooth(MeshPen pen, Vector3 at, float len, float r, float back) => pen.Tube(new[] { at, at + new Vector3(-back * 0.35f, len * 0.55f, 0f), at + new Vector3(-back, len, 0f) }, t => Mathf.Lerp(r, 0.006f, Mathf.Pow(t, 1.2f)), 7);

        /// <summary>Skull of the hollow dragon without its lower jaw. The neck joins at x = -1.2, the jaw hangs at (-0.28, -0.20).</summary>
        public static Mesh DragonHead => Get("DragonHead", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(9); Color hide = Rgb(0.055f, 0.050f, 0.105f), crest = Rgb(0.17f, 0.13f, 0.27f), bone = Rgb(0.66f, 0.59f, 0.52f), old = Rgb(0.30f, 0.23f, 0.25f);
            const int rows = 44, cols = 27; var at = new Vector3[rows, cols]; float X(int i) => Mathf.Lerp(-1.45f, 2.14f, i / (rows - 1f));
            for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++)
            {
                float x = X(i), a = j / (cols - 1f) * Mathf.PI * 2f, top = Along(_hx, _hTop, x), low = Along(_hx, _hLow, x), w = Along(_hx, _hWide, x), c = Mathf.Cos(a), s = Mathf.Sin(a); float Sq(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 0.80f);
                float cheek = Mathf.Exp(-Mathf.Pow((x + 0.30f) / 0.34f, 2f)) * Mathf.Exp(-Mathf.Pow((s + 0.45f) / 0.45f, 2f)) * 0.14f, hollow = Mathf.Exp(-Mathf.Pow((x - 0.98f) / 0.30f, 2f)) * Mathf.Exp(-Mathf.Pow((s - 0.10f) / 0.5f, 2f)) * 0.07f, ridge = s > 0.86f ? 0.05f * Mathf.Clamp01(x + 0.6f) : 0f;
                at[i, j] = new Vector3(x, (top + low) * 0.5f + Sq(s) * (top - low) * 0.5f + ridge, Sq(c) * (w + cheek - hollow)) + new Vector3(0f, 0.018f, 0.018f) * MeshPen.Noise(new Vector3(x * 3f, a * 2f, 1f));
            }
            Color Tone(int i, int j) { float x = X(i), s = Mathf.Sin(j / (cols - 1f) * Mathf.PI * 2f), edge = x + 0.55f + 0.30f * s + 0.22f * MeshPen.Noise(new Vector3(x * 2.2f, j * 0.6f, 4f)), k = Mathf.Clamp01(edge * 3f); var c = Color.Lerp(Color.Lerp(hide, crest, Mathf.Clamp01(s)), Color.Lerp(old, bone, Mathf.Clamp01(0.55f + 0.6f * s)), k); c.a = k < 0.5f ? 0.55f : 0f; return c; }
            Vector3 Place_(int i, int j) => new Vector3(X(i) + 5f, j * 0.34f, 0f);
            // hide at the back, bone in front: two skins that share the row between them
            int cut = 0; while (X(cut) < -0.32f) cut++; Vector3[,] Rows(int a, int b) { var q = new Vector3[b - a + 1, cols]; for (int i = a; i <= b; i++) for (int j = 0; j < cols; j++) q[i - a, j] = at[i, j]; return q; }
            pen.Ink(hide).Scales(); pen.Skin(Rows(0, cut), Tone, Place_); pen.Ink(bone).Bone(); pen.Skin(Rows(cut, rows - 1), (i, j) => { var c = Tone(i + cut, j); c.a = 0f; return c; }, (i, j) => new Vector3(X(i + cut), at[i + cut, j].y, at[i + cut, j].z));
            pen.Ink(Rgb(0.20f, 0.05f, 0.10f), 0.08f); pen.Ellipsoid(new Vector3(0.85f, -0.13f, 0f), new Vector3(1.05f, 0.06f, 0.26f), 16, 8); // roof of the mouth
            foreach (float s in new[] { -1f, 1f })
            {
                // eye: a deep hole with a slit of light in it, under a heavy angry brow
                pen.Ink(Rgb(0.03f, 0.015f, 0.05f)); pen.At(new Vector3(0.42f, 0.33f, s * 0.44f), new Vector3(0f, s * 14f, -20f)); pen.Ellipsoid(Vector3.zero, new Vector3(0.31f, 0.185f, 0.15f), 16, 10); pen.Ink(Rgb(1f, 0.13f, 0.46f), 0.62f); pen.Ellipsoid(new Vector3(0.03f, 0f, s * 0.115f), new Vector3(0.155f, 0.078f, 0.06f), 12, 8); pen.Ink(Rgb(0.03f, 0.01f, 0.05f)); pen.Ellipsoid(new Vector3(0.05f, 0f, s * 0.165f), new Vector3(0.024f, 0.074f, 0.03f), 8, 6); pen.Home();
                pen.Ink(bone * 0.92f).Bone(); pen.Tube(new[] { new Vector3(-0.30f, 0.62f, s * 0.60f), new Vector3(0.02f, 0.66f, s * 0.62f), new Vector3(0.34f, 0.55f, s * 0.58f), new Vector3(0.68f, 0.34f, s * 0.46f), new Vector3(0.92f, 0.24f, s * 0.34f) }, t => 0.115f * Mathf.Sin(Mathf.Clamp01(t * 0.86f + 0.12f) * Mathf.PI) + 0.02f, 9); pen.Tube(new[] { new Vector3(0.86f, 0.10f, s * 0.36f), new Vector3(0.44f, 0.10f, s * 0.52f), new Vector3(0.0f, 0.16f, s * 0.70f), new Vector3(-0.42f, 0.06f, s * 0.84f) }, t => 0.05f + 0.05f * t, 8);
                // nostril
                pen.Tube(new[] { new Vector3(1.66f, 0.36f, s * 0.20f), new Vector3(1.86f, 0.43f, s * 0.24f), new Vector3(1.99f, 0.34f, s * 0.24f), new Vector3(1.95f, 0.22f, s * 0.26f) }, t => 0.075f * Mathf.Sin(Mathf.Clamp01(t * 0.8f + 0.1f) * Mathf.PI) + 0.012f, 8); pen.Ink(Rgb(0.05f, 0.02f, 0.06f)); pen.Ellipsoid(new Vector3(1.87f, 0.28f, s * 0.285f), new Vector3(0.09f, 0.055f, 0.05f), 10, 7);
                // teeth
                pen.Ink(Rgb(0.90f, 0.86f, 0.76f)).Bone(); for (int k = 0; k < 9; k++) { float x = 0.66f + k * 0.158f, big = k == 6 ? 0.46f : k == 3 ? 0.30f : R(g, 0.15f, 0.22f); Tooth(pen, new Vector3(x, Along(_hx, _hLow, x) + 0.05f, s * (Along(_hx, _hWide, x) - 0.05f)), -big, k == 6 ? 0.072f : 0.046f, big * 0.30f); }
                // horns like old antlers
                pen.Ink(bone).Bone(); Vector3[] horn = { new Vector3(-0.28f, 0.70f, s * 0.36f), new Vector3(-0.62f, 1.10f, s * 0.50f), new Vector3(-1.10f, 1.42f, s * 0.66f), new Vector3(-1.72f, 1.60f, s * 0.80f), new Vector3(-2.40f, 1.86f, s * 0.86f), new Vector3(-2.92f, 2.30f, s * 0.84f) }; Color Aged(float t) => Color.Lerp(old * 0.8f, bone, t); var soft = new List<Vector3>(); for (int i = 0; i <= 24; i++) soft.Add(Curve(horn, i / 24f)); pen.Tube(soft, t => Mathf.Lerp(0.150f, 0.018f, Mathf.Pow(t, 0.8f)) * (1f + 0.07f * Mathf.Sin(t * 60f)), 11, Aged);
                foreach (var (from, tip, r) in new[] { (0.38f, new Vector3(-1.02f, 2.10f, s * 0.92f), 0.075f), (0.62f, new Vector3(-2.02f, 2.28f, s * 1.10f), 0.060f), (0.30f, new Vector3(-0.42f, 1.62f, s * 0.80f), 0.050f) }) { var a = Curve(horn, from); pen.Tube(new[] { a, Vector3.Lerp(a, tip, 0.5f) + new Vector3(-0.12f, -0.02f, 0f), tip }, t => Mathf.Lerp(r, 0.010f, t), 8, Aged); }
                // spikes behind the cheek
                for (int k = 0; k < 4; k++) { var a = new Vector3(-0.56f - k * 0.07f, 0.34f - k * 0.27f, s * (0.74f - k * 0.03f)); pen.Tube(new[] { a, a + new Vector3(-0.42f, 0.10f - k * 0.10f, s * 0.26f), a + new Vector3(-0.98f + k * 0.08f, 0.26f - k * 0.20f, s * 0.34f) }, t => Mathf.Lerp(0.085f, 0.008f, t), 7, Aged); }
                // long whiskers
                var wh = new List<Vector3>(); for (int i = 0; i <= 26; i++) { float t = i / 26f; wh.Add(new Vector3(1.78f + 0.62f * Mathf.Sin(t * 2.6f) - 3.4f * t * t, 0.16f - 0.42f * Mathf.Sin(t * 3.4f) + 0.55f * t * t, s * (0.30f + 1.05f * Mathf.Sqrt(t)))); } pen.Ink(crest).Scales(); pen.Tube(wh, t => Mathf.Lerp(0.060f, 0.008f, t), 7, t => { var c = Color.Lerp(crest, Rgb(0.44f, 0.20f, 0.62f), t); c.a = 0.2f; return c; });
            }
            // mane: torn shadow with a violet edge
            for (int k = 0; k < 64; k++)
            {
                float a = Mathf.Lerp(-0.35f, Mathf.PI + 0.35f, k / 63f) + R(g, -0.07f, 0.07f), x0 = R(g, -1.05f, -0.45f), len = R(g, 1.1f, 2.5f), wave = R(g, 0f, 6f), lift = R(g, 0.05f, 0.5f); var p = new List<Vector3>(); float r0 = Along(_hx, _hWide, x0);
                Vector3 o = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)); for (int i = 0; i <= 9; i++) { float t = i / 9f; p.Add(new Vector3(x0 - len * t, 0.06f, 0f) + o * (r0 * 0.88f + lift * Mathf.Sin(t * 1.9f)) + new Vector3(0f, Mathf.Sin(t * 5f + wave) * 0.10f * t - 0.18f * t * t, Mathf.Cos(t * 4f + wave) * 0.08f * t)); }
                pen.Ink(hide); pen.Tube(p, t => 0.105f * Mathf.Pow(1f - t, 0.8f) * (0.55f + 0.45f * Mathf.Sin(Mathf.Min(1f, t * 3f) * 1.57f)) + 0.004f, 6, t => { var c = Color.Lerp(hide * 0.8f, Rgb(0.46f, 0.18f, 0.66f), t * t); c.a = 0.22f * t * t; return c; }, false, 0.8f);
            }
            return pen;
        });

        private static Vector3 Curve(Vector3[] p, float t)
        {
            float f = Mathf.Clamp01(t) * (p.Length - 1); int i = Mathf.Min((int)f, p.Length - 2); f -= i; Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
            return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
        }

        /// <summary>Lower jaw. It turns round its own origin.</summary>
        public static Mesh DragonJaw => Get("DragonJaw", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(10); Color bone = Rgb(0.72f, 0.66f, 0.60f), old = Rgb(0.36f, 0.28f, 0.30f); const int rows = 26, cols = 19; float[] xs = { -0.30f, 0.10f, 0.70f, 1.30f, 1.80f, 2.12f, 2.26f }, wide = { 0.66f, 0.62f, 0.44f, 0.31f, 0.28f, 0.19f, 0.06f }, low = { -0.34f, -0.40f, -0.32f, -0.26f, -0.25f, -0.17f, -0.04f };
            var at = new Vector3[rows, cols]; for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) { float x = Mathf.Lerp(-0.30f, 2.26f, i / (rows - 1f)), a = j / (cols - 1f) * Mathf.PI * 2f, s = Mathf.Sin(a), w = Along(xs, wide, x), l = Along(xs, low, x); at[i, j] = new Vector3(x, s > 0f ? s * 0.035f : -l * s * 1f, Mathf.Sign(Mathf.Cos(a)) * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 0.75f) * w); }
            pen.Ink(bone).Bone(); pen.Skin(at, (i, j) => { float s = Mathf.Sin(j / (cols - 1f) * Mathf.PI * 2f); return s > 0.05f ? Rgb(0.22f, 0.06f, 0.11f) : Color.Lerp(bone, old, Mathf.Clamp01(-s * 0.7f + (1f - i / 25f) * 0.5f)); }, (i, j) => at[i, j]);
            foreach (float s in new[] { -1f, 1f }) { pen.Ink(Rgb(0.90f, 0.86f, 0.76f)).Bone(); for (int k = 0; k < 9; k++) { float x = 0.72f + k * 0.165f, big = k == 7 ? 0.36f : R(g, 0.12f, 0.19f); Tooth(pen, new Vector3(x, -0.02f, s * (Along(xs, wide, x) - 0.05f)), big, k == 7 ? 0.060f : 0.040f, big * 0.25f); } }
            pen.Ink(Rgb(0.56f, 0.12f, 0.28f), 0.30f); pen.Tube(new[] { new Vector3(0.1f, 0.02f, 0f), new Vector3(0.7f, 0.10f, 0f), new Vector3(1.3f, 0.09f, 0f), new Vector3(1.85f, 0.18f, 0f) }, t => Mathf.Lerp(0.15f, 0.03f, t * t), 10, null, true, 1.3f);
            for (int k = 0; k < 14; k++) { float x = R(g, 0.9f, 2.1f), z = R(g, -0.18f, 0.18f), len = R(g, 0.4f, 0.95f); pen.Ink(Rgb(0.10f, 0.05f, 0.16f)); pen.Tube(new[] { new Vector3(x, Along(xs, low, x) + 0.05f, z), new Vector3(x - 0.10f, -0.32f - len * 0.4f, z), new Vector3(x - 0.42f, -0.30f - len, z * 1.4f) }, t => Mathf.Lerp(0.050f, 0.004f, t), 6, t => { var c = Color.Lerp(Rgb(0.10f, 0.05f, 0.16f), Rgb(0.46f, 0.18f, 0.66f), t * t); c.a = 0.2f * t; return c; }); }
            return pen;
        });

        /// <summary>Leg with four claws. It hangs from its origin and reaches forward.</summary>
        public static Mesh DragonLeg => Get("DragonLeg", () =>
        {
            var pen = new MeshPen(); Color hide = Rgb(0.070f, 0.060f, 0.125f), bone = Rgb(0.82f, 0.77f, 0.68f); Color Skin_(float t) { var c = Color.Lerp(hide, Rgb(0.18f, 0.13f, 0.28f), t); c.a = 0.4f; return c; }
            var arm = new List<Vector3>(); Vector3[] bones = { new Vector3(0f, 0.15f, 0f), new Vector3(-0.42f, -0.42f, -0.22f), new Vector3(-0.50f, -0.92f, -0.30f), new Vector3(0.02f, -1.30f, -0.34f), new Vector3(0.46f, -1.52f, -0.34f) }; for (int i = 0; i <= 18; i++) arm.Add(Curve(bones, i / 18f)); pen.Ink(hide).Scales(); pen.Tube(arm, t => Mathf.Lerp(0.34f, 0.13f, Mathf.Pow(t, 0.7f)) + 0.05f * Mathf.Exp(-Mathf.Pow((t - 0.52f) / 0.1f, 2f)), 12, Skin_);
            for (int k = 0; k < 4; k++)
            {
                float a = k < 3 ? (k - 1) * 0.46f : 0f; Vector3 dir = k < 3 ? new Vector3(1f, -0.10f, a) : new Vector3(-0.9f, -0.35f, 0f), p = new Vector3(0.44f, -1.52f, -0.34f), knuckle = p + dir * 0.30f + Vector3.up * 0.10f, end = p + dir * 0.52f + Vector3.down * 0.06f;
                pen.Ink(hide).Scales(); pen.Tube(new[] { p, knuckle, end }, t => Mathf.Lerp(0.105f, 0.070f, t), 8, Skin_); pen.Ink(bone).Bone(); pen.Tube(new[] { end - dir * 0.04f, end + dir * 0.20f + Vector3.down * 0.04f, end + dir * 0.34f + Vector3.down * 0.26f }, t => Mathf.Lerp(0.072f, 0.006f, t), 7);
            }
            pen.Ink(bone * 0.8f).Bone(); pen.Tube(new[] { new Vector3(-0.50f, -0.90f, -0.30f), new Vector3(-0.78f, -0.84f, -0.34f), new Vector3(-1.02f, -0.62f, -0.36f) }, t => Mathf.Lerp(0.10f, 0.008f, t), 7); return pen;
        });

        // ---------------------------------------------------------------- the raiders' stakes
        /// <summary>A sharpened trunk, 1 long, standing on its origin. Scaled to its real length by the builder.</summary>
        public static Mesh Stake(float len, int seed) => Get($"Stake_{len:F1}_{seed}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(seed * 71 + 3); Color bark = Rgb(0.30f, 0.20f, 0.16f) * R(g, 0.85f, 1.2f), fresh = Rgb(0.74f, 0.54f, 0.36f), burnt = Rgb(0.14f, 0.09f, 0.09f); var p = new List<Vector3>(); float bend = R(g, -0.10f, 0.10f), w = R(g, 0f, 6f), r = R(g, 0.155f, 0.20f); const int n = 16;
            for (int i = 0; i <= n; i++) { float t = i / (float)n; p.Add(new Vector3(Mathf.Sin(t * Mathf.PI) * bend + Mathf.Sin(t * 9f + w) * 0.018f, t * (len - 0.85f), Mathf.Cos(t * 7f + w) * 0.02f)); }
            pen.Ink(bark).Wood(); pen.Tube(p, t => r * (Mathf.Lerp(1.08f, 0.90f, t) + 0.05f * Mathf.Sin(t * 23f + w)), 12, t => Color.Lerp(bark * 0.7f, bark * 1.15f, t));
            for (int k = 0; k < 4; k++) { float t = R(g, 0.15f, 0.9f), a = R(g, 0f, 6.28f); var q = p[Mathf.RoundToInt(t * n)]; var d = new Vector3(Mathf.Cos(a), 0.55f, Mathf.Sin(a)); pen.Ink(bark * 0.8f).Wood(); pen.Rod(q + d * r * 0.6f, q + d * (r + R(g, 0.05f, 0.14f)), 0.05f, 0.035f, 6); } // stumps of cut branches
            var top = p[n]; pen.Ink(fresh).Wood(); pen.At(top); pen.Lathe(new[] { new Vector2(r * 0.93f, -0.02f), new Vector2(r * 0.86f, 0.10f), new Vector2(r * 0.44f, 0.52f), new Vector2(0.012f, 0.86f) }, 7, true, y => Color.Lerp(fresh, burnt, Mathf.Clamp01((y - 0.30f) * 2.2f))); pen.Home(); return pen;
        });

        /// <summary>
        /// The great flute of the temple, lying across the stage: old smoked bamboo with its knots, bound with lacquered thread. The top of the wall
        /// is at y = 0 over the middle hole, the mouth lies at x = -4.1 and the five holes at -2, -1, 0, 1 and 2.
        /// </summary>
        public static Mesh GreatFlute => Get("GreatFlute", () =>
        {
            var pen = new MeshPen(); const float X0 = -4.85f, X1 = 3.55f, RY = 0.47f, RZ = 0.76f; float[] knots = { -3.15f, 2.95f }; const int rows = 85, cols = 41; var at = new Vector3[rows, cols];
            Color light = Rgb(0.66f, 0.38f, 0.12f), smoke = Rgb(0.30f, 0.14f, 0.06f), dark = Rgb(0.055f, 0.030f, 0.030f), lacquer = Rgb(0.52f, 0.07f, 0.06f), gold = Rgb(0.92f, 0.68f, 0.28f);
            float X(int i) => Mathf.Lerp(X0, X1, i / (rows - 1f)); float Wide(float x) { float r = 1f + 0.03f * Mathf.Abs(x) / 4f; foreach (float k in knots) { float d = (x - k) / 0.085f; r += 0.085f * Mathf.Exp(-d * d) - 0.045f * Mathf.Exp(-Mathf.Pow((x - k - 0.16f) / 0.08f, 2f)); } return r; }
            Vector3 Skin(float x, float a, float more = 1f) { float r = Wide(x) * more; return new Vector3(x, -RY + Mathf.Sin(a) * RY * r, Mathf.Cos(a) * RZ * r); }
            for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) at[i, j] = Skin(X(i), j / (cols - 1f) * Mathf.PI * 2f);
            pen.Ink(light).Wood(); pen.Skin(at, (i, j) => { float x = X(i), n = 0.5f + 0.5f * Mathf.Sin(x * 2.3f + Mathf.Sin(j * 0.8f) * 1.3f), end = Mathf.InverseLerp(2.4f, 4.6f, Mathf.Abs(x + 0.4f)); Color c = Color.Lerp(light, smoke, 0.22f * n + 0.62f * end); foreach (float k in knots) c = Color.Lerp(c, smoke * 0.7f, 0.85f * Mathf.Exp(-Mathf.Pow((x - k - 0.10f) / 0.05f, 2f))); c.a = 0f; return c; }, (i, j) => new Vector3(X(i), j / (cols - 1f) * 3.2f, 0f));
            // Bindings of lacquered thread, turn by turn, with a gold ring at both sides.
            foreach (var (from, turns) in new[] { (-4.72f, 6), (-3.72f, 5), (-2.86f, 4), (2.42f, 5), (3.18f, 5) })
                for (int t = -1; t <= turns; t++) { bool rim = t < 0 || t == turns; float x = from + (t + 0.5f) * 0.062f; var p = new Vector3[37]; for (int k = 0; k < 37; k++) p[k] = Skin(x, k / 36f * Mathf.PI * 2f, 1.012f); pen.Ink(rim ? gold : lacquer * (0.85f + 0.1f * (t % 3)), rim ? 0.10f : 0f).Lacquer(); pen.Tube(p, _ => rim ? 0.030f : 0.034f, 7, null, false); }
            // Both ends: the thickness of the wall, and the dark inside.
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side < 0f ? X0 : X1; var lip = new Vector3[4, cols]; float[] size = { 1f, 0.97f, 0.80f, 0.76f }, push = { 0f, 0.035f, 0.030f, -0.10f }; for (int i = 0; i < 4; i++) for (int j = 0; j < cols; j++) { var q = Skin(x, j / (cols - 1f) * Mathf.PI * 2f, size[i]); q.y += RY - RY; lip[i, j] = q + Vector3.right * side * push[i]; }
                pen.Ink(smoke).Wood(); pen.Skin(lip); var hole = new Vector3[2, cols]; for (int j = 0; j < cols; j++) { hole[0, j] = Skin(x, j / (cols - 1f) * Mathf.PI * 2f, 0.77f) - Vector3.right * side * 0.05f; hole[1, j] = new Vector3(x - side * 0.05f, -RY, 0f); } pen.Ink(dark); pen.Skin(hole);
            }
            // The mouth: a worn, scooped oval. The five holes get a scooped rim of dark wood; what lies in them belongs to the song.
            pen.Ink(smoke * 0.8f).Wood(); pen.Ellipsoid(new Vector3(-4.1f, -0.035f, -0.02f), new Vector3(0.36f, 0.055f, 0.27f), 26, 8); pen.Ink(dark); pen.Ellipsoid(new Vector3(-4.1f, -0.004f, -0.02f), new Vector3(0.24f, 0.040f, 0.17f), 24, 8);
            for (int k = -2; k <= 2; k++) { pen.Ink(smoke * 0.55f).Wood(); pen.Ellipsoid(new Vector3(k, -0.065f, 0f), new Vector3(0.62f, 0.085f, 0.62f), 30, 8); } return pen;
        });

        /// <summary>Rope wound round a crossing of stakes, and a rag of the raiders' banner hanging from it.</summary>
        public static Mesh Lashing => Get("Lashing", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(6); Color rope = Rgb(0.62f, 0.50f, 0.32f);
            for (int k = 0; k < 7; k++) { float tilt = k % 2 == 0 ? 0.62f : -0.62f, y0 = (k - 3) * 0.055f; var p = new List<Vector3>(); for (int i = 0; i <= 28; i++) { float a = i / 28f * Mathf.PI * 2f; p.Add(new Vector3(Mathf.Cos(a) * 0.36f, y0 + Mathf.Cos(a) * tilt * 0.36f, Mathf.Sin(a) * 0.42f)); } pen.Ink(rope * R(g, 0.75f, 1.1f)).Wood(); pen.Tube(p, _ => 0.038f, 6, null, false); }
            for (int k = 0; k < 3; k++) { var a = new Vector3(R(g, -0.15f, 0.2f), -0.2f, -0.40f); pen.Ink(rope * 0.85f).Wood(); pen.Tube(new[] { a, a + new Vector3(0.05f, -0.3f, -0.03f), a + new Vector3(R(g, -0.1f, 0.15f), -R(g, 0.5f, 0.9f), 0f) }, t => 0.03f * (1f - 0.4f * t), 6); } return pen;
        });

        /// <summary>A strip of pale cloth that has caught the wind, 1.7 long, blowing along +x.</summary>
        public static Mesh WindRag(int seed) => Get($"WindRag_{seed}", () =>
        {
            var pen = new MeshPen(); const int n = 18; float w = seed * 1.7f; Color a = Rgb(0.30f, 0.66f, 0.72f), b = Rgb(0.62f, 0.92f, 0.96f);
            foreach (float side in new[] { -1f, 1f }) { int s0 = pen.V.Count; for (int i = 0; i <= n; i++) { float t = i / (float)n, h = 0.13f * (1f - 0.5f * t); var c = new Vector3(t * 1.7f, 0.14f * Mathf.Sin(t * 7f + w) * t - 0.20f * t, 0.12f * Mathf.Cos(t * 6f + w) * t); var col = Color.Lerp(a, b, 0.5f + 0.5f * Mathf.Sin(t * 7f + w + 1f)); col.a = 0.16f; foreach (float e in new[] { -1f, 1f }) pen.Vert(c + new Vector3(0f, e * h, side * 0.006f), new Vector3(0.3f * Mathf.Cos(t * 7f + w), 0.2f, side), col); } for (int i = 0; i < n; i++) { int q = s0 + i * 2; pen.Quad(q, q + 1, q + 3, q + 2); } } return pen;
        });
    }
}
