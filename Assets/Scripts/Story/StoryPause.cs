using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// The pause menu of the story: films, talks, skill cards and Master Toker's strike. The normal pause belongs to moments in which the cat can be moved.
    /// Lives on its own canvas above the film, so it works on the title screen as well.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class StoryPause : MonoBehaviour
    {
        private static StoryPause _here;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _here = null;

        /// <summary>True while the menu is open, and in the frame that closes it: that key belongs to the menu.</summary>
        public static bool Holds => _here != null && (_here._on || Time.frameCount <= _here._frame);

        private CinemaDirector _cinema; private CanvasGroup _group; private RectTransform _page; private bool _on; private int _frame = -1; private float _open;

        public static void Make(CinemaDirector cinema)
        {
            var go = new GameObject("StoryPause"); go.transform.SetParent(cinema.transform, false); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 500;
            var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 0.5f; go.AddComponent<GraphicRaycaster>();
            var p = go.AddComponent<StoryPause>(); p._cinema = cinema; p._group = go.AddComponent<CanvasGroup>(); p._group.alpha = 0f; p._group.blocksRaycasts = false; UiKit.Fill("Veil", go.transform).gameObject.AddComponent<Image>().color = new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.955f); _here = p;
        }

        private void OnDestroy() { if (_here == this) _here = null; if (_on) { AudioListener.pause = false; Time.timeScale = 1f; } }

        private static bool Told(GameManager gm) => gm.IsDialogueOpen && !(SongStones.Instance != null && SongStones.Instance.IsOpen); // the singing stones have their own way out

        private void Update()
        {
            _open = Mathf.MoveTowards(_open, _on ? 1f : 0f, Time.unscaledDeltaTime * 5f); _group.alpha = UiKit.Ease(_open);
            var gm = GameManager.Instance; if (_on || gm == null || Time.frameCount <= _frame || !GameInput.PauseDown) return;
            if (!gm.IsMenuOpen && !gm.IsTransitioning && (_cinema.CanPause || Told(gm))) Open();
        }

        private void Open()
        {
            _on = true; _group.blocksRaycasts = true; GameManager.Instance.SetMenuOpen(true); Time.timeScale = 0f; AudioListener.pause = _cinema.CanPause; // the cuts of a film lie on its music
            ArpeggioMusicManager.Instance?.PlayTick(2); Front();
        }

        private void Close()
        {
            _on = false; _frame = Time.frameCount; _group.blocksRaycasts = false; if (_page != null) Destroy(_page.gameObject); _page = null;
            AudioListener.pause = false; Time.timeScale = 1f; _cinema.Resume(); GameManager.Instance.SetMenuOpen(false);
        }

        private RectTransform Page() { if (_page != null) Destroy(_page.gameObject); return _page = UiKit.Fill("Page", transform); }

        private void Front()
        {
            var page = Page(); MenuUI.Heading(page, "Rest", "A rest is also music."); var talk = DialogueUI.Instance; bool film = _cinema.CanPause;
            var m = MenuList.Make(page, new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), 38, 66f, false); m.Back = Close; m.Add(() => "Continue", _ => Close());
            if (film) m.Add(() => "Skip this scene", _ => { Close(); _cinema.SkipNow(); }); else if (talk != null && talk.IsPlaying) m.Add(() => "Skip this talk", _ => { Close(); talk.SkipNow(); });
            m.Add(() => "Controls", _ => MenuUI.BuildControls(Page(), Front)).Add(() => "Settings", _ => MenuUI.BuildSettings(Page(), Front)).Add(() => "Title Screen", _ => { Close(); _cinema.Halt(); GameManager.Instance.ReturnToMainMenu(); });
        }
    }
}
