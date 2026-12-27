using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The melody game. The stones sing a verse, the player answers: left and right choose a stone, one button plays it.
    /// Kuro-Neko runs to the chosen stone alone, so nobody has to stand on the right spot. Three verses, each one longer.
    /// </summary>
    public class SongStones : MonoBehaviour
    {
        public static SongStones Instance { get; private set; }
        public static readonly string[] Names = { "Do", "Re", "Mi", "Sol", "La" };
        public static readonly Color[] Tints = { new Color(1f, 0.80f, 0.42f), new Color(0.56f, 0.90f, 1f), new Color(0.66f, 1f, 0.62f), new Color(1f, 0.62f, 0.72f), new Color(0.80f, 0.68f, 1f) };

        [SerializeField] private SongStone[] stones;
        private static readonly int[][] Verses = { new[] { 0, 2, 3 }, new[] { 4, 3, 2, 0 }, new[] { 0, 2, 4, 3, 1 } };
        private const float Beside = 0.95f; // the cat stands this far left of a stone
        private const int MissesForHelp = 2;
        private int _misses;
        private Coroutine _song;

        public bool IsOpen { get; private set; }
        public bool Singing { get; private set; }
        public int Chosen { get; private set; }
        /// <summary>How many notes of this verse were answered.</summary>
        public int At { get; private set; }
        /// <summary>How many notes the stones have sung so far.</summary>
        public int Sung { get; private set; }
        public int[] Notes { get; private set; } = Verses[0];
        public int VerseNumber => Verse + 1;
        public int VerseCount => Verses.Length;
        public string Message { get; private set; } = string.Empty;
        /// <summary>After two mistakes the next stone shows itself. -1 = no help.</summary>
        public int Help => IsOpen && !Singing && _misses >= MissesForHelp && At < Notes.Length ? Notes[At] : -1;
        public SongStone Stone(int i) => stones[i];
        public int Count => stones.Length;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;
        private void Awake() => Instance = this;
        public void Configure(SongStone[] list) => stones = list;
        private int Verse => Mathf.Min(Verses.Length - 1, ArpeggioSession.Count("q_melody"));

        /// <summary>Opens the game, or starts the verse again.</summary>
        public void Sing(float delay)
        {
            if (!Quests.IsActive("melody")) return;
            if (!IsOpen)
            {
                IsOpen = true; _misses = 0; Chosen = 0; var gm = GameManager.Instance;
                gm.SetDialogueOpen(true); gm.SetPrompt(string.Empty); gm.SetHint(this, string.Empty);
                OriFollowCamera.Instance?.Focus((stones[0].transform.position + stones[stones.Length - 1].transform.position) * 0.5f + Vector3.up * 0.5f, 13.5f);
            }
            Play(delay, "Listen...");
        }

        private void Play(float delay, string message)
        {
            if (_song != null) StopCoroutine(_song);
            _song = StartCoroutine(SingVerse(delay, message));
        }

        private IEnumerator SingVerse(float delay, string message)
        {
            Singing = true; At = Sung = 0; Notes = Verses[Verse]; Message = message;
            yield return new WaitForSeconds(delay);
            Message = "Listen...";
            foreach (int s in Notes) { stones[s].Flash(); Sung++; yield return new WaitForSeconds(0.75f); } // one beat of the lullaby
            Singing = false;
            Message = Help >= 0 ? "Your turn. Follow the *shining* stone." : "Your turn. Play the *same* notes.";
        }

        /// <summary>Plays a stone as the answer. Also used by the number keys and the mouse.</summary>
        public void Strike(int step)
        {
            if (!IsOpen || Singing) return;
            Chosen = step; stones[step].Flash(); GameManager.Instance.Player.Gesture();
            if (Notes[At] != step)
            {
                _misses++; ArpeggioMusicManager.Instance?.PlayMiss();
                Play(1.5f, $"That was {Names[step]}. Listen once more.");
                return;
            }
            GameFeelManager.Instance?.SpawnSoundRing(stones[step].transform.position + Vector3.up, Tints[step], 2.6f, 0.4f);
            if (++At < Notes.Length) return;

            ArpeggioMusicManager.Instance?.PlayShrineChime(); _misses = 0; Sung = 0; Singing = true; // no answers until the next verse was heard
            if (Verse >= Verses.Length - 1) { Message = "*They remember.*"; StartCoroutine(Finish()); return; }
            Quests.Signal("melody"); StartCoroutine(NextVerse());
        }

        private IEnumerator NextVerse() { Message = "*Yes!*  Now a longer one."; yield return new WaitForSeconds(1.3f); if (IsOpen) Play(0.3f, "Listen..."); }
        private IEnumerator Finish() { yield return new WaitForSeconds(1.2f); Close(); Quests.Signal("melody"); }

        private void Close()
        {
            if (!IsOpen) return;
            if (_song != null) StopCoroutine(_song);
            IsOpen = Singing = false; OriFollowCamera.Instance?.Release(); GameManager.Instance.SetDialogueOpen(false);
        }

        private void Leave()
        {
            StopAllCoroutines(); _song = null; Close();
            GameManager.Instance.SetHint(this, "Strike any stone to try the melody again.");
        }

        private void Update()
        {
            var gm = GameManager.Instance; if (gm == null || gm.Player == null) return; var cat = gm.Player;
            if (!IsOpen) { if (Mathf.Abs(cat.transform.position.x - transform.position.x) > 16f || !Quests.IsActive("melody")) gm.SetHint(this, string.Empty); return; }

            if (GameInput.LeaveStones && !(At >= Notes.Length)) { Leave(); return; } // the last note was played: let it end well
            if (GameInput.Left) Choose(Chosen - 1); else if (GameInput.Right) Choose(Chosen + 1);
            cat.StrollTo(stones[Chosen].transform.position.x - Beside);
            if (Singing) return;
            if (GameInput.StoneReplay) { Play(0.3f, "Listen..."); return; }
            int number = GameInput.StoneNumber; if (number >= 0) Strike(number); else if (GameInput.StonePlay) Strike(Chosen);
        }

        private void Choose(int i)
        {
            i = Mathf.Clamp(i, 0, stones.Length - 1); if (i == Chosen) return;
            Chosen = i; ArpeggioMusicManager.Instance?.PlayStep();
        }
    }
}
