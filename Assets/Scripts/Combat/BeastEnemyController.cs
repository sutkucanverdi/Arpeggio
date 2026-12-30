using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The raiders. Each one fights in his own way. Nothing is drawn on the ground (that is the Guardian's own sign):
    /// a raider is read from his pose, the sound he makes and the glint on his weapon just before the blow.
    /// - LynxRonin: one long cut, and every second time a return cut on the next beat
    /// - WolfArcher: draws his bow and lets go, later two arrows in a row; a Slash sends them back to him
    /// - BoarBrute: storms in, guards his front; when his slam misses, the axe is stuck and he is wide open
    /// - FerretNinja: rushes straight through the cat and ends up behind it, sometimes twice
    /// Whoever only hammers on a Lynx or a Ferret is answered: after three light blows in a row he strikes back at once.
    /// The farther the road goes, the tougher and quicker they are.
    /// Blows land on the lullaby's half beats.
    /// </summary>
    public class BeastEnemyController : MonoBehaviour
    {
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.LynxRonin;
        [SerializeField] private int maxHp = 5;
        [SerializeField] private float detectRange = 13f, attackRange = 3.4f, moveSpeed = 4f, windup = 0.62f, rest = 1.2f, barHeight = 2.7f;
        [SerializeField] private Renderer[] bodyRenderers;

        public static readonly List<BeastEnemyController> All = new List<BeastEnemyController>();
        private static bool _toldArrow; private static float _lastBlowAt; // two raiders never land a blow in the same moment
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { All.Clear(); _lastBlowAt = -9f; _toldArrow = false; }

        private enum State { Idle, Chase, Windup, Strike, Recover, Stuck, Reel, Dying }

        public EnemyArchetype Archetype => archetype;
        public bool IsDead { get; private set; }
        public bool IsOpen => _state == State.Stuck;
        public bool HasGuard => _hasGuard;
        public int Hp => _hp;
        public int MaxHp => maxHp;
        /// <summary>When the bar was last worth showing.</summary>
        public float TouchedAt { get; private set; } = -99f;
        public Vector3 BarPoint => transform.position + Vector3.up * barHeight;
        public event Action<BeastEnemyController> OnEnemyDefeated;

        private State _state; private float _hitMin, _hitMax, _firmUntil, _t, _len, _cool, _side = -1f, _aimLen, _flash, _alert, _deadFor;
        private float _tier, _pressedAt, _answerAt; private int _pressed; // how hard he is, and how long he has let himself be hammered
        private int _hp, _blows; private bool _hasGuard, _again, _dealt, _locked, _glinted; private Guard _met;
        private Vector3 _home, _from, _to, _aim, _scale, _fallDir; private Color _tint; private float _tintAmount;
        private SamuraiCatController _player; private CharacterMotion _motion; private Collider _body; private SlashArc _guard; private Material[] _mats;
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly Color Rose = new Color(1f, 0.16f, 0.36f), Amber = new Color(1f, 0.56f, 0.20f), Red = new Color(0.98f, 0.12f, 0.14f), Violet = new Color(0.66f, 0.36f, 1f), Gold = new Color(1f, 0.82f, 0.36f);

        public void Configure(EnemyArchetype type, Renderer[] renderers, float height)
        {
            archetype = type; bodyRenderers = renderers; barHeight = height + 0.50f;
            switch (type)
            {
                case EnemyArchetype.LynxRonin: maxHp = 8; moveSpeed = 4.5f; attackRange = 3.4f; windup = 0.56f; rest = 0.95f; break;
                case EnemyArchetype.WolfArcher: maxHp = 6; moveSpeed = 0f; attackRange = 12.5f; windup = 0.84f; rest = 1.35f; break;
                case EnemyArchetype.BoarBrute: maxHp = 12; moveSpeed = 2.7f; attackRange = 2.9f; windup = 0.80f; rest = 1.25f; break;
                case EnemyArchetype.FerretNinja: maxHp = 7; moveSpeed = 5.8f; attackRange = 4.4f; windup = 0.48f; rest = 1.0f; break;
            }
        }

        private void Awake() { _motion = GetComponent<CharacterMotion>(); _body = GetComponent<Collider>(); _home = transform.position; _scale = transform.localScale; }
        /// <summary>He has seen the cat and is after it.</summary>
        public bool IsHunting => !IsDead && _state != State.Idle && _state != State.Dying;

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); DropAttack(); }
        private void OnDestroy() { if (_mats != null) foreach (var m in _mats) if (m != null) Destroy(m); }

        private void Start()
        {
            var list = new List<Material>(); if (bodyRenderers != null) foreach (var r in bodyRenderers) if (r != null) foreach (var m in r.materials) list.Add(m); _mats = list.ToArray();
            if (archetype == EnemyArchetype.BoarBrute) _guard = SlashArc.Guard(transform, 1.75f, Violet);
            transform.rotation = Quaternion.Euler(0f, _side * 90f, 0f);
            _tier = Mathf.Clamp01((_home.x - 60f) / 640f); maxHp += Mathf.RoundToInt(maxHp * 0.40f * _tier); rest *= 1f - 0.20f * _tier; windup *= 1f - 0.06f * _tier; Refill();
        }

        private void Refill() { _hp = maxHp; _hasGuard = archetype == EnemyArchetype.BoarBrute; if (_guard != null) _guard.gameObject.SetActive(_hasGuard); _player = null; _state = State.Idle; _cool = 0.4f; _blows = 0; _again = false; _tintAmount = 0f; _flash = 0f; }

        // ==================== THINKING ====================
        private void Update()
        {
            float dt = Time.deltaTime; if (IsDead) { Fall(dt); return; }
            Paint(dt); var gm = GameManager.Instance; if (gm != null && !gm.IsGameplayActive) return;
            if (_player == null) { _player = gm != null ? gm.Player : null; if (_player == null) return; if (archetype == EnemyArchetype.FerretNinja && _body != null) Physics.IgnoreCollision(_body, _player.GetComponent<CharacterController>(), true); } // he slips past the cat
            _cool -= dt; _t += _state == State.Windup && Time.timeScale > 0f && !GameFeelManager.InSlowMotion ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) : dt; // a hit-stop must not push a blow off the beat, but in slow motion he is as slow as the cat

            Vector3 p = _player.transform.position, me = transform.position; float dx = p.x - me.x, far = Mathf.Abs(dx), dy = p.y - me.y;
            bool sees = far <= detectRange && Mathf.Abs(dy) <= 6.5f;
            switch (_state)
            {
                case State.Idle:
                    if (sees) { _state = State.Chase; Notice(); break; }
                    Walk(Mathf.Clamp(_home.x - me.x, -1f, 1f) * 0.5f, dt); if (_hp < maxHp && Time.time - TouchedAt > 9f) Refill();
                    break;
                case State.Chase:
                    if (far > detectRange + 4f || Mathf.Abs(dy) > 8f) { _state = State.Idle; break; }
                    if (far > 0.3f) _side = dx > 0f ? 1f : -1f; Turn(dt, 12f);
                    bool level = archetype == EnemyArchetype.WolfArcher || dy > -1.6f && dy < 2.6f;
                    if (far <= attackRange && level) { if (_cool <= 0f) Begin(windup); else if (far < 1.7f && archetype != EnemyArchetype.BoarBrute) Walk(-_side * 0.55f, dt); }
                    else if (level || far > 2.5f) { bool storm = archetype == EnemyArchetype.BoarBrute && level && far > 4f; Walk(_side * (storm ? 2.1f : 1f), dt); if (storm && Time.time > _dustAt) { _dustAt = Time.time + 0.16f; GameFeelManager.Instance?.Dust(transform.position, -_side, 4, 0.7f, 2.6f); } }
                    break;
                case State.Windup: Draw(dt, p); break;
                case State.Strike: Blow(); break;
                case State.Recover: if (_t >= _len) { if (_again) { _again = false; _side = dx >= 0f ? 1f : -1f; Begin(0.44f); } else { _cool = rest * UnityEngine.Random.Range(0.85f, 1.2f); _state = State.Chase; } } break;
                case State.Stuck: Tint(Gold, 0.22f + 0.10f * Mathf.Sin(Time.time * 18f)); if (_motion != null) _motion.kneel = Mathf.MoveTowards(_motion.kneel, 0.75f, dt * 6f); if (_t >= _len) { if (_guard != null) _guard.gameObject.SetActive(_hasGuard); Calm(); _cool = 0.35f; _state = State.Chase; } break;
                case State.Reel: if (_t >= _len) { Calm(); _cool = Mathf.Max(_cool, 0.35f); _state = State.Chase; } break;
            }
            if (_state != State.Stuck && _motion != null && _motion.kneel > 0f) _motion.kneel = Mathf.MoveTowards(_motion.kneel, 0f, dt * 5f);
        }

        private float _dustAt;

        private void Notice()
        {
            if (Time.time - _alert < 6f) return; _alert = Time.time; if (archetype == EnemyArchetype.WolfArcher && !_toldArrow) { _toldArrow = true; GameManager.Instance?.ShowSubtleToast("Slash his arrow with [J] and it flies *back to him*", 3.2f); } ArpeggioMusicManager.Instance?.PlayAlert(); GameFeelManager.Instance?.Notes(BarPoint + Vector3.down * 0.3f, Rose, 1); _cool = Mathf.Max(_cool, 0.35f);
        }

        private void Turn(float dt, float speed) => transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _side * 90f, 0f), dt * speed);
        private void Calm() { _tintAmount = 0f; }
        private void Tint(Color c, float amount) { _tint = c; _tintAmount = amount; }

        // ==================== BLOWS ====================
        private void Begin(float atLeast)
        {
            var music = ArpeggioMusicManager.Instance; _len = music != null ? music.UntilBeat(atLeast, true) : atLeast;
            if (Mathf.Abs(Time.time + _len - _lastBlowAt) < 0.30f) _len += music != null ? music.Beat : 0.375f; _lastBlowAt = Time.time + _len;
            _state = State.Windup; _t = 0f; _dealt = false; _locked = false; _glinted = false; Vector3 me = transform.position; music?.PlayReady(archetype == EnemyArchetype.BoarBrute);
            switch (archetype)
            {
                case EnemyArchetype.WolfArcher: break;
                case EnemyArchetype.BoarBrute: Reach(-0.4f, 3.5f); break;
                case EnemyArchetype.FerretNinja: _aimLen = Reach(0.2f, 5.4f); break;
                default: _aimLen = Reach(-0.2f, 4.0f); break;
            }
        }

        /// <summary>Fixes the ground his blow will cover, never past a ledge. Returns how far he can go.</summary>
        private float Reach(float back, float reach)
        {
            float x0 = transform.position.x, y = transform.position.y, end = 0f;
            for (float d = 0.3f; d <= reach; d += 0.3f) { if (!GroundAt(x0 + _side * d, y, out float g)) break; y = g; end = d; }
            end = Mathf.Max(end, 1.2f); float a = x0 + _side * back, b = x0 + _side * end; _hitMin = Mathf.Min(a, b); _hitMax = Mathf.Max(a, b); return end;
        }

        private void Draw(float dt, Vector3 p)
        {
            float u = Mathf.Clamp01(_t / _len); Turn(dt, 22f); if (_motion != null) _motion.Windup = Mathf.Clamp01(u * 1.6f);
            if (!_glinted && _len - _t < 0.34f) { _glinted = true; GameFeelManager.Instance?.Glint(transform.position + new Vector3(_side * 0.35f, barHeight * 0.66f, 0f), archetype == EnemyArchetype.BoarBrute ? Red : archetype == EnemyArchetype.FerretNinja ? Amber : Rose, archetype == EnemyArchetype.BoarBrute ? 1.5f : 1f); }
            Tint(archetype == EnemyArchetype.BoarBrute ? Red : archetype == EnemyArchetype.FerretNinja ? Amber : Rose, u * u * 0.20f);
            if (archetype == EnemyArchetype.WolfArcher)
            {
                Vector3 bow = Bow; if (!_locked) { if (Mathf.Abs(p.x - transform.position.x) > 0.3f) _side = p.x > transform.position.x ? 1f : -1f; _aim = (p + Vector3.up * 0.85f - bow); _aim.z = 0f; _aim.Normalize(); if (_len - _t < 0.26f) _locked = true; }
            }
            if (_t < _len) return;
            _state = State.Strike; _t = 0f; Calm(); _from = transform.position; _blows++; Release();
        }

        /// <summary>Free way to the cat, so that a lunge ends in front of it and not inside it.</summary>
        private float Gap { get { if (_player == null) return 99f; Vector3 d = _player.transform.position - transform.position; return Mathf.Abs(d.y) > 2f || d.x * _side < 0f ? 99f : d.x * _side; } }
        private Vector3 Bow => transform.position + new Vector3(_side * 0.75f, 1.2f, 0f);

        private void Release()
        {
            bool chained = _again; _met = Guard.None;
            var music = ArpeggioMusicManager.Instance; var feel = GameFeelManager.Instance; Vector3 chest = transform.position + Vector3.up * 1.05f;
            switch (archetype)
            {
                case EnemyArchetype.WolfArcher:
                    _motion?.Strike(0, 0.30f); Projectile.SpawnArrow(Bow, _aim, 17f, this); music?.PlayBow(); _again = !_again && (_tier > 0.35f ? _blows % 2 == 0 : _blows % 3 == 0); _len = 0.35f; _state = State.Recover; break;
                case EnemyArchetype.BoarBrute:
                {
                    _motion?.Strike(2, 0.42f); Vector3 at = transform.position + new Vector3(_side * 2.0f, 0.1f, 0f); music?.PlaySlam(); SlashArc.Show(chest + Vector3.up * 0.3f, _side, 2.3f, Red, 0.30f, true, 0f, 1.05f, 0.5f);
                    feel?.Dust(at, 0f, 14, 0.95f, 4.6f); feel?.SpawnSoundRing(at, Red, 2.9f, 0.34f); feel?.SpawnSparkBurst(at, Amber, 16, 5.4f, 0.14f); OriFollowCamera.Instance?.Shake(0.20f, 0.18f);
                    bool hit = Strikes(2.1f); if (hit) { _len = 0.7f; _state = State.Recover; }
                    else { _len = 1.9f; _state = State.Stuck; TouchedAt = Time.time; if (_guard != null) _guard.gameObject.SetActive(false); if (_hasGuard) GameManager.Instance?.ShowSubtleToast("His axe is stuck. *Strike now!*", 1.5f); }
                    break;
                }
                case EnemyArchetype.FerretNinja:
                    _motion?.Strike(1, 0.26f); music?.PlayRaiderSwing(1); _to = _from + Vector3.right * _side * Mathf.Max(0.3f, _aimLen - 0.5f); _len = 0.17f; feel?.Dust(transform.position, -_side, 7, 0.6f, 3.2f); _again = !_again && _blows % 3 == 2; Strikes(1.7f); break;
                default:
                    _motion?.Strike(_blows % 2, 0.28f); music?.PlayRaiderSwing(0); _to = _from + Vector3.right * _side * Mathf.Max(0f, Mathf.Min(_aimLen - 1.6f, Mathf.Min(2.3f, Gap - 1.15f))); _len = 0.13f; SlashArc.Show(chest + Vector3.right * _side * 1.6f, _side, 1.9f, Rose, 0.24f, _blows % 2 == 0, _blows % 2 == 0 ? -10f : 12f, 0.75f, 0.46f); feel?.Dust(transform.position, -_side, 5, 0.5f, 2.6f);
                    _again = !_again && _blows % 2 == 0; Strikes(1.9f); break;
            }
            if (_met == Guard.Perfect) Thrown(); else if (_met == Guard.Held && archetype == EnemyArchetype.LynxRonin && !chained) _again = true; // whoever only hides behind the hat gets a second cut
        }

        /// <summary>The cat met his blow at the very last moment: he is wide open for a while.</summary>
        private void Thrown()
        {
            DropAttack(); _state = State.Stuck; _t = 0f; _len = archetype == EnemyArchetype.BoarBrute ? 2.0f : 1.35f; _pressed = 0; TouchedAt = Time.time; _motion?.Hurt(); if (_guard != null) _guard.gameObject.SetActive(false); Slide(transform.position.x - _side * 0.7f, -_side * 0.4f);
        }

        /// <summary>Seconds until his blow lands on somebody standing at p, or a long time.</summary>
        public float BlowIn(Vector3 p) => IsDead || _state != State.Windup || archetype == EnemyArchetype.WolfArcher || p.x < _hitMin || p.x > _hitMax || Mathf.Abs(p.y - transform.position.y) > 1.9f ? 99f : _len - _t;

        /// <summary>The blow lands on the beat, inside the reach that was fixed when he drew back.</summary>
        private bool Strikes(float height)
        {
            if (_dealt || _player == null) return false; Vector3 p = _player.transform.position; float dy = p.y - transform.position.y;
            if (p.x < _hitMin + 0.2f || p.x > _hitMax - 0.2f || dy < -1.6f || dy > height) return false;
            _dealt = true; _met = _player.Meet(transform.position.x); if (_met == Guard.None) _player.TakeDamage(1); return true;
        }

        private void Blow()
        {
            float u = Mathf.Clamp01(_t / _len), x = Mathf.Lerp(_from.x, _to.x, 1f - (1f - u) * (1f - u)); if (GroundAt(x, transform.position.y, out float y)) transform.position = new Vector3(x, y, 0f);
            if (archetype == EnemyArchetype.FerretNinja && Time.deltaTime > 0f) GameFeelManager.Instance?.Streak(transform.position + Vector3.up * 0.9f, _side, Amber);
            if (u < 1f) return; _state = State.Recover; _t = 0f; _len = _again ? archetype == EnemyArchetype.FerretNinja ? 0.22f : 0.10f : archetype == EnemyArchetype.FerretNinja ? 0.62f : 0.45f;
        }

        private void DropAttack()
        {
            if (_motion != null) _motion.Windup = 0f; Calm(); _again = false;
        }

        // ==================== WALKING ====================
        private void Walk(float dir, float dt)
        {
            if (moveSpeed <= 0f || Mathf.Abs(dir) < 0.05f) return; float x = transform.position.x + dir * moveSpeed * dt;
            if (Mathf.Abs(x - _home.x) > 6.5f && Mathf.Abs(x - _home.x) > Mathf.Abs(transform.position.x - _home.x)) return; Slide(x, Mathf.Sign(dir) * 0.6f);
            if (_state == State.Idle) { _side = Mathf.Sign(dir); Turn(dt, 8f); }
        }

        /// <summary>Moves along the ground and refuses to leave it.</summary>
        private void Slide(float x, float ahead)
        {
            if (!GroundAt(x + ahead, transform.position.y, out _) || !GroundAt(x, transform.position.y, out float y)) return; transform.position = new Vector3(x, y, 0f);
        }

        private bool GroundAt(float x, float near, out float y)
        {
            y = near; float best = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(new Vector3(x, near + 1.2f, 0f), Vector3.down, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is CharacterController || hit.normal.y < 0.6f || hit.point.y <= best || hit.collider.GetComponentInParent<BeastEnemyController>() != null) continue; best = hit.point.y;
            }
            if (float.IsNegativeInfinity(best)) return false; y = best; return true;
        }

        // ==================== BEING HIT ====================
        /// <summary>heavy: finishing blows, harmonic hits, Spirit Arcs and Chord Smashes throw him out of what he was doing.</summary>
        public bool TakeDamage(int dmg, Vector3 dir, bool breaksShield, bool heavy = false)
        {
            if (IsDead) return false; var music = ArpeggioMusicManager.Instance; var feel = GameFeelManager.Instance; float side = Mathf.Abs(dir.x) > 0.01f ? Mathf.Sign(dir.x) : 1f; Vector3 chest = transform.position + Vector3.up * (barHeight - 0.5f) * 0.55f, point = chest - Vector3.right * side * 0.45f; TouchedAt = Time.time;
            if (_hasGuard && _state != State.Stuck)
            {
                if (breaksShield)
                {
                    _hasGuard = false; if (_guard != null) _guard.gameObject.SetActive(false); music?.PlayGuardBreak(); feel?.SpawnSoundRing(chest, Violet, 3.4f, 0.4f); feel?.SpawnSparkBurst(chest, Violet, 26, 7f, 0.16f); OriFollowCamera.Instance?.Shake(0.2f, 0.16f); heavy = true;
                }
                else if (side * _side < 0f)
                {
                    _guard?.Flare(); music?.PlayShieldClang(); feel?.Hit(chest + Vector3.right * _side * 1.2f, -side, Color.Lerp(Violet, Color.white, 0.5f)); GameManager.Instance?.ShowSubtleToast("He guards his front. Let his slam miss, or break him with [Q]", 2.2f); return false;
                }
            }

            bool open = _state == State.Stuck; _hp -= dmg * (open ? 2 : 1); _motion?.Hurt(); _flash = 1f; music?.PlayEnemyHit(heavy || open); feel?.Hit(point, side, heavy || open ? Gold : new Color(1f, 0.70f, 0.82f), heavy || open); feel?.Petals(point, heavy ? 7 : 3, 3.4f, side);
            if (_hp <= 0) { Die(side, heavy); return true; }

            bool brute = archetype == EnemyArchetype.BoarBrute; Slide(transform.position.x + side * (brute ? 0.08f : heavy ? 0.75f : 0.22f), side * 0.4f);
            if ((heavy && !brute && Time.time > _firmUntil || breaksShield) && !open) { DropAttack(); _state = State.Reel; _t = 0f; _len = breaksShield ? 1.1f : 0.42f; _firmUntil = Time.time + 2.6f; } // then he stands firm for a while: hitting without looking is not enough
            else if (_state == State.Idle) { _state = State.Chase; _side = -side; }
            else if (!heavy && !open && (archetype == EnemyArchetype.LynxRonin || archetype == EnemyArchetype.FerretNinja))
            {
                _pressed = Time.time - _pressedAt < 0.9f ? _pressed + 1 : 1; _pressedAt = Time.time;
                if (_pressed >= 3 && Time.time > _answerAt && (_state == State.Chase || _state == State.Recover)) { _pressed = 0; _answerAt = Time.time + 2.4f; _again = false; _side = -side; music?.PlayShieldClang(); feel?.SpawnSoundRing(chest, Rose, 1.8f, 0.25f); Begin(0.40f); }
            }
            return true;
        }

        /// <summary>Somebody else has ended this fight. He goes quietly, leaves nothing to collect and does not come back.</summary>
        public void CutDown(float side)
        {
            if (IsDead) return; IsDead = true; _hp = 0; _state = State.Dying; DropAttack(); if (_body != null) _body.enabled = false; _deadFor = 0f; _from = transform.position; _fallDir = new Vector3(side * 0.5f, 0.9f, 0f); ArpeggioMusicManager.Instance?.PlayEnemyFall();
        }

        private void Die(float side, bool heavy)
        {
            IsDead = true; _hp = 0; _state = State.Dying; DropAttack(); if (_guard != null) _guard.gameObject.SetActive(false); if (_body != null) _body.enabled = false; _deadFor = 0f; _from = transform.position; _fallDir = new Vector3(side * (heavy ? 3.4f : 2.3f), 3.6f, 0f);
            Vector3 chest = transform.position + Vector3.up; var feel = GameFeelManager.Instance; feel?.HitStop(0.075f); feel?.SpawnSoundRing(chest, Gold, 2.8f, 0.42f); feel?.Notes(chest + Vector3.up * 0.8f, Gold, 3); OriFollowCamera.Instance?.Shake(0.17f, 0.14f); ArpeggioMusicManager.Instance?.PlayEnemyFall();
            // No random loot: every kind of raider always leaves the same echoes.
            int worth = archetype == EnemyArchetype.BoarBrute ? 24 : archetype == EnemyArchetype.LynxRonin ? 14 : 12;
            EchoOrb.Burst(chest, Mathf.RoundToInt(worth * (1f + 0.35f * ArpeggioSession.Count("up_ear"))));
            Quests.Signal("raider"); OnEnemyDefeated?.Invoke(this); RaiderWatch.Instance?.Fell(this);
        }

        /// <summary>He is thrown back, turns to light and leaves as petals.</summary>
        private void Fall(float dt)
        {
            const float len = 0.62f; float before = _deadFor; _deadFor += dt; float u = Mathf.Clamp01(_deadFor / len); _flash = Mathf.Max(_flash, Mathf.InverseLerp(0.15f, 0.7f, u)); Flash(Color.Lerp(Color.white, new Color(1f, 0.86f, 0.62f), u) , _flash);
            transform.position = _from + new Vector3(_fallDir.x * _deadFor, Mathf.Max(0f, _fallDir.y * _deadFor - 6.5f * _deadFor * _deadFor), 0f); transform.localScale = _scale * (1f - UiKit.Ease((u - 0.55f) / 0.45f));
            Vector3 chest = transform.position + Vector3.up * 0.9f; if (before <= len * 0.62f && _deadFor > len * 0.62f) { GameFeelManager.Instance?.Petals(chest, 24, 4.4f); GameFeelManager.Instance?.SpawnSparkBurst(chest, Gold, 14, 4.2f, 0.12f); }
            if (u >= 1f) gameObject.SetActive(false);
        }

        public void Revive()
        {
            IsDead = false; transform.position = _home; transform.localScale = _scale; if (_body != null) _body.enabled = true; gameObject.SetActive(true); Refill(); Flash(Color.white, 0f); TouchedAt = -99f; _alert = -99f;
        }

        // ==================== LOOKS ====================
        private void Paint(float dt) { _flash = Mathf.MoveTowards(_flash, 0f, dt * 13f); if (_flash > 0.02f) Flash(Color.white, _flash * 0.72f); else Flash(_tint, _tintAmount); }
        private void Flash(Color c, float a) { if (_mats == null) return; c.a = a; foreach (var m in _mats) if (m != null && m.HasProperty(FlashId)) m.SetColor(FlashId, c); }
    }
}
