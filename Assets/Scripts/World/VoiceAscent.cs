using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The way up to the Guardian. The stair is broken and five great bells sleep beside it, one for every voice.
    /// Each bell wakes its own piece of the way for good and adds its instrument to the song.
    /// Nothing here is timed: the player walks, looks, strikes and climbs, and hears the lullaby grow.
    /// </summary>
    public class VoiceAscent : MonoBehaviour
    {
        public const string DoneFlag = "song_road"; // kept from older saves
        public const float StartX = -136f, GateX = -0.6f;
        public const int GoldNotes = 5;

        [System.Serializable]
        public class Step { public VoiceBell bell; public Transform[] pieces; public Transform[] ghosts; public Vector3 spawn; }

        public static VoiceAscent Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => Instance = null;

        [SerializeField] private Step[] steps;
        [SerializeField] private Vector3 start;
        [SerializeField] private Collider arenaDoor;

        private static readonly string[] Title = { "DO", "RE", "MI", "SOL", "LA" };
        private static readonly string[] Line = { "The stones remember where they stood.", "The wind breathes in.", "The lanterns drift home.", "The old drum wakes.", "The last wall opens its hand." };
        private bool _open, _done;

        public static string Flag(int i) => "voice_bell_" + i;
        public int Rung { get { int n = 0; for (int i = 0; i < steps.Length; i++) if (ArpeggioSession.HasFlag(Flag(i))) n++; return n; } }
        public Step[] Steps => steps;
        /// <summary>The cat stands in the arena and the way back is shut.</summary>
        public bool Arrived => _done;

        public void Configure(Step[] list, Vector3 from, Collider door) { steps = list; start = from; arenaDoor = door; }

        /// <summary>Where the cat begins: at the last bell it woke.</summary>
        public Vector3 StartPoint { get { Vector3 p = start; for (int i = 0; i < steps.Length; i++) if (ArpeggioSession.HasFlag(Flag(i))) p = steps[i].spawn; return p; } }

        private void Awake()
        {
            Instance = this; arenaDoor.enabled = false;
            foreach (var s in steps) foreach (var p in s.pieces) p.gameObject.SetActive(false);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>The song was sung before: the way stands open behind the cat, and the arena is shut.</summary>
        public void Skip()
        {
            _done = true; arenaDoor.enabled = true;
            for (int i = 0; i < steps.Length; i++) { Show(i); steps[i].bell.Wake(false); }
        }

        public void Open()
        {
            _open = true; for (int i = 0; i < steps.Length; i++) if (ArpeggioSession.HasFlag(Flag(i))) { Show(i); steps[i].bell.Wake(false); }
            Mix();
        }

        private void Show(int i) { foreach (var p in steps[i].pieces) p.gameObject.SetActive(true); foreach (var g in steps[i].ghosts) g.gameObject.SetActive(false); }

        private void Mix()
        {
            bool H(int i) => ArpeggioSession.HasFlag(Flag(i));
            ArpeggioMusicManager.Instance?.FilmMix(0.7f, H(0) ? 1f : 0.42f, H(1) ? 1f : 0f, H(2) ? 1f : 0f, H(3) ? 1f : 0f, H(4) ? 1f : 0f);
        }

        public void Ring(int i, SamuraiCatController cat)
        {
            if (_done || ArpeggioSession.HasFlag(Flag(i))) return;
            ArpeggioSession.SetFlag(Flag(i)); Mix(); cat.GainEnergy(10); cat.Heal(2);
            GameManager.Instance?.ShowTitle(Title[i], Line[i]); StartCoroutine(WakeWay(i));
        }

        private IEnumerator WakeWay(int i)
        {
            yield return new WaitForSeconds(0.45f); var s = steps[i];
            for (int k = 0; k < s.pieces.Length; k++)
            {
                if (k < s.ghosts.Length) s.ghosts[k].gameObject.SetActive(false);
                StartCoroutine(Grow(s.pieces[k])); ArpeggioMusicManager.Instance?.PlayChimeBounce(i + k); yield return new WaitForSeconds(0.26f);
            }
        }

        private static IEnumerator Grow(Transform p)
        {
            p.localScale = Vector3.one * 0.02f; p.gameObject.SetActive(true); GameFeelManager.Instance?.SpawnSparkBurst(p.position + Vector3.up * 0.4f, new Color(1f, 0.86f, 0.48f), 16, 5f, 0.13f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { float k = 1f - Mathf.Pow(1f - t, 3f); p.localScale = Vector3.one * Mathf.Max(0.02f, k + Mathf.Sin(t * Mathf.PI) * 0.12f); yield return null; }
            p.localScale = Vector3.one;
        }

        private void Update()
        {
            float now = Time.time;
            for (int i = 0; i < steps.Length; i++) // a light runs along the sleeping way: this is where it will be
            { var g = steps[i].ghosts; for (int k = 0; k < g.Length; k++) if (g[k].gameObject.activeSelf) g[k].localScale = Vector3.one * (0.40f + 0.30f * Mathf.Max(0f, Mathf.Sin(now * 2.6f - k * 0.9f))); }
            if (!_open || _done) return; var gm = GameManager.Instance; var cat = gm != null ? gm.Player : null; if (cat == null || !gm.IsGameplayActive) return;
            // Only when the cat really stands in the arena does its door close, however it got there.
            if (cat.transform.position.x > GateX && cat.IsGrounded) StartCoroutine(Arrive(cat));
        }

        private IEnumerator Arrive(SamuraiCatController cat)
        {
            _done = true; arenaDoor.enabled = true;
            for (int i = 0; i < steps.Length; i++) if (!ArpeggioSession.HasFlag(Flag(i))) { ArpeggioSession.SetFlag(Flag(i)); Show(i); steps[i].bell.Wake(false); }
            Mix(); int gold = GoldenNote.Found; GameManager.Instance.AscentFinished(gold, gold >= GoldNotes);
            // All five voices, one after another.
            for (int i = 0; i < 5; i++)
            {
                ArpeggioMusicManager.Instance?.PlayNoteTone(VoiceBell.Scale[i], 1f); GameFeelManager.Instance?.SpawnSoundRing(cat.transform.position + Vector3.up, VoiceBell.Tints[i], 4f + i * 2.2f, 0.9f);
                yield return new WaitForSeconds(0.375f);
            }
            GameFeelManager.Instance?.Petals(cat.transform.position + Vector3.up, 46, 7f); yield return new WaitForSeconds(1.4f); ArpeggioMusicManager.Instance?.EndFilm();
        }
    }
}
