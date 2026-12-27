using System;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Do, the one note that stayed in the flute, as a small golden light. It comes out when the cat has not found the way for a while, or when it is called.
    /// It explains nothing: it flies ahead to the next place, waits there, and goes on once the cat has come.
    /// </summary>
    public class DoGuide : MonoBehaviour
    {
        public enum Kind { Go, Climb, Wind, Drum, Fall }

        [Serializable]
        public struct Step
        {
            public Kind kind; public Vector2 foot, top, at; public int drum;
            /// <summary>foot: where it begins, top: the highest point, at: where the cat stands afterwards.</summary>
            public Step(Kind k, float fx, float fy, float tx, float ty, float x, float y, int g = 0) { kind = k; foot = new Vector2(fx, fy); top = new Vector2(tx, ty); at = new Vector2(x, y); drum = g; }
        }

        private const float LostAfter = 20f, Ahead = 5.2f; private const string MetFlag = "met_do";
        [SerializeField] private Rect area; [SerializeField] private NoteId goal; [SerializeField] private Step[] steps = Array.Empty<Step>(); [SerializeField] private Transform body;
        private int _base, _best = -1; private float _quiet, _lost, _show, _look; private bool _called, _out; private Vector3 _pos, _vel; private TrailRenderer _tail; private Transform _core, _halo; private Light _lamp; private float _lampFull;

        /// <summary>The light is out of the flute right now.</summary>
        public bool Out => _out;
        public void Configure(Rect r, NoteId note, Transform b, params Step[] s) { area = r; goal = note; body = b; steps = s; }

        private void Start()
        {
            _lamp = body.GetComponentInChildren<Light>(true); if (_lamp != null) _lampFull = _lamp.intensity;
            var glow = ProceduralUiIcons.SoftGlow.texture; _halo = Spot("Halo", glow, 0.75f, new Color(1f, 0.50f, 0.10f, 0.55f), 0.02f); _core = Spot("Core", ProceduralUiIcons.Disc.texture, 0.35f, new Color(1f, 0.90f, 0.56f, 1f), 0f);
            var g = new GameObject("Tail"); g.transform.SetParent(transform, false); _tail = g.AddComponent<TrailRenderer>(); _tail.sharedMaterial = GameFeelManager.FxMaterial(null, 1f, 0.6f); _tail.time = 0.55f; _tail.minVertexDistance = 0.08f; _tail.startWidth = 0.13f; _tail.endWidth = 0f; _tail.numCapVertices = 3; _tail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _tail.emitting = false;
            _tail.startColor = new Color(1f, 0.70f, 0.24f, 0.75f); _tail.endColor = new Color(1f, 0.40f, 0.08f, 0f); body.gameObject.SetActive(false);
        }

        private Transform Spot(string n, Texture tex, float add, Color c, float z)
        {
            var g = new GameObject(n); g.transform.SetParent(body, false); g.transform.localPosition = new Vector3(0f, 0f, z); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = GameFeelManager.FxMaterial(tex, 1.15f, add); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = n, vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, colors = new[] { c, c, c, c }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; return g.transform;
        }

        private bool Taken => goal < NoteId.Do && ArpeggioSession.NotesInSack[(int)goal];

        private void Update()
        {
            var gm = GameManager.Instance; var cat = gm != null ? gm.Player : null; if (cat == null || steps.Length == 0) return; float dt = Time.deltaTime; if (!gm.IsGameplayActive) return; Vector3 at = cat.transform.position; bool inside = area.Contains(at) && !cat.IsCarried && !SpiritChaser.Hunting;
            if (GameInput.GuideDown && !inside && !Somewhere(at)) gm.ShowSubtleToast("*Do* hums in your flute, but does not know this place yet.", 2.4f);
            if (inside && GameInput.GuideDown) { _called = !_out; if (_out) { _lost = 0f; _quiet = 25f; Leave(); } else _quiet = 0f; }
            int next = inside ? Next(cat, at) : -1;
            if (next < 0) { _called = false; _lost = 0f; _best = -1; if (_out) Leave(); Draw(cat, dt); return; }

            _lost += dt; _quiet -= dt; if (!_out && (_called || _quiet <= 0f && _lost > LostAfter)) Come(cat);
            if (_out) Lead(cat, at, steps[next], dt);
            Draw(cat, dt);
        }

        private static bool Somewhere(Vector3 at) { foreach (var g in FindObjectsByType<DoGuide>()) if (g.area.Contains(at)) return true; return false; }

        /// <summary>The step the cat has to take now, or -1 when there is nothing left to show.</summary>
        private int Next(SamuraiCatController cat, Vector3 at)
        {
            int last = steps.Length - 1;
            if (Taken) { bool down = steps[last].kind == Kind.Fall && at.y > steps[last].at.y + 6f; if (down && _best != last) { _best = last; _lost = 0f; } return down ? last : -1; }
            if ((_look -= Time.deltaTime) <= 0f && cat.IsGrounded)
            {
                _look = 0.15f; float best = 1e9f; int found = _base;
                for (int i = 0; i <= last; i++) { if (steps[i].kind == Kind.Fall) continue; float d = Mathf.Abs(at.y - steps[i].at.y); if (d > 1.7f) continue; d = d * 2f + Mathf.Abs(at.x - steps[i].at.x); if (d < best) { best = d; found = i; } }
                if (best < 1e9f)
                {
                    _base = found; if (_base > _best) { if (_best >= 0) { _lost = 0f; if (_out && !_called) { Leave(); } } _best = _base; } // the cat found it: a light that came by itself goes home
                }
            }
            int n = _base + 1; return n <= last && steps[n].kind != Kind.Fall ? n : -1;
        }

        private void Come(SamuraiCatController cat)
        {
            _out = true; body.gameObject.SetActive(true); _pos = cat.GetSackWorldPosition() + new Vector3(0f, 0.6f, -1.2f); _vel = new Vector3(0f, 5f, 0f); _tail.transform.position = _pos; _tail.Clear(); _tail.emitting = true; ArpeggioMusicManager.Instance?.PlayNoteTone(NoteId.Do, 0.7f);
            if (!ArpeggioSession.HasFlag(MetFlag)) { ArpeggioSession.SetFlag(MetFlag); GameManager.Instance?.ShowSubtleToast("*Do* knows the way.   [G] calls it", 4f); }
        }
        private void Leave() { _out = false; _tail.emitting = false; }

        private static Vector3 P(Vector2 p, float up) => new Vector3(p.x, p.y + up, -1.35f);

        // Flies to the next place, never further ahead than can be seen, and waits there.
        private void Lead(SamuraiCatController cat, Vector3 at, Step s, float dt)
        {
            Vector3 want; bool tall = s.kind == Kind.Climb || s.kind == Kind.Wind, on = tall && at.y > s.foot.y + 0.8f && Mathf.Abs(at.x - s.foot.x) < 4f;
            if (on) want = at.y > s.top.y - 2.6f ? P(s.at, 1.5f) : new Vector3(s.top.x, Mathf.Min(s.top.y + 1f, at.y + 4.2f), -1.35f); // up there, just ahead of the cat
            else if (tall) want = P(s.foot, 2.6f + 0.7f * Mathf.Sin(Time.time * 1.1f));
            else if (s.kind == Kind.Fall) want = at.y > s.foot.y - 2f ? P(s.foot, 1.2f) : new Vector3(s.top.x, at.y - 3.5f, -1.35f);
            else want = P(s.at, 1.6f);
            Vector3 eye = new Vector3(at.x, at.y + 1.6f, -1.35f); want = eye + Vector3.ClampMagnitude(want - eye, Ahead); want += new Vector3(Mathf.Sin(Time.time * 1.7f) * 0.22f, Mathf.Sin(Time.time * 2.3f + 1f) * 0.18f, 0f);
            Vector3 d = want - _pos; _vel = Vector3.Lerp(_vel, Vector3.ClampMagnitude(d * 3.2f, 11f), 1f - Mathf.Exp(-5f * dt)); _pos += _vel * dt;
        }

        private void Draw(SamuraiCatController cat, float dt)
        {
            if (!_out && _show > 0f) _pos = Vector3.Lerp(_pos, cat.GetSackWorldPosition() + new Vector3(0f, 0.4f, -1.2f), dt * 6f);
            _show = Mathf.MoveTowards(_show, _out ? 1f : 0f, dt * 2.2f); if (_show <= 0f) { if (body.gameObject.activeSelf) body.gameObject.SetActive(false); return; }
            float t = Time.time, e = UiKit.Ease(_show), flick = 1f + 0.10f * Mathf.Sin(t * 5.1f) + 0.05f * Mathf.Sin(t * 13f); body.position = _tail.transform.position = _pos;
            _core.localScale = Vector3.one * (0.34f * e * (0.97f + 0.03f * flick)); _halo.localScale = Vector3.one * (2.7f * e * flick); if (_lamp != null) _lamp.intensity = _lampFull * e * flick;
        }
    }
}
