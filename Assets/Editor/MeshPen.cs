using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>Small helper that draws painted solids into one mesh: vertex color = paint, alpha = glow, uv.x = moss.</summary>
    public class MeshPen
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<Vector4> G = new List<Vector4>(); // place along and across the grain, w = what it is made of
        public readonly List<int> T = new List<int>();

        public Matrix4x4 M = Matrix4x4.identity;
        public Color Paint = Color.white;
        public float Glow;
        public float Moss;
        public float Grain;

        public MeshPen At(Vector3 pos) { M = Matrix4x4.Translate(pos); return this; }
        public MeshPen At(Vector3 pos, Vector3 euler, float scale = 1f) { M = Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one * scale); return this; }
        public MeshPen Home() { M = Matrix4x4.identity; return this; }
        public MeshPen Ink(Color c, float glow = 0f, float moss = 0f) { Paint = c; Glow = glow; Moss = moss; Grain = 0f; return this; }
        // What the last ink is made of. The painted shader draws the grain, the wear and the shine of it.
        public MeshPen Wood() { Grain = 2f; return this; }
        public MeshPen Stone() { Grain = 3f; return this; }
        public MeshPen Lacquer() { Grain = 4f; return this; }
        public MeshPen Scales() { Grain = 5f; return this; }
        public MeshPen Bone() { Grain = 6f; return this; }

        public int Vert(Vector3 p, Vector3 n, Color? c = null, Vector2? uv = null, Vector3? grain = null)
        {
            V.Add(M.MultiplyPoint3x4(p));
            N.Add(M.MultiplyVector(n).normalized);
            var col = c ?? Paint;
            if (c == null) col.a = Glow;
            C.Add(col);
            UV.Add(uv ?? new Vector2(Moss, 0f));
            var q = grain ?? new Vector3(p.y, p.x, p.z); G.Add(new Vector4(q.x, q.y, q.z, Grain));
            return V.Count - 1;
        }

        /// <summary>Adds a triangle facing the way its normals point, whatever order the corners come in.</summary>
        public void Tri(int a, int b, int c)
        {
            var face = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
            if (face.sqrMagnitude < 1e-12f) return;
            T.Add(a);
            if (Vector3.Dot(face, N[a] + N[b] + N[c]) >= 0f) { T.Add(b); T.Add(c); }
            else { T.Add(c); T.Add(b); }
        }

        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            Quad(Vert(a, n), Vert(b, n), Vert(c, n), Vert(d, n));
        }

        public void Box(Vector3 center, Vector3 size, float bevel = 0f)
        {
            Vector3 h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            int lie = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2; float shift = center.x * 3.7f + center.y * 5.3f + center.z * 7.9f; Vector3 Lie(Vector3 q) => new Vector3(q[lie] + shift, q[(lie + 1) % 3] + shift, q[(lie + 2) % 3]);
            for (int axis = 0; axis < 3; axis++)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 n = Vector3.zero; n[axis] = s;
                int u = (axis + 1) % 3, w = (axis + 2) % 3;
                var p = new int[4];
                for (int k = 0; k < 4; k++)
                {
                    Vector3 q = Vector3.zero;
                    float su = k == 0 || k == 3 ? -1f : 1f, sw = k < 2 ? -1f : 1f;
                    q[axis] = s * h[axis]; q[u] = su * (h[u] - b); q[w] = sw * (h[w] - b);
                    Vector3 soft = n;
                    if (b > 0f) { soft[u] = su * 0.35f; soft[w] = sw * 0.35f; }
                    p[k] = Vert(center + q, soft, null, null, Lie(q));
                }
                Quad(p[0], p[1], p[2], p[3]);
            }
            if (b <= 0f) return;
            // Bevel strips along the twelve edges.
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, w = (axis + 2) % 3;
                for (int su = -1; su <= 1; su += 2)
                for (int sw = -1; sw <= 1; sw += 2)
                {
                    Vector3 n = Vector3.zero; n[u] = su; n[w] = sw;
                    var p = new int[4];
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 q = Vector3.zero;
                        q[axis] = (k < 2 ? -1f : 1f) * (h[axis] - b);
                        bool first = k == 0 || k == 3;
                        q[u] = su * (first ? h[u] : h[u] - b);
                        q[w] = sw * (first ? h[w] - b : h[w]);
                        p[k] = Vert(center + q, n, null, null, Lie(q));
                    }
                    Quad(p[0], p[1], p[2], p[3]);
                }
            }
        }

        public void Tube(IList<Vector3> path, Func<float, float> radius, int sides = 8, Func<float, Color> color = null, bool caps = true, float flatZ = 1f)
        {
            int rows = path.Count;
            var start = V.Count;
            Vector3 side = Vector3.zero; float run = path[0].x * 3.1f + path[0].z * 5.7f;
            for (int i = 0; i < rows; i++)
            {
                if (i > 0) run += (path[i] - path[i - 1]).magnitude;
                Vector3 dir = (path[Mathf.Min(rows - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                if (i == 0) side = Vector3.Cross(dir, Mathf.Abs(dir.z) > 0.9f ? Vector3.up : Vector3.forward).normalized;
                else side = Vector3.ProjectOnPlane(side, dir).normalized;
                Vector3 up = Vector3.Cross(dir, side);
                float t = i / (float)(rows - 1);
                float r = radius(t);
                var col = color != null ? color(t) : Paint;
                if (color == null) col.a = Glow;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    Vector3 n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    Vector3 o = n * r; o.z *= flatZ;
                    Vert(path[i] + o, n, col, null, Grain == 5f ? new Vector3(run, s / (float)sides * Mathf.Max(4f, Mathf.Round(r * 14f)), 0f) : new Vector3(run, Mathf.Cos(a) * r + run * 0f, Mathf.Sin(a) * r + path[0].x));
                }
            }
            for (int i = 0; i < rows - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = start + i * (sides + 1) + s;
                Quad(a, a + 1, a + sides + 2, a + sides + 1);
            }
            if (!caps) return;
            for (int e = 0; e < 2; e++)
            {
                int i = e == 0 ? 0 : rows - 1;
                Vector3 n = (e == 0 ? path[0] - path[1] : path[rows - 1] - path[rows - 2]).normalized;
                var col = C[start + i * (sides + 1)];
                int c = Vert(path[i], n, col);
                int first = V.Count;
                for (int s = 0; s <= sides; s++)
                {
                    V.Add(V[start + i * (sides + 1) + s]); N.Add(N[c]); C.Add(col); UV.Add(UV[c]); G.Add(G[start + i * (sides + 1) + s]);
                }
                for (int s = 0; s < sides; s++) Tri(c, first + s, first + s + 1);
            }
        }

        public void Rod(Vector3 a, Vector3 b, float ra, float rb, int sides = 8) => Tube(new[] { a, b }, t => Mathf.Lerp(ra, rb, t), sides);

        public void Ellipsoid(Vector3 center, Vector3 r, int seg = 16, int rings = 10, Func<Vector3, Color> color = null, float square = 1f)
        {
            int start = V.Count;
            float P(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), square);
            for (int i = 0; i <= rings; i++)
            {
                float b = Mathf.PI * (i / (float)rings - 0.5f);
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    Vector3 round = new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a));
                    Vector3 d = new Vector3(P(Mathf.Cos(a)) * Mathf.Cos(b), round.y, P(Mathf.Sin(a)) * Mathf.Cos(b));
                    Vector3 n = new Vector3(round.x / r.x, round.y / r.y, round.z / r.z).normalized;
                    Color? c = null;
                    if (color != null) c = color(d);
                    Vert(center + Vector3.Scale(d, r), n, c);
                }
            }
            for (int i = 0; i < rings; i++)
            for (int s = 0; s < seg; s++)
            {
                int a = start + i * (seg + 1) + s;
                Quad(a, a + 1, a + seg + 2, a + seg + 1);
            }
        }

        /// <summary>Turned shape. profile: x = radius, y = height, from bottom to top.</summary>
        public void Lathe(Vector2[] profile, int seg = 16, bool faceted = false, Func<float, Color> color = null)
        {
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 p = profile[i], q = profile[i + 1];
                Vector2 e = q - p;
                Vector2 n2 = new Vector2(e.y, -e.x).normalized;
                Color? cp = null, cq = null;
                if (color != null) { cp = color(p.y); cq = color(q.y); }
                for (int s = 0; s < seg; s++)
                {
                    float a0 = (s + (faceted ? 0.5f : 0f)) / seg * Mathf.PI * 2f, a1 = (s + 1 + (faceted ? 0.5f : 0f)) / seg * Mathf.PI * 2f;
                    float am = (a0 + a1) * 0.5f;
                    Vector3 Dir(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 Nor(float a) { var d = Dir(faceted ? am : a); return d * n2.x + Vector3.up * n2.y; }
                    Quad(Vert(Dir(a0) * p.x + Vector3.up * p.y, Nor(a0), cp), Vert(Dir(a1) * p.x + Vector3.up * p.y, Nor(a1), cp),
                         Vert(Dir(a1) * q.x + Vector3.up * q.y, Nor(a1), cq), Vert(Dir(a0) * q.x + Vector3.up * q.y, Nor(a0), cq));
                }
            }
        }

        /// <summary>A free skin over a grid of points. Its normals come from its own shape and look away from the middle of each row.</summary>
        public void Skin(Vector3[,] at, Func<int, int, Color> ink = null, Func<int, int, Vector3> grain = null, bool closed = true)
        {
            int rows = at.GetLength(0), cols = at.GetLength(1), start = V.Count;
            for (int i = 0; i < rows; i++)
            {
                Vector3 mid = Vector3.zero; for (int j = 0; j < cols; j++) mid += at[i, j]; mid /= cols;
                for (int j = 0; j < cols; j++)
                {
                    Vector3 along = at[Mathf.Min(rows - 1, i + 1), j] - at[Mathf.Max(0, i - 1), j], across = closed ? at[i, j >= cols - 1 ? 1 : j + 1] - at[i, j <= 0 ? cols - 2 : j - 1] : at[i, Mathf.Min(cols - 1, j + 1)] - at[i, Mathf.Max(0, j - 1)];
                    Vector3 n = Vector3.Cross(along, across); if (n.sqrMagnitude < 1e-10f) n = at[i, j] - mid; if (Vector3.Dot(n, at[i, j] - mid) < 0f) n = -n; if (n.sqrMagnitude < 1e-10f) n = along;
                    Vert(at[i, j], n, ink != null ? ink(i, j) : (Color?)null, null, grain != null ? grain(i, j) : (Vector3?)null);
                }
            }
            for (int i = 0; i < rows - 1; i++) for (int j = 0; j < cols - 1; j++) { int a = start + i * cols + j; Quad(a, a + 1, a + cols + 1, a + cols); }
        }

        /// <summary>A beam with a drawn profile (x = depth, y = height, going round), swept along a path. Its edges stay sharp.</summary>
        public void Beam(IList<Vector3> path, Vector2[] profile, Func<float, float> size = null)
        {
            int rows = path.Count, n = profile.Length; Vector2 mid = Vector2.zero; foreach (var p in profile) mid += p / n;
            Vector3 At(int i, int k) { float s = size != null ? size(i / (float)(rows - 1)) : 1f; return path[i] + new Vector3(0f, profile[k].y * s, profile[k].x * s); }
            for (int k = 0; k < n; k++)
            {
                int l = (k + 1) % n; Vector2 e = profile[l] - profile[k], o = new Vector2(e.y, -e.x).normalized; if (Vector2.Dot(o, (profile[k] + profile[l]) * 0.5f - mid) < 0f) o = -o; int start = V.Count; float run = 0f;
                for (int i = 0; i < rows; i++) { if (i > 0) run += (path[i] - path[i - 1]).magnitude; Vector3 dir = (path[Mathf.Min(rows - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized, up = Vector3.Cross(Vector3.back, dir).normalized; if (up.y < 0f) up = -up; Vector3 nn = up * o.y + Vector3.forward * o.x; Vert(At(i, k), nn, null, null, new Vector3(run, profile[k].x * 1.3f, profile[k].y + k * 0.01f)); Vert(At(i, l), nn, null, null, new Vector3(run, profile[l].x * 1.3f, profile[l].y + k * 0.01f)); }
                for (int i = 0; i < rows - 1; i++) { int a = start + i * 2; Quad(a, a + 1, a + 3, a + 2); }
            }
            for (int e = 0; e < 2; e++) { int i = e == 0 ? 0 : rows - 1; Vector3 nn = (e == 0 ? path[0] - path[1] : path[rows - 1] - path[rows - 2]).normalized, c = Vector3.zero; for (int k = 0; k < n; k++) c += At(i, k) / n; int m = Vert(c, nn); for (int k = 0; k < n; k++) Tri(m, Vert(At(i, k), nn), Vert(At(i, (k + 1) % n), nn)); }
        }

        /// <summary>Leaf card. normal is the direction the crown bulges here, not the card's own facing.</summary>
        public void Card(Vector3 center, float w, float h, Quaternion rot, Vector3 normal, Color low, Color high, float swayLow = 1f, float swayHigh = 1f, bool flip = false)
        {
            Vector3 x = rot * Vector3.right * (w * 0.5f), y = rot * Vector3.up * (h * 0.5f);
            low.a = swayLow; high.a = swayHigh;
            float u0 = flip ? 1f : 0f, u1 = 1f - u0;
            int a = Vert(center - x - y, normal, low, new Vector2(u0, 0f));
            Vert(center + x - y, normal, low, new Vector2(u1, 0f));
            Vert(center + x + y, normal, high, new Vector2(u1, 1f));
            Vert(center - x + y, normal, high, new Vector2(u0, 1f));
            T.AddRange(new[] { a, a + 2, a + 1, a, a + 3, a + 2 });
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, UV); if (G.Count == V.Count && G.Exists(g => g.w > 1f)) m.SetUVs(1, G); m.SetTriangles(T, 0);
            m.RecalculateBounds();
            return m;
        }

        public static Color Rgb(float r, float g, float b) => new Color(r, g, b, 0f);
        public static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));

        public static float Noise(Vector3 p)
        {
            float a = Mathf.PerlinNoise(p.x + 31.7f, p.y + 11.3f), b = Mathf.PerlinNoise(p.y + 5.1f, p.z + 47.9f), c = Mathf.PerlinNoise(p.z + 23.4f, p.x + 71.2f);
            return (a + b + c) / 1.5f - 1f; // about -1..1
        }
    }
}
