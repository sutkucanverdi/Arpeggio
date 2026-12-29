using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The sunken hall: five sounding boards hang folded under the ceiling. The lever lets them down one after the other,
    /// each on its own note, and they become a bridge that plays under the paws.
    /// </summary>
    public class MokkinBridge : MonoBehaviour, IInteractable, IStrikeable
    {
        public const string Flag = "cave_mokkin";
        private const float Lifted = 4.3f, Swing = 0.85f, Apart = 0.34f, Rest = -6f, Spent = 60f;

        [SerializeField] private Transform lever;
        [SerializeField] private Transform[] boards;
        [SerializeField] private Collider deck;
        [SerializeField] private Light[] lights;
        [SerializeField] private float half = 1.4f, ropeTop = 9f;

        private Vector3[] _home; private LineRenderer[] _ropes; private float[] _dip; private bool _down, _busy; private int _on = -1; private SamuraiCatController _asked; private float _askedAt;

        public bool Down => _down;
        public void Configure(Transform l, Transform[] b, Collider d, Light[] g, float halfWidth, float top) { lever = l; boards = b; deck = d; lights = g; half = halfWidth; ropeTop = top; }

        private void Start()
        {
            _down = ArpeggioSession.HasFlag(Flag); deck.enabled = _down; _home = new Vector3[boards.Length]; _dip = new float[boards.Length]; _ropes = new LineRenderer[boards.Length * 2]; var straw = GameFeelManager.FxMaterial(null, 1f, 0f);
            for (int i = 0; i < boards.Length; i++)
            {
                _home[i] = boards[i].position;
                for (int k = 0; k < 2; k++) { var g = new GameObject("Rope"); g.transform.SetParent(transform, false); var l = _ropes[i * 2 + k] = g.AddComponent<LineRenderer>(); l.sharedMaterial = straw; l.useWorldSpace = true; l.positionCount = 2; l.startWidth = l.endWidth = 0.075f; l.startColor = new Color(0.34f, 0.27f, 0.24f); l.endColor = new Color(0.10f, 0.09f, 0.16f); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                Hang(i, _down ? 1f : 0f);
            }
            Turn(_down ? Spent : Rest);
        }

        /// <summary>k 0: folded under the ceiling like the pipes of a wind chime. k 1: a board of the bridge.</summary>
        private void Hang(int i, float k)
        {
            float fold = (1f - k) * 90f; boards[i].SetPositionAndRotation(_home[i] + Vector3.up * ((1f - k) * Lifted - _dip[i] * 0.07f), Quaternion.Euler(0f, 0f, fold)); lights[i].intensity = Mathf.Lerp(0.5f, 1.8f, k) + _dip[i] * 7f;
            for (int s = 0; s < 2; s++) { float x = (s == 0 ? -1f : 1f) * (half - 0.22f); Vector3 hook = boards[i].TransformPoint(new Vector3(x, 0.02f, -0.72f)), top = new Vector3(_home[i].x + x * Mathf.Lerp(0.25f, 1f, k), _home[i].y + ropeTop, 0.4f); _ropes[i * 2 + s].SetPosition(0, hook); _ropes[i * 2 + s].SetPosition(1, top); }
        }

        private void Update()
        {
            if (_asked != null) { var c0 = _asked; if (_busy || Time.time - _askedAt > 0.7f) _asked = null; else if (c0.IsGrounded) { _asked = null; Pull(c0); } } // struck in the air: first come down
            if (!_down) return; var gm = GameManager.Instance; var cat = gm != null ? gm.Player : null; if (cat == null) return; int on = -1; Vector3 c = cat.transform.position;
            if (cat.IsGrounded) for (int i = 0; i < boards.Length; i++) if (Mathf.Abs(c.x - _home[i].x) <= half + 0.1f && Mathf.Abs(c.y - _home[i].y) < 0.7f) on = i;
            if (on >= 0 && on != _on) { _dip[on] = 1f; ArpeggioMusicManager.Instance?.PlayBoard(on); GameFeelManager.Instance?.SpawnSoundRing(_home[on] + new Vector3(0f, 0.1f, -1f), VoiceBell.Tints[on], 1.7f, 0.35f); }
            _on = on; for (int i = 0; i < boards.Length; i++) if (_dip[i] > 0f) { _dip[i] = Mathf.MoveTowards(_dip[i], 0f, Time.deltaTime * 2.6f); Hang(i, 1f); }
        }

        private void OnTriggerEnter(Collider other) { if (!_down && !_busy && other.TryGetComponent<SamuraiCatController>(out var cat)) cat.SetNearbyInteractable(this, "[E] Pull the lever"); }
        private void OnTriggerExit(Collider other) { if (other.TryGetComponent<SamuraiCatController>(out var cat)) cat.ClearNearbyInteractable(this); }
        public void Interact(SamuraiCatController player) => Pull(player);
        public void OnStruck(SamuraiCatController cat) => Pull(cat);

        private void Pull(SamuraiCatController cat)
        {
            if (_down || _busy || cat.Working || !Beside(cat)) return; if (!cat.IsGrounded) { _asked = cat; _askedAt = Time.time; return; }
            _busy = true; ArpeggioSession.SetFlag(Flag); cat.ClearNearbyInteractable(this); StartCoroutine(Work(cat));
        }

        private bool Beside(SamuraiCatController cat) { if (cat == null) return false; Vector3 d = cat.transform.position - transform.position; return Mathf.Abs(d.x) < 4f && Mathf.Abs(d.y) < 2.2f; }
        private void Turn(float degrees) => lever.localRotation = Quaternion.Euler(0f, 0f, degrees);

        /// <summary>The lever is taller than the cat: it leaps up, takes hold with both paws, hangs there until the wood gives way, and rides it down.</summary>
        private IEnumerator Work(SamuraiCatController cat)
        {
            var music = ArpeggioMusicManager.Instance; var fx = GameFeelManager.Instance; var eye = OriFollowCamera.Instance; var body = cat.GetComponent<CharacterMotion>(); float stand = transform.position.x - 1.65f;
            void Hang(float there, float grip, float back, float kick) { Vector3 r = lever.TransformPoint(-0.012f, 1.47f, -0.215f), l = lever.TransformPoint(-0.012f, 1.47f, 0.215f); body.HangOn((r + l) * 0.5f + new Vector3(-0.36f, -0.26f, 0f), r, l, there, grip, back, kick); }
            cat.Working = true; eye?.Focus(new Vector3(transform.position.x - 0.7f, transform.position.y - 0.4f, 0f), 6.4f);
            for (float t = 0f; t < 1.2f && Beside(cat) && !cat.StrollTo(stand); t += Time.deltaTime) yield return null;

            if (Beside(cat)) { music?.PlayHarmonicJump(false); fx?.Dust(cat.transform.position, 0f, 5, 0.42f, 1.9f); }
            for (float t = 0f; t < 1f && Beside(cat); t += Time.deltaTime / 0.28f) { cat.StrollTo(stand); Hang(UiKit.Ease(t), UiKit.Ease((t - 0.35f) / 0.6f), 4f, 0.25f); yield return null; }
            if (Beside(cat)) { music?.PlayGrab(); GameInput.Rumble(0.15f, 0.2f, 0.1f); } body.eyesClosed = true; float held = Rest;
            for (float t = 0f; t < 1f && Beside(cat); t += Time.deltaTime / 0.60f) { cat.StrollTo(stand); held = Rest + 9f * UiKit.Ease(t); Turn(held + Mathf.Sin(t * 29f) * 1.2f); Hang(1f, 1f, 4f + 7f * t, 1f); yield return null; }

            music?.PlayLever(); // its last beat falls after 0.42 seconds
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.42f) { Turn(Mathf.Lerp(held, Spent, Mathf.Pow(t, 2.1f))); if (Beside(cat)) { cat.StrollTo(stand); Hang(1f, 1f, Mathf.Lerp(11f, 30f, t), 0.3f); } yield return null; }
            body.eyesClosed = false; Turn(Spent); GameInput.Rumble(0.4f, 0.2f, 0.2f); fx?.Dust(lever.position, 0f, 6, 0.6f, 2.2f); eye?.Release(); eye?.Shake(0.09f, 0.4f); if (Beside(cat)) eye?.Vista(_home[boards.Length / 2] + new Vector3(-0.6f, 1.2f, 0f), 18f, 3.4f); StartCoroutine(LetDown());
            for (float t = 0f; t < 0.30f; t += Time.deltaTime) { Turn(Spent - 7f * Mathf.Exp(-9f * t) * Mathf.Abs(Mathf.Sin(t * 17f))); if (Beside(cat)) { cat.StrollTo(stand); Hang(1f, 1f, 30f * Mathf.Exp(-4f * t) * Mathf.Cos(t * 12f), 0f); } yield return null; }
            Turn(Spent);
            for (float t = 0f; t < 1f && Beside(cat); t += Time.deltaTime / 0.26f) { cat.StrollTo(stand); Hang(1f - UiKit.Ease(t), 1f - UiKit.Ease(t / 0.4f), 0f, 0f); yield return null; }
            if (Beside(cat)) { body.Touchdown(); music?.PlayLand(0.3f); fx?.Dust(cat.transform.position, 0f, 5, 0.45f, 1.8f); } cat.Working = false;
        }

        private IEnumerator LetDown()
        {
            var music = ArpeggioMusicManager.Instance; var fx = GameFeelManager.Instance; int struck = 0; float end = Swing + Apart * (boards.Length - 1);
            for (float t = 0f; t < end + 0.35f; t += Time.deltaTime)
            {
                for (int i = 0; i < boards.Length; i++) { float u = Mathf.Clamp01((t - i * Apart) / Swing), over = t - i * Apart - Swing; Hang(i, over < 0f ? u * u : 1f - 0.05f * Mathf.Exp(-over * 7f) * Mathf.Abs(Mathf.Sin(over * 16f))); }
                while (struck < boards.Length && t >= struck * Apart + Swing) { _dip[struck] = 1f; music?.PlayBoard(struck); fx?.SpawnSoundRing(_home[struck] + Vector3.back, VoiceBell.Tints[struck], 3f, 0.5f); fx?.Dust(_home[struck], 0f, 4, 0.5f, 1.8f); struck++; }
                yield return null;
            }
            _down = true; _busy = false; deck.enabled = true; Physics.SyncTransforms(); GameManager.Instance?.ShowSubtleToast("Five boards, five voices. Walk, and it *plays*.", 3.2f);
        }
    }
}
