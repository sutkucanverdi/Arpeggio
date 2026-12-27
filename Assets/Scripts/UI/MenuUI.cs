using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>A vertical list driven by keys or mouse. The chosen line shines and gets a small note beside it.</summary>
    public class MenuList : MonoBehaviour
    {
        private class Row : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
        {
            public MenuList list; public int index;
            public void OnPointerEnter(PointerEventData e) { if (!GameInput.PadActive) list.Choose(index); }
            public void OnPointerClick(PointerEventData e) { list.Choose(index); list.Fire(1); }
        }

        private struct Entry { public Func<string> text; public Action<int> act; public bool slider; public Text label; public RectTransform rt; }
        private readonly List<Entry> _rows = new List<Entry>(); private Image _mark, _band; private int _at; private float _age; private int _size; private float _step; private bool _left;
        public Action Back;
        public bool Live = true;

        public static MenuList Make(Transform parent, Vector2 anchor, Vector2 pos, int size, float step, bool left)
        {
            var m = UiKit.Box("Menu", parent, anchor, pos, Vector2.zero).gameObject.AddComponent<MenuList>(); m._size = size; m._step = step; m._left = left;
            m._band = UiKit.Picture("Band", m.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, step * 1.7f), ProceduralUiIcons.SoftGlow, new Color(1f, 0.62f, 0.24f, 0.20f));
            m._mark = UiKit.Picture("Mark", m.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.95f, ProceduralUiIcons.NoteGlyph, UiKit.Gold); return m;
        }

        /// <summary>act gets 1 for choose or right, -1 for left (sliders only).</summary>
        public MenuList Add(Func<string> text, Action<int> act, bool slider = false)
        {
            int i = _rows.Count; var l = UiKit.Label("Row", transform, new Vector2(0.5f, 0.5f), new Vector2(_left ? 330f : 0f, -i * _step), new Vector2(620f, _step), text(), _size, UiKit.Soft, _left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, true);
            l.raycastTarget = true; var r = l.gameObject.AddComponent<Row>(); r.list = this; r.index = i; _rows.Add(new Entry { text = text, act = act, slider = slider, label = l, rt = l.rectTransform }); return this;
        }

        public void Choose(int i) { if (i == _at || !Live) return; _at = i; ArpeggioMusicManager.Instance?.PlayTick(i); }
        private void Fire(int dir) { if (!Live || _age < 0.12f) return; var e = _rows[_at]; if (dir < 0 && !e.slider) return; ArpeggioMusicManager.Instance?.PlayTick(4); e.act(dir); }
        private void OnEnable() { _age = 0f; _at = 0; }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; _age += dt;
            for (int i = 0; i < _rows.Count; i++)
            {
                bool on = i == _at; var e = _rows[i]; e.label.text = e.text(); e.label.color = Color.Lerp(e.label.color, on ? Color.white : UiKit.Soft, dt * 14f);
                e.rt.localScale = Vector3.Lerp(e.rt.localScale, Vector3.one * (on ? 1.06f : 1f), dt * 14f);
                if (!on) continue;
                float w = e.label.preferredWidth * 1.06f; Vector2 p = e.rt.anchoredPosition; float x = _left ? p.x - 310f * 1.06f - _size * 0.95f : p.x - w * 0.5f - _size * 0.95f;
                _mark.rectTransform.anchoredPosition = Vector2.Lerp(_mark.rectTransform.anchoredPosition, new Vector2(x, p.y + Mathf.Sin(Time.unscaledTime * 3f) * 2.5f), dt * 18f); _band.rectTransform.anchoredPosition = Vector2.Lerp(_band.rectTransform.anchoredPosition, new Vector2(_left ? p.x - 120f : p.x, p.y), dt * 18f);
            }
            if (!Live || _age < 0.12f || _rows.Count == 0) return;
            if (GameInput.DownStep) Choose((_at + 1) % _rows.Count);
            if (GameInput.Up) Choose((_at + _rows.Count - 1) % _rows.Count);
            if (_rows[_at].slider && GameInput.Left) Fire(-1);
            else if (_rows[_at].slider && GameInput.Right) Fire(1);
            else if (GameInput.Confirm) Fire(1);
            else if (GameInput.Back) Back?.Invoke();
        }
    }

    /// <summary>Pause, notebook, controls, settings and the master's dojo.</summary>
    public class MenuUI : MonoBehaviour
    {
        public static MenuUI Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public enum Page { None, Pause, Journal, Controls, Settings, Dojo, Copy }
        public Page Current { get; private set; }
        private CanvasGroup _group; private RectTransform _page; private float _open; private int _frame; private Page _parent; private Image _veil;
        // dojo
        private int _pick; private readonly List<Image> _medals = new List<Image>(); private readonly List<Text> _costs = new List<Text>(); private Image _bigRing, _bigIcon, _halo; private Text _name, _effect, _nextTitle, _next, _purse; private KeyLine _keys; private float _hold, _said; private string _message = "";
        // journal
        private int _quest; private readonly List<Text> _entries = new List<Text>(); private Text _qTitle, _qGiver, _qStory, _qGoal, _qReward; private List<Quest> _known;

        private void Awake()
        {
            Instance = this; _group = gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false;
            var v = UiKit.Fill("Veil", transform); _veil = v.gameObject.AddComponent<Image>(); _veil.color = UiKit.Night; _veil.raycastTarget = true;
        }

        public void OpenDojo() => Show(Page.Dojo, Page.None);
        public void OpenPause() => Show(Page.Pause, Page.None);
        public void OpenJournal() => Show(Page.Journal, Page.None);

        private void Show(Page p, Page parent)
        {
            if (_page != null) Destroy(_page.gameObject);
            Current = p; _parent = parent; _frame = Time.frameCount; _entries.Clear(); _medals.Clear(); _costs.Clear(); _message = "";
            GameManager.Instance?.SetMenuOpen(p != Page.None); Time.timeScale = p == Page.None ? 1f : 0f; _group.blocksRaycasts = p != Page.None;
            if (p == Page.None) return;
            _page = UiKit.Fill("Page", transform);
            switch (p) { case Page.Pause: BuildPause(); break; case Page.Journal: BuildJournal(); break; case Page.Controls: BuildControls(_page, Back); break; case Page.Settings: BuildSettings(_page, Back); break; case Page.Dojo: BuildDojo(); break; case Page.Copy: SaveSlotsUI.Build(_page, SaveSlotsUI.Mode.Copy, 0, slot => { bool ok = ArpeggioSession.CopyTo(slot); Back(); GameManager.Instance?.ShowSubtleToast(ok ? $"*Saved* as journey {slot + 1}" : "The journey could not be saved", 3f); }, Back); break; }
        }

        private void Back() => Show(_parent, Page.None);

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; _open = Mathf.MoveTowards(_open, Current != Page.None ? 1f : 0f, dt * 5f); _group.alpha = UiKit.Ease(_open); var veil = UiKit.Night; veil.a = Current == Page.Dojo ? 0.93f : 0.955f; _veil.color = veil;
            var gm = GameManager.Instance; if (gm == null || Time.frameCount <= _frame) return;
            if (Current == Page.None)
            {
                if (!gm.IsGameplayActive) return;
                if (GameInput.PauseDown) OpenPause(); else if (SummitConcert.Instance != null && SummitConcert.Instance.OnStage) { } else if (GameInput.JournalDown) OpenJournal(); else if (GameInput.HelpDown) Show(Page.Controls, Page.None);
                return;
            }
            if (Current == Page.Journal) UpdateJournal(); else if (Current == Page.Dojo) UpdateDojo(dt);
            else if (Current == Page.Controls && GameInput.HelpDown) Back();
        }

        public static void Heading(Transform page, string s, string sub)
        {
            UiKit.Label("Heading", page, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(1200f, 80f), s, 60, UiKit.Ivory, TextAnchor.MiddleCenter, true);
            UiKit.Picture("Rule", page, new Vector2(0.5f, 1f), new Vector2(0f, -164f), new Vector2(460f, 3f), ProceduralUiIcons.SoftGlow, UiKit.Gold); UiKit.Label("Sub", page, new Vector2(0.5f, 1f), new Vector2(0f, -194f), new Vector2(1200f, 36f), UiKit.Shine(sub), 25, UiKit.Soft);
        }

        private void BuildPause()
        {
            Heading(_page, "Rest", "A rest is also music."); var gm = GameManager.Instance;
            var m = MenuList.Make(_page, new Vector2(0.5f, 0.5f), new Vector2(0f, 186f), 38, 66f, false); m.Back = () => Show(Page.None, Page.None);
            m.Add(() => "Continue", _ => Show(Page.None, Page.None)).Add(() => "Notebook", _ => Show(Page.Journal, Page.Pause));
            if (gm.SceneRole == ArpeggioSceneRole.MountainSanctuary) m.Add(() => "Map", _ => { Show(Page.None, Page.None); gm.SetMapOpen(true); });
            m.Add(() => "Controls", _ => Show(Page.Controls, Page.Pause)).Add(() => "Settings", _ => Show(Page.Settings, Page.Pause)).Add(() => "Save to another place", _ => Show(Page.Copy, Page.Pause)).Add(() => GameManager.Instance != null && GameManager.Instance.SceneRole == ArpeggioSceneRole.BossSanctum ? "Begin the duel again" : "Return to the last Spirit Spring", _ => { Show(Page.None, Page.None); gm.ResetRun(); }).Add(() => "Title Screen", _ => { Show(Page.None, Page.None); gm.ReturnToMainMenu(); });
            UiKit.Label("Note", _page, new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(1200f, 34f), "What you find is saved by itself. You wake up at the last Spirit Spring you lit.", 22, UiKit.Soft);
        }

        /// <summary>Buttons under a page that can also be clicked.</summary>
        public static bool Hit(RectTransform r, Vector2 at) => r != null && RectTransformUtility.RectangleContainsScreenPoint(r, at);

        public static void BuildControls(Transform page, Action back)
        {
            Heading(page, "Controls", "Everything a flute, a sword and four paws can do.");
            UiKit.Fill("Sheet", page).gameObject.AddComponent<ControlsSheet>();
            var m = MenuList.Make(page, new Vector2(0.5f, 0f), new Vector2(0f, 96f), 34, 60f, false); m.Add(() => "Back", _ => back()); m.Back = back;
        }

        public static void BuildCredits(Transform page, Action back)
        {
            Heading(page, "Credits", "Everyone who lent the valley a voice.");
            (string what, string who)[] lines =
            {
                ("Game design, story and development", "Semih Utku Canverdi  and  Elif Beliz Özçimen"),
                ("Made for", "SENG216, Group 6"),
                ("Lullaby, \"Valley Nocturne\"", "Elif Beliz Özçimen, made with OpenAI Codex.  Rendered with FluidSynth and the TimGM6mb soundfont"),
                ("Region themes and sound effects", "Composed in code for this game with a generative AI tool"),
                ("3D nature models", "Quaternius, CC0"),
                ("Engine", "Unity 6")
            };
            for (int i = 0; i < lines.Length; i++)
            {
                float y = 225f - i * 96f; UiKit.Label("What", page, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1500f, 32f), lines[i].what, 24, UiKit.Gold);
                UiKit.Label("Who", page, new Vector2(0.5f, 0.5f), new Vector2(0f, y - 38f), new Vector2(1500f, 42f), lines[i].who, 31, UiKit.Ivory);
            }
            var m = MenuList.Make(page, new Vector2(0.5f, 0f), new Vector2(0f, 96f), 34, 60f, false); m.Add(() => "Back", _ => back()); m.Back = back;
        }

        public static void BuildSettings(Transform page, Action back)
        {
            Heading(page, "Settings", "Tune it until it feels right."); string Bar(float v) { int n = Mathf.RoundToInt(v * 10f); return "<color=#FFC24D>" + new string('|', n) + "</color><color=#8890A860>" + new string('|', 10 - n) + "</color>"; }
            var m = MenuList.Make(page, new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), 36, 72f, false); m.Back = back; float Step(float v, int d) => Mathf.Clamp01(Mathf.Round((v + d * 0.1f) * 10f) / 10f);
            m.Add(() => $"Language / Dil     {(Lang.Turkish ? "Türkçe" : "English")}", _ => Lang.Turkish = !Lang.Turkish, true).Add(() => $"Music     {Bar(GameSettings.Music)}", d => GameSettings.Music = Step(GameSettings.Music, d), true).Add(() => $"Effects     {Bar(GameSettings.Effects)}", d => { GameSettings.Effects = Step(GameSettings.Effects, d); ArpeggioMusicManager.Instance?.PlayCrit(); }, true)
             .Add(() => $"Screen shake     {(GameSettings.Shake ? "On" : "Off")}", _ => GameSettings.Shake = !GameSettings.Shake, true).Add(() => $"Controller vibration     {(GameSettings.Vibration ? "On" : "Off")}", _ => { GameSettings.Vibration = !GameSettings.Vibration; GameInput.Rumble(0.5f, 0.5f, 0.25f); }, true).Add(() => $"Display     {(Screen.fullScreen ? "Fullscreen" : "Window")}", _ => GameSettings.ToggleFullscreen(), true).Add(() => "Back", _ => back());
        }

        // ------------------------------------------------------------ notebook
        private void BuildJournal()
        {
            Heading(_page, "Notebook", $"Quests finished  *{Quests.DoneCount()}*/{Quests.All.Length}"); _known = Quests.Known(); var mid = new Vector2(0.5f, 0.5f); var main = Quests.Main(); _quest = Mathf.Clamp(_quest, 0, _known.Count);
            _entries.Add(UiKit.Label("Main", _page, mid, new Vector2(-520f, 210f), new Vector2(620f, 50f), main.title, 32, UiKit.Ivory, TextAnchor.MiddleLeft, true)); UiKit.Label("MainTag", _page, mid, new Vector2(-520f, 246f), new Vector2(620f, 26f), "THE ROAD", 18, UiKit.Gold, TextAnchor.MiddleLeft);
            UiKit.Label("SideTag", _page, mid, new Vector2(-520f, 146f), new Vector2(620f, 26f), "PEOPLE OF THE VALLEY", 18, UiKit.Gold, TextAnchor.MiddleLeft);
            for (int i = 0; i < _known.Count; i++) _entries.Add(UiKit.Label("Q", _page, mid, new Vector2(-520f, 106f - i * 54f), new Vector2(620f, 48f), (Quests.IsDone(_known[i].id) ? "<color=#8FE39A>\u2713</color>  " : "") + _known[i].title, 29, UiKit.Soft, TextAnchor.MiddleLeft, true));
            if (_known.Count == 0) UiKit.Label("None", _page, mid, new Vector2(-520f, 100f), new Vector2(620f, 48f), "Nobody has asked for anything yet.", 25, UiKit.Soft, TextAnchor.MiddleLeft);
            UiKit.Picture("Split", _page, mid, new Vector2(-150f, 10f), new Vector2(3f, 560f), ProceduralUiIcons.SoftGlow, new Color(0.7f, 0.78f, 1f, 0.55f)); float X = 330f;
            _qTitle = UiKit.Label("T", _page, mid, new Vector2(X, 210f), new Vector2(800f, 60f), "", 46, UiKit.Ivory, TextAnchor.MiddleLeft, true); _qGiver = UiKit.Label("G", _page, mid, new Vector2(X, 166f), new Vector2(800f, 34f), "", 24, UiKit.Gold, TextAnchor.MiddleLeft);
            _qStory = UiKit.Label("S", _page, mid, new Vector2(X, 60f), new Vector2(800f, 170f), "", 29, UiKit.Ivory, TextAnchor.UpperLeft); _qGoal = UiKit.Label("O", _page, mid, new Vector2(X, -84f), new Vector2(800f, 44f), "", 31, Color.white, TextAnchor.MiddleLeft); _qReward = UiKit.Label("R", _page, mid, new Vector2(X, -140f), new Vector2(800f, 40f), "", 25, UiKit.Soft, TextAnchor.MiddleLeft);
            UiKit.Box("Keys", _page, new Vector2(0.5f, 0f), new Vector2(0f, 76f), Vector2.zero).gameObject.AddComponent<KeyLine>().Set("[W] [S]  Choose        [Esc|B]  Back", 25, UiKit.Soft); ShowQuest();
        }

        private void ShowQuest()
        {
            for (int i = 0; i < _entries.Count; i++) { _entries[i].color = i == _quest ? Color.white : UiKit.Soft; _entries[i].rectTransform.localScale = Vector3.one * (i == _quest ? 1.05f : 1f); }
            if (_quest == 0) { var m = Quests.Main(); _qTitle.text = m.title; _qGiver.text = "The road"; _qStory.text = UiKit.Shine(m.story); _qGoal.text = UiKit.Shine(m.goal); _qReward.text = ""; return; }
            var q = _known[_quest - 1]; bool d = Quests.IsDone(q.id); _qTitle.text = q.title; _qGiver.text = "Asked by " + q.giver; _qStory.text = UiKit.Shine(q.story); _qGoal.text = d ? "<color=#8FE39A>Done</color>" : UiKit.Shine(Quests.GoalText(q)); _qReward.text = UiKit.Shine($"*{q.echoes}* echoes" + (string.IsNullOrEmpty(q.bonusText) ? "" : $"   and   *{q.bonusText}*"));
        }

        private void UpdateJournal()
        {
            int d = (GameInput.DownStep ? 1 : 0) - (GameInput.Up ? 1 : 0);
            if (d != 0) { _quest = (_quest + d + _entries.Count) % _entries.Count; ArpeggioMusicManager.Instance?.PlayTick(_quest); ShowQuest(); }
            var mouse = Mouse.current; if (mouse != null && mouse.leftButton.wasPressedThisFrame) for (int i = 0; i < _entries.Count; i++) if (RectTransformUtility.RectangleContainsScreenPoint(_entries[i].rectTransform, mouse.position.ReadValue())) { _quest = i; ShowQuest(); }
            if (GameInput.Back || GameInput.JournalDown) Back();
        }

        // ------------------------------------------------------------ dojo
        private void BuildDojo()
        {
            var mid = new Vector2(0.5f, 0.5f); UiKit.Label("H", _page, new Vector2(0f, 1f), new Vector2(430f, -104f), new Vector2(700f, 70f), "Master Toker's Lessons", 48, UiKit.Ivory, TextAnchor.MiddleLeft, true); UiKit.Picture("Rule", _page, new Vector2(0f, 1f), new Vector2(330f, -146f), new Vector2(500f, 3f), ProceduralUiIcons.SoftGlow, UiKit.Gold);
            UiKit.Picture("PurseGlow", _page, new Vector2(1f, 1f), new Vector2(-150f, -92f), Vector2.one * 150f, ProceduralUiIcons.SoftGlow, new Color(1f, 0.52f, 0.12f, 0.6f)); UiKit.Picture("Purse", _page, new Vector2(1f, 1f), new Vector2(-150f, -92f), Vector2.one * 62f, ProceduralUiIcons.EchoGlyph, UiKit.Gold); _purse = UiKit.Label("PurseText", _page, new Vector2(1f, 1f), new Vector2(-150f, -150f), new Vector2(200f, 44f), "", 38, UiKit.Gold);
            for (int i = 0; i < Technique.All.Length; i++)
            {
                bool top = i < 4; Vector2 p = new Vector2(-720f + (top ? i : i - 4) * 206f + (top ? 0f : 103f), top ? 110f : -120f); var ring = UiKit.Picture("Medal", _page, mid, p, Vector2.one * 142f, ProceduralUiIcons.Medal, UiKit.Gold); UiKit.Picture("Icon", ring.transform, mid, Vector2.zero, Vector2.one * 76f, Technique.All[i].icon(), Color.white); _medals.Add(ring);
                _costs.Add(UiKit.Label("Cost", _page, mid, p + new Vector2(0f, -94f), new Vector2(180f, 34f), "", 26, UiKit.Gold));
            }
            float X = 400f; _halo = UiKit.Picture("Halo", _page, mid, new Vector2(X, 170f), Vector2.one * 420f, ProceduralUiIcons.SoftGlow, new Color(0.5f, 0.64f, 1f, 0.32f)); _bigRing = UiKit.Picture("Big", _page, mid, new Vector2(X, 170f), Vector2.one * 216f, ProceduralUiIcons.Medal, UiKit.Ivory); _bigIcon = UiKit.Picture("BigIcon", _bigRing.transform, mid, Vector2.zero, Vector2.one * 118f, null, Color.white);
            _name = UiKit.Label("Name", _page, mid, new Vector2(X, 16f), new Vector2(760f, 60f), "", 46, UiKit.Ivory, TextAnchor.MiddleCenter, true); _effect = UiKit.Label("Effect", _page, mid, new Vector2(X, -40f), new Vector2(760f, 44f), "", 30, UiKit.Ivory); _nextTitle = UiKit.Label("NextTitle", _page, mid, new Vector2(X, -128f), new Vector2(760f, 40f), "", 27, UiKit.Gold); _next = UiKit.Label("Next", _page, mid, new Vector2(X, -166f), new Vector2(760f, 40f), "", 27, UiKit.Gold);
            _keys = UiKit.Box("Keys", _page, new Vector2(0.5f, 0f), new Vector2(0f, 80f), Vector2.zero).gameObject.AddComponent<KeyLine>(); _keys.Set("[A] [D]  Choose        [E|A]  Learn (hold)        [Esc|B]  Leave", 27, UiKit.Soft); ShowTechnique();
        }

        private void ShowTechnique()
        {
            for (int i = 0; i < _medals.Count; i++) { var t = Technique.All[i]; bool can = !t.Maxed && ArpeggioSession.Echoes >= t.NextCost; _medals[i].color = i == _pick ? Color.white : t.Maxed ? new Color(0.62f, 0.90f, 0.66f) : can ? UiKit.Gold : new Color(0.50f, 0.46f, 0.44f); _medals[i].rectTransform.localScale = Vector3.one * (i == _pick ? 1.16f : 1f); _costs[i].text = t.Maxed ? "Mastered" : t.NextCost.ToString(); _costs[i].color = t.Maxed ? new Color(0.62f, 0.90f, 0.66f) : can ? UiKit.Gold : UiKit.Soft; }
            var c = Technique.All[_pick]; _bigIcon.sprite = c.icon(); _name.text = c.name; _effect.text = c.effect; _purse.text = ArpeggioSession.Echoes.ToString(); _nextTitle.text = _message.Length > 0 ? _message : c.Maxed ? "You have mastered this" : $"Level {c.Level + 1} of {c.cost.Length}"; _next.text = c.Maxed ? "" : $"{c.NextCost} echoes";
        }

        private void UpdateDojo(float dt)
        {
            int d = (GameInput.Right ? 1 : 0) - (GameInput.Left ? 1 : 0), n = _medals.Count, old = _pick; if (d != 0) _pick = (_pick + d + n) % n; if (GameInput.DownStep && _pick < 4) _pick = Mathf.Min(n - 1, _pick + 4); if (GameInput.Up && _pick >= 4) _pick -= 4;
            var mouse = Mouse.current; bool press = false; if (mouse != null && !GameInput.PadActive) for (int i = 0; i < n; i++) if (RectTransformUtility.RectangleContainsScreenPoint(_medals[i].rectTransform, mouse.position.ReadValue())) { if (mouse.delta.ReadValue().sqrMagnitude > 0f) _pick = i; press = _pick == i && mouse.leftButton.isPressed; }
            if (_pick != old) { _hold = 0f; _message = ""; ArpeggioMusicManager.Instance?.PlayTick(_pick); ShowTechnique(); }
            press |= GameInput.ConfirmHeld; if (!press) _said = 0f; _hold = press && _said == 0f ? _hold + dt : Mathf.Max(0f, _hold - dt * 3f);
            _bigRing.rectTransform.localScale = Vector3.one * (1f + _hold * 0.22f); _halo.color = Color.Lerp(new Color(0.5f, 0.64f, 1f, 0.32f), new Color(1f, 0.66f, 0.26f, 0.85f), _hold / 0.55f); _bigRing.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -_hold * 60f); _bigIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _hold * 60f);
            if (_hold > 0.55f) { _hold = 0f; _said = 1f; Learn(); }
            if (GameInput.Back) Show(Page.None, Page.None);
        }

        private void Learn()
        {
            var t = Technique.All[_pick]; if (t.Maxed) _message = "There is nothing more to teach here";
            else if (!ArpeggioSession.SpendEchoes(t.NextCost)) { _message = "Not enough echoes yet"; ArpeggioMusicManager.Instance?.PlayMiss(); }
            else { ArpeggioSession.Add(t.id, 1); ArpeggioSession.AutoSave(); GameManager.Instance?.Player?.RefreshLimits(true); ArpeggioMusicManager.Instance?.PlayGateUnseal(); _message = "Learned"; GameInput.Rumble(0.2f, 0.6f, 0.25f); }
            ShowTechnique();
        }
    }

    /// <summary>Player choices that outlive a save.</summary>
    public static class GameSettings
    {
        private static float Get(string k, float d) => PlayerPrefs.GetFloat("arpeggio_" + k, d);
        private static void Set(string k, float v) { PlayerPrefs.SetFloat("arpeggio_" + k, v); PlayerPrefs.Save(); }
        public static float Music { get => Get("music", 0.8f); set => Set("music", value); }
        public static float Effects { get => Get("effects", 0.8f); set => Set("effects", value); }
        public static bool Vibration { get => Get("vibration", 1f) > 0.5f; set => Set("vibration", value ? 1f : 0f); }
        public static bool Shake { get => Get("shake", 1f) > 0.5f; set => Set("shake", value ? 1f : 0f); }
        public static void ToggleFullscreen() { if (Screen.fullScreen) Screen.SetResolution(1280, 720, FullScreenMode.Windowed); else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow); }
    }
}
