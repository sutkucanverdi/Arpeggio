using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Collectible Sacred Musical Note (Re, Mi, Sol, La).
    /// Pulses softly with golden sound rings; upon collection, gracefully arcs directly into the
    /// Samurai Cat's woven backpack sack (never trailing behind the cat!).
    /// </summary>
    public class SacredNotePickup : MonoBehaviour
    {
        [SerializeField] private NoteId noteId = NoteId.Re;
        [SerializeField] private bool startsSealed;
        [SerializeField] private GameObject sealVisual;
        [SerializeField] private ResonanceBellTarget requiredBell;

        [SerializeField] private string sealedHint = "This voice is still sealed.";
        [SerializeField] private GameObject wayBlocker;

        private bool _collected;
        private Vector3 _basePos;
        private float _ringPulseTimer;

        public NoteId NoteId => noteId;
        public bool IsCollected => _collected;

        public void Configure(NoteId id, bool sealedAtStart = false, GameObject sealObj = null, ResonanceBellTarget bell = null)
        {
            noteId = id;
            startsSealed = sealedAtStart;
            sealVisual = sealObj;
            requiredBell = bell;
        }

        /// <summary>wall: closes the road behind the note, so no voice can be left behind by accident.</summary>
        public void ConfigureRoad(string hint, GameObject wall)
        {
            sealedHint = hint; wayBlocker = wall;
        }

        public void Unseal()
        {
            if (!startsSealed) return;
            startsSealed = false;
            if (sealVisual != null) sealVisual.SetActive(false);
            GameFeelManager.Instance?.SpawnSoundRing(transform.position, new Color(1f, 0.88f, 0.35f), 3.0f, 0.45f);
        }

        private void Start()
        {
            _basePos = transform.position;
            if (ArpeggioSession.HasActiveSession && (int)noteId < ArpeggioSession.NotesInSack.Length && ArpeggioSession.NotesInSack[(int)noteId])
            {
                _collected = true;
                if (wayBlocker != null) wayBlocker.SetActive(false);
                gameObject.SetActive(false);
                return;
            }
            if (sealVisual != null) sealVisual.SetActive(startsSealed);
        }

        private void Update()
        {
            if (_collected) return;

            if (startsSealed && requiredBell != null && requiredBell.IsRung)
                Unseal();

            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 2.8f + (int)noteId) * 0.22f);
            transform.Rotate(0f, 55f * Time.deltaTime, 0f, Space.World);

            _ringPulseTimer -= Time.deltaTime;
            if (_ringPulseTimer <= 0f && !startsSealed)
            {
                _ringPulseTimer = 2.4f;
                GameFeelManager.Instance?.SpawnSoundRing(transform.position, new Color(1f, 0.85f, 0.35f, 0.7f), 1.9f, 0.65f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (!other.TryGetComponent<SamuraiCatController>(out var cat)) return;

            if (startsSealed)
            {
                GameManager.Instance?.ShowSubtleToast(sealedHint, 2.6f);
                return;
            }

            _collected = true;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            StartCoroutine(FlyIntoBackpackSack(cat));
        }

        private IEnumerator FlyIntoBackpackSack(SamuraiCatController cat)
        {
            Vector3 start = transform.position;
            float dur = 0.48f;
            float elapsed = 0f;
            Vector3 origScale = transform.localScale;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = t * t * (3f - 2f * t);
                Vector3 end = cat != null ? cat.GetSackWorldPosition() : start;
                Vector3 mid = Vector3.Lerp(start, end, ease) + Vector3.up * (Mathf.Sin(ease * Mathf.PI) * 1.4f);
                transform.position = mid;
                transform.localScale = Vector3.Lerp(origScale, origScale * 0.2f, ease);
                yield return null;
            }

            // Land first: the short film stops the world, and nobody should hang in the air.
            for (float w = 0f; w < 1.5f && cat != null && !cat.IsGrounded; w += Time.deltaTime) yield return null;
            GameManager.Instance?.StoreNoteInSack(noteId);
            if (wayBlocker != null) wayBlocker.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
