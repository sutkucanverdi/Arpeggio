using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Seen on the way to the master on the lake island. As soon as the cat is ashore, a ferret drops onto the moon gate behind him.
    /// The picture goes there: the ninja rises, draws, jumps down and runs. The old teacher hears him land, turns to him without haste, draws the blade that sleeps
    /// in the neck of his shamisen, meets the leap face to face, and lets it slide home. Only then does the ninja fall. Nobody says a word.
    /// </summary>
    public class MasterStrike : MonoBehaviour
    {
        public const string Flag = "master_strike";
        private const float Near = 7.6f;
        [SerializeField] private BeastEnemyController ninja;
        [SerializeField] private Vector3 perch; // the roof of the gate behind the master
        private static readonly Color Gold = new Color(1f, 0.84f, 0.44f), Red = new Color(1f, 0.36f, 0.30f);
        private Villager _master; private CharacterMotion _body, _foe; private bool _on; private RectTransform _top, _low, _cut; private Image _ink; private GameObject _screen; private float _bars;

        public void Configure(BeastEnemyController n, Vector3 gate) { ninja = n; perch = gate; }

        private void Start() { _master = GetComponent<Villager>(); _body = GetComponent<CharacterMotion>(); if (ninja != null) { _foe = ninja.GetComponent<CharacterMotion>(); ninja.gameObject.SetActive(false); } else enabled = false; }

        private void Update()
        {
            if (_on) return; if (ArpeggioSession.HasFlag(Flag)) { enabled = false; return; }
            var gm = GameManager.Instance; var cat = gm != null ? gm.Player : null; if (cat == null || !gm.IsGameplayActive) return;
            Vector3 d = cat.transform.position - transform.position;
            if (Mathf.Abs(d.x) > Near || Mathf.Abs(d.y) > 2f || !cat.IsGrounded || cat.IsDashing || cat.Listening) return;
            _on = true; StartCoroutine(Play(gm, cat));
        }

        private void OnDisable() { if (_screen != null) Destroy(_screen); ArpeggioMusicManager.Instance?.Hold(false); ArpeggioMusicManager.Instance?.StrikeBed(false); }

        private IEnumerator Play(GameManager gm, SamuraiCatController cat)
        {
            ArpeggioSession.SetFlag(Flag); gm.SetDialogueOpen(true); gm.SetPrompt(string.Empty); cat.ShowSteady(); Screen_(); _master.Busy = true;
            var feel = GameFeelManager.Instance; var music = ArpeggioMusicManager.Instance; var cam = OriFollowCamera.Instance; var foe = _foe;
            Vector3 home = transform.position, p = cat.transform.position; float to = p.x < home.x ? -1f : 1f, room = Mathf.Abs(p.x - home.x); Vector3 stop = home - Vector3.right * to * 0.55f;
            Vector3 meet = home + new Vector3(-to * 1.75f, 1.0f, -0.5f), land = home + new Vector3(-to * 2.35f, 0f, -0.5f), floor = home + new Vector3(-to * 6.6f, 0f, -0.6f), jump = home + new Vector3(-to * 4.3f, 0f, -0.6f);
            land.y = Ground(land); floor.y = Ground(floor); jump.y = Ground(jump); Vector3 high = to < 0f ? perch : floor; var watch = cat.GetComponent<CharacterMotion>();

            // 1. The song stops. He stands with his back to the gate and has heard something.
            music?.Hold(true); music?.StrikeBed(true); music?.SetWind(0.45f); Face(transform, to); cam?.Focus(home + new Vector3(to * 1.2f, 0.5f, 0f), 10.8f); yield return Wait(1.0f);

            // 2. The picture goes to the gate, and there he comes: out of the sky, over the roof ridge, down on one knee.
            cam?.Focus(new Vector3(high.x + to * 0.5f, high.y - 1.75f, 0f), 7.0f); yield return Wait(0.75f);
            Vector3 sky = high + new Vector3(-to * 7.5f, 2.2f, 0f); ninja.transform.position = sky; ninja.gameObject.SetActive(true); Face(ninja.transform, to); foe.lifted = true; foe.Flip(); music?.PlayStrike("drop", 0.9f);
            for (float t = 0f; t < 0.62f; t += Time.deltaTime) { ninja.transform.position = Arc(sky, high, t / 0.62f, 1.5f); feel?.Streak(ninja.transform.position + Vector3.up * 0.9f, to, new Color(0.30f, 0.24f, 0.42f)); Bars(1f); yield return null; }
            ninja.transform.position = high; foe.lifted = false; foe.kneel = 1f; feel?.Dust(high, 0f, 9, 0.6f, 2.6f); feel?.Petals(high + Vector3.up * 0.4f, 12, 3f); music?.PlayStrike("tiles"); cam?.Shake(0.06f, 0.12f); yield return Wait(0.7f);

            // 3. He looks at the cat, gets up and draws.
            cam?.Focus(new Vector3(high.x + to * 0.25f, high.y - 1.85f, 0f), 4.2f); if (watch != null) watch.LookAt = ninja.transform; foe.LookAt = cat.transform; feel?.Glint(high + new Vector3(to * 0.25f, 1.15f, -0.5f), Red, 1.2f);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { foe.kneel = 1f - UiKit.Ease(t / 0.7f); Bars(1f); yield return null; }
            foe.kneel = 0f; music?.PlayStrike("draw", 0.85f); feel?.Glint(high + new Vector3(-to * 0.4f, 1.9f, -0.5f), Color.white, 1.3f); for (float t = 0f; t < 0.75f; t += Time.deltaTime) { foe.Windup = UiKit.Ease(t / 0.4f) * 0.8f; Bars(1f); yield return null; }

            // 4. Wide again: the cat, the master, and the ninja behind him. He hears the feet on the stone and turns.
            foe.Windup = 0f; foe.lifted = true; cam?.Focus(home + new Vector3(-to * Mathf.Clamp(3.2f - room * 0.5f, -1f, 1.4f), 0.75f, 0f), 12.4f); music?.PlayStrike("leap", 0.45f); feel?.Dust(high, -to, 5, 0.5f, 2.4f);
            for (float t = 0f; t < 0.66f; t += Time.deltaTime) { ninja.transform.position = Arc(high, floor, t / 0.66f, 0.55f); Bars(1f); yield return null; }
            ninja.transform.position = floor; foe.lifted = false; foe.kneel = 0.9f; feel?.Dust(floor, 0f, 10, 0.7f, 3f); music?.PlayStrike("floor"); cam?.Shake(0.08f, 0.12f);
            for (float t = 0f; t < 1.15f; t += Time.deltaTime) { if (t > 0.4f) Turn(-to, 6f); Bars(1f); yield return null; }

            // 5. He runs.
            foe.kneel = 0f; music?.PlayStrike("run", 0.9f); float step = 0f; while (Mathf.Abs(ninja.transform.position.x - jump.x) > 0.05f)
            {
                Vector3 at = Vector3.MoveTowards(ninja.transform.position, jump, Time.deltaTime * 5.2f); at.y = Mathf.Lerp(floor.y, jump.y, Mathf.InverseLerp(floor.x, jump.x, at.x)); ninja.transform.position = at;
                if ((step -= Time.deltaTime) < 0f) { step = 0.13f; feel?.Dust(at, -to, 2, 0.4f, 1.6f); } Turn(-to, 12f); Bars(1f); yield return null;
            }

            // 6. The leap. Time holds its breath while the old man draws.
            cam?.Focus(home + new Vector3(-to * 1.2f, -0.2f, 0f), 7.6f); Vector3 from = ninja.transform.position; foe.lifted = true; music?.PlayStrike("leap", 0.6f); feel?.Dust(from, -to, 7, 0.6f, 3f); const float leap = 0.62f; bool drawn = false;
            for (float t = 0f; t < leap; t += Time.deltaTime)
            {
                float u = t / leap; ninja.transform.position = Arc(from, meet, u, 0.9f); foe.Windup = Mathf.Clamp01(u * 1.6f); if ((step -= Time.deltaTime) < 0f && !drawn) { step = 0.03f; feel?.Streak(ninja.transform.position + Vector3.up * 0.9f, to, new Color(1f, 0.50f, 0.34f)); }
                if (u > 0.45f) { if (!drawn) { drawn = true; Blade(true); music?.PlayStrike("hold", 0.68f); feel?.Glint(home + new Vector3(-to * 0.25f, 2.35f, -0.6f), Gold, 1.9f); feel?.SlowMotion(0.30f, 1.0f); } _body.Windup = Mathf.Clamp01((u - 0.45f) * 4f); }
                Turn(-to, 14f); Bars(1f); yield return null;
            }

            // One stroke: the picture goes dark, only the cut can be seen.
            _body.Strike(0, 0.34f); music?.StrikeBed(false); music?.SetWind(0f); music?.PlayStrike("cut", 1.4f); float tilt = -to * 16f; _cut.localRotation = Quaternion.Euler(0f, 0f, tilt);
            for (float t = 0f; t < 0.15f; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / 0.15f); _ink.color = new Color(0.02f, 0.01f, 0.06f, 0.94f); _cut.gameObject.SetActive(true); _cut.sizeDelta = new Vector2(Mathf.Lerp(300f, 3400f, 1f - (1f - u) * (1f - u)), Mathf.Lerp(26f, 9f, u)); yield return null;
            }
            _ink.color = Color.clear; _cut.gameObject.SetActive(false); transform.position = stop; Face(transform, -to); cam?.Focus(home + new Vector3(-to * 1.2f, -0.3f, 0f), 7.8f); Vector3 chest = meet + Vector3.up * 0.7f;
            for (int i = 0; i < 5; i++) feel?.Streak(Vector3.Lerp(home, stop, i / 4f) + Vector3.up * (0.8f + 0.1f * i), -to, Gold);
            SlashArc.Show(stop + new Vector3(-to * 0.5f, 1.35f, -0.4f), -to, 2.7f, Gold, 0.55f, false, 12f, 0.62f, 0.42f, 196f); var line = Line(chest, tilt); feel?.SpawnSparkBurst(chest, Gold, 26, 7f, 0.15f); feel?.Petals(chest, 16, 5f, -to); feel?.Dust(stop, to, 10, 0.7f, 3.6f); cam?.Shake(0.20f, 0.22f); feel?.SlowMotion(0.22f, 1.1f); foe.Hurt(); foe.Windup = 0f;

            // The ninja comes down on his feet and does not yet know.
            for (float t = 0f; t < 0.42f; t += Time.deltaTime) { float u = t / 0.42f; ninja.transform.position = Vector3.Lerp(meet, land, u * u); Fade(line, 1f - u); Bars(1f); yield return null; }
            Destroy(line.gameObject); ninja.transform.position = land; foe.lifted = false; foe.kneel = 1f; feel?.Dust(land, 0f, 7, 0.6f, 2.2f); music?.PlayLand(0.4f); music?.SetWind(0.30f); _body.guardArm = 20f;
            for (float t = 0f; t < 1.25f; t += Time.deltaTime) { if (Random.value < Time.deltaTime * 9f) feel?.Drift(stop + new Vector3(Random.Range(-4f, 4f), Random.Range(2f, 4f), 0f), new Vector3(-to * 1.2f, -0.7f, 0f), new Color(1f, 0.74f, 0.84f)); yield return null; }

            // The blade slides home, one string sounds, and it is over.
            music?.PlayStrike("sheathe"); for (float t = 0f; t < 0.62f; t += Time.deltaTime) { _body.Windup = UiKit.Ease(t / 0.55f); yield return null; }
            Blade(false); _body.guardArm = 0f; music?.PlayStrike("end", 0.72f); music?.SetWind(0f); music?.Hold(false); if (watch != null) watch.LookAt = null; feel?.Glint(stop + new Vector3(-to * 0.25f, 2.35f, -0.6f), Gold, 1.2f); feel?.SpawnSoundRing(land + Vector3.up, Gold, 5.2f, 0.8f); feel?.Notes(land + Vector3.up * 1.8f, Gold, 3); ninja.CutDown(-to); cam?.Shake(0.08f, 0.12f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { _body.Windup = 1f - UiKit.Ease(t / 0.35f); yield return null; } _body.Windup = 0f;
            for (float t = 0f; t < 0.55f; t += Time.deltaTime) yield return null;

            // Back to his place, as if nothing had been.
            Face(transform, to); while (Mathf.Abs(transform.position.x - home.x) > 0.05f) { transform.position = Vector3.MoveTowards(transform.position, home, Time.deltaTime * 3.4f); Bars(0f); yield return null; }
            transform.position = home; for (float t = 0f; t < 0.3f; t += Time.deltaTime) { transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, to * 90f, 0f), Time.deltaTime * 12f); Bars(0f); yield return null; }
            Destroy(_screen); _screen = null; _master.Busy = false; cam?.Release(); gm.SetDialogueOpen(false); enabled = false;
        }

        private IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) { Bars(1f); yield return null; } }
        private void Blade(bool on) { if (_body.weapon != null) _body.weapon.gameObject.SetActive(on); }
        private void Turn(float side, float speed) => transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, side * 90f, 0f), Time.deltaTime * speed);
        private static void Face(Transform t, float side) => t.rotation = Quaternion.Euler(0f, side * 90f, 0f);
        private static Vector3 Arc(Vector3 a, Vector3 b, float u, float high) => Vector3.Lerp(a, b, u) + Vector3.up * (4f * high * u * (1f - u));

        private static float Ground(Vector3 at)
        {
            float best = float.NegativeInfinity; foreach (var hit in Physics.RaycastAll(new Vector3(at.x, at.y + 1.5f, 0f), Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!(hit.collider is CharacterController) && hit.normal.y > 0.6f && hit.collider.GetComponentInParent<BeastEnemyController>() == null) best = Mathf.Max(best, hit.point.y);
            return float.IsNegativeInfinity(best) ? at.y : best;
        }

        private static LineRenderer Line(Vector3 at, float tilt)
        {
            var l = new GameObject("Cut").AddComponent<LineRenderer>(); l.sharedMaterial = GameFeelManager.FxMaterial(ProceduralUiIcons.Streak.texture, 2.2f, 0.8f); l.textureMode = LineTextureMode.Stretch; l.positionCount = 2; Vector3 d = Quaternion.Euler(0f, 0f, tilt) * Vector3.right * 7f; at.z = -0.9f;
            l.SetPosition(0, at - d); l.SetPosition(1, at + d); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Fade(l, 1f); return l;
        }
        private static void Fade(LineRenderer l, float k) { l.widthMultiplier = 0.34f * k * k; l.startColor = l.endColor = new Color(1f, 0.95f, 0.78f, k); }

        private void Screen_()
        {
            _screen = new GameObject("MasterStrikeScreen"); var cv = _screen.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = -15; var s = _screen.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f);
            _ink = UiKit.Fill("Ink", _screen.transform).gameObject.AddComponent<Image>(); _ink.color = Color.clear; _ink.raycastTarget = false;
            _cut = UiKit.Picture("Cut", _screen.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(300f, 20f), ProceduralUiIcons.SoftGlow, Color.white).rectTransform; _cut.gameObject.SetActive(false);
            _top = UiKit.Picture("Top", _screen.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(4000f, 0f), null, Color.black).rectTransform; _low = UiKit.Picture("Low", _screen.transform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4000f, 0f), null, Color.black).rectTransform;
        }
        private void Bars(float want) { _bars = Mathf.MoveTowards(_bars, want, Time.unscaledDeltaTime * 2.6f); _top.sizeDelta = _low.sizeDelta = new Vector2(4000f, 220f * UiKit.Ease(_bars)); }
    }
}
