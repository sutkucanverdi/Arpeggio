using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>What stands around the strings while the song is played: the keys under the rings, the harmony, the streak and a word for every note.</summary>
    [DefaultExecutionOrder(110)]
    public class ConcertUI : MonoBehaviour
    {
        private SummitConcert _song; private CanvasGroup _group, _how, _result, _partGroup; private readonly RectTransform[] _keys = new RectTransform[5]; private readonly KeyLine[] _caps = new KeyLine[5]; private readonly Image[] _dots = new Image[5];
        private RectTransform _word, _streakRt, _fillRt; private Text _wordText, _streak, _times, _partName, _partLine, _resultTitle, _resultLine, _resultWhy, _share, _count; private Image _fill, _glow; private int _streakWas, _shareWas = -1; private float _pop, _resultAt = -1f;

        private static readonly string[] Names = { "DO", "RE", "MI", "SOL", "LA" };
        private static readonly string[] Lines = { "Only the drum and your flute", "The flute remembers the wind", "The viola draws a long breath", "The strings begin to run", "Everyone. All five of them." };

        public static ConcertUI Make(SummitConcert song)
        {
            var hud = FindAnyObjectByType<OriHudUI>(); var rt = UiKit.Fill("Concert", hud.transform.parent); rt.SetSiblingIndex(hud.transform.GetSiblingIndex() + 1); var ui = rt.gameObject.AddComponent<ConcertUI>(); ui._song = song; ui.Build(); return ui;
        }

        private void Build()
        {
            Vector2 mid = new Vector2(0.5f, 0.5f), top = new Vector2(0.5f, 1f), left = new Vector2(0f, 0.5f), right = new Vector2(1f, 0.5f); _group = gameObject.AddComponent<CanvasGroup>(); _group.blocksRaycasts = false; _group.alpha = 0f; var dim = UiKit.Fill("Night", transform).gameObject.AddComponent<Image>(); dim.sprite = ProceduralUiIcons.Vignette; dim.raycastTarget = false; dim.color = new Color(0.02f, 0.01f, 0.08f, 0.72f);
            for (int i = 0; i < 5; i++) { _keys[i] = UiKit.Box("Key" + i, transform, mid, Vector2.zero, Vector2.zero); _caps[i] = _keys[i].gameObject.AddComponent<KeyLine>(); _caps[i].Set("[" + GameInput.StringKeys[i] + "]", 34, UiKit.Ivory); }

            // Harmony: a string of light on the left that fills from below.
            var bar = UiKit.Box("Harmony", transform, left, new Vector2(150f, -20f), new Vector2(40f, 520f)); UiKit.Picture("Shade", bar, mid, Vector2.zero, new Vector2(260f, 760f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0f, 0.05f, 0.75f)); UiKit.Picture("Back", bar, mid, Vector2.zero, new Vector2(18f, 520f), ProceduralUiIcons.WhiteRect, new Color(0.10f, 0.08f, 0.20f, 0.95f));
            _fill = UiKit.Picture("Fill", bar, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(12f, 300f), ProceduralUiIcons.WhiteRect, UiKit.Gold); _fillRt = _fill.rectTransform; _fillRt.pivot = new Vector2(0.5f, 0f); _glow = UiKit.Picture("Tip", bar, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(90f, 90f), ProceduralUiIcons.SoftGlow, UiKit.Gold);
            UiKit.Label("Name", bar, new Vector2(0.5f, 0f), new Vector2(0f, -36f), new Vector2(260f, 40f), "HARMONY", 28, UiKit.Gold);

            _streakRt = UiKit.Box("Streak", transform, right, new Vector2(-210f, 40f), new Vector2(300f, 260f)); UiKit.Picture("Shade", _streakRt, mid, Vector2.zero, new Vector2(560f, 460f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0f, 0.05f, 0.72f));
            _streak = UiKit.Label("Count", _streakRt, mid, new Vector2(0f, 22f), new Vector2(300f, 110f), "0", 92, UiKit.Ivory, TextAnchor.MiddleCenter, true, true); UiKit.Label("What", _streakRt, mid, new Vector2(0f, -54f), new Vector2(300f, 34f), "notes in a row", 28, UiKit.Ivory); _share = UiKit.Label("Share", _streakRt, mid, new Vector2(0f, -104f), new Vector2(360f, 34f), "", 26, UiKit.Ivory); _times = UiKit.Label("Times", _streakRt, mid, new Vector2(0f, 104f), new Vector2(300f, 50f), "", 40, UiKit.Gold, TextAnchor.MiddleCenter, true, true);

            var part = UiKit.Box("Part", transform, top, new Vector2(0f, -96f), new Vector2(1200f, 170f)); UiKit.Picture("Shade", part, mid, new Vector2(0f, 6f), new Vector2(1000f, 300f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0f, 0.05f, 0.70f)); for (int i = 0; i < 5; i++) _dots[i] = UiKit.Picture("Dot", part, mid, new Vector2((i - 2) * 46f, 46f), Vector2.one * 22f, ProceduralUiIcons.Disc, Color.white);
            var name = UiKit.Box("PartName", part, mid, Vector2.zero, new Vector2(1200f, 120f)); _partGroup = name.gameObject.AddComponent<CanvasGroup>(); _partName = UiKit.Label("Name", name, mid, new Vector2(0f, 2f), new Vector2(1200f, 60f), "", 50, UiKit.Ivory, TextAnchor.MiddleCenter, true); _partLine = UiKit.Label("Line", name, mid, new Vector2(0f, -42f), new Vector2(1200f, 36f), "", 30, UiKit.Ivory);
            _count = UiKit.Label("CountIn", transform, new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(400f, 200f), "", 150, UiKit.Gold, TextAnchor.MiddleCenter, true, true);

            _word = UiKit.Box("Word", transform, mid, Vector2.zero, new Vector2(300f, 50f)); _wordText = UiKit.Label("T", _word, mid, Vector2.zero, new Vector2(300f, 50f), "", 32, UiKit.Ivory, TextAnchor.MiddleCenter, true);

            var how = UiKit.Box("How", transform, new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(1300f, 300f)); _how = how.gameObject.AddComponent<CanvasGroup>(); UiKit.Picture("Shade", how, mid, Vector2.zero, new Vector2(1900f, 620f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0f, 0.05f, 0.92f));
            UiKit.Label("Title", how, mid, new Vector2(0f, 104f), new Vector2(1300f, 80f), "THE SONG OF THE FIVE VOICES", 56, UiKit.Ivory, TextAnchor.MiddleCenter, true); void Row(string s, float y, int size, Color c) => UiKit.Box("Row", how, mid, new Vector2(0f, y), Vector2.zero).gameObject.AddComponent<KeyLine>().Set(s, size, c);
            Row("Cover a hole when its light *reaches* it. Keep it covered for the *long* ones.", 34f, 30, UiKit.Ivory); Row("Play *80%* of the notes and the Guardian's armor breaks.", -14f, 30, UiKit.Ivory); Row("Try the holes first, then [Enter|Y] begin", -84f, 32, UiKit.Gold);

            var res = UiKit.Box("Result", transform, new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(1300f, 300f)); _result = res.gameObject.AddComponent<CanvasGroup>(); _result.alpha = 0f; UiKit.Picture("Shade", res, mid, Vector2.zero, new Vector2(1700f, 560f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0f, 0.05f, 0.88f)); _resultTitle = UiKit.Label("Title", res, mid, new Vector2(0f, 40f), new Vector2(1300f, 110f), "", 84, UiKit.Gold, TextAnchor.MiddleCenter, true); _resultLine = UiKit.Label("Line", res, mid, new Vector2(0f, -40f), new Vector2(1300f, 50f), "", 32, UiKit.Ivory); _resultWhy = UiKit.Label("Why", res, mid, new Vector2(0f, -92f), new Vector2(1500f, 44f), "", 28, UiKit.Soft);
        }

        public void Result(bool gold) { _resultAt = Time.time; _resultTitle.text = gold ? "GOLDEN HARMONY" : "THE SONG IS WHOLE"; _resultLine.text = UiKit.Shine($"*{Mathf.FloorToInt(100f * _song.Played / Mathf.Max(1, _song.Total))}%* of the notes, {_song.BestStreak} in a row"); _resultWhy.text = gold ? "The Guardian's armor is broken, and your blade will find harmony twice as often." : "Play 80% and the Guardian's armor breaks. The way is open all the same."; }

        private Vector2 At(Vector3 world, Camera cam) { Vector3 v = cam.WorldToViewportPoint(world); var area = ((RectTransform)transform).rect; return new Vector2((v.x - 0.5f) * area.width, (v.y - 0.5f) * area.height); }

        private void LateUpdate()
        {
            var gm = GameManager.Instance; var cam = Camera.main; if (gm == null || cam == null || _song == null) return; float dt = Time.unscaledDeltaTime; bool play = _song.Now == SummitConcert.Stage.Playing, broken = _song.Now == SummitConcert.Stage.Broken, ready = _song.Now == SummitConcert.Stage.Ready;
            _group.alpha = Mathf.MoveTowards(_group.alpha, gm.IsGameplayActive ? 1f : 0f, dt * 5f); _how.alpha = Mathf.MoveTowards(_how.alpha, ready ? 1f : 0f, dt * 3f); _result.alpha = Mathf.MoveTowards(_result.alpha, _resultAt > 0f || broken ? 1f : 0f, dt * 3f);
            if (broken) { _resultTitle.text = "SILENCE TEARS THE SONG"; _resultLine.text = "Breathe in. This part once more."; _resultWhy.text = ""; } _partGroup.alpha = play && _song.Beat > 5f ? Mathf.Clamp01(5f - (Time.time - _song.PartAt)) * Mathf.Clamp01((Time.time - _song.PartAt) * 4f) : 0f;
            for (int i = 0; i < 5; i++)
            {
                _keys[i].anchoredPosition = At(SummitConcert.Ring(i) + new Vector3(0f, -0.34f, -0.76f), cam); _keys[i].localScale = Vector3.one * (_song.Pressed(i) ? 0.90f : 1f); var c = VoiceBell.Tints[i]; c.a = i < _song.Part || _resultAt > 0f ? 1f : i == _song.Part && !ready ? 0.65f + 0.35f * Mathf.Sin(Time.time * 5f) : 0.22f; _dots[i].color = c;
            }
            float h = _song.Harmony; _fillRt.sizeDelta = new Vector2(12f, Mathf.Lerp(_fillRt.sizeDelta.y, 516f * h, dt * 8f)); var tint = Color.Lerp(new Color(1f, 0.28f, 0.36f), UiKit.Gold, Mathf.InverseLerp(0.15f, 0.5f, h)); if (h < 0.25f) tint.a = 0.7f + 0.3f * Mathf.Sin(Time.time * 12f); _fill.color = tint; _glow.rectTransform.anchoredPosition = new Vector2(0f, _fillRt.sizeDelta.y); tint.a = 0.8f; _glow.color = tint;
            if (_song.Streak > _streakWas) _pop = 1f; if (_song.Streak != _streakWas) { _streakWas = _song.Streak; _streak.text = _streakWas.ToString(); _times.text = _song.Times > 1 ? "x" + _song.Times : ""; } _pop = Mathf.MoveTowards(_pop, 0f, dt * 6f); _streak.transform.localScale = Vector3.one * (1f + 0.16f * _pop); _streak.color = Color.Lerp(UiKit.Ivory, UiKit.Gold, (_song.Times - 1) / 3f); _streakRt.gameObject.SetActive(!ready); int share = Mathf.FloorToInt(100f * _song.Share); if (share != _shareWas) { _shareWas = share; _share.text = $"{share}% played"; } _share.color = share >= Mathf.RoundToInt(100f * SummitConcert.GoldPart) ? UiKit.Gold : UiKit.Ivory;
            int part = Mathf.Clamp(_song.Part, 0, 4); if (_partName.text != Names[part]) { _partName.text = Names[part]; _partLine.text = Lines[part]; }
            float before = _song.StartsAt - _song.Beat; _count.text = play && before > 0f && before <= 4f ? Mathf.CeilToInt(before).ToString() : ""; if (_count.text != "") { float u = 1f - Mathf.Repeat(before, 1f); _count.transform.localScale = Vector3.one * (1.25f - 0.25f * UiKit.Ease(u * 2f)); _count.color = UiKit.Gold.WithAlpha(1f - u * 0.7f); }
            float age = Time.time - _song.WordAt; if (age < 0.5f && play) { if (_wordText.text != _song.Word) _wordText.text = _song.Word; _wordText.color = _song.WordColor.WithAlpha(1f - UiKit.Ease((age - 0.2f) / 0.3f)); _word.anchoredPosition = At(SummitConcert.Ring(_song.WordLane) + Vector3.up * 0.75f, cam) + Vector2.up * (age * 70f); _word.localScale = Vector3.one * (1f + 0.35f * Mathf.Exp(-age * 18f)); } else _wordText.color = Color.clear;
        }
    }
}
