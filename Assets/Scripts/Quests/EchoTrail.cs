using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Small golden echoes along a way. Whoever follows them plays a rising tune, and each is worth one echo, once.</summary>
    public class EchoTrail : MonoBehaviour
    {
        [SerializeField] private string id; [SerializeField] private Vector2[] at = System.Array.Empty<Vector2>();
        private bool[] _gone; private float[] _pop; private int _left; private float _tuneAt; private int _tune; private Mesh _mesh; private MeshRenderer _view; private static Material _mat; private Bounds _box;
        private readonly List<Vector3> _v = new List<Vector3>(); private readonly List<Vector2> _uv = new List<Vector2>(); private readonly List<Color> _c = new List<Color>(); private readonly List<int> _t = new List<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => _mat = null;
        public int Left => _left;
        public void Configure(string name, params Vector2[] points) { id = name; at = points; }

        private void Start()
        {
            if (_mat == null) _mat = GameFeelManager.FxMaterial(ProceduralUiIcons.SoftGlow.texture, 1.1f, 0.45f); _gone = new bool[at.Length]; _pop = new float[at.Length]; _box = new Bounds(at[0], Vector3.one * 3f);
            for (int i = 0; i < at.Length; i++) { _gone[i] = ArpeggioSession.HasFlag(id + i); _box.Encapsulate(new Bounds(at[i], Vector3.one * 3f)); if (!_gone[i]) _left++; }
            _mesh = new Mesh { name = "Echoes" }; _mesh.MarkDynamic(); gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh; _view = gameObject.AddComponent<MeshRenderer>(); _view.sharedMaterial = _mat; _view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _view.receiveShadows = false;
        }
        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        private void Update()
        {
            var gm = GameManager.Instance; var cat = gm != null ? gm.Player : null; if (cat == null) return; Vector3 p = transform.InverseTransformPoint(cat.transform.position) + Vector3.up * 1.0f; bool near = _left > 0 && _box.SqrDistance(p) < 28f * 28f; if (_view.enabled != near) _view.enabled = near; if (!near) return;
            _v.Clear(); _uv.Clear(); _c.Clear(); _t.Clear(); float t = Time.time;
            for (int i = 0; i < at.Length; i++)
            {
                if (_gone[i]) continue; Vector2 d = new Vector2(p.x - at[i].x, p.y - at[i].y);
                if (_pop[i] <= 0f && d.x * d.x + d.y * d.y * 0.7f < 1.25f && gm.IsGameplayActive) Take(gm, i);
                if (_pop[i] > 0f && (_pop[i] += Time.deltaTime * 5f) > 2f) { _gone[i] = true; _left--; continue; }
                float k = _pop[i] > 0f ? 2f - _pop[i] : 1f, grow = _pop[i] > 0f ? 1f + (_pop[i] - 1f) * 1.3f : 1f + 0.10f * Mathf.Sin(t * 2.6f - i * 0.8f); var c = new Vector3(at[i].x, at[i].y + Mathf.Sin(t * 1.9f - i * 0.7f) * 0.09f, -0.75f); // a slow wave runs along the trail
                Dot(c, 0.42f * grow, new Color(1f, 0.46f, 0.08f, 0.42f * k)); Dot(c, 0.17f * grow, new Color(1f, 0.80f, 0.36f, k)); Dot(c, 0.10f * grow, new Color(1f, 0.97f, 0.84f, k));
            }
            _mesh.Clear(); _mesh.SetVertices(_v); _mesh.SetUVs(0, _uv); _mesh.SetColors(_c); _mesh.SetTriangles(_t, 0); _mesh.bounds = _box;
        }

        private void Take(GameManager gm, int i)
        {
            _pop[i] = 1f; ArpeggioSession.SetFlag(id + i); ArpeggioSession.AddEchoes(1); gm.NotifyStateChanged(); if (Time.time - _tuneAt > 6f) _tune = 0; _tuneAt = Time.time;
            int n = _tune++ % 16; ArpeggioMusicManager.Instance?.PlayRung(n < 9 ? n : 16 - n); // up the scale and down again
            GameFeelManager.Instance?.SpawnSparkBurst(transform.TransformPoint(at[i]), new Color(1f, 0.72f, 0.36f), 4, 2.4f, 0.07f);
        }

        private void Dot(Vector3 c, float r, Color k)
        {
            int n = _v.Count; _v.Add(c + new Vector3(-r, -r)); _v.Add(c + new Vector3(r, -r)); _v.Add(c + new Vector3(r, r)); _v.Add(c + new Vector3(-r, r)); _uv.Add(Vector2.zero); _uv.Add(Vector2.right); _uv.Add(Vector2.one); _uv.Add(Vector2.up); for (int i = 0; i < 4; i++) _c.Add(k); _t.Add(n); _t.Add(n + 2); _t.Add(n + 1); _t.Add(n); _t.Add(n + 3); _t.Add(n + 2);
        }
    }
}
