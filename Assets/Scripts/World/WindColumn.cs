using UnityEngine;

namespace Arpeggio
{
    /// <summary>A rising wind that lifts the cat, or (with a negative speed) a cushion of petals that lets it fall softly.</summary>
    public class WindColumn : MonoBehaviour
    {
        [SerializeField] private float speed = 13f;
        [SerializeField] private Vector2 size = new Vector2(4f, 12f);
        [SerializeField] private string flag = string.Empty;   // sleeps until this happened
        [SerializeField] private int ability = -1;             // or until this skill is known
        [SerializeField] private GameObject visual;
        [SerializeField] private Color tint = Color.white;
        private float _spawn, _hum; private bool _awake;

        public bool Awake_ => _awake;
        public void Configure(float s, Vector2 box, string f, int skill, GameObject v, Color c) { speed = s; size = box; flag = f; ability = skill; visual = v; tint = c; }

        private bool Ready() => (string.IsNullOrEmpty(flag) || ArpeggioSession.HasFlag(flag)) && (ability < 0 || GameManager.Instance != null && GameManager.Instance.IsAbilityUnlocked((AbilityType)ability));

        private void Update()
        {
            _awake = Ready(); if (visual != null && visual.activeSelf != _awake) visual.SetActive(_awake); if (!_awake) return;
            var gm = GameManager.Instance; var cat = gm != null ? gm.Player : null; if (cat == null) return;
            Vector3 d = cat.transform.position - transform.position; if (Mathf.Abs(d.x) > size.x * 0.5f + 14f || d.y < -14f || d.y > size.y + 14f) return;
            if ((_spawn -= Time.deltaTime) <= 0f) { _spawn = 0.16f; GameFeelManager.Instance?.Drift(transform.position + new Vector3(Random.Range(-0.45f, 0.45f) * size.x, Random.Range(speed > 0f ? 0f : 0.2f, speed > 0f ? 0.7f : 1f) * size.y, Random.Range(-0.6f, 1.6f)), new Vector3(0f, speed * 0.75f, 0f), tint); }
            if (!gm.IsGameplayActive || Mathf.Abs(d.x) > size.x * 0.5f || d.y < -0.5f || d.y > size.y) return;
            float fade = speed > 0f ? Mathf.Clamp01((size.y - d.y) / 2.5f) : 1f; cat.Carry(speed > 0f ? Mathf.Lerp(3f, speed, fade) : speed, speed > 0f ? 70f : 90f);
            if ((_hum -= Time.deltaTime) <= 0f) { _hum = 1.1f; ArpeggioMusicManager.Instance?.PlayGust(); }
        }
    }
}
