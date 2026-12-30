using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// The short demo: the first chapter of the real journey, from the old teacher at the gate to the voice of the lantern town. Nothing is left out and nobody
    /// is carried anywhere. When the flute is home a film shows who heard it, and the last page asks how to go on: the same cat walks on in a journey of its own,
    /// or goes straight up to the Guardian. Until then nothing is written to a save: ArpeggioSession and SavePicture ask On before they touch a file.
    /// </summary>
    public class DemoTour : MonoBehaviour
    {
        private static DemoTour _here;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _here = null; WantsFullGame = false; }

        public static bool On => _here != null;
        /// <summary>The first chapter is told: its last page is open.</summary>
        public static bool ChapterOver => _here != null && _here._over;
        /// <summary>Played time, films included and pauses not.</summary>
        public static float Seconds => _here != null ? _here._seconds : 0f;
        /// <summary>The Guardian's life when the cat fell. In the demo he does not get it back.</summary>
        public static int BossHp { get; set; }
        /// <summary>Chosen on the last page: the title screen opens a new journey at once.</summary>
        public static bool WantsFullGame { get; set; }

        private const string LastSpring = "KoiPierWell";
        private const float Breath = 3.4f; // the new flute is heard for a moment before the picture leaves the cat

        private float _seconds, _wait; private bool _moving, _told, _over; private CanvasGroup _black, _words; private RectTransform _card;

        public static void Begin()
        {
            End(); BossHp = 0; WantsFullGame = false; var go = new GameObject("DemoTour"); DontDestroyOnLoad(go); _here = go.AddComponent<DemoTour>();
        }

        public static void End() { if (_here == null) return; var go = _here.gameObject; _here = null; Destroy(go); }

        private void Awake()
        {
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 990;
            var s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 0.5f;
            var veil = UiKit.Fill("Black", transform); var i = veil.gameObject.AddComponent<Image>(); i.color = Color.black; i.raycastTarget = false; _black = veil.gameObject.AddComponent<CanvasGroup>(); _black.alpha = 0f; _black.blocksRaycasts = false;
        }

        private void Update()
        {
            var gm = GameManager.Instance; if (gm == null) return;
            if (!gm.IsMenuOpen && !gm.IsVictory && !_over) _seconds += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_told || _moving || gm.SceneRole != ArpeggioSceneRole.MountainSanctuary || gm.Player == null || !gm.IsGameplayActive || !ArpeggioSession.NotesInSack[(int)NoteId.Re]) return;
            if ((_wait += Time.deltaTime) < Breath || !gm.Player.IsGrounded) return;
            _told = true; gm.PlayCutscene(CutsceneId.HeHearsIt, () => { _over = true; gm.SetTravelling(true); }); // nobody walks behind the last page
        }

        /// <summary>The same cat walks on, in a journey that is saved from now on. False if all places are taken.</summary>
        public static bool WalkOn()
        {
            var gm = GameManager.Instance; int slot = ArpeggioSession.FirstFree(); if (_here == null || gm == null || gm.Player == null || slot < 0) return false;
            End(); ArpeggioSession.PlayIn(slot);
            foreach (var w in FindObjectsByType<SpiritSaveWell>()) // whoever passed the last spring by does not start at the gate again
                if (w.WellId == LastSpring && ArpeggioSession.CheckpointPos.x < w.RespawnPosition.x - 1f) { ArpeggioSession.SetFlag("well_" + w.WellId); ArpeggioSession.SetInitialCheckpoint(GameManager.SceneMountainSanctuary, w.WellId, w.WellDisplayName, w.RespawnPosition); }
            ArpeggioSession.SaveCheckpointToDisk(ArpeggioSession.CheckpointSceneName, ArpeggioSession.CheckpointWellId, ArpeggioSession.CheckpointWellName, ArpeggioSession.CheckpointPos, gm.Player.LifeCells, gm.Player.EnergyCells);
            SavePicture.Take(slot); gm.SetTravelling(false); gm.ShowSubtleToast("*Saved.*   This journey is yours now. Walk on!", 4.5f); return true;
        }

        /// <summary>Straight up to the song of the five voices and the Guardian. The pause menu may ask for it at any time.</summary>
        public static void ToTheSummit() { if (_here != null) _here.Climb(); }

        /// <summary>For a player who is short of time: the song counts as played, the Guardian as beaten.</summary>
        public static void SkipPart()
        {
            var gm = GameManager.Instance; if (_here == null || _here._moving || gm == null || gm.IsTransitioning || gm.IsVictory || gm.SceneRole != ArpeggioSceneRole.BossSanctum) return;
            if (!ArpeggioSession.HasFlag(SummitConcert.DoneFlag)) { ArpeggioSession.SetFlag(SummitConcert.DoneFlag); ArpeggioMusicManager.Instance?.ConcertStop(0.3f); ArpeggioMusicManager.Instance?.EndFilm(); gm.LoadSceneWithFade(GameManager.SceneBossSanctum); }
            else if (gm.Boss != null && !gm.Boss.IsDead) { gm.Boss.StepAside(); gm.HandleBossDefeated(); } // he must not stand behind the last page
        }

        private void Climb()
        {
            var gm = GameManager.Instance; if (_moving || gm == null || gm.Player == null || gm.IsTransitioning && !_over || gm.SceneRole != ArpeggioSceneRole.MountainSanctuary) return;
            StartCoroutine(Climb(gm));
        }

        private IEnumerator Climb(GameManager gm)
        {
            _moving = true; gm.SetTravelling(true); gm.SetMapOpen(false); gm.SetPrompt(string.Empty); gm.Player.ShowSteady(); var music = ArpeggioMusicManager.Instance;
            yield return Fade(_black, 1f, 0.7f); _over = false; _told = true; Card(); yield return Fade(_words, 1f, 0.5f);

            // The voices that are still missing sound once: up there the cat has all five.
            foreach (var n in new[] { NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La })
            {
                if (ArpeggioSession.NotesInSack[(int)n]) continue;
                yield return new WaitForSecondsRealtime(0.30f); music?.PlayNoteTone(n, 1f); ArpeggioSession.SetNoteCollected(n); yield return new WaitForSecondsRealtime(0.40f);
            }
            yield return new WaitForSecondsRealtime(3f);

            ArpeggioSession.SetFlag(DoStoneBridge.Flag); ArpeggioSession.SetFlag(MasterStrike.Flag); foreach (var a in new[] { AbilityType.WindDash, AbilityType.SpiritArc, AbilityType.ChordSmash }) ArpeggioSession.UnlockAbility(a);
            ArpeggioSession.ResetVitalsForBossRetry(); ArpeggioSession.SpawnAtCheckpointOnNextLoad = false; SceneManager.LoadScene(GameManager.SceneBossSanctum); yield return null; yield return null; music?.SyncWithSession();
            var up = GameManager.Instance; up?.SetTravelling(true); // nobody walks around behind the dark
            yield return Fade(_words, 0f, 0.3f); Destroy(_card.gameObject); _words = null; _moving = false; yield return Fade(_black, 0f, 0.8f); up?.SetTravelling(false);
        }

        private void Card()
        {
            _card = UiKit.Fill("Card", transform); _words = _card.gameObject.AddComponent<CanvasGroup>(); _words.alpha = 0f; _words.blocksRaycasts = false; var mid = new Vector2(0.5f, 0.5f);
            UiKit.Label("Title", _card, mid, new Vector2(0f, 96f), new Vector2(1500f, 90f), "A LOOK AT THE SUMMIT", 60, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            UiKit.Picture("Rule", _card, mid, new Vector2(0f, 42f), new Vector2(460f, 3f), ProceduralUiIcons.SoftGlow, UiKit.Gold);
            UiKit.Label("Line", _card, mid, new Vector2(0f, -8f), new Vector2(1500f, 50f), UiKit.Shine("At the end of the road you will carry *all five voices*, and three skills."), 34, UiKit.Ivory);
            UiKit.Box("Skills", _card, mid, new Vector2(0f, -86f), Vector2.zero).gameObject.AddComponent<KeyLine>().Set("[L] Wind Dash      [K] Spirit Arc      [Q] Chord Smash", 26, UiKit.Soft);
        }

        private static IEnumerator Fade(CanvasGroup g, float to, float seconds)
        {
            float from = g.alpha; for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { if (g == null) yield break; g.alpha = Mathf.Lerp(from, to, UiKit.Ease(t / seconds)); yield return null; }
            if (g != null) g.alpha = to;
        }

        public static string Clock(float seconds) => $"{Mathf.FloorToInt(seconds / 60f)}:{Mathf.FloorToInt(seconds % 60f):00}";
    }
}
