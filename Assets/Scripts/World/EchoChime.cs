using UnityEngine;

namespace Arpeggio
{
    /// <summary>A crystal that sings back when struck. Its echo lights the dark and makes sleeping steps solid for a few seconds.</summary>
    public class EchoChime : MonoBehaviour, IStrikeable
    {
        [SerializeField] private float seconds = 7f;
        [SerializeField] private int pitch;
        [SerializeField] private EchoStep[] steps;
        [SerializeField] private Renderer face;
        [SerializeField] private Light glow;
        private float _left; private int _ticks; private MaterialPropertyBlock _mpb;

        public float Remaining => _left;
        public void Configure(float s, int p, EchoStep[] st, Renderer r, Light l) { seconds = s; pitch = p; steps = st; face = r; glow = l; }

        public void OnStruck(SamuraiCatController cat) => Ring();
        public void Ring()
        {
            _left = seconds; _ticks = 3; ArpeggioMusicManager.Instance?.PlayChimeBounce(pitch); ArpeggioMusicManager.Instance?.PlayShrineChime();
            var fx = GameFeelManager.Instance; fx?.SpawnSoundRing(transform.position, new Color(0.62f, 0.90f, 1f), 9f, 0.9f); fx?.SpawnSoundRing(transform.position, new Color(0.80f, 0.70f, 1f), 5f, 0.6f); fx?.SpawnSparkBurst(transform.position, new Color(0.66f, 0.92f, 1f), 20, 6f, 0.13f);
            for (int i = 0; i < steps.Length; i++) steps[i].Wake(seconds - i * 0.12f, i * 0.12f);
        }

        private void Update()
        {
            if (_left > 0f)
            {
                _left -= Time.deltaTime;
                if (_left < _ticks) { _ticks--; if (_left > 0f) ArpeggioMusicManager.Instance?.PlayTick(3); } // the last three seconds are counted
            }
            float k = Mathf.Clamp01(_left / seconds), pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f + transform.position.x);
            glow.intensity = Mathf.Lerp(2.2f + pulse * 1.2f, 9f, Mathf.Sqrt(k)); glow.range = Mathf.Lerp(9f, 22f, Mathf.Sqrt(k));
            _mpb ??= new MaterialPropertyBlock(); _mpb.SetColor("_BaseColor", Color.Lerp(Color.white * (0.85f + pulse * 0.2f), new Color(1.7f, 2.0f, 2.3f), k)); face.SetPropertyBlock(_mpb);
        }
    }
}
