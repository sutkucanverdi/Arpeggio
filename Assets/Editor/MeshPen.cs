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
        public readonly List<int> T = new List<int>();

        public Matrix4x4 M = Matrix4x4.identity;
        public Color Paint = Color.white;
        public float Glow;
        public float Moss;

        public MeshPen At(Vector3 pos) { M = Matrix4x4.Translate(pos); return this; }
        public MeshPen At(Vector3 pos, Vector3 euler, float scale = 1f) { M = Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one * scale); return this; }
        public MeshPen Home() { M = Matrix4x4.identity; return this; }
        public MeshPen Ink(Color c, float glow = 0f, float moss = 0f) { Paint = c; Glow = glow; Moss = moss; return this; }

        public int Vert(Vector3 p, Vector3 n, Color? c = null, Vector2? uv = null)
        {
            V.Add(M.MultiplyPoint3x4(p));
            N.Add(M.MultiplyVector(n).normalized);
            var col = c ?? Paint;
            if (c == null) col.a = Glow;
            C.Add(col);
            UV.Add(uv ?? new Vector2(Moss, 0f));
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
                    p[k] = Vert(center + q, soft);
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
                        p[k] = Vert(center + q, n);
                    }
                    Quad(p[0], p[1], p[2], p[3]);
                }
            }
        }

        public void Tube(IList<Vector3> path, Func<float, float> radius, int sides = 8, Func<float, Color> color = null, bool caps = true, float flatZ = 1f)
        {
            int rows = path.Count;
            var start = V.Count;
            Vector3 side = Vector3.zero;
            for (int i = 0; i < rows; i++)
            {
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
                    Vert(path[i] + o, n, col);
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
                    V.Add(V[start + i * (sides + 1) + s]); N.Add(N[c]); C.Add(col); UV.Add(UV[c]);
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
            m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, UV); m.SetTriangles(T, 0);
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
