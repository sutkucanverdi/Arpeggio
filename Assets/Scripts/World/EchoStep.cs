using UnityEngine;

namespace Arpeggio
{
    /// <summary>A step made of sound. Only there while the echo that woke it still rings.</summary>
    public class EchoStep : MonoBehaviour
    {
        [SerializeField] private Collider top;
        [SerializeField] private Transform visual;
        [SerializeField] private Renderer face;
        [SerializeField] private Light glow;
        private float _left, _wait, _k; private MaterialPropertyBlock _mpb;

        public bool Solid => top.enabled;
        public void Configure(Collider c, Transform v, Renderer r, Light l) { top = c; visual = v; face = r; glow = l; }
        public void Wake(float seconds, float delay) { _wait = _left > 0f ? 0f : delay; _left = seconds; }
        private void Start() { top.enabled = false; Look(1f); }

        private void Update()
        {
            if (_wait > 0f) { _wait -= Time.deltaTime; return; }
            if (_left > 0f) _left -= Time.deltaTime;
            bool on = _left > 0f; if (top.enabled != on) top.enabled = on;
            _k = Mathf.MoveTowards(_k, on ? 1f : 0f, Time.deltaTime * 5f); Look(on && _left < 1.5f ? 0.5f + 0.5f * Mathf.Cos(_left * 16f) : 1f);
        }

        private void Look(float blink)
        {
            visual.localScale = new Vector3(Mathf.Lerp(0.55f, 1f, _k), Mathf.Lerp(0.12f, 1f, _k), Mathf.Lerp(0.30f, 1f, _k));
            _mpb ??= new MaterialPropertyBlock(); _mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.16f, 0.20f, 0.34f), Color.white * (0.6f + 0.7f * blink), _k)); face.SetPropertyBlock(_mpb); glow.intensity = Mathf.Lerp(0.2f, 1.7f * blink, _k);
        }
    }
}
