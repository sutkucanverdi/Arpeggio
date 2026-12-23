using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Living light left by raiders and crystals. Flies to the cat and becomes currency for the master's lessons.</summary>
    public class EchoOrb : MonoBehaviour
    {
        private static Mesh _mesh;
        private static Material _mat;
        private Vector3 _vel;
        private float _age;
        private int _value;
        private Transform _cat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _mesh = null; _mat = null; }

        public static void Burst(Vector3 at, int total)
        {
            int n = Mathf.Clamp(total / 5, 2, 9);
            for (int i = 0; i < n; i++) Spawn(at, total / n + (i < total % n ? 1 : 0));
        }

        private static void Spawn(Vector3 at, int value)
        {
            if (_mesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere); _mesh = tmp.GetComponent<MeshFilter>().sharedMesh; Destroy(tmp);
                _mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); _mat.SetColor("_BaseColor", new Color(3.0f, 1.55f, 0.42f));
            }
            var go = new GameObject("Echo"); go.transform.position = at; go.transform.localScale = Vector3.one * 0.17f;
            go.AddComponent<MeshFilter>().sharedMesh = _mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = _mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tr = go.AddComponent<TrailRenderer>(); tr.sharedMaterial = _mat; tr.time = 0.24f; tr.startWidth = 0.12f; tr.endWidth = 0f; tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var o = go.AddComponent<EchoOrb>(); o._value = value; float a = Random.Range(0.15f, 0.85f) * Mathf.PI; o._vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Random.Range(4.5f, 8f);
        }

        private void Update()
        {
            float dt = Time.deltaTime; _age += dt;
            if (_cat == null) { var gm = GameManager.Instance; if (gm != null && gm.Player != null) _cat = gm.Player.transform; else return; }
            Vector3 goal = _cat.position + Vector3.up * 1.0f, to = goal - transform.position;
            if (_age < 0.45f) _vel += Vector3.down * 9f * dt;
            else _vel = Vector3.Lerp(_vel, to.normalized * (9f + _age * 9f), 1f - Mathf.Exp(-7f * dt));
            transform.position += _vel * dt;
            if (_age > 0.45f && to.sqrMagnitude < 0.55f || _age > 6f)
            {
                ArpeggioSession.AddEchoes(_value);
                GameManager.Instance?.NotifyStateChanged();
                ArpeggioMusicManager.Instance?.PlayEcho();
                Destroy(gameObject);
            }
        }
    }
}
