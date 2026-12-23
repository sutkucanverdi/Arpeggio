using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Digital clay. Soft shapes melt into each other and come out as one smooth painted mesh.
    /// Used for everything alive: bodies, heads, clothes.
    /// </summary>
    public class Sculpt
    {
        private struct Blob
        {
            public int type;              // 0 ellipsoid, 1 limb (round cone), 2 rounded box
            public Vector3 a, b, r;
            public Quaternion inv;
            public float ra, rb, blend;
            public bool carve;
            public Color color;
            public Func<Vector3, Color, Color> paint;
        }

        private readonly List<Blob> _blobs = new List<Blob>();

        public Sculpt Ball(Vector3 c, Vector3 radii, Color col, float blend = 0.05f, Vector3 euler = default, Func<Vector3, Color, Color> paint = null)
        {
            _blobs.Add(new Blob { type = 0, a = c, r = radii, inv = Quaternion.Inverse(Quaternion.Euler(euler)), color = col, blend = blend, paint = paint });
            return this;
        }

        public Sculpt Limb(Vector3 a, Vector3 b, float ra, float rb, Color col, float blend = 0.05f, Func<Vector3, Color, Color> paint = null)
        {
            _blobs.Add(new Blob { type = 1, a = a, b = b, ra = ra, rb = rb, color = col, blend = blend, paint = paint });
            return this;
        }

        public Sculpt Box(Vector3 c, Vector3 half, float round, Color col, float blend = 0.03f, Vector3 euler = default, Func<Vector3, Color, Color> paint = null)
        {
            _blobs.Add(new Blob { type = 2, a = c, r = half, ra = round, inv = Quaternion.Inverse(Quaternion.Euler(euler)), color = col, blend = blend, paint = paint });
            return this;
        }

        public Sculpt Carve(Vector3 c, Vector3 radii, float blend = 0.03f, Vector3 euler = default)
        {
            _blobs.Add(new Blob { type = 0, a = c, r = radii, inv = Quaternion.Inverse(Quaternion.Euler(euler)), blend = blend, carve = true });
            return this;
        }

        private static float Distance(in Blob s, Vector3 p)
        {
            if (s.type == 1)
            {
                Vector3 ab = s.b - s.a;
                float t = Mathf.Clamp01(Vector3.Dot(p - s.a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                return (p - (s.a + ab * t)).magnitude - Mathf.Lerp(s.ra, s.rb, t);
            }
            Vector3 q = s.inv * (p - s.a);
            if (s.type == 2)
            {
                Vector3 d = new Vector3(Mathf.Abs(q.x) - s.r.x + s.ra, Mathf.Abs(q.y) - s.r.y + s.ra, Mathf.Abs(q.z) - s.r.z + s.ra);
                return new Vector3(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f), Mathf.Max(d.z, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, Mathf.Max(d.y, d.z)), 0f) - s.ra;
            }
            Vector3 k = new Vector3(q.x / s.r.x, q.y / s.r.y, q.z / s.r.z);
            float k0 = k.magnitude;
            if (k0 < 1e-4f) return -Mathf.Min(s.r.x, Mathf.Min(s.r.y, s.r.z));
            float k1 = new Vector3(k.x / s.r.x, k.y / s.r.y, k.z / s.r.z).magnitude;
            return k0 * (k0 - 1f) / k1;
        }

        private float Field(Vector3 p)
        {
            float d = 1e3f;
            foreach (var s in _blobs)
            {
                float e = Distance(s, p);
                if (s.carve)
                {
                    float h = Mathf.Max(s.blend - Mathf.Abs(-e - d), 0f) / Mathf.Max(1e-5f, s.blend);
                    d = Mathf.Max(d, -e) + h * h * s.blend * 0.25f;
                }
                else
                {
                    float h = Mathf.Max(s.blend - Mathf.Abs(e - d), 0f) / Mathf.Max(1e-5f, s.blend);
                    d = Mathf.Min(d, e) - h * h * s.blend * 0.25f;
                }
            }
            return d;
        }

        private Color Shade(Vector3 p)
        {
            float d = 1e3f; Color c = Color.white;
            foreach (var s in _blobs)
            {
                if (s.carve) continue;
                float e = Distance(s, p);
                float w = Mathf.Clamp01(0.5f + 0.5f * (d - e) / 0.012f); // crisp paint even where shapes melt
                if (w > 0f)
                {
                    Color own = s.paint != null ? s.paint(p, s.color) : s.color;
                    c = Color.Lerp(c, own, w);
                }
                d = Mathf.Min(d, e);
            }
            return c;
        }

        private Vector3 Normal(Vector3 p)
        {
            const float h = 0.004f;
            var n = new Vector3(Field(p + new Vector3(h, 0f, 0f)) - Field(p - new Vector3(h, 0f, 0f)), Field(p + new Vector3(0f, h, 0f)) - Field(p - new Vector3(0f, h, 0f)), Field(p + new Vector3(0f, 0f, h)) - Field(p - new Vector3(0f, 0f, h)));
            return n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
        }

        /// <summary>Turns the clay into triangles (surface nets) and adds them to the pen. Paint alpha becomes glow.</summary>
        public void Into(MeshPen pen, float cell = 0.02f)
        {
            if (_blobs.Count == 0) return;
            Vector3 lo = Vector3.one * 1e3f, hi = -lo;
            foreach (var s in _blobs)
            {
                if (s.carve) continue;
                float r = s.type == 1 ? Mathf.Max(s.ra, s.rb) : s.r.magnitude;
                Vector3 b = s.type == 1 ? s.b : s.a, e = Vector3.one * (r + s.blend * 0.3f);
                lo = Vector3.Min(lo, Vector3.Min(s.a, b) - e); hi = Vector3.Max(hi, Vector3.Max(s.a, b) + e);
            }
            lo -= Vector3.one * cell * 1.5f; hi += Vector3.one * cell * 1.5f;
            int nx = Mathf.CeilToInt((hi.x - lo.x) / cell) + 1, ny = Mathf.CeilToInt((hi.y - lo.y) / cell) + 1, nz = Mathf.CeilToInt((hi.z - lo.z) / cell) + 1;
            var f = new float[nx * ny * nz];
            System.Threading.Tasks.Parallel.For(0, nz, z => { for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) f[x + nx * (y + ny * z)] = Field(lo + new Vector3(x, y, z) * cell); });
            var id = new int[f.Length];
            for (int i = 0; i < id.Length; i++) id[i] = -1;
            int At(int x, int y, int z) => x + nx * (y + ny * z);

            var corner = new Vector3Int[8]; for (int i = 0; i < 8; i++) corner[i] = new Vector3Int(i & 1, (i >> 1) & 1, (i >> 2) & 1);
            for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
            {
                int inside = 0; for (int i = 0; i < 8; i++) if (f[At(x + corner[i].x, y + corner[i].y, z + corner[i].z)] < 0f) inside++;
                if (inside == 0 || inside == 8) continue;
                Vector3 sum = Vector3.zero; int n = 0;
                for (int i = 0; i < 8; i++) for (int axis = 0; axis < 3; axis++)
                {
                    int j = i | (1 << axis); if (j == i) continue;
                    float a = f[At(x + corner[i].x, y + corner[i].y, z + corner[i].z)], b = f[At(x + corner[j].x, y + corner[j].y, z + corner[j].z)];
                    if (a < 0f == b < 0f) continue;
                    sum += Vector3.Lerp(corner[i], corner[j], a / (a - b)); n++;
                }
                Vector3 p = lo + (new Vector3(x, y, z) + sum / n) * cell;
                Vector3 nor = Normal(p); p -= nor * Mathf.Clamp(Field(p), -cell, cell); // settle exactly on the surface
                id[At(x, y, z)] = pen.Vert(p, Normal(p), Shade(p), Vector2.zero);
            }
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
            {
                bool s = f[At(x, y, z)] < 0f;
                if (s != f[At(x + 1, y, z)] < 0f) Join(pen, id[At(x, y - 1, z - 1)], id[At(x, y, z - 1)], id[At(x, y, z)], id[At(x, y - 1, z)]);
                if (s != f[At(x, y + 1, z)] < 0f) Join(pen, id[At(x - 1, y, z - 1)], id[At(x, y, z - 1)], id[At(x, y, z)], id[At(x - 1, y, z)]);
                if (s != f[At(x, y, z + 1)] < 0f) Join(pen, id[At(x - 1, y - 1, z)], id[At(x, y - 1, z)], id[At(x, y, z)], id[At(x - 1, y, z)]);
            }
        }

        private static void Join(MeshPen pen, int a, int b, int c, int d)
        {
            if (a >= 0 && b >= 0 && c >= 0 && d >= 0) pen.Quad(a, b, c, d);
        }
    }
}
