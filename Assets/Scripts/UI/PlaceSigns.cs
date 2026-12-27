using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>Round signs over springs, skill gates and safe holes, with a word under each.</summary>
    public class PlaceSigns : MonoBehaviour
    {
        private class View { public RectTransform root; public CanvasGroup group; public Image glow, ring, glyph; public Text label; public WorldSign of; public float show, quiet; }
        private readonly List<View> _views = new List<View>(); private RectTransform _rt; private OriHudUI _hud;
        private static readonly Color Heart = new Color(1f, 0.42f, 0.46f), Skill = new Color(0.50f, 0.94f, 1f), Safe = new Color(0.56f, 1f, 0.74f);

        private void Awake() { _rt = (RectTransform)transform; _hud = GetComponentInParent<OriHudUI>(); for (int i = 0; i < 4; i++) _views.Add(Make()); }

        private View Make()
        {
            var mid = new Vector2(0.5f, 0.5f); var v = new View { root = UiKit.Box("Sign", transform, mid, Vector2.zero, Vector2.zero) }; v.group = v.root.gameObject.AddComponent<CanvasGroup>(); v.group.alpha = 0f;
            v.glow = UiKit.Picture("Glow", v.root, mid, Vector2.zero, new Vector2(190f, 190f), ProceduralUiIcons.SoftGlow, Color.white); UiKit.Picture("Disc", v.root, mid, Vector2.zero, new Vector2(74f, 74f), ProceduralUiIcons.Disc, new Color(0.05f, 0.03f, 0.10f, 0.92f));
            v.ring = UiKit.Picture("Ring", v.root, mid, Vector2.zero, new Vector2(84f, 84f), ProceduralUiIcons.RingGold, Color.white); v.glyph = UiKit.Picture("Glyph", v.root, mid, Vector2.zero, new Vector2(42f, 42f), ProceduralUiIcons.HeartGlyph, Color.white);
            UiKit.Picture("Band", v.root, mid, new Vector2(0f, -62f), new Vector2(420f, 96f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.03f, 1f)); v.label = UiKit.Label("Label", v.root, mid, new Vector2(0f, -62f), new Vector2(400f, 40f), "", 28, UiKit.Ivory, TextAnchor.MiddleCenter, true); return v;
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance; var cam = Camera.main; if (gm == null || gm.Player == null || cam == null) return; Vector3 cat = gm.Player.transform.position; float dt = Time.unscaledDeltaTime;
            foreach (var s in WorldSign.All) if (Near(s, cat) && _views.Find(v => v.of == s) == null) { var free = _views.Find(v => v.of == null); if (free != null) Dress(free, s); }
            foreach (var v in _views)
            {
                if (v.of == null) { v.group.alpha = 0f; continue; }
                Vector3 p = cam.WorldToViewportPoint(v.of.transform.position); bool on = v.of.isActiveAndEnabled && Near(v.of, cat) && p.x > 0.07f && p.x < 0.93f; v.show = Mathf.MoveTowards(v.show, on ? 1f : 0f, dt * 3f); if (!on && v.show <= 0f) { v.of = null; continue; }
                var area = _rt.rect; float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f), down = v.of.What == WorldSign.Kind.Down ? 7f * Mathf.Sin(Time.unscaledTime * 4f) : 0f;
                v.root.anchoredPosition = new Vector2((p.x - 0.5f) * area.width, Mathf.Min((p.y - 0.5f) * area.height, area.height * 0.5f - 190f) + 3f * Mathf.Sin(Time.unscaledTime * 1.7f)); v.glyph.rectTransform.anchoredPosition = new Vector2(0f, down);
                Vector2 at = v.root.anchoredPosition; bool under = Mathf.Abs(at.x) < 520f && _hud.TitleShown > 0.05f || at.x < -380f && at.y > 230f; /* the cat's own corner */ v.quiet = Mathf.MoveTowards(v.quiet, under ? 1f : 0f, dt * 3f); v.group.alpha = UiKit.Ease(v.show) * (1f - v.quiet); /* a region's name goes first */ v.root.localScale = Vector3.one * (0.85f + 0.35f * UiKit.Ease(v.show)); Paint(v, breath);
            }
        }

        private static bool Near(WorldSign s, Vector3 cat) => s.Wanted && !(GameManager.Instance.Boss != null && GameManager.Instance.Boss.IsActive) && Mathf.Abs(s.transform.position.x - cat.x) < 15f && Mathf.Abs(s.transform.position.y - 3f - cat.y) < 8f;

        private static void Dress(View v, WorldSign s)
        {
            v.of = s; v.show = 0f; v.glyph.sprite = s.What == WorldSign.Kind.Save ? ProceduralUiIcons.HeartGlyph : s.What == WorldSign.Kind.Skill ? ProceduralUiIcons.Star : ProceduralUiIcons.StepGlyph;
            v.glyph.rectTransform.localRotation = Quaternion.Euler(0f, 0f, s.What == WorldSign.Kind.Down ? 180f : 0f); v.glyph.rectTransform.sizeDelta = Vector2.one * (s.What == WorldSign.Kind.Skill ? 56f : 42f);
        }

        private static void Paint(View v, float breath)
        {
            Color c = v.of.What == WorldSign.Kind.Save ? v.of.Lit ? UiKit.Gold : Heart : v.of.What == WorldSign.Kind.Skill ? Skill : Safe; v.glyph.color = c; v.label.text = v.of.Label; v.label.color = Color.white; v.glow.color = new Color(c.r, c.g, c.b, (v.of.Lit ? 0.16f : 0.30f) + 0.22f * breath);
        }
    }
}
