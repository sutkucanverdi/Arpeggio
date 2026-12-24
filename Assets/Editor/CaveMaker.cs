using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Cuts rooms out of solid rock (or wood) and makes real 3D shapes of them: a front face with rounded lips, floors, walls and
    /// ceilings that run into the picture, and a curved back wall. The way the cat walks and what it sees come from the same outline.
    /// </summary>
    public class CaveMaker
    {
        private struct Shape { public Vector2 c, h; public float r, slope; }
        private readonly List<Shape> _air = new List<Shape>(), _solid = new List<Shape>(), _hull = new List<Shape>();
        private readonly List<Rect> _calm = new List<Rect>();
        public readonly List<(Vector2 p, Vector2 n)> Rim = new List<(Vector2, Vector2)>();
        public float Step = 0.5f, Rough = 0.55f, Puff = 0.35f, Relief = 0.45f, Back = 6.4f, SideDepth = 3.4f, Front = -2.7f, Fade = 6f, PuffWide = 3f, BackTone = 1.05f, Grain;
        public System.Func<Vector2, float, Color> Paint; // place, and depth into the rock

        /// <summary>Open space. Its floor is at y0.</summary>
        public CaveMaker Room(float x0, float y0, float x1, float y1, float round = 1.4f) { _air.Add(S(x0, y0, x1, y1, round, 0f)); return this; }
        /// <summary>A passage whose floor runs straight from one height to another.</summary>
        public CaveMaker Slope(float x0, float floor0, float x1, float floor1, float tall) { float k = (floor1 - floor0) / (x1 - x0); var s = S(x0, 0f, x1, tall, 0.6f, k); s.c.y += (floor0 + floor1) * 0.5f; _air.Add(s); return this; }
        /// <summary>Rock left standing inside a room: a ledge, a step, a pillar.</summary>
        public CaveMaker Stone(float x0, float y0, float x1, float y1, float round = 0.5f) { _solid.Add(S(x0, y0, x1, y1, round, 0f)); return this; }
        /// <summary>Outer shape. Without one the rock goes on forever.</summary>
        public CaveMaker Hull(float x0, float y0, float x1, float y1, float round = 1f) { _hull.Add(S(x0, y0, x1, y1, round, 0f)); return this; }
        /// <summary>Keeps a wall straight, for climbing.</summary>
        public CaveMaker Calm(float x0, float y0, float x1, float y1) { _calm.Add(Rect.MinMaxRect(x0, y0, x1, y1)); return this; }

        private static Shape S(float x0, float y0, float x1, float y1, float r, float slope) => new Shape { c = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f), h = new Vector2((x1 - x0) * 0.5f, (y1 - y0) * 0.5f), r = Mathf.Min(r, Mathf.Min(x1 - x0, y1 - y0) * 0.5f), slope = slope };

        private static float Dist(Shape s, Vector2 p)
        {
            p -= s.c; p.y -= p.x * s.slope; Vector2 q = new Vector2(Mathf.Abs(p.x) - s.h.x + s.r, Mathf.Abs(p.y) - s.h.y + s.r);
            float d = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - s.r; return s.slope != 0f ? d / Mathf.Sqrt(1f + s.slope * s.slope) : d;
        }

        /// <summary>On the outer skin of the rock, where nobody ever looks: nothing grows there.</summary>
        public bool Skin(Vector2 p) { if (_hull.Count == 0) return false; float d = float.MaxValue; foreach (var h in _hull) d = Mathf.Min(d, Dist(h, p)); return d > -0.9f; }

        private float Wild(Vector2 p) { foreach (var r in _calm) if (r.Contains(p)) return 0f; return MeshPen.Noise(new Vector3(p.x * 0.42f, p.y * 0.42f, 3.1f)) * 0.7f + MeshPen.Noise(new Vector3(p.x * 1.1f, p.y * 1.1f, 9.4f)) * 0.3f; }

        /// <summary>Metres to the nearest rock: above zero in the open, below zero inside the rock.</summary>
        public float Air(Vector2 p)
        {
            float n = Wild(p) * Rough, best = float.MaxValue;
            foreach (var a in _air)
            {
                float d = Dist(a, p); if (d > 3f && d > best) continue;
                float over = p.y - (a.c.y - a.h.y + (p.x - a.c.x) * a.slope); best = Mathf.Min(best, d + n * Mathf.Clamp01((over - 0.7f) / 1.5f)); // floors stay walkable
            }
            float air = -best;
            foreach (var s in _solid) { float d = Dist(s, p); air = Mathf.Min(air, d + n * 0.6f * Mathf.Clamp01((s.c.y + s.h.y - p.y - 0.4f) / 1.2f)); }
            if (_hull.Count > 0) { float o = float.MaxValue; foreach (var h in _hull) o = Mathf.Min(o, Dist(h, p)); air = Mathf.Max(air, o + n * 0.4f); }
            return air;
        }
        private bool Inside(Vector2 p) { if (_hull.Count == 0) return true; foreach (var h in _hull) if (Dist(h, p) < 0f) return true; return false; }
        private Vector2 Up(Vector2 p) { const float e = 0.18f; var g = new Vector2(Air(p + Vector2.right * e) - Air(p + Vector2.left * e), Air(p + Vector2.up * e) - Air(p + Vector2.down * e)); return g.sqrMagnitude > 1e-6f ? g.normalized : Vector2.up; }

        private readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>(); private readonly List<Color> _c = new List<Color>(); private readonly List<Vector2> _uv = new List<Vector2>(); private readonly List<int> _t = new List<int>();
        private int V(Vector3 p, Vector3 n, Color c, Vector2 uv) { _v.Add(p); _n.Add(n.normalized); c.a = 0f; _c.Add(c); _uv.Add(uv); return _v.Count - 1; }
        private void Tri(int a, int b, int c) { if (a == b || b == c || a == c) return; var f = Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]); if (f.sqrMagnitude < 1e-10f) return; _t.Add(a); if (Vector3.Dot(f, _n[a] + _n[b] + _n[c]) >= 0f) { _t.Add(b); _t.Add(c); } else { _t.Add(c); _t.Add(b); } }

        private Mesh Take(string name)
        {
            var m = new Mesh { name = name }; if (_v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(_v); m.SetNormals(_n); m.SetColors(_c); m.SetUVs(0, _uv); m.SetTriangles(_t, 0); m.RecalculateBounds(); _v.Clear(); _n.Clear(); _c.Clear(); _uv.Clear(); _t.Clear(); return m;
        }

        /// <summary>Builds the outside, the inside and the shape the cat stands on.</summary>
        public (Mesh face, Mesh hollow, Mesh collider) Cut(string name, Rect area)
        {
            int w = Mathf.CeilToInt(area.width / Step), h = Mathf.CeilToInt(area.height / Step); var f = new float[w + 1, h + 1];
            Vector2 At(int x, int y) => new Vector2(area.x + x * Step, area.y + y * Step);
            for (int x = 0; x <= w; x++) for (int y = 0; y <= h; y++) f[x, y] = Air(At(x, y));
            float F(int x, int y) => f[Mathf.Clamp(x, 0, w), Mathf.Clamp(y, 0, h)];

            // ---- the face towards the player
            float FrontZ(Vector2 p, float a) { float d = Mathf.Clamp01((-a - 0.3f) / PuffWide); return Front - Puff * d * (2f - d) - Grain * Mathf.Clamp01(-a) * Mathf.Abs(MeshPen.Noise(new Vector3(p.x * 1.15f + Mathf.Sin(p.y * 0.3f) * 0.5f, p.y * 0.10f, 6f))) - Relief * d * (0.5f + 0.5f * MeshPen.Noise(new Vector3(p.x * 0.55f, p.y * 0.55f, 17f))); }
            int FrontVert(Vector2 p)
            {
                const float e = 0.35f; float a = Air(p); var n = new Vector3((FrontZ(p + Vector2.right * e, Air(p + Vector2.right * e)) - FrontZ(p - Vector2.right * e, Air(p - Vector2.right * e))) / (2f * e), (FrontZ(p + Vector2.up * e, Air(p + Vector2.up * e)) - FrontZ(p - Vector2.up * e, Air(p - Vector2.up * e))) / (2f * e), -1f);
                return V(new Vector3(p.x, p.y, FrontZ(p, a)), n, Paint(p, -a), new Vector2(0f, Mathf.Max(0f, -a - 0.6f) * 4.6f / Fade));
            }
            const float iso = -0.3f; var id = new int[w + 1, h + 1]; for (int x = 0; x <= w; x++) for (int y = 0; y <= h; y++) id[x, y] = -1;
            int Node(int x, int y) { if (id[x, y] < 0) id[x, y] = FrontVert(At(x, y)); return id[x, y]; }
            var ring = new List<int>(); int[] cx = { 0, 1, 1, 0 }, cy = { 0, 0, 1, 1 };
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
            {
                ring.Clear(); int solid = 0; for (int k = 0; k < 4; k++) if (f[x + cx[k], y + cy[k]] < iso) solid++; if (solid == 0) continue;
                for (int k = 0; k < 4; k++)
                {
                    int ax = x + cx[k], ay = y + cy[k], bx = x + cx[(k + 1) % 4], by = y + cy[(k + 1) % 4]; float fa = f[ax, ay], fb = f[bx, by];
                    if (fa < iso) ring.Add(Node(ax, ay)); if (fa < iso != fb < iso) ring.Add(FrontVert(Vector2.Lerp(At(ax, ay), At(bx, by), (iso - fa) / (fb - fa))));
                }
                for (int k = 1; k + 1 < ring.Count; k++) Tri(ring[0], ring[k], ring[k + 1]);
            }
            var face = Take(name + "_Face");

            // ---- floors, walls and ceilings along the outline
            float[] zs = { Front, Front + 0.35f, -1.2f, 0.2f, 1.6f, SideDepth }; var cv = new List<Vector3>(); var ct = new List<int>(); Rim.Clear(); var ends = new List<Vector2>();
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
            {
                ends.Clear(); for (int k = 0; k < 4; k++)
                {
                    int ax = x + cx[k], ay = y + cy[k], bx = x + cx[(k + 1) % 4], by = y + cy[(k + 1) % 4]; float fa = f[ax, ay], fb = f[bx, by]; if (fa < 0f != fb < 0f) ends.Add(Vector2.Lerp(At(ax, ay), At(bx, by), fa / (fa - fb)));
                }
                for (int k = 0; k + 1 < ends.Count; k += 2)
                {
                    Vector2 a = ends[k], b = ends[k + 1]; if ((a - b).sqrMagnitude < 1e-6f) continue; Vector2 na = Up(a), nb = Up(b); Rim.Add(((a + b) * 0.5f, ((na + nb) * 0.5f).normalized));
                    int Put(Vector2 p, Vector2 n, int z)
                    {
                        float bulge = z >= 4 ? 0.22f * MeshPen.Noise(new Vector3(p.x * 0.7f, p.y * 0.7f, zs[z])) : 0f; Vector2 q = p - n * (z == 0 ? 0.50f : 0f) + n * bulge; float moss = n.y > 0.4f ? (Mathf.Abs(zs[z]) < 1f ? 0.80f : 1f) : n.y > -0.3f ? 0.30f : 0f;
                        return V(new Vector3(q.x, q.y, zs[z]), new Vector3(n.x, n.y, z == 0 ? -0.9f : z == zs.Length - 1 ? -0.4f : 0f), Paint(p, 0f), new Vector2(moss, 0f));
                    }
                    int pa = Put(a, na, 0), pb = Put(b, nb, 0); for (int z = 1; z < zs.Length; z++) { int qa = Put(a, na, z), qb = Put(b, nb, z); Tri(pa, pb, qb); Tri(pa, qb, qa); pa = qa; pb = qb; }
                    // The same outline as a solid, facing the open side
                    int i = cv.Count; cv.Add(new Vector3(a.x, a.y, -2f)); cv.Add(new Vector3(b.x, b.y, -2f)); cv.Add(new Vector3(b.x, b.y, 2f)); cv.Add(new Vector3(a.x, a.y, 2f)); Vector2 nn = na + nb;
                    bool turn = Vector3.Dot(Vector3.Cross(cv[i + 1] - cv[i], cv[i + 2] - cv[i]), new Vector3(nn.x, nn.y, 0f)) < 0f; ct.AddRange(turn ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                }
            }
            // ---- the back wall, hollowed out behind every room
            float BackZ(Vector2 p, float a) => Mathf.Lerp(SideDepth - 0.7f, Back, Mathf.SmoothStep(0f, 1f, a / 3.4f)) - (0.5f + 0.5f * MeshPen.Noise(new Vector3(p.x * 0.36f, p.y * 0.36f, 40f))) * 1.3f * Mathf.Clamp01(a);
            for (int x = 0; x <= w; x++) for (int y = 0; y <= h; y++) id[x, y] = -1;
            int BackNode(int x, int y)
            {
                if (id[x, y] >= 0) return id[x, y]; Vector2 p = At(x, y); float a = f[x, y];
                float dx = (BackZ(p + Vector2.right * Step, F(x + 1, y)) - BackZ(p - Vector2.right * Step, F(x - 1, y))) / (2f * Step), dy = (BackZ(p + Vector2.up * Step, F(x, y + 1)) - BackZ(p - Vector2.up * Step, F(x, y - 1))) / (2f * Step); var n = new Vector3(dx, dy, -1f);
                return id[x, y] = V(new Vector3(p.x, p.y, BackZ(p, a)), n, Paint(p, 0f) * Mathf.Lerp(1.15f, BackTone, a / 4f), Vector2.zero);
            }
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
            {
                if (Mathf.Max(Mathf.Max(f[x, y], f[x + 1, y]), Mathf.Max(f[x, y + 1], f[x + 1, y + 1])) < -0.6f || !Inside(At(x, y)) || !Inside(At(x + 1, y + 1))) continue;
                int a = BackNode(x, y), b = BackNode(x + 1, y), c = BackNode(x + 1, y + 1), d = BackNode(x, y + 1); Tri(a, b, c); Tri(a, c, d);
            }
            var hollow = Take(name + "_Hollow"); var col = new Mesh { name = name + "_Col" }; if (cv.Count > 65000) col.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; col.SetVertices(cv); col.SetTriangles(ct, 0); col.RecalculateNormals(); col.RecalculateBounds(); return (face, hollow, col);
        }
    }
}
