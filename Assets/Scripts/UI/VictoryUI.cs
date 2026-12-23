using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>After the last note.</summary>
    public class VictoryUI : MonoBehaviour
    {
        private CanvasGroup _g; private bool _built;
        private void Awake() { _g = gameObject.AddComponent<CanvasGroup>(); _g.alpha = 0f; _g.blocksRaycasts = false; }
        private void Update()
        {
            var gm = GameManager.Instance; bool on = gm != null && gm.IsVictory && !gm.IsCutsceneOpen; _g.alpha = Mathf.MoveTowards(_g.alpha, on ? 1f : 0f, Time.unscaledDeltaTime * 0.8f); if (!on || _built) return; _built = true; _g.blocksRaycasts = true;
            var v = UiKit.Fill("Veil", transform).gameObject.AddComponent<Image>(); v.color = new Color(0.02f, 0.02f, 0.07f, 0.84f); MenuUI.Heading(transform, "Harmony Restored", "The valley sings again."); UiKit.Label("Stats", transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(1200f, 60f), UiKit.Shine($"Voices  *5*/5        Quests  *{Quests.DoneCount()}*/{Quests.All.Length}        Explored  *{Mathf.RoundToInt(ArpeggioSession.ExploredShare() * 100f)}%*"), 34, UiKit.Ivory);
            var m = MenuList.Make(transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), 40, 70f, false); m.Add(() => "Title Screen", _ => gm.ReturnToMainMenu());
        }
    }
}
