using UnityEngine;

namespace Arpeggio
{
    /// <summary>Five of these float a little off the way to the summit. All of them together break the Guardian's armor.</summary>
    public class GoldenNote : MonoBehaviour
    {
        [SerializeField] private int index;
        private Vector3 _home; private float _taken = -1f; private SamuraiCatController _cat;

        private static string Flag(int i) => "golden_note_" + i;
        public static int Found { get { int n = 0; for (int i = 0; i < VoiceAscent.GoldNotes; i++) if (ArpeggioSession.HasFlag(Flag(i))) n++; return n; } }
        public void Configure(int i) => index = i;

        private void Start() { _home = transform.localPosition; if (ArpeggioSession.HasFlag(Flag(index)) || ArpeggioSession.HasFlag(VoiceAscent.DoneFlag)) gameObject.SetActive(false); }

        private void OnTriggerEnter(Collider other)
        {
            if (_taken >= 0f || !other.TryGetComponent(out _cat)) return; _taken = 0f; ArpeggioSession.SetFlag(Flag(index)); int n = Found;
            ArpeggioMusicManager.Instance?.PlayNoteTone(VoiceBell.Scale[Mathf.Clamp(n - 1, 0, 4)], 1f); ArpeggioMusicManager.Instance?.PlayShrineChime(); GameFeelManager.Instance?.SpawnSoundRing(transform.position, UiKit.Gold, 5f, 0.7f); GameFeelManager.Instance?.SpawnSparkBurst(transform.position, UiKit.Gold, 24, 6f, 0.15f);
            GameManager.Instance?.ShowSubtleToast(n >= VoiceAscent.GoldNotes ? "*Golden Harmony!*   The Guardian's armor will not stand against this" : $"*Golden note* {n} of {VoiceAscent.GoldNotes}.   Find them all to break the Guardian's armor", 3.6f);
        }

        private void Update()
        {
            if (_taken < 0f) { transform.localPosition = _home + Vector3.up * Mathf.Sin(Time.time * 1.8f + index) * 0.16f; transform.localRotation = Quaternion.Euler(0f, Time.time * 70f, 0f); return; }
            _taken += Time.deltaTime / 0.6f; transform.position = Vector3.Lerp(transform.position, _cat.GetSackWorldPosition(), _taken * 0.4f); transform.localScale = Vector3.one * Mathf.Max(0f, 1f - _taken); if (_taken >= 1f) gameObject.SetActive(false);
        }
    }
}
