using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// What a wind looks like: petals and leaves that it carries along and a few thin wisps of air.
    /// Nothing in it is a sign; the things it moves tell which way it blows. Drawn again every frame, but only the part near the camera.
    /// </summary>
    public class WindSheet : MonoBehaviour
    {
        private const float See = 17f; private const int Bits = 170;
        private static Material _mat;
        private Vector2 _size; private float _dir, _pace, _wake; private Color _leaf, _shade; private Mesh _mesh; private MeshRenderer _view;
        private readonly List<Vector3> _v = new List<Vector3>(); private readonly List<Vector2> _uv = new List<Vector2>(); private readonly List<Color> _c = new List<Color>(); private readonly List<int> _t = new List<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => _mat = null;

        public static WindSheet Make(Transform parent, Vector2 size, float speed, Color tint)
        {
            var go = new GameObject("WindSheet"); go.transform.SetParent(parent, false); var w = go.AddComponent<WindSheet>(); w._size = size; w._dir = Mathf.Sign(speed); w._pace = Mathf.Clamp01(Mathf.Abs(speed) / 15f);
            Color.RGBToHSV(tint, out float h, out float s, out _); w._leaf = Color.HSVToRGB(h, Mathf.Clamp01(s * 0.75f + 0.10f), 1f).linear; w._shade = Color.HSVToRGB(h, Mathf.Clamp01(s * 0.6f + 0.42f), 0.34f).linear; return w; // vertex colors are not converted by themselves
        }

        private void Start()
        {
            if (_mat == null) _mat = GameFeelManager.FxMaterial(Atlas(), 1f, 0.04f);
            _mesh = new Mesh { name = "Wind" }; _mesh.MarkDynamic(); gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh; _view = gameObject.AddComponent<MeshRenderer>(); _view.sharedMaterial = _mat; _view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _view.receiveShadows = false;
        }
        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        // Three pictures side by side: a soft band, a cherry petal with its notch, and a slender bamboo leaf.
        private static Texture2D Atlas()
        {
            const int S = 128; var t = new Texture2D(S * 3, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "WindShapes" }; var px = new Color32[S * 3 * S];
            for (int j = 0; j < S; j++) for (int i = 0; i < S * 3; i++)
            {
                float x = (i % S + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f, a, k = Mathf.Clamp01((y + 0.86f) / 1.72f);
                if (i < S) a = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(y));
                else if (i < S * 2) { float half = 0.66f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.72f)), 0.62f); a = Mathf.Clamp01((half - Mathf.Abs(x)) * 22f) * Mathf.Clamp01((0.80f - 0.26f * Mathf.Clamp01(1f - Mathf.Abs(x) * 4.5f) - y) * 22f); }
                else { float half = 0.25f * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.62f)); a = Mathf.Clamp01((half - Mathf.Abs(x)) * 26f); }
                px[j * S * 3 + i] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ab, Color cd, int cell)
        {
            int n = _v.Count; _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d); _c.Add(ab); _c.Add(ab); _c.Add(cd); _c.Add(cd); float u = cell / 3f, w = 1f / 3f;
            if (cell == 0) { _uv.Add(new Vector2(0.15f, 0f)); _uv.Add(new Vector2(0.15f, 1f)); _uv.Add(new Vector2(0.18f, 1f)); _uv.Add(new Vector2(0.18f, 0f)); }
            else { _uv.Add(new Vector2(u, 0f)); _uv.Add(new Vector2(u + w, 0f)); _uv.Add(new Vector2(u + w, 1f)); _uv.Add(new Vector2(u, 1f)); }
            _t.Add(n); _t.Add(n + 1); _t.Add(n + 2); _t.Add(n); _t.Add(n + 2); _t.Add(n + 3);
        }

        // A soft fall is a way back, not a way on: it stays quiet, most of all at its foot.
        private float End(float y) => Mathf.Clamp01((_dir > 0f ? y + 0.6f : y) / 1.2f) * Mathf.Clamp01((_size.y + 1.8f - y) / 3f) * (_dir > 0f ? 1f : Mathf.Lerp(0.25f, 0.8f, (y - 3f) / 9f));
        // Air is drawn in from the sides at the foot and spills over at the top.
        private float Wide(float y) => _dir > 0f ? 1f + 1.1f * Mathf.Exp(-Mathf.Max(0f, y) / 1.1f) + 0.9f * Mathf.Clamp01((y - _size.y + 2f) / 3.8f) : 1f;
        private static float Rand(int i, float salt) { float v = Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }

        private void LateUpdate()
        {
            var cam = Camera.main; if (cam == null || _mesh == null) return; Vector3 d = cam.transform.position - transform.position; bool near = Mathf.Abs(d.x) < 32f && d.y > -See && d.y < _size.y + See; if (_view.enabled != near) _view.enabled = near; if (!near) return;
            _wake = Mathf.MoveTowards(_wake, 1f, Time.deltaTime * 0.9f); float time = Time.time, w = _size.x, lo = Mathf.Max(-0.5f, d.y - See), hi = Mathf.Min(_size.y + 1.8f, d.y + See); bool up = _dir > 0f; _v.Clear(); _uv.Clear(); _c.Clear(); _t.Clear();

            // a breath of shade, only so that petals and wisps stand out from bright leaves
            if (up) for (float y = lo; y < hi; y += 1.5f) { float y1 = Mathf.Min(hi, y + 1.5f); Color a = _shade, b = _shade; a.a = 0.36f * End(y) * _wake; b.a = 0.36f * End(y1) * _wake; Quad(new Vector3(-w * 0.8f, y, 1.6f), new Vector3(w * 0.8f, y, 1.6f), new Vector3(w * 0.8f, y1, 1.6f), new Vector3(-w * 0.8f, y1, 1.6f), a, b, 0); }

            int wisps = up ? 14 : 2; for (int k = 0; k < wisps; k++) Wisp(k, d.y, time, lo, hi);

            int bits = up ? Bits : Bits / 5;
            for (int i = 0; i < bits; i++)
            {
                float pace = (up ? 5.2f + 5f * Rand(i, 1f) : 1.8f + 1.4f * Rand(i, 1f)) * (0.55f + 0.45f * _pace) * _dir, y = Mathf.Repeat(Rand(i, 2f) * See * 2f + time * pace - d.y + See, See * 2f) + d.y - See; if (y < lo || y > hi) continue;
                float turn = time * (1.1f + 1.3f * Rand(i, 3f)) + Rand(i, 4f) * 6.28f, x = (Mathf.Cos(turn + y * 0.35f) * (0.16f + 0.30f * Rand(i, 5f)) + (Rand(i, 6f) - 0.5f) * 0.26f) * w * Wide(y), z = Mathf.Sin(turn + y * 0.35f) * 1.1f + 0.15f; // they circle as they go
                bool petal = i % 5 < 3; float s = (petal ? 0.18f : 0.34f) * (0.75f + 0.5f * Rand(i, 7f)), spin = time * (2.2f + 3f * Rand(i, 8f)) + i, flip = 0.30f + 0.70f * Mathf.Abs(Mathf.Cos(time * (2.6f + 2f * Rand(i, 9f)) + i * 1.7f)), tilt = petal ? spin : Mathf.Sin(spin) * 0.8f;
                Vector3 r = new Vector3(Mathf.Cos(tilt), Mathf.Sin(tilt), 0f) * s * flip, q = new Vector3(-Mathf.Sin(tilt), Mathf.Cos(tilt), 0f) * s, p = new Vector3(x, y, z);
                Color root = petal ? new Color(0.92f, 0.26f, 0.46f) : _leaf * 0.55f, tip = petal ? new Color(1f, 0.74f, 0.84f) : _leaf; float lit = 0.72f + 0.28f * flip; root *= lit; tip *= lit; root.a = tip.a = End(y) * _wake * (up ? 1f : 0.8f);
                Quad(p - r - q, p + r - q, p + r + q, p - r + q, root, tip, petal ? 1 : 2);
            }
            _mesh.Clear(); _mesh.SetVertices(_v); _mesh.SetUVs(0, _uv); _mesh.SetColors(_c); _mesh.SetTriangles(_t, 0); _mesh.bounds = new Bounds(new Vector3(0f, _size.y * 0.5f, 0f), new Vector3(w * 4f, _size.y + 6f, 6f));
        }

        // One thin line of air, bent like a brush stroke. Every third one curls over at its head.
        private void Wisp(int k, float eye, float time, float lo, float hi)
        {
            const int N = 22; bool curl = k % 3 == 0 && _dir > 0f; float len = 3.4f + 2.6f * Rand(k, 11f), span = See * 2f + len, speed = (6.5f + 3.5f * Rand(k, 12f)) * (0.5f + 0.5f * _pace) * _dir, foot = Mathf.Repeat(Rand(k, 13f) * span + time * speed - eye + See + len, span) + eye - See - len; if (foot > hi || foot + len < lo) return;
            float side = Rand(k, 14f) < 0.5f ? -1f : 1f, x0 = (k % 4 - 1.5f) * 0.24f * _size.x, z = 0.9f - k % 3 * 0.8f, ph = Rand(k, 15f) * 6.28f; Vector3 last = Vector3.zero, knee = Vector3.zero; float la = 0f, lw = 0f;
            for (int i = 0; i <= N; i++)
            {
                float s = i / (float)N, body = curl ? 0.62f : 1f; Vector3 p;
                if (s <= body || !curl) { float y = foot + len * s; p = new Vector3((x0 + Mathf.Sin(y * 0.55f + ph) * 0.13f * _size.x) * Wide(y), y, z); knee = p; }
                else { float a = (s - body) / (1f - body) * 4.4f, r = Mathf.Lerp(0.62f, 0.16f, a / 4.4f); p = knee + new Vector3(side * (0.62f - r * Mathf.Cos(a)), r * Mathf.Sin(a), 0f); }
                float alpha = Mathf.Sin(Mathf.PI * Mathf.Clamp01(s * 0.96f + 0.02f)) * End(p.y) * _wake * (_dir > 0f ? 0.72f : 0.30f), wide = 0.020f + 0.062f * Mathf.Sin(Mathf.PI * s);
                if (i > 0) { Vector3 dir = p - last; var o = new Vector3(-dir.y, dir.x, 0f).normalized; Color c0 = Color.white, c1 = Color.white; c0.a = la; c1.a = alpha; Quad(last - o * lw, last + o * lw, p + o * wide, p - o * wide, c0, c1, 0); }
                last = p; la = alpha; lw = wide;
            }
        }
    }
}
