using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Light on the ground that shows exactly where a blow will land. It fills up while the blow is drawn back,
    /// and whoever stands in it when it is full gets hit. What you see is the whole hit area.
    /// </summary>
    public class DangerMark : MonoBehaviour
    {
        public float MinX { get; private set; }
        public float MaxX { get; private set; }

        private const float Back = 1.7f, Front = -1.55f;
        private Mesh _mesh; private Material _mat; private Color[] _colors; private float[] _t; private Color _color;
        private int _dir; private float _fill, _age, _gone = -1f; private bool _hit;

        /// <summary>dir: 1 or -1 fills from the attacker outwards, 0 closes in from both sides.</summary>
        public static DangerMark Show(float a, float b, int dir, Color color, float height = 0.60f, float near = float.NaN, float rise = 2.5f)
        {
            var m = new GameObject("DangerMark").AddComponent<DangerMark>(); m.Build(Mathf.Min(a, b), Mathf.Max(a, b), dir, color, height, float.IsNaN(near) ? WarlordBossController.FloorY : near, rise); return m;
        }

        /// <summary>Height of the ground below a point, ignoring everybody who stands on it.</summary>
        public static float Ground(float x, float near, float rise = 2.5f)
        {
            float best = float.NegativeInfinity;
            foreach (var h in Physics.RaycastAll(new Vector3(x, near + 7f, 0f), Vector3.down, 22f, ~0, QueryTriggerInteraction.Ignore))
                if (h.point.y > best && h.point.y < near + rise && h.point.y > near - 4f && h.collider.GetComponentInParent<BeastEnemyController>() == null && h.collider.GetComponentInParent<SamuraiCatController>() == null && h.collider.GetComponentInParent<WarlordBossController>() == null) best = h.point.y;
            return float.IsNegativeInfinity(best) ? near : best;
        }

        private void Build(float a, float b, int dir, Color color, float height, float y0, float rise)
        {
            MinX = a; MaxX = b; _dir = dir; _color = color; int n = Mathf.Max(6, Mathf.CeilToInt((b - a) / 0.35f)) + 1;
            var v = new Vector3[n * 3]; _colors = new Color[n * 3]; _t = new float[n]; var tris = new List<int>(); float prev = y0;
            for (int i = 0; i < n; i++)
            {
                _t[i] = i / (n - 1f); if (dir < 0) _t[i] = 1f - _t[i]; // always walks away from the attacker, so that slopes are followed step by step
                float x = Mathf.Lerp(a, b, _t[i]), g = Ground(x, prev, rise), y = g + 0.07f; prev = rise < 2f ? g : y0;
                v[i * 3] = new Vector3(x, y, Back); v[i * 3 + 1] = new Vector3(x, y, Front); v[i * 3 + 2] = new Vector3(x, y + height, Front);
                if (i == 0) continue; int p = (i - 1) * 3, q = i * 3;
                tris.AddRange(new[] { p, q, p + 1, q, q + 1, p + 1, p + 1, q + 1, p + 2, q + 1, q + 2, p + 2 });
            }
            _mesh = new Mesh { name = "DangerMark" }; _mesh.vertices = v; _mesh.uv = new Vector2[v.Length]; _mesh.triangles = tris.ToArray(); _mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh; _mat = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3100 }; _mat.color = Color.white;
            var r = gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = _mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; Paint();
        }

        public void Fill(float u) => _fill = Mathf.Clamp01(u);
        public void Strike() { _hit = true; _gone = 0f; }
        public void Dismiss() { if (_gone < 0f) _gone = 0f; }
        public bool Covers(float x, float slack = 0.2f) => x > MinX + slack && x < MaxX - slack;

        private void Update()
        {
            _age += Time.deltaTime; if (_gone >= 0f && (_gone += Time.deltaTime) > 0.26f) { Destroy(gameObject); return; }
            Paint();
        }

        private void Paint()
        {
            float show = Mathf.Clamp01(_age / 0.10f), fade = _gone < 0f ? 1f : 1f - _gone / 0.26f, width = Mathf.Max(0.1f, MaxX - MinX);
            for (int i = 0; i < _t.Length; i++)
            {
                float t = _t[i], reach = _dir > 0 ? t : _dir < 0 ? 1f - t : 1f - Mathf.Abs(2f * t - 1f);
                float full = Mathf.Clamp01((_fill * 1.04f - reach) * 14f + 0.5f), tip = _fill < 1f ? Mathf.Exp(-Mathf.Abs(reach - _fill) * width * 2.2f) : 0f;
                float edge = Mathf.Exp(-Mathf.Min(t, 1f - t) * width * 3.2f);
                float a = Mathf.Clamp01(0.26f + full * 0.46f + tip * 0.34f + edge * 0.40f); Color c = Color.Lerp(_color, Color.white, tip * 0.22f + edge * 0.10f);
                if (_hit) { c = Color.Lerp(_color, Color.white, fade * 0.32f); a = 0.90f; }
                a *= show * fade; c.a = a * 0.75f; _colors[i * 3] = c; c.a = a * 0.80f; _colors[i * 3 + 1] = c; c.a = 0f; _colors[i * 3 + 2] = c;
            }
            _mesh.colors = _colors;
        }

        private void OnDestroy() { Destroy(_mesh); Destroy(_mat); }
    }
}
