using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Echo Caves: a great drum has rolled off its stand. Leaned on, it finds its way down the slope and home by itself,
    /// and there every beat on it lifts one stone out of the water. The stones stay.
    /// </summary>
    public class RollingDrum : MonoBehaviour, IStrikeable
    {
        public const string HomeFlag = "cave_drum_home", Flag = "cave_drum";
        private const float Cell = 0.15f, Pull = 13f, Fastest = 9f, PushPace = 2.8f, Reach = 0.62f;
        private static readonly Color Warm = new Color(1f, 0.82f, 0.46f), Water = new Color(0.60f, 0.88f, 1f);

        [SerializeField] private Transform wheel;
        [SerializeField] private Collider body, ground;
        [SerializeField] private float radius = 1.15f, slopeStart;
        [SerializeField] private Vector3 stand;       // the middle of the drum when it is home
        [SerializeField] private Transform[] stones;
        [SerializeField] private float waterY;
        [SerializeField] private Light glow;

        private float[] _path; private float _x0; private Vector3 _p; private float _v, _vy, _bumped, _beat, _rumble, _spin; private int _up; private bool _home, _settling, _moved; private Vector3[] _stoneHome;

        public bool Home => _home && !_settling;
        public int Raised => _up;
        public float StandX => stand.x;

        public void Configure(Transform w, Collider b, Collider g, float r, float slope, Vector3 at, Transform[] s, float water, Light l) { wheel = w; body = b; ground = g; radius = r; slopeStart = slope; stand = at; stones = s; waterY = water; glow = l; }

        private void Start()
        {
            _p = transform.position; _stoneHome = new Vector3[stones.Length]; for (int i = 0; i < stones.Length; i++) { _stoneHome[i] = stones[i].position; stones[i].gameObject.SetActive(false); }
            _home = ArpeggioSession.HasFlag(HomeFlag); if (ArpeggioSession.HasFlag(Flag)) { _home = true; _up = stones.Length; foreach (var s in stones) s.gameObject.SetActive(true); }
            if (_home) { transform.position = _p = stand; body.enabled = false; return; }
            _x0 = stand.x - 1f; _path = new float[Mathf.CeilToInt((_p.x + 5f - _x0) / Cell)]; var h = new float[_path.Length];
            float last = _p.y - radius; for (int i = h.Length - 1; i >= 0; i--) h[i] = last = ground.Raycast(new Ray(new Vector3(_x0 + i * Cell, last + 1.2f, 0f), Vector3.down), out var hit, 6f) ? hit.point.y : last; // from the top down, close to the floor: the ceiling hangs low here
            // Where the middle of a wheel is when it touches the ground: it rolls over edges instead of falling through them.
            int wide = Mathf.FloorToInt(radius / Cell); for (int i = 0; i < h.Length; i++) { float top = -999f; for (int k = -wide; k <= wide; k++) { int j = Mathf.Clamp(i + k, 0, h.Length - 1); float o = k * Cell; top = Mathf.Max(top, h[j] + Mathf.Sqrt(Mathf.Max(0f, radius * radius - o * o))); } _path[i] = top; }
            _p.y = Way(_p.x); transform.position = _p;
        }

        private void OnDisable() => GameManager.Instance?.SetHint(this, string.Empty);

        private float Way(float x) { float f = Mathf.Clamp((x - _x0) / Cell, 0f, _path.Length - 1.001f); int i = (int)f; return Mathf.Lerp(_path[i], _path[i + 1], f - i); }

        private void Update()
        {
            var gm = GameManager.Instance; var cat = gm != null ? gm.Player : null; if (cat == null || !gm.IsGameplayActive) return;
            float dt = Time.deltaTime; _beat = Mathf.MoveTowards(_beat, 0f, dt * 3.2f); wheel.localScale = new Vector3(1f + 0.05f * _beat, 1f + 0.05f * _beat, 1f - 0.16f * _beat * Mathf.Abs(Mathf.Cos(Time.time * 34f)));
            glow.intensity = Mathf.Lerp(glow.intensity, (_home ? _up < stones.Length ? 4.6f + 1.4f * Mathf.Sin(Time.time * 3f) : 2.4f : 3f) + _beat * 7f, 1f - Mathf.Exp(-12f * dt)); Hint(gm, cat); if (_home) return;

            Vector3 c = cat.transform.position; float dx = c.x - _p.x, dy = c.y - (_p.y - radius); bool level = dy > -1.4f && dy < 1.5f, beside = level && dx > 0f && dx < radius + Reach && cat.IsGrounded;
            if (beside && GameInput.Move < -0.3f && !cat.IsBlocking) { cat.LeanOn(); if (_v > -PushPace) _v = Mathf.MoveTowards(_v, -PushPace, 9f * dt); }
            if (level && cat.IsDashing && cat.FacingSign < 0f && dx > 0f && dx < radius + 1.2f && _v > -5f) { _v = -5f; Thump(0.7f); }

            float lean = (Way(_p.x + 0.4f) - Way(_p.x - 0.4f)) / 0.8f; bool downhill = _p.x < slopeStart;
            if (downhill || Mathf.Abs(_v) > 0.01f) _v -= Pull * Mathf.Clamp(lean, -0.2f, 1f) * dt; _v = Mathf.MoveTowards(_v, 0f, (downhill ? 0.5f : 1.8f) * dt);
            if (downhill) _v = Mathf.Min(_v, -1.8f); _v = Mathf.Clamp(_v, -Fastest, 0f); // on the slope nothing holds it any more
            if (_v < 0f && !_moved) { _moved = true; GameFeelManager.Instance?.Dust(_p + Vector3.down * radius, 1f, 6, 0.6f, 2.4f); ArpeggioMusicManager.Instance?.PlayRumble(0.8f); _rumble = 0.55f; }
            float step = _v * dt; _p.x += step; _spin -= step / radius * Mathf.Rad2Deg; float floor = Way(_p.x);
            if (_p.y - floor > 0.10f || _vy < -0.1f) { _vy -= 30f * dt; _p.y += _vy * dt; if (_p.y <= floor) { if (_vy < -3f) Thump(Mathf.InverseLerp(0f, -12f, _vy)); _p.y = floor; _vy = 0f; } } else { _p.y = floor; _vy = 0f; }
            _p.z = Mathf.SmoothStep(0f, stand.z, Mathf.InverseLerp(stand.x + 3.2f, stand.x + 0.6f, _p.x)); wheel.localRotation = Quaternion.Euler(0f, 0f, _spin); transform.position = _p;

            float speed = -_v; if (speed > 0.6f && (_rumble -= dt * Mathf.Clamp(speed / 5f, 0.4f, 1.5f)) <= 0f) { _rumble = 0.55f; ArpeggioMusicManager.Instance?.PlayRumble(Mathf.InverseLerp(0f, 8f, speed)); GameFeelManager.Instance?.Dust(_p + Vector3.down * radius, 1f, 3, 0.55f, 1.6f + speed * 0.2f); if (speed > 4f) OriFollowCamera.Instance?.Shake(0.05f, 0.25f); }
            bool open = speed > 3.2f || _p.z > 0.5f; if (body.enabled == open) { if (open) body.enabled = false; else if (Mathf.Abs(dx) > radius + 0.5f || !level) body.enabled = true; }
            // Whoever stands in its way is thrown up, as from any good drum.
            if ((_bumped -= dt) <= 0f && speed > 2.6f && _p.z < 0.9f && level && dx < 0.4f && dx > -radius - 0.5f) { _bumped = 0.8f; cat.Bounce(13f); Thump(1f); }
            if (_p.x <= stand.x) StartCoroutine(Settle());
        }

        private void Hint(GameManager gm, SamuraiCatController cat)
        {
            Vector3 c = cat.transform.position; string say = string.Empty; bool atDrum = Mathf.Abs(c.x - _p.x) < 5.5f && Mathf.Abs(c.y - _p.y) < 4f, atStand = c.x > stand.x - 4f && c.x < stand.x + 4.5f && Mathf.Abs(c.y - stand.y) < 4f;
            if (!_home) { if (_v > -1f && atDrum) say = "This old drum fell off its stand. Lean on it and *push* it down the slope."; else if (_v > -1f && atStand) say = "The stand is empty. Its *drum* lies further up the slope."; }
            else if (!_settling && _up < stones.Length && atStand) say = "Strike the *drum* with [J]. Every beat lifts a stone out of the water.";
            gm.SetHint(this, say); if (Home && _up < stones.Length && atStand && cat.IsGrounded && c.x > stand.x - 3f) OriFollowCamera.Instance?.Vista(Middle, 17.5f, 0.25f);
        }

        private Vector3 Middle => new Vector3((_stoneHome[_stoneHome.Length - 1].x + stand.x) * 0.5f + 0.6f, stand.y - 0.6f, 0f);

        private void Thump(float how)
        {
            _beat = Mathf.Max(_beat, how); ArpeggioMusicManager.Instance?.PlayTaiko(0, Mathf.Lerp(0.45f, 1f, how)); var fx = GameFeelManager.Instance; fx?.Dust(_p + Vector3.down * radius, 0f, 6 + (int)(how * 8f), 0.8f, 3f); fx?.SpawnSoundRing(_p, Warm, 2.2f + how * 2.4f, 0.4f); OriFollowCamera.Instance?.Shake(0.08f + how * 0.10f, 0.25f); GameInput.Rumble(0.3f + how * 0.3f, 0.2f, 0.12f);
        }

        private IEnumerator Settle()
        {
            _home = _settling = true; body.enabled = false; ArpeggioSession.SetFlag(HomeFlag); Thump(1f); Vector3 from = _p; float spin = _spin, to = Mathf.Round(_spin / 120f) * 120f; // the three commas stand upright again
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f) { float k = UiKit.Ease(t); _p = Vector3.Lerp(from, stand, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.25f); transform.position = _p; wheel.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(spin, to, k) + Mathf.Sin(k * 9f) * (1f - k) * 14f); yield return null; }
            transform.position = _p = stand; wheel.localRotation = Quaternion.identity; _settling = false; ArpeggioMusicManager.Instance?.PlayShrineChime(); GameFeelManager.Instance?.Glint(_p + Vector3.back, Warm, 1.6f);
        }

        public void OnStruck(SamuraiCatController cat)
        {
            if (_settling) return;
            if (!_home)
            {
                Thump(0.45f); if (cat.transform.position.x > _p.x) _v = Mathf.Min(_v, -2.6f); else GameManager.Instance?.ShowSubtleToast("It only rolls downhill. Push it from the other side.", 2.4f); return;
            }
            _beat = 1f; var fx = GameFeelManager.Instance; Vector3 at = _p + Vector3.back * 0.8f; int n = Mathf.Min(_up, stones.Length - 1); ArpeggioMusicManager.Instance?.PlayTaiko(_up < stones.Length ? n : 2, 1f);
            fx?.SpawnSoundRing(at, Warm, 4.5f, 0.5f); fx?.SpawnSoundRing(at, Water, 8f, 0.8f); fx?.SpawnSparkBurst(at, Warm, 12, 5f, 0.12f); GameInput.Rumble(0.5f, 0.3f, 0.14f); if (_up >= stones.Length) return;
            StartCoroutine(Lift(_up++)); if (_up < stones.Length) return;
            OriFollowCamera.Instance?.Vista(Middle, 17.5f, 1.5f); ArpeggioSession.SetFlag(Flag); GameManager.Instance?.ShowSubtleToast("The stones have heard the drum. They will stay.", 3.5f); EchoOrb.Burst(at, 10);
        }

        private IEnumerator Lift(int i)
        {
            var s = stones[i]; Vector3 top = _stoneHome[i], low = new Vector3(top.x, waterY - 1.2f, top.z), surface = new Vector3(top.x, waterY + 0.1f, -0.4f); var fx = GameFeelManager.Instance; s.position = low; s.gameObject.SetActive(true); yield return new WaitForSeconds(0.10f);
            fx?.SpawnSparkBurst(surface, Water, 26, 7.5f, 0.15f); fx?.SpawnSoundRing(surface, Water, 5f, 0.6f); OriFollowCamera.Instance?.Shake(0.12f, 0.7f); ArpeggioMusicManager.Instance?.PlayRumble(1f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.75f) { float k = 1f - Mathf.Pow(1f - t, 3f); s.position = Vector3.LerpUnclamped(low, top, k * (1f + 0.05f * Mathf.Sin(t * Mathf.PI))) + Vector3.right * (Mathf.Sin(t * 60f) * 0.03f * (1f - t)); yield return null; }
            s.position = top; Physics.SyncTransforms(); fx?.Dust(top, 0f, 8, 0.7f, 2.4f); fx?.Glint(top + new Vector3(0f, 0.2f, -1f), Water, 1.4f); ArpeggioMusicManager.Instance?.PlayChimeBounce(i * 2);
        }
    }
}
