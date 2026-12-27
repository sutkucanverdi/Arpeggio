using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Tells the water which boats ride on it and where something just fell in, so it can draw their rings.</summary>
    public class WaterTouch : MonoBehaviour
    {
        private const int Most = 8;
        private static readonly int _id = Shader.PropertyToID("_ArpFloats");
        private static readonly Vector4[] _send = new Vector4[Most];
        private static readonly List<Transform> _boats = new List<Transform>();
        private static readonly List<(Vector3 at, float born, float force)> _drops = new List<(Vector3, float, float)>();
        private static WaterTouch _self;
        private static readonly int _lakeId = Shader.PropertyToID("_ArpLake");
        private readonly List<Bounds> _lakes = new List<Bounds>();
        private float _look; private int _scene = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            _boats.Clear(); _drops.Clear(); if (_self != null) return;
            _self = new GameObject("_WaterTouch").AddComponent<WaterTouch>(); DontDestroyOnLoad(_self.gameObject);
        }

        /// <summary>Something fell into the water or landed on a boat here.</summary>
        public static void Drop(Vector3 at, float force) { if (_drops.Count > 6) _drops.RemoveAt(0); _drops.Add((at, Time.time, force)); }

        private void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return; float x = cam.transform.position.x;
            if (Time.unscaledTime > _look)
            {
                _look = Time.unscaledTime + 1f; _boats.Clear();
                foreach (var b in FindObjectsByType<SwayingBoat>()) if (Mathf.Abs(b.transform.position.x - x) < 45f) _boats.Add(b.transform);
            }
            int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle.GetHashCode();
            if (scene != _scene) { _scene = scene; _lakes.Clear(); foreach (var r in FindObjectsByType<MeshRenderer>()) if (r.name == "Water") _lakes.Add(r.bounds); }
            Vector4 lake = Vector4.zero; float near = 60f;
            foreach (var b in _lakes) { float d = Mathf.Max(b.min.x - x, x - b.max.x); if (d < near) { near = d; lake = new Vector4(b.min.x + 9f, b.max.x - 9f, b.max.y, 1f); } }
            Shader.SetGlobalVector(_lakeId, lake);
            _boats.RemoveAll(b => b == null); _boats.Sort((a, b) => Weight(a, x).CompareTo(Weight(b, x)));
            int n = 0; _drops.RemoveAll(d => Time.time - d.born > 2.6f || Time.time < d.born);
            for (int i = _drops.Count - 1; i >= 0 && n < 3; i--)
            {
                float age = Time.time - _drops[i].born; _send[n++] = new Vector4(_drops[i].at.x, _drops[i].at.z, 0.35f + age * 1.9f, _drops[i].force * Mathf.Pow(1f - age / 2.6f, 1.5f));
            }
            for (int i = 0; i < _boats.Count && n < Most; i++) { var p = _boats[i].position; _send[n++] = new Vector4(p.x, p.z, 3.3f * _boats[i].lossyScale.x, 1f); }
            for (; n < Most; n++) _send[n] = Vector4.zero;
            Shader.SetGlobalVectorArray(_id, _send);
        }

        private static float Weight(Transform b, float x) => Mathf.Abs(b.position.x - x) + b.position.z * 0.8f;
    }
}
