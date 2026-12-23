using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Golden Bell. Low ones ring to a Slash, high ones need the Spirit Arc (Chord Smash works on both).
    /// It stays rung after a save.
    /// </summary>
    public class ResonanceBellTarget : MonoBehaviour
    {
        [SerializeField] private Renderer bellRenderer;
        [SerializeField] private NoteId notePitch = NoteId.Mi;

        [SerializeField] private bool ringsToSlash;
        [SerializeField] private string flag;
        [SerializeField] private string rungMessage = "The Golden Bell answers.";

        private const float PromptRange = 7.5f;
        private bool _promptShown;

        public bool RingsToSlash => ringsToSlash;
        public string Flag => flag;
        public bool IsRung { get; private set; }

        public void ConfigureBell(string worldFlag, bool slash, string message)
        {
            flag = worldFlag; ringsToSlash = slash; rungMessage = message;
        }

        private void Awake()
        {
            if (string.IsNullOrEmpty(flag) || !ArpeggioSession.HasFlag(flag)) return;
            IsRung = true;
            ShowRungLook();
        }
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
            if (!string.IsNullOrEmpty(flag)) ArpeggioSession.SetFlag(flag);

            ArpeggioMusicManager.Instance?.PlayNoteTone(notePitch, 1.0f);
            GameFeelManager.Instance?.SpawnSoundRing(transform.position, new Color(1f, 0.88f, 0.35f), 4.2f, 0.55f);
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position, new Color(1f, 0.88f, 0.35f), 18, 5.5f);
            GameManager.Instance?.ShowSubtleToast(rungMessage, 2.8f);

            ShowRungLook();
        }

        private void ShowRungLook()
        {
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
            var gm = GameManager.Instance;
            if (gm != null && gm.Player != null)
            {
                bool near = !IsRung && Vector2.Distance(gm.Player.transform.position, transform.position) < PromptRange;
                if (near != _promptShown)
                {
                    _promptShown = near;
                    gm.SetPrompt(near ? (ringsToSlash ? "Press [J] to ring the *golden bell*" : gm.IsAbilityUnlocked(AbilityType.SpiritArc) ? "Press [K] to send a *Spirit Arc*" : "Learn *Spirit Arc* at the blue shrine first") : string.Empty);
                }
            }

            if (_swingTimer > 0f)
            {
                _swingTimer -= Time.deltaTime;
                float a = Mathf.Sin(_swingTimer * 20f) * 18f * (_swingTimer / 1.1f);
                transform.localRotation = Quaternion.Euler(0f, 0f, a);
            }
        }
    }
}
