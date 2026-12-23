using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Paints the valley as one glowing picture: the real shape of every ledge, roof, boat and pillow,
    /// with small trees, falls and lanterns. Unexplored parts are left dark.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class MapPainting : MaskableGraphic
    {
        [Serializable]
        public struct WaterSpan { public float x0, x1, y; }

        public const float OriginX = 458f, OriginY = 24f, ScaleX = 4.3f, ScaleY = 9.2f;

        // Indexed by SanctuaryZone: land, rim light, leaves.
        public static readonly Color[] Land =
        {
            new Color(0.62f, 0.36f, 0.40f), new Color(0.40f, 0.34f, 0.62f), new Color(0.16f, 0.46f, 0.50f),
            new Color(0.26f, 0.46f, 0.26f), new Color(0.48f, 0.38f, 0.74f), new Color(0.40f, 0.38f, 0.64f), new Color(0.38f, 0.38f, 0.62f)
        };
        public static readonly Color[] Rim =
        {
            new Color(1.00f, 0.80f, 0.68f), new Color(1.00f, 0.72f, 0.52f), new Color(0.60f, 1.00f, 0.92f),
            new Color(0.82f, 1.00f, 0.56f), new Color(0.90f, 0.80f, 1.00f), new Color(0.90f, 0.88f, 1.00f), new Color(0.86f, 0.88f, 1.00f)
        };
        private static readonly Color[] Leaf =
        {
            new Color(1.00f, 0.62f, 0.74f), new Color(0.92f, 0.54f, 0.78f), new Color(0.48f, 0.80f, 0.46f),
            new Color(0.60f, 0.86f, 0.40f), new Color(0.88f, 0.62f, 0.96f), new Color(0.92f, 0.62f, 0.86f), new Color(0.90f, 0.62f, 0.86f)
        };

        [SerializeField] private List<ValleyRoute.Step> steps = new List<ValleyRoute.Step>();
        [SerializeField] private List<WaterSpan> waters = new List<WaterSpan>();

        public void SetData(List<ValleyRoute.Step> route, List<WaterSpan> water)
        {
            steps = new List<ValleyRoute.Step>(route);
            waters = new List<WaterSpan>(water);
        }

        public static Vector2 ToMap(float worldX, float worldY) => new Vector2((worldX - OriginX) * ScaleX, (worldY - OriginY) * ScaleY);

        private VertexHelper _vh;

        private static Color Fade(Color c, float a) { c.a *= a; return c; }

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int i = _vh.currentVertCount;
            _vh.AddVert(a, ca, Vector2.zero); _vh.AddVert(b, cb, Vector2.zero); _vh.AddVert(c, cc, Vector2.zero); _vh.AddVert(d, cd, Vector2.zero);
            _vh.AddTriangle(i, i + 1, i + 2); _vh.AddTriangle(i, i + 2, i + 3);
        }

        private void Disc(Vector2 p, float rx, float ry, Color inner, Color outer, int seg = 14)
        {
            int i = _vh.currentVertCount;
            _vh.AddVert(p, inner, Vector2.zero);
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                _vh.AddVert(p + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry), outer, Vector2.zero);
                if (s > 0) _vh.AddTriangle(i, i + s, i + s + 1);
            }
        }

        private void Line(Vector2 a, Vector2 b, float w, Color ca, Color cb)
        {
            Vector2 n = (b - a).normalized; n = new Vector2(-n.y, n.x) * (w * 0.5f);
            Quad(a - n, a + n, b + n, b - n, ca, ca, cb, cb);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            _vh = vh;
            foreach (var w in waters) DrawWater(w);
            for (int i = 0; i < steps.Count; i++) DrawScenery(steps[i], i);
            for (int i = 0; i < steps.Count; i++) DrawStep(steps[i], i);
            DrawSummit();
            _vh = null;
        }

        private void DrawWater(WaterSpan w)
        {
            var top = new Color(0.50f, 0.66f, 0.98f, 0.62f); var low = new Color(0.10f, 0.16f, 0.42f, 0f); var line = new Color(0.86f, 0.90f, 1f, 0.75f);
            for (float x = w.x0; x < w.x1 - 0.01f; x += 3f)
            {
                float x1 = Mathf.Min(w.x1, x + 3f), a = ArpeggioSession.Explored(x), b = ArpeggioSession.Explored(x1);
                Vector2 p = ToMap(x, w.y), q = ToMap(x1, w.y); float d = 62f;
                Quad(p, q, q + Vector2.down * d, p + Vector2.down * d, Fade(top, a), Fade(top, b), low, low);
                Line(p, q, 2f, Fade(line, a), Fade(line, b));
            }
        }

        private void DrawScenery(ValleyRoute.Step s, int seed)
        {
            var g = new System.Random(seed * 37 + 5); float R(float a, float b) => a + (float)g.NextDouble() * (b - a);
            int z = (int)s.zone; float w = s.x1 - s.x0; Color leaf = Leaf[z];
            float Y(float x) => Mathf.Lerp(s.y0, s.y1, Mathf.InverseLerp(s.x0, s.x1, x));

            if (s.zone == SanctuaryZone.WaterfallTemple && s.kind == ValleyRoute.Kind.Ground)
            {
                float x = s.x1 + 2.5f, a = ArpeggioSession.Explored(x); Vector2 p = ToMap(x, s.y1);
                for (int k = -2; k <= 2; k++) Line(p + new Vector2(k * 3.4f, 82f - Mathf.Abs(k) * 9f), p + new Vector2(k * 3.4f, -96f), 2.6f, Fade(new Color(0.72f, 1f, 1f, 0.62f), a), new Color(0.40f, 0.86f, 0.96f, 0f));
            }
            if (s.zone == SanctuaryZone.BambooPass)
            {
                for (float x = s.x0 - 2f; x < s.x1 + 2f; x += R(1.2f, 2.6f))
                {
                    float a = ArpeggioSession.Explored(x) * R(0.25f, 0.6f); Vector2 p = ToMap(x, Y(x)) + Vector2.down * R(10f, 55f), t = p + new Vector2(R(-6f, 6f), R(90f, 165f));
                    Line(p, t, R(1.4f, 2.6f), Fade(new Color(0.34f, 0.60f, 0.26f), 0f), Fade(new Color(0.66f, 0.92f, 0.44f), a));
                    for (int k = 0; k < 3; k++) { Vector2 q = Vector2.Lerp(p, t, R(0.6f, 1f)); Line(q, q + new Vector2(R(-13f, 13f), R(-8f, 2f)), 2.4f, Fade(leaf, a), Fade(leaf, 0f)); }
                }
                return;
            }
            if (s.zone == SanctuaryZone.PillowTown)
                for (int k = 0; k < 5; k++)
                {
                    float x = R(s.x0 - 5f, s.x1 + 5f), a = ArpeggioSession.Explored(x); Vector2 p = ToMap(x, Y(x)) + new Vector2(0f, R(-105f, -52f)); float r = R(20f, 42f);
                    Disc(p, r * 1.5f, r * 0.6f, Fade(new Color(0.92f, 0.86f, 1f, 0.34f), a), Fade(new Color(0.7f, 0.62f, 1f), 0f));
                }
            if (s.kind != ValleyRoute.Kind.Ground || w < 6f) return;
            for (float x = s.x0 + R(2f, 4f); x < s.x1 - 1.5f; x += R(5.5f, 10f))
            {
                float a = ArpeggioSession.Explored(x), h = R(26f, 48f); Vector2 p = ToMap(x, Y(x)), t = p + new Vector2(R(-6f, 6f), h);
                Line(p, t, 4f, Fade(new Color(0.24f, 0.14f, 0.20f), a), Fade(new Color(0.40f, 0.24f, 0.30f), a));
                for (int k = 0; k < 6; k++)
                {
                    float r = R(9f, 16f); Color c = Color.Lerp(leaf * 0.72f, Color.Lerp(leaf, Color.white, 0.25f), k / 5f); c.a = 1f;
                    Disc(t + new Vector2(R(-17f, 17f), R(-5f, 15f)), r, r * 0.8f, Fade(c, a), Fade(c, a * 0.86f), 12);
                }
            }
        }

        private void DrawStep(ValleyRoute.Step s, int seed)
        {
            int z = (int)s.zone; Color land = Land[z], rim = Rim[z]; float cx = (s.x0 + s.x1) * 0.5f, seen = ArpeggioSession.Explored(cx);
            Vector2 a = ToMap(s.x0, s.y0), b = ToMap(s.x1, s.y1), m = (a + b) * 0.5f;
            switch (s.kind)
            {
                case ValleyRoute.Kind.Roof:
                {
                    if (seen <= 0f) return;
                    var tile = Fade(new Color(0.36f, 0.32f, 0.58f), seen); var wall = Fade(new Color(0.24f, 0.18f, 0.34f), seen); var glow = Fade(new Color(1f, 0.74f, 0.36f), seen); float h = b.x - a.x;
                    Quad(new Vector2(a.x + 6f, m.y - 14f), new Vector2(b.x - 6f, m.y - 14f), new Vector2(b.x - 6f, m.y - 46f), new Vector2(a.x + 6f, m.y - 46f), wall, wall, wall, Fade(wall, 0.6f));
                    for (int k = 0; k < 4; k++) { float x = a.x + 12f + (h - 32f) * k / 3f; Quad(new Vector2(x, m.y - 20f), new Vector2(x + 7f, m.y - 20f), new Vector2(x + 7f, m.y - 33f), new Vector2(x, m.y - 33f), glow, glow, glow, glow); }
                    Quad(new Vector2(a.x + 2f, m.y), new Vector2(b.x - 2f, m.y), new Vector2(b.x + 5f, m.y - 17f), new Vector2(a.x - 5f, m.y - 17f), tile, tile, tile, tile);
                    Line(new Vector2(a.x - 1f, m.y), new Vector2(b.x + 1f, m.y), 3f, Fade(rim, seen), Fade(rim, seen));
                    return;
                }
                case ValleyRoute.Kind.Boat:
                {
                    if (seen <= 0f) return;
                    var hull = Fade(new Color(0.78f, 0.34f, 0.28f), seen);
                    Quad(a + new Vector2(-3f, 4f), b + new Vector2(3f, 4f), b + new Vector2(-5f, -7f), a + new Vector2(5f, -7f), hull, hull, hull, hull);
                    Disc(a + new Vector2(6f, 13f), 5f, 5f, Fade(new Color(1f, 0.86f, 0.5f), seen), Fade(new Color(1f, 0.5f, 0.2f), 0.15f * seen), 10);
                    return;
                }
                case ValleyRoute.Kind.Raft:
                    if (seen > 0f) { var c = Fade(new Color(0.90f, 0.68f, 0.38f), seen); Quad(a, b, b + Vector2.down * 7f, a + Vector2.down * 7f, c, c, Fade(c, 0.7f), Fade(c, 0.7f)); }
                    return;
                case ValleyRoute.Kind.Pad:
                    if (seen > 0f) { var c = Fade(s.zone == SanctuaryZone.BambooPass ? new Color(0.90f, 0.36f, 0.28f) : new Color(1f, 0.66f, 0.80f), seen); Disc(m + Vector2.down * 6f, (b.x - a.x) * 0.55f, 8f, Color.Lerp(c, Color.white, 0.35f), c); }
                    return;
                case ValleyRoute.Kind.Stone:
                    if (seen > 0f) { var c = Fade(new Color(0.74f, 0.66f, 0.72f), ArpeggioSession.HasFlag(DoStoneBridge.Flag) ? seen : seen * 0.3f); Disc(m + Vector2.down * 5f, (b.x - a.x) * 0.55f, 7f, c, c, 10); }
                    return;
            }

            // Ground: bright rim, body that fades away downwards, soft light above it.
            float len = s.x1 - s.x0; bool island = len < 17f; float depth = island ? 58f : 120f; const float stepX = 1.5f;
            Color deep = land * 0.35f; deep.a = 0f;
            float Top(float x) { float t = Mathf.InverseLerp(s.x0, s.x1, x); return Mathf.Lerp(s.y0, s.y1, t * t * (3f - 2f * t)); }
            float Low(float x) { float t = Mathf.InverseLerp(s.x0, s.x1, x); float shape = island ? Mathf.Pow(Mathf.Sin(Mathf.Clamp(t, 0.02f, 0.98f) * Mathf.PI), 0.7f) : 1f; return depth * shape * (0.86f + 0.14f * Mathf.Sin(x * 1.7f + seed)); }
            for (float x = s.x0; x < s.x1 - 0.01f; x += stepX)
            {
                float x1 = Mathf.Min(s.x1, x + stepX), ra = ArpeggioSession.Explored(x), rb = ArpeggioSession.Explored(x1);
                if (ra <= 0f && rb <= 0f) continue;
                Vector2 p = ToMap(x, Top(x)), q = ToMap(x1, Top(x1)); float da = Low(x), db = Low(x1);
                Color body = land; body.a = 0.95f; Color half = Color.Lerp(land, land * 0.35f, 0.6f); half.a = island ? 0.9f : 0.62f;
                Quad(p, q, q + Vector2.down * db * 0.45f, p + Vector2.down * da * 0.45f, Fade(body, ra), Fade(body, rb), Fade(half, rb), Fade(half, ra));
                Color end = island ? Fade(land * 0.35f, 1f) : deep; if (island) end.a = 0.8f;
                Quad(p + Vector2.down * da * 0.45f, q + Vector2.down * db * 0.45f, q + Vector2.down * db, p + Vector2.down * da, Fade(half, ra), Fade(half, rb), Fade(end, rb), Fade(end, ra));
                Color g = rim; g.a = 0.30f; Color g0 = rim; g0.a = 0f;
                Quad(p + Vector2.up * 15f, q + Vector2.up * 15f, q, p, g0, g0, Fade(g, rb), Fade(g, ra));
                Line(p, q, 3.4f, Fade(rim, ra), Fade(rim, rb));
            }
        }

        /// <summary>The Guardian's peak at the end of the road. Its light can be seen from everywhere.</summary>
        private void DrawSummit()
        {
            Vector2 p = ToMap(966f, 50f); bool known = ArpeggioSession.DiscoveredZones[(int)SanctuaryZone.SummitPath] || ArpeggioSession.DiscoveredZones[(int)SanctuaryZone.BossSanctum]; float a = known ? 1f : 0.28f;
            Disc(p + new Vector2(6f, 62f), 118f, 118f, new Color(0.72f, 0.70f, 1f, 0.30f * a), new Color(0.6f, 0.6f, 1f, 0f), 30);
            Disc(p + new Vector2(6f, 66f), 47f, 47f, new Color(0.98f, 0.97f, 1f, 0.92f * a), new Color(0.86f, 0.86f, 1f, 0.86f * a), 34);
            Color rock = new Color(0.30f, 0.27f, 0.50f, a), dark = new Color(0.12f, 0.11f, 0.26f, 0f), line = new Color(0.92f, 0.88f, 1f, a);
            Quad(p + new Vector2(-58f, 0f), p + new Vector2(62f, 0f), p + new Vector2(108f, -135f), p + new Vector2(-104f, -135f), rock, rock, dark, dark);
            Line(p + new Vector2(-58f, 0f), p + new Vector2(62f, 0f), 3.4f, line, line);
            Line(p + new Vector2(22f, 0f), p + new Vector2(14f, 52f), 7f, new Color(0.20f, 0.12f, 0.20f, a), new Color(0.30f, 0.18f, 0.28f, a));
            var g = new System.Random(4);
            for (int k = 0; k < 15; k++) { float r = 11f + (float)g.NextDouble() * 10f; Color c = Color.Lerp(new Color(0.80f, 0.46f, 0.72f), new Color(1f, 0.80f, 0.92f), k / 14f); c.a = a; Disc(p + new Vector2(14f + ((float)g.NextDouble() - 0.5f) * 92f, 58f + ((float)g.NextDouble() - 0.4f) * 38f), r, r * 0.8f, c, Fade(c, 0.88f), 12); }
        }
    }
}
