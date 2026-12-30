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
        private static Sprite _bellGlyph, _catGlyph, _gateGlyph, _softGlow, _keyCap, _medal, _echo, _heart, _crystal, _step, _ear;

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
            _bellGlyph = _catGlyph = _gateGlyph = _softGlow = _keyCap = _medal = _echo = _heart = _crystal = _step = _ear = null;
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

        public static Sprite BellGlyph => _bellGlyph != null ? _bellGlyph : (_bellGlyph = Shape(BellAlpha));
        public static Sprite CatGlyph => _catGlyph != null ? _catGlyph : (_catGlyph = Shape(CatAlpha));
        public static Sprite GateGlyph => _gateGlyph != null ? _gateGlyph : (_gateGlyph = Shape(GateAlpha));
        public static Sprite EchoGlyph => _echo != null ? _echo : (_echo = Shape((x, y) => { float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x); float core = Mathf.Clamp01((0.46f - r) * 9f), swirl = Mathf.Clamp01((0.86f - r) * 6f) * Mathf.Clamp01((r - 0.40f) * 8f) * Mathf.Clamp01(Mathf.Sin(a * 3f + r * 9f) * 2.4f); return Mathf.Max(core, swirl * 0.9f); }));
        public static Sprite HeartGlyph => _heart != null ? _heart : (_heart = Shape((x, y) => { float px = Mathf.Abs(x) * 1.18f, py = y * 1.18f + 0.18f; float q = px * px + py * py - 0.62f; return (q * q * q - px * px * py * py * py) * 60f < 0f ? 1f : 0f; }));
        public static Sprite CrystalGlyph => _crystal != null ? _crystal : (_crystal = Shape((x, y) => { float A(float cx, float h, float w, float lean) { float u = Mathf.Abs(x - cx - y * lean), t = (y + 0.75f) / h; if (t < 0f || t > 1f) return 0f; float lim = t > 0.72f ? w * (1f - t) / 0.28f : w * Mathf.Lerp(0.72f, 1f, t); return u < lim && !(u < 0.018f && t < 0.86f) ? 1f : 0f; } return Mathf.Max(A(-0.12f, 1.52f, 0.25f, -0.10f), Mathf.Max(A(0.36f, 1.05f, 0.17f, 0.28f), A(-0.52f, 0.80f, 0.13f, -0.34f))); }));
        public static Sprite StepGlyph => _step != null ? _step : (_step = Shape((x, y) => { for (int i = 0; i < 3; i++) { float cy = -0.55f + i * 0.48f, d = y - cy + Mathf.Abs(x) * 0.72f; if (Mathf.Abs(x) < 0.60f - i * 0.12f && d > 0f && d < 0.21f) return 1f; } return 0f; }));
        public static Sprite EarGlyph => _ear != null ? _ear : (_ear = Shape((x, y) => { float r = Mathf.Sqrt((x + 0.52f) * (x + 0.52f) + y * y), a = Mathf.Abs(Mathf.Atan2(y, x + 0.52f)); if (r < 0.20f) return 1f; for (int i = 0; i < 3; i++) if (Mathf.Abs(r - 0.48f - i * 0.34f) < 0.062f && a < 0.86f) return 1f; return 0f; }));
        /// <summary>Carved ring for the master's lessons.</summary>
        public static Sprite Medal => _medal != null ? _medal : (_medal = Shape((x, y) => { float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x); float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) * 16f), thin = Mathf.Clamp01(1f - Mathf.Abs(r - 0.72f) * 42f) * 0.8f, cut = Mathf.Abs(Mathf.Sin(a * 2f)) < 0.09f ? 0.25f : 1f; return Mathf.Max(ring * cut, Mathf.Max(thin, r < 0.72f ? 0.10f : 0f)); }, 160));
        /// <summary>Round key, stretches for long names.</summary>
        public static Sprite KeyCap
        {
            get
            {
                if (_keyCap != null) return _keyCap;
                var s = Shape((x, y) => { float r = Mathf.Sqrt(x * x + y * y); return Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(r - 0.88f) * 15f), r < 0.88f ? 0.16f : 0f); }, 64); // 64 px at 100 ppu
                return _keyCap = Sprite.Create(s.texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(31, 31, 31, 31));
            }
        }
        // ---- controllers ----
        private static Sprite _padDisc, _padStick, _padCross, _padArm, _padView, _padMenu, _padBody;
        private static float Soft(float d, float px) => Mathf.Clamp01(0.5f - d * px);
        private static float BoxD(float x, float y, float w, float h, float r) { float qx = Mathf.Abs(x) - w + r, qy = Mathf.Abs(y) - h + r; return Mathf.Min(Mathf.Max(qx, qy), 0f) + new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude - r; }
        private static float CrossD(float x, float y) => Mathf.Min(BoxD(x, y, 0.86f, 0.29f, 0.10f), BoxD(x, y, 0.29f, 0.86f, 0.10f));
        public static Sprite PadDisc => _padDisc != null ? _padDisc : (_padDisc = Shape((x, y) => Soft(Mathf.Sqrt(x * x + y * y) - 0.94f, 40f), 96));
        public static Sprite PadStick => _padStick != null ? _padStick : (_padStick = Shape((x, y) => { float r = Mathf.Sqrt(x * x + y * y); return Mathf.Max(Soft(Mathf.Abs(r - 0.88f) - 0.05f, 40f), Mathf.Max(Soft(Mathf.Abs(r - 0.60f) - 0.03f, 40f) * 0.6f, r < 0.88f ? 0.16f : 0f)); }, 96));
        public static Sprite PadCross => _padCross != null ? _padCross : (_padCross = Shape((x, y) => { float d = CrossD(x, y); return Mathf.Max(Soft(Mathf.Abs(d + 0.05f) - 0.05f, 40f), d < 0f ? 0.22f : 0f); }, 96));
        /// <summary>The right arm of the cross.</summary>
        public static Sprite PadArm => _padArm != null ? _padArm : (_padArm = Shape((x, y) => Soft(BoxD(x - 0.55f, y, 0.31f, 0.29f, 0.10f), 40f), 96));
        public static Sprite PadView => _padView != null ? _padView : (_padView = Shape((x, y) => { float back = BoxD(x + 0.18f, y - 0.18f, 0.52f, 0.46f, 0.08f), front = BoxD(x - 0.18f, y + 0.18f, 0.52f, 0.46f, 0.08f); return Mathf.Max(front > 0.06f ? Soft(Mathf.Abs(back) - 0.07f, 40f) : 0f, Soft(Mathf.Abs(front) - 0.07f, 40f)); }, 64));
        public static Sprite PadMenu => _padMenu != null ? _padMenu : (_padMenu = Shape((x, y) => Mathf.Max(Soft(BoxD(x, y, 0.72f, 0.09f, 0.08f), 40f), Mathf.Max(Soft(BoxD(x, y - 0.44f, 0.72f, 0.09f, 0.08f), 40f), Soft(BoxD(x, y + 0.44f, 0.72f, 0.09f, 0.08f), 40f))), 64));
        private static Sprite _padX, _padO, _padSquare, _padTriangle;
        private static float LineD(float x, float y, float ax, float ay, float bx, float by) { Vector2 p = new Vector2(x - ax, y - ay), d = new Vector2(bx - ax, by - ay); return (p - d * Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude)).magnitude; }
        /// <summary>The four signs of a PlayStation controller.</summary>
        public static Sprite PadX => _padX != null ? _padX : (_padX = Shape((x, y) => Soft(Mathf.Min(LineD(x, y, -0.62f, -0.62f, 0.62f, 0.62f), LineD(x, y, -0.62f, 0.62f, 0.62f, -0.62f)) - 0.13f, 24f), 64));
        public static Sprite PadO => _padO != null ? _padO : (_padO = Shape((x, y) => Soft(Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.70f) - 0.12f, 24f), 64));
        public static Sprite PadSquare => _padSquare != null ? _padSquare : (_padSquare = Shape((x, y) => Soft(Mathf.Abs(BoxD(x, y, 0.62f, 0.62f, 0.06f)) - 0.12f, 24f), 64));
        public static Sprite PadTriangle => _padTriangle != null ? _padTriangle : (_padTriangle = Shape((x, y) => Soft(Mathf.Min(LineD(x, y, -0.74f, -0.50f, 0.74f, -0.50f), Mathf.Min(LineD(x, y, -0.74f, -0.50f, 0f, 0.76f), LineD(x, y, 0.74f, -0.50f, 0f, 0.76f))) - 0.12f, 24f), 64));
        /// <summary>Outline of the controller: a rounded body melting into two grips.</summary>
        public static Sprite PadBody
        {
            get
            {
                if (_padBody != null) return _padBody;
                float Melt(float a, float b, float k) { float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k); return Mathf.Lerp(b, a, h) - k * h * (1f - h); }
                return _padBody = Shape((x, y) =>
                {
                    float ax = Mathf.Abs(x), body = BoxD(ax, y - 0.06f, 0.77f, 0.38f, 0.28f); Vector2 a = new Vector2(0.62f, 0.05f), b = new Vector2(0.79f, -0.62f), p = new Vector2(ax, y) - a, ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p, ab) / ab.sqrMagnitude), grip = (p - ab * t).magnitude - Mathf.Lerp(0.24f, 0.15f, t), d = Melt(body, grip, 0.16f);
                    return Mathf.Max(Soft(Mathf.Abs(d) - 0.007f, 90f), d < 0f ? 0.10f + 0.05f * Mathf.Clamp01(y + 0.4f) : 0f);
                }, 512);
            }
        }

        /// <summary>Wide, very soft light without a core.</summary>
        public static Sprite SoftGlow => _softGlow != null ? _softGlow : (_softGlow = Shape((x, y) => { float d = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return d * d * (3f - 2f * d); }));

        // ---- light for the effects
        private static Sprite _streak, _star, _soundRing, _vignette, _cell, _cellEmpty;
        public static Sprite Streak => _streak != null ? _streak : (_streak = Shape((x, y) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(x)), 0.7f) * Mathf.Exp(-y * y * 9f) * Mathf.Clamp01((1f - Mathf.Abs(y)) * 6f), 64));
        public static Sprite Star => _star != null ? _star : (_star = Shape((x, y) => { float r = Mathf.Sqrt(x * x + y * y), end = Mathf.Clamp01(1f - r); return Mathf.Clamp01((Mathf.Exp(-Mathf.Abs(y) * 34f) + Mathf.Exp(-Mathf.Abs(x) * 34f) * 0.7f + Mathf.Exp(-r * r * 26f)) * end); }, 128));
        public static Sprite SoundRing => _soundRing != null ? _soundRing : (_soundRing = Shape((x, y) => { float r = Mathf.Sqrt(x * x + y * y), d = r - 0.93f; return Mathf.Clamp01(Mathf.Exp(-d * d * 4200f) + (d < 0f ? 0.30f * Mathf.Exp(d * 9f) : 0f)) * Mathf.Clamp01((1f - r) * 24f); }, 256));
        public static Sprite Vignette => _vignette != null ? _vignette : (_vignette = Shape((x, y) => { float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 3f) + Mathf.Pow(Mathf.Abs(y), 3f), 1f / 3f); return Mathf.Pow(Mathf.InverseLerp(0.74f, 1.20f, d), 1.7f); }));

        /// <summary>A bead of glass with light in it. Tint it with the image color.</summary>
        public static Sprite Cell => _cell != null ? _cell : (_cell = Painted(96, 96, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), body = Soft(r - 0.62f, 26f), halo = Mathf.Exp(-Mathf.Max(0f, r - 0.62f) * 9f) * 0.42f * Mathf.Clamp01((1f - r) * 5f);
            float l = Mathf.Lerp(0.52f, 1.0f, Mathf.Clamp01(0.5f - y * 0.75f)) + 0.45f * Mathf.Exp(-(x * x + (y + 0.30f) * (y + 0.30f)) * 7f), rim = Mathf.Exp(-(r - 0.56f) * (r - 0.56f) * 420f) * 0.35f;
            float gloss = Mathf.Exp(-((x + 0.20f) * (x + 0.20f) * 26f + (y - 0.30f) * (y - 0.30f) * 60f)); l = Mathf.Clamp01(l * 0.86f + rim); return (Mathf.Max(body, halo), l, gloss * body);
        }));
        public static Sprite CellEmpty => _cellEmpty != null ? _cellEmpty : (_cellEmpty = Painted(96, 96, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), ring = Mathf.Exp(-(r - 0.56f) * (r - 0.56f) * 520f), inside = Soft(r - 0.58f, 26f); return (Mathf.Max(ring * 0.75f, inside * 0.50f), Mathf.Lerp(0.10f, 0.85f, ring), 0f);
        }));

        private static Sprite _lantern, _lanternOut, _gem, _gemOut, _ringGold, _disc, _seal, _drop, _roller;
        private static (float a, float l, float gloss) LanternAt(float x, float y, bool lit)
        {
            float bx = x / 0.60f, by = (y + 0.04f) / 0.66f, d = Mathf.Sqrt(bx * bx + by * by) - 1f, body = Soft(d * 0.6f, 40f), cap = Mathf.Max(Soft(BoxD(x, y - 0.70f, 0.27f, 0.07f, 0.03f), 40f), Soft(BoxD(x, y + 0.76f, 0.25f, 0.06f, 0.03f), 40f)), hook = Soft(Mathf.Abs(x) - 0.035f, 40f) * (y > 0.74f ? 1f : 0f), rib = 0.5f + 0.5f * Mathf.Cos(y * 27f), curve = Mathf.Sqrt(Mathf.Max(0f, 1f - bx * bx));
            if (cap > 0.5f || hook > 0.5f && body < 0.5f) return (Mathf.Max(cap, hook), lit ? 0.30f : 0.42f, 0f);
            float core = Mathf.Exp(-(x * x * 5f + (y + 0.08f) * (y + 0.08f) * 3.2f)); return lit ? (body, 0.56f + 0.30f * curve - 0.15f * rib + 0.10f * core, 0.72f * core) : (Mathf.Max(body * 0.42f, Mathf.Exp(-d * d * 260f) * 0.8f), Mathf.Lerp(0.16f + 0.10f * rib, 0.75f, Mathf.Exp(-d * d * 260f)), 0f);
        }
        /// <summary>Life: a paper lantern, lit or gone out.</summary>
        public static Sprite Lantern => _lantern != null ? _lantern : (_lantern = Painted(112, 128, (x, y) => LanternAt(x, y, true)));
        public static Sprite LanternOut => _lanternOut != null ? _lanternOut : (_lanternOut = Painted(112, 128, (x, y) => LanternAt(x, y, false)));
        private static (float a, float l, float gloss) GemAt(float x, float y, bool lit)
        {
            float ax = Mathf.Abs(x), d = Mathf.Max(ax * 0.62f + Mathf.Abs(y) * 0.60f - 0.54f, ax * 0.9f - 0.60f), body = Soft(d, 40f), line = Mathf.Exp(-d * d * 900f), facet = Mathf.Abs(x) < 0.24f ? 0.95f : x < 0f ? 0.72f : 0.50f; facet *= y > 0.42f ? 1.12f : y < -0.42f ? 0.72f : 0.94f;
            return lit ? (Mathf.Max(body, Mathf.Exp(-Mathf.Max(0f, d) * 11f) * 0.30f), Mathf.Clamp01(facet), ax < 0.10f && y > -0.1f && y < 0.5f ? 0.35f * body : 0f) : (Mathf.Max(body * 0.45f, line * 0.8f), Mathf.Lerp(0.14f, 0.75f, line), 0f);
        }
        /// <summary>Energy: a cut stone of sound.</summary>
        public static Sprite Gem => _gem != null ? _gem : (_gem = Painted(80, 112, (x, y) => GemAt(x, y, true)));
        public static Sprite GemOut => _gemOut != null ? _gemOut : (_gemOut = Painted(80, 112, (x, y) => GemAt(x, y, false)));
        /// <summary>A gold rim with a worked edge, for portraits and crests.</summary>
        public static Sprite RingGold => _ringGold != null ? _ringGold : (_ringGold = Painted(256, 256, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), band = Soft(Mathf.Abs(r - 0.885f) - 0.062f, 90f), bead = Soft(Mathf.Abs(r - 0.965f) - 0.018f - 0.010f * Mathf.Cos(a * 48f), 90f), shade = 0.62f + 0.30f * Mathf.Sin(a + 0.8f) + 0.22f * Mathf.Cos((r - 0.885f) * 26f), cut = Mathf.Exp(-(r - 0.835f) * (r - 0.835f) * 9000f) * 0.4f;
            return (Mathf.Max(band, bead), Mathf.Clamp01(shade - cut), 0.35f * band * Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 118f) / 26f, 2f)));
        }));
        public static Sprite Disc => _disc != null ? _disc : (_disc = Shape((x, y) => Soft(Mathf.Sqrt(x * x + y * y) - 0.96f, 60f), 160));
        /// <summary>A hand pressed seal: a round stamp with a worn edge.</summary>
        public static Sprite Seal => _seal != null ? _seal : (_seal = Shape((x, y) => { float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), edge = 0.90f + 0.022f * Mathf.Sin(a * 5f + 1f) + 0.016f * Mathf.Sin(a * 13f); return Soft(r - edge, 40f) * (r > 0.76f && r < 0.80f ? 0.35f : 1f); }, 128));
        public static Sprite Drop => _drop != null ? _drop : (_drop = Shape((x, y) => { float t = Mathf.InverseLerp(0.86f, -0.30f, y), w = y > -0.30f ? 0.56f * Mathf.Pow(t, 1.35f) : Mathf.Sqrt(Mathf.Max(0f, 0.3136f - (y + 0.30f) * (y + 0.30f))); float shine = (x + 0.20f) * (x + 0.20f) * 40f + (y + 0.34f) * (y + 0.34f) * 14f; return Mathf.Abs(x) < w && shine > 1f ? 1f : 0f; }));
        /// <summary>A lacquered scroll rod seen from the side.</summary>
        public static Sprite Roller => _roller != null ? _roller : (_roller = Painted(64, 512, (x, y) => { float ay = Mathf.Abs(y), w = ay > 0.965f ? 0.40f : ay > 0.93f ? 0.62f : ay > 0.90f ? 0.44f : 0.80f, l = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (w * w))); return (Soft(Mathf.Abs(x) - w, 14f), 0.22f + 0.62f * l * (ay > 0.90f ? 1.2f : 0.85f), 0.40f * Mathf.Exp(-(x + 0.25f) * (x + 0.25f) * 40f)); }));

        private static readonly System.Collections.Generic.Dictionary<int, Sprite> _pills = new System.Collections.Generic.Dictionary<int, Sprite>();
        /// <summary>Rounded bar drawn for its exact size. frame: dark glass with a fine rim and a soft shadow. Otherwise a lit filling to tint.</summary>
        public static Sprite Pill(int w, int h, bool frame)
        {
            int key = w * 1000 + h * 2 + (frame ? 1 : 0); if (_pills.TryGetValue(key, out var s) && s != null) return s;
            float hw = w * 0.5f, hh = h * 0.5f, pad = frame ? 5f : 0f;
            s = Painted(w * 2, h * 2, (x, y) =>
            {
                float px = x * hw, py = y * hh, r = hh - pad, dx = Mathf.Max(0f, Mathf.Abs(px) - (hw - pad - r)), d = Mathf.Sqrt(dx * dx + py * py) - r; // pixels outside the shape
                if (!frame) { float v = py / r; return (Mathf.Clamp01(0.5f - d), Mathf.Clamp01(0.70f + 0.30f * v + 0.10f * Mathf.Exp(-(v + 0.75f) * (v + 0.75f) * 8f)), 0.55f * Mathf.Exp(-(v - 0.42f) * (v - 0.42f) * 22f) * Mathf.Clamp01(-d)); }
                float shadow = 0.55f * Mathf.Exp(-Mathf.Max(0f, d) * 0.55f) * Mathf.Clamp01((pad - Mathf.Max(0f, d)) * 0.5f), rim = Mathf.Clamp01(1.15f - Mathf.Abs(d + 0.6f)), inside = Mathf.Clamp01(0.5f - d);
                return (Mathf.Max(shadow, Mathf.Max(inside * 0.86f, rim * 0.92f)), rim * 0.80f, 0f);
            });
            _pills[key] = s; return s;
        }

        /// <summary>(coverage, brightness, white gloss) for every point of -1..1.</summary>
        private static Sprite Painted(int w, int h, System.Func<float, float, (float a, float l, float gloss)> f)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float a = 0f, l = 0f, g = 0f; for (int k = 0; k < 4; k++) { var c = f((x + 0.25f + 0.5f * (k & 1)) / w * 2f - 1f, (y + 0.25f + 0.5f * (k >> 1)) / h * 2f - 1f); a += c.a; l += c.l * c.a; g += c.gloss * c.a; }
                float v = a > 0f ? Mathf.Clamp01((l + g) / a) : 0f; px[y * w + x] = new Color(v, v, v, a * 0.25f);
            }
            tex.SetPixels(px); return MakeSprite(tex);
        }

        /// <summary>Draws a white glyph from a coverage function on -1..1, averaging 3x3 samples per pixel for smooth edges.</summary>
        private static Sprite Shape(System.Func<float, float, float> alpha, int sz = 96)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float a = 0f;
                for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                    a += Mathf.Clamp01(alpha((x + (i + 0.5f) / 3f) / sz * 2f - 1f, (y + (j + 0.5f) / 3f) / sz * 2f - 1f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a / 9f));
            }
            return MakeSprite(tex);
        }

        private static float BellAlpha(float x, float y)
        {
            if (x * x + (y - 0.74f) * (y - 0.74f) < 0.018f || x * x + (y + 0.66f) * (y + 0.66f) < 0.022f) return 1f; // loop, clapper
            if (y > 0.62f || y < -0.48f) return 0f;
            float w = y > 0.2f ? 0.42f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - 0.2f) / 0.44f, 2f))) : Mathf.Lerp(0.70f, 0.42f, Mathf.Pow((y + 0.48f) / 0.68f, 0.45f));
            if (Mathf.Abs(x) > w) return 0f;
            return y > -0.30f && y < -0.22f ? 0.25f : 1f;
        }

        private static float CatAlpha(float x, float y)
        {
            float ax = Mathf.Abs(x);
            float eyeX = (ax - 0.27f) / 0.095f, eyeY = (y + 0.08f) / 0.15f;
            if (eyeX * eyeX + eyeY * eyeY < 1f) return 0f;
            if (ax < 0.07f && y < -0.27f && y > -0.36f + ax * 0.5f) return 0f;
            float fx = x / 0.66f, fy = (y + 0.16f) / 0.54f;
            if (fx * fx + fy * fy < 1f) return 1f;
            // pointed ears
            return y > 0f && y < 0.80f && ax > 0.18f + (y - 0.1f) * 0.42f && ax < 0.66f - (y - 0.1f) * 0.24f ? 1f : 0f;
        }

        private static float GateAlpha(float x, float y)
        {
            float ax = Mathf.Abs(x), curve = 0.10f * ax * ax;
            if (y > 0.50f + curve && y < 0.70f + curve && ax < 0.90f) return 1f;
            if (y > 0.18f && y < 0.30f && ax < 0.72f) return 1f;
            return y > -0.80f && y < 0.55f && Mathf.Abs(ax - 0.50f + y * 0.03f) < 0.085f ? 1f : 0f;
        }

        private static Sprite MakeSprite(Texture2D tex)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>0 at edge a, 1 at edge b, smooth in between (Mathf.SmoothStep blends values, it does not test edges).</summary>
        private static float Edge(float a, float b, float x)
        {
            float t = Mathf.InverseLerp(a, b, x);
            return t * t * (3f - 2f * t);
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
                float core = Edge(0.72f, 0.52f, d);
                float halo = Edge(1.0f, 0.45f, d) * 0.42f;
                float highlight = Edge(0.38f, 0.0f, Vector2.Distance(new Vector2(dx, dy), new Vector2(-0.2f, 0.22f))) * 0.35f;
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
                float fill = Edge(0.86f, 0.78f, d) * 0.32f;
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
                float a = Edge(0.92f, 0.72f, m);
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
                float notch = (ny > 0.45f) ? Edge(0.32f, 0.0f, Mathf.Abs(nx)) * (ny - 0.45f) * 1.4f : 0f;
                float a = Edge(0.96f, 0.74f, d + notch);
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
                float head = Edge(1.05f, 0.68f, nx * nx + ny * ny);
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
                float blade = (u > 0.22f && u < 0.82f && v > 0.22f && v < 0.82f) ? Edge(0.085f, 0.025f, dist) : 0f;
                // Crossguard (tsuba)
                float gd = Mathf.Abs((v - 0.34f) + (u - 0.34f));
                float guard = (u > 0.20f && u < 0.48f && v > 0.20f && v < 0.48f) ? Edge(0.06f, 0.02f, gd) : 0f;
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
                float s1 = (u > 0.16f && u < 0.78f) ? Edge(0.06f, 0.015f, Mathf.Abs(v - (0.68f - u * 0.12f))) : 0f;
                float s2 = (u > 0.22f && u < 0.86f) ? Edge(0.065f, 0.015f, Mathf.Abs(v - 0.50f)) : 0f;
                float s3 = (u > 0.16f && u < 0.74f) ? Edge(0.06f, 0.015f, Mathf.Abs(v - (0.32f + u * 0.12f))) : 0f;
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
                float bow = (u >= 0.32f) ? Edge(0.065f, 0.02f, Mathf.Abs(d - 0.34f)) : 0f;
                float arrow = (u > 0.22f && u < 0.86f) ? Edge(0.045f, 0.015f, Mathf.Abs(v - 0.50f)) : 0f;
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
                float outer = Edge(0.06f, 0.015f, Mathf.Abs(d - 0.36f));
                float inner = Edge(0.06f, 0.015f, Mathf.Abs(d - 0.20f));
                float core = Edge(0.11f, 0.05f, d);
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
