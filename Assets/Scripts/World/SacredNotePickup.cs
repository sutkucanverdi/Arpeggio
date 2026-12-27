using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Collectible Sacred Musical Note (Re, Mi, Sol, La).
    /// Pulses softly with golden sound rings. It is not picked up in passing: the cat has to listen to it (VoiceSong),
    /// and then it goes into the woven backpack sack.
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
        private VoiceSong _song; private Vector3 _size;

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
            if (sealVisual != null) sealVisual.SetActive(startsSealed); _size = transform.localScale;
            _song = VoiceSong.On(gameObject, noteId, _basePos, _basePos.y - 1.7f, $"Hold [E] and listen to *{noteId}*", true, () => !startsSealed && !_collected, ComeAlong);
        }

        private void Update()
        {
            if (_collected) return;

            if (startsSealed && requiredBell != null && requiredBell.IsRung)
                Unseal();

            transform.position = Vector3.Lerp(_basePos + Vector3.up * (Mathf.Sin(Time.time * 2.8f + (int)noteId) * 0.22f), _song.Above, _song.Lift); transform.localScale = _size * _song.Size;
            transform.Rotate(0f, (55f + 260f * _song.Progress * _song.Progress) * Time.deltaTime, 0f, Space.World);

            _ringPulseTimer -= Time.deltaTime;
            if (_ringPulseTimer <= 0f && !startsSealed && _song.Progress <= 0f)
            {
                _ringPulseTimer = 2.4f;
                GameFeelManager.Instance?.SpawnSoundRing(transform.position, new Color(1f, 0.85f, 0.35f, 0.7f), 1.9f, 0.65f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (!other.TryGetComponent<SamuraiCatController>(out _)) return;

            if (startsSealed) GameManager.Instance?.ShowSubtleToast(sealedHint, 2.6f);
        }

        /// <summary>The song was heard to its end: now the voice comes along.</summary>
        private void ComeAlong()
        {
            if (_collected) return; _collected = true; var col = GetComponent<Collider>(); if (col != null) col.enabled = false;
            GameManager.Instance?.StoreNoteInSack(noteId); if (wayBlocker != null) wayBlocker.SetActive(false); gameObject.SetActive(false);
        }
    }
}
