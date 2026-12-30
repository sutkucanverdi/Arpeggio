using UnityEngine;

namespace Arpeggio
{
    /// <summary>Two groups of steps that take turns with the lullaby: each stands for four beats, blinks on the last one, then rests while the other group plays.</summary>
    public class BeatPlatform : MonoBehaviour
    {
        private const float Beat = 0.75f;
        [SerializeField] private int group;
        [SerializeField] private Collider top;
        [SerializeField] private Transform visual;
        [SerializeField] private Renderer face;
        [SerializeField] private Light glow;
        private const float Grace = 0.7f; private static float _stoodStill = -9f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => _stoodStill = -9f;
        private float _k = -1f; private MaterialPropertyBlock _mpb; private bool _on;

        public bool Solid => _on;
        public void Configure(int g, Collider c, Transform v, Renderer r, Light l) { group = g; top = c; visual = v; face = r; glow = l; }

        /// <summary>Seconds this group still stands (positive) or still rests (negative).</summary>
        public static float Left(int g)
        {
            var m = ArpeggioMusicManager.Instance; float t = m != null ? m.SongSeconds : Time.time; float at = Mathf.Repeat(t / Beat + (g == 0 ? 0f : 4f), 8f);
            return at < 4f ? (4f - at) * Beat : -(8f - at) * Beat;
        }
        public float Remaining => Left(group);

        private void Update()
        {
            float left = Left(group); bool on = left > 0f || left > -0.10f; // a breath early, so nobody falls through a step that is already lit
            // The song plays on behind a menu or the map. A step that is there stays there, and a moment longer, so that nobody comes back into the air.
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) _stoodStill = Time.unscaledTime; if (!on && _on && Time.unscaledTime - _stoodStill < Grace) on = true;
            if (on != _on || _k < 0f)
            {
                _on = on; top.enabled = on; if (_k < 0f) _k = on ? 1f : 0f;
                var cat = GameManager.Instance != null ? GameManager.Instance.Player : null;
                if (on && cat != null && (cat.transform.position - transform.position).sqrMagnitude < 13f * 13f) ArpeggioMusicManager.Instance?.PlayTick(group == 0 ? 0 : 2);
            }
            _k = Mathf.MoveTowards(_k, on ? 1f : 0f, Time.deltaTime * 7f); float blink = on && left < Beat ? 0.55f + 0.45f * Mathf.Cos(left / Beat * Mathf.PI * 6f) : 1f;
            float pop = 1f + Mathf.Sin(_k * Mathf.PI) * 0.12f; visual.localScale = new Vector3(Mathf.Lerp(0.34f, 1f, _k) * pop, Mathf.Lerp(0.22f, 1f, _k), Mathf.Lerp(0.34f, 1f, _k) * pop);
            _mpb ??= new MaterialPropertyBlock(); _mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.34f, 0.36f, 0.52f), Color.white * (0.55f + 0.75f * blink), _k)); face.SetPropertyBlock(_mpb); glow.intensity = Mathf.Lerp(0.4f, 1.6f * blink, _k);
        }
    }
}
