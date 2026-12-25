using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>The shelf of saved journeys: one card each. Used by the title screen and by the pause menu.</summary>
    public class SaveSlotsUI : MonoBehaviour
    {
        public enum Mode { Open, New, Copy }
        private const float CardW = 396f, CardH = 474f, Gap = 28f;

        private Mode _mode; private Action<int> _pick; private Action _back; private int _at; private float _age; private RectTransform _row, _ask; private readonly RectTransform[] _cards = new RectTransform[ArpeggioSession.SlotCount]; private readonly CanvasGroup[] _dim = new CanvasGroup[ArpeggioSession.SlotCount]; private readonly Image[] _edge = new Image[ArpeggioSession.SlotCount];
        private KeyLine _keys; private Text _erase, _leave;

        public static SaveSlotsUI Build(Transform page, Mode mode, int at, Action<int> pick, Action back)
        {
            MenuUI.Heading(page, mode == Mode.Open ? "Journeys" : mode == Mode.New ? "A new journey" : "Save to another place", mode == Mode.Open ? "Every song waits where you left it." : mode == Mode.New ? "Choose where it will be kept." : "Your journey goes on. A copy of this moment stays here.");
            var ui = UiKit.Fill("Slots", page).gameObject.AddComponent<SaveSlotsUI>(); ui._mode = mode; ui._pick = pick; ui._back = back; ui._at = Mathf.Clamp(at, 0, ArpeggioSession.SlotCount - 1); ui.Draw(); return ui;
        }

        /// <summary>"Courtyard Spirit Spring" is long for a small card.</summary>
        public static string Short(string well) => string.IsNullOrEmpty(well) ? "The valley" : well.Replace(" Spirit Spring", "").Replace(" Spirit Well", "");
        public static string Clock(float minutes) => minutes < 60f ? $"{Mathf.Max(1, Mathf.FloorToInt(minutes))} min" : $"{Mathf.FloorToInt(minutes / 60f)} h {Mathf.FloorToInt(minutes % 60f)} min";

        private void Draw()
        {
            var mid = new Vector2(0.5f, 0.5f); if (_row != null) Destroy(_row.gameObject); _row = UiKit.Box("Row", transform, mid, new Vector2(0f, -28f), Vector2.zero); int n = ArpeggioSession.SlotCount;
            for (int i = 0; i < n; i++)
            {
                var s = ArpeggioSession.Look(i); var card = _cards[i] = UiKit.Box("Card_" + i, _row, mid, new Vector2((i - (n - 1) * 0.5f) * (CardW + Gap), 0f), new Vector2(CardW, CardH)); _dim[i] = card.gameObject.AddComponent<CanvasGroup>();
                _edge[i] = UiKit.Picture("Edge", card, mid, Vector2.zero, new Vector2(CardW + 8f, CardH + 8f), null, UiKit.Gold); UiKit.Picture("Back", card, mid, Vector2.zero, new Vector2(CardW, CardH), null, new Color(0.055f, 0.062f, 0.125f, 1f));
                UiKit.Label("Number", card, new Vector2(0f, 1f), new Vector2(30f, 26f), new Vector2(60f, 34f), (i + 1).ToString(), 24, UiKit.Gold, TextAnchor.MiddleCenter, true);
                if (s == null)
                {
                    UiKit.Picture("Glow", card, mid, new Vector2(0f, 60f), Vector2.one * 260f, ProceduralUiIcons.SoftGlow, new Color(0.42f, 0.50f, 0.90f, 0.20f)); UiKit.Picture("Note", card, mid, new Vector2(0f, 60f), Vector2.one * 92f, ProceduralUiIcons.NoteGlyph, new Color(0.66f, 0.72f, 0.92f, 0.45f));
                    UiKit.Label("Empty", card, mid, new Vector2(0f, -56f), new Vector2(CardW - 30f, 44f), "Empty", 32, UiKit.Soft, TextAnchor.MiddleCenter, true); UiKit.Label("Hint", card, mid, new Vector2(0f, -100f), new Vector2(CardW - 30f, 34f), _mode == Mode.Copy ? "Save here" : "Start a new journey here", 22, UiKit.Soft); continue;
                }
                SavePicture.Show(card, s, new Vector2(CardW - 16f, 214f)).rectTransform.anchoredPosition = new Vector2(0f, CardH * 0.5f - 115f);
                UiKit.Label("Where", card, mid, new Vector2(0f, -14f), new Vector2(CardW - 24f, 44f), Short(s.wellName), 29, UiKit.Ivory, TextAnchor.MiddleCenter, true);
                for (int k = 0; k < 5; k++) { bool has = k == 0 || s.notes != null && k - 1 < s.notes.Length && s.notes[k - 1]; UiKit.Picture("Voice" + k, card, mid, new Vector2((k - 2) * 50f, -66f), Vector2.one * 38f, ProceduralUiIcons.NoteGlyph, has ? UiKit.Gold : new Color(0.5f, 0.55f, 0.75f, 0.30f)); }
                UiKit.Label("Voices", card, mid, new Vector2(0f, -108f), new Vector2(CardW - 24f, 30f), s.finished ? "<color=#8FE39A>The lullaby is whole</color>" : $"{s.voices} of 5 voices", 22, UiKit.Soft);
                UiKit.Picture("Rule", card, mid, new Vector2(0f, -134f), new Vector2(260f, 2f), ProceduralUiIcons.SoftGlow, UiKit.Gold);
                UiKit.Label("Time", card, mid, new Vector2(0f, -162f), new Vector2(CardW - 24f, 32f), UiKit.Shine($"*{Clock(s.minutes)}*     {s.echoes} echoes"), 24, UiKit.Ivory); UiKit.Label("When", card, mid, new Vector2(0f, -198f), new Vector2(CardW - 24f, 30f), s.when == DateTime.MinValue ? "" : s.when.ToString("d MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture), 20, UiKit.Soft);
            }
            if (_keys == null) { _keys = UiKit.Box("Keys", transform, new Vector2(0.5f, 0f), new Vector2(0f, 84f), Vector2.zero).gameObject.AddComponent<KeyLine>(); _leave = UiKit.Label("Leave", transform, new Vector2(0f, 1f), new Vector2(120f, -70f), new Vector2(160f, 50f), "\u2039  Back", 28, UiKit.Soft, TextAnchor.MiddleLeft); }
            _erase = UiKit.Label("Erase", _row, mid, Vector2.zero, new Vector2(150f, 40f), "Delete", 22, UiKit.Soft);
            Step(0);
        }

        private void Step(int d)
        {
            int n = ArpeggioSession.SlotCount; _at = (_at + d + n) % n; if (d != 0) ArpeggioMusicManager.Instance?.PlayTick(_at); bool there = ArpeggioSession.HasSlot(_at);
            _erase.gameObject.SetActive(there && _mode == Mode.Open); _erase.rectTransform.anchoredPosition = _cards[_at].anchoredPosition + new Vector2(0f, -CardH * 0.5f - 36f);
            string go = _mode == Mode.Copy ? "Save here" : !there ? "Begin" : _mode == Mode.New ? "Replace" : "Play"; _keys.Set($"[A] [D]  Choose        [Enter|A]  {go}" + (there && _mode == Mode.Open ? "        [Del|X]  Delete" : "") + "        [Esc|B]  Back", 25, UiKit.Soft);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; _age += dt;
            for (int i = 0; i < _cards.Length; i++) { bool on = i == _at; _cards[i].localScale = Vector3.Lerp(_cards[i].localScale, Vector3.one * (on ? 1.05f : 0.97f), dt * 14f); _dim[i].alpha = Mathf.Lerp(_dim[i].alpha, _ask != null ? 0.25f : on ? 1f : 0.62f, dt * 14f); var c = on && _ask == null ? UiKit.Gold : new Color(0.4f, 0.45f, 0.7f, 0.35f); _edge[i].color = Color.Lerp(_edge[i].color, c, dt * 14f); }
            if (_ask != null || _age < 0.15f) return;
            if (GameInput.Left) Step(-1); else if (GameInput.Right) Step(1);
            bool take = GameInput.Confirm;
            bool click = GameInput.Clicked(out Vector2 at), wipe = GameInput.Erase, leave = GameInput.Back; bool overErase = _erase.gameObject.activeSelf && MenuUI.Hit(_erase.rectTransform, at), overLeave = MenuUI.Hit(_leave.rectTransform, at); _erase.color = overErase ? Color.white : UiKit.Soft; _leave.color = overLeave ? Color.white : UiKit.Soft; if (click) { wipe |= overErase; leave |= overLeave; }
            if (click) for (int i = 0; i < _cards.Length; i++) if (MenuUI.Hit(_cards[i], at)) { if (i != _at) Step(i - _at); else take = true; }
            if (take) { Take(); return; }
            if (wipe && _mode == Mode.Open && ArpeggioSession.HasSlot(_at)) { int slot = _at; Ask("Delete this journey?", "This cannot be undone from the game.", "Delete it", () => { ArpeggioSession.Clear(slot); Draw(); }); return; }
            if (leave) _back?.Invoke();
        }

        private void Take()
        {
            int slot = _at; ArpeggioMusicManager.Instance?.PlayTick(4); bool there = ArpeggioSession.HasSlot(slot);
            if (there && _mode == Mode.New) Ask("Begin again here?", "The journey that is kept here will be gone.", "Replace it", () => _pick(slot));
            else if (there && _mode == Mode.Copy && slot != ArpeggioSession.Slot) Ask("Save here?", "The journey that is kept here will be gone.", "Replace it", () => _pick(slot));
            else _pick(slot);
        }

        private void Ask(string title, string line, string yes, Action act)
        {
            var mid = new Vector2(0.5f, 0.5f); _ask = UiKit.Box("Ask", transform, mid, new Vector2(0f, -20f), new Vector2(860f, 360f)); UiKit.Picture("Edge", _ask, mid, Vector2.zero, new Vector2(866f, 366f), null, new Color(1f, 0.76f, 0.30f, 0.8f)); UiKit.Picture("Back", _ask, mid, Vector2.zero, new Vector2(860f, 360f), null, new Color(0.04f, 0.045f, 0.10f, 1f));
            UiKit.Label("Title", _ask, mid, new Vector2(0f, 116f), new Vector2(820f, 56f), title, 42, UiKit.Ivory, TextAnchor.MiddleCenter, true); UiKit.Label("Line", _ask, mid, new Vector2(0f, 62f), new Vector2(820f, 40f), line, 25, UiKit.Soft);
            void Close() { if (_ask != null) Destroy(_ask.gameObject); _ask = null; _age = 0f; }
            var m = MenuList.Make(_ask, mid, new Vector2(0f, -30f), 34, 66f, false); m.Back = Close; m.Add(() => "Keep it", _ => Close()).Add(() => yes, _ => { Close(); act(); });
        }
    }

    /// <summary>A small photo of the place where a journey was saved.</summary>
    public static class SavePicture
    {
        public static void Take(int slot)
        {
            var cam = Camera.main; if (cam == null) return; var rt = RenderTexture.GetTemporary(640, 360, 24, RenderTextureFormat.ARGB32); var old = cam.targetTexture; var act = RenderTexture.active; Texture2D shot = null;
            try { cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; shot = new Texture2D(640, 360, TextureFormat.RGB24, false); shot.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); shot.Apply(); File.WriteAllBytes(ArpeggioSession.PictureOf(slot), shot.EncodeToJPG(88)); }
            catch (Exception ex) { Debug.LogWarning($"[SavePicture] {ex.Message}"); }
            finally { cam.targetTexture = old; RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt); if (shot != null) UnityEngine.Object.Destroy(shot); }
        }

        /// <summary>The player's own photo, or a picture of that spring for journeys that have none yet.</summary>
        public static RawImage Show(Transform parent, ArpeggioSession.SlotInfo s, Vector2 size)
        {
            Texture tex = null; string file = ArpeggioSession.PictureOf(s.slot); bool own = false;
            try { if (File.Exists(file)) { var t = new Texture2D(2, 2, TextureFormat.RGB24, false); if (t.LoadImage(File.ReadAllBytes(file))) { tex = t; own = true; } } } catch { }
            if (tex == null) tex = Resources.Load<Texture2D>("Places/" + s.wellId); if (tex == null) tex = Resources.Load<Texture2D>("Places/CourtyardWell");
            var r = UiKit.Box("Picture", parent, new Vector2(0.5f, 0.5f), Vector2.zero, size).gameObject.AddComponent<RawImage>(); r.texture = tex; r.color = tex != null ? Color.white : new Color(0.10f, 0.12f, 0.22f); r.raycastTarget = false; if (own) r.gameObject.AddComponent<OwnedPicture>().texture = tex;
            if (tex != null) { float want = size.x / size.y, have = tex.width / (float)tex.height; r.uvRect = have > want ? new Rect((1f - want / have) * 0.5f, 0f, want / have, 1f) : new Rect(0f, (1f - have / want) * 0.5f, 1f, have / want); } return r;
        }
    }
}
