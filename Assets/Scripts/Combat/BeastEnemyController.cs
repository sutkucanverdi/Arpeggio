using System;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Controls the 4 3D Japanese Beast-Warrior Bandit archetypes:
    /// - LynxRonin: agile katana lunger (3 HP)
    /// - WolfArcher: hooded high-ledge bowman firing glowing arrows (2 HP)
    /// - BoarBrute: iron-armored battle-axe heavy with frontal guard broken by Chord Smash [Q] (4 HP)
    /// - FerretNinja: swift masked twin-kunai shadow striker (2 HP)
    /// </summary>
    public class BeastEnemyController : MonoBehaviour
    {
        [Header("Archetype & Stats")]
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.LynxRonin;
        [SerializeField] private int maxHp = 3;
        [SerializeField] private float detectRange = 13f;
        [SerializeField] private float attackRange = 2.4f;
        [SerializeField] private float moveSpeed = 3.6f;
        [SerializeField] private float telegraphDuration = 0.55f;
        [SerializeField] private float attackCooldown = 1.4f;

        [Header("Visual Links")]
        [SerializeField] private Transform spriteVisualRoot;
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private GameObject guardShieldVisual;
        [SerializeField] private Transform hpFillBar;
        [SerializeField] private GameObject hpBarRoot;

        public bool IsDead { get; private set; }
        public event Action<BeastEnemyController> OnEnemyDefeated;

        private int _hp;
        private bool _hasGuard;
        private float _facing = -1f;
        private float _cdTimer;
        private float _telegraphTimer;
        private bool _isTelegraphing;
        private float _hitFlashTimer;
        private float _attackLeanTimer;
        private float _homeX;
        private Transform _playerT;
        private SamuraiCatController _player;
        private Material[][] _matInstances;
        private Color[][] _origColors;

        public void Configure(EnemyArchetype type, Renderer[] renderers, GameObject shieldVis, GameObject barRoot, Transform barFill, Transform visRoot = null)
        {
            archetype = type;
            bodyRenderers = renderers;
            guardShieldVisual = shieldVis;
            hpBarRoot = barRoot;
            hpFillBar = barFill;
            spriteVisualRoot = visRoot;

            switch (type)
            {
                case EnemyArchetype.LynxRonin:
                    maxHp = 3; moveSpeed = 4.0f; attackRange = 2.4f; telegraphDuration = 0.55f; attackCooldown = 1.35f; break;
                case EnemyArchetype.WolfArcher:
                    maxHp = 2; moveSpeed = 1.6f; attackRange = 12.5f; telegraphDuration = 0.72f; attackCooldown = 2.1f; break;
                case EnemyArchetype.BoarBrute:
                    maxHp = 4; moveSpeed = 2.3f; attackRange = 2.7f; telegraphDuration = 0.75f; attackCooldown = 1.75f; break;
                case EnemyArchetype.FerretNinja:
                    maxHp = 2; moveSpeed = 5.4f; attackRange = 2.3f; telegraphDuration = 0.42f; attackCooldown = 1.05f; break;
            }
        }

        private void Start()
        {
            _hp = maxHp;
            _hasGuard = archetype == EnemyArchetype.BoarBrute;
            _homeX = transform.position.x;
            transform.rotation = Quaternion.Euler(0f, _facing >= 0f ? 90f : -90f, 0f);

            if (guardShieldVisual != null) guardShieldVisual.SetActive(_hasGuard);
            if (hpBarRoot != null) hpBarRoot.SetActive(false);

            if (bodyRenderers == null || bodyRenderers.Length == 0)
                bodyRenderers = spriteVisualRoot != null
                    ? spriteVisualRoot.GetComponentsInChildren<Renderer>()
                    : GetComponentsInChildren<Renderer>();

            CacheMaterials();

            _player = FindAnyObjectByType<SamuraiCatController>();
            if (_player != null) _playerT = _player.transform;
        }

        private void CacheMaterials()
        {
            _matInstances = new Material[bodyRenderers.Length][];
            _origColors = new Color[bodyRenderers.Length][];
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                var r = bodyRenderers[i];
                if (r == null || r is SpriteRenderer) continue;
                var mats = r.materials;
                _matInstances[i] = mats;
                _origColors[i] = new Color[mats.Length];
                for (int s = 0; s < mats.Length; s++)
                {
                    if (mats[s] == null) continue;
                    _origColors[i][s] = mats[s].HasProperty("_BaseColor")
                        ? mats[s].GetColor("_BaseColor")
                        : mats[s].color;
                }
            }
        }

        private void Update()
        {
            if (IsDead) return;
            if (hpBarRoot != null) hpBarRoot.transform.rotation = Quaternion.identity;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            float dt = Time.deltaTime;
            if (_cdTimer > 0f) _cdTimer -= dt;
            if (_attackLeanTimer > 0f) _attackLeanTimer -= dt;
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                if (_hitFlashTimer <= 0f) RestoreColors();
            }

            if (_playerT == null)
            {
                _player = FindAnyObjectByType<SamuraiCatController>();
                if (_player != null) _playerT = _player.transform;
                return;
            }

            float dx = _playerT.position.x - transform.position.x;
            float absDx = Mathf.Abs(dx);
            float absDy = Mathf.Abs(_playerT.position.y - transform.position.y);

            if (absDx > detectRange || absDy > 6.5f) return;

            _facing = dx >= 0f ? 1f : -1f;
            // Smoothly rotate the 3D Beast Warrior (+Z local forward) between East (+90 Y) and West (-90 Y)
            Quaternion targetRot = Quaternion.Euler(0f, _facing >= 0f ? 90f : -90f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 12f);

            bool moving = archetype != EnemyArchetype.WolfArcher && !_isTelegraphing && absDx > attackRange * 0.85f;
            if (spriteVisualRoot != null)
            {
                float bob = moving
                    ? Mathf.Abs(Mathf.Sin(Time.time * 10f + _homeX)) * 0.08f
                    : Mathf.Sin(Time.time * 3.0f + _homeX) * 0.025f;
                float lean = _isTelegraphing ? -10f : (_attackLeanTimer > 0f ? 18f : (moving ? 8f : 0f));
                spriteVisualRoot.localPosition = new Vector3(0f, bob, 0f);
                spriteVisualRoot.localRotation = Quaternion.Slerp(spriteVisualRoot.localRotation, Quaternion.Euler(lean, 0f, 0f), dt * 14f);
            }

            if (_isTelegraphing)
            {
                _telegraphTimer -= dt;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 28f);
                TintBody(Color.Lerp(Color.white, new Color(1f, 0.35f, 0.25f), pulse));
                if (_telegraphTimer <= 0f)
                {
                    _isTelegraphing = false;
                    RestoreColors();
                    ExecuteAttack();
                }
                return;
            }

            if (absDx <= attackRange && _cdTimer <= 0f)
            {
                _isTelegraphing = true;
                _telegraphTimer = telegraphDuration;
                return;
            }

            if (moving)
            {
                float nextX = transform.position.x + _facing * moveSpeed * dt;
                if (Mathf.Abs(nextX - _homeX) < 5.5f)
                {
                    transform.position = new Vector3(nextX, transform.position.y, 0f);
                }
            }
        }

        private void ExecuteAttack()
        {
            _cdTimer = attackCooldown;
            _attackLeanTimer = 0.22f;

            if (archetype == EnemyArchetype.WolfArcher)
            {
                Vector3 spawn = transform.position + Vector3.up * 1.15f + new Vector3(_facing * 0.7f, 0f, 0f);
                Vector3 aimDir = (_playerT.position + Vector3.up * 0.8f - spawn).normalized;
                aimDir.z = 0f;
                Projectile.Spawn(spawn, aimDir.normalized, 13.5f, 1, false, new Color(1f, 0.45f, 0.30f));
                return;
            }

            float lunge = archetype == EnemyArchetype.FerretNinja ? 1.55f : 0.9f;
            float nextX = transform.position.x + _facing * lunge;
            if (Mathf.Abs(nextX - _homeX) < 6.2f)
                transform.position = new Vector3(nextX, transform.position.y, 0f);

            float dist = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.y),
                new Vector2(_playerT.position.x, _playerT.position.y));
            if (dist <= attackRange + 0.65f && _player != null)
            {
                _player.TakeDamage(1);
            }
        }

        public bool TakeDamage(int dmg, Vector3 hitDir, bool breaksShield)
        {
            if (IsDead) return false;

            if (_hasGuard)
            {
                bool hitFromFront = (hitDir.x * _facing) < 0f;
                if (breaksShield)
                {
                    _hasGuard = false;
                    if (guardShieldVisual != null) guardShieldVisual.SetActive(false);
                    ArpeggioMusicManager.Instance?.PlayShieldClang();
                    GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.1f, new Color(1f, 0.85f, 0.35f), 14, 5.2f);
                }
                else if (hitFromFront)
                {
                    ArpeggioMusicManager.Instance?.PlayShieldClang();
                    GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.0f + new Vector3(_facing * 0.6f, 0f, 0f), Color.white, 8, 3.8f, 0.10f);
                    GameManager.Instance?.ShowSubtleToast("Boar Guard! Break with Chord Smash [Q] or flank.", 2.0f);
                    return false;
                }
            }

            _hp -= dmg;
            _hitFlashTimer = 0.14f;
            TintBody(Color.white * 1.5f);
            ArpeggioMusicManager.Instance?.PlayEnemyHit();
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.0f, new Color(1f, 0.72f, 0.45f), 9, 4.2f, 0.11f);

            UpdateHpBar();

            if (_hp <= 0)
            {
                Die();
            }
            return true;
        }

        private void UpdateHpBar()
        {
            if (hpBarRoot != null) hpBarRoot.SetActive(_hp > 0 && _hp < maxHp);
            if (hpFillBar != null)
            {
                float ratio = Mathf.Clamp01((float)_hp / Mathf.Max(1, maxHp));
                hpFillBar.localScale = new Vector3(ratio, 1f, 1f);
            }
        }

        private void Die()
        {
            IsDead = true;
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.0f, new Color(0.95f, 0.68f, 0.78f), 16, 5.0f, 0.14f);
            // Per Group 6 finalized Chapter 11 design: NO random enemy loot drops!
            OnEnemyDefeated?.Invoke(this);
            Destroy(gameObject);
        }

        private void TintBody(Color c)
        {
            if (bodyRenderers == null) return;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] is SpriteRenderer sr) { sr.color = c; continue; }
                if (_matInstances == null || i >= _matInstances.Length || _matInstances[i] == null) continue;
                var mats = _matInstances[i];
                for (int s = 0; s < mats.Length; s++)
                {
                    if (mats[s] == null) continue;
                    if (mats[s].HasProperty("_BaseColor")) mats[s].SetColor("_BaseColor", c);
                    else mats[s].color = c;
                }
            }
        }

        private void RestoreColors()
        {
            if (bodyRenderers == null || _origColors == null) return;
            for (int i = 0; i < bodyRenderers.Length && i < _origColors.Length; i++)
            {
                if (bodyRenderers[i] is SpriteRenderer sr) { sr.color = Color.white; continue; }
                if (_matInstances == null || _matInstances[i] == null || _origColors[i] == null) continue;
                var mats = _matInstances[i];
                for (int s = 0; s < mats.Length && s < _origColors[i].Length; s++)
                {
                    if (mats[s] == null) continue;
                    if (mats[s].HasProperty("_BaseColor")) mats[s].SetColor("_BaseColor", _origColors[i][s]);
                    else mats[s].color = _origColors[i][s];
                }
            }
        }
    }
}
