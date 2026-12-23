using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>The whole song as one thin line of notes at the top of the screen. Played notes turn gold.</summary>
    public class HarmonyLine : MonoBehaviour
    {
        private readonly List<Image> _dots = new List<Image>();
        private CanvasGroup _group; private Text _streak; private Image _gold; private const float Wide = 760f;

        public static void Build(Transform canvas) => UiKit.Box("HarmonyLine", canvas, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(Wide, 60f)).gameObject.AddComponent<HarmonyLine>();

        private void Update()
        {
            var road = SongRoad.Instance; bool on = road != null && road.Playing && GameManager.Instance.IsGameplayActive;
            if (_group == null) { _group = gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0f; }
            _group.alpha = Mathf.MoveTowards(_group.alpha, on ? 1f : 0f, Time.unscaledDeltaTime * 2.5f); if (road == null || !road.Playing) return;
            if (_dots.Count == 0)
            {
                var mid = new Vector2(0.5f, 0.5f); UiKit.Picture("Shade", transform, mid, Vector2.zero, new Vector2(Wide + 260f, 120f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0.01f, 0.05f, 0.55f));
                for (int i = -2; i <= 2; i++) UiKit.Picture("Line", transform, mid, new Vector2(0f, i * 7f), new Vector2(Wide + 40f, 1.2f), ProceduralUiIcons.WhiteRect, new Color(1f, 0.90f, 0.70f, 0.26f));
                foreach (var n in road.Notes) _dots.Add(UiKit.Picture("Note", transform, mid, new Vector2((n.at / SongRoad.Beats - 0.5f) * Wide, -14f + Mathf.Min(n.pitch, 5) * 6f), Vector2.one * (n.kind == SongRoad.Kind.Stone ? 13f : 11f), ProceduralUiIcons.GlowOrb, UiKit.Soft));
                _gold = UiKit.Picture("Gold", transform, mid, new Vector2(Wide * 0.5f + 46f, 0f), Vector2.one * 40f, ProceduralUiIcons.NoteGlyph, UiKit.Soft); _streak = UiKit.Label("Streak", transform, mid, new Vector2(Wide * 0.5f + 190f, 0f), new Vector2(220f, 28f), "", 22, UiKit.Gold, TextAnchor.MiddleLeft, true);
            }
            for (int i = 0; i < _dots.Count; i++) { var n = road.Notes[i]; _dots[i].color = n.state == 1 ? UiKit.Gold : n.state == 2 ? new Color(0.45f, 0.45f, 0.60f, 0.35f) : new Color(0.90f, 0.92f, 1f, 0.70f); _dots[i].transform.localScale = Vector3.one * (1f + n.lit * 0.9f); }
            bool can = road.Total - (road.Passed - road.Hits) >= road.GoldNeeds; _gold.color = road.Hits >= road.GoldNeeds ? UiKit.Gold : can ? new Color(1f, 0.86f, 0.55f, 0.45f) : new Color(0.4f, 0.4f, 0.55f, 0.35f); _streak.text = road.Streak >= 5 ? road.Streak + " in a row" : string.Empty;
        }
    }
}
