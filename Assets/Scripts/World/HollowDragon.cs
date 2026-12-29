using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The body of the hollow dragon. Whoever leads it only says where its head goes; the long scaled body follows
    /// the way the head has taken, with fins, legs and a jaw that opens when it comes near.
    /// </summary>
    public class HollowDragon : MonoBehaviour
    {
        [SerializeField] private Transform head, jaw;
        [SerializeField] private Transform[] legs;
        [SerializeField] private Transform[] shade;
        [SerializeField] private Material hide;

        private const int Rows = 64, Sides = 16, Fins = 34; private const float Length = 17f, Neck = -1.15f;
        private static readonly float[] LegAt = { 2.7f, 2.9f, 8.2f, 8.4f };

        private Mesh _mesh; private GameObject _skin; private Vector3[] _v, _n; private readonly List<Vector3> _trail = new List<Vector3>(); private readonly Vector3[] _mid = new Vector3[Rows]; private float _pitch, _open, _turn; private Vector3 _last;

        public Transform Head => head;
        public void Configure(Transform h, Transform j, Transform[] l, Transform[] s, Material m) { head = h; jaw = j; legs = l; shade = s; hide = m; }

        private static float Girth(float t) => t < 0.16f ? Mathf.Lerp(0.60f, 0.92f, Mathf.SmoothStep(0f, 1f, t / 0.16f)) : 0.92f * Mathf.Pow(1f - (t - 0.16f) / 0.84f, 0.62f) + 0.015f;

        private void Awake() { Build(); Show(false); }
        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (_skin != null) Destroy(_skin); }
        public void Show(bool on) { if (_skin != null) _skin.SetActive(on); head.gameObject.SetActive(on); foreach (var l in legs) l.gameObject.SetActive(on); foreach (var s in shade) s.gameObject.SetActive(on); }
        public bool Shown => _skin != null && _skin.activeSelf;

        private void Build()
        {
            if (_mesh != null) return; int ring = Sides + 1, count = Rows * ring + Fins * 6; _v = new Vector3[count]; _n = new Vector3[count]; var col = new Color[count]; var uv = new Vector2[count]; var grain = new Vector4[count]; var tri = new List<int>();
            Color back = new Color(0.17f, 0.13f, 0.27f), side = new Color(0.060f, 0.052f, 0.110f), belly = new Color(0.34f, 0.27f, 0.36f);
            for (int i = 0; i < Rows; i++) for (int s = 0; s <= Sides; s++)
            {
                int k = i * ring + s; float a = s / (float)Sides * Mathf.PI * 2f, up = Mathf.Cos(a), t = i / (Rows - 1f); var c = up > 0f ? Color.Lerp(side, back, up * up) : Color.Lerp(side, belly, Mathf.Clamp01(-up * 1.7f - 0.7f)); c.a = Mathf.Clamp01(0.9f - 1.1f * Mathf.Abs(up - 0.15f)) * (0.55f + 0.45f * Mathf.Sin(t * 37f)); col[k] = c;
                grain[k] = new Vector4(t * Length * 1.15f, s / (float)Sides * 22f, 0f, 5f); if (i == Rows - 1 || s == Sides) continue; tri.Add(k); tri.Add(k + 1); tri.Add(k + ring); tri.Add(k + 1); tri.Add(k + ring + 1); tri.Add(k + ring);
            }
            for (int f = 0; f < Fins; f++) for (int j = 0; j < 6; j++) { int k = Rows * ring + f * 6 + j; bool tip = j % 3 == 2; var c = tip ? new Color(0.52f, 0.26f, 0.74f) : new Color(0.13f, 0.08f, 0.20f); c.a = tip ? 0.35f : 0.05f; col[k] = c; if (j % 3 == 0) { if (j == 0) { tri.Add(k); tri.Add(k + 1); tri.Add(k + 2); } else { tri.Add(k); tri.Add(k + 2); tri.Add(k + 1); } } }
            _mesh = new Mesh { name = "DragonBody" }; _mesh.MarkDynamic(); _mesh.vertices = _v; _mesh.normals = _n; _mesh.colors = col; _mesh.uv = uv; _mesh.SetUVs(1, grain); _mesh.SetTriangles(tri, 0); _skin = new GameObject("DragonBody"); _skin.transform.SetParent(transform, false); _skin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); _skin.AddComponent<MeshFilter>().sharedMesh = _mesh; _skin.AddComponent<MeshRenderer>().sharedMaterial = hide;
        }

        /// <summary>Puts the whole dragon behind this place, as if it had come from there along a rising line.</summary>
        public void Appear(Vector3 at, Vector3 from)
        {
            _trail.Clear(); Vector3 d = (from - at).normalized; for (int i = 0; i < 120; i++) _trail.Add(at + d * (i * 0.2f)); _last = at; _pitch = Mathf.Atan2(-d.y, -d.x) * Mathf.Rad2Deg; _open = 0f; Show(true);
        }

        /// <summary>open: 0 shut, 1 wide. size: the whole animal.</summary>
        public void Pose(Vector3 at, float open, float dt, float size = 1f)
        {
            Vector3 v = dt > 0f ? (at - _last) / dt : Vector3.right; _last = at; float time = Time.time;
            _pitch = Mathf.Lerp(_pitch, Mathf.Clamp(Mathf.Atan2(v.y, Mathf.Max(2.5f, v.x)) * Mathf.Rad2Deg, -55f, 55f), 1f - Mathf.Exp(-dt * 6f)); _open = Mathf.Lerp(_open, open, 1f - Mathf.Exp(-dt * 12f)); _turn = 17f + Mathf.Sin(time * 1.7f) * 9f; // turned a little towards us, so that its face is seen
            head.position = at; head.rotation = Quaternion.Euler(0f, _turn, _pitch + Mathf.Sin(time * 3.1f) * 3f + _open * 7f); head.localScale = Vector3.one * size; jaw.localRotation = Quaternion.Euler(0f, 0f, -4f - _open * 36f - Mathf.Abs(Mathf.Sin(time * 9f)) * 2.5f);
            Vector3 neck = head.TransformPoint(new Vector3(Neck, 0.02f, 0f)); if (_trail.Count == 0) Appear(at, at + Vector3.left); if ((_trail[0] - neck).sqrMagnitude > 0.04f) _trail.Insert(0, neck); while (_trail.Count > 400) _trail.RemoveAt(_trail.Count - 1); Body(neck, time, size);
        }

        private void Body(Vector3 neck, float time, float size)
        {
            int ring = Sides + 1; float step = Length * size / (Rows - 1), walked = 0f, want = 0f; int at = 0; Vector3 p = neck;
            for (int i = 0; i < Rows; i++)
            {
                want = i * step;
                while (at < _trail.Count) { float d = (_trail[at] - p).magnitude; if (walked + d < want) { walked += d; p = _trail[at]; at++; } else { if (d > 1e-4f) p = Vector3.MoveTowards(p, _trail[at], want - walked); walked = want; break; } }
                if (walked < want) { Vector3 back = _trail.Count > 1 ? (_trail[_trail.Count - 1] - _trail[_trail.Count - 2]).normalized : Vector3.left; p += back * (want - walked); walked = want; }
                float s = i * step / size, loose = Mathf.Clamp01(s / 4.5f); _mid[i] = p + new Vector3(0f, Mathf.Sin(s * 0.78f - time * 4.6f) * 0.62f, Mathf.Cos(s * 0.55f - time * 3.1f) * 0.70f + 0.35f) * (loose * size);
            }
            Vector3 right = Vector3.zero;
            for (int i = 0; i < Rows; i++)
            {
                Vector3 dir = (_mid[Mathf.Max(0, i - 1)] - _mid[Mathf.Min(Rows - 1, i + 1)]).normalized; right = Vector3.Cross(Vector3.up, dir); if (right.sqrMagnitude < 0.01f) right = Vector3.back; right.Normalize(); Vector3 up = Vector3.Cross(dir, right); float r = Girth(i / (Rows - 1f)) * size;
                for (int s = 0; s <= Sides; s++) { float a = s / (float)Sides * Mathf.PI * 2f; Vector3 n = up * Mathf.Cos(a) + right * Mathf.Sin(a); int k = i * ring + s; _n[k] = n; _v[k] = _mid[i] + n * r * (Mathf.Cos(a) < 0f ? 0.88f : 1f); }
            }
            for (int f = 0; f < Fins; f++)
            {
                float t = Mathf.Lerp(0.01f, 0.95f, f / (Fins - 1f)) * (Rows - 1f); int i = Mathf.Min(Rows - 2, (int)t); Vector3 c = Vector3.Lerp(_mid[i], _mid[i + 1], t - i), dir = (_mid[i] - _mid[i + 1]).normalized, side = Vector3.Cross(Vector3.up, dir).normalized, up = Vector3.Cross(dir, side); float r = Girth(t / (Rows - 1f)) * size, h = r * (0.72f + 0.22f * Mathf.Sin(f * 2.3f)); Vector3 foot = c + up * r * 0.92f;
                int k = Rows * ring + f * 6; for (int j = 0; j < 2; j++) { float w = j == 0 ? 1f : -1f; _v[k + j * 3] = foot + dir * r * 0.30f + side * (w * r * 0.10f); _v[k + j * 3 + 1] = foot - dir * r * 0.34f + side * (w * r * 0.10f); _v[k + j * 3 + 2] = foot + up * h - dir * (r * 0.62f); for (int q = 0; q < 3; q++) _n[k + j * 3 + q] = (side * w + up * 0.35f).normalized; }
            }
            _mesh.vertices = _v; _mesh.normals = _n; _mesh.RecalculateBounds();
            for (int l = 0; l < legs.Length; l++)
            {
                float t = LegAt[l] / Length * (Rows - 1f); int i = (int)t; Vector3 c = _mid[i], dir = (_mid[i - 1] - _mid[i + 1]).normalized; float w = l % 2 == 0 ? 1f : -1f, r = Girth(i / (Rows - 1f)) * size, swing = Mathf.Sin(time * 6.2f + l * 1.9f) * 24f;
                legs[l].position = c + new Vector3(0f, -r * 0.35f, -w * r * 0.70f); legs[l].rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg * 0.6f + swing); legs[l].localScale = new Vector3(1f, 1f, w) * (size * (l < 2 ? 1f : 0.82f));
            }
            for (int s = 0; s < shade.Length; s++) { int i = Mathf.Min(Rows - 1, 8 + s * 20); shade[s].position = _mid[i] + new Vector3(-0.4f, 0.1f, 2.2f); }
        }
    }
}
