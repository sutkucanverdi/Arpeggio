using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>The melody game: the stones sing a verse, the player answers. Three verses, each one longer.</summary>
    public class SongStones : MonoBehaviour
    {
        public static SongStones Instance { get; private set; }
        [SerializeField] private SongStone[] stones;
        private static readonly int[][] Verses = { new[] { 0, 2, 3 }, new[] { 4, 3, 2, 0 }, new[] { 0, 2, 4, 3, 1 } };
        private int _at;
        private bool _singing;
        private Coroutine _song;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;
        private void Awake() => Instance = this;
        public void Configure(SongStone[] list) => stones = list;
        private int Verse => Mathf.Min(Verses.Length - 1, ArpeggioSession.Count("q_melody"));

        public void Sing(float delay)
        {
            if (!Quests.IsActive("melody")) return;
            if (_song != null) StopCoroutine(_song);
            _song = StartCoroutine(SingVerse(delay));
        }

        private IEnumerator SingVerse(float delay)
        {
            _singing = true; _at = 0;
            GameManager.Instance?.SetHint(this, "Listen...");
            yield return new WaitForSeconds(delay);
            foreach (int s in Verses[Verse]) { stones[s].Flash(); yield return new WaitForSeconds(0.75f); } // one beat of the lullaby
            _singing = false;
            GameManager.Instance?.SetHint(this, "Now answer. Strike the stones in the same order with [J].");
        }

        public void Answer(int step, Vector3 at)
        {
            if (_singing || !Quests.IsActive("melody")) return;
            var v = Verses[Verse];
            if (v[_at] != step)
            {
                ArpeggioMusicManager.Instance?.PlayMiss();
                GameManager.Instance?.SetHint(this, "Not quite. Listen once more.");
                _at = 0; Sing(1.3f);
                return;
            }
            GameFeelManager.Instance?.SpawnSoundRing(at + Vector3.up, new Color(1f, 0.88f, 0.45f), 2.6f, 0.4f);
            if (++_at < v.Length) return;
            _at = 0;
            ArpeggioMusicManager.Instance?.PlayShrineChime();
            Quests.Signal("melody");
            if (Quests.IsDone("melody")) GameManager.Instance?.SetHint(this, string.Empty); else Sing(1.6f);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.Player != null && Mathf.Abs(gm.Player.transform.position.x - transform.position.x) > 16f) gm.SetHint(this, string.Empty);
        }
    }
}
