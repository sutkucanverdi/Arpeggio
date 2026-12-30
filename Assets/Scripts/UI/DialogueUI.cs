using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>Conversations: no box, only words that appear in the air while the camera leans in.</summary>
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private CanvasGroup _group; private Text _name, _text; private KeyLine _next; private RectTransform _lineL, _lineR;
        private readonly List<(char c, bool gold)> _chars = new List<(char, bool)>();
        private List<string> _lines; private int _at; private float _shown, _open; private Villager _who; private Action _done; private bool _playing; private int _frame;

        public bool IsOpen => _playing;

        private void Awake()
        {
            Instance = this; _group = gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false;
            var top = new Vector2(0.5f, 1f); UiKit.Picture("Band", transform, top, new Vector2(0f, -250f), new Vector2(2300f, 560f), ProceduralUiIcons.SoftGlow, new Color(0f, 0f, 0.02f, 0.97f));
            _name = UiKit.Label("Name", transform, top, new Vector2(0f, -150f), new Vector2(900f, 40f), "", 27, UiKit.Gold, TextAnchor.MiddleCenter, true);
            _text = UiKit.Label("Text", transform, top, new Vector2(0f, -236f), new Vector2(1080f, 130f), "", 40, UiKit.Ivory, TextAnchor.MiddleCenter, false, true);
            _lineL = UiKit.Picture("L", transform, top, new Vector2(-235f, -338f), new Vector2(390f, 3f), ProceduralUiIcons.SoftGlow, new Color(0.80f, 0.86f, 1f, 0.95f)).rectTransform; _lineR = UiKit.Picture("R", transform, top, new Vector2(235f, -338f), new Vector2(390f, 3f), ProceduralUiIcons.SoftGlow, new Color(0.80f, 0.86f, 1f, 0.95f)).rectTransform;
            _next = UiKit.Box("Next", transform, top, new Vector2(0f, -338f), Vector2.zero).gameObject.AddComponent<KeyLine>(); _next.Set("[E|A]", 24, UiKit.Ivory);
        }

        public bool IsPlaying => _playing;
        /// <summary>From the pause menu: straight to the end of the talk.</summary>
        public void SkipNow() => _skip = _playing;
        private bool _skip;

        public void Play(Villager who, List<string> lines, Action done)
        {
            _who = who; _lines = lines; _done = done; _at = 0; _playing = true; _frame = Time.frameCount;
            _name.text = who.DisplayName; var gm = GameManager.Instance; gm.SetDialogueOpen(true); gm.SetPrompt(string.Empty);
            Vector3 cat = gm.Player.transform.position; OriFollowCamera.Instance?.Focus((cat + who.transform.position) * 0.5f);
            Load();
        }

        private void OnEnable() => Lang.Changed += Again;
        private void OnDisable() => Lang.Changed -= Again;
        /// <summary>The language was changed in the pause menu: the same sentence goes on in the new one.</summary>
        private void Again() { if (!_playing) return; float part = _chars.Count > 0 ? _shown / _chars.Count : 0f; Spell(); _shown = part * _chars.Count; Draw(); }

        private void Spell() { _chars.Clear(); bool g = false; foreach (char c in Lang.T(_lines[_at])) { if (c == '*') g = !g; else _chars.Add((c, g)); } }

        private void Load()
        {
            Spell(); _shown = 0f; if (_who.Motion != null) _who.Motion.Talking = true;
        }

        private void Update()
        {
            if (StoryPause.Holds) return;
            float dt = Time.unscaledDeltaTime; _open = Mathf.MoveTowards(_open, _playing ? 1f : 0f, dt * 4f); _group.alpha = UiKit.Ease(_open);
            _lineL.localScale = _lineR.localScale = new Vector3(UiKit.Ease(_open), 1f, 1f);
            if (!_playing) return;
            int before = Mathf.FloorToInt(_shown); float pace = 46f;
            if (before > 0 && before < _chars.Count) { char p = _chars[before - 1].c; if (p == '.' || p == '?' || p == '!') pace = 7f; else if (p == ',') pace = 16f; }
            _shown = Mathf.Min(_chars.Count, _shown + dt * pace); bool full = _shown >= _chars.Count;
            if (Mathf.FloorToInt(_shown) / 4 != before / 4 && !full) ArpeggioMusicManager.Instance?.PlayVoice(_who.DisplayName.Length + _at + before / 4);
            if (full && _who.Motion != null) _who.Motion.Talking = false;
            Draw(); _next.transform.localScale = Vector3.one * (full ? 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.06f : 0.001f);

            if (Time.frameCount <= _frame) return;
            bool go = GameInput.NextLine;
            if (GameInput.SkipTalk || _skip) { _skip = false; _at = _lines.Count - 1; go = full = true; }
            if (!go) return;
            if (!full) { _shown = _chars.Count; return; }
            if (++_at < _lines.Count) { Load(); return; }
            _playing = false; if (_who.Motion != null) _who.Motion.Talking = false; OriFollowCamera.Instance?.Release();
            GameManager.Instance.SetDialogueOpen(false); var d = _done; _done = null; d?.Invoke();
        }

        // Letters fade in one after another.
        private void Draw()
        {
            var b = new StringBuilder(_chars.Count * 3); int state = -1;
            for (int i = 0; i < _chars.Count; i++)
            {
                int a = Mathf.Clamp(Mathf.RoundToInt((_shown - i) / 5f * 4f), 0, 4), s = a * 2 + (_chars[i].gold ? 1 : 0);
                if (s != state) { if (state >= 0) b.Append("</color>"); b.Append(_chars[i].gold ? "<color=#FFC24D" : "<color=#F7F5EE").Append((a * 255 / 4).ToString("X2")).Append('>'); state = s; }
                b.Append(_chars[i].c);
            }
            if (state >= 0) b.Append("</color>"); _text.text = b.ToString();
        }
    }
}
