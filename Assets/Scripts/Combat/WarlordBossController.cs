using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Shogun Kurokiba — The Silence Warlord (Final Boss, 14 HP, 3.45m 3D model).
    /// Alternates between telegraphed Odachi Shockwave, Violet Orb Volley, and Silence Guard
    /// (shattered by Chord Smash [Q]). Defeating him activates the final Resonance Altar.
    /// </summary>
    public class WarlordBossController : MonoBehaviour
    {
        [Header("Boss Tuning")]
        [SerializeField] private string bossTitle = "Shogun Kurokiba — Silence Warlord";
        [SerializeField] private int maxHp = 14;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float arenaMinX = 112f;
        [SerializeField] private float arenaMaxX = 136f;

        [Header("Visual Links")]
        [SerializeField] private Transform spriteVisualRoot;
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private GameObject silenceShieldVisual;

        public string BossTitle => bossTitle;
        public int CurrentHp => _hp;
        public int MaxHp => maxHp;
        public bool IsActive { get; private set; }
        public bool IsDead { get; private set; }
        public bool HasShield { get; private set; }

        private int _hp;
        private int _attackCycle;
        private float _stateTimer;
        private bool _telegraphing;
        private float _flashTimer;
        private float _strikeLeanTimer;
        private SamuraiCatController _player;
        private Material[][] _matInstances;
        private Color[][] _origColors;

        public void Configure(Renderer[] rends, GameObject shieldVis, float minX, float maxX, Transform visRoot = null)
        {
            bodyRenderers = rends;
            silenceShieldVisual = shieldVis;
            arenaMinX = minX;
            arenaMaxX = maxX;
            spriteVisualRoot = visRoot;
        }

        private void Start()
        {
            _hp = maxHp;
            transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            if (silenceShieldVisual != null) silenceShieldVisual.SetActive(false);

            if (bodyRenderers == null || bodyRenderers.Length == 0)
                bodyRenderers = spriteVisualRoot != null
                    ? spriteVisualRoot.GetComponentsInChildren<Renderer>()
                    : GetComponentsInChildren<Renderer>();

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
            _player = FindAnyObjectByType<SamuraiCatController>();
        }

        public void ActivateBoss()
        {
            if (IsDead) return;
            IsActive = true;
            _stateTimer = 1.4f;
            GameManager.Instance?.NotifyStateChanged();
        }

        private void Update()
        {
            if (!IsActive || IsDead) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            float dt = Time.deltaTime;
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f) RestoreColors();
            }
            if (_strikeLeanTimer > 0f) _strikeLeanTimer -= dt;

            if (_player == null) _player = FindAnyObjectByType<SamuraiCatController>();
            if (_player == null) return;

            float dx = _player.transform.position.x - transform.position.x;
            float sign = dx >= 0f ? 1f : -1f;

            // Smoothly rotate 3D Shogun Kurokiba (+Z local forward) between East (+90 Y) and West (-90 Y)
            Quaternion targetRot = Quaternion.Euler(0f, sign >= 0f ? 90f : -90f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 10f);

            bool stalking = !_telegraphing && Mathf.Abs(dx) > 4.2f;
            if (spriteVisualRoot != null)
            {
                float bob = stalking
                    ? Mathf.Abs(Mathf.Sin(Time.time * 7.5f)) * 0.08f
                    : Mathf.Sin(Time.time * 2.2f) * 0.03f;
                float lean = _telegraphing ? -9f : (_strikeLeanTimer > 0f ? 16f : (stalking ? 6f : 0f));
                spriteVisualRoot.localPosition = new Vector3(0f, bob, 0f);
                spriteVisualRoot.localRotation = Quaternion.Slerp(spriteVisualRoot.localRotation, Quaternion.Euler(lean, 0f, 0f), dt * 12f);
            }

            _stateTimer -= dt;

            if (_telegraphing)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 24f);
                TintBody(Color.Lerp(new Color(0.55f, 0.25f, 0.85f), Color.white, p));
                if (_stateTimer <= 0f)
                {
                    _telegraphing = false;
                    RestoreColors();
                    ExecutePattern(sign);
                }
                return;
            }

            // Stalk slowly toward Samurai Cat
            if (stalking)
            {
                float nx = Mathf.Clamp(transform.position.x + sign * moveSpeed * dt, arenaMinX, arenaMaxX);
                transform.position = new Vector3(nx, transform.position.y, 0f);
            }

            if (_stateTimer <= 0f)
            {
                _telegraphing = true;
                _stateTimer = 0.72f;
            }
        }

        private void ExecutePattern(float sign)
        {
            int pattern = _attackCycle % 3;
            _attackCycle++;
            _strikeLeanTimer = 0.28f;

            if (pattern == 0)
            {
                // Low Odachi Shockwave (jump over!)
                Vector3 spawn = transform.position + Vector3.up * 0.65f + new Vector3(sign * 1.2f, 0f, 0f);
                Projectile.Spawn(spawn, new Vector3(sign, 0f, 0f), 14.5f, 1, false, new Color(0.75f, 0.30f, 1f));
                GameFeelManager.Instance?.SpawnSoundRing(spawn, new Color(0.70f, 0.32f, 1f), 2.5f, 0.35f);
                OriFollowCamera.Instance?.Shake(0.16f, 0.12f);
                _stateTimer = 1.65f;
            }
            else if (pattern == 1)
            {
                // 3-Orb Fan Volley
                Vector3 origin = transform.position + Vector3.up * 1.55f;
                float[] angles = { -16f, 0f, 20f };
                for (int i = 0; i < angles.Length; i++)
                {
                    float rad = angles[i] * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(sign * Mathf.Cos(rad), Mathf.Sin(rad), 0f).normalized;
                    Projectile.Spawn(origin, dir, 11.5f, 1, false, new Color(0.85f, 0.28f, 0.95f));
                }
                _stateTimer = 1.85f;
            }
            else
            {
                // Raise Silence Guard (shatter with Chord Smash [Q]!)
                if (!HasShield)
                {
                    HasShield = true;
                    if (silenceShieldVisual != null) silenceShieldVisual.SetActive(true);
                    GameFeelManager.Instance?.SpawnSoundRing(transform.position + Vector3.up * 1.5f, new Color(0.65f, 0.28f, 0.95f), 3.4f, 0.45f);
                    GameManager.Instance?.NotifyStateChanged();
                }
                _stateTimer = 1.9f;
            }
        }

        public bool TakeDamage(int dmg, bool breaksShield)
        {
            if (!IsActive || IsDead) return false;

            if (HasShield)
            {
                if (breaksShield)
                {
                    HasShield = false;
                    if (silenceShieldVisual != null) silenceShieldVisual.SetActive(false);
                    ArpeggioMusicManager.Instance?.PlayShieldClang();
                    GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.5f, new Color(1f, 0.86f, 0.35f), 20, 6.2f);
                    GameManager.Instance?.ShowSubtleToast("Silence Guard shattered!", 2.0f);
                }
                else
                {
                    ArpeggioMusicManager.Instance?.PlayShieldClang();
                    GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.5f, Color.white, 8, 3.6f, 0.11f);
                    return false;
                }
            }

            _hp = Mathf.Max(0, _hp - dmg);
            _flashTimer = 0.14f;
            TintBody(Color.white * 1.5f);
            ArpeggioMusicManager.Instance?.PlayEnemyHit();
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.5f, new Color(1f, 0.65f, 0.85f), 12, 4.8f);
            GameManager.Instance?.NotifyStateChanged();

            if (_hp <= 0)
            {
                IsDead = true;
                IsActive = false;
                if (silenceShieldVisual != null) silenceShieldVisual.SetActive(false);
                GameFeelManager.Instance?.SpawnSoundRing(transform.position + Vector3.up * 1.4f, new Color(1f, 0.85f, 0.35f), 6.0f, 0.7f);
                GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.5f, new Color(1f, 0.82f, 0.35f), 32, 7.5f, 0.18f);
                OriFollowCamera.Instance?.Shake(0.32f, 0.35f);
                GameManager.Instance?.HandleBossDefeated();
                gameObject.SetActive(false);
            }
            return true;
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
