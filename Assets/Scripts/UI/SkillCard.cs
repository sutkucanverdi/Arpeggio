using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>A new skill: what it is called, what it is good for and which button it is on. Waits until it was read.</summary>
    public class SkillCard : MonoBehaviour
    {
        public static SkillCard Instance { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => Instance = null;

        private CanvasGroup _group; private RectTransform _card, _rays; private Image _glyph; private Text _name, _what, _cost; private KeyLine _key, _next; private float _open, _age; private bool _on; private AbilityType _of;
        public bool IsOpen => _on;

        private void Awake()
        {
            Instance = this; _group = gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0f; _group.blocksRaycasts = false; var mid = new Vector2(0.5f, 0.5f);
            var veil = UiKit.Fill("Veil", transform).gameObject.AddComponent<Image>(); veil.color = new Color(0.01f, 0.01f, 0.05f, 0.72f); veil.raycastTarget = false; _card = UiKit.Box("Card", transform, mid, Vector2.zero, Vector2.zero);
            UiKit.Picture("Back", _card, mid, new Vector2(0f, -10f), new Vector2(1500f, 1000f), ProceduralUiIcons.SoftGlow, new Color(0.01f, 0.03f, 0.10f, 0.95f)); _rays = UiKit.Picture("Rays", _card, mid, new Vector2(0f, 170f), new Vector2(520f, 520f), ProceduralUiIcons.Star, new Color(0.40f, 0.86f, 1f, 0.16f)).rectTransform;
            UiKit.Picture("Glow", _card, mid, new Vector2(0f, 170f), new Vector2(520f, 520f), ProceduralUiIcons.SoftGlow, new Color(0.34f, 0.84f, 1f, 0.42f)); UiKit.Picture("Disc", _card, mid, new Vector2(0f, 170f), new Vector2(176f, 176f), ProceduralUiIcons.Disc, new Color(0.04f, 0.05f, 0.14f, 0.96f)); UiKit.Picture("Ring", _card, mid, new Vector2(0f, 170f), new Vector2(200f, 200f), ProceduralUiIcons.RingGold, Color.white);
            _glyph = UiKit.Picture("Glyph", _card, mid, new Vector2(0f, 170f), new Vector2(112f, 112f), ProceduralUiIcons.DashGlyph, Color.white);
            UiKit.Label("Kind", _card, mid, new Vector2(0f, 322f), new Vector2(900f, 40f), "NEW SKILL", 28, new Color(0.62f, 0.94f, 1f), TextAnchor.MiddleCenter, true); _name = UiKit.Label("Name", _card, mid, new Vector2(0f, 14f), new Vector2(1100f, 80f), "", 62, UiKit.Gold, TextAnchor.MiddleCenter, true);
            _what = UiKit.Label("What", _card, mid, new Vector2(0f, -70f), new Vector2(980f, 100f), "", 34, UiKit.Ivory); _key = UiKit.Box("Key", _card, mid, new Vector2(0f, -164f), Vector2.zero).gameObject.AddComponent<KeyLine>(); _cost = UiKit.Label("Cost", _card, mid, new Vector2(0f, -224f), new Vector2(900f, 36f), "", 25, UiKit.Soft); _next = UiKit.Box("Next", _card, mid, new Vector2(0f, -306f), Vector2.zero).gameObject.AddComponent<KeyLine>();
        }

        public void Show(AbilityType skill)
        {
            _of = skill; _on = true; _age = 0f; GameManager.Instance.SetDialogueOpen(true); GameManager.Instance.SetPrompt(string.Empty); ArpeggioMusicManager.Instance?.PlayShrineChime();
            switch (skill)
            {
                case AbilityType.WindDash: Fill("WIND DASH", "Rush forward, even in the air. Cross wide gaps and slip past a blade.", "Press *[L]* to dash", "Costs 1 Energy. Works once in every jump.", ProceduralUiIcons.DashGlyph); break;
                case AbilityType.SpiritArc: Fill("SPIRIT ARC", "Send a sound that flies. It rings bells that hang too high for your sword.", "Press *[K]* to send it", "Costs 1 Energy. Sword hits fill it again.", ProceduralUiIcons.ArcGlyph); break;
                default: Fill("CHORD SMASH", "Strike the ground with a whole chord. It throws back everyone around you.", "Press *[Q]* to strike", "Costs 2 Energy. Sword hits fill it again.", ProceduralUiIcons.SmashGlyph); break;
            }
        }

        private void Fill(string n, string what, string key, string cost, Sprite s) { _name.text = n; _what.text = what; _cost.text = cost; _glyph.sprite = s; _key.Set(key, 40, UiKit.Ivory); _next.Set("[E|A] Continue", 26, UiKit.Soft); }

        private void Update()
        {
            if (StoryPause.Holds) return;
            float dt = Time.unscaledDeltaTime; _open = Mathf.MoveTowards(_open, _on ? 1f : 0f, dt * 3.4f); _group.alpha = UiKit.Ease(_open); _card.localScale = Vector3.one * (0.90f + 0.10f * UiKit.Ease(_open)); _rays.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 14f); if (!_on) return;
            _age += dt; _next.transform.localScale = Vector3.one * (_age > 0.7f ? 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4f) : 0.001f); if (_age < 0.7f || !GameInput.NextLine) return;
            _on = false; GameManager.Instance.SetDialogueOpen(false); GameManager.Instance.ShowSubtleToast(_of == AbilityType.WindDash ? "Try it now:   [L]" : _of == AbilityType.SpiritArc ? "Try it now:   [K]" : "Try it now:   [Q]", 3.4f);
        }
    }
}
