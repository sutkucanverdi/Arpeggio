using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>After the last note.</summary>
    public class VictoryUI : MonoBehaviour
    {
        private CanvasGroup _g; private bool _built, _chapter; private MenuList _choice;
        private void Awake() { _g = gameObject.AddComponent<CanvasGroup>(); _g.alpha = 0f; _g.blocksRaycasts = false; }
        private void Update()
        {
            var gm = GameManager.Instance; if (DemoTour.ChapterOver != _chapter) Chapter(gm); if (_chapter) { _g.alpha = Mathf.MoveTowards(_g.alpha, 1f, Time.unscaledDeltaTime * 1.6f); return; }
            bool on = gm != null && gm.IsVictory && !gm.IsCutsceneOpen; _g.alpha = Mathf.MoveTowards(_g.alpha, on ? 1f : 0f, Time.unscaledDeltaTime * 0.8f); if (!on || _built) return; _built = true; _g.blocksRaycasts = true;
            var v = UiKit.Fill("Veil", transform).gameObject.AddComponent<Image>(); v.color = new Color(0.02f, 0.02f, 0.07f, 0.84f); MenuUI.Heading(transform, "Harmony Restored", "The valley sings again."); if (DemoTour.On) { Demo(gm); return; } UiKit.Label("Stats", transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(1200f, 60f), UiKit.Shine($"Voices  *5*/5        Quests  *{Quests.DoneCount()}*/{Quests.All.Length}        Golden strings  *{Mathf.Min(5, ArpeggioSession.Count("q_strings"))}*/5"), 34, UiKit.Ivory);
            var m = MenuList.Make(transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), 40, 70f, false); m.Add(() => "Title Screen", _ => gm.ReturnToMainMenu());
        }

        /// <summary>The end of the short demo: which voices are home, and three ways to go on.</summary>
        private void Chapter(GameManager gm)
        {
            _chapter = DemoTour.ChapterOver; _g.blocksRaycasts = _chapter; if (!_chapter) { foreach (Transform t in transform) Destroy(t.gameObject); _g.alpha = 0f; return; }
            var v = UiKit.Fill("Veil", transform).gameObject.AddComponent<Image>(); v.color = new Color(0.02f, 0.02f, 0.07f, 0.88f); MenuUI.Heading(transform, "The Journey Goes On", "This was the first chapter. The valley is long, and it is listening now."); var mid = new Vector2(0.5f, 0.5f);
            string[] name = { "Do", "Re", "Mi", "Sol", "La" };
            for (int i = 0; i < 5; i++)
            {
                bool home = i < 2; var at = new Vector2((i - 2) * 172f, 178f); var c = VoiceBell.Tints[i]; if (home) UiKit.Picture("Glow", transform, mid, at, Vector2.one * 230f, ProceduralUiIcons.SoftGlow, new Color(c.r, c.g, c.b, 0.42f));
                UiKit.Picture("Ring", transform, mid, at, Vector2.one * 112f, home ? ProceduralUiIcons.RingGold : ProceduralUiIcons.SoftRing, home ? Color.white : new Color(0.62f, 0.66f, 0.80f, 0.30f)); var n = UiKit.Picture("Note", transform, mid, at, Vector2.one * 56f, ProceduralUiIcons.NoteGlyph, home ? c : new Color(0.62f, 0.66f, 0.80f, 0.32f)); if (home) n.gameObject.AddComponent<FloatingNote>().phase = i * 1.3f;
                UiKit.Label("Name", transform, mid, at + new Vector2(0f, -84f), new Vector2(160f, 34f), name[i], 26, home ? UiKit.Ivory : new Color(0.62f, 0.66f, 0.80f, 0.55f), TextAnchor.MiddleCenter, true);
            }
            UiKit.Label("Time", transform, mid, new Vector2(0f, 26f), new Vector2(900f, 36f), UiKit.Shine($"Demo time  *{DemoTour.Clock(DemoTour.Seconds)}*"), 24, UiKit.Soft); bool room = ArpeggioSession.FirstFree() >= 0;
            var m = _choice = MenuList.Make(transform, mid, new Vector2(0f, -76f), 40, 70f, false);
            if (room) m.Add(() => "Walk on from here", _ => Pick(() => DemoTour.WalkOn())); else m.Add(() => "Start the full journey", _ => Pick(() => { DemoTour.WantsFullGame = true; Home(gm); }));
            m.Add(() => "Challenge the Guardian", _ => Pick(DemoTour.ToTheSummit)).Add(() => "Title Screen", _ => Pick(() => Home(gm)));
            UiKit.Label("Foot", transform, mid, new Vector2(0f, -330f), new Vector2(1500f, 36f), room ? "Whoever walks on keeps everything: the demo becomes a saved journey of its own." : "Every place for a journey is taken, so this demo cannot be saved.", 23, UiKit.Soft);
        }

        private static void Home(GameManager gm) { gm.SetTravelling(false); gm.ReturnToMainMenu(); }

        private void Pick(System.Action go) { if (!_choice.Live) return; _choice.Live = false; go(); }

        private void Demo(GameManager gm)
        {
            var mid = new Vector2(0.5f, 0.5f); UiKit.Label("Wait", transform, mid, new Vector2(0f, 130f), new Vector2(1500f, 60f), "The whole valley is waiting for you.", 42, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            UiKit.Label("More", transform, mid, new Vector2(0f, 76f), new Vector2(1500f, 44f), "Four towns, their people and their quests, caves, towers and a wall under the moon.", 27, UiKit.Soft); UiKit.Label("Time", transform, mid, new Vector2(0f, 24f), new Vector2(900f, 36f), UiKit.Shine($"Demo time  *{DemoTour.Clock(DemoTour.Seconds)}*"), 24, UiKit.Soft);
            var m = MenuList.Make(transform, mid, new Vector2(0f, -76f), 40, 70f, false); m.Add(() => "Start the full journey", _ => { DemoTour.WantsFullGame = true; gm.ReturnToMainMenu(); }).Add(() => "Title Screen", _ => gm.ReturnToMainMenu());
        }
    }
}
