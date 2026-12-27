using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>All generated 3D models of the valley. Every model is built once and shared by its copies.</summary>
    public static partial class ValleyMeshes
    {
        private const string LibraryPath = "Assets/Meshes/ValleyMeshes.asset";
        private static MeshLibrary _library;
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static void Begin()
        {
            Cache.Clear();
            AssetDatabase.DeleteAsset(LibraryPath);
            _library = ScriptableObject.CreateInstance<MeshLibrary>();
            AssetDatabase.CreateAsset(_library, LibraryPath);
        }

        /// <summary>For previews: meshes live only in memory.</summary>
        public static void BeginScratch() { Cache.Clear(); _library = null; }

        public static void End()
        {
            EditorUtility.SetDirty(_library);
            AssetDatabase.SaveAssets();
        }

        public static Mesh Get(string name, Func<MeshPen> draw)
        {
            if (Cache.TryGetValue(name, out var m)) return m;
            return Keep(draw().Build(name));
        }

        public static Mesh Keep(Mesh m)
        {
            Cache[m.name] = m;
            if (_library != null) AssetDatabase.AddObjectToAsset(m, _library);
            return m;
        }

        private static Color Rgb(float r, float g, float b) => MeshPen.Rgb(r, g, b);
        private static float R(System.Random g, float a, float b) => a + (float)g.NextDouble() * (b - a);

        // ---------------------------------------------------------------- terrain
        public static float Height(Vector2[] p, float x)
        {
            if (x <= p[0].x) return p[0].y;
            for (int i = 0; i < p.Length - 1; i++)
                if (x <= p[i + 1].x)
                {
                    float t = Mathf.InverseLerp(p[i].x, p[i + 1].x, x);
                    return Mathf.Lerp(p[i].y, p[i + 1].y, t * t * (3f - 2f * t));
                }
            return p[p.Length - 1].y;
        }

        /// <summary>Cliff with a flat walking line at z = 0, a rounded mossy lip and a rough rock face. Floating ones taper to a point.</summary>
        public static Mesh Cliff(string name, Vector2[] prof, bool floating, float depth, float back, Color rock, Color deep)
        {
            rock.a = 0f; deep.a = 0f; // alpha is glow
            float x0 = prof[0].x, x1 = prof[prof.Length - 1].x, w = x1 - x0, front = -2.7f;
            float corner = Mathf.Min(1.6f, w * 0.3f);
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();

            // Top surface
            int cols = Mathf.Max(6, Mathf.CeilToInt(w / 0.7f));
            float[] zs = { 0f, 0.08f, 0.2f, 0.34f, 0.5f, 0.66f, 0.82f, 1f };
            float TopY(float x, float z)
            {
                float bump = MeshPen.Noise(new Vector3(x * 0.33f, z * 0.5f, 1.7f));
                float off = Mathf.Clamp01((Mathf.Abs(z) - 0.9f) / 1.5f);
                float rise = floating ? 0f : Mathf.Max(0f, z - 2.2f) * 0.13f;
                return Height(prof, x) + off * bump * 0.22f + rise;
            }
            for (int i = 0; i <= cols; i++)
            for (int k = 0; k < zs.Length; k++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)cols), z = Mathf.Lerp(front, back, zs[k]);
                float edge = Mathf.Max(0f, corner - Mathf.Min(x - x0, x1 - x));
                float cut = corner - Mathf.Sqrt(Mathf.Max(0f, corner * corner - edge * edge));
                z = Mathf.Max(z, front + cut);
                v.Add(new Vector3(x, TopY(x, z), z));
                c.Add(rock); uv.Add(new Vector2(Mathf.Abs(z) < 0.8f ? 0.78f : 1f, 0f));
            }
            for (int i = 0; i < cols; i++)
            for (int k = 0; k < zs.Length - 1; k++)
            {
                int a = i * zs.Length + k, b = a + zs.Length;
                t.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }

            // Skirt: walk around the outline from back-left over the front to back-right.
            var rim = new List<(Vector2 p, Vector2 n)>();
            for (float z = back; z > front + corner; z -= 1.1f) rim.Add((new Vector2(x0, z), Vector2.left));
            for (int k = 0; k <= 5; k++)
            {
                float a = Mathf.PI + k / 5f * Mathf.PI * 0.5f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                rim.Add((new Vector2(x0 + corner, front + corner) + d * corner, d));
            }
            int along = Mathf.CeilToInt((w - corner * 2f) / 0.7f);
            for (int k = 1; k < along; k++) rim.Add((new Vector2(Mathf.Lerp(x0 + corner, x1 - corner, k / (float)along), front), Vector2.down));
            for (int k = 0; k <= 5; k++)
            {
                float a = Mathf.PI * 1.5f + k / 5f * Mathf.PI * 0.5f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                rim.Add((new Vector2(x1 - corner, front + corner) + d * corner, d));
            }
            for (float z = front + corner + 1f; z < back; z += 1.1f) rim.Add((new Vector2(x1, z), Vector2.right));
            rim.Add((new Vector2(x1, back), Vector2.right));

            float[] ds = { 0f, 0.10f, 0.28f, 0.6f, 1.1f, 1.8f, 2.7f, 3.9f, 5.4f, 7.4f, 10f, 13.5f, 18f, 24f };
            var rows = new List<float>();
            foreach (var d in ds) if (d < depth) rows.Add(d);
            rows.Add(depth);
            int s0 = v.Count;
            Vector2 mid = new Vector2((x0 + x1) * 0.5f, 0.8f);
            foreach (var (p, n) in rim)
            foreach (var d in rows)
            {
                float y = TopY(Mathf.Clamp(p.x, x0, x1), p.y) - d;
                float lip = d < 0.7f ? Mathf.Sin(Mathf.Clamp01(d / 0.6f) * Mathf.PI) * 0.16f : 0f;
                float rough = Mathf.Clamp01((d - 0.4f) / 1.6f);
                float n1 = MeshPen.Noise(new Vector3(p.x * 0.42f, y * 0.35f, p.y * 0.42f));
                float n2 = MeshPen.Noise(new Vector3(p.x * 1.1f + 9f, y * 0.8f, p.y * 1.1f));
                float push = lip + rough * (n1 * 1.15f + n2 * 0.55f + Mathf.Sin(y * 2.3f + n1 * 4f) * 0.16f - 0.25f);
                Vector2 q = p;
                if (floating)
                {
                    float k = Mathf.Clamp01(d / depth);
                    q = Vector2.Lerp(p, mid, Mathf.Pow(k, 1.35f) * 0.93f);
                    push *= 1f - k * 0.5f;
                }
                else push += Mathf.Min(d, 10f) * 0.05f;
                q += n * push;
                v.Add(new Vector3(q.x, y, q.y));
                c.Add(MeshPen.Mix(rock, deep, Mathf.Pow(Mathf.Clamp01(d / (floating ? depth * 0.8f : 6.5f)), 0.75f)));
                uv.Add(new Vector2(Mathf.Clamp01(1.05f - d * 0.62f), d));
            }
            int rc = rows.Count;
            for (int i = 0; i < rim.Count - 1; i++)
            for (int k = 0; k < rc - 1; k++)
            {
                int a = s0 + i * rc + k, b = a + rc;
                t.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
            }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            var nn = m.normals;
            for (int i = 0; i < rim.Count; i++) nn[s0 + i * rc] = (Vector3.up * 1.4f + new Vector3(rim[i].n.x, 0f, rim[i].n.y)).normalized;
            m.normals = nn;
            m.RecalculateBounds();
            return Keep(m);
        }

        /// <summary>Plain solid used only for collisions.</summary>
        public static Mesh CliffCollider(string name, Vector2[] prof, float depth)
        {
            float x0 = prof[0].x, x1 = prof[prof.Length - 1].x;
            int cols = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 0.8f));
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= cols; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)cols), y = Height(prof, x);
                v.Add(new Vector3(x, y, -2f)); v.Add(new Vector3(x, y, 2f));
                v.Add(new Vector3(x, y - depth, -2f)); v.Add(new Vector3(x, y - depth, 2f));
            }
            for (int i = 0; i < cols; i++)
            {
                int a = i * 4, b = a + 4;
                t.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b, a + 2, b + 3, a + 3, a + 2, b + 2, b + 3 });
                t.AddRange(new[] { a, b, b + 2, a, b + 2, a + 2, a + 1, b + 3, b + 1, a + 1, a + 3, b + 3 });
            }
            int e = cols * 4;
            t.AddRange(new[] { 0, 2, 3, 0, 3, 1, e, e + 3, e + 2, e, e + 1, e + 3 });
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return Keep(m);
        }

        public static Mesh Grass(string name, Vector2[] prof, float back, Color low, Color high, int seed, float density = 1f)
        {
            var g = new System.Random(seed); var pen = new MeshPen();
            float x0 = prof[0].x + 0.25f, x1 = prof[prof.Length - 1].x - 0.25f;
            (float z, float hMin, float hMax, float step)[] rows =
            {
                (-2.62f, 0.34f, 0.62f, 0.42f), (-1.7f, 0.20f, 0.36f, 1.5f), (1.5f, 0.35f, 0.65f, 0.75f),
                (2.5f, 0.45f, 0.85f, 0.65f), (3.7f, 0.55f, 1.0f, 0.75f), (5.0f, 0.7f, 1.25f, 0.8f), (6.3f, 0.8f, 1.5f, 0.8f)
            };
            foreach (var r in rows)
            {
                if (r.z > back - 0.2f) continue;
                for (float x = x0; x < x1; x += r.step / density * R(g, 0.7f, 1.3f))
                {
                    float patch = MeshPen.Noise(new Vector3(x * 0.35f, r.z * 0.6f, seed * 0.13f));
                    if (r.z > -2f && patch < -0.28f) continue;
                    float h = R(g, r.hMin, r.hMax) * (1f + patch * 0.5f), w = h * R(g, 1.3f, 1.9f), z = r.z + R(g, -0.35f, 0.35f) * (r.z < -2f ? 0.25f : 1f);
                    float y = Height(prof, x) + (r.z > 2.2f ? (z - 2.2f) * 0.13f : 0f) - 0.10f - (r.z < -2f ? 0.06f : 0f);
                    float tone = R(g, 0.8f, 1.15f) + patch * 0.15f;
                    pen.Card(new Vector3(x, y + h * 0.5f, z), w, h, Quaternion.Euler(0f, R(g, -38f, 38f), R(g, -7f, 7f)), new Vector3(0f, 1f, -0.25f), low * tone, high * tone, 0f, 0.55f, g.Next(2) == 0);
                }
            }
            return pen.V.Count == 0 ? null : Keep(pen.Build(name));
        }

        // ---------------------------------------------------------------- plants and rocks
        /// <summary>Crooked trunk with leaf clouds at the branch tips. Returns wood and leaves as two meshes.</summary>
        public static (Mesh wood, Mesh leaves) Tree(int seed, float height, float spread, float lean, Color bark, Color shade, Color sun)
        {
            string id = $"Tree_{seed}";
            if (Cache.ContainsKey(id + "_wood")) return (Cache[id + "_wood"], Cache[id + "_leaves"]);
            var g = new System.Random(seed * 7919 + 3); var wood = new MeshPen(); var leaf = new MeshPen();
            Color BarkTone(float t) => MeshPen.Mix(bark * 0.7f, bark * 1.25f, t);

            var trunk = new List<Vector3>();
            float wob = R(g, 0f, 9f);
            const int rows = 12;
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                trunk.Add(new Vector3(lean * t * t * height * 0.35f + Mathf.Sin(t * 5.2f + wob) * 0.055f * height * t, t * height * 0.72f - 0.5f, Mathf.Cos(t * 4.1f + wob) * 0.03f * height * t));
            }
            float baseR = height * 0.052f;
            wood.Tube(trunk, t => baseR * (Mathf.Lerp(1f, 0.38f, t) + Mathf.Pow(1f - t, 7f) * 1.1f), 9, BarkTone, false);
            for (int k = 0; k < 5; k++) // roots
            {
                float a = k / 5f * Mathf.PI * 2f + R(g, 0f, 0.8f); var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                wood.Tube(new[] { new Vector3(0f, 0.35f, 0f), d * baseR * 1.9f + Vector3.up * 0.10f, d * baseR * 3.8f - Vector3.up * 0.35f }, t => baseR * Mathf.Lerp(0.55f, 0.12f, t), 6, _ => bark * 0.75f, false);
            }

            Vector3 crown = trunk[rows] + Vector3.up * height * 0.12f;
            var clouds = new List<(Vector3 p, float r)> { (crown, height * 0.20f) };
            int branches = 5;
            for (int b = 0; b < branches; b++)
            {
                float t = Mathf.Lerp(0.56f, 0.98f, b / (float)(branches - 1));
                Vector3 from = trunk[Mathf.RoundToInt(t * rows)];
                float side = b % 2 == 0 ? 1f : -1f;
                float len = spread * Mathf.Lerp(1.05f, 0.62f, t) * R(g, 0.8f, 1.15f);
                Vector3 to = from + new Vector3(side * len, len * R(g, 0.22f, 0.55f), R(g, -0.42f, 0.42f) * len);
                Vector3 m = Vector3.Lerp(from, to, 0.5f) + new Vector3(0f, -len * 0.07f, 0f) + new Vector3(R(g, -.2f, .2f), R(g, -.2f, .2f), 0f);
                var path = new List<Vector3>();
                for (int i = 0; i <= 6; i++) { float q = i / 6f; path.Add(Vector3.Lerp(Vector3.Lerp(from, m, q), Vector3.Lerp(m, to, q), q)); }
                float br = baseR * Mathf.Lerp(0.55f, 0.32f, t);
                wood.Tube(path, q => Mathf.Lerp(br, br * 0.22f, q), 6, BarkTone, false);
                clouds.Add((to + Vector3.up * 0.25f, height * R(g, 0.145f, 0.20f)));
                clouds.Add((Vector3.Lerp(m, to, 0.35f) + Vector3.up * height * 0.055f, height * R(g, 0.11f, 0.15f)));
                // twig that carries a small drooping cloud
                Vector3 tw = to + new Vector3(side * len * 0.30f, -len * R(g, 0.06f, 0.26f), R(g, -.3f, .3f));
                wood.Rod(to, tw, br * 0.25f, br * 0.10f, 5);
                clouds.Add((tw, height * R(g, 0.08f, 0.115f)));
            }
            Vector3 heart = Vector3.zero; foreach (var q in clouds) heart += q.p; heart = heart / clouds.Count - Vector3.up * height * 0.16f;
            float top = 0f, bottom = 999f; foreach (var q in clouds) { top = Mathf.Max(top, q.p.y + q.r); bottom = Mathf.Min(bottom, q.p.y - q.r); }
            foreach (var (p, r) in clouds)
            {
                int cards = Mathf.RoundToInt(13 + r * 13f);
                for (int i = 0; i < cards; i++)
                {
                    Vector3 d = new Vector3(R(g, -1f, 1f), R(g, -1f, 1f), R(g, -1f, 1f)).normalized;
                    Vector3 pos = p + Vector3.Scale(d, new Vector3(r, r * 0.66f, r)) * Mathf.Sqrt(R(g, 0.25f, 1f));
                    float size = r * R(g, 0.95f, 1.35f);
                    float up = Mathf.InverseLerp(bottom, top, pos.y) * 0.6f + (d.y * 0.5f + 0.5f) * 0.4f;
                    Color col = MeshPen.Mix(shade, sun, up + R(g, -0.14f, 0.14f));
                    Vector3 n = ((pos - heart).normalized + d * 0.55f + Vector3.back * 0.15f).normalized;
                    leaf.Card(pos, size, size, Quaternion.Euler(R(g, -24f, 24f), R(g, -52f, 52f), R(g, 0f, 360f)), n, col * 0.93f, col, 0.9f, 1f, g.Next(2) == 0);
                }
            }
            return (Keep(wood.Build(id + "_wood")), Keep(leaf.Build(id + "_leaves")));
        }

        public static Mesh Bush(int seed, Color shade, Color sun) => Get($"Bush_{seed}_{ColorUtility.ToHtmlStringRGB(sun)}", () =>
        {
            var g = new System.Random(seed); var pen = new MeshPen();
            for (int b = 0; b < 4; b++)
            {
                Vector3 p = new Vector3(R(g, -0.9f, 0.9f), 0.35f + R(g, 0f, 0.35f), R(g, -0.35f, 0.35f)); float r = R(g, 0.55f, 0.85f);
                for (int i = 0; i < 18; i++)
                {
                    Vector3 d = new Vector3(R(g, -1f, 1f), R(g, -0.35f, 1f), R(g, -1f, 1f)).normalized;
                    Vector3 q = p + d * r * Mathf.Sqrt(R(g, 0.3f, 1f)) * 0.9f;
                    Color c = MeshPen.Mix(shade, sun, d.y * 0.55f + 0.4f + R(g, -.12f, .12f));
                    pen.Card(q, r * 1.05f, r * 1.05f, Quaternion.Euler(R(g, -20f, 20f), R(g, -45f, 45f), R(g, 0f, 360f)), (d + Vector3.up * 0.4f).normalized, c * 0.9f, c, 0.35f, 0.5f);
                }
            }
            return pen;
        });

        public static (Mesh wood, Mesh leaves) Bamboo(int seed, float height)
        {
            string id = $"Bamboo_{seed}";
            if (Cache.ContainsKey(id + "_wood")) return (Cache[id + "_wood"], Cache[id + "_leaves"]);
            var g = new System.Random(seed * 101 + 5); var wood = new MeshPen(); var leaf = new MeshPen();
            int stalks = 7;
            for (int s = 0; s < stalks; s++)
            {
                float h = height * R(g, 0.72f, 1.1f), r = R(g, 0.10f, 0.17f), lean = R(g, -1f, 1f) * height * 0.10f;
                Vector3 root = new Vector3((s - (stalks - 1) * 0.5f) * 0.78f + R(g, -.3f, .3f), -0.5f, R(g, -1.2f, 1.2f));
                Color c0 = Color.Lerp(Rgb(0.30f, 0.42f, 0.20f), Rgb(0.52f, 0.62f, 0.28f), R(g, 0f, 1f));
                const int nodes = 13;
                var path = new List<Vector3>(); var rad = new List<float>(); var col = new List<Color>();
                Vector3 P(float t) => root + new Vector3(lean * t * t, h * t, lean * 0.2f * t * t);
                for (int k = 0; k < nodes; k++)
                {
                    float a = k / (float)nodes, b = (k + 1f) / nodes;
                    float taper = Mathf.Lerp(1f, 0.35f, a);
                    path.Add(P(a)); rad.Add(r * taper * 1.22f); col.Add(c0 * 1.45f);
                    path.Add(P(Mathf.Lerp(a, b, 0.07f))); rad.Add(r * taper * 0.95f); col.Add(c0 * 0.72f);
                    path.Add(P(Mathf.Lerp(a, b, 0.93f))); rad.Add(r * taper * 0.92f); col.Add(c0 * 1.08f);
                }
                int cnt = path.Count;
                wood.Tube(path, t => rad[Mathf.Clamp(Mathf.RoundToInt(t * (cnt - 1)), 0, cnt - 1)], 7, t => col[Mathf.Clamp(Mathf.RoundToInt(t * (cnt - 1)), 0, cnt - 1)], false);
                for (int k = 0; k < 7; k++)
                {
                    float t = R(g, 0.60f, 1f), size = R(g, 1.3f, 2.2f), sd = g.Next(2) == 0 ? 1f : -1f;
                    Vector3 p = P(t) + new Vector3(sd * size * 0.42f, R(g, -0.4f, 0.15f), R(g, -0.4f, 0.4f));
                    Color cc = MeshPen.Mix(Rgb(0.26f, 0.44f, 0.26f), Rgb(0.74f, 0.88f, 0.44f), (t - 0.5f) * 1.6f + R(g, -.25f, .25f));
                    leaf.Card(p, size * sd, size * 0.8f, Quaternion.Euler(R(g, -15f, 15f), R(g, -30f, 30f), sd * R(g, -34f, -4f)), new Vector3(sd * 0.3f, 0.9f, -0.35f), cc * 0.85f, cc, 0.9f, 1f);
                }
            }
            return (Keep(wood.Build(id + "_wood")), Keep(leaf.Build(id + "_leaves")));
        }

        /// <summary>Boulder with chiselled faces, about 2 m wide.</summary>
        public static Mesh Rock(int seed) => Get($"Rock_{seed}", () =>
        {
            var g = new System.Random(seed * 31 + 1); var pen = new MeshPen();
            var planes = new List<(Vector3 n, float d)>();
            for (int i = 0; i < 11; i++) planes.Add((new Vector3(R(g, -1f, 1f), R(g, -0.5f, 1f), R(g, -1f, 1f)).normalized, R(g, 0.62f, 0.86f)));
            const int seg = 26, rings = 16;
            int s0 = 0; float off = seed * 3.7f;
            for (int i = 0; i <= rings; i++)
            for (int s = 0; s <= seg; s++)
            {
                float b = Mathf.PI * (i / (float)rings - 0.5f), a = (s % seg) / (float)seg * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a));
                Vector3 p = d * (1f + 0.22f * MeshPen.Noise(d * 1.2f + Vector3.one * off));
                foreach (var (n, dist) in planes) { float over = Vector3.Dot(p, n) - dist; if (over > 0f) p -= n * over * 0.88f; }
                p += d * 0.035f * MeshPen.Noise(d * 4f + Vector3.one * off);
                pen.Vert(p, d, Color.Lerp(Rgb(0.62f, 0.60f, 0.66f), Rgb(1f, 1f, 1f), d.y * 0.5f + 0.5f), new Vector2(Mathf.Clamp01(d.y * 1.1f + 0.05f), 0f));
            }
            for (int i = 0; i < rings; i++)
            for (int s = 0; s < seg; s++) { int a = s0 + i * (seg + 1) + s; pen.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
            // Real normals from the cut shape, with the seam closed.
            var m = pen.Build("tmp"); m.RecalculateNormals(); var nn = m.normals;
            for (int i = 0; i <= rings; i++) { int a = i * (seg + 1), b = a + seg; var q = (nn[a] + nn[b]).normalized; nn[a] = nn[b] = q; }
            for (int i = 0; i < nn.Length; i++) pen.N[i] = nn[i].sqrMagnitude > 0.1f ? nn[i] : pen.N[i];
            UnityEngine.Object.DestroyImmediate(m);
            return pen;
        });

        // ---------------------------------------------------------------- buildings
        private static readonly Color DarkWood = Rgb(0.24f, 0.15f, 0.13f), Wood = Rgb(0.46f, 0.30f, 0.21f), Plaster = Rgb(0.84f, 0.76f, 0.68f), Paper = Rgb(1.0f, 0.74f, 0.40f);

        /// <summary>Curved tiled roof with its ridge along x at y = 0.</summary>
        private static void TiledRoof(MeshPen pen, float width, float reach, float drop, Color tile, Color tileDark, bool closed = false)
        {
            float half = width * 0.5f; int cols = Mathf.CeilToInt(width / 0.15f); const int rows = 9;
            Vector3 P(float x, float s, float side)
            {
                float lift = 0.45f * Mathf.Pow(Mathf.Abs(x) / half, 5f);
                float y = -drop * (1f - Mathf.Pow(1f - s, 1.55f)) + lift * s;
                return new Vector3(x, y, side * Mathf.Lerp(0.42f, reach, s));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                int start = pen.V.Count;
                for (int i = 0; i <= cols; i++)
                for (int k = 0; k <= rows; k++)
                {
                    float x = Mathf.Lerp(-half, half, i / (float)cols), s = k / (float)rows;
                    Vector3 p = P(x, s, side), px = P(x + 0.05f, s, side), ps = P(x, Mathf.Min(1f, s + 0.04f) , side), p0 = P(x, Mathf.Max(0f, s - 0.04f), side);
                    Vector3 n = Vector3.Cross(ps - p0, px - p).normalized; if (n.y < 0f) n = -n;
                    int phase = i % 4; float rib = phase == 0 ? 0.075f : phase == 2 ? 0f : 0.045f; // round tile, gutter
                    Vector3 tilt = Vector3.right * (phase == 1 ? 0.55f : phase == 3 ? -0.55f : 0f);
                    float shade = (k % 2 == 0 ? 1f : 0.86f) * (phase == 2 ? 0.62f : 1f);
                    pen.Vert(p + n * rib, (n + tilt).normalized, MeshPen.Mix(tile, tileDark, s * 0.7f) * shade, Vector2.zero);
                }
                for (int i = 0; i < cols; i++)
                for (int k = 0; k < rows; k++) { int a = start + i * (rows + 1) + k; pen.Quad(a, a + 1, a + rows + 2, a + rows + 1); }
                // Eave board and rafters
                pen.Ink(DarkWood);
                Vector3 e0 = P(-half, 1f, side), e1 = P(half, 1f, side), em = P(0f, 1f, side);
                var eave = new List<Vector3>(); for (int i = 0; i <= 14; i++) eave.Add(P(Mathf.Lerp(-half, half, i / 14f), 1f, side) + Vector3.down * 0.07f);
                pen.Tube(eave, _ => 0.10f, 6);
                if (side < 0) for (float x = -half + 0.4f; x < half; x += 0.62f) pen.Box(P(x, 0.93f, side) + new Vector3(0f, -0.20f, 0.16f), new Vector3(0.10f, 0.12f, 0.75f));
            }
            if (closed) for (int side = -1; side <= 1; side += 2) // seen from its ends too: an underside, boards on the rims and a plastered gable
            {
                Vector3 In(float x, float s, float down) => P(x, s, side) + Vector3.down * down; pen.Ink(DarkWood * 1.25f);
                for (int i = 0; i < 12; i++) for (int k = 0; k < rows; k++) { float a = Mathf.Lerp(-half, half, i / 12f), b = Mathf.Lerp(-half, half, (i + 1) / 12f), s = k / (float)rows, t = (k + 1f) / rows; pen.Face(In(a, s, 0.10f), In(b, s, 0.10f), In(b, t, 0.10f), In(a, t, 0.10f), new Vector3(0f, -0.8f, -side * 0.6f).normalized); }
                foreach (float sx in new[] { -1f, 1f })
                {
                    var rim = new List<Vector3>(); for (int k = 0; k <= rows; k++) rim.Add(In(sx * half, k / (float)rows, 0.05f)); pen.Ink(DarkWood); pen.Tube(rim, _ => 0.13f, 8); pen.Ink(Plaster); float gx = sx * (half - 0.42f);
                    for (int k = 0; k < rows; k++) { float s = k / (float)rows, t = (k + 1f) / rows; Vector3 a = In(gx, s, 0.08f), b = In(gx, t, 0.08f); if (Mathf.Abs(b.z) > 1.15f) break; var c = new Vector3(gx, -drop - 0.12f, b.z); var d = new Vector3(gx, -drop - 0.12f, a.z); pen.Face(a, b, c, d, Vector3.right * sx); }
                    pen.Face(In(gx, 0f, 0.08f), new Vector3(gx, -0.08f, 0f), new Vector3(gx, -drop - 0.12f, 0f), new Vector3(gx, -drop - 0.12f, side * 0.42f), Vector3.right * sx);
                }
            }
            // Ridge beam the cat runs on
            pen.Ink(tileDark * 0.9f); pen.Box(new Vector3(0f, -0.10f, 0f), new Vector3(width + 0.1f, 0.34f, 1.0f), 0.10f);
            pen.Ink(tile * 1.15f);
            for (float x = -half + 0.25f; x < half; x += 0.5f) pen.Box(new Vector3(x, 0.035f, 0f), new Vector3(0.42f, 0.09f, 0.86f), 0.03f);
            pen.Ink(Rgb(0.95f, 0.72f, 0.32f), 0.05f);
            foreach (float sx in new[] { -1f, 1f }) // golden ridge ends
            {
                pen.Tube(new[] { new Vector3(sx * half, 0f, 0f), new Vector3(sx * (half + 0.28f), 0.10f, 0f), new Vector3(sx * (half + 0.42f), 0.38f, 0f), new Vector3(sx * (half + 0.30f), 0.62f, 0f) }, t => Mathf.Lerp(0.20f, 0.05f, t), 8);
            }
        }

        /// <summary>Town house. The top of the ridge is at y = 0 and the walls reach down to -height.</summary>
        public static Mesh House(float width, float height, int style) => Get($"House_{width:F0}_{height:F0}_{style}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(style * 13 + 7);
            Color[] tiles = { Rgb(0.24f, 0.33f, 0.46f), Rgb(0.50f, 0.24f, 0.26f), Rgb(0.24f, 0.40f, 0.40f), Rgb(0.44f, 0.34f, 0.52f) };
            Color tile = tiles[style % tiles.Length];
            float roofDrop = 2.0f, wallTop = -1.55f, wallW = width - 1.7f, wallZ = 2.35f;
            TiledRoof(pen, width, 3.35f, roofDrop, tile, tile * 0.62f);
            pen.Ink(Plaster * 0.92f); pen.Box(new Vector3(0f, (wallTop - height) * 0.5f, 0.2f), new Vector3(wallW, height + wallTop, wallZ * 2f));
            pen.Ink(Plaster); // gable triangles
            foreach (float sx in new[] { -1f, 1f }) pen.Box(new Vector3(sx * (wallW * 0.5f - 0.1f), -1.36f, 0f), new Vector3(0.2f, 0.7f, 2.2f));
            float zf = -wallZ + 0.2f;
            pen.Ink(DarkWood);
            for (float x = -wallW * 0.5f; x <= wallW * 0.5f + 0.01f; x += wallW / Mathf.Round(wallW / 2.4f)) pen.Box(new Vector3(x, (wallTop - height) * 0.5f, zf - 0.04f), new Vector3(0.22f, height + wallTop, 0.22f), 0.03f);
            for (float y = wallTop - 0.15f; y > -height; y -= 2.9f) pen.Box(new Vector3(0f, y, zf - 0.05f), new Vector3(wallW + 0.2f, 0.20f, 0.24f), 0.03f);
            int bays = Mathf.RoundToInt(wallW / 2.4f); float bay = wallW / bays;
            for (float y = wallTop - 1.55f; y > -height + 1f; y -= 2.9f)
            for (int b = 0; b < bays; b++)
            {
                float x = -wallW * 0.5f + (b + 0.5f) * bay; bool lit = g.NextDouble() < 0.72;
                pen.Ink(lit ? Paper : Rgb(0.40f, 0.36f, 0.44f), lit ? 0.42f : 0f);
                pen.Box(new Vector3(x, y, zf), new Vector3(bay - 0.55f, 1.75f, 0.10f));
                pen.Ink(DarkWood * 1.2f);
                for (int k = -1; k <= 1; k++) pen.Box(new Vector3(x + k * (bay - 0.55f) * 0.25f, y, zf - 0.08f), new Vector3(0.05f, 1.75f, 0.05f));
                for (int k = -1; k <= 1; k++) pen.Box(new Vector3(x, y + k * 0.46f, zf - 0.08f), new Vector3(bay - 0.55f, 0.05f, 0.05f));
                if (b % 2 == 0) { pen.Ink(Wood); pen.Box(new Vector3(x, y - 1.05f, zf - 0.35f), new Vector3(bay - 0.2f, 0.10f, 0.7f), 0.02f); pen.Box(new Vector3(x, y - 0.62f, zf - 0.66f), new Vector3(bay - 0.2f, 0.07f, 0.07f)); }
            }
            foreach (float sx in new[] { -0.36f, 0.12f, 0.40f }) Lantern(pen, new Vector3(sx * width, -2.35f, -3.05f), 0.36f, Rgb(1f, 0.42f, 0.24f));
            return pen;
        });

        /// <summary>Glowing paper lantern hanging from its top.</summary>
        public static void Lantern(MeshPen pen, Vector3 top, float r, Color c)
        {
            var keep = pen.M;
            pen.M = keep * Matrix4x4.Translate(top + Vector3.down * r * 1.7f);
            pen.Ink(DarkWood); pen.Rod(new Vector3(0f, r * 1.0f, 0f), new Vector3(0f, r * 1.7f, 0f), 0.025f, 0.025f, 5);
            pen.Ellipsoid(Vector3.zero, new Vector3(r, r * 1.12f, r), 14, 12, d =>
            {
                float rib = Mathf.Abs(Mathf.Sin(d.y * 14f)); Color k = Color.Lerp(c, Rgb(1f, 0.86f, 0.50f), (1f - Mathf.Abs(d.y)) * 0.28f) * Mathf.Lerp(0.8f, 1f, rib); k.a = 0.50f; return k;
            });
            pen.Ink(Rgb(0.18f, 0.12f, 0.12f));
            pen.Lathe(new[] { new Vector2(r * 0.50f, r * 0.95f), new Vector2(r * 0.50f, r * 1.12f), new Vector2(0f, r * 1.12f) }, 12);
            pen.Lathe(new[] { new Vector2(0f, -r * 1.12f), new Vector2(r * 0.46f, -r * 1.10f), new Vector2(r * 0.46f, -r * 0.95f) }, 12);
            pen.Ink(Rgb(0.80f, 0.26f, 0.24f)); pen.Rod(new Vector3(0f, -r * 1.1f, 0f), new Vector3(0f, -r * 1.8f, 0f), 0.05f, 0.015f, 5);
            pen.M = keep;
        }

        public static Mesh LanternString(float span, int count, int seed) => Get($"Lanterns_{span:F0}_{count}_{seed}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(seed); float sag = span * 0.09f;
            Vector3 P(float t) => new Vector3((t - 0.5f) * span, -4f * sag * t * (1f - t), 0f);
            var path = new List<Vector3>(); for (int i = 0; i <= 24; i++) path.Add(P(i / 24f));
            pen.Ink(DarkWood); pen.Tube(path, _ => 0.025f, 5);
            Color[] cs = { Rgb(1f, 0.44f, 0.26f), Rgb(1f, 0.68f, 0.30f), Rgb(1f, 0.52f, 0.50f), Rgb(0.98f, 0.82f, 0.56f) };
            for (int i = 0; i < count; i++) Lantern(pen, P((i + 0.5f) / count), R(g, 0.26f, 0.38f), cs[g.Next(cs.Length)]);
            return pen;
        });

        public static Mesh Post(float h) => Get($"Post_{h:F0}", () =>
        {
            var pen = new MeshPen(); pen.Ink(Rgb(0.62f, 0.20f, 0.18f)); pen.Rod(new Vector3(0f, -1f, 0f), new Vector3(0f, h, 0f), 0.16f, 0.12f, 10);
            pen.Ink(Rgb(0.20f, 0.14f, 0.14f)); pen.Rod(new Vector3(0f, -1f, 0f), new Vector3(0f, 0.7f, 0f), 0.20f, 0.20f, 10); pen.Box(new Vector3(0f, h, 0f), new Vector3(0.42f, 0.14f, 0.42f), 0.03f);
            return pen;
        });

        public static Mesh Pagoda(int tiers) => Get($"Pagoda_{tiers}", () =>
        {
            var pen = new MeshPen(); float y = 0f, w = 3.3f;
            pen.Ink(Rgb(0.52f, 0.48f, 0.52f)); pen.Box(new Vector3(0f, 0f, 0f), new Vector3(w * 2.5f, 1.2f, w * 2.5f), 0.1f); y = 0.6f;
            for (int i = 0; i < tiers; i++)
            {
                float h = 2.5f - i * 0.18f;
                pen.Ink(Rgb(0.66f, 0.26f, 0.22f)); pen.Box(new Vector3(0f, y + h * 0.5f, 0f), new Vector3(w * 1.5f, h, w * 1.5f), 0.05f);
                pen.Ink(Paper, 0.45f); pen.Box(new Vector3(0f, y + h * 0.48f, -w * 0.76f), new Vector3(w * 0.9f, h * 0.5f, 0.06f));
                pen.Ink(DarkWood); foreach (float sx in new[] { -0.72f, -0.24f, 0.24f, 0.72f }) pen.Box(new Vector3(sx * w, y + h * 0.5f, -w * 0.78f), new Vector3(0.14f, h, 0.14f));
                y += h; float r = w * 1.85f;
                var prof = new List<Vector2> { new Vector2(r * 0.98f, y - 0.62f) };
                for (int k = 0; k <= 7; k++) { float s = k / 7f; prof.Add(new Vector2(Mathf.Lerp(r, w * 0.62f, s), y - 0.5f + 1.35f * Mathf.Pow(s, 1.7f))); }
                float yy = y;
                pen.Lathe(prof.ToArray(), 4, true, q => MeshPen.Mix(Rgb(0.16f, 0.24f, 0.34f), Rgb(0.34f, 0.46f, 0.56f), (q - yy + 0.6f) / 1.5f));
                y += 0.55f; w *= 0.84f;
            }
            pen.Ink(Rgb(0.95f, 0.74f, 0.34f), 0.12f); pen.Rod(new Vector3(0f, y, 0f), new Vector3(0f, y + 3.2f, 0f), 0.14f, 0.03f, 8);
            for (int k = 0; k < 5; k++) pen.Ellipsoid(new Vector3(0f, y + 0.6f + k * 0.4f, 0f), new Vector3(0.36f - k * 0.05f, 0.07f, 0.36f - k * 0.05f), 10, 5);
            return pen;
        });

        public static Mesh Torii => Get("Torii", () =>
        {
            var pen = new MeshPen(); Color red = Rgb(0.80f, 0.23f, 0.17f), black = Rgb(0.17f, 0.13f, 0.16f);
            foreach (float s in new[] { -1f, 1f })
            {
                pen.Ink(red); pen.Rod(new Vector3(s * 3.0f, -0.6f, 0f), new Vector3(s * 2.72f, 6.3f, 0f), 0.36f, 0.30f, 14);
                pen.Ink(black); pen.Rod(new Vector3(s * 3.0f, -0.6f, 0f), new Vector3(s * 2.97f, 0.7f, 0f), 0.44f, 0.42f, 14);
            }
            pen.Ink(red); pen.Box(new Vector3(0f, 5.0f, 0f), new Vector3(7.0f, 0.42f, 0.36f), 0.05f);
            for (int layer = 0; layer < 2; layer++)
            {
                var beam = new List<Vector3>(); float half = 4.15f + layer * 0.35f;
                for (int i = 0; i <= 12; i++) { float t = i / 6f - 1f; beam.Add(new Vector3(t * half, 6.45f + layer * 0.42f + 0.42f * t * t * t * t, 0f)); }
                pen.Ink(layer == 0 ? red : black); pen.Tube(beam, _ => layer == 0 ? 0.27f : 0.24f, 8, null, true, layer == 0 ? 1.1f : 1.9f);
            }
            pen.Ink(black); pen.Box(new Vector3(0f, 5.72f, -0.1f), new Vector3(0.75f, 0.95f, 0.22f), 0.04f);
            pen.Ink(Rgb(0.98f, 0.78f, 0.36f), 0.2f); pen.Box(new Vector3(0f, 5.72f, -0.24f), new Vector3(0.48f, 0.68f, 0.05f));
            pen.Ink(Rgb(0.86f, 0.78f, 0.58f)); // straw rope
            var rope = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float t = i / 7f - 1f; rope.Add(new Vector3(t * 2.75f, 4.35f - 0.55f * (1f - t * t), -0.32f)); }
            pen.Tube(rope, t => 0.10f + 0.05f * Mathf.Sin(t * Mathf.PI), 7);
            pen.Ink(Rgb(0.98f, 0.96f, 0.92f), 0.08f);
            foreach (float x in new[] { -1.5f, -0.5f, 0.5f, 1.5f }) { float yy = 4.35f - 0.55f * (1f - x * x / 7.5f); pen.Box(new Vector3(x, yy - 0.34f, -0.36f), new Vector3(0.24f, 0.34f, 0.02f)); pen.Box(new Vector3(x + 0.12f, yy - 0.64f, -0.36f), new Vector3(0.24f, 0.32f, 0.02f)); }
            return pen;
        });

        public static Mesh StoneLantern => Get("StoneLantern", () =>
        {
            var pen = new MeshPen(); Color st = Rgb(0.60f, 0.58f, 0.62f);
            pen.Ink(st * 0.8f, 0f, 0.35f); pen.Lathe(new[] { new Vector2(0.62f, -0.4f), new Vector2(0.60f, 0.16f), new Vector2(0.42f, 0.26f), new Vector2(0.20f, 0.40f), new Vector2(0.17f, 1.05f), new Vector2(0.30f, 1.22f), new Vector2(0.52f, 1.30f), new Vector2(0.52f, 1.42f), new Vector2(0f, 1.42f) }, 6, true);
            pen.Ink(Rgb(1f, 0.74f, 0.36f), 0.85f); pen.Box(new Vector3(0f, 1.68f, 0f), new Vector3(0.46f, 0.46f, 0.46f));
            pen.Ink(st); foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) pen.Box(new Vector3(sx * 0.27f, 1.68f, sz * 0.27f), new Vector3(0.11f, 0.52f, 0.11f), 0.02f);
            pen.Ink(st, 0f, 0.8f); pen.Lathe(new[] { new Vector2(0.62f, 1.90f), new Vector2(0.80f, 1.96f), new Vector2(0.50f, 2.16f), new Vector2(0.20f, 2.36f), new Vector2(0.12f, 2.40f), new Vector2(0.17f, 2.52f), new Vector2(0f, 2.74f) }, 6, true);
            return pen;
        });

        public static Mesh Pier(float len) => Get($"Pier_{len:F0}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(5);
            for (float x = -len * 0.5f + 0.2f; x < len * 0.5f; x += 0.42f) { pen.Ink(Wood * R(g, 0.75f, 1.2f)); pen.Box(new Vector3(x, -0.09f + R(g, -0.015f, 0.015f), -0.1f), new Vector3(0.38f, 0.18f, 4.4f), 0.03f); }
            pen.Ink(DarkWood); foreach (float z in new[] { -2.0f, 1.8f }) { pen.Box(new Vector3(0f, -0.30f, z), new Vector3(len, 0.24f, 0.24f)); for (float x = -len * 0.5f + 0.4f; x <= len * 0.5f; x += 2.6f) pen.Rod(new Vector3(x, -9f, z), new Vector3(x, z > 0f ? 0.75f : 0.18f, z), 0.17f, 0.15f, 8); }
            pen.Ink(Rgb(0.80f, 0.70f, 0.50f)); for (float x = -len * 0.5f + 0.4f; x < len * 0.5f - 2.5f; x += 2.6f) { var r = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float t = i / 8f; r.Add(new Vector3(x + t * 2.6f, 0.62f - 1.1f * t * (1f - t), 1.8f)); } pen.Tube(r, _ => 0.04f, 5); }
            return pen;
        });

        // ---------------------------------------------------------------- things the cat rides
        public static Mesh Boat => Get("Boat", () =>
        {
            var pen = new MeshPen(); const float L = 3.5f; const int cols = 22;
            Vector3 Hull(float u, float s) // u along, s across -1..1 around the belly
            {
                float w = 1.5f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u), 2.6f)), 0.6f), sheer = 0.30f + 0.85f * Mathf.Pow(Mathf.Abs(u), 3f);
                float a = Mathf.Abs(s); float y = Mathf.Lerp(-1.42f + 1.15f * Mathf.Pow(Mathf.Abs(u), 3f), sheer, Mathf.Pow(a, 2.2f));
                return new Vector3(u * L, y, Mathf.Sign(s) * w * Mathf.Pow(a, 0.6f));
            }
            for (int inside = 0; inside < 2; inside++)
            {
                int start = pen.V.Count; const int ring = 12;
                for (int i = 0; i <= cols; i++)
                for (int k = 0; k <= ring; k++)
                {
                    float u = Mathf.Lerp(-1f, 1f, i / (float)cols), s = Mathf.Lerp(-1f, 1f, k / (float)ring);
                    Vector3 p = Hull(u, s); Vector3 n = new Vector3(u * 0.4f, p.y - 0.6f, p.z * 1.2f).normalized;
                    Color c = inside == 0 ? (Mathf.Abs(s) > 0.80f ? Rgb(0.78f, 0.28f, 0.22f) : Wood * (0.82f + 0.18f * Mathf.Sin(k * 2.4f))) : Wood * 0.6f;
                    pen.Vert(inside == 0 ? p : p * 0.97f, inside == 0 ? n : -n, c, Vector2.zero);
                }
                for (int i = 0; i < cols; i++) for (int k = 0; k < ring; k++) { int a = start + i * (ring + 1) + k; pen.Quad(a, a + 1, a + ring + 2, a + ring + 1); }
            }
            foreach (float s in new[] { -1f, 1f }) { var rail = new List<Vector3>(); for (int i = 0; i <= 20; i++) rail.Add(Hull(Mathf.Lerp(-0.985f, 0.985f, i / 20f), s)); pen.Ink(DarkWood * 1.3f); pen.Tube(rail, _ => 0.07f, 6); }
            var g = new System.Random(2); // deck
            for (float x = -2.5f; x <= 2.51f; x += 0.40f) { pen.Ink(Wood * R(g, 0.95f, 1.35f)); pen.Box(new Vector3(x, -0.06f, 0f), new Vector3(0.37f, 0.10f, 2.35f * Mathf.Pow(1f - Mathf.Pow(Mathf.Abs(x) / 3.6f, 2.6f), 0.6f)), 0.02f); }
            pen.Ink(DarkWood); pen.Tube(new[] { new Vector3(-2.6f, 0f, 0.75f), new Vector3(-2.65f, 1.6f, 0.75f), new Vector3(-2.35f, 2.5f, 0.75f), new Vector3(-1.75f, 2.75f, 0.75f) }, t => Mathf.Lerp(0.08f, 0.045f, t), 7);
            Lantern(pen, new Vector3(-1.75f, 2.72f, 0.75f), 0.40f, Rgb(1f, 0.50f, 0.26f));
            Lantern(pen, new Vector3(3.15f, 0.85f, 0f), 0.22f, Rgb(1f, 0.72f, 0.36f));
            pen.Ink(Rgb(0.88f, 0.84f, 0.76f)); pen.Tube(new[] { new Vector3(1.9f, 0.10f, 0.9f), new Vector3(2.4f, 0.14f, 0.7f), new Vector3(2.5f, 0.15f, 0.3f), new Vector3(2.0f, 0.13f, 0.35f), new Vector3(1.95f, 0.18f, 0.75f) }, _ => 0.055f, 6);
            return pen;
        });

        /// <summary>The giant koi, about 9 m long, head towards +x, back at y = 0.</summary>
        public static Mesh Koi => Get("Koi", () =>
        {
            var pen = new MeshPen(); Color white = Rgb(0.98f, 0.94f, 0.92f), orange = Rgb(0.98f, 0.40f, 0.16f), ink = Rgb(0.14f, 0.12f, 0.18f);
            Color Skin(Vector3 p, float up)
            {
                float patch = MeshPen.Noise(new Vector3(p.x * 0.42f + 2f, p.y * 0.25f, p.z * 0.45f)); Color c = white;
                if (up > -0.15f && patch > 0.02f) c = Color.Lerp(orange, Rgb(1f, 0.62f, 0.26f), patch);
                if (up > 0.2f && MeshPen.Noise(new Vector3(p.x * 0.9f + 20f, p.y, p.z * 0.9f)) > 0.42f) c = ink;
                if (p.x > 3.0f) c = Color.Lerp(c, orange, 0.65f);
                float scale = Mathf.Sin(p.x * 11f + Mathf.Sin(p.z * 8f + p.y * 8f)) * 0.5f + 0.5f; c *= Mathf.Lerp(0.86f, 1.05f, scale); c.a = 0.10f; return c;
            }
            const int seg = 22, cols = 34; int start = pen.V.Count;
            for (int i = 0; i <= cols; i++)
            {
                float u = i / (float)cols, x = Mathf.Lerp(-3.7f, 4.1f, u);
                float r = 1.55f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.72f) * 0.97f + 0.05f), 0.72f) + 0.10f; if (float.IsNaN(r)) r = 0.1f;
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f; Vector3 n = new Vector3((u - 0.55f) * 0.7f, Mathf.Sin(a), Mathf.Cos(a));
                    Vector3 p = new Vector3(x, Mathf.Sin(a) * r - 1.45f, Mathf.Cos(a) * r * 0.80f); pen.Vert(p, n, Skin(p, Mathf.Sin(a)), Vector2.zero);
                }
            }
            for (int i = 0; i < cols; i++) for (int s = 0; s < seg; s++) { int a = start + i * (seg + 1) + s; pen.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
            void Fin(Vector3 root, Vector3 tip, Vector3 wide, float thick, Color c)
            {
                for (int k = 0; k < 5; k++) { float t = k / 4f - 0.5f; pen.Ink(c * (k % 2 == 0 ? 1f : 0.86f), 0.12f); pen.Tube(new[] { root + wide * t * 0.25f, Vector3.Lerp(root, tip, 0.55f) + wide * t * 0.8f, tip + wide * t * 1.2f - (tip - root) * Mathf.Abs(t) * 0.35f }, q => Mathf.Lerp(0.16f, 0.30f, Mathf.Sin(q * 2.6f)) * (0.6f + wide.magnitude * 0.22f), 8, null, true, thick); }
            }
            Fin(new Vector3(-3.5f, -1.45f, 0f), new Vector3(-6.4f, 0.4f, 0f), new Vector3(0.6f, 1.6f, 0f), 0.25f, orange);
            Fin(new Vector3(-3.5f, -1.45f, 0f), new Vector3(-6.4f, -3.2f, 0f), new Vector3(0.6f, -1.6f, 0f), 0.25f, white);
            Fin(new Vector3(-1.4f, -0.1f, 0f), new Vector3(-2.7f, 0.95f, 0f), new Vector3(1.9f, 0.2f, 0f), 0.25f, orange);
            foreach (float z in new[] { -1f, 1f })
            {
                Fin(new Vector3(1.6f, -2.0f, z * 1.0f), new Vector3(0.3f, -3.3f, z * 2.3f), new Vector3(1.2f, 0f, 0f), 0.4f, white);
                pen.Ink(Rgb(1f, 0.92f, 0.66f), 0.3f); pen.Ellipsoid(new Vector3(3.15f, -1.12f, z * 0.80f), new Vector3(0.27f, 0.27f, 0.15f), 12, 8);
                pen.Ink(ink); pen.Ellipsoid(new Vector3(3.20f, -1.12f, z * 0.90f), new Vector3(0.15f, 0.17f, 0.09f), 10, 8);
                pen.Ink(orange * 0.9f); pen.Tube(new[] { new Vector3(4.0f, -1.75f, z * 0.35f), new Vector3(4.45f, -2.15f, z * 0.6f), new Vector3(4.3f, -2.7f, z * 0.8f) }, t => Mathf.Lerp(0.07f, 0.02f, t), 6);
            }
            return pen;
        });

        public static Mesh SteppingStone(int seed) => Get($"SteppingStone_{seed}", () =>
        {
            var pen = new MeshPen(); const int seg = 22; float[] ys = { 0f, -0.05f, -0.22f, -0.6f, -1.4f, -2.6f, -5f }, rs = { 1.45f, 1.62f, 1.72f, 1.66f, 1.5f, 1.65f, 1.9f };
            int start = pen.V.Count; Color st = Rgb(0.60f, 0.60f, 0.68f);
            for (int k = 0; k < ys.Length; k++) for (int s = 0; s <= seg; s++)
            {
                float a = (s % seg) / (float)seg * Mathf.PI * 2f; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); float n = MeshPen.Noise(d * 1.4f + new Vector3(seed * 2.1f, ys[k] * 0.4f, 0f));
                pen.Vert(d * rs[k] * (1f + n * 0.16f) + Vector3.up * ys[k], (d + Vector3.up * (k < 2 ? 1.5f : 0.1f)).normalized, MeshPen.Mix(st, st * 0.45f, -ys[k] / 3f), new Vector2(k < 3 ? 0.9f - k * 0.2f : 0f, 0f));
            }
            for (int k = 0; k < ys.Length - 1; k++) for (int s = 0; s < seg; s++) { int a = start + k * (seg + 1) + s; pen.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
            int c = pen.Vert(Vector3.zero, Vector3.up, st, new Vector2(0.9f, 0f)); for (int s = 0; s < seg; s++) pen.Tri(c, start + s, start + s + 1);
            pen.Ink(Rgb(1f, 0.82f, 0.40f), 0.55f); // the carved Do mark
            pen.Ellipsoid(new Vector3(-0.10f, -0.85f, -1.68f), new Vector3(0.22f, 0.17f, 0.06f), 12, 8); pen.Box(new Vector3(0.09f, -0.52f, -1.70f), new Vector3(0.06f, 0.66f, 0.06f));
            return pen;
        });

        /// <summary>A stone of the song road: pale slab, golden inlay, and the mountain it broke away from underneath.</summary>
        public static Mesh SongSlab(float width, int seed) => Get($"SongSlab_{width:F1}_{seed}", () =>
        {
            var pen = new MeshPen(); float mid = width * 0.5f; Color stone = Rgb(0.44f, 0.41f, 0.56f), low = Rgb(0.20f, 0.18f, 0.32f);
            pen.Ink(stone, 0f, 0.35f); pen.Box(new Vector3(0f, -0.13f, 0f), new Vector3(width, 0.26f, 3.0f), 0.09f); pen.Ink(stone * 0.74f); pen.Box(new Vector3(0f, -0.40f, 0f), new Vector3(width - 0.35f, 0.34f, 2.66f), 0.10f);
            pen.Ink(Rgb(1f, 0.80f, 0.40f), 0.45f); foreach (float z in new[] { -1.02f, 1.02f }) pen.Box(new Vector3(0f, 0.004f, z), new Vector3(width - 0.7f, 0.02f, 0.07f)); foreach (float x in new[] { -mid + 0.35f, mid - 0.35f }) pen.Box(new Vector3(x, 0.004f, 0f), new Vector3(0.07f, 0.02f, 2.1f));
            int lumps = Mathf.Max(1, Mathf.RoundToInt(width / 3.4f)); var g = new System.Random(seed * 31 + 5);
            for (int i = 0; i < lumps; i++)
            {
                float x = -mid + (i + 0.5f) * width / lumps, deep = 1.5f + (float)g.NextDouble() * 1.3f, r = width / lumps * 0.5f; int at = pen.V.Count; const int seg = 14, rings = 6;
                for (int k = 0; k <= rings; k++) for (int s = 0; s <= seg; s++)
                {
                    float v = k / (float)rings, a = (s % seg) / (float)seg * Mathf.PI * 2f; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); float n = 1f + 0.24f * MeshPen.Noise(d * 1.7f + new Vector3(seed * 1.7f + i * 3f, v * 2.4f, 0f)), wide = Mathf.Pow(1f - v, 0.62f) * 0.98f + 0.03f;
                    pen.Vert(new Vector3(x + d.x * r * wide * n, -0.50f - v * deep, d.z * 1.30f * wide * n), (d + Vector3.down * v * 0.7f).normalized, MeshPen.Mix(stone * 0.62f, low, v * 1.1f), new Vector2(0f, 0f));
                }
                for (int k = 0; k < rings; k++) for (int s = 0; s < seg; s++) { int q = at + k * (seg + 1) + s; pen.Quad(q, q + 1, q + seg + 2, q + seg + 1); }
            }
            return pen;
        });

        // ---------- the spring where the cat rests ----------
        /// <summary>A hollowed boulder on river stones, a bamboo spout and a small tiled roof. The water surface is its own mesh.</summary>
        public static Mesh SpringBasin => Get("SpringBasin", () =>
        {
            var pen = new MeshPen(); Color stone = Rgb(0.60f, 0.60f, 0.70f), wet = Rgb(0.30f, 0.32f, 0.44f), wood = Rgb(0.50f, 0.25f, 0.18f);
            // bowl: outside up, over the lip, down inside
            float[] r = { 0.92f, 1.10f, 1.18f, 1.12f, 1.00f, 0.90f, 0.62f, 0f }, y = { 0f, 0.30f, 0.66f, 0.90f, 0.94f, 0.84f, 0.62f, 0.56f }; int at = pen.V.Count; const int seg = 26;
            for (int k = 0; k < r.Length; k++) for (int s = 0; s <= seg; s++)
            {
                float a = (s % seg) / (float)seg * Mathf.PI * 2f; Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); float n = 1f + (k < 5 ? 0.13f : 0.05f) * MeshPen.Noise(d * 1.6f + Vector3.up * y[k] * 1.4f); bool inside = k >= 5;
                pen.Vert(new Vector3(d.x * r[k] * n, y[k], d.z * r[k] * n * 0.86f), inside ? (Vector3.up - d * 0.6f).normalized : (d + Vector3.up * (k >= 3 ? 1.4f : 0.1f)).normalized, inside ? wet : MeshPen.Mix(stone * 0.62f, stone * 1.08f, y[k]), new Vector2(k >= 1 && k <= 4 ? 0.62f : 0f, 0f));
            }
            for (int k = 0; k < r.Length - 1; k++) for (int s = 0; s < seg; s++) { int q = at + k * (seg + 1) + s; pen.Quad(q, q + 1, q + seg + 2, q + seg + 1); }
            var g = new System.Random(4); for (int i = 0; i < 15; i++) { float a = i / 15f * Mathf.PI * 2f + R(g, -.15f, .15f), d = R(g, 1.25f, 1.75f), s = R(g, 0.13f, 0.30f); pen.Ink(stone * R(g, 0.6f, 1f), 0f, 0.3f); pen.Ellipsoid(new Vector3(Mathf.Cos(a) * d, s * 0.35f, Mathf.Sin(a) * d * 0.8f), new Vector3(s * 1.3f, s * 0.75f, s), 9, 6); }
            // bamboo spout
            Color cane = Rgb(0.56f, 0.66f, 0.30f); pen.Ink(cane); pen.Rod(new Vector3(1.42f, 0f, 0.55f), new Vector3(1.42f, 1.72f, 0.55f), 0.085f, 0.08f, 9); pen.Rod(new Vector3(1.62f, 1.60f, 0.62f), new Vector3(0.36f, 1.28f, 0.10f), 0.075f, 0.075f, 9); pen.Ink(cane * 0.62f); foreach (float h in new[] { 0.45f, 0.95f, 1.45f }) pen.Rod(new Vector3(1.42f, h, 0.55f), new Vector3(1.42f, h + 0.05f, 0.55f), 0.10f, 0.10f, 9);
            // four posts and a roof
            pen.Ink(wood); foreach (float x in new[] { -1.55f, 1.55f }) foreach (float z in new[] { -0.55f, 1.25f }) { if (z < 0f) continue; pen.Rod(new Vector3(x, 0f, z), new Vector3(x * 0.96f, 3.1f, z), 0.10f, 0.085f, 9); }
            pen.Box(new Vector3(0f, 2.98f, 1.25f), new Vector3(3.6f, 0.16f, 0.16f), 0.03f); pen.Box(new Vector3(-1.5f, 3.02f, 0.72f), new Vector3(0.14f, 0.14f, 1.5f), 0.03f); pen.Box(new Vector3(1.5f, 3.02f, 0.72f), new Vector3(0.14f, 0.14f, 1.5f), 0.03f);
            var keep = pen.M; pen.M = Matrix4x4.Translate(new Vector3(0f, 3.78f, 0.75f)); TiledRoof(pen, 4.2f, 1.45f, 0.72f, Rgb(0.30f, 0.42f, 0.52f), Rgb(0.17f, 0.25f, 0.34f)); pen.M = keep;
            return pen;
        });

        /// <summary>Two paper lanterns under the roof of the spring. Their own mesh, so they can be dark until the spring is lit.</summary>
        public static Mesh SpringLamps => Get("SpringLamps", () => { var pen = new MeshPen(); foreach (float x in new[] { -1.18f, 1.18f }) Lantern(pen, new Vector3(x, 2.92f, 0.30f), 0.26f, Rgb(1f, 0.56f, 0.30f)); return pen; });

        public static Mesh SpringWater => Get("SpringWater", () => { var pen = new MeshPen(); pen.Ink(Color.white, 0.65f); int c = pen.Vert(Vector3.zero, Vector3.up); const int seg = 26; int at = pen.V.Count; for (int s = 0; s <= seg; s++) { float a = s / (float)seg * Mathf.PI * 2f; pen.Vert(new Vector3(Mathf.Cos(a) * 0.94f, 0f, Mathf.Sin(a) * 0.80f), Vector3.up); } for (int s = 0; s < seg; s++) pen.Tri(c, at + s, at + s + 1); return pen; });

        // ---------- the moon gate where an instrument teaches a skill ----------
        public static Mesh MoonGate => Get("MoonGate", () =>
        {
            var pen = new MeshPen(); Color lacquer = Rgb(0.34f, 0.10f, 0.16f), gold = Rgb(0.96f, 0.72f, 0.30f), stone = Rgb(0.58f, 0.56f, 0.70f);
            for (int k = 0; k < 3; k++) { pen.Ink(stone * (0.86f + 0.09f * k), 0f, k == 0 ? 0.4f : 0.15f); float w = 4.3f - k * 0.62f; pen.Box(new Vector3(0f, 0.10f + k * 0.19f, 0.5f), new Vector3(w, 0.20f, 2.7f - k * 0.45f), 0.05f); }
            Vector3 mid = new Vector3(0f, 2.28f, 0.75f); List<Vector3> Ring(float r) { var l = new List<Vector3>(); for (int i = 0; i <= 48; i++) { float a = i / 48f * Mathf.PI * 2f; l.Add(mid + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f)); } return l; }
            pen.Ink(lacquer); pen.Tube(Ring(1.62f), _ => 0.17f, 10, null, false, 1.3f); pen.Ink(gold, 0.10f); pen.Tube(Ring(1.43f), _ => 0.045f, 7, null, false); pen.Tube(Ring(1.81f), _ => 0.045f, 7, null, false);
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f; Vector3 p = mid + new Vector3(Mathf.Cos(a) * 1.62f, Mathf.Sin(a) * 1.62f, -0.21f); pen.Ink(gold, 0.15f); pen.Ellipsoid(p, new Vector3(0.09f, 0.09f, 0.05f), 9, 6); }
            // clouds of carved wood at the feet and wings of a roof on top
            pen.Ink(lacquer * 0.8f); foreach (float s in new[] { -1f, 1f }) { pen.Tube(new[] { mid + new Vector3(s * 1.25f, -1.25f, 0f), new Vector3(s * 1.72f, 0.85f, 0.75f), new Vector3(s * 1.80f, 0.55f, 0.75f) }, t => Mathf.Lerp(0.15f, 0.24f, t), 9); pen.Ink(gold, 0.08f); pen.Ellipsoid(new Vector3(s * 1.78f, 0.72f, 0.55f), new Vector3(0.20f, 0.20f, 0.10f), 12, 8); pen.Ink(lacquer * 0.8f); }
            pen.Tube(new[] { mid + new Vector3(-1.5f, 1.98f, 0f), mid + new Vector3(-0.8f, 1.80f, 0f), mid + new Vector3(0f, 1.76f, 0f), mid + new Vector3(0.8f, 1.80f, 0f), mid + new Vector3(1.5f, 1.98f, 0f) }, t => 0.10f + 0.07f * Mathf.Sin(t * Mathf.PI), 9); pen.Ink(gold, 0.12f); foreach (float s in new[] { -1f, 1f }) pen.Ellipsoid(mid + new Vector3(s * 1.52f, 2.0f, 0f), Vector3.one * 0.10f, 9, 7);
            return pen;
        });

        /// <summary>0 bamboo flute with ribbons (Wind Dash), 1 biwa (Spirit Arc), 2 taiko with sticks (Chord Smash).</summary>
        public static Mesh Instrument(int which) => Get($"Instrument_{which}", () =>
        {
            var pen = new MeshPen(); Color gold = Rgb(1f, 0.78f, 0.36f), wood = Rgb(0.72f, 0.42f, 0.22f), dark = Rgb(0.28f, 0.14f, 0.12f);
            if (which == 0)
            {
                pen.M = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -34f)); Color cane = Rgb(0.88f, 0.70f, 0.34f);
                pen.Ink(cane, 0.10f); pen.Rod(new Vector3(-1.0f, 0f, 0f), new Vector3(1.0f, 0f, 0f), 0.105f, 0.125f, 14); pen.Ink(cane * 0.66f); foreach (float x in new[] { -0.92f, -0.42f, 0.12f, 0.62f, 0.96f }) pen.Rod(new Vector3(x, 0f, 0f), new Vector3(x + 0.045f, 0f, 0f), 0.135f, 0.135f, 14);
                pen.Ink(dark * 0.5f); foreach (float x in new[] { -0.70f, -0.24f, -0.06f, 0.28f, 0.46f }) pen.Ellipsoid(new Vector3(x, 0.03f, -0.105f), new Vector3(0.045f, 0.045f, 0.02f), 9, 6);
                pen.M = Matrix4x4.identity; pen.Ink(Rgb(0.80f, 0.14f, 0.16f), 0.08f); for (int i = 0; i < 2; i++) { float s = i * 0.16f - 0.08f; var cord = new List<Vector3>(); for (int k = 0; k <= 12; k++) { float u = k / 12f; cord.Add(new Vector3(0.72f + s * u + Mathf.Sin(u * 3.1f) * 0.05f, -0.52f - u * 0.62f, 0f)); } pen.Tube(cord, t => t > 0.62f ? 0.075f : 0.028f, 7, null, true, 0.3f); }
            }
            else if (which == 1)
            {
                pen.M = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -24f));
                pen.Ellipsoid(new Vector3(0f, -0.42f, 0f), new Vector3(0.56f, 0.66f, 0.20f), 22, 14, d => { var c = d.z < -0.1f ? Rgb(0.92f, 0.66f, 0.38f) : wood * 0.7f; c.a = 0.05f; return c; }); pen.Ink(wood); pen.Rod(new Vector3(0f, 0.05f, 0f), new Vector3(0f, 1.02f, 0f), 0.17f, 0.075f, 10);
                pen.Ink(dark); pen.Rod(new Vector3(0f, 1.0f, 0f), new Vector3(0.05f, 1.22f, 0.26f), 0.075f, 0.05f, 9); for (int i = 0; i < 4; i++) pen.Rod(new Vector3(-0.20f, 1.03f + i * 0.055f, 0.03f + i * 0.06f), new Vector3(0.22f, 1.03f + i * 0.055f, 0.03f + i * 0.06f), 0.025f, 0.025f, 6);
                pen.Box(new Vector3(0f, -0.80f, -0.19f), new Vector3(0.42f, 0.07f, 0.06f), 0.02f); pen.Ink(gold, 0.55f); for (int i = 0; i < 4; i++) { float x = -0.12f + i * 0.08f; pen.Rod(new Vector3(x, -0.78f, -0.235f), new Vector3(x * 0.45f, 1.02f, -0.095f), 0.011f, 0.011f, 5); }
                pen.Ink(dark * 0.6f); foreach (float s in new[] { -1f, 1f }) pen.Ellipsoid(new Vector3(s * 0.29f, -0.30f, -0.17f), new Vector3(0.05f, 0.12f, 0.03f), 9, 6);
            }
            else
            {
                pen.M = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)); pen.Lathe(new[] { new Vector2(0.62f, -0.44f), new Vector2(0.80f, -0.20f), new Vector2(0.85f, 0f), new Vector2(0.80f, 0.20f), new Vector2(0.62f, 0.44f) }, 30, false, _ => Rgb(0.70f, 0.16f, 0.16f));
                foreach (float s in new[] { -1f, 1f }) { pen.Ink(Rgb(1f, 0.94f, 0.82f), 0.12f); pen.Lathe(s > 0 ? new[] { new Vector2(0.62f, 0.45f), new Vector2(0f, 0.47f) } : new[] { new Vector2(0f, -0.47f), new Vector2(0.62f, -0.45f) }, 30); pen.Ink(gold, 0.10f); for (int k = 0; k < 18; k++) { float a = k / 18f * Mathf.PI * 2f; pen.Ellipsoid(new Vector3(Mathf.Cos(a) * 0.68f, s * 0.36f, Mathf.Sin(a) * 0.68f), Vector3.one * 0.042f, 6, 5); } }
                pen.M = Matrix4x4.identity; pen.Ink(gold, 0.35f); for (int k = 0; k < 3; k++) { float a0 = k / 3f * Mathf.PI * 2f; var c = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float a = a0 + i / 10f * 2.0f, r = Mathf.Lerp(0.12f, 0.38f, i / 10f); c.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.475f)); } pen.Tube(c, t => Mathf.Lerp(0.085f, 0.015f, t), 7, null, true, 0.2f); }
                foreach (float s in new[] { -1f, 1f }) { pen.Ink(wood * 1.1f); pen.Rod(new Vector3(-s * 0.72f, -0.72f, -0.60f), new Vector3(s * 0.62f, 0.66f, -0.60f), 0.055f, 0.045f, 9); pen.Ink(Rgb(1f, 0.94f, 0.82f)); pen.Ellipsoid(new Vector3(s * 0.66f, 0.70f, -0.60f), Vector3.one * 0.10f, 10, 7); }
            }
            return pen;
        });

        /// <summary>A light wooden hoop that carries one bell over the song road.</summary>
        public static Mesh BellHoop => Get("BellHoop", () =>
        {
            var pen = new MeshPen(); pen.Ink(Rgb(0.74f, 0.24f, 0.20f)); var arc = new List<Vector3>(); for (int i = 0; i <= 16; i++) { float a = Mathf.PI * i / 16f; arc.Add(new Vector3(Mathf.Cos(a) * 1.05f, Mathf.Sin(a) * 1.0f + 1.25f, 0f)); }
            pen.Tube(arc, _ => 0.085f, 8); foreach (float x in new[] { -1.05f, 1.05f }) { pen.Rod(new Vector3(x, 1.27f, 0f), new Vector3(x, 0f, 0f), 0.085f, 0.11f, 8); pen.Ink(Rgb(0.30f, 0.28f, 0.38f)); pen.Box(new Vector3(x, 0.10f, 0f), new Vector3(0.42f, 0.2f, 0.42f), 0.05f); pen.Ink(Rgb(0.74f, 0.24f, 0.20f)); }
            return pen;
        });

        public static Mesh Raft(float len) => Get($"Raft_{len:F0}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(8);
            for (int i = 0; i < 9; i++)
            {
                float z = -1.75f + i * 0.43f, l = len * R(g, 0.94f, 1.05f), r = R(g, 0.19f, 0.23f), sh = R(g, -0.15f, 0.15f); Color c = Color.Lerp(Rgb(0.50f, 0.34f, 0.18f), Rgb(0.72f, 0.48f, 0.24f), R(g, 0f, 1f));
                var p = new List<Vector3>(); const int n = 30; for (int k = 0; k <= n; k++) p.Add(new Vector3(-l * 0.5f + l * k / n + sh, -r, z));
                pen.Tube(p, t => { int k = Mathf.RoundToInt(t * n); return k % 5 == 0 ? r * 1.13f : r; }, 9, t => { int k = Mathf.RoundToInt(t * n); return k % 5 == 0 ? c * 1.4f : c * (0.85f + 0.2f * (k % 5) / 4f); });
            }
            pen.Ink(Rgb(0.88f, 0.76f, 0.52f)); foreach (float x in new[] { -0.36f, 0f, 0.36f }) for (int k = 0; k < 3; k++) { var rope = new List<Vector3>(); for (int i = 0; i <= 18; i++) rope.Add(new Vector3(x * len + k * 0.12f, 0.03f + 0.03f * Mathf.Abs(Mathf.Sin(i * 1.05f)), Mathf.Lerp(-1.98f, 1.92f, i / 18f))); pen.Tube(rope, _ => 0.055f, 5); }
            return pen;
        });

        public static Mesh Drum => Get("Drum", () =>
        {
            var pen = new MeshPen();
            pen.Lathe(new[] { new Vector2(1.45f, -1.7f), new Vector2(1.72f, -1.15f), new Vector2(1.78f, -0.8f), new Vector2(1.70f, -0.35f), new Vector2(1.52f, -0.02f) }, 26, false, y => MeshPen.Mix(Rgb(0.52f, 0.15f, 0.14f), Rgb(0.84f, 0.28f, 0.20f), (y + 1.7f) / 1.7f));
            pen.Ink(Rgb(0.97f, 0.90f, 0.74f), 0.06f); pen.Lathe(new[] { new Vector2(1.56f, -0.10f), new Vector2(1.55f, 0.04f), new Vector2(1.35f, 0.09f), new Vector2(0f, 0.10f) }, 26);
            pen.Ink(Rgb(0.30f, 0.72f, 0.50f), 0.35f); for (int k = 0; k < 3; k++) { float a = k / 3f * Mathf.PI * 2f; pen.Ellipsoid(new Vector3(Mathf.Cos(a) * 0.42f, 0.105f, Mathf.Sin(a) * 0.42f), new Vector3(0.36f, 0.015f, 0.36f), 14, 4); }
            pen.Ink(Rgb(0.98f, 0.78f, 0.36f), 0.1f); for (int k = 0; k < 20; k++) { float a = k / 20f * Mathf.PI * 2f; pen.Ellipsoid(new Vector3(Mathf.Cos(a) * 1.63f, -0.22f, Mathf.Sin(a) * 1.63f), Vector3.one * 0.09f, 7, 5); }
            pen.Ink(Rgb(0.40f, 0.50f, 0.24f)); foreach (float x in new[] { -1.2f, 1.2f }) foreach (float z in new[] { -0.9f, 0.9f }) pen.Rod(new Vector3(x * 1.25f, -9f, z * 1.2f), new Vector3(x * 0.85f, -1.2f, z * 0.85f), 0.17f, 0.15f, 8);
            return pen;
        });

        public static Mesh Pillow(int style) => Get($"Pillow_{style}", () =>
        {
            var pen = new MeshPen(); Color[] a = { Rgb(0.84f, 0.30f, 0.46f), Rgb(0.32f, 0.36f, 0.78f), Rgb(0.88f, 0.52f, 0.24f), Rgb(0.24f, 0.60f, 0.62f) }, b = { Rgb(0.96f, 0.66f, 0.74f), Rgb(0.62f, 0.68f, 0.94f), Rgb(0.96f, 0.76f, 0.50f), Rgb(0.60f, 0.84f, 0.82f) };
            Color c0 = a[style % 4], c1 = b[style % 4]; int kind = style % 3;
            pen.Ellipsoid(new Vector3(0f, -0.78f, 0f), new Vector3(2.6f, 0.86f, 2.1f), 40, 18, d =>
            {
                float k = kind == 0 ? Mathf.Sin(d.x * 13f) : kind == 1 ? Mathf.Sin(d.x * 10f) * Mathf.Sin(d.z * 10f + d.y * 6f) : Mathf.Sin((d.x + d.z + d.y) * 9f);
                Color c = Color.Lerp(c0, c1, Mathf.SmoothStep(0f, 1f, k * 2f + 0.5f)); c.a = 0f; return c;
            }, 0.42f);
            var seam = new List<Vector3>(); for (int i = 0; i <= 44; i++) { float t = i / 44f * Mathf.PI * 2f; float P(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 0.42f); seam.Add(new Vector3(P(Mathf.Cos(t)) * 2.64f, -0.78f, P(Mathf.Sin(t)) * 2.14f)); }
            pen.Ink(Rgb(1f, 0.95f, 0.88f)); pen.Tube(seam, _ => 0.09f, 7, null, false);
            pen.Ink(Rgb(0.98f, 0.78f, 0.40f), 0.12f); foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) { Vector3 q = new Vector3(x * 2.62f, -0.78f, z * 2.1f); pen.Ellipsoid(q, Vector3.one * 0.17f, 10, 7); pen.Rod(q + Vector3.down * 0.1f, q + new Vector3(x * 0.12f, -0.62f, 0f), 0.06f, 0.15f, 8); }
            return pen;
        });

        // ---------------------------------------------------------------- bells
        public static Mesh TempleBell => Get("TempleBell", () =>
        {
            var pen = new MeshPen(); Color Gold(float y) { var c = MeshPen.Mix(Rgb(0.46f, 0.27f, 0.09f), Rgb(0.92f, 0.66f, 0.22f), (y + 1.3f) / 2.2f); c.a = 0f; return c; }
            pen.Lathe(new[] { new Vector2(0.72f, -1.22f), new Vector2(0.98f, -1.25f), new Vector2(1.02f, -1.10f), new Vector2(0.90f, -0.96f), new Vector2(0.86f, -0.55f), new Vector2(0.90f, -0.50f), new Vector2(0.90f, -0.40f), new Vector2(0.83f, -0.35f), new Vector2(0.78f, 0.25f), new Vector2(0.82f, 0.30f), new Vector2(0.80f, 0.40f), new Vector2(0.66f, 0.66f), new Vector2(0.36f, 0.86f), new Vector2(0f, 0.92f) }, 28, false, Gold);
            pen.Ink(Rgb(1f, 0.86f, 0.44f), 0.12f); for (int k = 0; k < 24; k++) { float a = k / 24f * Mathf.PI * 2f; foreach (float y in new[] { -0.02f, 0.14f }) pen.Ellipsoid(new Vector3(Mathf.Cos(a) * 0.82f, y, Mathf.Sin(a) * 0.82f), Vector3.one * 0.055f, 6, 5); }
            pen.Tube(new[] { new Vector3(-0.24f, 0.84f, 0f), new Vector3(-0.2f, 1.14f, 0f), new Vector3(0f, 1.26f, 0f), new Vector3(0.2f, 1.14f, 0f), new Vector3(0.24f, 0.84f, 0f) }, _ => 0.075f, 8);
            return pen;
        });

        public static Mesh BellFrame(float drop) => Get($"BellFrame_{drop:F0}", () =>
        {
            var pen = new MeshPen(); pen.Ink(Rgb(0.70f, 0.22f, 0.18f)); // top beam at y = 1.45, posts go down
            foreach (float x in new[] { -1.75f, 1.75f }) pen.Rod(new Vector3(x * 1.12f, -drop - 1f, 0.9f), new Vector3(x, 1.5f, 0.9f), 0.17f, 0.14f, 10);
            pen.Box(new Vector3(0f, 1.42f, 0.9f), new Vector3(4.4f, 0.24f, 0.24f), 0.04f); pen.Ink(DarkWood); pen.Box(new Vector3(0f, 1.32f, 0.45f), new Vector3(0.26f, 0.2f, 1.4f), 0.03f);
            var keep = pen.M; pen.M = Matrix4x4.Translate(new Vector3(0f, 2.25f, 0.7f)); TiledRoof(pen, 5.0f, 1.7f, 0.85f, Rgb(0.26f, 0.40f, 0.44f), Rgb(0.15f, 0.24f, 0.28f)); pen.M = keep;
            return pen;
        });

        /// <summary>The gate to the arena. The way through it runs along x, so it is seen from its gable side.</summary>
        public static Mesh ArenaGateFrame => Get("ArenaGateFrame", () =>
        {
            var pen = new MeshPen(); Color red = Rgb(0.80f, 0.23f, 0.17f), black = Rgb(0.17f, 0.13f, 0.16f), stone = Rgb(0.56f, 0.54f, 0.66f);
            pen.Ink(stone); pen.Box(new Vector3(0f, -0.10f, 0.15f), new Vector3(0.75f, 0.30f, 4.9f), 0.05f);
            foreach (float z in new[] { -2.2f, 2.5f })
            {
                pen.Ink(stone); pen.Box(new Vector3(0f, 0.0f, z), new Vector3(0.80f, 0.70f, 0.72f), 0.07f); pen.Ink(red); pen.Rod(new Vector3(0f, 0.2f, z), new Vector3(0f, 5.4f, z), 0.20f, 0.17f, 14);
                pen.Ink(black); pen.Rod(new Vector3(0f, 0.3f, z), new Vector3(0f, 0.95f, z), 0.24f, 0.24f, 14); pen.Ink(Rgb(1f, 0.78f, 0.34f)); pen.Rod(new Vector3(0f, 4.78f, z), new Vector3(0f, 4.88f, z), 0.22f, 0.22f, 14);
                pen.Ink(red); pen.Box(new Vector3(0f, 5.15f, z), new Vector3(1.9f, 0.22f, 0.24f), 0.04f);
            }
            pen.Ink(red); pen.Box(new Vector3(0f, 5.0f, 0.15f), new Vector3(0.28f, 0.34f, 5.5f), 0.04f); pen.Ink(DarkWood); pen.Box(new Vector3(0f, 5.42f, 0.15f), new Vector3(0.24f, 0.26f, 5.9f), 0.04f);
            var keep = pen.M; pen.M = Matrix4x4.TRS(new Vector3(0f, 6.35f, 0.15f), Quaternion.Euler(0f, 90f, 0f), Vector3.one); TiledRoof(pen, 6.4f, 1.75f, 0.85f, Rgb(0.26f, 0.40f, 0.44f), Rgb(0.15f, 0.24f, 0.28f), true); pen.M = keep;
            return pen;
        });

        /// <summary>Half of the gate: planks from its hinge at 0 towards -z, 2.1 wide.</summary>
        public static Mesh ArenaGateLeaf => Get("ArenaGateLeaf", () =>
        {
            var pen = new MeshPen(); const float wide = 2.1f, tall = 4.62f; const int n = 5;
            for (int i = 0; i < n; i++) { pen.Ink(MeshPen.Mix(Wood, DarkWood, 0.15f + 0.28f * (i % 2))); pen.Box(new Vector3(0f, 0.12f + tall * 0.5f, -(i + 0.5f) * wide / n), new Vector3(0.10f, tall, wide / n - 0.025f), 0.012f); }
            foreach (float y in new[] { 0.62f, 2.4f, 4.2f }) { pen.Ink(Rgb(0.20f, 0.17f, 0.22f)); pen.Box(new Vector3(0f, y, -wide * 0.5f), new Vector3(0.15f, 0.22f, wide - 0.04f), 0.02f); pen.Ink(Rgb(1f, 0.78f, 0.34f)); for (int i = 0; i < n; i++) foreach (float s in new[] { -1f, 1f }) pen.Ellipsoid(new Vector3(s * 0.075f, y, -(i + 0.5f) * wide / n), new Vector3(0.035f, 0.055f, 0.055f), 8, 6); }
            return pen;
        });

        /// <summary>Glass wind chime for the bounce bells.</summary>
        public static Mesh WindChime => Get("WindChime", () =>
        {
            var pen = new MeshPen();
            Color Glass(float y) { var c = MeshPen.Mix(Rgb(0.94f, 0.42f, 0.22f), Rgb(1f, 0.78f, 0.40f), (y + 0.5f) / 1.1f); c.a = 0.16f; return c; }
            pen.Lathe(new[] { new Vector2(0.56f, -0.42f), new Vector2(0.66f, -0.44f), new Vector2(0.72f, -0.20f), new Vector2(0.70f, 0.10f), new Vector2(0.54f, 0.40f), new Vector2(0.28f, 0.58f), new Vector2(0f, 0.63f) }, 22, false, Glass);
            pen.Ink(Rgb(0.90f, 0.32f, 0.34f), 0.25f); for (int k = 0; k < 9; k++) { float a = k / 9f * Mathf.PI * 2f; pen.Ellipsoid(new Vector3(Mathf.Cos(a) * 0.70f, 0.02f, Mathf.Sin(a) * 0.70f), new Vector3(0.11f, 0.11f, 0.11f), 8, 6); }
            pen.Ink(Rgb(0.95f, 0.80f, 0.50f)); pen.Rod(new Vector3(0f, -0.95f, 0f), new Vector3(0f, 0.4f, 0f), 0.02f, 0.02f, 5); pen.Ellipsoid(new Vector3(0f, -0.52f, 0f), Vector3.one * 0.13f, 9, 7);
            pen.Ink(Rgb(1f, 0.95f, 0.90f), 0.25f); pen.Box(new Vector3(0f, -1.35f, 0f), new Vector3(0.34f, 0.85f, 0.03f));
            pen.Ink(Rgb(0.80f, 0.60f, 0.40f)); pen.Rod(new Vector3(0f, 0.6f, 0f), new Vector3(0f, 1.0f, 0f), 0.03f, 0.03f, 5);
            return pen;
        });

        // ---------------------------------------------------------------- creatures
        private static Color KittenFur(int i, Vector3 d)
        {
            Color a = new[] { Rgb(0.80f, 0.66f, 0.50f), Rgb(0.82f, 0.46f, 0.20f), Rgb(0.42f, 0.44f, 0.56f) }[i], b = new[] { Rgb(0.52f, 0.34f, 0.24f), Rgb(0.54f, 0.25f, 0.11f), Rgb(0.22f, 0.23f, 0.34f) }[i];
            float s = Mathf.Sin(d.x * 9f + d.y * 2f); return s > 0.55f && d.y > -0.1f ? b : a;
        }

        public static Mesh Kitten(int i, bool awake) => Get($"Kitten_{i}_{awake}", () =>
        {
            var pen = new MeshPen(); Func<Vector3, Color> fur = d => KittenFur(i, d); Color pink = Rgb(0.98f, 0.66f, 0.70f), ink = Rgb(0.12f, 0.10f, 0.14f);
            void Head(Vector3 c, float r, bool open)
            {
                pen.Ellipsoid(c, new Vector3(r * 1.08f, r * 0.94f, r), 18, 12, fur);
                foreach (float s in new[] { -1f, 1f })
                {
                    pen.Ink(KittenFur(i, Vector3.down)); pen.Tube(new[] { c + new Vector3(s * r * 0.55f, r * 0.55f, 0f), c + new Vector3(s * r * 0.80f, r * 1.35f, 0f) }, t => Mathf.Lerp(r * 0.40f, 0.01f, t), 8, null, true, 0.55f);
                    pen.Ink(pink); pen.Tube(new[] { c + new Vector3(s * r * 0.58f, r * 0.62f, -r * 0.14f), c + new Vector3(s * r * 0.77f, r * 1.18f, -r * 0.10f) }, t => Mathf.Lerp(r * 0.22f, 0.01f, t), 7, null, true, 0.5f);
                    pen.Ink(ink);
                    if (open) { pen.Ellipsoid(c + new Vector3(s * r * 0.42f, r * 0.10f, -r * 0.86f), new Vector3(r * 0.19f, r * 0.24f, r * 0.12f), 10, 8); pen.Ink(Color.white, 0.6f); pen.Ellipsoid(c + new Vector3(s * r * 0.42f + r * 0.06f, r * 0.19f, -r * 0.97f), Vector3.one * r * 0.065f, 6, 5); }
                    else pen.Tube(new[] { c + new Vector3(s * r * 0.24f, r * 0.04f, -r * 0.95f), c + new Vector3(s * r * 0.42f, -r * 0.05f, -r * 0.93f), c + new Vector3(s * r * 0.60f, r * 0.04f, -r * 0.84f) }, _ => r * 0.035f, 5);
                }
                pen.Ink(pink); pen.Ellipsoid(c + new Vector3(0f, -r * 0.14f, -r * 0.99f), new Vector3(r * 0.10f, r * 0.07f, r * 0.06f), 8, 6);
                pen.Ink(Rgb(1f, 0.96f, 0.92f)); pen.Ellipsoid(c + new Vector3(0f, -r * 0.34f, -r * 0.78f), new Vector3(r * 0.34f, r * 0.22f, r * 0.22f), 10, 7);
            }
            if (awake)
            {
                pen.Ellipsoid(new Vector3(0f, 0.42f, 0.05f), new Vector3(0.36f, 0.46f, 0.34f), 16, 11, fur); Head(new Vector3(0f, 1.06f, -0.06f), 0.36f, true);
                pen.Ink(Rgb(1f, 0.96f, 0.92f)); pen.Ellipsoid(new Vector3(0f, 0.42f, -0.20f), new Vector3(0.20f, 0.30f, 0.16f), 10, 8); foreach (float s in new[] { -1f, 1f }) pen.Ellipsoid(new Vector3(s * 0.17f, 0.08f, -0.27f), new Vector3(0.12f, 0.09f, 0.17f), 9, 6);
                pen.Ink(KittenFur(i, Vector3.down)); pen.Tube(new[] { new Vector3(0.22f, 0.12f, 0.22f), new Vector3(0.62f, 0.20f, 0.26f), new Vector3(0.76f, 0.58f, 0.22f), new Vector3(0.62f, 0.92f, 0.20f) }, t => Mathf.Lerp(0.10f, 0.07f, t), 8);
                pen.Ink(Rgb(0.90f, 0.26f, 0.28f)); var col = new List<Vector3>(); for (int k = 0; k <= 16; k++) { float a = k / 16f * Mathf.PI * 2f; col.Add(new Vector3(Mathf.Cos(a) * 0.26f, 0.78f, Mathf.Sin(a) * 0.26f - 0.02f)); } pen.Tube(col, _ => 0.045f, 6, null, false); pen.Ink(Rgb(1f, 0.82f, 0.36f), 0.5f); pen.Ellipsoid(new Vector3(0f, 0.72f, -0.32f), Vector3.one * 0.08f, 9, 7);
            }
            else
            {
                pen.Ellipsoid(new Vector3(0.10f, 0.30f, 0.08f), new Vector3(0.66f, 0.36f, 0.46f), 20, 12, fur); Head(new Vector3(-0.42f, 0.30f, -0.22f), 0.31f, false);
                pen.Ink(KittenFur(i, Vector3.down)); pen.Tube(new[] { new Vector3(0.66f, 0.20f, 0.10f), new Vector3(0.62f, 0.13f, -0.34f), new Vector3(0.22f, 0.11f, -0.54f), new Vector3(-0.16f, 0.11f, -0.52f) }, t => Mathf.Lerp(0.13f, 0.08f, t), 8);
            }
            return pen;
        });

        public static Mesh Cushion => Get("Cushion", () => { var pen = new MeshPen(); pen.Ellipsoid(new Vector3(0f, 0.05f, 0f), new Vector3(1.15f, 0.20f, 0.95f), 26, 10, d => Mathf.Sin(d.x * 12f) * Mathf.Sin(d.z * 12f) > 0f ? Rgb(0.60f, 0.42f, 0.78f) : Rgb(0.76f, 0.58f, 0.90f), 0.5f); return pen; });

        /// <summary>Hollow spirit: a cracked white mask in a torn shadow.</summary>
        public static Mesh Spirit => Get("Spirit", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(77); Color dark = Rgb(0.025f, 0.012f, 0.05f), edge = Rgb(0.09f, 0.04f, 0.17f);
            pen.Ellipsoid(new Vector3(-0.5f, 0.1f, 0f), new Vector3(1.5f, 2.3f, 1.1f), 20, 14, d => Color.Lerp(dark, edge, Mathf.Clamp01(d.y)));
            for (int k = 0; k < 26; k++)
            {
                float y = Mathf.Lerp(-2.6f, 2.9f, k / 25f), len = R(g, 3.4f, 9.5f), z = R(g, -0.8f, 0.8f), wv = R(g, 0f, 6f); var p = new List<Vector3>();
                for (int i = 0; i <= 9; i++) { float t = i / 9f; p.Add(new Vector3(-0.7f - len * t, y * (1f + t * 0.35f) + Mathf.Sin(t * 5f + wv) * 0.55f * t, z)); }
                for (int i = 0; i < p.Count; i++) p[i] += new Vector3(0f, 0f, Mathf.Sin(i * 0.9f + k) * 0.3f);
                pen.Tube(p, t => 0.62f * Mathf.Pow(1f - t, 0.75f) * (0.8f + 0.2f * Mathf.Sin(t * 17f + wv)) + 0.01f, 7, t => Color.Lerp(edge, dark, t), false, 0.6f);
            }
            pen.Ink(Rgb(0.95f, 0.92f, 0.96f), 0.10f); pen.Ellipsoid(new Vector3(0.85f, 0.60f, -0.55f), new Vector3(0.66f, 1.18f, 0.62f), 20, 14);
            Color eye = Rgb(0.92f, 0.26f, 0.95f); pen.Ink(Rgb(0.08f, 0.03f, 0.12f)); foreach (float x in new[] { 0.60f, 1.14f }) pen.Tube(new[] { new Vector3(x - 0.17f, x < 1f ? 0.98f : 0.70f, -1.02f), new Vector3(x, 0.80f, -1.12f), new Vector3(x + 0.17f, x < 1f ? 0.70f : 0.98f, -1.02f) }, _ => 0.15f, 8);
            pen.Ink(eye, 1f); foreach (float x in new[] { 0.61f, 1.13f }) pen.Ellipsoid(new Vector3(x, 0.80f, -1.22f), new Vector3(0.13f, 0.09f, 0.09f), 9, 7);
            pen.Ink(Rgb(0.74f, 0.20f, 0.30f), 0.15f); foreach (float x in new[] { 0.60f, 1.14f }) pen.Tube(new[] { new Vector3(x, 0.60f, -1.10f), new Vector3(x + 0.02f, 0.02f, -1.02f) }, t => 0.05f * (1f - t) + 0.01f, 6);
            pen.Ink(Rgb(0.08f, 0.03f, 0.12f)); pen.Tube(new[] { new Vector3(0.62f, 0.10f, -1.06f), new Vector3(0.78f, -0.04f, -1.10f), new Vector3(0.88f, 0.08f, -1.12f), new Vector3(1.00f, -0.04f, -1.10f), new Vector3(1.14f, 0.12f, -1.05f) }, _ => 0.035f, 6);
            return pen;
        });

        public static Mesh Cloud(int seed) => Get($"Cloud_{seed}", () =>
        {
            var pen = new MeshPen(); var g = new System.Random(seed * 17);
            for (int k = 0; k < 9; k++) { float x = R(g, -4.2f, 4.2f), r = R(g, 1.1f, 2.2f) * (1f - Mathf.Abs(x) * 0.12f); pen.Ellipsoid(new Vector3(x, r * 0.42f, R(g, -1f, 1f)), new Vector3(r * 1.35f, r * 0.85f, r), 18, 12, d => Color.Lerp(Rgb(0.66f, 0.60f, 0.88f), Rgb(1f, 0.93f, 0.98f), d.y * 0.5f + 0.55f)); }
            return pen;
        });
    }
}
