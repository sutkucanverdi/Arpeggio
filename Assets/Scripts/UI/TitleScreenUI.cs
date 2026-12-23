using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>First thing the player sees: the lake at dusk, Kuro-Neko playing, and the song's name.</summary>
    public class TitleScreenUI : MonoBehaviour
    {
        private RectTransform _front, _page; private CanvasGroup _group, _frontGroup; private MenuList _menu; private Text _logo; private float _age; private bool _leaving;
        private readonly RectTransform[] _staff = new RectTransform[5];

        private void Awake()
        {
            _group = gameObject.AddComponent<CanvasGroup>(); _front = UiKit.Fill("Front", transform); _frontGroup = _front.gameObject.AddComponent<CanvasGroup>(); var left = new Vector2(0f, 0.5f);
            UiKit.Picture("ShadeA", _front, left, new Vector2(180f, 0f), new Vector2(1900f, 1700f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0.01f, 0.05f, 0.86f)); UiKit.Picture("ShadeB", _front, new Vector2(0.5f, 0f), new Vector2(0f, -60f), new Vector2(2600f, 420f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0.01f, 0.05f, 0.80f));
            for (int i = 0; i < 5; i++) _staff[i] = UiKit.Picture("Staff", _front, left, new Vector2(520f, 262f - i * 21f), new Vector2(980f, 2f), ProceduralUiIcons.SoftGlow, new Color(1f, 0.86f, 0.62f, 0.55f)).rectTransform; // the logo sits on a staff
            _logo = UiKit.Label("Logo", _front, left, new Vector2(520f, 222f), new Vector2(980f, 170f), "ARPEGGIO", 138, new Color(1f, 0.96f, 0.88f), TextAnchor.MiddleCenter, true); _logo.horizontalOverflow = HorizontalWrapMode.Overflow; _logo.gameObject.AddComponent<Outline>().effectColor = new Color(0.30f, 0.12f, 0.10f, 0.35f);
            for (int i = 0; i < 5; i++) { float x = 128f + i * 196f, y = 184f + new[] { 0f, 16f, 34f, 58f, 78f }[i]; var n = UiKit.Picture("Note", _front, left, new Vector2(x, y + 96f), new Vector2(40f, 44f), ProceduralUiIcons.NoteGlyph, UiKit.Gold); n.gameObject.AddComponent<FloatingNote>().phase = i * 0.8f; }
            UiKit.Label("Sub", _front, left, new Vector2(520f, 118f), new Vector2(980f, 44f), "The Song the Valley Forgot", 36, new Color(1f, 0.80f, 0.66f), TextAnchor.MiddleCenter, true);
            _menu = MenuList.Make(_front, left, new Vector2(258f, 6f), 42, 68f, true); bool save = ArpeggioSession.HasDiskSave();
            if (save) _menu.Add(() => "Continue", _ => Leave(false));
            _menu.Add(() => "New Game", _ => { if (save) Page(BuildConfirm); else Leave(true); }).Add(() => "Controls", _ => Page(p => MenuUI.BuildControls(p, ClosePage))).Add(() => "Settings", _ => Page(p => MenuUI.BuildSettings(p, ClosePage))).Add(() => "Quit", _ => Application.Quit());
            UiKit.Box("Keys", _front, new Vector2(0f, 0f), new Vector2(520f, 116f), Vector2.zero).gameObject.AddComponent<KeyLine>().Set("[W] [S]  Choose        [Enter]  Select", 22, UiKit.Soft);
            if (save) UiKit.Label("SaveInfo", _front, new Vector2(0f, 0f), new Vector2(520f, 66f), new Vector2(900f, 34f), ArpeggioSession.DescribeSave(), 23, UiKit.Soft, TextAnchor.MiddleCenter);
        }

        private void BuildConfirm(Transform p)
        {
            MenuUI.Heading(p, "Begin again?", "Your saved journey stays until you light the first Spirit Spring of the new one."); var m = MenuList.Make(p, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), 40, 74f, false); m.Back = ClosePage; m.Add(() => "Keep my journey", _ => ClosePage()).Add(() => "Start a new one", _ => { ClosePage(); Leave(true); });
        }

        private void Page(System.Action<Transform> build) { _menu.Live = false; _page = UiKit.Fill("Page", transform); var v = _page.gameObject.AddComponent<Image>(); v.color = new Color(UiKit.Night.r, UiKit.Night.g, UiKit.Night.b, 0.955f); build(_page); }
        private void ClosePage() { if (_page != null) Destroy(_page.gameObject); _page = null; _menu.Live = true; }
        private void Leave(bool fresh) { if (_leaving) return; _leaving = true; _menu.Live = false; StartCoroutine(Go(fresh)); }

        private IEnumerator Go(bool fresh)
        {
            ArpeggioMusicManager.Instance?.PlayGateUnseal(); for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 1.6f) { _group.alpha = 1f - t; yield return null; }
            _group.alpha = 0f; _group.blocksRaycasts = false; if (fresh) GameManager.Instance?.BeginStoryFromTitle(true); else GameManager.Instance?.ContinueSavedGame();
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime; _frontGroup.alpha = _page != null ? 0f : 1f; if (_leaving) return; _group.alpha = UiKit.Ease((_age - 0.4f) / 1.4f);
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
