using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>First thing the player sees: the lake at dusk, Kuro-Neko playing, and the song's name.</summary>
    public class TitleScreenUI : MonoBehaviour
    {
        private RectTransform _front, _page; private CanvasGroup _group, _frontGroup; private MenuList _menu; private Text _logo; private float _age; private bool _leaving, _demo;
        private readonly RectTransform[] _staff = new RectTransform[5];

        private void Awake()
        {
            _group = gameObject.AddComponent<CanvasGroup>(); _front = UiKit.Fill("Front", transform); _frontGroup = _front.gameObject.AddComponent<CanvasGroup>(); var left = new Vector2(0f, 0.5f);
            UiKit.Picture("ShadeA", _front, left, new Vector2(180f, 0f), new Vector2(1900f, 1700f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0.01f, 0.05f, 0.86f)); UiKit.Picture("ShadeB", _front, new Vector2(0.5f, 0f), new Vector2(0f, -60f), new Vector2(2600f, 420f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0.01f, 0.05f, 0.80f));
            for (int i = 0; i < 5; i++) _staff[i] = UiKit.Picture("Staff", _front, left, new Vector2(520f, 262f - i * 21f), new Vector2(980f, 2f), ProceduralUiIcons.SoftGlow, new Color(1f, 0.86f, 0.62f, 0.55f)).rectTransform; // the logo sits on a staff
            _logo = UiKit.Label("Logo", _front, left, new Vector2(520f, 222f), new Vector2(980f, 170f), "ARPEGGIO", 138, new Color(1f, 0.96f, 0.88f), TextAnchor.MiddleCenter, true); _logo.horizontalOverflow = HorizontalWrapMode.Overflow; _logo.gameObject.AddComponent<Outline>().effectColor = new Color(0.30f, 0.12f, 0.10f, 0.35f);
            for (int i = 0; i < 5; i++) { float x = 128f + i * 196f, y = 184f + new[] { 0f, 16f, 34f, 58f, 78f }[i]; var n = UiKit.Picture("Note", _front, left, new Vector2(x, y + 96f), new Vector2(40f, 44f), ProceduralUiIcons.NoteGlyph, UiKit.Gold); n.gameObject.AddComponent<FloatingNote>().phase = i * 0.8f; }
            UiKit.Label("Sub", _front, left, new Vector2(520f, 118f), new Vector2(980f, 44f), "The Song the Valley Forgot", 36, new Color(1f, 0.80f, 0.66f), TextAnchor.MiddleCenter, true);
            _menu = MenuList.Make(_front, left, new Vector2(258f, 18f), 38, 53f, true); int last = ArpeggioSession.LastPlayed(); bool save = last >= 0;
            if (save) _menu.Add(() => "Continue", _ => Leave(false, ArpeggioSession.LastPlayed())).Add(() => "Journeys", _ => Journeys(SaveSlotsUI.Mode.Open, ArpeggioSession.LastPlayed()));
            _menu.Add(() => "New Game", _ => { if (ArpeggioSession.HasDiskSave()) Journeys(SaveSlotsUI.Mode.New, Mathf.Max(0, ArpeggioSession.FirstFree())); else Leave(true, 0); }).Add(() => "Short Demo", _ => { _demo = true; Leave(true, 0); }).Add(() => "Controls", _ => Page(p => MenuUI.BuildControls(p, ClosePage))).Add(() => "Settings", _ => Page(p => MenuUI.BuildSettings(p, ClosePage))).Add(() => "Credits", _ => Page(p => MenuUI.BuildCredits(p, ClosePage))).Add(() => "Quit", _ => Application.Quit());
            UiKit.Box("Keys", _front, new Vector2(0f, 0f), new Vector2(520f, 116f), Vector2.zero).gameObject.AddComponent<KeyLine>().Set("[W] [S]  Choose        [Enter]  Select", 22, UiKit.Soft);
            UiKit.Label("Version", _front, new Vector2(1f, 0f), new Vector2(-90f, 30f), new Vector2(160f, 26f), "v" + Application.version, 18, UiKit.Soft, TextAnchor.MiddleRight); Shelf();
        }

        // The saved journeys, small, on the title itself. A click opens them.
        private RectTransform _shelf; private readonly System.Collections.Generic.List<(RectTransform card, int slot)> _shelfCards = new System.Collections.Generic.List<(RectTransform, int)>();
        private void Shelf()
        {
            _shelfCards.Clear(); if (_shelf != null) Destroy(_shelf.gameObject); _shelf = UiKit.Box("Shelf", _front, new Vector2(1f, 0f), Vector2.zero, Vector2.zero); int k = 0; bool any = ArpeggioSession.HasDiskSave(); if (!any) return;
            for (int i = ArpeggioSession.SlotCount - 1; i >= 0; i--)
            {
                var s = ArpeggioSession.Look(i); if (s == null) continue; int slot = i; var card = UiKit.Box("Save_" + i, _shelf, new Vector2(0.5f, 0.5f), new Vector2(-170f - k * 262f, 158f), new Vector2(244f, 138f)); k++;
                UiKit.Picture("Frame", card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(248f, 142f), null, new Color(1f, 0.84f, 0.56f, 0.55f)); var pic = SavePicture.Show(card, s, new Vector2(244f, 138f));
                UiKit.Picture("Shade", card, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(244f, 52f), null, new Color(0.01f, 0.01f, 0.05f, 0.66f)); UiKit.Label("Where", card, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(236f, 26f), SaveSlotsUI.Short(s.wellName), 19, UiKit.Ivory); UiKit.Label("What", card, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(236f, 22f), $"{s.voices} of 5 voices     {SaveSlotsUI.Clock(s.minutes)}", 16, UiKit.Soft);
                _shelfCards.Add((card, slot));
            }
        }

        private void Journeys(SaveSlotsUI.Mode mode, int at) => Page(p => SaveSlotsUI.Build(p, mode, at, slot => { bool there = mode == SaveSlotsUI.Mode.Open && ArpeggioSession.HasSlot(slot); ClosePage(); if (!there) ArpeggioSession.Clear(slot); Leave(!there, slot); }, () => { ClosePage(); if (ArpeggioSession.HasDiskSave()) Shelf(); else UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name); }));

        private void Page(System.Action<Transform> build) { _menu.Live = false; _page = UiKit.Fill("Page", transform); var v = _page.gameObject.AddComponent<Image>(); v.color = new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.955f); build(_page); }
        private void ClosePage() { if (_page != null) Destroy(_page.gameObject); _page = null; _menu.Live = true; }
        private void Leave(bool fresh, int slot) { if (_leaving) return; _leaving = true; _menu.Live = false; StartCoroutine(Go(fresh, slot)); }

        private IEnumerator Go(bool fresh, int slot)
        {
            ArpeggioMusicManager.Instance?.PlayGateUnseal(); for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 1.6f) { _group.alpha = 1f - t; yield return null; }
            _group.alpha = 0f; _group.blocksRaycasts = false; if (_demo) GameManager.Instance?.BeginDemo(); else if (fresh) GameManager.Instance?.BeginStoryFromTitle(true, slot); else GameManager.Instance?.ContinueSavedGame(slot);
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime; if (DemoTour.WantsFullGame && _age > 1.2f && !_leaving && _page == null) { DemoTour.WantsFullGame = false; if (ArpeggioSession.HasDiskSave()) Journeys(SaveSlotsUI.Mode.New, Mathf.Max(0, ArpeggioSession.FirstFree())); else Leave(true, 0); }
            _frontGroup.alpha = _page != null ? 0f : 1f; if (_leaving) return; if (_page == null) { bool click = GameInput.Clicked(out Vector2 at); foreach (var (card, slot) in _shelfCards) { bool on = !GameInput.PadActive && MenuUI.Hit(card, at); card.localScale = Vector3.Lerp(card.localScale, Vector3.one * (on ? 1.06f : 1f), Time.unscaledDeltaTime * 14f); if (on && click && _age > 1f) { Journeys(SaveSlotsUI.Mode.Open, slot); break; } } }
            _group.alpha = UiKit.Ease((_age - 0.4f) / 1.4f);
            for (int i = 0; i < 5; i++) _staff[i].localScale = new Vector3(UiKit.Ease((_age - 0.6f - i * 0.12f) / 1.3f), 1f, 1f); float k = UiKit.Ease((_age - 0.8f) / 1.6f); _logo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.07f, 1f, k); var c = _logo.color; c.a = k; _logo.color = c;
        }
    }

    public class FloatingNote : MonoBehaviour
    {
        public float phase; private RectTransform _rt; private Vector2 _home; private Image _img;
        private void Start() { _rt = (RectTransform)transform; _home = _rt.anchoredPosition; _img = GetComponent<Image>(); }
        private void Update() { float t = Time.unscaledTime * 1.3f - phase; _rt.anchoredPosition = _home + Vector2.up * Mathf.Sin(t) * 9f; _rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f) * 10f); var c = _img.color; c.a = 0.45f + 0.55f * Mathf.Max(0f, Mathf.Sin(t * 1.4f)); _img.color = c; }
    }
}
