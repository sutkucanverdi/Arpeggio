using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Generates crisp, anti-aliased Ori-style circular orbs, rings, musical notes, and minimal ability glyphs
    /// so UI never looks like blocky default Unity rectangles.
    /// </summary>
    public static class ProceduralUiIcons
    {
        private static Sprite _glowOrb;
        private static Sprite _softRing;
        private static Sprite _diamondIcon;
        private static Sprite _noteGlyph;
        private static Sprite _slashGlyph;
        private static Sprite _dashGlyph;
        private static Sprite _arcGlyph;
        private static Sprite _smashGlyph;
        private static Sprite _petalSprite;
        private static Sprite _whiteRect;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCachedSprites()
        {
            _glowOrb = null;
            _softRing = null;
            _diamondIcon = null;
            _noteGlyph = null;
            _slashGlyph = null;
            _dashGlyph = null;
            _arcGlyph = null;
            _smashGlyph = null;
            _petalSprite = null;
            _whiteRect = null;
        }

        public static Sprite GlowOrb => _glowOrb != null ? _glowOrb : (_glowOrb = CreateGlowOrb(64));
        public static Sprite SoftRing => _softRing != null ? _softRing : (_softRing = CreateSoftRing(96));
        public static Sprite Diamond => _diamondIcon != null ? _diamondIcon : (_diamondIcon = CreateDiamond(64));
        public static Sprite NoteGlyph => _noteGlyph != null ? _noteGlyph : (_noteGlyph = CreateNoteGlyph(64));
        public static Sprite SlashGlyph => _slashGlyph != null ? _slashGlyph : (_slashGlyph = CreateSlashGlyph(64));
        public static Sprite DashGlyph => _dashGlyph != null ? _dashGlyph : (_dashGlyph = CreateDashGlyph(64));
        public static Sprite ArcGlyph => _arcGlyph != null ? _arcGlyph : (_arcGlyph = CreateArcGlyph(64));
        public static Sprite SmashGlyph => _smashGlyph != null ? _smashGlyph : (_smashGlyph = CreateSmashGlyph(64));
        public static Sprite Petal => _petalSprite != null ? _petalSprite : (_petalSprite = CreatePetal(64));
        public static Sprite WhiteRect => _whiteRect != null ? _whiteRect : (_whiteRect = CreateWhiteRect());

        private static Sprite MakeSprite(Texture2D tex)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateGlowOrb(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float core = Mathf.SmoothStep(0.72f, 0.52f, d);
                float halo = Mathf.SmoothStep(1.0f, 0.45f, d) * 0.42f;
                float highlight = Mathf.SmoothStep(0.38f, 0.0f, Vector2.Distance(new Vector2(dx, dy), new Vector2(-0.2f, 0.22f))) * 0.35f;
                float a = Mathf.Clamp01(core + halo);
                float v = Mathf.Clamp01(0.85f + highlight);
                tex.SetPixel(x, y, new Color(v, v, v, a));
            }
            return MakeSprite(tex);
        }

        private static Sprite CreateSoftRing(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float fill = Mathf.SmoothStep(0.86f, 0.78f, d) * 0.32f;
                float ring = Mathf.Exp(-Mathf.Pow((d - 0.80f) / 0.075f, 2f)) * 0.95f;
                float outerGlow = Mathf.Exp(-Mathf.Pow((d - 0.80f) / 0.16f, 2f)) * 0.30f;
                float a = Mathf.Clamp01(fill + ring + outerGlow);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            return MakeSprite(tex);
        }

        private static Sprite CreateDiamond(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = Mathf.Abs(x - half + 0.5f) / half;
                float dy = Mathf.Abs(y - half + 0.5f) / half;
                float m = dx + dy;
                float a = Mathf.SmoothStep(0.92f, 0.72f, m);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            return MakeSprite(tex);
        }

        private static Sprite CreateWhiteRect()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            return MakeSprite(tex);
        }

        private static Sprite CreatePetal(int sz)
        {
            // Authentic notched Japanese sakura cherry-blossom petal with soft pink gradient & crisp silhouette
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float nx = (x - half + 0.5f) / (half * 0.72f);
                float ny = (y - half + 0.5f) / (half * 0.88f);
                // Taper toward bottom stem, slightly wider upper lobes with a classic sakura top notch
                float widthMod = Mathf.Lerp(0.45f, 1.05f, Mathf.Clamp01((ny + 1f) * 0.55f));
                float adjX = nx / Mathf.Max(0.25f, widthMod);
                float d = adjX * adjX + ny * ny;
                // Classic sakura V-notch at top center (ny > 0.45, |nx| small)
                float notch = (ny > 0.45f) ? Mathf.SmoothStep(0.32f, 0.0f, Mathf.Abs(nx)) * (ny - 0.45f) * 1.4f : 0f;
                float a = Mathf.SmoothStep(0.96f, 0.74f, d + notch);
                Color basePink = Color.Lerp(new Color(0.98f, 0.62f, 0.76f), new Color(1.0f, 0.90f, 0.94f), Mathf.Clamp01((ny + 0.6f) * 0.75f));
                tex.SetPixel(x, y, new Color(basePink.r, basePink.g, basePink.b, a));
            }
            return MakeSprite(tex);
        }

        private static Sprite CreateNoteGlyph(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Clear(tex);
            // Note head (tilted ellipse bottom-left)
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float nx = (x - sz * 0.36f) / (sz * 0.19f);
                float ny = (y - sz * 0.27f) / (sz * 0.14f);
                float head = Mathf.SmoothStep(1.05f, 0.68f, nx * nx + ny * ny);
                // Vertical stem
                float stem = (x >= sz * 0.48f && x <= sz * 0.57f && y >= sz * 0.27f && y <= sz * 0.82f) ? 1f : 0f;
                // Curved flag
                float fx = (x - sz * 0.54f) / (sz * 0.26f);
                float fy = (y - sz * 0.72f) / (sz * 0.16f);
                float flag = (x >= sz * 0.54f && y <= sz * 0.84f && y >= sz * 0.52f && Mathf.Abs(fy + fx * 0.65f - 0.35f) < 0.36f && fx < 1.05f) ? 1f : 0f;
                float a = Mathf.Clamp01(Mathf.Max(head, Mathf.Max(stem, flag)));
                if (a > 0.01f) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            return MakeSprite(tex);
        }

        private static Sprite CreateSlashGlyph(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Clear(tex);
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz;
                float v = y / (float)sz;
                // Diagonal katana blade
                float dist = Mathf.Abs((v - 0.18f) - (u - 0.18f) * 1.02f);
                float blade = (u > 0.22f && u < 0.82f && v > 0.22f && v < 0.82f) ? Mathf.SmoothStep(0.085f, 0.025f, dist) : 0f;
                // Crossguard (tsuba)
                float gd = Mathf.Abs((v - 0.34f) + (u - 0.34f));
                float guard = (u > 0.20f && u < 0.48f && v > 0.20f && v < 0.48f) ? Mathf.SmoothStep(0.06f, 0.02f, gd) : 0f;
                float a = Mathf.Clamp01(Mathf.Max(blade, guard));
                if (a > 0.01f) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            return MakeSprite(tex);
        }

        private static Sprite CreateDashGlyph(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Clear(tex);
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz;
                float v = y / (float)sz;
                // Three sleek wind-stream streaks / chevron
                float s1 = (u > 0.16f && u < 0.78f) ? Mathf.SmoothStep(0.06f, 0.015f, Mathf.Abs(v - (0.68f - u * 0.12f))) : 0f;
                float s2 = (u > 0.22f && u < 0.86f) ? Mathf.SmoothStep(0.065f, 0.015f, Mathf.Abs(v - 0.50f)) : 0f;
                float s3 = (u > 0.16f && u < 0.74f) ? Mathf.SmoothStep(0.06f, 0.015f, Mathf.Abs(v - (0.32f + u * 0.12f))) : 0f;
                float a = Mathf.Clamp01(Mathf.Max(s1, Mathf.Max(s2, s3)));
                if (a > 0.01f) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            return MakeSprite(tex);
        }

        private static Sprite CreateArcGlyph(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Clear(tex);
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz;
                float v = y / (float)sz;
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.32f, 0.50f));
                float bow = (u >= 0.32f) ? Mathf.SmoothStep(0.065f, 0.02f, Mathf.Abs(d - 0.34f)) : 0f;
                float arrow = (u > 0.22f && u < 0.86f) ? Mathf.SmoothStep(0.045f, 0.015f, Mathf.Abs(v - 0.50f)) : 0f;
                float a = Mathf.Clamp01(Mathf.Max(bow, arrow));
                if (a > 0.01f) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            return MakeSprite(tex);
        }

        private static Sprite CreateSmashGlyph(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Clear(tex);
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz;
                float v = y / (float)sz;
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.50f));
                float outer = Mathf.SmoothStep(0.06f, 0.015f, Mathf.Abs(d - 0.36f));
                float inner = Mathf.SmoothStep(0.06f, 0.015f, Mathf.Abs(d - 0.20f));
                float core = Mathf.SmoothStep(0.11f, 0.05f, d);
                float a = Mathf.Clamp01(Mathf.Max(outer, Mathf.Max(inner, core)));
                if (a > 0.01f) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            return MakeSprite(tex);
        }

        private static void Clear(Texture2D tex)
        {
            var px = new Color[tex.width * tex.height];
            tex.SetPixels(px);
        }
    }
}
