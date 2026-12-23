using UnityEngine;

namespace Arpeggio
{
    /// <summary>Strings of silence across the road. They fall when one thing has happened somewhere above or below.</summary>
    public class SongGate : MonoBehaviour
    {
        [SerializeField] private string flag;
        [SerializeField] private Collider wall;
        [SerializeField] private Transform strings;
        private float _open;

        public string Flag => flag;
        public void Configure(string f, Collider c, Transform s) { flag = f; wall = c; strings = s; }
        private void Start() { if (ArpeggioSession.HasFlag(flag)) { _open = 1f; Apply(); } }

        private void Update()
        {
            if (_open >= 1f || !ArpeggioSession.HasFlag(flag)) return;
            if (_open == 0f) { wall.enabled = false; var cat = GameManager.Instance != null ? GameManager.Instance.Player : null; if (cat != null && (cat.transform.position - transform.position).sqrMagnitude < 900f) ArpeggioMusicManager.Instance?.PlayGateUnseal(); GameFeelManager.Instance?.SpawnSparkBurst(wall.bounds.center, new Color(0.84f, 0.70f, 1f), 30, 7f, 0.13f); }
            _open = Mathf.Min(1f, _open + Time.deltaTime / 1.1f); Apply();
        }

        private void Apply() { wall.enabled = _open <= 0f; float k = 1f - Mathf.SmoothStep(0f, 1f, _open); strings.localScale = new Vector3(strings.localScale.x, strings.localScale.y, Mathf.Max(0.001f, 5f * k)); if (_open >= 1f) strings.gameObject.SetActive(false); }
    }
}
