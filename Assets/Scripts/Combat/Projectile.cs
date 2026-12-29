using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Crisp luminous projectile for Spirit Arc (player) and Wolf Archer / Boss attacks.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        private Vector3 _dir;
        private float _speed;
        private int _damage;
        private bool _fromPlayer;
        private float _life = 2.6f;

        public static Projectile Spawn(Vector3 pos, Vector3 dir, float speed, int damage, bool fromPlayer, Color color)
        {
            var go = new GameObject(fromPlayer ? "SpiritArcBolt" : "Bolt"); go.transform.position = pos;
            var col = go.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = fromPlayer ? 0.30f : 0.24f;
            var rb = go.AddComponent<Rigidbody>(); rb.useGravity = false; rb.isKinematic = true;
            if (fromPlayer)
            {
                Look(); var aim = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                Card(go.transform, _glow, color, new Vector2(1.7f, 1.7f), aim, Vector3.back * 0.3f, 0.30f); Card(go.transform, _streak, Color.Lerp(color, Color.white, 0.7f), new Vector2(1.7f, 0.42f), aim, Vector3.back * 0.35f, 1f);
                Trail(go, color, 0.42f, 0.24f);
            }

            var p = go.AddComponent<Projectile>();
            p._dir = dir.normalized;
            p._speed = speed;
            p._damage = damage;
            p._fromPlayer = fromPlayer;
            return p;
        }

        // ---- looks
        private static Material _glow, _streak; private static Mesh _arrow, _card; private static Material _wood;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLook() { _glow = _streak = _wood = null; _arrow = _card = null; _tinted.Clear(); }

        private static void Look()
        {
            if (_glow != null) return; _glow = GameFeelManager.FxMaterial(ProceduralUiIcons.SoftGlow.texture, 1.7f, 0.85f); _streak = GameFeelManager.FxMaterial(ProceduralUiIcons.Streak.texture, 2.6f, 0.80f);
            _card = new Mesh { name = "Card", vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 2, 3, 1 } }; _card.RecalculateBounds();
            // Shaft, head and three feathers.
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>(); var c = new System.Collections.Generic.List<Color>();
            void Tri(Vector3 a, Vector3 b, Vector3 d, Color k) { int n = v.Count; v.Add(a); v.Add(b); v.Add(d); t.Add(n); t.Add(n + 1); t.Add(n + 2); c.Add(k); c.Add(k); c.Add(k); }
            for (int i = 0; i < 6; i++)
            {
                Vector3 R(int k, float r) { float a = k * Mathf.PI / 3f; return new Vector3(0f, Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
                Vector3 back = Vector3.left * 0.95f, tip = Vector3.zero, neck = Vector3.left * 0.20f; var wood = new Color(0.36f, 0.24f, 0.20f, 1f); var iron = new Color(1f, 0.52f, 0.58f, 1f);
                Tri(back + R(i, 0.024f), neck + R(i, 0.024f), neck + R(i + 1, 0.024f), wood); Tri(back + R(i, 0.024f), neck + R(i + 1, 0.024f), back + R(i + 1, 0.024f), wood); Tri(neck + R(i, 0.075f), tip, neck + R(i + 1, 0.075f), iron); Tri(neck, neck + R(i, 0.075f), neck + R(i + 1, 0.075f), iron);
                if (i % 2 == 0) { var f = new Color(0.94f, 0.86f, 0.90f, 1f); Tri(Vector3.left * 0.92f, Vector3.left * 0.66f, Vector3.left * 1.00f + R(i, 0.16f), f); Tri(Vector3.left * 0.66f, Vector3.left * 0.74f + R(i, 0.13f), Vector3.left * 1.00f + R(i, 0.16f), f); }
            }
            _arrow = new Mesh { name = "Arrow", vertices = v.ToArray(), colors = c.ToArray(), uv = new Vector2[v.Count], triangles = t.ToArray() }; _arrow.RecalculateBounds(); _wood = GameFeelManager.FxMaterial(null, 1f, 0f); _wood.renderQueue = 3110;
        }

        private static void Card(Transform parent, Material m, Color c, Vector2 size, Quaternion turn, Vector3 at, float alpha)
        {
            var go = new GameObject("Light"); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localRotation = turn; go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = _card; var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; c.a = alpha; r.sharedMaterial = Tinted(m, c);
        }

        private static readonly System.Collections.Generic.Dictionary<(bool, Color), Material> _tinted = new System.Collections.Generic.Dictionary<(bool, Color), Material>();
        private static Material Tinted(Material m, Color c)
        {
            var key = (m == _glow, c); if (_tinted.TryGetValue(key, out var t) && t != null) return t; t = new Material(m); t.SetColor("_Tint", c); return _tinted[key] = t;
        }

        private static TrailRenderer Trail(GameObject go, Color c, float width, float seconds)
        {
            var tr = go.AddComponent<TrailRenderer>(); tr.time = seconds; tr.startWidth = width; tr.endWidth = width * 0.15f; tr.minVertexDistance = 0.08f; tr.numCapVertices = 0; tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.sharedMaterial = _streak; tr.textureMode = LineTextureMode.Stretch;
            var a = c; a.a = 0.85f; tr.startColor = a; a.a = 0f; tr.endColor = a; return tr;
        }

        /// <summary>An arrow. A slash at the right moment sends it back to the archer.</summary>
        public static Projectile SpawnArrow(Vector3 pos, Vector3 dir, float speed, BeastEnemyController archer)
        {
            var p = Spawn(pos, dir, speed, 1, false, Color.white); Look(); p.name = "Arrow"; p.Answerable = true; p._archer = archer; p._isArrow = true; p.Point();
            p.gameObject.AddComponent<MeshFilter>().sharedMesh = _arrow; var r = p.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = _wood; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Card(p.transform, _glow, new Color(1f, 0.32f, 0.46f), new Vector2(0.7f, 0.7f), Quaternion.identity, Vector3.left * 0.1f + Vector3.back * 0.1f, 0.30f); p._trail = Trail(p.gameObject, new Color(1f, 0.36f, 0.50f), 0.26f, 0.20f); return p;
        }
        private BeastEnemyController _archer; private bool _isArrow, _stuck; private TrailRenderer _trail;
        public bool IsArrow => _isArrow;
        private void Point() => transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg);

        // ---- Waves of silence: a slash at the right moment sends them back as music.
        private static int _answers;
        private Material _mat;
        public bool Answerable { get; private set; }

        public static Projectile SpawnWave(Vector3 pos, float side, float speed, Color color, Mesh crescent)
        {
            var p = Spawn(pos, new Vector3(side, 0f, 0f), speed, 1, false, color); p.name = "SilenceWave"; p.transform.localScale = Vector3.one; p.Answerable = true; p._life = 3.4f; p._grow = 0.05f;
            p._mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default")); p._mat.SetColor("_BaseColor", color * 1.25f); p.GetComponent<SphereCollider>().radius = 0.46f;
            // Three crescents behind one another, like a sound travelling.
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("Crescent"); g.transform.SetParent(p.transform, false); g.transform.localPosition = new Vector3(-side * (0.35f + i * 0.5f), 0f, 0f); g.transform.localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f); g.transform.localScale = Vector3.one * (0.78f - i * 0.17f);
                g.AddComponent<MeshFilter>().sharedMesh = crescent; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = p._mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return p;
        }

        public void Answer(float side)
        {
            if (!Answerable) return; Answerable = false; _fromPlayer = true; _damage = 4; _dir = new Vector3(side, 0.03f, 0f); _speed = 24f; _life = 2.2f; _back = true; var gold = new Color(1f, 0.84f, 0.34f); ArpeggioMusicManager.Instance?.PlayDeflect();
            if (_isArrow)
            {
                if (_archer != null && !_archer.IsDead) { _dir = _archer.transform.position + Vector3.up * 1.1f - transform.position; _dir.z = 0f; _dir.Normalize(); } _speed = 30f; Point();
                if (_trail != null) { _trail.startColor = gold; var fade = gold; fade.a = 0f; _trail.endColor = fade; _trail.startWidth = 0.42f; } var light = gold; light.a = 0.45f; foreach (Transform s in transform) s.GetComponent<MeshRenderer>().sharedMaterial = Tinted(_glow, light);
                var fx = GameFeelManager.Instance; fx?.Hit(transform.position, side, gold, true); fx?.Notes(transform.position, gold, 2); fx?.HitStop(0.07f); OriFollowCamera.Instance?.Shake(0.12f, 0.10f); return;
            }
            _grow = 1f; foreach (Transform t in transform) { var q = t.localPosition; q.x = -side * Mathf.Abs(q.x); t.localPosition = q; t.localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f); }
            _mat.SetColor("_BaseColor", gold * 1.5f); NoteId[] scale = { NoteId.Do, NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La }; ArpeggioMusicManager.Instance?.PlayNoteTone(scale[_answers++ % 5], 1.2f);
            GameFeelManager.Instance?.SpawnSoundRing(transform.position, gold, 2.8f, 0.35f); GameFeelManager.Instance?.SpawnSparkBurst(transform.position, gold, 14, 5.5f, 0.13f); GameFeelManager.Instance?.HitStop(0.06f); OriFollowCamera.Instance?.Shake(0.12f, 0.10f);
        }
        /// <summary>The hat held: the arrow springs off the straw, spins through the air and hurts nobody any more.</summary>
        private void Bounce(float side)
        {
            _stuck = _loose = true; Answerable = false; _speed = 0f; _life = 1.15f; _fly = new Vector3(side * Random.Range(4.2f, 6.2f), Random.Range(6.5f, 8.5f), -1.6f); _spin = side * Random.Range(-1150f, -850f);
            foreach (Transform s in transform) s.gameObject.SetActive(false); if (_trail != null) { _trail.time = 0.12f; _trail.startWidth = 0.12f; var c = new Color(1f, 0.90f, 0.66f, 0.6f); _trail.startColor = c; c.a = 0f; _trail.endColor = c; }
            ArpeggioMusicManager.Instance?.PlayArrowHit(); GameFeelManager.Instance?.Glint(transform.position, new Color(1f, 0.88f, 0.56f), 0.9f);
        }
        private bool _loose; private Vector3 _fly; private float _spin;
        /// <summary>For tests: thrown off by the hat and harmless.</summary>
        public bool IsLoose => _loose;

        private bool _back; private float _grow = 1f; // waves start slowly, so that they can be read up close

        public static void ClearHostile() { foreach (var p in FindObjectsByType<Projectile>()) if (!p._fromPlayer) Destroy(p.gameObject); }

        private void OnDestroy() { if (_mat != null) Destroy(_mat); }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            _grow = Mathf.MoveTowards(_grow, 1f, Time.deltaTime * 1.5f); transform.position += _dir * (_speed * _grow * Time.deltaTime);
            if (_loose) { _fly += Vector3.down * (24f * Time.deltaTime); transform.position += _fly * Time.deltaTime; transform.Rotate(0f, 0f, _spin * Time.deltaTime, Space.World); }
            _life -= Time.deltaTime;
            if (_life <= 0f) Destroy(gameObject); else if (_stuck) transform.localScale = Vector3.one * Mathf.Clamp01(_life / 0.25f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_stuck) return;
            if (_fromPlayer)
            {
                if (other.TryGetComponent<ResonanceBellTarget>(out var bell))
                {
                    bell.RingTargetBell();
                    Destroy(gameObject);
                    return;
                }
                if (other.TryGetComponent<IStrikeable>(out var thing) && (thing is EchoCrystal || thing is RollingDrum || thing is MokkinBridge || thing is SleepingLantern || thing is HeartBell)) // what a sword can wake, an arc can wake; melodies are played by hand
                {
                    thing.OnStruck(GameManager.Instance != null ? GameManager.Instance.Player : null);
                    Destroy(gameObject);
                    return;
                }
                if (other.TryGetComponent<BeastEnemyController>(out var enemy))
                {
                    if (enemy.IsDead) return; enemy.TakeDamage(_damage, _dir, false, true);
                    Destroy(gameObject);
                    return;
                }
                if (other.TryGetComponent<WarlordBossController>(out var boss))
                {
                    boss.TakeDamage(_back ? _damage : _damage * 3, _back); // Energy buys three times the bite of a plain slash
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                if (other.TryGetComponent<SamuraiCatController>(out var cat))
                {
                    if (Answerable && cat.SlashedJustNow && cat.FacingSign * _dir.x < 0f) { cat.AnswerWave(this); return; } // a little early still counts
                    var guard = cat.Meet(transform.position.x - Mathf.Sign(_dir.x) * 3f);
                    if (guard == Guard.Perfect && Answerable) { bool arrow = _isArrow; Answer(cat.FacingSign); if (!arrow) cat.Heal(1); return; }
                    if (guard == Guard.None) cat.TakeDamage(_damage); else if (_isArrow) { Bounce(cat.FacingSign); return; }
                    Destroy(gameObject);
                    return;
                }
            }

            if (!other.isTrigger && !other.CompareTag("Player"))
            {
                if (!_fromPlayer && other.GetComponentInParent<BeastEnemyController>() != null) return; // raiders do not shoot each other
                GameFeelManager.Instance?.SpawnSparkBurst(transform.position, _fromPlayer ? new Color(0.55f, 0.95f, 1f) : new Color(1f, 0.70f, 0.62f), 6, 3.2f, 0.09f);
                if (!_isArrow) { Destroy(gameObject); return; }
                ArpeggioMusicManager.Instance?.PlayArrowHit(); _stuck = true; Answerable = false; _speed = 0f; _life = 0.9f; foreach (Transform s in transform) s.gameObject.SetActive(false); // it stays in the wood for a moment
            }
        }
    }
}
