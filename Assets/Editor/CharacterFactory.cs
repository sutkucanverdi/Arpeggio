using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Models the whole cast from the team's drawings: Kuro-Neko, the beast raiders, the Guardian, and the people of the valley.
    /// Every character shares one skeleton, so they all move with CharacterMotion.
    /// </summary>
    public static class CharacterFactory
    {
        public enum Cast { KuroNeko, Lynx, Wolf, Boar, Ferret, Guardian, Master, Courier, LanternMaker, Monk, Drummer, MotherCat }

        private static Color C(float r, float g, float b, float glow = 0f) => new Color(r, g, b, glow);
        private static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static float N(Vector3 p) => MeshPen.Noise(p);

        private class Look
        {
            public float scale = 1f, bulk = 1f, head = 1f, arm = 1f;
            public Color fur, stripe, belly, cloth, trim, pants, belt, wrap = C(0.78f, 0.68f, 0.52f), scarf;
            public bool armor, barefoot = true, hood, bigBelly;
            public float stripes = 0f;      // strength of tabby or tiger bands
        }

        private static Material _mat, _heroMat, _bossMat;

        private static Material Mat(string name, Color rim, float strength, float ink)
        {
            var m = ArpeggioSceneBuilder.SharedMaterial("Valley_" + name, "Arpeggio/Character");
            m.SetColor("_RimColor", rim); m.SetFloat("_RimStrength", strength); m.SetFloat("_InkWidth", ink);
            UnityEditor.EditorUtility.SetDirty(m);
            return m;
        }

        public static void Begin()
        {
            _mat = Mat("Character", C(1f, 0.90f, 0.80f), 0.85f, 0.011f);
            _heroMat = Mat("Hero", C(1f, 0.92f, 0.72f), 1.5f, 0.012f);
            _bossMat = Mat("Guardian", C(0.80f, 0.52f, 1f), 1.7f, 0.016f);
        }

        // ------------------------------------------------------------ helpers
        private static Transform Joint(string n, Transform parent, Vector3 pos)
        {
            var t = new GameObject(n).transform; t.SetParent(parent, false); t.localPosition = pos; return t;
        }

        private static Transform Skin(Cast who, string part, Transform joint, Func<MeshPen> draw)
        {
            var mesh = ValleyMeshes.Get($"Cast_{who}_{part}", draw);
            var go = new GameObject(part); go.transform.SetParent(joint, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = who == Cast.KuroNeko ? _heroMat : who == Cast.Guardian ? _bossMat : _mat;
            return go.transform;
        }

        private static MeshPen Clay(float cell, Action<Sculpt> shape, Action<MeshPen> detail = null)
        {
            var pen = new MeshPen(); var s = new Sculpt(); shape(s); s.Into(pen, cell); detail?.Invoke(pen); return pen;
        }

        private static readonly List<(Vector3 at, float r, float yaw)> _eyes = new List<(Vector3, float, float)>();

        /// <summary>Closed eyes, laid over the open ones: for blinking, sleeping and playing.</summary>
        private static MeshPen Lids(Color skin)
        {
            var pen = new MeshPen();
            foreach (var (at, r, yaw) in _eyes)
            {
                pen.M = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one); pen.Ink(skin); pen.Ellipsoid(V(0f, 0.002f, -0.004f), V(r * 1.34f, r * 1.36f, r * 0.98f), 16, 12);
                var line = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float x = (i / 5f - 1f) * 0.98f, y = -0.42f + 0.40f * x * x, z = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x * 0.557f - y * y * 0.541f)); line.Add(V(x * r, y * r, z * r * 0.99f)); }
                pen.Ink(C(0.07f, 0.04f, 0.06f)); pen.Tube(line, t => r * (0.06f + 0.10f * Mathf.Sin(t * Mathf.PI)), 6);
            }
            return pen;
        }

        private static void Eye(MeshPen pen, Vector3 at, float r, Color iris, bool slit, float glow = 0.12f, float yaw = 0f)
        {
            _eyes.Add((at, r, yaw));
            var keep = pen.M; pen.M = keep * Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            pen.Ink(C(0.07f, 0.04f, 0.06f)); pen.Ellipsoid(V(0f, 0.004f, -0.006f), V(r * 1.22f, r * 1.24f, r * 0.62f), 16, 10);
            pen.Ink(iris, glow); pen.Ellipsoid(Vector3.zero, V(r, r * 1.05f, r * 0.68f), 16, 12);
            pen.Ink(Mul(iris, 0.55f), glow * 0.6f); pen.Ellipsoid(V(0f, r * 0.28f, r * 0.05f), V(r * 0.94f, r * 0.74f, r * 0.665f), 14, 10);
            pen.Ink(C(0.05f, 0.03f, 0.05f)); pen.Ellipsoid(V(0f, 0f, r * 0.42f), V(slit ? r * 0.26f : r * 0.50f, r * (slit ? 0.72f : 0.54f), r * 0.36f), 10, 8);
            pen.Ink(Color.white, 0.75f); pen.Ellipsoid(V(-r * 0.30f, r * 0.40f, r * 0.62f), Vector3.one * r * 0.20f, 7, 6); pen.Ellipsoid(V(r * 0.28f, -r * 0.34f, r * 0.62f), Vector3.one * r * 0.10f, 6, 5);
            pen.M = keep;
        }

        private static void Whiskers(MeshPen pen, float y, float z, float w, Color c)
        {
            pen.Ink(c);
            foreach (float s in new[] { -1f, 1f }) for (int k = -1; k <= 1; k++)
                pen.Tube(new[] { V(s * w * 0.45f, y + k * 0.014f, z), V(s * w * 1.15f, y + k * 0.036f - 0.004f, z - 0.03f), V(s * w * 1.75f, y + k * 0.055f - 0.022f, z - 0.075f) }, t => Mathf.Lerp(0.0035f, 0.001f, t), 4, null, false);
        }

        private static void Ear(Sculpt s, Vector3 root, Vector3 tip, float w, Color outer, Color inner, float blend = 0.03f)
        {
            Vector3 m = Vector3.Lerp(root, tip, 0.45f);
            s.Limb(root, m, w, w * 0.72f, outer, blend); s.Limb(m, tip, w * 0.72f, w * 0.10f, outer, 0.02f);
            s.Carve(Vector3.Lerp(root, tip, 0.46f) + V(0f, 0f, w * 1.02f), V(w * 0.62f, (tip - root).magnitude * 0.42f, w * 0.70f), 0.012f);
            s.Ball(Vector3.Lerp(root, tip, 0.40f) + V(0f, 0f, w * 0.22f), V(w * 0.55f, (tip - root).magnitude * 0.34f, w * 0.30f), inner, 0.004f);
        }

        /// <summary>Fur with soft dark bands, like a tabby or a tiger.</summary>
        private static Func<Vector3, Color, Color> Bands(Color dark, float strength, float freq, Vector3 dir, Color belly, float bellyFrom = 9f) => (p, c) =>
        {
            float w = Vector3.Dot(p, dir) * freq + N(p * 9f) * 1.5f, b = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sin(w) - 0.25f) * 3f)) * strength;
            Color o = Color.Lerp(c, dark, b); o = Color.Lerp(o, belly, Mathf.Clamp01((p.z - bellyFrom) * 14f)); return Mul(o, 1f + N(p * 26f) * 0.10f);
        };

        private static Func<Vector3, Color, Color> Weave(float freq, float depth) => (p, c) =>
        {
            float a = Mathf.Sin((p.x + p.z) * freq) * Mathf.Sin(p.y * freq), r = Mathf.Sin((p.x + p.y * 0.6f) * freq * 0.5f);
            return Mul(c, 1f + a * depth + r * depth * 0.3f);
        };

        private static Func<Vector3, Color, Color> Fabric(Color trim, float hem) => (p, c) =>
        {
            Color o = Mul(c, 1f + N(new Vector3(p.x * 16f, p.y * 4f, p.z * 16f)) * 0.20f + Mathf.Sin(p.y * 230f) * 0.02f); // folds and weave
            return p.y < hem && p.y > hem - 0.022f ? Color.Lerp(o, trim, 0.85f) : o;
        };

        private static Func<Vector3, Color, Color> Lamellar(Color lace, float rows) => (p, c) =>
        {
            float y = Mathf.Repeat(p.y * rows, 1f), x = Mathf.Repeat(Mathf.Atan2(p.x, p.z) * 7f + (Mathf.Floor(p.y * rows) % 2f == 0f ? 0.5f : 0f), 1f);
            Color o = Mul(c, 0.82f + y * 0.45f); if (y < 0.14f) o = Mul(c, 0.32f); else if (y < 0.24f) o = Color.Lerp(o, lace, 0.75f); if (x < 0.07f) o = Mul(o, 0.62f);
            return Mul(o, 1f + N(p * 22f) * 0.14f);
        };

        private static void Spike(MeshPen pen, Vector3 at, Vector3 dir, float len, float r, Color c) { pen.Ink(c); pen.Tube(new[] { at, at + dir * len * 0.5f, at + dir * len }, t => Mathf.Lerp(r, 0.002f, t), 8); }

        private static void Blade(MeshPen pen, float len, float curve, Color guard, Color grip)
        {
            // Handle at the origin, blade along +Z.
            pen.Ink(grip); pen.Tube(new[] { V(0f, 0f, -0.15f), V(0f, 0f, 0.09f) }, _ => 0.020f, 8, t => Mathf.Repeat(t * 7f, 1f) < 0.5f ? grip : Mul(grip, 2.4f));
            pen.Ink(guard, 0.05f); pen.Ellipsoid(V(0f, 0f, 0.10f), V(0.060f, 0.060f, 0.010f), 16, 6);
            const int n = 14; int start = pen.V.Count;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, z = 0.10f + len * t, y = curve * t * t, h = Mathf.Lerp(0.030f, 0.022f, t) * (t > 0.9f ? (1f - t) * 10f : 1f);
                pen.Vert(V(0f, y + h, z), V(0f, 1f, 0f), C(0.42f, 0.46f, 0.56f)); pen.Vert(V(0.007f, y + h * 0.2f, z), V(1f, 0.2f, 0f), C(0.66f, 0.72f, 0.82f)); pen.Vert(V(0f, y - h, z), V(0f, -1f, 0f), C(0.96f, 0.99f, 1f, 0.22f)); pen.Vert(V(-0.007f, y + h * 0.2f, z), V(-1f, 0.2f, 0f), C(0.66f, 0.72f, 0.82f));
            }
            for (int i = 0; i < n; i++) for (int k = 0; k < 4; k++) { int a = start + i * 4 + k, b = start + i * 4 + (k + 1) % 4; pen.Quad(a, b, b + 4, a + 4); }
        }

        // ------------------------------------------------------------ heads (joint = neck, face towards +Z)
        private static MeshPen HeadOf(Cast who, Look k)
        {
            Color dark = C(0.10f, 0.07f, 0.08f), pink = C(0.90f, 0.52f, 0.52f), white = C(0.95f, 0.91f, 0.84f);
            Vector3 h = V(0f, 0.20f, 0.02f); _eyes.Clear();
            switch (who)
            {
                case Cast.KuroNeko: case Cast.MotherCat: case Cast.Lynx: case Cast.Guardian:
                {
                    bool lynx = who == Cast.Lynx, tiger = who == Cast.Guardian, fierce = lynx || tiger; Color fur = k.fur, st = k.stripe;
                    Func<Vector3, Color, Color> face = (p, c) =>
                    {
                        float ax = Mathf.Abs(p.x); Vector3 q = p - h; float o = 0f;
                        if (q.y > 0.05f && q.z > -0.06f) o = Mathf.Max(o, Mathf.Clamp01((Mathf.Sin(ax * 95f + 1.2f) - 0.10f) * 3f) * Mathf.Clamp01((0.12f - ax) * 16f)); // the M on the brow
                        if (ax > 0.13f) o = Mathf.Max(o, Mathf.Clamp01((Mathf.Sin(q.y * 58f + q.z * 26f) - 0.2f) * 3f));                                        // cheek bands
                        if (q.z < -0.02f) o = Mathf.Max(o, Mathf.Clamp01((Mathf.Sin(q.z * 52f + q.y * 10f) - 0.1f) * 3f) * 0.9f);
                        Color r = Color.Lerp(c, st, o * k.stripes); r = Color.Lerp(r, k.belly, Mathf.Clamp01((-0.045f - q.y) * 18f) * Mathf.Clamp01((q.z - 0.02f) * 9f)); return Mul(r, 1f + N(p * 34f) * 0.10f);
                    };
                    return Clay(0.0135f, s =>
                    {
                        s.Ball(h, V(0.225f, 0.195f, 0.205f), fur, 0.05f, default, face).Ball(h + V(-0.115f, -0.055f, 0.06f), V(0.105f, 0.09f, 0.10f), fur, 0.06f, default, face).Ball(h + V(0.115f, -0.055f, 0.06f), V(0.105f, 0.09f, 0.10f), fur, 0.06f, default, face);
                        if (fierce) { s.Ball(h + V(-0.20f, -0.08f, -0.01f), V(0.07f, 0.13f, 0.08f), k.belly, 0.05f, V(0f, 0f, -22f)); s.Ball(h + V(0.20f, -0.08f, -0.01f), V(0.07f, 0.13f, 0.08f), k.belly, 0.05f, V(0f, 0f, 22f)); }
                        s.Ball(h + V(0f, -0.075f, 0.165f), V(0.088f, 0.062f, 0.070f), white, 0.045f).Ball(h + V(-0.040f, -0.082f, 0.205f), V(0.045f, 0.036f, 0.036f), white, 0.02f).Ball(h + V(0.040f, -0.082f, 0.205f), V(0.045f, 0.036f, 0.036f), white, 0.02f);
                        s.Ball(h + V(0f, -0.015f, 0.175f), V(0.042f, 0.060f, 0.055f), Mul(fur, 1.08f), 0.04f);
                        s.Ball(h + V(0f, -0.045f, 0.243f), V(0.027f, 0.018f, 0.016f), pink, 0.008f);
                        if (fierce) { s.Ball(h + V(-0.085f, 0.075f, 0.165f), V(0.075f, 0.026f, 0.045f), fur, 0.025f, V(0f, 0f, -24f), face); s.Ball(h + V(0.085f, 0.075f, 0.165f), V(0.075f, 0.026f, 0.045f), fur, 0.025f, V(0f, 0f, 24f), face); s.Carve(h + V(0f, -0.135f, 0.20f), V(0.062f, 0.034f, 0.06f), 0.012f); s.Ball(h + V(0f, -0.170f, 0.150f), V(0.065f, 0.026f, 0.062f), white, 0.02f); s.Ball(h + V(0f, -0.140f, 0.150f), V(0.045f, 0.012f, 0.045f), C(0.55f, 0.14f, 0.18f), 0.004f); }
                        float e = lynx ? 0.20f : 0.17f; Ear(s, h + V(-0.135f, 0.125f, -0.01f), h + V(-0.205f, 0.13f + e, -0.03f), 0.070f, fur, pink); Ear(s, h + V(0.135f, 0.125f, -0.01f), h + V(0.205f, 0.13f + e, -0.03f), 0.070f, fur, pink);
                        s.Limb(V(0f, 0.08f, 0f), V(0f, -0.05f, -0.01f), 0.095f, 0.10f, fur, 0.05f);
                    }, pen =>
                    {
                        Color iris = tiger ? C(0.78f, 0.34f, 1f) : lynx ? C(0.98f, 0.80f, 0.30f) : who == Cast.MotherCat ? C(0.46f, 0.80f, 0.52f) : C(1f, 0.70f, 0.16f);
                        float r = fierce ? 0.040f : 0.052f; Eye(pen, h + V(-0.092f, 0.022f, 0.176f), r, iris, true, tiger ? 1f : 0.18f, -16f); Eye(pen, h + V(0.092f, 0.022f, 0.176f), r, iris, true, tiger ? 1f : 0.18f, 16f);
                        Whiskers(pen, h.y - 0.075f, h.z + 0.20f, 0.12f, C(0.97f, 0.95f, 0.90f));
                        if (lynx) foreach (float s in new[] { -1f, 1f }) { pen.Ink(dark); pen.Tube(new[] { h + V(s * 0.205f, 0.31f, -0.03f), h + V(s * 0.23f, 0.41f, -0.05f) }, t => Mathf.Lerp(0.018f, 0.002f, t), 6); }
                        if (fierce) foreach (float s in new[] { -1f, 1f }) { pen.Ink(C(0.97f, 0.94f, 0.84f)); pen.Tube(new[] { h + V(s * 0.038f, -0.108f, 0.222f), h + V(s * 0.036f, -0.160f, 0.222f) }, t => Mathf.Lerp(0.011f, 0.002f, t), 6); pen.Tube(new[] { h + V(s * 0.044f, -0.166f, 0.196f), h + V(s * 0.044f, -0.128f, 0.202f) }, t => Mathf.Lerp(0.009f, 0.002f, t), 6); }
                        else { pen.Ink(C(0.34f, 0.20f, 0.18f)); foreach (float s in new[] { -1f, 1f }) pen.Tube(new[] { h + V(0f, -0.066f, 0.246f), h + V(s * 0.012f, -0.094f, 0.243f), h + V(s * 0.046f, -0.106f, 0.226f) }, _ => 0.0042f, 5); }
                        if (who == Cast.MotherCat) { pen.Ink(C(0.82f, 0.36f, 0.42f)); pen.Tube(new[] { h + V(-0.22f, 0.02f, 0.0f), h + V(-0.17f, 0.17f, 0.04f), h + V(0f, 0.225f, 0.05f), h + V(0.17f, 0.17f, 0.04f), h + V(0.22f, 0.02f, 0f) }, _ => 0.038f, 8, t => Mathf.Repeat(t * 9f, 1f) < 0.25f ? C(1f, 0.92f, 0.86f) : C(0.82f, 0.36f, 0.42f), true, 1.6f); }
                        if (tiger) Kabuto(pen, h);
                    });
                }
                case Cast.Wolf: return Clay(0.0135f, s =>
                {
                    Color f = k.fur; Func<Vector3, Color, Color> fur = (p, c) => Mul(Color.Lerp(c, k.belly, Mathf.Clamp01((h.y - 0.05f - p.y) * 14f) * Mathf.Clamp01((p.z - 0.06f) * 9f)), 1f + N(p * 30f) * 0.14f);
                    s.Ball(h, V(0.185f, 0.175f, 0.195f), f, 0.05f, default, fur).Limb(h + V(0f, -0.045f, 0.12f), h + V(0f, -0.080f, 0.345f), 0.085f, 0.048f, f, 0.05f, fur).Ball(h + V(0f, -0.055f, 0.385f), V(0.032f, 0.026f, 0.026f), dark, 0.008f);
                    s.Ball(h + V(-0.15f, -0.07f, 0.03f), V(0.06f, 0.10f, 0.07f), k.belly, 0.05f, V(0f, 0f, -20f)).Ball(h + V(0.15f, -0.07f, 0.03f), V(0.06f, 0.10f, 0.07f), k.belly, 0.05f, V(0f, 0f, 20f));
                    Ear(s, h + V(-0.10f, 0.13f, 0f), h + V(-0.145f, 0.36f, -0.03f), 0.062f, f, pink); Ear(s, h + V(0.10f, 0.13f, 0f), h + V(0.145f, 0.36f, -0.03f), 0.062f, f, pink);
                    // hood
                    s.Ball(h + V(0f, 0.045f, -0.055f), V(0.235f, 0.205f, 0.200f), k.cloth, 0.012f, default, Fabric(k.trim, -9f)).Limb(h + V(0f, -0.15f, -0.03f), h + V(0f, -0.24f, -0.02f), 0.205f, 0.23f, k.cloth, 0.06f, Fabric(k.trim, -9f)).Limb(h + V(0f, 0.08f, -0.20f), h + V(0f, -0.10f, -0.34f), 0.10f, 0.02f, k.cloth, 0.06f);
                }, pen => { Eye(pen, h + V(-0.078f, 0.030f, 0.158f), 0.034f, C(0.98f, 0.74f, 0.26f), false, 0.2f, -22f); Eye(pen, h + V(0.078f, 0.030f, 0.158f), 0.034f, C(0.98f, 0.74f, 0.26f), false, 0.2f, 22f); pen.Ink(Mul(k.fur, 0.6f)); foreach (float s in new[] { -1f, 1f }) pen.Tube(new[] { h + V(s * 0.03f, 0.060f, 0.185f), h + V(s * 0.115f, 0.092f, 0.140f) }, t => Mathf.Lerp(0.014f, 0.006f, t), 6); });
                case Cast.Boar: return Clay(0.015f, s =>
                {
                    Color f = k.fur; Func<Vector3, Color, Color> fur = (p, c) => Mul(c, 1f + N(p * 24f) * 0.22f);
                    s.Ball(h, V(0.235f, 0.215f, 0.235f), f, 0.05f, default, fur).Ball(h + V(0f, -0.10f, 0.05f), V(0.21f, 0.14f, 0.19f), f, 0.08f, default, fur).Limb(h + V(0f, -0.055f, 0.14f), h + V(0f, -0.090f, 0.335f), 0.125f, 0.088f, Mul(f, 1.12f), 0.06f, fur).Ball(h + V(0f, -0.085f, 0.385f), V(0.095f, 0.076f, 0.034f), C(0.80f, 0.46f, 0.44f), 0.02f);
                    s.Carve(h + V(-0.036f, -0.082f, 0.425f), V(0.018f, 0.026f, 0.022f), 0.008f).Carve(h + V(0.036f, -0.082f, 0.425f), V(0.018f, 0.026f, 0.022f), 0.008f); s.Ball(h + V(-0.10f, 0.065f, 0.185f), V(0.09f, 0.038f, 0.06f), Mul(f, 0.8f), 0.03f, V(0f, 0f, -22f)).Ball(h + V(0.10f, 0.065f, 0.185f), V(0.09f, 0.038f, 0.06f), Mul(f, 0.8f), 0.03f, V(0f, 0f, 22f));
                    Ear(s, h + V(-0.17f, 0.13f, -0.02f), h + V(-0.33f, 0.23f, 0.02f), 0.066f, f, pink); Ear(s, h + V(0.17f, 0.13f, -0.02f), h + V(0.33f, 0.23f, 0.02f), 0.066f, f, pink);
                }, pen =>
                {
                    Eye(pen, h + V(-0.105f, 0.018f, 0.205f), 0.030f, C(1f, 0.66f, 0.20f), false, 0.3f, -20f); Eye(pen, h + V(0.105f, 0.018f, 0.205f), 0.030f, C(1f, 0.66f, 0.20f), false, 0.3f, 20f); pen.Ink(C(0.95f, 0.90f, 0.76f));
                    foreach (float s in new[] { -1f, 1f }) pen.Tube(new[] { h + V(s * 0.085f, -0.150f, 0.29f), h + V(s * 0.150f, -0.135f, 0.345f), h + V(s * 0.172f, -0.050f, 0.365f), h + V(s * 0.160f, 0.030f, 0.350f) }, t => Mathf.Lerp(0.030f, 0.003f, t), 9);
                    for (int i = 0; i < 13; i++) { float t = i / 12f; Vector3 p = h + V(0f, Mathf.Sin(t * 2.2f + 0.7f) * 0.225f, 0.13f - t * 0.40f); Spike(pen, p + V(((i * 37) % 5 - 2) * 0.012f, 0f, 0f), V(((i * 53) % 7 - 3) * 0.06f, 0.75f, -0.62f).normalized, 0.15f, 0.028f, Mul(k.stripe, 0.9f + (i % 3) * 0.12f)); }
                });
                case Cast.Ferret: return Clay(0.0135f, s =>
                {
                    Color f = k.fur; s.Ball(h, V(0.185f, 0.165f, 0.185f), f, 0.05f).Limb(h + V(0f, -0.04f, 0.10f), h + V(0f, -0.065f, 0.225f), 0.085f, 0.045f, f, 0.05f).Ball(h + V(-0.135f, 0.135f, -0.02f), V(0.050f, 0.050f, 0.028f), f, 0.02f).Ball(h + V(0.135f, 0.135f, -0.02f), V(0.050f, 0.050f, 0.028f), f, 0.02f);
                    // ninja wrap: forehead, and mouth cloth
                    s.Ball(h + V(0f, 0.075f, -0.015f), V(0.200f, 0.110f, 0.196f), k.cloth, 0.004f, V(-8f, 0f, 0f), Fabric(k.trim, -9f)).Limb(h + V(0f, -0.085f, 0.075f), h + V(0f, -0.090f, 0.215f), 0.118f, 0.066f, k.cloth, 0.004f, Fabric(k.trim, -9f)).Limb(h + V(0f, -0.10f, 0f), h + V(0f, -0.20f, -0.01f), 0.165f, 0.14f, k.cloth, 0.04f, Fabric(k.trim, -9f));
                }, pen => { Eye(pen, h + V(-0.078f, 0.008f, 0.156f), 0.040f, C(1f, 0.88f, 0.30f), false, 0.55f, -20f); Eye(pen, h + V(0.078f, 0.008f, 0.156f), 0.040f, C(1f, 0.88f, 0.30f), false, 0.55f, 20f); foreach (float s in new[] { -1f, 1f }) { pen.Ink(k.cloth); pen.Tube(new[] { h + V(0f, 0.05f, -0.19f), h + V(s * 0.05f, 0.03f, -0.30f), h + V(s * 0.09f, -0.05f, -0.42f) }, t => Mathf.Lerp(0.030f, 0.012f, t), 6, null, true, 0.6f); } });
                case Cast.Master: return Clay(0.0125f, s =>
                {
                    Color skin = k.fur, hair = C(0.075f, 0.06f, 0.065f);
                    Func<Vector3, Color, Color> face = (p, c) => { Vector3 q = p - h; float beard = Mathf.Clamp01((-0.055f - q.y) * 14f) * Mathf.Clamp01((0.10f - Mathf.Abs(q.y + 0.13f)) * 14f) * 0.24f; float blush = Mathf.Clamp01(1f - ((Mathf.Abs(q.x) - 0.105f) * (Mathf.Abs(q.x) - 0.105f) + (q.y + 0.045f) * (q.y + 0.045f)) * 420f) * 0.20f; return Color.Lerp(Color.Lerp(c, C(0.34f, 0.27f, 0.26f), beard), C(0.88f, 0.48f, 0.42f), blush); };
                    s.Ball(h, V(0.185f, 0.205f, 0.190f), skin, 0.05f, default, face).Ball(h + V(0f, -0.105f, 0.035f), V(0.150f, 0.105f, 0.145f), skin, 0.06f, default, face).Ball(h + V(0f, -0.025f, 0.196f), V(0.026f, 0.040f, 0.034f), skin, 0.03f, default, face).Ball(h + V(0f, -0.050f, 0.214f), V(0.030f, 0.021f, 0.022f), skin, 0.018f, default, face);
                    s.Ball(h + V(-0.188f, -0.020f, 0.0f), V(0.026f, 0.046f, 0.036f), skin, 0.015f).Ball(h + V(0.188f, -0.020f, 0f), V(0.026f, 0.046f, 0.036f), skin, 0.015f).Limb(V(0f, 0.10f, 0f), V(0f, -0.05f, -0.01f), 0.082f, 0.090f, skin, 0.05f);
                    Func<Vector3, Color, Color> comb = (p, c) => Mul(c, 1f + Mathf.Max(0f, Mathf.Sin(p.x * 90f + p.z * 24f)) * 0.45f);
                    s.Ball(h + V(0f, 0.085f, -0.030f), V(0.200f, 0.160f, 0.195f), hair, 0.006f, V(-14f, 0f, 0f), comb).Ball(h + V(-0.085f, 0.185f, 0.095f), V(0.095f, 0.052f, 0.080f), hair, 0.03f, V(0f, 0f, 14f), comb).Ball(h + V(0.060f, 0.195f, 0.095f), V(0.110f, 0.056f, 0.084f), hair, 0.03f, V(0f, 0f, -10f), comb).Ball(h + V(0f, -0.03f, -0.115f), V(0.165f, 0.150f, 0.095f), hair, 0.04f, default, comb).Ball(h + V(-0.172f, 0.035f, 0.035f), V(0.022f, 0.060f, 0.045f), hair, 0.02f).Ball(h + V(0.172f, 0.035f, 0.035f), V(0.022f, 0.060f, 0.045f), hair, 0.02f);
                }, pen =>
                {
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Eye(pen, h + V(s * 0.068f, 0.020f, 0.166f), 0.027f, C(0.40f, 0.25f, 0.16f), false, 0.05f, s * 10f); pen.Ink(C(0.075f, 0.055f, 0.06f)); pen.Tube(new[] { h + V(s * 0.030f, 0.076f, 0.186f), h + V(s * 0.072f, 0.090f, 0.178f), h + V(s * 0.118f, 0.072f, 0.150f) }, t => 0.012f - 0.004f * t, 7);
                        // thin rectangular glasses
                        var rim = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float a = i / 24f * Mathf.PI * 2f, cx = Mathf.Cos(a), sy = Mathf.Sin(a); rim.Add(h + V(s * 0.070f + Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), 0.55f) * 0.050f, 0.016f + Mathf.Sign(sy) * Mathf.Pow(Mathf.Abs(sy), 0.55f) * 0.034f, 0.206f - Mathf.Abs(s * 0.070f + cx * 0.05f) * 0.16f)); }
                        pen.Ink(C(0.30f, 0.30f, 0.34f)); pen.Tube(rim, _ => 0.0052f, 6, null, false); pen.Tube(new[] { h + V(s * 0.120f, 0.022f, 0.188f), h + V(s * 0.186f, 0.020f, 0.09f), h + V(s * 0.196f, 0.006f, 0.0f) }, _ => 0.0046f, 5);
                        pen.Ink(Color.white, 0.30f); pen.Tube(new[] { h + V(s * 0.070f - 0.026f, 0.000f, 0.2075f), h + V(s * 0.070f - 0.008f, 0.032f, 0.2085f) }, _ => 0.0030f, 4);
                    }
                    pen.Ink(C(0.30f, 0.30f, 0.34f)); pen.Tube(new[] { h + V(-0.022f, 0.022f, 0.204f), h + V(0f, 0.029f, 0.212f), h + V(0.022f, 0.022f, 0.204f) }, _ => 0.0048f, 5);
                    pen.Ink(C(0.52f, 0.20f, 0.20f)); pen.Tube(new[] { h + V(-0.062f, -0.092f, 0.166f), h + V(-0.028f, -0.118f, 0.186f), h + V(0.028f, -0.118f, 0.186f), h + V(0.062f, -0.092f, 0.166f) }, t => 0.0045f + 0.003f * Mathf.Sin(t * Mathf.PI), 6);
                });
                case Cast.Courier: return Clay(0.0125f, s =>
                {
                    Color f = k.fur; Func<Vector3, Color, Color> feather = (p, c) => Mul(c, 1f + Mathf.Sin(p.y * 90f + Mathf.Sin(p.x * 60f) * 2f) * 0.07f);
                    s.Limb(V(0f, -0.10f, -0.03f), V(0f, 0.16f, -0.05f), 0.085f, 0.052f, f, 0.05f, feather).Limb(V(0f, 0.16f, -0.05f), V(0f, 0.34f, 0.03f), 0.052f, 0.060f, f, 0.05f, feather).Ball(V(0f, 0.385f, 0.055f), V(0.100f, 0.088f, 0.115f), f, 0.05f, default, feather).Ball(V(0f, 0.415f, 0.03f), V(0.105f, 0.060f, 0.115f), k.stripe, 0.012f, V(-8f, 0f, 0f), feather);
                    s.Limb(V(0f, 0.375f, 0.13f), V(0f, 0.315f, 0.50f), 0.044f, 0.007f, C(0.98f, 0.70f, 0.18f), 0.02f, (p, c) => Color.Lerp(c, C(0.86f, 0.34f, 0.14f), Mathf.Clamp01((p.z - 0.30f) * 5f)));
                }, pen =>
                {
                    Eye(pen, V(-0.080f, 0.392f, 0.100f), 0.026f, C(1f, 0.86f, 0.32f), false, 0.15f, -58f); Eye(pen, V(0.080f, 0.392f, 0.100f), 0.026f, C(1f, 0.86f, 0.32f), false, 0.15f, 58f);
                    for (int i = 0; i < 5; i++) { pen.Ink(Mul(k.stripe, 0.9f + i * 0.12f)); pen.Tube(new[] { V((i - 2) * 0.012f, 0.455f, 0.0f), V((i - 2) * 0.022f, 0.480f - i * 0.004f, -0.12f), V((i - 2) * 0.030f, 0.420f - i * 0.02f, -0.27f - i * 0.012f) }, t => Mathf.Lerp(0.014f, 0.003f, t), 6); }
                });
                case Cast.LanternMaker: return Clay(0.0135f, s =>
                {
                    Color f = k.fur; Func<Vector3, Color, Color> mask = (p, c) => { Vector3 q = p - h; float ax = Mathf.Abs(q.x); float m = Mathf.Clamp01(1f - ((ax - 0.105f) * (ax - 0.105f) * 55f + (q.y - 0.005f) * (q.y - 0.005f) * 110f)) * Mathf.Clamp01(q.z * 14f); return Mul(Color.Lerp(c, k.stripe, Mathf.Clamp01(m * 2.4f)), 1f + N(p * 30f) * 0.14f); };
                    s.Ball(h, V(0.245f, 0.195f, 0.205f), f, 0.05f, default, mask).Ball(h + V(-0.145f, -0.055f, 0.03f), V(0.115f, 0.10f, 0.10f), f, 0.06f, default, mask).Ball(h + V(0.145f, -0.055f, 0.03f), V(0.115f, 0.10f, 0.10f), f, 0.06f, default, mask).Limb(h + V(0f, -0.055f, 0.12f), h + V(0f, -0.070f, 0.235f), 0.082f, 0.050f, white, 0.04f).Ball(h + V(0f, -0.040f, 0.282f), V(0.034f, 0.026f, 0.024f), dark, 0.008f);
                    s.Ball(h + V(-0.165f, 0.165f, -0.01f), V(0.066f, 0.068f, 0.034f), k.stripe, 0.02f).Ball(h + V(0.165f, 0.165f, -0.01f), V(0.066f, 0.068f, 0.034f), k.stripe, 0.02f).Limb(V(0f, 0.08f, 0f), V(0f, -0.05f, 0f), 0.11f, 0.12f, f, 0.05f);
                }, pen => { Eye(pen, h + V(-0.095f, 0.015f, 0.176f), 0.036f, C(0.36f, 0.22f, 0.12f), false, 0.05f, -16f); Eye(pen, h + V(0.095f, 0.015f, 0.176f), 0.036f, C(0.36f, 0.22f, 0.12f), false, 0.05f, 16f); pen.Ink(C(0.90f, 0.40f, 0.24f)); pen.Tube(new[] { h + V(-0.225f, 0.075f, 0.04f), h + V(-0.13f, 0.125f, 0.155f), h + V(0.13f, 0.125f, 0.155f), h + V(0.225f, 0.075f, 0.04f) }, _ => 0.024f, 7); pen.Ink(C(0.30f, 0.16f, 0.14f)); pen.Tube(new[] { h + V(-0.045f, -0.112f, 0.215f), h + V(0f, -0.126f, 0.228f), h + V(0.045f, -0.112f, 0.215f) }, _ => 0.005f, 5); });
                case Cast.Monk: return Clay(0.0125f, s =>
                {
                    Color f = k.fur; Func<Vector3, Color, Color> skin = (p, c) => Mul(c, 1f + N(p * 20f) * 0.20f + Mathf.Sin(p.y * 120f + p.x * 20f) * 0.05f);
                    s.Limb(V(0f, -0.08f, -0.02f), V(0f, 0.15f, 0.06f), 0.085f, 0.072f, f, 0.05f, skin).Ball(h + V(0f, 0.01f, 0.09f), V(0.135f, 0.125f, 0.155f), f, 0.06f, default, skin).Ball(h + V(0f, -0.045f, 0.20f), V(0.105f, 0.060f, 0.075f), f, 0.05f, default, skin).Ball(h + V(-0.075f, 0.070f, 0.165f), V(0.050f, 0.024f, 0.030f), C(0.92f, 0.92f, 0.86f), 0.012f, V(0f, 0f, 18f)).Ball(h + V(0.075f, 0.070f, 0.165f), V(0.050f, 0.024f, 0.030f), C(0.92f, 0.92f, 0.86f), 0.012f, V(0f, 0f, -18f));
                }, pen => { foreach (float s in new[] { -1f, 1f }) { pen.Ink(C(0.10f, 0.08f, 0.07f)); pen.Tube(new[] { h + V(s * 0.042f, 0.022f, 0.232f), h + V(s * 0.072f, 0.010f, 0.222f), h + V(s * 0.102f, 0.024f, 0.200f) }, _ => 0.0065f, 5); pen.Ink(C(0.93f, 0.93f, 0.88f)); pen.Tube(new[] { h + V(s * 0.03f, -0.085f, 0.250f), h + V(s * 0.055f, -0.17f, 0.250f), h + V(s * 0.045f, -0.27f, 0.225f) }, t => Mathf.Lerp(0.016f, 0.004f, t), 7); } pen.Tube(new[] { h + V(0f, -0.10f, 0.245f), h + V(0f, -0.22f, 0.245f), h + V(0.012f, -0.36f, 0.215f) }, t => Mathf.Lerp(0.032f, 0.004f, t), 8); });
                default: return Clay(0.0135f, s => // Drummer: a cheerful frog
                {
                    Color f = k.fur; Func<Vector3, Color, Color> skin = (p, c) => { Color o = Color.Lerp(c, k.belly, Mathf.Clamp01((h.y - 0.045f - p.y) * 20f) * Mathf.Clamp01((p.z + 0.05f) * 9f)); return N(p * 12f) > 0.34f && p.y > h.y ? Mul(o, 0.72f) : o; };
                    s.Ball(h, V(0.265f, 0.165f, 0.215f), f, 0.05f, default, skin).Ball(h + V(0f, -0.075f, 0.03f), V(0.245f, 0.105f, 0.195f), f, 0.06f, default, skin).Ball(h + V(-0.135f, 0.140f, 0.075f), V(0.082f, 0.080f, 0.078f), f, 0.04f, default, skin).Ball(h + V(0.135f, 0.140f, 0.075f), V(0.082f, 0.080f, 0.078f), f, 0.04f, default, skin).Limb(V(0f, 0.08f, 0f), V(0f, -0.05f, 0f), 0.13f, 0.13f, f, 0.05f, skin);
                }, pen => { Eye(pen, h + V(-0.145f, 0.150f, 0.122f), 0.054f, C(1f, 0.80f, 0.26f), false, 0.2f, -18f); Eye(pen, h + V(0.145f, 0.150f, 0.122f), 0.054f, C(1f, 0.80f, 0.26f), false, 0.2f, 18f); pen.Ink(C(0.16f, 0.26f, 0.12f)); var m = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float t = i / 7f - 1f; m.Add(h + V(t * 0.205f, -0.055f + t * t * 0.032f, 0.222f - t * t * 0.105f)); } pen.Tube(m, _ => 0.0065f, 5); });
            }
        }

        private static void Kabuto(MeshPen pen, Vector3 h)
        {
            Color iron = C(0.17f, 0.16f, 0.22f), gold = C(0.98f, 0.76f, 0.30f), red = C(0.62f, 0.12f, 0.18f); var keep = pen.M;
            pen.M = keep * Matrix4x4.TRS(h + V(0f, 0.045f, -0.025f), Quaternion.Euler(-7f, 0f, 0f), Vector3.one);
            pen.Lathe(new[] { new Vector2(0.262f, 0.020f), new Vector2(0.268f, 0.060f), new Vector2(0.250f, 0.150f), new Vector2(0.190f, 0.235f), new Vector2(0.090f, 0.280f), new Vector2(0f, 0.290f) }, 24, false, y => MeshPen.Mix(Mul(iron, 0.8f), Mul(iron, 1.7f), y * 3.4f));
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f; pen.Ink(Mul(iron, 2.2f)); pen.Tube(new[] { V(Mathf.Cos(a) * 0.268f, 0.05f, Mathf.Sin(a) * 0.268f), V(Mathf.Cos(a) * 0.205f, 0.222f, Mathf.Sin(a) * 0.205f), V(Mathf.Cos(a) * 0.05f, 0.292f, Mathf.Sin(a) * 0.05f) }, _ => 0.007f, 5); }
            for (int r = 0; r < 4; r++) for (int i = 0; i <= 18; i++) // neck guard plates
            { float a = Mathf.Lerp(-28f, 208f, i / 18f) * Mathf.Deg2Rad; Vector3 d = V(Mathf.Cos(a), 0f, -Mathf.Sin(a)); pen.Ink(r % 2 == 0 ? iron : Mul(iron, 1.5f)); pen.Ellipsoid(d * (0.270f + r * 0.028f) + V(0f, 0.012f - r * 0.052f, 0f), V(0.052f, 0.036f, 0.030f), 8, 6); if (i % 3 == 0) { pen.Ink(red); pen.Ellipsoid(d * (0.300f + r * 0.028f) + V(0f, -0.010f - r * 0.052f, 0f), Vector3.one * 0.012f, 6, 5); } }
            pen.Ink(Mul(iron, 1.4f)); pen.Tube(new[] { V(-0.225f, 0.030f, 0.150f), V(-0.12f, 0.020f, 0.262f), V(0f, 0.016f, 0.292f), V(0.12f, 0.020f, 0.262f), V(0.225f, 0.030f, 0.150f) }, _ => 0.026f, 8, null, true, 1.3f);
            pen.Ink(gold, 0.16f); pen.Ellipsoid(V(0f, 0.095f, 0.268f), V(0.046f, 0.046f, 0.018f), 14, 8);
            foreach (float s in new[] { -1f, 1f }) { pen.Tube(new[] { V(s * 0.028f, 0.110f, 0.270f), V(s * 0.110f, 0.200f, 0.275f), V(s * 0.185f, 0.330f, 0.250f), V(s * 0.190f, 0.480f, 0.225f), V(s * 0.140f, 0.600f, 0.215f) }, t => Mathf.Lerp(0.032f, 0.004f, t), 9, null, true, 0.55f); Spike(pen, V(s * 0.095f, 0.185f, 0.274f), V(s * -0.25f, 1f, 0f).normalized, 0.13f, 0.016f, gold); }
            pen.M = keep;
        }

        // ------------------------------------------------------------ bodies
        private static Look LookOf(Cast who)
        {
            switch (who)
            {
                case Cast.KuroNeko: return new Look { scale = 1.0f, head = 1.12f, fur = C(0.62f, 0.45f, 0.30f), stripe = C(0.27f, 0.18f, 0.13f), belly = C(0.90f, 0.78f, 0.60f), stripes = 0.95f, cloth = C(0.23f, 0.22f, 0.29f), trim = C(0.52f, 0.46f, 0.50f), pants = C(0.14f, 0.13f, 0.17f), belt = C(0.74f, 0.58f, 0.36f), scarf = C(0.80f, 0.16f, 0.16f) };
                case Cast.Lynx: return new Look { scale = 1.06f, bulk = 1.10f, head = 1.0f, fur = C(0.78f, 0.52f, 0.30f), stripe = C(0.36f, 0.20f, 0.13f), belly = C(0.94f, 0.84f, 0.68f), stripes = 0.8f, cloth = C(0.44f, 0.12f, 0.16f), trim = C(0.76f, 0.54f, 0.32f), pants = C(0.24f, 0.17f, 0.15f), belt = C(0.36f, 0.22f, 0.14f), scarf = C(0.56f, 0.12f, 0.16f), armor = true };
                case Cast.Wolf: return new Look { scale = 1.06f, bulk = 0.96f, fur = C(0.70f, 0.52f, 0.34f), stripe = C(0.40f, 0.30f, 0.22f), belly = C(0.92f, 0.82f, 0.66f), cloth = C(0.36f, 0.32f, 0.26f), trim = C(0.62f, 0.54f, 0.40f), pants = C(0.28f, 0.24f, 0.20f), belt = C(0.40f, 0.26f, 0.16f), scarf = C(0.36f, 0.32f, 0.26f), hood = true };
                case Cast.Boar: return new Look { scale = 1.26f, bulk = 1.42f, head = 1.08f, arm = 1.25f, fur = C(0.44f, 0.27f, 0.20f), stripe = C(0.20f, 0.13f, 0.11f), belly = C(0.60f, 0.42f, 0.32f), cloth = C(0.40f, 0.41f, 0.46f), trim = C(0.62f, 0.44f, 0.26f), pants = C(0.34f, 0.22f, 0.15f), belt = C(0.42f, 0.26f, 0.14f), scarf = C(0.34f, 0.20f, 0.14f), armor = true, bigBelly = true };
                case Cast.Ferret: return new Look { scale = 0.94f, bulk = 0.86f, fur = C(0.42f, 0.24f, 0.17f), stripe = C(0.18f, 0.11f, 0.10f), belly = C(0.86f, 0.74f, 0.58f), cloth = C(0.12f, 0.12f, 0.17f), trim = C(0.34f, 0.32f, 0.42f), pants = C(0.10f, 0.10f, 0.14f), belt = C(0.44f, 0.14f, 0.18f), wrap = C(0.24f, 0.23f, 0.30f), scarf = C(0.13f, 0.12f, 0.18f) };
                case Cast.Guardian: return new Look { scale = 1.80f, bulk = 1.26f, head = 0.94f, arm = 1.12f, fur = C(0.90f, 0.90f, 0.94f), stripe = C(0.12f, 0.11f, 0.17f), belly = C(0.98f, 0.97f, 0.96f), stripes = 1f, cloth = C(0.20f, 0.18f, 0.26f), trim = C(0.72f, 0.16f, 0.22f), pants = C(0.13f, 0.12f, 0.18f), belt = C(0.66f, 0.14f, 0.20f), wrap = C(0.24f, 0.22f, 0.32f), scarf = C(0.50f, 0.08f, 0.14f), armor = true };
                case Cast.Master: return new Look { scale = 1.20f, bulk = 1.10f, head = 1.08f, fur = C(0.86f, 0.64f, 0.50f), stripe = C(0.08f, 0.06f, 0.07f), belly = C(0.86f, 0.64f, 0.50f), cloth = C(0.10f, 0.17f, 0.34f), trim = C(0.93f, 0.94f, 0.97f), pants = C(0.30f, 0.30f, 0.36f), belt = C(0.86f, 0.80f, 0.66f), wrap = C(0.94f, 0.92f, 0.88f), scarf = C(0.93f, 0.94f, 0.97f), barefoot = false };
                case Cast.Courier: return new Look { scale = 1.30f, fur = C(0.84f, 0.88f, 0.94f), stripe = C(0.22f, 0.30f, 0.46f), belly = C(0.96f, 0.97f, 1f), cloth = C(0.34f, 0.44f, 0.60f), trim = C(0.96f, 0.80f, 0.42f), pants = C(0.86f, 0.54f, 0.20f), belt = C(0.56f, 0.34f, 0.18f), scarf = C(0.94f, 0.62f, 0.20f) };
                case Cast.LanternMaker: return new Look { scale = 0.98f, bulk = 1.24f, head = 1.14f, fur = C(0.62f, 0.46f, 0.34f), stripe = C(0.20f, 0.14f, 0.13f), belly = C(0.90f, 0.80f, 0.64f), cloth = C(0.24f, 0.44f, 0.50f), trim = C(0.96f, 0.86f, 0.62f), pants = C(0.26f, 0.20f, 0.20f), belt = C(0.90f, 0.40f, 0.24f), scarf = C(0.90f, 0.40f, 0.24f), bigBelly = true };
                case Cast.Monk: return new Look { scale = 1.02f, bulk = 1.12f, head = 1.34f, fur = C(0.48f, 0.60f, 0.42f), stripe = C(0.28f, 0.38f, 0.26f), belly = C(0.80f, 0.80f, 0.58f), cloth = C(0.78f, 0.46f, 0.18f), trim = C(0.98f, 0.84f, 0.48f), pants = C(0.62f, 0.34f, 0.16f), belt = C(0.46f, 0.20f, 0.14f), wrap = C(0.48f, 0.60f, 0.42f), scarf = C(0.34f, 0.18f, 0.14f) };
                case Cast.Drummer: return new Look { scale = 0.96f, bulk = 1.18f, head = 1.10f, fur = C(0.40f, 0.64f, 0.26f), stripe = C(0.22f, 0.42f, 0.18f), belly = C(0.92f, 0.94f, 0.66f), cloth = C(0.72f, 0.24f, 0.22f), trim = C(0.98f, 0.86f, 0.56f), pants = C(0.22f, 0.20f, 0.28f), belt = C(0.96f, 0.86f, 0.60f), wrap = C(0.40f, 0.64f, 0.26f), scarf = C(0.96f, 0.86f, 0.60f), bigBelly = true };
                default: return new Look { scale = 1.02f, bulk = 1.08f, head = 1.12f, fur = C(0.94f, 0.86f, 0.74f), stripe = C(0.76f, 0.56f, 0.38f), belly = C(1f, 0.96f, 0.90f), stripes = 0.45f, cloth = C(0.52f, 0.40f, 0.72f), trim = C(1f, 0.84f, 0.90f), pants = C(0.44f, 0.32f, 0.60f), belt = C(0.96f, 0.70f, 0.78f), scarf = C(0.82f, 0.36f, 0.42f) };
            }
        }

        /// <summary>Builds a character under owner and returns its animator. Feet stand at the owner's origin.</summary>
        public static CharacterMotion Build(Cast who, Transform owner, out Transform pack, out Renderer packRenderer)
        {
            var k = LookOf(who); float b = k.bulk; pack = null; packRenderer = null;
            bool bird = who == Cast.Courier, robe = who == Cast.Master || who == Cast.Monk || who == Cast.MotherCat;
            var body = Joint("Body", owner, Vector3.zero); body.localScale = Vector3.one * k.scale;
            var mo = owner.gameObject.AddComponent<CharacterMotion>(); mo.body = body;

            const float hipY = 0.66f, thigh = 0.28f, shoulderY = 0.42f, arm1 = 0.23f; float sw = (robe ? 0.225f : 0.215f) * b;
            var hips = Joint("Hips", body, V(0f, bird ? 0.86f : hipY, 0f));
            mo.torso = Joint("Torso", hips, Vector3.zero);
            mo.head = Joint("Head", mo.torso, bird ? V(0f, 0.30f, 0.16f) : V(0f, shoulderY + (who == Cast.Boar ? 0.0f : 0.075f), who == Cast.Boar ? 0.07f : 0.02f)); mo.head.localScale = Vector3.one * k.head;
            Skin(who, "HeadMesh", mo.head, () => HeadOf(who, k));
            if (who != Cast.Monk) { mo.lids = Skin(who, "Lids", mo.head, () => Lids(who == Cast.LanternMaker ? k.stripe : who == Cast.Courier ? k.fur : Mul(k.fur, 0.92f))); mo.lids.localScale = Vector3.zero; }

            if (bird) { Bird(who, k, mo, hips); return mo; }

            var cloth = Fabric(k.trim, -0.155f); var furry = Bands(k.stripe, k.stripes, 62f, V(0.1f, 1f, 0f), k.belly);
            // --- torso
            Skin(who, "TorsoMesh", mo.torso, () => Clay(0.0165f, s =>
            {
                Color main = who == Cast.Boar ? k.fur : k.cloth;
                Func<Vector3, Color, Color> front = (p, c) =>
                {
                    Color o = cloth(p, c); float ax = p.x, y = p.y;
                    if (p.z > 0.02f && y > 0.10f && !k.armor)
                    {
                        float lap = Mathf.Abs(ax + (y - 0.24f) * 0.52f), lap2 = Mathf.Abs(ax - (y - 0.24f) * 0.52f); float open = (y - 0.24f) * 0.52f;
                        if (y > 0.24f && Mathf.Abs(ax) < open) o = who == Cast.Master ? (Mathf.Repeat(ax * 26f, 1f) < 0.35f ? C(0.36f, 0.52f, 0.78f) : k.trim) : k.belly; // shirt or fur in the collar
                        if (lap < 0.020f && ax < 0.10f || lap2 < 0.020f && y > 0.24f) o = k.trim;
                    }
                    return o;
                };
                s.Ball(V(0f, 0.02f, 0f), V(0.185f * b, 0.15f, 0.155f * b), k.armor ? k.pants : k.cloth, 0.06f, default, cloth).Ball(V(0f, 0.17f, 0.005f), V((k.bigBelly ? 0.245f : 0.175f) * b, 0.17f, (k.bigBelly ? 0.225f : 0.145f) * b), main, 0.08f, default, k.armor ? (Func<Vector3, Color, Color>)null : front).Ball(V(0f, 0.325f, 0f), V(0.215f * b, 0.155f, 0.155f * b), main, 0.08f, default, k.armor ? null : front);
                if (k.armor) s.Ball(V(0f, 0.225f, 0.004f), V((k.bigBelly ? 0.262f : 0.212f) * b, 0.225f, (k.bigBelly ? 0.240f : 0.180f) * b), k.cloth, 0.01f, default, Lamellar(k.trim, 13f));
                // skirt of the tunic, hollow underneath
                float flare = robe ? 0.255f : 0.235f, low = robe ? -0.36f : -0.15f; s.Limb(V(0f, 0.07f, 0f), V(0f, low, 0f), 0.165f * b, flare * b, k.armor ? k.cloth : k.cloth, 0.05f, k.armor ? Lamellar(k.trim, 15f) : Fabric(k.trim, low - 0.03f)); s.Carve(V(0f, low - 0.225f, 0f), V(0.34f * b, 0.21f, 0.33f * b), 0.01f);
                if (robe) s.Carve(V(0f, low - 0.02f, 0.20f), V(0.050f, 0.20f, 0.20f), 0.03f);
                s.Limb(V(0f, 0.36f, 0f), V(0f, shoulderY + 0.06f, 0.01f), 0.115f, 0.090f, who == Cast.Master ? k.trim : k.scarf, 0.05f);
            }, pen =>
            {
                float r = (k.bigBelly ? 0.236f : 0.186f) * b, rz = (k.bigBelly ? 0.215f : 0.160f) * b; // belt or rope
                for (int n = 0; n < 2; n++) { var ring = new List<Vector3>(); for (int i = 0; i <= 30; i++) { float a = i / 30f * Mathf.PI * 2f; ring.Add(V(Mathf.Cos(a) * r, 0.072f + n * 0.036f, Mathf.Sin(a) * rz)); } int nn = n; pen.Tube(ring, _ => 0.023f, 7, t => Mul(k.belt, Mathf.Repeat(t * 26f + nn * 0.5f, 1f) < 0.5f ? 1.08f : 0.74f), false); }
                if (who == Cast.KuroNeko) { pen.Ink(C(0.62f, 0.32f, 0.12f)); pen.Ellipsoid(V(0.175f, -0.025f, 0.085f), V(0.046f, 0.054f, 0.046f), 12, 9); pen.Ellipsoid(V(0.175f, 0.036f, 0.085f), V(0.030f, 0.034f, 0.030f), 10, 8); pen.Ink(C(0.80f, 0.60f, 0.34f)); pen.Rod(V(0.175f, 0.062f, 0.085f), V(0.175f, 0.088f, 0.085f), 0.011f, 0.011f, 6); pen.Ink(C(0.78f, 0.64f, 0.34f)); pen.Tube(new[] { V(-0.20f, 0.18f, -0.06f), V(-0.17f, -0.02f, 0.14f), V(-0.12f, -0.26f, 0.32f) }, _ => 0.017f, 8, t => Mathf.Repeat(t * 5f, 1f) < 0.08f ? C(0.42f, 0.30f, 0.14f) : C(0.82f, 0.68f, 0.38f)); }
                if (who == Cast.Master) { pen.Ink(C(0.30f, 0.18f, 0.12f)); pen.Tube(new[] { V(0.17f, 0.16f, 0.14f), V(0.21f, 0.02f, -0.12f), V(0.24f, -0.14f, -0.42f) }, _ => 0.019f, 8); pen.Ink(C(0.80f, 0.64f, 0.34f)); pen.Ellipsoid(V(0.178f, 0.125f, 0.075f), V(0.042f, 0.042f, 0.018f), 12, 6); }
                if (who == Cast.Guardian) { pen.Ink(C(0.98f, 0.76f, 0.30f), 0.14f); pen.Ellipsoid(V(0f, 0.30f, 0.205f), V(0.055f, 0.055f, 0.020f), 14, 8); foreach (float s in new[] { -1f, 1f }) { pen.Ink(k.belt); pen.Tube(new[] { V(s * 0.05f, 0.08f, 0.20f), V(s * 0.09f, -0.10f, 0.26f), V(s * 0.08f, -0.30f, 0.27f) }, t => Mathf.Lerp(0.030f, 0.045f, t), 6, null, true, 0.4f); } }
                if (who == Cast.Monk) { for (int i = 0; i < 22; i++) { float a = i / 22f * Mathf.PI * 2f; pen.Ink(i % 11 == 0 ? k.trim : k.scarf); pen.Ellipsoid(V(Mathf.Sin(a) * 0.155f, 0.31f + Mathf.Cos(a) * 0.115f, 0.10f + 0.075f * Mathf.Abs(Mathf.Cos(a * 0.5f))), Vector3.one * 0.021f, 8, 6); } }
            }));

            // --- limbs
            foreach (int side in new[] { 1, -1 })
            {
                float s = side; string R = side > 0 ? "R" : "L"; bool right = side > 0;
                var arm = Joint("Arm" + R, mo.torso, V(s * sw, shoulderY - 0.055f, 0f)); var fore = Joint("Fore" + R, arm, V(0f, -arm1 * k.arm, 0f));
                var leg = Joint("Leg" + R, hips, V(s * 0.105f * b, 0f, 0f)); var shin = Joint("Shin" + R, leg, V(0f, -thigh, 0f));
                if (right) { mo.armR = arm; mo.foreR = fore; mo.legR = leg; mo.shinR = shin; } else { mo.armL = arm; mo.foreL = fore; mo.legL = leg; mo.shinL = shin; }

                Skin(who, "Arm" + R + "Mesh", arm, () => Clay(0.0135f, c =>
                {
                    bool bare = who == Cast.Boar || who == Cast.Lynx || who == Cast.Wolf; float r = 0.078f * b;
                    if (bare) c.Limb(V(0f, 0.01f, 0f), V(0f, -arm1 * k.arm, 0f), r * 1.05f, r * 0.80f, k.fur, 0.05f, furry); else c.Limb(V(0f, 0.01f, 0f), V(0f, -arm1 * k.arm - 0.02f, 0f), r, r * (robe ? 1.7f : 1.42f), k.cloth, 0.05f, Fabric(k.trim, -arm1 * k.arm - 0.055f * b));
                    if (!bare) c.Carve(V(0f, -arm1 * k.arm - 0.150f * b, 0f), V(r * (robe ? 1.5f : 1.25f), 0.080f * b, r * (robe ? 1.5f : 1.25f)), 0.008f);
                    if (who == Cast.KuroNeko) c.Ball(V(-s * 0.03f, 0.028f, -0.01f), V(0.128f, 0.105f, 0.128f), C(0.25f, 0.42f, 0.58f), 0.01f, V(0f, 0f, s * 16f), Fabric(C(0.60f, 0.76f, 0.86f), -0.045f)); // blue shoulder cape
                    if (k.armor) { float g = who == Cast.Guardian ? 1.28f : 1f; for (int i = 0; i < (who == Cast.Guardian ? 4 : 3); i++) c.Ball(V(s * (0.030f + i * 0.012f) * g, 0.040f - i * 0.058f * g, 0f), V(0.118f * b * g, 0.056f * g, 0.120f * b * g), k.cloth, 0.004f, V(0f, 0f, -s * 16f), Lamellar(k.trim, 18f)); }
                }, pen => { if (k.armor && who != Cast.Guardian) for (int i = 0; i < 3; i++) Spike(pen, V(s * 0.09f * b, 0.055f - i * 0.02f, (i - 1) * 0.075f), V(s * 0.75f, 0.65f, (i - 1) * 0.2f).normalized, 0.105f, 0.026f, C(0.80f, 0.80f, 0.86f)); if (who == Cast.Guardian) for (int i = 0; i < 4; i++) Spike(pen, V(s * 0.15f, 0.03f - i * 0.07f, 0.05f), V(s, 0.35f, 0f).normalized, 0.075f, 0.018f, C(0.98f, 0.76f, 0.30f)); }));

                Skin(who, "Fore" + R + "Mesh", fore, () => Clay(0.0125f, c =>
                {
                    float r = 0.056f * b * Mathf.Lerp(1f, k.arm, 0.5f), l = 0.20f * k.arm; Color hand = who == Cast.Master ? k.fur : Color.Lerp(k.fur, k.belly, 0.45f);
                    c.Limb(V(0f, 0.02f, 0f), V(0f, -l, 0f), r, r * 0.86f, who == Cast.Ferret || who == Cast.Guardian ? k.wrap : k.fur, 0.03f, who == Cast.Ferret || who == Cast.Guardian ? ((p, q) => Mul(q, Mathf.Repeat(p.y * 34f + p.x * 8f, 1f) < 0.25f ? 0.6f : 1.08f)) : furry);
                    if (k.armor || who == Cast.Wolf) c.Limb(V(0f, -0.045f, 0.004f), V(0f, -l * 0.82f, 0.004f), r * 1.26f, r * 1.12f, who == Cast.Wolf ? k.belt : k.cloth, 0.004f, k.armor ? Lamellar(k.trim, 24f) : null);
                    c.Ball(V(0f, -l - 0.040f, 0.008f), V(r * 1.18f, r * 1.12f, r * 1.24f), hand, 0.03f); for (int f = -1; f <= 1; f++) c.Limb(V(f * r * 0.52f, -l - 0.066f, 0.034f), V(f * r * 0.56f, -l - 0.082f, 0.058f), r * 0.36f, r * 0.28f, hand, 0.012f); c.Limb(V(-s * r * 0.9f, -l - 0.030f, 0.02f), V(-s * r * 1.05f, -l - 0.058f, 0.050f), r * 0.34f, r * 0.26f, hand, 0.014f);
                }));

                float th = (robe ? 0.80f : 1f) * b; Skin(who, "Leg" + R + "Mesh", leg, () => Clay(0.0145f, c => c.Limb(V(0f, 0.02f, 0f), V(0f, -thigh * 0.55f, 0f), 0.100f * th, 0.118f * th, k.pants, 0.05f, Fabric(k.pants, -9f)).Limb(V(0f, -thigh * 0.55f, 0f), V(0f, -thigh - 0.015f, 0.004f), 0.118f * th, 0.092f * th, k.pants, 0.05f, Fabric(k.pants, -9f))));
                Skin(who, "Shin" + R + "Mesh", shin, () => Clay(0.0135f, c =>
                {
                    Func<Vector3, Color, Color> bandage = (p, q) => Mul(q, Mathf.Repeat(p.y * 26f + p.x * 5f + p.z * 3f, 1f) < 0.18f ? 0.62f : 1f + N(p * 30f) * 0.08f);
                    c.Limb(V(0f, 0f, 0f), V(0f, -0.085f, 0f), 0.092f * b, 0.074f * b, k.pants, 0.03f, Fabric(k.pants, -9f)).Limb(V(0f, -0.08f, 0f), V(0f, -0.29f, 0f), 0.066f * b, 0.055f * b, k.wrap, 0.02f, bandage);
                    if (k.armor) c.Limb(V(0f, -0.09f, 0.022f), V(0f, -0.25f, 0.018f), 0.064f * b, 0.054f * b, k.cloth, 0.004f, Lamellar(k.trim, 20f)).Ball(V(0f, -0.01f, 0.055f * b), V(0.066f * b, 0.062f, 0.045f), k.cloth, 0.01f, default, Lamellar(k.trim, 16f));
                    Color foot = k.barefoot ? Color.Lerp(k.fur, k.belly, 0.35f) : C(0.94f, 0.92f, 0.88f); c.Ball(V(0f, -0.335f, 0.035f), V(0.068f * b, 0.044f, 0.105f * b), foot, 0.03f); if (k.barefoot) for (int f = -1; f <= 1; f++) c.Ball(V(f * 0.036f * b, -0.345f, 0.120f * b), V(0.026f * b, 0.028f, 0.032f * b), foot, 0.012f); else c.Box(V(0f, -0.372f, 0.035f), V(0.070f, 0.012f, 0.125f), 0.01f, C(0.46f, 0.30f, 0.18f), 0.004f);
                }));
            }

            // --- things that trail behind
            if (who == Cast.KuroNeko || who == Cast.Lynx || who == Cast.Wolf || who == Cast.Guardian || who == Cast.Ferret)
            {
                mo.scarf = Joint("Scarf", mo.torso, V(0f, shoulderY + 0.055f, -0.095f * b));
                Skin(who, "ScarfTail", mo.scarf, () => { var pen = new MeshPen(); for (int n = 0; n < 2; n++) Ribbon(pen, V((n - 0.5f) * 0.09f, 0f, 0f), 0.44f - n * 0.09f, 0.085f, k.scarf, n * 1.7f, 0.10f); return pen; });
                Skin(who, "ScarfWrap", mo.torso, () => { var pen = new MeshPen(); for (int n = 0; n < 3; n++) { var ring = new List<Vector3>(); for (int i = 0; i <= 26; i++) { float a = i / 26f * Mathf.PI * 2f; ring.Add(V(Mathf.Cos(a) * (0.132f + n * 0.010f) * b, shoulderY + 0.052f - n * 0.030f + Mathf.Sin(a * 2f + n) * 0.010f, Mathf.Sin(a) * (0.122f + n * 0.010f) * b + 0.012f)); } int nn = n; pen.Tube(ring, _ => 0.037f, 8, t => Mul(k.scarf, 0.82f + 0.30f * Mathf.Abs(Mathf.Sin(t * 13f + nn * 2f))), false); } return pen; });
            }
            if (who == Cast.KuroNeko || who == Cast.Wolf || who == Cast.Guardian)
            {
                bool boss = who == Cast.Guardian; mo.cape = Joint("Cape", mo.torso, V(0f, shoulderY + 0.02f, -0.115f * b)); Color cc = boss ? C(0.42f, 0.06f, 0.14f) : who == Cast.Wolf ? k.cloth : C(0.22f, 0.38f, 0.54f);
                Skin(who, "CapeMesh", mo.cape, () => { var pen = new MeshPen(); Cape(pen, who == Cast.KuroNeko ? 0.36f : boss ? 0.86f : 0.62f, who == Cast.KuroNeko ? 0.44f : 0.54f * b, cc, who != Cast.KuroNeko); return pen; });
            }
            if (who == Cast.KuroNeko)
            {
                pack = Joint("BackpackSackPivot", mo.torso, V(0f, 0.235f, -0.205f)); mo.pack = pack;
                packRenderer = Skin(who, "PackMesh", pack, () => Clay(0.0145f, s =>
                {
                    Color straw = C(0.80f, 0.62f, 0.36f); s.Box(V(0f, 0f, -0.015f), V(0.150f, 0.165f, 0.085f), 0.055f, straw, 0.02f, default, Weave(150f, 0.24f)).Ball(V(0f, -0.10f, -0.03f), V(0.150f, 0.085f, 0.095f), straw, 0.04f, default, Weave(150f, 0.24f));
                }, pen =>
                {
                    Color rope = C(0.66f, 0.46f, 0.24f); pen.Tube(new[] { V(-0.215f, 0.215f, -0.010f), V(0.215f, 0.215f, -0.010f) }, _ => 0.066f, 16, t => Mul(C(0.84f, 0.68f, 0.42f), 1f + 0.16f * Mathf.Sin(t * 150f)), true);
                    foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 3; i++) { var sp = new List<Vector3>(); for (int j = 0; j <= 18; j++) { float a = j / 18f * Mathf.PI * 2f; sp.Add(V(s * 0.218f, 0.215f + Mathf.Sin(a) * (0.054f - i * 0.017f), -0.010f + Mathf.Cos(a) * (0.054f - i * 0.017f))); } pen.Ink(Mul(rope, 0.8f)); pen.Tube(sp, _ => 0.0055f, 5, null, false); } pen.Ink(rope); pen.Tube(new[] { V(s * 0.10f, 0.165f, 0.055f), V(s * 0.155f, 0.205f, 0.175f), V(s * 0.150f, 0.08f, 0.345f), V(s * 0.150f, -0.10f, 0.270f), V(s * 0.120f, -0.15f, 0.06f) }, _ => 0.020f, 7, t => Mul(rope, Mathf.Repeat(t * 22f, 1f) < 0.5f ? 1.15f : 0.8f)); pen.Tube(new[] { V(s * 0.09f, 0.285f, 0f), V(s * 0.09f, 0.16f, -0.105f), V(s * 0.09f, -0.12f, -0.120f) }, _ => 0.012f, 6); }
                })).GetComponent<Renderer>();
                mo.hat = Joint("Hat", mo.head, V(0f, 0.315f, 0f)); Skin(who, "HatMesh", mo.hat, () => { var pen = new MeshPen(); StrawHat(pen); return pen; });
            }
            if (who == Cast.Monk) Skin(who, "Shell", Joint("ShellPivot", mo.torso, V(0f, 0.20f, -0.17f)), () => Clay(0.016f, s => s.Ball(Vector3.zero, V(0.265f, 0.330f, 0.165f), C(0.40f, 0.34f, 0.20f), 0.02f, default, (p, c) => { float e = Mathf.Abs(Mathf.Sin(p.x * 15f) * Mathf.Sin(p.y * 13f + (Mathf.Abs(p.x) > 0.1f ? 0.8f : 0f))); return e < 0.16f ? Mul(c, 0.45f) : Color.Lerp(c, C(0.62f, 0.58f, 0.30f), e * 0.7f); }).Ball(V(0f, 0f, 0.075f), V(0.285f, 0.345f, 0.050f), C(0.72f, 0.62f, 0.36f), 0.02f)));
            if (who == Cast.Master)
                Skin(who, "Shamisen", Joint("ShamisenPivot", mo.torso, V(0.02f, 0.22f, -0.215f)), () => { var pen = new MeshPen(); pen.M = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, 32f), Vector3.one); pen.Ink(C(0.34f, 0.16f, 0.12f)); pen.Box(V(0f, -0.14f, 0f), V(0.25f, 0.27f, 0.095f), 0.03f); pen.Ink(C(0.95f, 0.90f, 0.80f)); pen.Box(V(0f, -0.14f, -0.052f), V(0.215f, 0.235f, 0.012f), 0.004f); pen.Ink(C(0.20f, 0.10f, 0.09f)); pen.Box(V(0f, 0.32f, -0.01f), V(0.034f, 0.72f, 0.030f), 0.006f); pen.Box(V(0f, 0.72f, 0.01f), V(0.046f, 0.12f, 0.036f), 0.01f); pen.Ink(C(0.93f, 0.86f, 0.62f)); for (int i = -1; i <= 1; i++) { pen.Rod(V(i * 0.009f, -0.24f, -0.064f), V(i * 0.007f, 0.70f, -0.030f), 0.0022f, 0.0022f, 4); pen.Rod(V(-0.07f, 0.68f + i * 0.035f, 0.01f), V(0.07f, 0.68f + i * 0.035f, 0.01f), 0.008f, 0.008f, 6); } return pen; });

            // --- tail
            int links = who == Cast.KuroNeko || who == Cast.MotherCat || who == Cast.Guardian ? 5 : who == Cast.Wolf || who == Cast.Ferret || who == Cast.LanternMaker ? 4 : who == Cast.Lynx ? 2 : 0;
            if (links > 0)
            {
                mo.tail = new Transform[links]; Transform p = hips; bool bushy = who == Cast.Wolf || who == Cast.Ferret || who == Cast.LanternMaker; float len = who == Cast.Lynx ? 0.10f : 0.135f;
                for (int i = 0; i < links; i++)
                {
                    int n = i; var j = Joint("Tail" + i, p, i == 0 ? V(0f, 0.0f, -0.145f * b) : V(0f, 0f, -len)); mo.tail[i] = j; p = j;
                    float T(float q) => bushy ? 0.045f + 0.075f * Mathf.Sin(Mathf.Clamp01(q) * Mathf.PI * 0.86f + 0.25f) : Mathf.Lerp(0.050f, 0.040f, q);
                    Skin(who, "Tail" + i + "Mesh", j, () => Clay(0.0125f, s => { Color c = n == links - 1 && !bushy ? k.stripe : n == links - 1 && bushy ? k.belly : k.fur; s.Limb(V(0f, 0f, 0.01f), V(0f, 0f, -len), T(n / (float)links), T((n + 1f) / links), c, 0.02f, (q, col) => k.stripes > 0f && Mathf.Repeat((q.z - n * len) * 13f, 1f) < 0.38f ? Color.Lerp(col, k.stripe, k.stripes) : col); }));
                }
                Quaternion q0 = Quaternion.Euler(-32f, 0f, 0f); hips.Find("Tail0").localRotation = q0;
            }

            Arm(who, k, mo);
            mo.heaviness = who == Cast.Guardian ? 1.8f : who == Cast.Boar ? 1.5f : 1f; mo.strideLength = 1.55f * k.scale; mo.archer = who == Cast.Wolf; mo.guardArm = who == Cast.KuroNeko ? 14f : k.armor ? 34f : 0f;
            return mo;
        }

        private static void Arm(Cast who, Look k, CharacterMotion mo)
        {
            float l = 0.20f * k.arm + 0.045f;
            Transform Grip(Transform fore, Vector3 euler) { var g = Joint("Grip", fore, V(0f, -l, 0.03f)); g.localRotation = Quaternion.Euler(euler); return g; }
            Color gold = C(0.90f, 0.70f, 0.30f), grip = C(0.24f, 0.12f, 0.12f), iron = C(0.66f, 0.68f, 0.76f);
            switch (who)
            {
                case Cast.Master: mo.weapon = Grip(mo.foreR, V(-6f, 0f, 0f)); Skin(who, "HiddenBlade", mo.weapon, () => { var p = new MeshPen(); Blade(p, 0.88f, 0.03f, gold, C(0.20f, 0.10f, 0.09f)); return p; }); mo.weapon.gameObject.SetActive(false); break; // sleeps in the neck of his shamisen
                case Cast.KuroNeko: mo.weapon = Grip(mo.foreR, V(-6f, 0f, 0f)); Skin(who, "Katana", mo.weapon, () => { var p = new MeshPen(); Blade(p, 0.86f, 0.10f, gold, grip); return p; }); break;
                case Cast.Lynx: mo.weapon = Grip(mo.foreR, V(-6f, 0f, 0f)); Skin(who, "Katana", mo.weapon, () => { var p = new MeshPen(); Blade(p, 0.92f, 0.13f, gold, grip); return p; }); break;
                case Cast.Guardian: mo.weapon = Grip(mo.foreR, V(-6f, 0f, 0f)); mo.weapon.localScale = Vector3.one * 1.12f; Skin(who, "Odachi", mo.weapon, () => { var p = new MeshPen(); Blade(p, 1.12f, 0.15f, gold, C(0.40f, 0.08f, 0.14f)); return p; }); break;
                case Cast.Boar: mo.weapon = Grip(mo.foreR, V(-6f, 0f, 0f)); Skin(who, "Axe", mo.weapon, () =>
                {
                    var p = new MeshPen(); p.Ink(C(0.38f, 0.23f, 0.14f)); p.Tube(new[] { V(0f, 0f, -0.42f), V(0f, 0f, 0.62f) }, _ => 0.026f, 9); p.Ink(iron);
                    int start = p.V.Count; const int n = 14; for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(-62f, 62f, i / (float)n) * Mathf.Deg2Rad; Vector3 o = V(0f, -Mathf.Cos(a) * 0.31f, 0.50f + Mathf.Sin(a) * 0.30f), m = V(0f, -0.03f, 0.50f + Mathf.Sin(a) * 0.075f); foreach (float s in new[] { -1f, 1f }) { p.Vert(m + V(s * 0.022f, 0f, 0f), V(s, 0f, 0f), Mul(iron, 0.62f)); p.Vert(Vector3.Lerp(m, o, 0.8f) + V(s * 0.013f, 0f, 0f), V(s, 0f, 0f), iron); p.Vert(o, V(s * 0.7f, 0f, 0f), C(0.96f, 0.98f, 1f, 0.12f)); } }
                    for (int i = 0; i < n; i++) for (int s = 0; s < 2; s++) for (int q = 0; q < 2; q++) { int a = start + i * 6 + s * 3 + q; p.Quad(a, a + 1, a + 7, a + 6); }
                    Spike(p, V(0f, 0.02f, 0.50f), Vector3.up, 0.19f, 0.040f, iron); Spike(p, V(0f, 0f, 0.62f), Vector3.forward, 0.16f, 0.032f, iron); return p;
                }); break;
                case Cast.Ferret: foreach (var f in new[] { mo.foreR, mo.foreL }) { var g = Grip(f, V(-6f, 0f, 0f)); if (f == mo.foreR) mo.weapon = g; Skin(who, "Kunai", g, () => { var p = new MeshPen(); Blade(p, 0.34f, -0.05f, iron, grip); return p; }); } break;
                case Cast.Wolf: mo.weapon = Grip(mo.foreL, V(0f, 0f, 0f)); Skin(who, "Bow", mo.weapon, () =>
                {
                    var p = new MeshPen(); var b = new List<Vector3>(); for (int i = 0; i <= 18; i++) { float t = i / 9f - 1f; b.Add(V(0f, -0.02f + (1f - t * t) * 0.17f - Mathf.Pow(Mathf.Abs(t), 6f) * 0.09f - 0.15f, t * 0.62f)); }
                    p.Tube(b, t => 0.022f - 0.013f * Mathf.Abs(t - 0.5f) * 2f, 7, t => Mathf.Abs(t - 0.5f) < 0.06f ? C(0.70f, 0.54f, 0.34f) : C(0.42f, 0.23f, 0.12f)); p.Ink(C(0.95f, 0.92f, 0.84f)); p.Tube(new[] { b[0], V(0f, b[0].y - 0.02f, 0f), b[18] }, _ => 0.0035f, 4); return p;
                }); break;
                case Cast.LanternMaker: { var g = Grip(mo.foreR, V(0f, 0f, 0f)); Skin(who, "HandLantern", g, () => { var p = new MeshPen(); p.Ink(C(0.40f, 0.26f, 0.16f)); p.Tube(new[] { V(0f, 0.05f, -0.10f), V(0f, 0.0f, 0.10f), V(0f, -0.06f, 0.30f) }, _ => 0.014f, 7); ValleyMeshes.Lantern(p, V(0f, -0.06f, 0.30f), 0.13f, C(1f, 0.52f, 0.26f)); return p; }); break; }
                case Cast.Drummer: foreach (var f in new[] { mo.foreR, mo.foreL }) Skin(who, "DrumStick", Grip(f, V(-6f, 0f, 0f)), () => { var p = new MeshPen(); p.Ink(C(0.84f, 0.66f, 0.42f)); p.Rod(V(0f, 0f, -0.05f), V(0f, 0f, 0.30f), 0.016f, 0.013f, 8); p.Ink(C(0.96f, 0.92f, 0.84f)); p.Ellipsoid(V(0f, 0f, 0.31f), V(0.034f, 0.034f, 0.040f), 10, 8); return p; }); break;
                case Cast.Monk: Skin(who, "Cane", Grip(mo.foreR, V(74f, 0f, 0f)), () => { var p = new MeshPen(); p.Tube(new[] { V(0f, 0f, -0.42f), V(0.012f, 0.01f, 0f), V(0f, 0f, 0.44f) }, _ => 0.019f, 8, t => Mul(C(0.52f, 0.36f, 0.22f), 1f + 0.2f * Mathf.Sin(t * 40f))); p.Ink(C(0.98f, 0.80f, 0.40f), 0.3f); p.Ellipsoid(V(0f, 0f, -0.44f), Vector3.one * 0.040f, 10, 8); return p; }); break;
            }
        }

        private static void Bird(Cast who, Look k, CharacterMotion mo, Transform hips)
        {
            Func<Vector3, Color, Color> feather = (p, c) => { float w = Mathf.Sin(p.z * 70f + Mathf.Sin(p.x * 50f + p.y * 30f) * 1.6f); return Mul(Color.Lerp(c, k.stripe, Mathf.Clamp01((-p.z - 0.10f) * 5f) * 0.85f), 1f + w * 0.10f); };
            Skin(who, "TorsoMesh", mo.torso, () => Clay(0.0165f, s => s.Ball(V(0f, 0.08f, 0f), V(0.175f, 0.185f, 0.235f), k.fur, 0.06f, V(-24f, 0f, 0f), feather).Limb(V(0f, 0.18f, 0.08f), V(0f, 0.29f, 0.15f), 0.125f, 0.080f, k.belly, 0.07f).Limb(V(0f, 0.0f, -0.16f), V(0f, -0.10f, -0.46f), 0.105f, 0.022f, k.stripe, 0.08f, feather), pen =>
            {
                // mail bag, strap and scarf
                pen.Ink(k.belt); pen.Box(V(0.205f, -0.02f, -0.02f), V(0.085f, 0.20f, 0.25f), 0.03f); pen.Ink(Mul(k.belt, 1.35f)); pen.Box(V(0.252f, 0.035f, -0.02f), V(0.014f, 0.115f, 0.255f), 0.006f); pen.Ink(k.trim, 0.1f); pen.Ellipsoid(V(0.264f, -0.005f, -0.02f), V(0.010f, 0.022f, 0.022f), 10, 6);
                pen.Ink(Mul(k.belt, 0.8f)); pen.Tube(new[] { V(0.20f, 0.06f, -0.06f), V(0.10f, 0.25f, -0.06f), V(-0.10f, 0.25f, 0.06f), V(-0.17f, 0.08f, 0.08f), V(-0.06f, -0.09f, 0.10f), V(0.17f, -0.05f, 0.05f) }, _ => 0.017f, 6);
                pen.Ink(C(1f, 0.96f, 0.86f)); pen.Box(V(0.215f, 0.105f, 0.03f), V(0.045f, 0.09f, 0.12f), 0.004f); pen.Box(V(0.200f, 0.110f, -0.07f), V(0.035f, 0.10f, 0.11f), 0.004f);
                for (int n = 0; n < 2; n++) { var ring = new List<Vector3>(); for (int i = 0; i <= 22; i++) { float a = i / 22f * Mathf.PI * 2f; ring.Add(V(Mathf.Cos(a) * 0.105f, 0.275f - n * 0.030f + Mathf.Sin(a) * 0.025f, 0.135f + Mathf.Sin(a) * 0.100f)); } pen.Tube(ring, _ => 0.031f, 7, t => Mul(k.scarf, 0.85f + 0.25f * Mathf.Abs(Mathf.Sin(t * 11f))), false); }
            }));
            mo.scarf = Joint("Scarf", mo.torso, V(0f, 0.27f, 0.05f)); Skin(who, "ScarfTail", mo.scarf, () => { var pen = new MeshPen(); Ribbon(pen, Vector3.zero, 0.38f, 0.08f, k.scarf, 0.4f, 0.09f); return pen; });
            foreach (int side in new[] { 1, -1 })
            {
                float s = side; string R = side > 0 ? "R" : "L"; var arm = Joint("Arm" + R, mo.torso, V(s * 0.155f, 0.17f, 0.02f)); var fore = Joint("Fore" + R, arm, V(0f, -0.20f, -0.02f)); var leg = Joint("Leg" + R, hips, V(s * 0.085f, -0.05f, 0f)); var shin = Joint("Shin" + R, leg, V(0f, -0.36f, 0f));
                if (side > 0) { mo.armR = arm; mo.foreR = fore; mo.legR = leg; mo.shinR = shin; } else { mo.armL = arm; mo.foreL = fore; mo.legL = leg; mo.shinL = shin; }
                Skin(who, "Arm" + R + "Mesh", arm, () => Clay(0.0145f, c => c.Limb(V(0f, 0.01f, 0f), V(0f, -0.20f, -0.02f), 0.070f, 0.085f, k.cloth, 0.05f, feather)));
                Skin(who, "Fore" + R + "Mesh", fore, () => { var pen = new MeshPen(); for (int i = 0; i < 7; i++) { float t = i / 6f; pen.Ink(Color.Lerp(k.cloth, k.stripe, t)); pen.Tube(new[] { V(s * 0.012f * (i - 3), 0.02f, 0.05f - i * 0.018f), V(s * 0.015f * (i - 3), -0.15f, 0.03f - i * 0.036f), V(s * 0.010f * (i - 3), -0.30f + i * 0.012f, -0.02f - i * 0.058f) }, q => Mathf.Lerp(0.040f, 0.010f, q), 7, null, true, 0.75f); } return pen; });
                Skin(who, "Leg" + R + "Mesh", leg, () => Clay(0.012f, c => c.Limb(V(0f, 0.03f, 0f), V(0f, -0.12f, 0f), 0.075f, 0.030f, k.belly, 0.04f).Limb(V(0f, -0.12f, 0f), V(0f, -0.36f, 0f), 0.022f, 0.019f, k.pants, 0.02f)));
                Skin(who, "Shin" + R + "Mesh", shin, () => { var pen = new MeshPen(); pen.Ink(k.pants); pen.Ellipsoid(Vector3.zero, Vector3.one * 0.026f, 9, 7); pen.Rod(V(0f, 0f, 0f), V(0f, -0.42f, 0f), 0.018f, 0.015f, 8); foreach (float a in new[] { -28f, 0f, 28f, 180f }) pen.Tube(new[] { V(0f, -0.42f, 0f), V(Mathf.Sin(a * Mathf.Deg2Rad) * 0.07f, -0.436f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.07f), V(Mathf.Sin(a * Mathf.Deg2Rad) * 0.14f, -0.443f, Mathf.Cos(a * Mathf.Deg2Rad) * 0.14f) }, t => Mathf.Lerp(0.015f, 0.006f, t), 6); return pen; });
            }
            mo.strideLength = 2.0f; mo.turnToCamera = 38f;
        }

        private static void Ribbon(MeshPen pen, Vector3 at, float len, float w, Color c, float phase, float wave)
        {
            const int n = 12; foreach (int f in new[] { 0, 1 })
            {
                int start = pen.V.Count; for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n; Vector3 m = at + V(Mathf.Sin(t * 4f + phase) * wave * 0.4f * t, -len * t, -0.02f - Mathf.Sin(t * 5.2f + phase) * wave * t * 0.5f - t * 0.05f); float ww = w * (0.75f + 0.45f * t);
                    Color cc = Mul(c, 0.80f + 0.35f * Mathf.Abs(Mathf.Sin(t * 5.2f + phase))); if (t > 0.88f) cc = Mul(cc, 0.7f); Vector3 nor = V(0f, 0.2f, f == 0 ? -1f : 1f);
                    pen.Vert(m + V(-ww * 0.5f, 0f, f * 0.012f), nor, cc, Vector2.zero); pen.Vert(m + V(ww * 0.5f, 0f, f * 0.012f), nor, cc, Vector2.zero);
                }
                for (int i = 0; i < n; i++) { int a = start + i * 2; pen.Quad(a, a + 1, a + 3, a + 2); }
            }
        }

        private static void Cape(MeshPen pen, float len, float w, Color c, bool torn)
        {
            const int n = 12, m = 12; foreach (int f in new[] { 0, 1 })
            {
                int start = pen.V.Count; for (int i = 0; i <= n; i++) for (int j = 0; j <= m; j++)
                {
                    float t = i / (float)n, u = j / (float)m * 2f - 1f, edge = torn ? 0.86f + 0.14f * Mathf.Sin(j * 2.9f) : 1f; float fold = Mathf.Cos(u * 9f) * 0.022f * t, z = -0.02f - t * 0.10f + u * u * 0.085f * (1f - t * 0.4f) + fold;
                    Color cc = Mul(c, 0.86f + 0.30f * Mathf.Cos(u * 9f) * t - 0.10f * t); if (t > 0.9f && !torn) cc = C(0.62f, 0.78f, 0.88f); pen.Vert(V(u * w * 0.5f * (0.72f + 0.42f * t), -len * t * edge, z + f * 0.012f), V(u * 0.5f, 0.1f, f == 0 ? -1f : 1f), cc, Vector2.zero);
                }
                for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) { int a = start + i * (m + 1) + j; pen.Quad(a, a + 1, a + m + 2, a + m + 1); }
            }
        }

        private static void StrawHat(MeshPen pen)
        {
            const int seg = 60, rows = 12; Color straw = C(0.90f, 0.74f, 0.44f);
            foreach (int f in new[] { 0, 1 })
            {
                int start = pen.V.Count; for (int i = 0; i <= rows; i++) for (int s = 0; s <= seg; s++)
                {
                    float t = i / (float)rows, a = s / (float)seg * Mathf.PI * 2f, r = 0.012f + 0.50f * t, y = 0.225f * Mathf.Pow(1f - t, 1.25f) - 0.035f * t + Mathf.Sin(a * 3f + 0.6f) * 0.008f * t; int band = s % 5; bool ring = i == 3 || i == 7;
                    Color c = Mul(straw, (band == 0 ? 0.62f : 0.92f + 0.12f * Mathf.Sin(s * 2.1f)) * (0.86f + 0.10f * Mathf.Sin(t * 74f)) * (ring ? 0.66f : 1f)); if (i == rows) c = Mul(straw, 0.55f); if (f == 1) c = Mul(c, 0.42f);
                    pen.Vert(V(Mathf.Cos(a) * r, y - f * 0.014f, Mathf.Sin(a) * r), f == 0 ? V(Mathf.Cos(a) * 0.42f, 0.9f, Mathf.Sin(a) * 0.42f) : V(-Mathf.Cos(a) * 0.3f, -0.95f, -Mathf.Sin(a) * 0.3f), c, Vector2.zero);
                }
                for (int i = 0; i < rows; i++) for (int s = 0; s < seg; s++) { int q = start + i * (seg + 1) + s; pen.Quad(q, q + 1, q + seg + 2, q + seg + 1); }
            }
            var rim = new List<Vector3>(); for (int s = 0; s <= seg; s++) { float a = s / (float)seg * Mathf.PI * 2f; rim.Add(V(Mathf.Cos(a) * 0.512f, -0.041f + Mathf.Sin(a * 3f + 0.6f) * 0.008f, Mathf.Sin(a) * 0.512f)); } pen.Ink(Mul(straw, 0.70f)); pen.Tube(rim, _ => 0.013f, 6, null, false);
            pen.Ink(Mul(straw, 0.8f)); pen.Ellipsoid(V(0f, 0.225f, 0f), V(0.030f, 0.020f, 0.030f), 10, 7);
        }
    }
}
