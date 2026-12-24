using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>What the melody game shows: a note over every stone, an arrow over the chosen one, and the verse so far.</summary>
    public class StoneChoirUI : MonoBehaviour
    {
        private class View { public RectTransform root; public Image glow, ring, disc, plate; public Text name, number; public float size = 1f; }
        private CanvasGroup _group; private RectTransform _rt, _arrow; private readonly View[] _views = new View[5]; private readonly Image[] _dots = new Image[5], _rims = new Image[5];
        private Text _text, _verse; private KeyLine _keys; private float _open, _arrowX; private bool _wasOpen;

        private void Awake()
        {
            _rt = (RectTransform)transform; _group = gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; Vector2 mid = new Vector2(0.5f, 0.5f), top = new Vector2(0.5f, 1f), low = new Vector2(0.5f, 0f);
            UiKit.Picture("Band", transform, top, new Vector2(0f, -110f), new Vector2(2100f, 460f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.02f, 0.96f));
            _verse = UiKit.Label("Verse", transform, top, new Vector2(0f, -58f), new Vector2(600f, 36f), "", 25, UiKit.Gold, TextAnchor.MiddleCenter, true);
            _text = UiKit.Label("Text", transform, top, new Vector2(0f, -112f), new Vector2(1200f, 60f), "", 40, UiKit.Ivory);
            for (int i = 0; i < 5; i++) { _rims[i] = UiKit.Picture("Rim" + i, transform, top, Vector2.zero, Vector2.one * 42f, ProceduralUiIcons.Disc, Color.white); _dots[i] = UiKit.Picture("Dot" + i, transform, top, Vector2.zero, Vector2.one * 34f, ProceduralUiIcons.Disc, Color.white); }
            for (int i = 0; i < 5; i++)
            {
                var v = _views[i] = new View { root = UiKit.Box("Note" + i, transform, mid, Vector2.zero, Vector2.zero) };
                v.glow = UiKit.Picture("Glow", v.root, mid, Vector2.zero, Vector2.one * 270f, ProceduralUiIcons.SoftGlow, Color.white);
                v.ring = UiKit.Picture("Ring", v.root, mid, Vector2.zero, Vector2.one * 116f, ProceduralUiIcons.Disc, Color.white);
                v.disc = UiKit.Picture("Disc", v.root, mid, Vector2.zero, Vector2.one * 104f, ProceduralUiIcons.Disc, new Color(0.05f, 0.04f, 0.12f, 0.96f));
                v.name = UiKit.Label("Name", v.root, mid, Vector2.zero, new Vector2(110f, 60f), SongStones.Names[i], 40, SongStones.Tints[i], TextAnchor.MiddleCenter, true);
                v.plate = UiKit.Picture("Plate", v.root, mid, new Vector2(0f, -78f), Vector2.one * 38f, ProceduralUiIcons.Disc, new Color(0.03f, 0.03f, 0.08f, 0.85f));
                v.number = UiKit.Label("Number", v.root, mid, new Vector2(0f, -77f), new Vector2(60f, 36f), (i + 1).ToString(), 27, UiKit.Ivory);
            }
            _arrow = UiKit.Picture("Arrow", transform, mid, Vector2.zero, Vector2.one * 58f, ProceduralUiIcons.StepGlyph, UiKit.Gold).rectTransform; _arrow.localRotation = Quaternion.Euler(0f, 0f, 180f);
            UiKit.Picture("LowBand", transform, low, new Vector2(0f, 84f), new Vector2(1900f, 260f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.02f, 0.96f));
            _keys = UiKit.Box("Keys", transform, low, new Vector2(0f, 84f), Vector2.zero).gameObject.AddComponent<KeyLine>(); _keys.Set("[A] [D] Choose       [E|A] Play       [R] Listen again       [Esc|B] Leave", 32, UiKit.Ivory);
        }

        private void LateUpdate()
        {
            var game = SongStones.Instance; bool on = game != null && game.IsOpen; float dt = Time.unscaledDeltaTime;
            _open = Mathf.MoveTowards(_open, on ? 1f : 0f, dt * 3.4f); _group.alpha = UiKit.Ease(_open); var cam = Camera.main; if (game == null || _open <= 0f || cam == null) { _wasOpen = false; return; }

            _text.text = UiKit.Shine(game.Message); _verse.text = $"VERSE {game.VerseNumber} / {game.VerseCount}"; int n = game.Notes.Length;
            for (int i = 0; i < 5; i++)
            {
                bool used = i < n, done = used && i < Mathf.Max(game.At, game.Singing ? game.Sung : 0); _rims[i].enabled = _dots[i].enabled = used; if (!used) continue;
                var at = new Vector2((i - (n - 1) * 0.5f) * 62f, -174f); _rims[i].rectTransform.anchoredPosition = _dots[i].rectTransform.anchoredPosition = at; Color c = SongStones.Tints[game.Notes[i]];
                _rims[i].color = done ? Color.white : !game.Singing && i == game.At ? UiKit.Gold : new Color(1f, 1f, 1f, 0.45f); _dots[i].color = done ? c : new Color(0.06f, 0.05f, 0.13f, 1f);
            }

            var area = _rt.rect; int help = game.Help; float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f), row = game.Stone(0).transform.position.y + 3.05f; Vector2 chosen = Vector2.zero;
            for (int i = 0; i < 5; i++)
            {
                var v = _views[i]; var stone = game.Stone(i); Vector3 s = stone.transform.position; Vector3 p = cam.WorldToViewportPoint(new Vector3(s.x, row, s.z)); var at = new Vector2((p.x - 0.5f) * area.width, (p.y - 0.5f) * area.height);
                bool mine = i == game.Chosen && !game.Singing, here = i == game.Chosen; float lit = Mathf.Sqrt(stone.Lit); v.root.anchoredPosition = at; if (here) chosen = at; Color c = SongStones.Tints[i];
                v.size = Mathf.Lerp(v.size, (mine ? 1.20f : 0.94f) + lit * 0.24f, 1f - Mathf.Exp(-16f * dt)); v.root.localScale = Vector3.one * v.size;
                v.ring.color = i == help ? Color.Lerp(UiKit.Gold, Color.white, beat) : mine ? Color.white : new Color(c.r, c.g, c.b, 0.80f); v.disc.color = Color.Lerp(new Color(0.05f, 0.04f, 0.12f, 0.96f), c * 0.72f + Color.black * 0.28f, lit); v.name.color = Color.Lerp(c, Color.white, Mathf.Clamp01(lit * 3f));
                v.glow.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(lit + (mine ? 0.45f : 0f) + (i == help ? 0.75f + 0.25f * beat : 0f))); if (i == help) v.root.localScale *= 1.10f + 0.16f * beat;
                v.number.enabled = v.plate.enabled = !GameInput.PadActive;
            }
            _arrowX = _wasOpen ? Mathf.Lerp(_arrowX, chosen.x, 1f - Mathf.Exp(-22f * dt)) : chosen.x; _wasOpen = true;
            _arrow.localScale = Vector3.one * (game.Singing ? 0.001f : 1f); _arrow.anchoredPosition = new Vector2(_arrowX, chosen.y + 108f + 6f * Mathf.Sin(Time.unscaledTime * 5f));

            if (on && GameInput.Clicked(out var mouse)) for (int i = 0; i < 5; i++) if (Vector2.Distance(mouse, _views[i].root.position) < 66f * _views[i].root.lossyScale.x) { game.Strike(i); break; }
        }
    }
}
