using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// What the player sees while playing: life, energy, skills, voices, echoes, the guiding line at the top,
    /// quest news, region titles and the Guardian's bar. Builds itself.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the camera, so the key sits still above the cat
    public class OriHudUI : MonoBehaviour
    {
        private const int MaxCells = 10;
        private CanvasGroup _group, _topGroup, _zoneGroup, _questGroup;
        private readonly Image[] _ring = new Image[4], _glyph = new Image[4], _voice = new Image[5];
        /// <summary>One bead of Life or Energy. It jumps when it fills and bursts when it is lost.</summary>
        private class Cell
        {
            public RectTransform root; private Image _fill, _flash, _burst; private Color _color; private bool _on; private float _pop, _lost, _level;
            public Cell(string name, Transform parent, Vector2 pos, float size, Color color)
            {
                _color = color; Vector2 mid = new Vector2(0.5f, 0.5f), s = Vector2.one * size; root = UiKit.Box(name, parent, new Vector2(0.5f, 0f), pos, s);
                UiKit.Picture("Glass", root, mid, Vector2.zero, s, ProceduralUiIcons.CellEmpty, new Color(0.62f, 0.70f, 0.92f, 0.85f)); _fill = UiKit.Picture("Light", root, mid, Vector2.zero, s, ProceduralUiIcons.Cell, color);
                _flash = UiKit.Picture("Flash", root, mid, Vector2.zero, s * 1.45f, ProceduralUiIcons.SoftGlow, Color.clear); _burst = UiKit.Picture("Burst", root, mid, Vector2.zero, s, ProceduralUiIcons.SoundRing, Color.clear);
            }
            public void Set(bool on, bool silent) { if (on == _on) return; _on = on; if (silent) _level = on ? 1f : 0f; else if (on) _pop = 1f; else _lost = 1f; }
            public void Tick(float dt, float beat)
            {
                _level = Mathf.MoveTowards(_level, _on ? 1f : 0f, dt * 7f); _pop = Mathf.MoveTowards(_pop, 0f, dt * 3.2f); _lost = Mathf.MoveTowards(_lost, 0f, dt * 2.6f);
                var c = Color.Lerp(_color, Color.white, Mathf.Max(_pop, _lost) * 0.7f); c.a = _level; _fill.color = c; _fill.rectTransform.localScale = Vector3.one * ((0.55f + 0.45f * _level) * (1f + 0.42f * _pop + 0.10f * beat));
                c = _color; c.a = Mathf.Max(_pop * 0.55f, beat * 0.45f); _flash.color = c; c = Color.Lerp(_color, Color.white, 0.6f); c.a = _lost * 0.95f; _burst.color = c; _burst.rectTransform.localScale = Vector3.one * (0.6f + 1.7f * (1f - _lost)); root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_lost * 30f) * _lost * 14f);
            }
        }
        private readonly Cell[] _life = new Cell[MaxCells], _energy = new Cell[MaxCells]; private Image _pain; private float _painNow, _bossShown = 1f, _bossPop, _bossHold; private int _lifeWas = -1;
        private GameObject _boss; private RectTransform _bossBar; private Image _bossFill, _bossGhost, _bossTip, _bossLineBand, _toastBand; private readonly Image[] _armor = new Image[2]; private KeyLine _bossLine; private Text _toast, _echo, _zoneTitle, _zoneLine, _questKind, _questTitle, _questGoal;
        private Image _echoOrb; private KeyLine _top, _catKey; private RectTransform _catKeyRt, _questRt;
        private string _prompt = "", _hint = ""; private float _toastTime, _zoneAge = 99f, _questAge = 99f, _echoShown, _echoPulse;

        private static readonly NoteId[] Scale = { NoteId.Do, NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La };
        private static readonly Color Life = new Color(0.52f, 1f, 0.42f), Energy = new Color(0.36f, 0.78f, 1f);

        private void Awake()
        {
            _group = gameObject.AddComponent<CanvasGroup>(); _group.blocksRaycasts = false;
            Vector2 bot = new Vector2(0.5f, 0f), top = new Vector2(0.5f, 1f), tl = new Vector2(0f, 1f), tr = new Vector2(1f, 1f);
            var pain = UiKit.Fill("Pain", transform); pain.offsetMin = Vector2.one * -20f; pain.offsetMax = Vector2.one * 20f; _pain = pain.gameObject.AddComponent<Image>(); _pain.sprite = ProceduralUiIcons.Vignette; _pain.raycastTarget = false; _pain.color = Color.clear;
            var shade = UiKit.Picture("Shade", transform, bot, new Vector2(0f, 44f), new Vector2(1150f, 250f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.03f, 0.50f)); shade.transform.SetAsFirstSibling();
            for (int i = 0; i < MaxCells; i++)
            {
                _life[i] = new Cell("Life", transform, new Vector2(146f + i * 40f, 56f), 58f, Life);
                _energy[i] = new Cell("Energy", transform, new Vector2(-146f - i * 40f, 56f), 58f, Energy);
            }
            Vector2[] slot = { new Vector2(-49f, 56f), new Vector2(0f, 98f), new Vector2(49f, 56f), new Vector2(0f, 22f) };
            Sprite[] g = { ProceduralUiIcons.SlashGlyph, ProceduralUiIcons.DashGlyph, ProceduralUiIcons.ArcGlyph, ProceduralUiIcons.SmashGlyph };
            for (int i = 0; i < 4; i++) { _ring[i] = UiKit.Picture("Skill", transform, bot, slot[i], Vector2.one * 58f, ProceduralUiIcons.SoftRing, Color.white); _glyph[i] = UiKit.Picture("Glyph", _ring[i].transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 34f, g[i], Color.white); }
            for (int i = 0; i < 5; i++) _voice[i] = UiKit.Picture("Voice", transform, tl, new Vector2(52f + i * 42f, -50f), new Vector2(34f, 36f), ProceduralUiIcons.NoteGlyph, UiKit.Gold);

            UiKit.Picture("EchoGlow", transform, tr, new Vector2(-84f, -58f), Vector2.one * 128f, ProceduralUiIcons.SoftGlow, new Color(1f, 0.52f, 0.12f, 0.55f));
            _echoOrb = UiKit.Picture("EchoOrb", transform, tr, new Vector2(-84f, -58f), Vector2.one * 54f, ProceduralUiIcons.EchoGlyph, new Color(1f, 0.74f, 0.30f));
            _echo = UiKit.Label("EchoCount", transform, tr, new Vector2(-84f, -108f), new Vector2(160f, 36f), "0", 30, UiKit.Gold);

            // Guiding line, top center
            var line = UiKit.Box("TopLine", transform, top, new Vector2(0f, -92f), new Vector2(1500f, 90f)); _topGroup = line.gameObject.AddComponent<CanvasGroup>(); _topGroup.alpha = 0f;
            UiKit.Picture("Band", line, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 150f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.02f, 0.93f));
            _top = UiKit.Box("Line", line, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject.AddComponent<KeyLine>();
            _catKeyRt = UiKit.Box("CatKey", transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); _catKey = _catKeyRt.gameObject.AddComponent<KeyLine>(); _catKey.KeysOnly = true;
            _toastBand = UiKit.Picture("ToastBand", transform, top, new Vector2(0f, -176f), new Vector2(1300f, 120f), ProceduralUiIcons.SoftGlow, Color.clear);
            _toast = UiKit.Label("Toast", transform, top, new Vector2(0f, -176f), new Vector2(1300f, 46f), "", 28, new Color(1f, 0.93f, 0.78f));

            // Region title
            var z = UiKit.Box("ZoneTitle", transform, new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(1400f, 200f)); _zoneGroup = z.gameObject.AddComponent<CanvasGroup>(); _zoneGroup.alpha = 0f;
            UiKit.Picture("Band", z, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 330f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.03f, 0.62f));
            _zoneTitle = UiKit.Label("Name", z, new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(1400f, 90f), "", 66, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            UiKit.Picture("Rule", z, new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(420f, 3f), ProceduralUiIcons.SoftGlow, new Color(1f, 0.82f, 0.50f));
            _zoneLine = UiKit.Label("Line", z, new Vector2(0.5f, 0.5f), new Vector2(0f, -58f), new Vector2(1300f, 40f), "", 28, new Color(0.96f, 0.90f, 0.86f));

            // Quest news
            _questRt = UiKit.Box("QuestNews", transform, new Vector2(1f, 0.70f), new Vector2(-300f, 0f), new Vector2(540f, 150f)); _questGroup = _questRt.gameObject.AddComponent<CanvasGroup>(); _questGroup.alpha = 0f;
            UiKit.Picture("Band", _questRt, new Vector2(0.5f, 0.5f), new Vector2(40f, 0f), new Vector2(880f, 270f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.03f, 0.86f));
            _questKind = UiKit.Label("Kind", _questRt, new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(520f, 30f), "", 22, UiKit.Gold, TextAnchor.MiddleRight);
            _questTitle = UiKit.Label("Title", _questRt, new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(520f, 44f), "", 36, UiKit.Ivory, TextAnchor.MiddleRight, true);
            _questGoal = UiKit.Label("Goal", _questRt, new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(520f, 34f), "", 24, UiKit.Soft, TextAnchor.MiddleRight);

            // Guardian
            var boss = UiKit.Box("Boss", transform, top, new Vector2(0f, -62f), new Vector2(760f, 90f)); _boss = boss.gameObject;
            UiKit.Picture("Band", boss, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(1500f, 300f), ProceduralUiIcons.SoftGlow, new Color(0.02f, 0f, 0.05f, 0.94f));
            UiKit.Label("BossName", boss, new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(760f, 46f), "Guardian of Silence", 38, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            var mid = new Vector2(0.5f, 0.5f); _bossBar = UiKit.Box("Bar", boss, mid, new Vector2(0f, -10f), new Vector2(708f, 26f));
            UiKit.Picture("Frame", _bossBar, mid, Vector2.zero, new Vector2(708f, 26f), ProceduralUiIcons.Pill(708, 26, true), new Color(1f, 0.90f, 0.78f));
            _bossGhost = BossFill("Ghost", new Color(1f, 0.92f, 0.78f, 0.90f)); _bossFill = BossFill("Fill", new Color(0.86f, 0.36f, 0.94f));
            _bossTip = UiKit.Picture("Tip", _bossBar, mid, Vector2.zero, new Vector2(30f, 54f), ProceduralUiIcons.SoftGlow, Color.clear);
            UiKit.Picture("Half", _bossBar, mid, Vector2.zero, new Vector2(16f, 34f), ProceduralUiIcons.Diamond, new Color(1f, 0.90f, 0.66f));
            for (int i = 0; i < 2; i++) _armor[i] = UiKit.Picture("Armor", boss, new Vector2(0.5f, 0.5f), new Vector2((i * 2 - 1) * 376f, -10f), Vector2.one * 50f, ProceduralUiIcons.Cell, new Color(0.80f, 0.56f, 1f));
            _bossLineBand = UiKit.Picture("LineBand", boss, new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(900f, 96f), ProceduralUiIcons.SoftGlow, new Color(0.02f, 0f, 0.05f, 1f));
            _bossLine = UiKit.Box("Line", boss, new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), Vector2.zero).gameObject.AddComponent<KeyLine>(); _boss.SetActive(false);
        }

        private Image BossFill(string n, Color c) { var i = UiKit.Picture(n, _bossBar, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(692f, 12f), ProceduralUiIcons.Pill(692, 12, false), c); i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; return i; }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null) { gm.OnStateChanged += Refresh; gm.OnSubtleToast += Toast; gm.OnPromptChanged += Prompt; gm.OnHintChanged += Hint; gm.OnZoneTitle += Zone; _group.alpha = gm.IsGameplayActive ? 1f : 0f; }
            Quests.OnChanged += QuestNews; GameInput.OnDeviceChanged += Refresh; _echoShown = ArpeggioSession.Echoes; Refresh();
        }

        private void OnDestroy()
        {
            var gm = GameManager.Instance; Quests.OnChanged -= QuestNews; GameInput.OnDeviceChanged -= Refresh;
            if (gm != null) { gm.OnStateChanged -= Refresh; gm.OnSubtleToast -= Toast; gm.OnPromptChanged -= Prompt; gm.OnHintChanged -= Hint; gm.OnZoneTitle -= Zone; }
        }

        private void Prompt(string s) { _prompt = s ?? ""; Guide(); }
        private void Hint(string s) { _hint = s ?? ""; Guide(); }
        private void Guide() { string s = _prompt.Length > 0 ? _prompt : _hint; if (s.Length > 0) _top.Set(s, 36, UiKit.Ivory); _catKey.Set(_prompt, 24, UiKit.Ivory); }
        private void Toast(string s, float t) { _toast.text = UiKit.Shine(s); _toastTime = t; _toastBand.rectTransform.sizeDelta = new Vector2(_toast.preferredWidth * 1.5f + 200f, 120f); }
        private void Zone(string a, string b) { _zoneTitle.text = a; _zoneLine.text = b; _zoneAge = 0f; }

        private void QuestNews(Quest q, string kind)
        {
            bool done = kind == "Quest complete", fresh = kind == "New quest";
            _questKind.text = done ? "QUEST COMPLETE" : fresh ? "NEW QUEST" : "QUEST"; _questTitle.text = q.title;
            _questGoal.text = done ? UiKit.Shine($"*+{q.echoes}* echoes" + (string.IsNullOrEmpty(q.bonusText) ? "" : $"      *{q.bonusText}*")) : UiKit.Shine(fresh ? Quests.GoalText(q) : kind);
            _questAge = 0f; Refresh();
        }

        private void Update()
        {
            var gm = GameManager.Instance; if (gm == null) return; float dt = Time.unscaledDeltaTime;
            _group.alpha = Mathf.MoveTowards(_group.alpha, gm.IsGameplayActive ? 1f : 0f, dt * 5f);
            _topGroup.alpha = Mathf.MoveTowards(_topGroup.alpha, (_prompt.Length > 0 || _hint.Length > 0) && !_boss.activeSelf ? 1f : 0f, dt * 6f);
            if (_toastTime > 0f) _toastTime -= dt; var c = _toast.color; c.a = Mathf.Clamp01(_toastTime / 0.5f); _toast.color = c; _toastBand.color = new Color(0f, 0f, 0.03f, 0.80f * c.a);
            // Down to the last bead: it beats like a heart, and so does the edge of the screen.
            var cat = gm.Player; bool last = cat != null && cat.LifeCells == 1 && cat.MaxLifeCells > 1; float h = Time.unscaledTime % 0.75f, beat = last ? Mathf.Exp(-h * 9f) + 0.6f * (h > 0.19f ? Mathf.Exp(-(h - 0.19f) * 9f) : 0f) : 0f;
            for (int i = 0; i < MaxCells; i++) { _life[i].Tick(dt, i == 0 ? beat : 0f); _energy[i].Tick(dt, 0f); }
            _painNow = Mathf.MoveTowards(_painNow, 0f, dt * 2.2f); _pain.color = new Color(0.96f, 0.10f, 0.24f, Mathf.Max(_painNow * 0.34f, last ? 0.14f + 0.16f * beat : 0f)); _pain.enabled = _pain.color.a > 0.004f;
            if (_boss.activeSelf && gm.Boss != null)
            {
                float want = (float)gm.Boss.CurrentHp / Mathf.Max(1, gm.Boss.MaxHp); if (want < _bossShown - 0.0005f && _bossPop <= 0.4f) { _bossPop = 1f; _bossHold = 0.35f; } if (want > _bossShown) _bossGhost.fillAmount = want;
                _bossShown = want > _bossShown ? want : Mathf.MoveTowards(_bossShown, want, dt * 1.6f); _bossFill.fillAmount = _bossShown; _bossPop = Mathf.MoveTowards(_bossPop, 0f, dt * 4.5f); if ((_bossHold -= dt) < 0f) _bossGhost.fillAmount = Mathf.Max(_bossShown, Mathf.MoveTowards(_bossGhost.fillAmount, _bossShown, dt * 0.22f));
                _bossBar.localScale = new Vector3(1f + _bossPop * 0.012f, 1f + _bossPop * 0.22f, 1f); _bossTip.rectTransform.anchoredPosition = new Vector2(-346f + 692f * _bossShown, 0f); var tip = Color.Lerp(_bossFill.color, Color.white, 0.6f); tip.a = _bossShown > 0.01f && _bossShown < 0.995f ? 0.55f + 0.45f * _bossPop : 0f; _bossTip.color = tip;
            }
            _zoneAge += dt; _zoneGroup.alpha = UiKit.Ease(_zoneAge / 0.9f) * UiKit.Ease((5f - _zoneAge) / 1.2f);
            _questAge += dt; float qa = UiKit.Ease(_questAge / 0.4f) * UiKit.Ease((5.4f - _questAge) / 0.7f); _questGroup.alpha = qa; _questRt.anchoredPosition = new Vector2(-300f + (1f - qa) * 90f, 0f);

            if (!Mathf.Approximately(_echoShown, ArpeggioSession.Echoes)) { _echoShown = Mathf.MoveTowards(_echoShown, ArpeggioSession.Echoes, dt * Mathf.Max(30f, Mathf.Abs(ArpeggioSession.Echoes - _echoShown) * 5f)); _echoPulse = 1f; }
            _echoPulse = Mathf.MoveTowards(_echoPulse, 0f, dt * 2.5f); _echo.text = Mathf.RoundToInt(_echoShown).ToString();
            _echoOrb.rectTransform.localScale = Vector3.one * (1f + _echoPulse * 0.28f + Mathf.Sin(Time.unscaledTime * 2.3f) * 0.04f); _echoOrb.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 24f);
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance; var cam = Camera.main; if (gm == null || gm.Player == null || cam == null) return;
            Vector3 v = cam.WorldToViewportPoint(gm.Player.transform.position + Vector3.up * 2.55f); var area = ((RectTransform)transform).rect;
            _catKeyRt.anchoredPosition = new Vector2((v.x - 0.5f) * area.width, (v.y - 0.5f) * area.height + Mathf.Sin(Time.time * 4f) * 4f);
        }

        public void Refresh()
        {
            var gm = GameManager.Instance; if (gm == null) return; var cat = gm.Player;
            if (cat != null) for (int i = 0; i < MaxCells; i++)
            {
                _life[i].root.gameObject.SetActive(i < cat.MaxLifeCells); _energy[i].root.gameObject.SetActive(i < cat.MaxEnergyCells); bool first = _lifeWas < 0; _life[i].Set(i < cat.LifeCells, first); _energy[i].Set(i < cat.EnergyCells, first);
            }
            if (cat != null) { if (_lifeWas >= 0 && cat.LifeCells < _lifeWas) _painNow = 1f; _lifeWas = cat.LifeCells; }
            for (int i = 0; i < 4; i++) { bool on = gm.IsAbilityUnlocked((AbilityType)i); _ring[i].color = on ? new Color(0.55f, 0.84f, 1f, 0.95f) : new Color(0.4f, 0.44f, 0.58f, 0.32f); _glyph[i].color = on ? Color.white : new Color(0.6f, 0.64f, 0.74f, 0.22f); }
            for (int i = 0; i < 5; i++) _voice[i].color = gm.HasNote(Scale[i]) ? UiKit.Gold : new Color(0.86f, 0.88f, 1f, 0.24f);
            var b = gm.Boss; bool show = b != null && b.IsActive && !b.IsDead; _boss.SetActive(show); if (!show) return;
            _bossFill.color = b.HasShield ? new Color(0.52f, 0.42f, 0.74f) : b.SecondMovement ? new Color(1f, 0.30f, 0.52f) : new Color(0.86f, 0.42f, 0.98f); for (int i = 0; i < 2; i++) _armor[i].gameObject.SetActive(b.ShieldHp > i * 2); _bossLine.Set(b.CurrentDeckStatus ?? "", 27, UiKit.Ivory); _bossLineBand.enabled = !string.IsNullOrEmpty(b.CurrentDeckStatus); _bossLineBand.rectTransform.sizeDelta = new Vector2(_bossLine.Width * 1.9f + 240f, 130f);
        }
    }
}
