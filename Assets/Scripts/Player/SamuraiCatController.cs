using UnityEngine;
using UnityEngine.InputSystem;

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
    public class SamuraiCatController : MonoBehaviour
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
        [SerializeField] private float fallRespawnY = -6.5f;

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
        [SerializeField] private SamuraiCatAnimator catAnimator;
        [SerializeField] private Mesh slashArcMesh;
        [SerializeField] private Material glowVfxMat;

        public int LifeCells { get; private set; }
        public int MaxLifeCells => maxLifeCells;
        public int EnergyCells { get; private set; }
        public int MaxEnergyCells => maxEnergyCells;
        public float FacingSign => _facingSign;
        public bool IsDashing => _isDashing;
        public float CurrentSpeedX => _currentHorizVel;

        private CharacterController _cc;
        private Vector3 _lastSafePos;
        private float _facingSign = 1f;
        private float _currentHorizVel;
        private float _verticalVel;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _canDoubleJump;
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

        public void ConfigureLinks(Transform sackT, Renderer sackR, SamuraiCatAnimator anim, Mesh slashMesh, Material glowMat)
        {
            backpackSackTransform = sackT;
            backpackSackRenderer = sackR;
            catAnimator = anim;
            slashArcMesh = slashMesh;
            glowVfxMat = glowMat;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            LifeCells = maxLifeCells;
            EnergyCells = Mathf.Clamp(startingEnergy, 0, maxEnergyCells);
            if (ArpeggioSession.HasSavedVitals)
            {
                LifeCells = Mathf.Clamp(ArpeggioSession.SavedLifeCells, 1, maxLifeCells);
                EnergyCells = Mathf.Clamp(ArpeggioSession.SavedEnergyCells, 0, maxEnergyCells);
            }
            _lastSafePos = transform.position;
        }

        private void Start()
        {
            _allRenderers = GetComponentsInChildren<Renderer>();
            transform.rotation = Quaternion.Euler(0f, _facingSign >= 0f ? 90f : -90f, 0f);
            GameManager.Instance?.NotifyStateChanged();
        }

        private void Update()
        {
            TickVisualPulses();
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
                return;

            TickTimers();
            HandleMovementAndJump();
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

            if (_allRenderers != null)
            {
                bool show = _invulnTimer <= 0f || Mathf.FloorToInt(_invulnTimer * 20f) % 2 == 0;
                for (int i = 0; i < _allRenderers.Length; i++)
                    if (_allRenderers[i] != null) _allRenderers[i].enabled = show;
            }
        }

        private void HandleMovementAndJump()
        {
            var kb = Keyboard.current;
            float dt = Time.deltaTime;

            bool jumpDown = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame);
            bool jumpHeld = kb != null && (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed);
            if (jumpDown) _jumpBufferTimer = jumpBufferTime;

            // Arpeggio Bounce off nearby Chime Bell!
            if (jumpDown && _nearbyBounceBell != null && !_cc.isGrounded)
            {
                PerformArpeggioBounce(_nearbyBounceBell);
                return;
            }

            if (_isDashing)
            {
                _dashTimer -= dt;
                _currentHorizVel = _facingSign * dashSpeed;
                _cc.Move(new Vector3(_currentHorizVel, 0f, 0f) * dt);
                LockZ();
                if (_dashTimer <= 0f) _isDashing = false;
                return;
            }

            float inputX = 0f;
            if (kb != null)
            {
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) inputX += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) inputX -= 1f;
            }

            if (Mathf.Abs(inputX) > 0.01f)
                _facingSign = Mathf.Sign(inputX);

            // Instant crisp horizontal response (NO sluggish ramp-up!)
            _currentHorizVel = inputX * runSpeed;
            // Smoothly rotate 3D Samurai Cat (+Z local forward) between East (+90 Y) and West (-90 Y)
            Quaternion targetRot = Quaternion.Euler(0f, _facingSign >= 0f ? 90f : -90f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 18f);

            bool grounded = _cc.isGrounded;
            if (grounded)
            {
                if (!_wasGrounded)
                {
                    GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.08f, new Color(0.95f, 0.85f, 0.88f), 6, 2.4f, 0.10f);
                }
                if (_verticalVel < 0f) _verticalVel = -5.5f; // Hug smooth mountain slopes cleanly!
                _coyoteTimer = coyoteTime;
                _canDoubleJump = true;
                if (transform.position.y > -2.5f)
                    _lastSafePos = new Vector3(transform.position.x, transform.position.y, 0f);
            }
            else
            {
                float gMult = _verticalVel < 0f ? fallGravityMultiplier : (!jumpHeld ? 1.85f : 1f);
                _verticalVel += gravity * gMult * dt;
            }
            _wasGrounded = grounded;

            // Ground jump / Coyote jump
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVel = jumpVelocity;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                ArpeggioMusicManager.Instance?.PlayHarmonicJump(false);
                GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.1f, new Color(0.85f, 0.94f, 1f), 6, 2.8f, 0.11f);
            }
            // Ori-style Double Jump!
            else if (jumpDown && !grounded && _canDoubleJump)
            {
                _canDoubleJump = false;
                _jumpBufferTimer = 0f;
                _verticalVel = doubleJumpVelocity;
                ArpeggioMusicManager.Instance?.PlayHarmonicJump(true);
                GameFeelManager.Instance?.SpawnSoundRing(transform.position + Vector3.up * 0.2f, new Color(0.55f, 0.95f, 1f), 1.45f, 0.30f);
                GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.2f, new Color(1f, 0.86f, 0.92f), 8, 3.2f, 0.11f);
            }

            _cc.Move(new Vector3(_currentHorizVel, _verticalVel, 0f) * dt);
            LockZ();
        }

        private void PerformArpeggioBounce(ChimeBounceBell bell)
        {
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _canDoubleJump = true; // Resets double jump for seamless aerial chaining!
            _dashCd = 0f;          // Resets dash too!
            _verticalVel = bell.BounceUpVelocity;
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
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            var gm = GameManager.Instance;

            bool slash = (mouse != null && mouse.leftButton.wasPressedThisFrame) || (kb != null && kb.jKey.wasPressedThisFrame);
            if (slash && _slashCd <= 0f) PerformKatanaSlash();

            // Exact Group 6 Brief Keybinds: Spirit Arc = RMB / K, Wind Dash = Shift / L
            bool dash = kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame);
            if (dash && _dashCd <= 0f)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.WindDash))
                    gm.ShowSubtleToast("Wind Dash locked — visit the Spring Shrine.", 2.0f);
                else
                    TryWindDash();
            }

            bool arc = (mouse != null && mouse.rightButton.wasPressedThisFrame) || (kb != null && kb.kKey.wasPressedThisFrame);
            if (arc && _arcCd <= 0f)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.SpiritArc))
                    gm.ShowSubtleToast("Spirit Arc locked — visit the Chime Gorge Shrine.", 2.0f);
                else
                    TrySpiritArc();
            }

            if (kb != null && kb.qKey.wasPressedThisFrame && _smashCd <= 0f)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.ChordSmash))
                    gm.ShowSubtleToast("Chord Smash locked — visit the Lantern Terrace Shrine.", 2.0f);
                else
                    TryChordSmash();
            }
        }

        private void PerformKatanaSlash()
        {
            _slashCd = slashCooldown;
            _comboStep = (_comboStep + 1) % 3;
            _comboResetTimer = 0.7f;

            // Gentle Ori-style mid-air hang on slash
            if (!_cc.isGrounded && _verticalVel < 1.5f)
                _verticalVel = Mathf.Max(_verticalVel, 2.2f);

            catAnimator?.TriggerSlashAnim(_comboStep);
            ArpeggioMusicManager.Instance?.PlayKatanaSlash(_comboStep);

            Vector3 dir = new Vector3(_facingSign, 0f, 0f);
            Vector3 hitCenter = transform.position + Vector3.up * 0.9f + dir * (slashRange * 0.55f);
            SpawnSlashVisual(hitCenter, _facingSign, _comboStep);

            // Chapter 11 Harmonic Critical Hit (1d4): 25% normal (1/4) -> 50% (1/2) in Boss duel with Gold Harmony!
            float critChance = (GameManager.Instance != null && GameManager.Instance.IsGoldHarmonyBossBuffActive) ? 0.50f : 0.25f;
            bool isHarmonicCrit = Random.value < critChance;
            int slashDmg = isHarmonicCrit ? 2 : 1;

            bool landedHit = false;
            Collider[] hits = Physics.OverlapSphere(hitCenter, slashRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].TryGetComponent<BeastEnemyController>(out var enemy))
                {
                    if (!enemy.IsDead)
                    {
                        GainEnergy(1);
                    }
                    if (enemy.TakeDamage(slashDmg, dir, false))
                    {
                        landedHit = true;
                    }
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

            if (landedHit)
            {
                if (isHarmonicCrit)
                {
                    GameFeelManager.Instance?.SpawnSoundRing(hitCenter, new Color(1f, 0.86f, 0.28f), 2.8f, 0.35f);
                    GameFeelManager.Instance?.SpawnSparkBurst(hitCenter, new Color(1f, 0.90f, 0.32f), 14, 5.5f, 0.14f);
                    GameManager.Instance?.ShowSubtleToast("HARMONIC CRIT! (2 DMG)", 0.95f);
                }
                GameFeelManager.Instance?.HitStop(isHarmonicCrit ? 0.05f : 0.03f);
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
            _dashCd = dashCooldown;
            _isDashing = true;
            _dashTimer = dashDuration;
            _verticalVel = 0f;
            _invulnTimer = Mathf.Max(_invulnTimer, dashDuration + 0.1f);

            ArpeggioMusicManager.Instance?.PlayWindDash();
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.8f, new Color(0.55f, 0.95f, 1f), 12, 5.2f, 0.13f);
            OriFollowCamera.Instance?.Shake(0.08f, 0.08f);
        }

        private void TrySpiritArc()
        {
            if (EnergyCells < 1)
            {
                GameManager.Instance?.ShowSubtleToast("Need 1 Energy — strike enemies to recharge.", 1.8f);
                return;
            }
            SpendEnergy(1);
            _arcCd = arcCooldown;

            ArpeggioMusicManager.Instance?.PlaySpiritArc();
            Vector3 spawn = transform.position + Vector3.up * 1.05f + new Vector3(_facingSign * 0.85f, 0f, 0f);
            Vector3 aim = Vector3.right * _facingSign;
            foreach (var bell in Object.FindObjectsByType<ResonanceBellTarget>(FindObjectsSortMode.None))
            {
                Vector3 delta = bell.transform.position - spawn;
                if (!bell.IsRung && delta.sqrMagnitude < 121f && delta.x * _facingSign >= -0.5f)
                {
                    aim = delta.normalized;
                    break;
                }
            }
            Projectile.Spawn(spawn, aim, arcSpeed, 1, true, new Color(0.45f, 0.95f, 1f));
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
            GameFeelManager.Instance?.SpawnSparkBurst(center, new Color(1f, 0.82f, 0.30f), 22, 6.5f, 0.16f);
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
                    boss.TakeDamage(2, true);
                }
                else if (hits[i].TryGetComponent<ResonanceBellTarget>(out var bell))
                {
                    bell.RingTargetBell();
                }
            }
            GameFeelManager.Instance?.HitStop(0.055f);
        }

        private void SpawnSlashVisual(Vector3 pos, float sign, int step)
        {
            var go = new GameObject("KatanaArc");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(step == 1 ? -16f : 14f, sign > 0 ? 0f : 180f, step == 2 ? 12f : 0f);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = slashArcMesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (glowVfxMat != null)
            {
                var mat = new Material(glowVfxMat);
                Color c = step == 2 ? new Color(1f, 0.88f, 0.45f) : new Color(0.55f, 0.96f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c * 1.9f);
                mr.material = mat;
                var fx = go.AddComponent<TransientSlash>();
                fx.Init(mat, 0.14f);
            }
            else Destroy(go, 0.14f);
        }

        private void HandleInteractions()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.eKey.wasPressedThisFrame && _nearbyInteractable != null)
            {
                _nearbyInteractable.Interact(this);
            }

            if (_nearbyInteractable is ResonanceAltar altar)
            {
                if (kb.digit1Key.wasPressedThisFrame) altar.PlayNoteInput(NoteId.Re, this);
                else if (kb.digit2Key.wasPressedThisFrame) altar.PlayNoteInput(NoteId.Mi, this);
                else if (kb.digit3Key.wasPressedThisFrame) altar.PlayNoteInput(NoteId.Sol, this);
                else if (kb.digit4Key.wasPressedThisFrame) altar.PlayNoteInput(NoteId.La, this);
            }
        }

        private void CheckFallOutOfBounds()
        {
            if (transform.position.y < fallRespawnY)
            {
                TakeDamage(1, true);
                if (LifeCells > 0)
                {
                    TeleportAndRestore(_lastSafePos, LifeCells, EnergyCells);
                }
            }
        }

        public void SetNearbyInteractable(IInteractable interactable, string prompt)
        {
            _nearbyInteractable = interactable;
            GameManager.Instance?.SetPrompt(prompt);
        }

        public void ClearNearbyInteractable(IInteractable interactable)
        {
            if (_nearbyInteractable == interactable)
            {
                _nearbyInteractable = null;
                GameManager.Instance?.SetPrompt(string.Empty);
            }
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
            EnergyCells = Mathf.Min(maxEnergyCells, EnergyCells + amount);
            GameManager.Instance?.NotifyStateChanged();
        }

        public void SpendEnergy(int amount)
        {
            EnergyCells = Mathf.Max(0, EnergyCells - amount);
            GameManager.Instance?.NotifyStateChanged();
        }

        public void Heal(int amount)
        {
            LifeCells = Mathf.Min(maxLifeCells, LifeCells + amount);
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.9f, new Color(0.35f, 0.95f, 0.55f), 8, 2.8f, 0.11f);
            GameManager.Instance?.NotifyStateChanged();
        }

        public void RestoreFullVitals()
        {
            LifeCells = maxLifeCells;
            EnergyCells = maxEnergyCells;
            GameManager.Instance?.NotifyStateChanged();
        }

        public void TeleportAndRestore(Vector3 worldPos, int targetLife, int targetEnergy)
        {
            LifeCells = Mathf.Clamp(targetLife, 1, maxLifeCells);
            EnergyCells = Mathf.Clamp(targetEnergy, 0, maxEnergyCells);
            _invulnTimer = 0.75f;
            _isDashing = false;
            _verticalVel = 0f;
            _currentHorizVel = 0f;

            _dashTimer = _jumpBufferTimer = _coyoteTimer = 0f;
            _canDoubleJump = true;
            _wasGrounded = false;
            _nearbyBounceBell = null;
            _nearbyInteractable = null;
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
            transform.position = cleanPos;
            if (_cc != null) _cc.enabled = true;

            GameManager.Instance?.NotifyStateChanged();
        }

        public void TakeDamage(int amount, bool bypassInvuln = false)
        {
            if (!bypassInvuln && _invulnTimer > 0f) return;

            LifeCells = Mathf.Max(0, LifeCells - amount);
            _invulnTimer = invulnDuration;
            ArpeggioMusicManager.Instance?.PlayDissonance();
            OriFollowCamera.Instance?.Shake(0.20f, 0.14f);
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.35f, 0.45f), 10, 4.2f, 0.12f);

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

    internal class TransientSlash : MonoBehaviour
    {
        private Material _mat;
        private float _life;
        private float _max;

        public void Init(Material mat, float life)
        {
            _mat = mat;
            _life = life;
            _max = life;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                if (_mat != null) Destroy(_mat);
                Destroy(gameObject);
                return;
            }
            float t = _life / _max;
            transform.localScale = Vector3.one * Mathf.Lerp(1.25f, 0.85f, t);
        }
    }
}
