using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// High temple Golden Bell rung by Spirit Arc [RMB] (or Chord Smash [Q]) to shatter a sealed Sacred Note.
    /// </summary>
    public class ResonanceBellTarget : MonoBehaviour
    {
        [SerializeField] private Renderer bellRenderer;
        [SerializeField] private NoteId notePitch = NoteId.Mi;

        public bool IsRung { get; private set; }
        private float _swingTimer;

        public void Configure(Renderer rend, NoteId pitch)
        {
            bellRenderer = rend;
            notePitch = pitch;
        }

        public void RingTargetBell()
        {
            if (IsRung) return;
            IsRung = true;
            _swingTimer = 1.1f;

            ArpeggioMusicManager.Instance?.PlayNoteTone(notePitch, 1.0f);
            GameFeelManager.Instance?.SpawnSoundRing(transform.position, new Color(1f, 0.88f, 0.35f), 4.2f, 0.55f);
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position, new Color(1f, 0.88f, 0.35f), 18, 5.5f);
            GameManager.Instance?.ShowSubtleToast("Temple Bell echoed — the Note seal shattered!", 2.8f);

            if (bellRenderer != null && bellRenderer.material != null)
            {
                var m = bellRenderer.material;
                Color gold = new Color(1f, 0.88f, 0.35f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", gold);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", gold * 2.0f);
                }
            }
        }

        private void Update()
        {
            if (_swingTimer > 0f)
            {
                _swingTimer -= Time.deltaTime;
                float a = Mathf.Sin(_swingTimer * 20f) * 18f * (_swingTimer / 1.1f);
                transform.localRotation = Quaternion.Euler(0f, 0f, a);
            }
        }
    }
}
