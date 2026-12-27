using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Sakura Courtyard: play Do on the flute and the stones under the water rise into a bridge.
    /// Until then the shore is closed, so nobody drowns looking for the way, and golden notes mark where the stones sleep.
    /// </summary>
    public class DoStoneBridge : MonoBehaviour, IInteractable
    {
        public const string Flag = "do_bridge";
        [SerializeField] private Transform[] stones;
        [SerializeField] private float sunkDepth = 4f;
        [SerializeField] private Collider shoreWall;
        [SerializeField] private Transform bigNote;
        [SerializeField] private Transform[] ghostNotes;

        private Vector3[] _up;
        private bool _raised;
        private VoiceSong _song; private Vector3 _home;

        public void Configure(Transform[] stoneList, float depth) { stones = stoneList; sunkDepth = depth; }

        public void ConfigureGuide(Collider wall, Transform note, Transform[] ghosts) { shoreWall = wall; bigNote = note; ghostNotes = ghosts; }

        private void Start()
        {
            _raised = ArpeggioSession.HasFlag(Flag);
            if (_raised) OpenShore();
            _up = new Vector3[stones.Length];
            for (int i = 0; i < stones.Length; i++)
            {
                _up[i] = stones[i].position;
                if (!_raised) stones[i].position = _up[i] + Vector3.down * sunkDepth;
            }
            if (_raised || bigNote == null) return; _home = bigNote.position; _song = VoiceSong.On(gameObject, NoteId.Do, _home, transform.position.y, "Hold [E] and play *Do*", false, () => Taught && !_raised, Play);
        }

        private static bool Taught => ArpeggioSession.HasFlag("met_toma_0");

        private void OpenShore()
        {
            if (shoreWall != null) shoreWall.enabled = false;
            if (bigNote != null) bigNote.gameObject.SetActive(false);
            foreach (var g in ghostNotes) if (g != null) g.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_raised) return;
            float t = Time.time;
            if (bigNote != null)
            {
                float p = _song.Progress; bigNote.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 1.3f) * 35f + p * p * 540f, 0f); bigNote.position = Vector3.Lerp(_home, _song.Above, _song.Lift);
                bigNote.localScale = Vector3.one * ((Mathf.Lerp(1.5f, 0.9f, _song.Lift) + Mathf.Sin(t * 3f) * 0.12f) * _song.Size);
            }
            for (int i = 0; i < ghostNotes.Length; i++) // a wave that runs across the water: this is the way
                ghostNotes[i].localScale = Vector3.one * (0.55f + 0.45f * Mathf.Max(0f, Mathf.Sin(t * 2.6f - i * 0.9f)));
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_raised && !Taught && other.TryGetComponent<SamuraiCatController>(out var cat)) cat.SetNearbyInteractable(this, "*Master Toker* knows this song. Speak with him first.");
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat)) cat.ClearNearbyInteractable(this);
        }

        public void Interact(SamuraiCatController player) { } // only a held button plays Do

        private void Play()
        {
            if (_raised) return; var player = GameManager.Instance.Player;
            _raised = true;
            ArpeggioSession.SetFlag(Flag);
            Quests.Signal("do_played");
            OpenShore();
            player.ClearNearbyInteractable(this);
            GameFeelManager.Instance?.SpawnSoundRing(player.transform.position + Vector3.up, new Color(1f, 0.88f, 0.45f), 5f, 0.7f);
            GameManager.Instance?.ShowSubtleToast("The stones remember Do. The *drum* joins the valley's song.", 5f); ArpeggioMusicManager.Instance?.Feature(4);
            StartCoroutine(Raise());
        }

        private IEnumerator Raise()
        {
            for (int i = 0; i < stones.Length; i++)
            {
                StartCoroutine(RaiseOne(i));
                ArpeggioMusicManager.Instance?.PlayChimeBounce(i);
                yield return new WaitForSeconds(0.24f);
            }
        }

        private IEnumerator RaiseOne(int i)
        {
            Vector3 from = stones[i].position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.75f)
            {
                float k = 1f - Mathf.Pow(1f - t, 3f);
                stones[i].position = Vector3.LerpUnclamped(from, _up[i], k + Mathf.Sin(t * Mathf.PI) * 0.06f);
                yield return null;
            }
            stones[i].position = _up[i];
            GameFeelManager.Instance?.SpawnSparkBurst(_up[i], new Color(0.70f, 0.95f, 1f), 12, 4.5f, 0.12f);
        }
    }
}
