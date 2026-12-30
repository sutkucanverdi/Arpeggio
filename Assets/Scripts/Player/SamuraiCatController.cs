using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Snappy, zero-sluggish Ori-flow 2.5D Samurai Cat controller on the X-Y plane (Z = 0):
    /// - Instant crisp horizontal response (no sluggish acceleration!) with silky visual flow.
    /// - Variable Jump Height, Double Jump, Coyote Time, Jump Buffer.
    /// - Signature ARPEGGIO BOUNCE: press [Space] in mid-air near glowing Chime Bells to launch
    ///   rhythmically across gaps while ringing ascending musical notes!
    /// - 3-hit Katana Spirit Slash combo (+1 Energy on hit), Wind Dash [Shift], Spirit Arc [RMB], Chord Smash [Q].
    /// - Stores collected Sacred Notes inside the cat's woven backpack sack (never orbiting behind!).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public partial class SamuraiCatController : MonoBehaviour
    {
        [Header("Health & Energy (Ori Loop)")]
        [SerializeField] private int maxLifeCells = 5;
        [SerializeField] private int maxEnergyCells = 5;
        [SerializeField] private int startingEnergy = 2;
        [SerializeField] private float invulnDuration = 0.85f;

        [Header("Snappy Ori-Flow Movement (No Sluggish Acceleration)")]
        [SerializeField] private float runSpeed = 9.2f;
        [SerializeField] private float jumpVelocity = 13.4f;
        [SerializeField] private float doubleJumpVelocity = 12.2f;
        [SerializeField] private float gravity = -31f;
        [SerializeField] private float fallGravityMultiplier = 1.28f;
        [SerializeField] private float coyoteTime = 0.13f;
        [SerializeField] private float jumpBufferTime = 0.13f;
        [SerializeField] private float maxFallBelowSafe = 22f;

        [Header("Combat Abilities")]
        [SerializeField] private float slashRange = 2.5f;
        [SerializeField] private float slashRadius = 1.65f;
        [SerializeField] private float slashCooldown = 0.24f;
        [SerializeField] private float dashSpeed = 24f;
        [SerializeField] private float dashDuration = 0.23f;
        [SerializeField] private float dashCooldown = 0.85f;
        [SerializeField] private float arcSpeed = 22f;
        [SerializeField] private float arcCooldown = 0.34f;
        [SerializeField] private float smashRadius = 4.2f;
        [SerializeField] private float smashCooldown = 1.3f;

        [Header("Rig & Backpack Sack Links")]
        [SerializeField] private Transform backpackSackTransform;
        [SerializeField] private Renderer backpackSackRenderer;
        [SerializeField] private CharacterMotion catAnimator;

        public int LifeCells { get; private set; }
        public int MaxLifeCells => Mathf.Min(10, maxLifeCells + ArpeggioSession.Count("up_life"));
        public int EnergyCells { get; private set; }
        public int MaxEnergyCells => Mathf.Min(10, maxEnergyCells + ArpeggioSession.Count("up_energy"));

        /// <summary>After a reward or lesson changed how much the cat can hold.</summary>
        public void RefreshLimits(bool refill)
        {
            if (refill) { LifeCells = MaxLifeCells; EnergyCells = MaxEnergyCells; }
            GameManager.Instance?.NotifyStateChanged();
        }
        private const float FallLimit = 25f;
        public float FacingSign => _facingSign;
        public bool IsDashing => _isDashing;
        public float CurrentSpeedX => _currentHorizVel;
        public float VerticalVelocity => _verticalVel;
        public bool IsCarried => _carrier != null;
        public bool IsCarriedBy(Transform seat) => _carrier != null && _carrier == seat;
        /// <summary>Down on one knee on the back of a big animal. While carried without riding, the cat is in the middle of a leap.</summary>
        public bool Riding { get; set; }
        /// <summary>Degrees that the back below the cat points upwards.</summary>
        public float RideTilt { get; set; }
        public void Tumble() => catAnimator?.Flip();
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        /// <summary>Raised after water, a pit or the spirit put the cat back on solid ground.</summary>
        public event System.Action HazardRespawned;

        private CharacterController _cc;
        private Vector3 _lastSafePos;
        private RideablePlatform _platform;
        private bool _launched; // thrown by a bell, drum or pillow: full height without holding jump
        private Transform _carrier;
        private float _facingSign = 1f;
        private float _currentHorizVel;
        private float _verticalVel;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _canDoubleJump;
        private bool _thirdStep; // extra air jump taught by the master
        private bool _wasGrounded = true;

        private float _invulnTimer;
        private float _slashCd;
        private float _dashCd;
        private float _arcCd;
        private float _smashCd;
        private bool _isDashing;
        private float _dashTimer;
        private int _comboStep;
        private float _comboResetTimer;
        private float _sackPulseTimer;

        private IInteractable _nearbyInteractable;
        private ChimeBounceBell _nearbyBounceBell;
        private Renderer[] _allRenderers;

        public void ConfigureLinks(Transform sackT, Renderer sackR, CharacterMotion anim)
        {
            backpackSackTransform = sackT;
            backpackSackRenderer = sackR;
            catAnimator = anim;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            LifeCells = MaxLifeCells;
            EnergyCells = Mathf.Clamp(startingEnergy, 0, MaxEnergyCells);
            if (ArpeggioSession.HasSavedVitals)
            {
                LifeCells = Mathf.Clamp(ArpeggioSession.SavedLifeCells, 1, MaxLifeCells);
                EnergyCells = Mathf.Clamp(ArpeggioSession.SavedEnergyCells, 0, MaxEnergyCells);
            }
            _lastSafePos = transform.position;
        }

        private void Start()
        {
            var ribbon = GetComponentInChildren<TrailRenderer>(); // a breath of light behind the cat, not a solid band
            if (ribbon != null)
            {
                ribbon.sharedMaterial = GameFeelManager.FxMaterial(ProceduralUiIcons.Streak.texture, 1.4f, 0.7f); ribbon.textureMode = LineTextureMode.Stretch; ribbon.startWidth = 0.55f; ribbon.endWidth = 0.15f; ribbon.time = 0.20f;
                ribbon.startColor = new Color(0.55f, 0.90f, 1f, 0.26f); ribbon.endColor = new Color(0.55f, 0.90f, 1f, 0f);
            }
            _allRenderers = GetComponentsInChildren<Renderer>();
            transform.rotation = Quaternion.Euler(0f, _facingSign >= 0f ? 90f : -90f, 0f);
            GameManager.Instance?.NotifyStateChanged();
        }

        private void Update()
        {
            TickVisualPulses();
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
            {
                if (_flicker) Flicker(false); // the hurt flicker never stops on an invisible cat
                if (GameManager.Instance.IsDialogueOpen) SettleDown();
                return;
            }

            TickTimers();
            if (Listening || Working) { _verticalVel = _currentHorizVel = 0f; IsGliding = false; LowerShield(); if (!_cc.isGrounded) { _cc.Move(Vector3.down * 6f * Time.deltaTime); LockZ(); } return; }
            if (_carrier != null)
            {
                transform.position = _carrier.position;
                return;
            }
            if (!TickClimb()) HandleMovementAndJump();
            HandleCombat();
            HandleInteractions();
            CheckFallOutOfBounds();
        }

        private void TickVisualPulses()
        {
            if (_sackPulseTimer > 0f)
            {
                _sackPulseTimer -= Time.deltaTime;
                if (backpackSackTransform != null)
                {
                    float pulse = 1f + Mathf.Sin(Mathf.Clamp01(_sackPulseTimer / 0.6f) * Mathf.PI) * 0.25f;
                    backpackSackTransform.localScale = Vector3.one * pulse;
                }
                if (backpackSackRenderer != null && backpackSackRenderer.material != null &&
                    backpackSackRenderer.material.HasProperty("_EmissionColor"))
                {
                    float glow = Mathf.Clamp01(_sackPulseTimer / 0.6f) * 1.4f;
                    backpackSackRenderer.material.SetColor("_EmissionColor", new Color(1f, 0.84f, 0.3f) * glow);
                }
            }
        }

        private void TickTimers()
        {
            float dt = Time.deltaTime;
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_slashCd > 0f) _slashCd -= dt;
            if (_dashCd > 0f) _dashCd -= dt;
            if (_arcCd > 0f) _arcCd -= dt;
            if (_smashCd > 0f) _smashCd -= dt;
            if (_coyoteTimer > 0f) _coyoteTimer -= dt;
            if (_jumpBufferTimer > 0f) _jumpBufferTimer -= dt;
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }

            Flicker(_invulnTimer > 0f && Mathf.FloorToInt(Time.unscaledTime * 20f) % 2 != 0 && !(_flicker && Time.unscaledDeltaTime > 0.04f)); // real time: slow motion must not hide the cat, and a slow computer never hides it for two pictures in a row
        }

        /// <summary>A card or a talk that opens in the middle of a jump: the cat comes down first instead of hanging in the air.</summary>
        private void SettleDown()
        {
            if (_cc.isGrounded || _carrier != null || IsClimbing || !_cc.enabled || !FarDown(out _)) return;
            _currentHorizVel = 0f; _verticalVel = Mathf.Max(Mathf.Min(_verticalVel, 0f) + gravity * Time.deltaTime, -14f); _cc.Move(Vector3.up * _verticalVel * Time.deltaTime); LockZ(); _fallTop = transform.position.y;
        }

        private bool _flicker;
        private void Flicker(bool hidden)
        {
            _flicker = hidden; if (_allRenderers == null) return;
            foreach (var r in _allRenderers) if (r != null) r.enabled = !hidden;
        }

        private void HandleMovementAndJump()
        {
            float dt = Time.deltaTime;

            bool jumpDown = GameInput.JumpDown, jumpHeld = GameInput.JumpHeld;
            if (jumpDown) _jumpBufferTimer = jumpBufferTime;

            // Arpeggio Bounce off nearby Chime Bell!
            if (jumpDown && _nearbyBounceBell != null && !_cc.isGrounded)
            {
                PerformArpeggioBounce(_nearbyBounceBell);
                return;
            }

            if (_isDashing)
            {
                _dashTimer -= dt; IsGliding = false; _shield = false;
                _currentHorizVel = _facingSign * dashSpeed; if (dt > 0f) GameFeelManager.Instance?.Streak(transform.position + Vector3.up * 0.9f, _facingSign, new Color(0.50f, 0.92f, 1f));
                _cc.Move(new Vector3(_currentHorizVel, 0f, 0f) * dt);
                LockZ();
                if (_dashTimer <= 0f) _isDashing = false;
                return;
            }

            float inputX = GameInput.Move; if (_leapTime > 0f) { _leapTime -= dt; inputX = _leapX; }

            Heading(inputX, dt);

            // Instant crisp horizontal response (NO sluggish ramp-up!)
            _currentHorizVel = inputX * (IsPushing ? 3.4f : runSpeed) * (_shield ? ShieldPace : 1f) + _shove;
            // Smoothly rotate 3D Samurai Cat (+Z local forward) between East (+90 Y) and West (-90 Y)
            Quaternion targetRot = Quaternion.Euler(0f, _facingSign >= 0f ? 90f : -90f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 18f);

            bool grounded = _cc.isGrounded; TickGlide(grounded, dt); TickShield(grounded, dt);
            if (grounded)
            {
                if (!_wasGrounded)
                {
                    Land();
                    float force = Mathf.InverseLerp(-4f, -22f, _verticalVel); // soft steps down stay quiet
                    if (_verticalVel < -4f) { ArpeggioMusicManager.Instance?.PlayLand(force); GameFeelManager.Instance?.Dust(transform.position, 0f, 4 + Mathf.RoundToInt(force * 6f), 0.45f + force * 0.3f, 1.6f + force * 2f); }
                    _stride = 0f;
                }
                if (_verticalVel < 0f) _verticalVel = -5.5f; // Hug smooth mountain slopes cleanly!
                _coyoteTimer = coyoteTime;
                _canDoubleJump = true;
                _thirdStep = ArpeggioSession.Count("up_step") > 0;
                ReadGround();
                float pace = Mathf.Abs(_currentHorizVel);
                if (pace > 1f && !_isDashing && (_stride += pace * dt) > (pace > 7f ? 2.3f : pace > 4f ? 1.5f : 0.9f)) { _stride = 0f; ArpeggioMusicManager.Instance?.PlayStep(); if (pace > 7f) GameFeelManager.Instance?.Dust(transform.position, -Mathf.Sign(_currentHorizVel), 1, 0.34f, 1.2f); }
            }
            else
            {
                _platform = null;
                if (_verticalVel <= 0f) _launched = false;
                float gMult = _verticalVel < 0f ? fallGravityMultiplier : (!jumpHeld && !_launched ? 1.85f : 1f);
                if (IsGliding && _verticalVel < -GlideFall) _verticalVel = Mathf.MoveTowards(_verticalVel, -GlideFall, 90f * dt); // the hat catches the air
                else _verticalVel = Mathf.Max(_verticalVel - -gravity * gMult * dt, IsGliding ? -GlideFall : -FallLimit);
            }
            _wasGrounded = grounded;

            // Ride along with boats before our own step.
            if (_platform != null && _platform.FrameDelta != Vector3.zero)
            {
                Physics.SyncTransforms();
                _cc.Move(_platform.FrameDelta);
            }

            // Ground jump / Coyote jump
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVel = jumpVelocity;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                ArpeggioMusicManager.Instance?.PlayHarmonicJump(false);
                GameFeelManager.Instance?.Dust(transform.position, 0f, 5, 0.42f, 1.9f);
            }
            // Ori-style Double Jump!
            else if (jumpDown && !grounded && (_canDoubleJump || _thirdStep))
            {
                if (_canDoubleJump) _canDoubleJump = false; else _thirdStep = false;
                _jumpBufferTimer = 0f;
                _verticalVel = doubleJumpVelocity;
                _launched = false;
                catAnimator?.Flip();
                ArpeggioMusicManager.Instance?.PlayHarmonicJump(true);
                GameFeelManager.Instance?.SpawnSoundRing(transform.position + Vector3.up * 0.2f, new Color(0.55f, 0.95f, 1f), 1.45f, 0.30f);
                GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.2f, new Color(1f, 0.86f, 0.92f), 8, 3.2f, 0.11f); GameFeelManager.Instance?.Petals(transform.position, 4, 2.2f);
            }

            _cc.Move(new Vector3(_currentHorizVel, _verticalVel, 0f) * dt);
            LockZ();
        }

        /// <summary>While the game itself waits, the cat runs to a spot on its own. True when it is there.</summary>
        public bool StrollTo(float x)
        {
            float d = x - transform.position.x, step = runSpeed * Time.deltaTime; bool there = Mathf.Abs(d) < 0.04f; _currentHorizVel = 0f; _verticalVel = -5.5f;
            _facingSign = there ? 1f : Mathf.Sign(d); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _facingSign * 90f, 0f), Time.deltaTime * 18f);
            _cc.Move(new Vector3(Mathf.Clamp(d, -step, step), _verticalVel * Time.deltaTime, 0f)); LockZ(); return there;
        }
        /// <summary>Steps out of a big body without being stopped by it: running or dashing past still works.</summary>
        public void StepClear(float bodyX, float room, float dt)
        {
            float d = transform.position.x - bodyX, deep = room - Mathf.Abs(d); if (deep <= 0.01f || _isDashing || _carrier != null || _cc == null || !_cc.enabled) return;
            float side = Mathf.Abs(d) > 0.05f ? Mathf.Sign(d) : -_facingSign; bool through = _currentHorizVel * side < -1f; _cc.Move(new Vector3(side * Mathf.Min(deep, (through ? 1.5f : 3f + deep * 9f) * dt), 0f, 0f)); LockZ();
        }
        private float _leanUntil = -9f;
        /// <summary>Both paws and the shoulder against something heavy.</summary>
        public bool IsPushing => Time.time < _leanUntil && _cc != null && _cc.isGrounded;
        public void LeanOn() => _leanUntil = Time.time + 0.12f;
        /// <summary>A stroke with the sword that hits nothing.</summary>
        public void Gesture() => catAnimator?.Strike(0, 0.24f);

        /// <summary>Finds what the cat stands on. Only solid, still ground well inside its edges becomes a respawn point.</summary>
        private void ReadGround()
        {
            _platform = null;
            if (!GroundBelow(0f, out var hit)) return;
            _platform = hit.collider.GetComponentInParent<RideablePlatform>();
            if (_platform != null)
            {
                _platform.OnStoodOn(this);
                return;
            }
            if (GroundBelow(-1.1f, out var left) && GroundBelow(1.1f, out var right)
                && left.collider.GetComponentInParent<RideablePlatform>() == null && right.collider.GetComponentInParent<RideablePlatform>() == null)
                _lastSafePos = new Vector3(transform.position.x, transform.position.y, 0f);
        }

        private bool GroundBelow(float offsetX, out RaycastHit best)
        {
            best = default;
            float nearest = float.PositiveInfinity;
            var origin = transform.position + new Vector3(offsetX, 1.2f, 0f);
            foreach (var hit in Physics.RaycastAll(origin, Vector3.down, 2.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is CharacterController || hit.transform.IsChildOf(transform) || hit.distance >= nearest) continue;
                if (hit.collider.TryGetComponent<BeastEnemyController>(out _)) continue;
                nearest = hit.distance;
                best = hit;
            }
            return nearest < float.PositiveInfinity;
        }

        /// <summary>Thrown up by a pillow or drum. Double Jump and Dash come back, like on a chime bell.</summary>
        public void Bounce(float upVelocity)
        {
            _verticalVel = upVelocity; _sore = 0;
            _launched = true;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _canDoubleJump = true;
            _dashCd = 0f;
            _isDashing = false;
            _platform = null; EndClimb();
        }

        public void BeginCarried(Transform seat)
        {
            EndClimb(); CloseHat(); Riding = false; RideTilt = 0f;
            _carrier = seat;
            _isDashing = false;
            _verticalVel = 0f;
            _currentHorizVel = 0f;
            _platform = null;
            _cc.enabled = false;
        }

        public void EndCarried(Vector3 landing)
        {
            _carrier = null;
            TeleportAndRestore(landing, LifeCells, EnergyCells); _invulnTimer = 0f; // a ride is no wound: the cat does not flicker
        }

        /// <summary>Costs one Life and returns the cat to the last solid ground.</summary>
        public void HazardRespawn(bool gentle = false)
        {
            if (_carrier != null) return;
            if (gentle) ArpeggioMusicManager.Instance?.PlayGust(); else TakeDamage(1, true);
            if (LifeCells <= 0) return;
            TeleportAndRestore(_lastSafePos, LifeCells, EnergyCells);
            HazardRespawned?.Invoke();
        }

        private void PerformArpeggioBounce(ChimeBounceBell bell)
        {
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _canDoubleJump = true; // Resets double jump for seamless aerial chaining!
            _dashCd = 0f;          // Resets dash too!
            _verticalVel = bell.BounceUpVelocity;
            _launched = true;
            _currentHorizVel = _facingSign * runSpeed * 1.15f;
            bell.TriggerRing();
            GameFeelManager.Instance?.HitStop(0.035f);
            OriFollowCamera.Instance?.Shake(0.10f, 0.10f);
        }

        private void LockZ()
        {
            Vector3 p = transform.position;
            if (Mathf.Abs(p.z) > 0.001f)
            {
                _cc.enabled = false;
                transform.position = new Vector3(p.x, p.y, 0f);
                _cc.enabled = true;
            }
        }

        private void HandleCombat()
        {
            var gm = GameManager.Instance;

            if (GameInput.SlashDown && _slashCd <= 0f) PerformKatanaSlash();

            // Exact Group 6 Brief Keybinds: Spirit Arc = RMB / K, Wind Dash = Shift / L
            if (GameInput.DashDown && _dashCd <= 0f)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.WindDash))
                    gm.ShowSubtleToast("Wind Dash locked — find its shrine on the lake island.", 2.0f);
                else
                    TryWindDash();
            }

            if (GameInput.ArcDown && _arcCd <= 0f)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.SpiritArc))
                    gm.ShowSubtleToast("Spirit Arc locked — find its shrine in the Waterfall Temple.", 2.0f);
                else
                    TrySpiritArc();
            }

            if (GameInput.SmashDown && _smashCd <= 0f)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.ChordSmash))
                    gm.ShowSubtleToast("Chord Smash locked — find its shrine past the Bamboo Pass.", 2.0f);
                else
                    TryChordSmash();
            }
        }

        private float _slashedAt = -9f, _stride; private bool _toldBeat;
        public bool SlashedJustNow => Time.time - _slashedAt < 0.18f;
        /// <summary>Sends a wave of silence back as a note. It gives a little life back too.</summary>
        public void AnswerWave(Projectile wave) { bool arrow = wave.IsArrow; wave.Answer(_facingSign); GainEnergy(1); if (!arrow) Heal(1); }

        private void PerformKatanaSlash()
        {
            _slashCd = slashCooldown; _slashedAt = Time.time;
            _comboStep = (_comboStep + 1) % 3;
            _comboResetTimer = 0.7f;

            // Gentle Ori-style mid-air hang on slash
            if (!_cc.isGrounded && _verticalVel < 1.5f && _verticalVel > -14f) // a sword does not stop a long fall
                _verticalVel = Mathf.Max(_verticalVel, 2.2f);

            catAnimator?.Strike(_comboStep, 0.24f);
            ArpeggioMusicManager.Instance?.PlayKatanaSlash(_comboStep);

            Vector3 dir = new Vector3(_facingSign, 0f, 0f);
            Vector3 hitCenter = transform.position + Vector3.up * 0.9f + dir * (slashRange * 0.55f);
            bool last = _comboStep == 2, down = _comboStep == 0, golden = last || ArpeggioMusicManager.Instance != null && ArpeggioMusicManager.Instance.InTime();
            SlashArc.Show(transform.position + new Vector3(_facingSign * 0.45f, 0.98f, 0f), _facingSign, last ? 2.35f : 1.95f, golden ? new Color(1f, 0.80f, 0.36f) : new Color(0.46f, 0.86f, 1f), last ? 0.26f : 0.20f, down, last ? 0f : down ? -14f : 14f, last ? 1f : 0.66f, last ? 0.60f : 0.48f, last ? 214f : 168f).transform.SetParent(transform, true);

            // Chapter 11 Harmonic Critical Hit (1d4): 25% normal (1/4) -> 50% (1/2) in Boss duel with Gold Harmony!
            float critChance = (GameManager.Instance != null && GameManager.Instance.IsGoldHarmonyBossBuffActive) ? 0.50f : 0.25f;
            bool isHarmonicCrit = Random.value < critChance;
            int slashDmg = (isHarmonicCrit ? 2 : 1) + (_comboStep == 2 ? ArpeggioSession.Count("up_edge") : 0);

            bool landedHit = false;
            IStrikeable struck = null;
            float nearestThing = float.PositiveInfinity;
            Collider[] hits = Physics.OverlapSphere(hitCenter, slashRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].TryGetComponent<BeastEnemyController>(out var enemy))
                {
                    if (!enemy.IsDead) GainEnergy(1); // a blocked Slash still builds Energy
                    if (enemy.TakeDamage(slashDmg, dir, false, isHarmonicCrit || last))
                    {
                        landedHit = true;
                    }
                }
                else if (hits[i].TryGetComponent<ResonanceBellTarget>(out var bell))
                {
                    if (bell.RingsToSlash) bell.RingTargetBell();
                }
                else if (hits[i].TryGetComponent<Projectile>(out var wave))
                {
                    if (wave.Answerable) AnswerWave(wave);
                }
                else if (hits[i].TryGetComponent<IStrikeable>(out var thing))
                {
                    // One strike, one note: only the closest thing answers.
                    float d = Mathf.Abs(hits[i].bounds.center.x - (transform.position.x + dir.x * 1.0f));
                    if (d < nearestThing) { nearestThing = d; struck = thing; }
                }
                else if (hits[i].TryGetComponent<WarlordBossController>(out var boss))
                {
                    if (boss.IsActive && !boss.IsDead) GainEnergy(1);
                    if (boss.TakeDamage(slashDmg, false))
                    {
                        landedHit = true;
                    }
                }
            }

            if (struck != null)
            {
                struck.OnStruck(this);
                GameFeelManager.Instance?.HitStop(0.03f);
            }
            if (landedHit)
            {
                if (isHarmonicCrit)
                {
                    GameFeelManager.Instance?.SpawnSoundRing(hitCenter, new Color(1f, 0.86f, 0.28f), 2.8f, 0.35f);
                    ArpeggioMusicManager.Instance?.PlayCrit();
                    if (GameManager.Instance != null && (GameManager.Instance.Boss == null || !GameManager.Instance.Boss.IsActive)) GameManager.Instance.ShowSubtleToast("Harmonic hit!", 0.95f);
                }
                GameFeelManager.Instance?.HitStop(isHarmonicCrit || last ? 0.070f : 0.042f); GameInput.Rumble(isHarmonicCrit || last ? 0.40f : 0.20f, 0.30f, 0.07f);
                // A blow in time with the song raises a note and brings one more Energy.
                if (ArpeggioMusicManager.Instance != null && ArpeggioMusicManager.Instance.InTime()) { GainEnergy(1); GameFeelManager.Instance?.Notes(hitCenter + Vector3.up * 0.9f, new Color(1f, 0.82f, 0.36f), 2); if (!_toldBeat) { _toldBeat = true; GameManager.Instance?.ShowSubtleToast("*In time with the song!*  Blows on the beat give more Energy", 2.8f); } }
                OriFollowCamera.Instance?.Shake(isHarmonicCrit ? 0.16f : 0.11f, 0.10f);
            }
        }

        private void TryWindDash()
        {
            if (EnergyCells < 1)
            {
                GameManager.Instance?.ShowSubtleToast("Need 1 Energy — land Katana strikes to recharge.", 1.8f);
                return;
            }
            SpendEnergy(1);
            _dashCd = dashCooldown * (1f - 0.24f * ArpeggioSession.Count("up_wind"));
            if (_climb != null) { _facingSign = _climbSide; _left = _climb; _climbLock = 0.4f; EndClimb(); }
            _isDashing = true;
            _dashTimer = dashDuration;
            _verticalVel = 0f;
            _invulnTimer = Mathf.Max(_invulnTimer, dashDuration + 0.1f);

            ArpeggioMusicManager.Instance?.PlayWindDash();
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.8f, new Color(0.55f, 0.95f, 1f), 10, 4.2f, 0.12f); GameFeelManager.Instance?.Dust(transform.position, -_facingSign, 7, 0.55f, 3f);
            OriFollowCamera.Instance?.Shake(0.08f, 0.08f);
        }

        /// <summary>Bells are the road, so ringing one is free when Energy is empty.</summary>
        private bool BellInReach()
        {
            foreach (var bell in Object.FindObjectsByType<ResonanceBellTarget>())
                if (!bell.IsRung && (bell.transform.position - transform.position).sqrMagnitude < 13f * 13f) return true;
            return false;
        }

        private void TrySpiritArc()
        {
            if (EnergyCells < 1 && !BellInReach())
            {
                GameManager.Instance?.ShowSubtleToast("Need 1 Energy — strike enemies to recharge.", 1.8f);
                return;
            }
            SpendEnergy(1);
            _arcCd = arcCooldown;

            ArpeggioMusicManager.Instance?.PlaySpiritArc();
            Vector3 spawn = transform.position + Vector3.up * 1.05f + new Vector3(_facingSign * 0.85f, 0f, 0f);
            Vector3 aim = Vector3.right * _facingSign;
            float nearestBell = 13f * 13f;
            foreach (var bell in Object.FindObjectsByType<ResonanceBellTarget>())
            {
                Vector3 delta = bell.transform.position - spawn;
                if (!bell.IsRung && delta.sqrMagnitude < nearestBell && (delta.x * _facingSign >= -0.5f || Mathf.Abs(bell.transform.position.x - transform.position.x) < 2.6f))
                {
                    aim = delta.normalized;
                    nearestBell = delta.sqrMagnitude;
                }
            }
            Projectile.Spawn(spawn, aim, arcSpeed, 1 + ArpeggioSession.Count("up_arc"), true, new Color(0.45f, 0.95f, 1f));
            GameFeelManager.Instance?.SpawnSparkBurst(spawn, new Color(0.55f, 0.95f, 1f), 6, 3.2f, 0.10f);
        }

        private void TryChordSmash()
        {
            if (EnergyCells < 2)
            {
                GameManager.Instance?.ShowSubtleToast("Need 2 Energy for Chord Smash.", 1.8f);
                return;
            }
            SpendEnergy(2);
            _smashCd = smashCooldown;

            ArpeggioMusicManager.Instance?.PlayChordSmash();
            Vector3 center = transform.position + Vector3.up * 0.6f;
            GameFeelManager.Instance?.SpawnSoundRing(center, new Color(1f, 0.84f, 0.32f), smashRadius, 0.45f);
            GameFeelManager.Instance?.SpawnSparkBurst(center, new Color(1f, 0.82f, 0.30f), 26, 7.5f, 0.16f); GameFeelManager.Instance?.SpawnSoundRing(center, new Color(1f, 0.92f, 0.70f), smashRadius * 0.6f, 0.30f); GameFeelManager.Instance?.Dust(transform.position, 0f, 16, 0.9f, 6f); GameFeelManager.Instance?.Petals(center, 14, 5.5f); GameFeelManager.Instance?.Notes(center + Vector3.up, new Color(1f, 0.82f, 0.36f), 4);
            OriFollowCamera.Instance?.Shake(0.24f, 0.18f);

            Collider[] hits = Physics.OverlapSphere(center, smashRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].TryGetComponent<BeastEnemyController>(out var enemy))
                {
                    Vector3 dir = (enemy.transform.position - transform.position).normalized;
                    enemy.TakeDamage(2, dir, true);
                }
                else if (hits[i].TryGetComponent<WarlordBossController>(out var boss))
                {
                    boss.TakeDamage(6, true);
                }
                else if (hits[i].TryGetComponent<ResonanceBellTarget>(out var bell))
                {
                    bell.RingTargetBell();
                }
            }
            GameFeelManager.Instance?.HitStop(0.055f);
        }

        private void HandleInteractions()
        {
            LeaveWhatIsFar(); if (_inReach.Count > 1) ChooseNearest();
            if (GameInput.UseDown && _nearbyInteractable != null && (_cc.isGrounded || _coyoteTimer > 0f)) // nobody talks while hanging in the air
            {
                _nearbyInteractable.Interact(this);
            }

            if (_nearbyInteractable is ResonanceAltar altar)
            {
                int n = GameInput.AltarNote; if (n >= 0) altar.PlayNoteInput((NoteId)n, this);
            }
        }

        private bool HasAnythingBelow() => Physics.Raycast(transform.position + Vector3.up * 0.7f, Vector3.down, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        private void CheckFallOutOfBounds()
        {
            // Deep drops are part of the valley now; only a fall with nothing at all below it counts.
            if (transform.position.y < _lastSafePos.y - maxFallBelowSafe && !IsClimbing && !HasAnythingBelow()) HazardRespawn();
        }

        /// <summary>The cat stands still and hears a voice. Nothing can hurt it meanwhile.</summary>
        public bool Listening { get; set; }
        /// <summary>Both paws are busy, with a lever for example: no steps and no blows until it is done.</summary>
        public bool Working { get => _working; set { _working = value; if (value) _isDashing = false; } }
        private bool _working;

        public void SetNearbyInteractable(IInteractable interactable, string prompt)
        {
            if (interactable is Component here) _inReach.RemoveAll(r => r.what != interactable && r.what is Component c && c != null && c.gameObject == here.gameObject && Dropped(r.what)); // one thing can only say one thing at a time
            int i = _inReach.FindIndex(r => r.what == interactable); if (i >= 0) _inReach[i] = (interactable, prompt); else _inReach.Add((interactable, prompt));
            if (_nearbyInteractable == null || _nearbyInteractable == interactable) { _nearbyInteractable = interactable; GameManager.Instance?.SetPrompt(prompt); } else ChooseNearest();
        }

        // Two things may be in reach at once. The button always belongs to the one the cat stands closest to.
        private readonly System.Collections.Generic.List<(IInteractable what, string prompt)> _inReach = new System.Collections.Generic.List<(IInteractable what, string prompt)>();
        private bool Dropped(IInteractable old) { if (_nearbyInteractable == old) _nearbyInteractable = null; return true; }
        public bool IsNearest(IInteractable it) => _nearbyInteractable == it;
        public bool Reaches(IInteractable it) => _inReach.Exists(r => r.what == it);
        /// <summary>Whatever lost sight of the cat (a slide during a talk, a dash, a ride) no longer answers to the button.</summary>
        private void LeaveWhatIsFar()
        {
            for (int i = _inReach.Count - 1; i >= 0; i--)
            {
                if (_inReach[i].what is VoiceSong || _inReach[i].what is SummitConcert || !(_inReach[i].what is Component c) || c == null || !c.TryGetComponent<Collider>(out var zone) || !zone.isTrigger) continue; // songs and stages watch the distance themselves
                Vector3 p = transform.position + Vector3.up * 0.9f; if ((zone.bounds.ClosestPoint(p) - p).sqrMagnitude > 1.6f * 1.6f) { ClearNearbyInteractable(_inReach[i].what); return; }
            }
        }
        private void ChooseNearest()
        {
            _inReach.RemoveAll(r => !(r.what is Component c) || c == null || !c.gameObject.activeInHierarchy); if (_inReach.Count == 0) return;
            int best = -1; float least = float.MaxValue;
            for (int i = 0; i < _inReach.Count; i++)
            {
                float d = Mathf.Abs(((Component)_inReach[i].what).transform.position.x - transform.position.x) - (_inReach[i].what == _nearbyInteractable ? 0.5f : 0f); if (d < least) { least = d; best = i; } // the one that is shown now has a small lead, so the choice never flickers
            }
            if (_inReach[best].what == _nearbyInteractable) return; _nearbyInteractable = _inReach[best].what; GameManager.Instance?.SetPrompt(_inReach[best].prompt);
        }

        public void ClearNearbyInteractable(IInteractable interactable)
        {
            _inReach.RemoveAll(r => r.what == interactable); if (_nearbyInteractable != interactable) return;
            _nearbyInteractable = null; GameManager.Instance?.SetPrompt(string.Empty); ChooseNearest();
        }

        public void SetNearbyBounceBell(ChimeBounceBell bell)
        {
            _nearbyBounceBell = bell;
        }

        public void ClearNearbyBounceBell(ChimeBounceBell bell)
        {
            if (_nearbyBounceBell == bell) _nearbyBounceBell = null;
        }

        public Vector3 GetSackWorldPosition()
        {
            return backpackSackTransform != null
                ? backpackSackTransform.position
                : transform.position + Vector3.up * 0.9f - new Vector3(_facingSign * 0.35f, 0f, 0f);
        }

        public void PulseBackpackSack()
        {
            _sackPulseTimer = 0.6f;
        }

        public void GainEnergy(int amount)
        {
            EnergyCells = Mathf.Min(MaxEnergyCells, EnergyCells + amount);
            GameManager.Instance?.NotifyStateChanged();
        }

        public void SpendEnergy(int amount)
        {
            EnergyCells = Mathf.Max(0, EnergyCells - amount);
            GameManager.Instance?.NotifyStateChanged();
        }

        public void Heal(int amount)
        {
            LifeCells = Mathf.Min(MaxLifeCells, LifeCells + amount);
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.9f, new Color(0.35f, 0.95f, 0.55f), 8, 2.8f, 0.11f);
            GameManager.Instance?.NotifyStateChanged();
        }

        public void RestoreFullVitals()
        {
            LifeCells = MaxLifeCells;
            EnergyCells = MaxEnergyCells;
            GameManager.Instance?.NotifyStateChanged();
        }

        public static bool HasGroundAt(Vector3 pos)
        {
            foreach (var hit in Physics.RaycastAll(new Vector3(pos.x, pos.y + 1.5f, 0f), Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!(hit.collider is CharacterController) && hit.normal.y >= .65f) return true;
            return false;
        }

        public void TeleportAndRestore(Vector3 worldPos, int targetLife, int targetEnergy)
        {
            LifeCells = Mathf.Clamp(targetLife, 1, MaxLifeCells);
            EnergyCells = Mathf.Clamp(targetEnergy, 0, MaxEnergyCells);
            _invulnTimer = 0.75f;
            _isDashing = false;
            _carrier = null; Riding = false; EndClimb(); CloseHat(); _leapTime = 0f;
            _platform = null;
            _verticalVel = 0f;
            _currentHorizVel = 0f;

            _dashTimer = _jumpBufferTimer = _coyoteTimer = 0f;
            _canDoubleJump = true;
            _wasGrounded = false;
            _nearbyBounceBell = null;
            _nearbyInteractable = null; _inReach.Clear();
            GameManager.Instance?.SetPrompt(string.Empty);
            Vector3 cleanPos = new Vector3(worldPos.x, worldPos.y, 0f);
            if (_cc != null)
            {
                _cc.enabled = false;
                float nearest = float.PositiveInfinity;
                foreach (var hit in Physics.RaycastAll(cleanPos + Vector3.up * 1.5f,
                             Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider is CharacterController || hit.transform.IsChildOf(transform)
                        || hit.normal.y < .65f || hit.distance >= nearest) continue;
                    nearest = hit.distance;
                    cleanPos.y = hit.point.y + _cc.height * .5f - _cc.center.y + _cc.skinWidth + .08f;
                }
            }
            _lastSafePos = cleanPos;

            if (_cc != null) _cc.enabled = false;
            bool far = (transform.position - cleanPos).sqrMagnitude > 30f * 30f;
            transform.position = cleanPos;
            if (_cc != null) _cc.enabled = true;
            if (far) OriFollowCamera.Instance?.SnapImmediate();

            GameManager.Instance?.NotifyStateChanged();
        }

        /// <summary>Stops the hurt flicker, so a film never starts on an invisible cat.</summary>
        public void ShowSteady()
        {
            _invulnTimer = 0f; Flicker(false);
        }

        public void TakeDamage(int amount, bool bypassInvuln = false)
        {
            if (!bypassInvuln && (_invulnTimer > 0f || Time.time < _safeUntil) || Listening || Working) return;
            if (GameManager.Instance != null && GameManager.Instance.Boss != null && GameManager.Instance.Boss.IsDead) return; // a won duel cannot be lost any more

            LifeCells = Mathf.Max(0, LifeCells - amount);
            _invulnTimer = invulnDuration;
            catAnimator?.Hurt();
            ArpeggioMusicManager.Instance?.PlayDissonance();
            OriFollowCamera.Instance?.Shake(0.20f, 0.14f); GameInput.Rumble(0.75f, 0.55f, 0.24f);
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.35f, 0.45f), 14, 5.2f, 0.13f); GameFeelManager.Instance?.Petals(transform.position + Vector3.up, 6, 3.4f); GameFeelManager.Instance?.HitStop(0.10f);

            if (LifeCells <= 0)
            {
                GameManager.Instance?.NotifyStateChanged();
                if (GameManager.Instance != null)
                    GameManager.Instance.HandlePlayerDeath();
                else
                    TeleportAndRestore(ArpeggioSession.CheckpointPos, maxLifeCells, maxEnergyCells);
                return;
            }

            GameManager.Instance?.NotifyStateChanged();
        }
    }
}
