using UnityEngine;

namespace Arpeggio
{
    /// <summary>The sleeping heart of a high or deep place. Striking it wakes the place, opens the road and gives echoes.</summary>
    public class HeartBell : MonoBehaviour, IStrikeable
    {
        [SerializeField] private string flag, title, line;
        [SerializeField] private int pitch, echoes = 60;
        [SerializeField] private Color tint = new Color(1f, 0.84f, 0.42f);
        [SerializeField] private Renderer face;
        [SerializeField] private Light glow;
        [SerializeField] private GameObject[] wakes; // things that light up with it
        private float _swing, _k; private MaterialPropertyBlock _mpb;

        public string Flag => flag;
        public bool Rung { get; private set; }
        public void Configure(string f, string t, string l, int p, int e, Color c, Renderer r, Light g, GameObject[] w) { flag = f; title = t; line = l; pitch = p; echoes = e; tint = c; face = r; glow = g; wakes = w; }

        private void Start() { Rung = ArpeggioSession.HasFlag(flag); _k = Rung ? 1f : 0f; foreach (var w in wakes) w.SetActive(Rung); }

        public void OnStruck(SamuraiCatController cat)
        {
            _swing = 1f; ArpeggioMusicManager.Instance?.PlayChimeBounce(pitch); if (Rung) return;
            Rung = true; ArpeggioSession.SetFlag(flag); ArpeggioSession.AddEchoes(echoes); foreach (var w in wakes) w.SetActive(true);
            ArpeggioMusicManager.Instance?.PlayGateUnseal(); var fx = GameFeelManager.Instance; fx?.HitStop(0.08f); fx?.SpawnSoundRing(transform.position, tint, 16f, 1.4f); fx?.SpawnSoundRing(transform.position, tint, 8f, 0.8f); fx?.SpawnSparkBurst(transform.position, tint, 40, 10f, 0.18f); fx?.Petals(transform.position, 40, 7f);
            OriFollowCamera.Instance?.Shake(0.22f, 0.4f); GameManager.Instance?.ShowTitle(title, line); cat.GainEnergy(10); cat.Heal(2); Quests.Signal(flag);
        }

        private void Update()
        {
            _k = Mathf.MoveTowards(_k, Rung ? 1f : 0f, Time.deltaTime * 0.8f); if (_swing > 0f) { _swing = Mathf.MoveTowards(_swing, 0f, Time.deltaTime * 0.6f); face.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_swing * 26f) * 15f * _swing); }
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2f); glow.intensity = Mathf.Lerp(0.6f + pulse * 0.6f, 3.2f, _k); _mpb ??= new MaterialPropertyBlock(); _mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.42f, 0.40f, 0.52f), new Color(1.25f, 1.15f, 1.0f), _k)); face.SetPropertyBlock(_mpb);
        }
    }
}
