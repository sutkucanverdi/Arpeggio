using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Crisp hit-stop, soft luminous particle bursts, and expanding musical sound rings
    /// for Ori-like visual feedback without cluttering the screen.
    /// </summary>
    public class GameFeelManager : MonoBehaviour
    {
        public static GameFeelManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        private Material _sparkMat;
        private Mesh _quadMesh;
        private Coroutine _hitStopRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            _sparkMat = new Material(shader);
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _quadMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
        }

        public void HitStop(float duration = 0.045f)
        {
            if (_hitStopRoutine != null) StopCoroutine(_hitStopRoutine);
            _hitStopRoutine = StartCoroutine(HitStopCo(duration));
        }

        private IEnumerator HitStopCo(float duration)
        {
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
            _hitStopRoutine = null;
        }

        public void SpawnSparkBurst(Vector3 pos, Color color, int count = 12, float speed = 4.5f, float size = 0.14f)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Spark");
                go.transform.position = pos;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _quadMesh;
                var mr = go.AddComponent<MeshRenderer>();
                var mat = new Material(_sparkMat);
                Color hdr = color * 1.8f;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdr);
                else mat.color = hdr;
                mr.material = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);
                Vector3 vel = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) + 0.35f, Random.Range(-0.25f, 0.25f))
                              * Random.Range(speed * 0.55f, speed);
                var p = go.AddComponent<TransientSpark>();
                p.Init(vel, Random.Range(0.28f, 0.52f), size * Random.Range(0.65f, 1.25f), mat);
            }
        }

        public void SpawnSoundRing(Vector3 pos, Color color, float maxRadius = 2.6f, float duration = 0.42f)
        {
            var go = new GameObject("SoundRing");
            go.transform.position = pos;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 32;
            lr.startWidth = 0.10f;
            lr.endWidth = 0.10f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mat = new Material(_sparkMat);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color * 1.6f);
            else mat.color = color * 1.6f;
            lr.material = mat;

            var ring = go.AddComponent<TransientRing>();
            ring.Init(lr, mat, color, maxRadius, duration);
        }
    }

    internal class TransientSpark : MonoBehaviour
    {
        private Vector3 _vel;
        private float _life;
        private float _maxLife;
        private float _baseSize;
        private Material _mat;

        public void Init(Vector3 vel, float life, float size, Material mat)
        {
            _vel = vel;
            _life = life;
            _maxLife = life;
            _baseSize = size;
            _mat = mat;
            transform.localScale = Vector3.one * size;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                if (_mat != null) Destroy(_mat);
                Destroy(gameObject);
                return;
            }
            _vel.y -= 7.5f * dt;
            transform.position += _vel * dt;
            float t = _life / _maxLife;
            transform.localScale = Vector3.one * (_baseSize * t);
        }
    }

    internal class TransientRing : MonoBehaviour
    {
        private LineRenderer _lr;
        private Material _mat;
        private Color _color;
        private float _maxRadius;
        private float _duration;
        private float _elapsed;

        public void Init(LineRenderer lr, Material mat, Color color, float maxRadius, float duration)
        {
            _lr = lr;
            _mat = mat;
            _color = color;
            _maxRadius = maxRadius;
            _duration = duration;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            if (t >= 1f)
            {
                if (_mat != null) Destroy(_mat);
                Destroy(gameObject);
                return;
            }

            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float r = Mathf.Lerp(0.25f, _maxRadius, eased);
            int count = _lr.positionCount;
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * Mathf.PI * 2f;
                _lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }

            float fade = 1f - t;
            _lr.startWidth = 0.12f * fade;
            _lr.endWidth = 0.12f * fade;
            Color c = _color * (1.5f * fade);
            c.a = fade;
            if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
        }
    }
}
