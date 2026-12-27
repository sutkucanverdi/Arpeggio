using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>A text that shows what it is given in the chosen language, and changes with it.</summary>
    public class LangText : Text
    {
        /// <summary>Already in the right words (typed letter by letter, or a piece of a longer line).</summary>
        public bool Raw;
        private string _given;

        public override string text { get => base.text; set { _given = value; base.text = Raw ? value : Say(value); } }

        private static string Say(string s) => UiKit.WasShined(s, out _) ? s : Lang.T(s);
        protected override void OnEnable() { base.OnEnable(); Lang.Changed += Again; Again(); }
        protected override void OnDisable() { Lang.Changed -= Again; base.OnDisable(); }
        private void Again()
        {
            if (Raw || string.IsNullOrEmpty(_given)) return;
            if (UiKit.WasShined(_given, out var source)) _given = UiKit.Shine(source);
            base.text = Say(_given);
        }
    }
}
