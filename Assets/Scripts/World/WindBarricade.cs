using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Sharpened stakes that the raiders have lashed across the road: too high to jump, too thick for a sword.
    /// Only a cat that charges as the wind goes through.
    /// </summary>
    public class WindBarricade : MonoBehaviour, IStrikeable
    {
        [SerializeField] private string flag;
        [SerializeField] private Collider wall;
        [SerializeField] private Transform[] stakes, rags;
        [SerializeField] private int echoes = 12;

        private const string Learned = "learned_barricade";
        private Quaternion[] _rest; private float _shake, _near, _empty; private bool _down; private static float _told = -99f;

        public bool Broken => _down;
        public string Flag => flag;
        public void Configure(string f, Collider w, Transform[] s, Transform[] r) { flag = f; wall = w; stakes = s; rags = r; }

        private void Start()
        {
            if (ArpeggioSession.HasFlag(flag)) { gameObject.SetActive(false); return; }
            _rest = new Quaternion[stakes.Length]; for (int i = 0; i < stakes.Length; i++) _rest[i] = stakes[i].localRotation;
        }

        private void OnDisable() => GameManager.Instance?.SetHint(this, string.Empty);

        private void Update()
        {
            float t = Time.time; for (int i = 0; i < rags.Length; i++) if (rags[i] != null) rags[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 1.3f + i * 2f) * 24f, Mathf.Sin(t * 3.7f + i * 1.7f) * 9f + Mathf.Sin(t * 8.1f + i) * 3f);
            if (_down) return; if (_shake > 0f) { _shake -= Time.deltaTime; for (int i = 0; i < stakes.Length; i++) stakes[i].localRotation = _rest[i] * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 60f + i * 2f) * 3f * Mathf.Max(0f, _shake) / 0.3f); }
            var gm = GameManager.Instance; var cat = gm != null ? gm.Player : null; if (cat == null || !gm.IsGameplayActive) return;
            float dx = transform.position.x - cat.transform.position.x, dy = cat.transform.position.y - transform.position.y; bool here = Mathf.Abs(dx) < 6.5f && dy > -2f && dy < 8f;
            if (cat.IsDashing && Mathf.Abs(dx) < 2.6f && dy > -2f && dy < 8f && dx * cat.FacingSign > -0.4f) { Break(cat, cat.FacingSign); return; }
            _near = here ? _near + Time.deltaTime : 0f; bool can = gm.IsAbilityUnlocked(AbilityType.WindDash);
            if (here && !can && dx < -1f) { Break(cat, -1f); return; } // only a journey from before the stakes gets behind them without the dash: let it walk back to learn it
            gm.SetHint(this, !here ? string.Empty : !can ? "The raiders have closed the road. Learn *Wind Dash* on the lake island first." : ArpeggioSession.HasFlag(Learned) && _near < 5f ? string.Empty : "Too thick for a sword. Charge through like the *wind* with [L].");
            // Nobody gets stuck here without Energy.
            if (here && can && cat.EnergyCells == 0) { if ((_empty += Time.deltaTime) > 1.4f) { _empty = 0f; cat.GainEnergy(1); GameFeelManager.Instance?.Glint(cat.transform.position + Vector3.up, new Color(0.55f, 0.95f, 1f), 1f); } } else _empty = 0f;
        }

        public void OnStruck(SamuraiCatController cat)
        {
            if (_down) return; _shake = 0.3f; ArpeggioMusicManager.Instance?.PlayArrowHit(); GameFeelManager.Instance?.SpawnSparkBurst(cat.transform.position + new Vector3(cat.FacingSign * 1.2f, 1.1f, -0.6f), new Color(0.86f, 0.66f, 0.42f), 8, 3.4f, 0.09f);
            if (Time.time - _told > 6f && ArpeggioSession.HasFlag(Learned)) { _told = Time.time; GameManager.Instance?.ShowSubtleToast("The stakes do not care about a sword.", 1.8f); }
        }

        private void Break(SamuraiCatController cat, float side)
        {
            _down = true; wall.enabled = false; ArpeggioSession.SetFlag(flag); ArpeggioSession.SetFlag(Learned); GameManager.Instance?.SetHint(this, string.Empty); Vector3 at = transform.position + Vector3.up * 1.6f; var fx = GameFeelManager.Instance;
            ArpeggioMusicManager.Instance?.PlaySplinter(); fx?.SpawnSoundRing(at, new Color(0.60f, 0.95f, 1f), 5.5f, 0.6f); fx?.SpawnSparkBurst(at, new Color(0.92f, 0.72f, 0.46f), 26, 9f, 0.13f); fx?.SpawnSparkBurst(at + Vector3.up * 1.5f, new Color(0.60f, 0.95f, 1f), 14, 7f, 0.12f); fx?.Dust(transform.position, side, 14, 0.9f, 4.5f); fx?.HitStop(0.05f);
            OriFollowCamera.Instance?.Shake(0.26f, 0.35f); GameInput.Rumble(0.7f, 0.5f, 0.25f); EchoOrb.Burst(at, echoes); StartCoroutine(Fly(side));
        }

        private IEnumerator Fly(float side)
        {
            int n = stakes.Length; var v = new Vector3[n + rags.Length]; var spin = new Vector3[n + rags.Length]; var all = new Transform[n + rags.Length]; stakes.CopyTo(all, 0); rags.CopyTo(all, n);
            for (int i = 0; i < all.Length; i++) { bool rag = i >= n; v[i] = new Vector3(side * Random.Range(rag ? 5f : 6f, rag ? 9f : 15f), Random.Range(3.5f, 10f), Random.Range(-2.5f, 5f)); spin[i] = new Vector3(Random.Range(-90f, 90f), Random.Range(-60f, 60f), -side * Random.Range(160f, 520f)); }
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                for (int i = 0; i < all.Length; i++) { if (all[i] == null) continue; v[i] += Vector3.down * ((i >= n ? 7f : 26f) * Time.deltaTime); all[i].position += v[i] * Time.deltaTime; all[i].Rotate(spin[i] * Time.deltaTime, Space.World); if (t > 1.4f) all[i].localScale = Vector3.one * Mathf.Clamp01((2.2f - t) / 0.8f); }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
