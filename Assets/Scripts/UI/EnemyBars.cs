using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>Life of the raiders, drawn on the screen above their heads. A bar appears with the first blow and leaves when the fight is over.</summary>
    public class EnemyBars : MonoBehaviour
    {
        private class Bar
        {
            public BeastEnemyController who; public RectTransform root; public CanvasGroup group; public Image fill, ghost, tip, gem, glow; public readonly List<Image> cuts = new List<Image>();
            public float shown = 1f, trail = 1f, pop, gone, hold; public Vector3 at; public int hp = -1;
        }
        private const float W = 152f, H = 27f, Inner = W - 14f; private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private readonly List<Bar> _bars = new List<Bar>();

        private Bar Make(BeastEnemyController who)
        {
            var b = new Bar { who = who, root = UiKit.Box("RaiderBar", transform, Mid, Vector2.zero, new Vector2(W, H)) }; b.group = b.root.gameObject.AddComponent<CanvasGroup>(); b.group.alpha = 0f;
            b.glow = UiKit.Picture("Glow", b.root, Mid, Vector2.zero, new Vector2(W * 1.5f, H * 4f), ProceduralUiIcons.SoftGlow, Color.clear);
            UiKit.Picture("Frame", b.root, Mid, Vector2.zero, new Vector2(W, H), ProceduralUiIcons.Pill((int)W, (int)H, true), new Color(1f, 0.92f, 0.84f));
            b.ghost = Fill("Ghost", b.root, new Color(1f, 0.93f, 0.78f, 0.90f)); b.fill = Fill("Fill", b.root, Color.white);
            for (int i = 1; i < who.MaxHp; i++) b.cuts.Add(UiKit.Picture("Cut", b.root, Mid, new Vector2(-Inner * 0.5f + Inner * i / who.MaxHp, 0f), new Vector2(1.6f, 11f), ProceduralUiIcons.WhiteRect, new Color(0.05f, 0.02f, 0.08f, 0.45f)));
            b.tip = UiKit.Picture("Tip", b.root, Mid, Vector2.zero, new Vector2(18f, 36f), ProceduralUiIcons.SoftGlow, Color.clear);
            b.gem = UiKit.Picture("Guard", b.root, Mid, new Vector2(-W * 0.5f - 9f, 0f), Vector2.one * 40f, ProceduralUiIcons.Cell, new Color(0.74f, 0.50f, 1f)); _bars.Add(b); return b;
        }

        private static Image Fill(string n, Transform t, Color c)
        {
            var i = UiKit.Picture(n, t, Mid, Vector2.zero, new Vector2(Inner, 13f), ProceduralUiIcons.Pill((int)Inner, 13, false), c); i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; return i;
        }

        private void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return; float dt = Time.unscaledDeltaTime; var area = ((RectTransform)transform).rect;
            foreach (var e in BeastEnemyController.All) if (Time.time - e.TouchedAt < 0.25f && !_bars.Exists(b => b.who == e)) Make(e);
            for (int i = _bars.Count - 1; i >= 0; i--)
            {
                var b = _bars[i]; bool alive = b.who != null && !b.who.IsDead; if (alive) b.at = b.who.BarPoint; else b.gone += dt; int hp = b.who != null ? b.who.Hp : 0; float want = b.who != null ? (float)hp / b.who.MaxHp : 0f;
                if (hp != b.hp) { if (b.hp >= 0 && hp < b.hp || b.hp < 0) { b.pop = 1f; b.hold = 0.28f; } b.hp = hp; } b.pop = Mathf.MoveTowards(b.pop, 0f, dt * 4.5f);
                b.shown = Mathf.MoveTowards(b.shown, want, dt * 6f); if ((b.hold -= dt) < 0f) b.trail = Mathf.Max(b.shown, Mathf.MoveTowards(b.trail, b.shown, dt * 1.3f)); if (b.trail < b.shown) b.trail = b.shown;
                bool show = alive ? Time.time - b.who.TouchedAt < 4.5f : b.gone < 0.30f; b.group.alpha = Mathf.MoveTowards(b.group.alpha, show ? 1f : 0f, dt * (show ? 9f : 3.2f)); if (!show && b.group.alpha <= 0f) { Destroy(b.root.gameObject); _bars.RemoveAt(i); continue; }

                b.fill.fillAmount = b.shown; b.ghost.fillAmount = b.trail; bool open = alive && b.who.IsOpen, guard = alive && b.who.HasGuard && !open;
                Color c = open ? new Color(1f, 0.80f, 0.30f) : Color.Lerp(new Color(1f, 0.20f, 0.30f), new Color(1f, 0.44f, 0.52f), want); b.fill.color = Color.Lerp(c, Color.white, b.pop * 0.75f); b.glow.color = new Color(c.r, c.g, c.b, 0.10f + b.pop * 0.42f + (open ? 0.18f : 0f));
                b.tip.rectTransform.anchoredPosition = new Vector2(-Inner * 0.5f + Inner * b.shown, 0f); b.tip.color = new Color(1f, 0.90f, 0.82f, b.shown > 0.02f && b.shown < 0.99f ? 0.55f + b.pop * 0.45f : 0f); b.gem.enabled = guard;
                float over = 1f + b.pop * 0.20f - (alive ? 0f : b.gone * 0.4f); b.root.localScale = new Vector3(over, over, 1f);
                Vector3 v = cam.WorldToViewportPoint(b.at); b.root.anchoredPosition = new Vector2((v.x - 0.5f) * area.width + Mathf.Sin(Time.unscaledTime * 70f) * b.pop * 3.5f, (v.y - 0.5f) * area.height); if (v.z < 0f || GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) b.group.alpha = 0f;
            }
        }
    }
}
