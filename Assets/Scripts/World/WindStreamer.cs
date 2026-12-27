using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Two strips of cloth tied to a pole. The wind they hang in pulls them its way, so they can be read from afar.</summary>
    public class WindStreamer : MonoBehaviour
    {
        [SerializeField] private Material cloth; [SerializeField] private Vector3 knot; [SerializeField] private float length = 2.6f;
        private Mesh _mesh; private readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>(); private readonly List<Color> _c = new List<Color>(); private readonly List<int> _t = new List<int>();
        public void Configure(Material m, Vector3 tie, float len) { cloth = m; knot = tie; length = len; }

        private void Start()
        {
            var g = new GameObject("Cloth"); g.transform.SetParent(transform, false); g.transform.localPosition = knot; _mesh = new Mesh { name = "Cloth" }; _mesh.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = _mesh; g.AddComponent<MeshRenderer>().sharedMaterial = cloth;
        }
        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        private void LateUpdate()
        {
            var cam = Camera.main; if (cam == null || _mesh == null) return; Vector3 d = cam.transform.position - transform.position; if (Mathf.Abs(d.x) > 26f || Mathf.Abs(d.y) > 20f) return;
            _v.Clear(); _n.Clear(); _c.Clear(); _t.Clear(); Strip(0, length, new Color(0.86f, 0.12f, 0.14f), 0f, 0.17f); Strip(1, length * 0.74f, new Color(0.98f, 0.92f, 0.82f), 0.12f, 0.13f);
            _mesh.Clear(); _mesh.SetVertices(_v); _mesh.SetNormals(_n); _mesh.SetColors(_c); _mesh.SetTriangles(_t, 0); _mesh.RecalculateBounds();
        }

        private void Strip(int k, float len, Color dye, float z, float wide)
        {
            const int N = 18; Color ink = dye; ink.a = 0.12f; float time = Time.time, step = len / N; var p = new Vector3(0f, 0f, z); // alpha is glow in this material
            for (int i = 0; i <= N; i++)
            {
                float s = i / (float)N, a = (Mathf.Sin(time * 8.2f - i * 0.62f + k * 1.9f) * 0.62f + Mathf.Sin(time * 3.1f - i * 0.3f + k) * 0.28f) * Mathf.Clamp01(s * 2.4f) + (k == 0 ? 0.16f : -0.20f), twist = Mathf.Sin(time * 5.3f - i * 0.5f + k * 2f) * 0.9f * s;
                Vector3 dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f), side = new Vector3(dir.y, -dir.x, 0f) * Mathf.Cos(twist) + Vector3.forward * Mathf.Sin(twist), n = Vector3.Cross(side, dir).normalized; float half = wide * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(s * 4f)); if (n.z > 0f) n = -n;
                for (float face = 1f; face > -2f; face -= 2f) { _v.Add(p - side * half + n * 0.006f * face); _v.Add(p + side * half + n * 0.006f * face); _n.Add(n * face); _n.Add(n * face); _c.Add(ink); _c.Add(ink); }
                if (i > 0) { int o = (i - 1) * 4 + _base; Both(o, o + 1, o + 5, o + 4); Both(o + 2, o + 3, o + 7, o + 6); }
                p += dir * step;
            }
            _base = _v.Count; if (k == 1) _base = 0;
        }
        private int _base;
        private void Both(int a, int b, int c, int d) { Vector3 f = Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]); if (Vector3.Dot(f, _n[a]) >= 0f) { _t.Add(a); _t.Add(b); _t.Add(c); _t.Add(a); _t.Add(c); _t.Add(d); } else { _t.Add(a); _t.Add(c); _t.Add(b); _t.Add(a); _t.Add(d); _t.Add(c); } }
    }
}
