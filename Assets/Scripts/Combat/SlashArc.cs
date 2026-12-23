using UnityEngine;

namespace Arpeggio
{
    /// <summary>The path of a blade: a crescent of light whose head runs ahead while its tail burns out.</summary>
    public class SlashArc : MonoBehaviour
    {
        private const int N = 34;
        private Mesh _mesh; private Material _mat; private readonly Color[] _colors = new Color[N * 4]; private Color _color; private float _age, _life; private bool _down, _still;
        private float _pulse;

        /// <summary>side: 1 right, -1 left. down: the blade falls instead of rising. squash below 1 lays the arc flatter.</summary>
        public static SlashArc Show(Vector3 center, float side, float radius, Color color, float seconds, bool down, float tilt, float squash = 1f, float width = 0.62f, float span = 176f)
        {
            var a = Make(radius, width, span, squash, color, 2.1f, 0.62f); a._life = seconds; a._down = down;
            a.transform.SetPositionAndRotation(center + Vector3.back * 0.5f, Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f) * Quaternion.Euler(0f, 0f, tilt)); a.Paint(); return a;
        }

        /// <summary>A guard that stands in front of somebody and shimmers.</summary>
        public static SlashArc Guard(Transform owner, float radius, Color color)
        {
            var a = Make(radius, 0.34f, 128f, 1.12f, color, 1.5f, 0.70f); a._still = true; a.name = "Guard"; a.transform.SetParent(owner, false); a.transform.localPosition = new Vector3(0f, 1.25f, -0.35f); a.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); a.Paint(); return a;
        }
        public void Flare() => _pulse = 1f;

        private static SlashArc Make(float radius, float width, float span, float squash, Color color, float boost, float add)
        {
            var go = new GameObject("SlashArc"); var a = go.AddComponent<SlashArc>(); a._color = color; var v = new Vector3[N * 4]; var t = new int[(N - 1) * 18];
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f), ang = Mathf.Lerp(-span * 0.5f, span * 0.5f, u) * Mathf.Deg2Rad, thick = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.8f) * width * radius; var d = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * squash, 0f);
                v[i * 4] = d * (radius - thick); v[i * 4 + 1] = d * (radius - thick * 0.30f); v[i * 4 + 2] = d * radius; v[i * 4 + 3] = d * (radius + 0.10f * radius * Mathf.Sin(u * Mathf.PI));
                if (i == N - 1) break; for (int k = 0; k < 3; k++) { int p = i * 4 + k, q = p + 4, o = (i * 3 + k) * 6; t[o] = p; t[o + 1] = q; t[o + 2] = p + 1; t[o + 3] = p + 1; t[o + 4] = q; t[o + 5] = q + 1; }
            }
            a._mesh = new Mesh { name = "SlashArc", vertices = v, uv = new Vector2[v.Length] }; a._mesh.SetTriangles(t, 0); a._mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = a._mesh; a._mat = GameFeelManager.FxMaterial(null, boost, add); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = a._mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return a;
        }

        private void Update()
        {
            _age += Time.deltaTime; _pulse = Mathf.MoveTowards(_pulse, 0f, Time.deltaTime * 4f);
            if (!_still && _age >= _life) { Destroy(gameObject); return; } Paint();
        }

        private void Paint()
        {
            float k = _still ? 0f : _age / _life, head = 1.12f * (1f - Mathf.Pow(1f - Mathf.Clamp01(k / 0.55f), 2.4f)), fade = 1f - Mathf.Clamp01((k - 0.45f) / 0.55f);
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f), s = _down ? 1f - u : u, a;
                if (_still) a = Mathf.Sin(u * Mathf.PI) * (0.50f + 0.16f * Mathf.Sin(Time.time * 3.2f + u * 9f) + _pulse * 0.9f);
                else a = Mathf.Clamp01((head - s) * 16f) * Mathf.Exp(-Mathf.Max(0f, head - s) * (1.2f + 2.4f * k)) * fade * Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 3f);
                Color body = _color, edge = Color.Lerp(_color, Color.white, _still ? 0.25f + _pulse * 0.6f : 0.75f);
                body.a = 0f; _colors[i * 4] = body; body.a = Mathf.Clamp01(a * 0.55f); _colors[i * 4 + 1] = body; edge.a = Mathf.Clamp01(a); _colors[i * 4 + 2] = edge; body.a = 0f; _colors[i * 4 + 3] = body;
            }
            _mesh.colors = _colors;
        }

        private void OnDestroy() { Destroy(_mesh); Destroy(_mat); }
    }
}
