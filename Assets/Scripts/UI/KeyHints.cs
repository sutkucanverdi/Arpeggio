using UnityEngine;

namespace Arpeggio
{
    /// <summary>One small key beside the cat, where it is of use: climbing until it is known, the hat in a rising wind, before the first hard landings and against the first blows.</summary>
    public class KeyHints : MonoBehaviour
    {
        private const string Climbed = "knows_climb"; private const float Fade = 9f;
        private CanvasGroup _group; private RectTransform _box; private KeyLine _keys; private string _key = ""; private float _k, _fall, _hold, _side = 1f;

        /// <summary>The key that is shown now, or nothing.</summary>
        public string Shown => _k > 0.5f ? _key : "";

        private void Awake()
        {
            _group = gameObject.AddComponent<CanvasGroup>(); _group.blocksRaycasts = false; _group.alpha = 0f; var mid = new Vector2(0.5f, 0.5f); _box = UiKit.Box("Key", transform, mid, Vector2.zero, Vector2.zero);
            UiKit.Picture("Shade", _box, mid, Vector2.zero, new Vector2(190f, 190f), ProceduralUiIcons.SoftGlow, new Color(0.02f, 0.01f, 0.05f, 0.72f)); UiKit.Picture("Disc", _box, mid, Vector2.zero, new Vector2(76f, 76f), ProceduralUiIcons.Disc, new Color(0.07f, 0.05f, 0.14f, 0.94f)); _keys = UiKit.Box("Line", _box, mid, Vector2.zero, Vector2.zero).gameObject.AddComponent<KeyLine>(); _keys.KeysOnly = true;
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance; var cam = Camera.main; var cat = gm != null ? gm.Player : null; if (cat == null || cam == null) return; float dt = Time.unscaledDeltaTime; string want = gm.IsGameplayActive && !cat.IsCarried && !SpiritChaser.Hunting ? Wanted(cat) : "";
            if (want != "" && want != _key && _k <= 0f) { _key = want; _keys.Set("[" + want + "]", 40, UiKit.Ivory); }
            _k = Mathf.MoveTowards(_k, want != "" && want == _key ? 1f : 0f, dt * Fade); _group.alpha = UiKit.Ease(_k); if (_k <= 0f) return;
            Vector3 p = cat.transform.position; if (cat.IsClimbing || _key != "F") { var c = Near(p); if (c != null) _side = p.x > c.X(p.y) + 0.1f ? 1f : -1f; }
            Vector3 v = cam.WorldToViewportPoint(p + new Vector3(_side * 1.4f, 1.6f, 0f)); var area = ((RectTransform)transform).rect; _box.anchoredPosition = new Vector2((v.x - 0.5f) * area.width, (v.y - 0.5f) * area.height); _box.localScale = Vector3.one * (0.8f + 0.2f * UiKit.Ease(_k));
        }

        private string Wanted(SamuraiCatController cat)
        {
            float dt = Time.deltaTime; Vector3 p = cat.transform.position;
            if (!ArpeggioSession.HasFlag(Climbed))
            {
                if (cat.IsClimbing && GameInput.Climb > 0.5f && (_hold += dt) > 0.45f) ArpeggioSession.SetFlag(Climbed); else if (cat.IsClimbing || Near(p) != null) return "W|LS";
            }
            _fall = cat.InWind && !cat.IsGliding && !cat.IsClimbing ? _fall + dt : 0f; if (_fall > 0.25f) return "F"; // the wind waits for the hat
            if (cat.FallWillHurt && ArpeggioSession.Count(SamuraiCatController.SavedCount) < 5) return "F";
            // The first blows: the hat is a shield, and this is the moment for it.
            if (cat.IsGrounded && !cat.IsBlocking && ArpeggioSession.Count(SamuraiCatController.BlockCount) < 5) foreach (var e in BeastEnemyController.All) { float t = e.BlowIn(p); if (t < 0.45f && t > 0f) return "F"; }
            return "";
        }

        private static ClimbSurface Near(Vector3 p) { foreach (var c in ClimbSurface.All) if (p.y > c.Bottom - 2.2f && p.y < c.Top - 1.5f && Mathf.Abs(c.X(p.y) - p.x) < 1.9f) return c; return null; }
    }
}
