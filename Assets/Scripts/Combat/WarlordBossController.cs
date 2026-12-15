using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    public enum BossAttackCardType
    {
        QuickSlashLunge, // 3/6 = 50.0% (1 dmg, easy dash/evade)
        SilenceWave,     // 2/6 = 33.3% (1 dmg, jump over!)
        HeavyArmorSlam   // 1/6 = 16.7% (2 dmg; if evaded, Boss is open/staggered!)
    }

    /// <summary>
    /// Guardian of Silence (Final Boss — 12 HP).
    /// Implements Group 6's Chapter 11 Weighted 6-Card Boss Attack Deck (Schell Rule #9):
    /// - 3x Quick Slash Lunge (50.0%, 1 dmg)
    /// - 2x Silence Wave (33.3%, 1 dmg, jump over)
    /// - 1x Heavy Armor Slam (16.7%, 2 dmg; dodging staggers the Boss for a free counter!)
    /// The 6-card deck is NEVER reshuffled until all 6 cards have been drawn.
    /// High Harmony (>=75% in Bamboo Flute Rhythm) shatters the Boss's Silence Armor before the duel starts!
    /// </summary>
    public class WarlordBossController : MonoBehaviour
    {
        [Header("Boss Tuning")]
        [SerializeField] private string bossTitle = "Guardian of Silence";
        [SerializeField] private int maxHp = 12;
        [SerializeField] private float moveSpeed = 3.3f;
        [SerializeField] private float arenaMinX = 2.0f;
        [SerializeField] private float arenaMaxX = 27.0f;

        [Header("Visual Links")]
        [SerializeField] private Transform spriteVisualRoot;
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private GameObject silenceShieldVisual;

        public string BossTitle => bossTitle;
        public int CurrentHp => _hp;
        public int MaxHp => maxHp;
        public bool IsActive { get; private set; }
        public bool IsDead { get; private set; }
        public bool HasShield => _shieldHp > 0;
        public int ShieldHp => _shieldHp;
        public bool IsStaggered => _staggerTimer > 0f;
        public string CurrentDeckStatus { get; private set; } = string.Empty;

        private readonly List<BossAttackCardType> _deck = new List<BossAttackCardType>(6);
        private BossAttackCardType _pendingCard = BossAttackCardType.QuickSlashLunge;

        private int _hp;
        private int _shieldHp;
        private float _stateTimer;
        private float _staggerTimer;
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
            _shieldHp = 0;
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
            RefillAndShuffleDeck();
        }

        private void RefillAndShuffleDeck()
        {
            _deck.Clear();
            // Exact Chapter 11 Weighted 6-Card Deck: 3 Slash (50%), 2 Wave (33.3%), 1 Heavy Slam (16.7%)
            _deck.Add(BossAttackCardType.QuickSlashLunge);
            _deck.Add(BossAttackCardType.QuickSlashLunge);
            _deck.Add(BossAttackCardType.QuickSlashLunge);
            _deck.Add(BossAttackCardType.SilenceWave);
            _deck.Add(BossAttackCardType.SilenceWave);
            _deck.Add(BossAttackCardType.HeavyArmorSlam);

            // Fisher-Yates shuffle
            for (int i = _deck.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var tmp = _deck[i];
                _deck[i] = _deck[j];
                _deck[j] = tmp;
            }
        }

        private BossAttackCardType DrawNextCardFromDeck()
        {
            // Schell Rule #9: Never reshuffle until all 6 cards have been drawn!
            if (_deck.Count == 0)
                RefillAndShuffleDeck();

            int last = _deck.Count - 1;
            var card = _deck[last];
            _deck.RemoveAt(last);
            return card;
        }

        public void ActivateBoss(bool goldHarmonyShatteredArmor = false)
        {
            if (IsDead) return;
            IsActive = true;
            _staggerTimer = 0f;
            _telegraphing = false;
            _stateTimer = 1.25f;
            RefillAndShuffleDeck();

            if (goldHarmonyShatteredArmor)
            {
                _shieldHp = 0;
                if (silenceShieldVisual != null) silenceShieldVisual.SetActive(false);
                GameFeelManager.Instance?.SpawnSoundRing(transform.position + Vector3.up * 1.6f, new Color(1f, 0.86f, 0.30f), 5.0f, 0.55f);
                GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.6f, new Color(1f, 0.88f, 0.38f), 24, 6.2f);
                CurrentDeckStatus = "GOLD HARMONY: Silence Armor Shattered! • 50% Crit Active";
            }
            else
            {
                _shieldHp = 4;
                if (silenceShieldVisual != null) silenceShieldVisual.SetActive(true);
                CurrentDeckStatus = "SILENCE ARMOR (4 HP) — Break with Chord Smash [Q]!";
            }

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

            // Boss staggered/open window after player evades Heavy Armor Slam!
            if (_staggerTimer > 0f)
            {
                _staggerTimer -= dt;
                if (spriteVisualRoot != null)
                {
                    spriteVisualRoot.localRotation = Quaternion.Slerp(spriteVisualRoot.localRotation, Quaternion.Euler(22f, 0f, 0f), dt * 10f);
                }
                if (_staggerTimer <= 0f)
                {
                    RestoreColors();
                    _stateTimer = 0.85f;
                    GameManager.Instance?.NotifyStateChanged();
                }
                return;
            }

            float dx = _player.transform.position.x - transform.position.x;
            float sign = dx >= 0f ? 1f : -1f;

            Quaternion targetRot = Quaternion.Euler(0f, sign >= 0f ? 90f : -90f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 10f);

            bool stalking = !_telegraphing && Mathf.Abs(dx) > 4.0f;
            if (spriteVisualRoot != null)
            {
                float bob = stalking
                    ? Mathf.Abs(Mathf.Sin(Time.time * 7.5f)) * 0.08f
                    : Mathf.Sin(Time.time * 2.2f) * 0.03f;
                float lean = _telegraphing ? -11f : (_strikeLeanTimer > 0f ? 18f : (stalking ? 6f : 0f));
                spriteVisualRoot.localPosition = new Vector3(0f, bob, 0f);
                spriteVisualRoot.localRotation = Quaternion.Slerp(spriteVisualRoot.localRotation, Quaternion.Euler(lean, 0f, 0f), dt * 12f);
            }

            _stateTimer -= dt;

            if (_telegraphing)
            {
                Color teleCol = _pendingCard == BossAttackCardType.HeavyArmorSlam
                    ? new Color(1f, 0.25f, 0.30f)
                    : new Color(0.65f, 0.30f, 0.95f);
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 26f);
                TintBody(Color.Lerp(teleCol, Color.white, p));
                if (_stateTimer <= 0f)
                {
                    _telegraphing = false;
                    RestoreColors();
                    ExecuteDrawnCard(_pendingCard, sign);
                }
                return;
            }

            if (stalking)
            {
                float nx = Mathf.Clamp(transform.position.x + sign * moveSpeed * dt, arenaMinX, arenaMaxX);
                transform.position = new Vector3(nx, transform.position.y, 0f);
            }

            if (_stateTimer <= 0f)
            {
                _pendingCard = DrawNextCardFromDeck();
                _telegraphing = true;
                _stateTimer = _pendingCard == BossAttackCardType.HeavyArmorSlam ? 0.92f : 0.65f;
                CurrentDeckStatus = $"Deck ({_deck.Count}/6 left): {FormatCardName(_pendingCard)}";
                GameManager.Instance?.NotifyStateChanged();
            }
        }

        private void ExecuteDrawnCard(BossAttackCardType card, float sign)
        {
            _strikeLeanTimer = 0.30f;

            if (card == BossAttackCardType.QuickSlashLunge)
            {
                // 3/6 (50%): Fast horizontal katana lunge (1 dmg, easy to dash/evade)
                float lungeX = Mathf.Clamp(transform.position.x + sign * 3.4f, arenaMinX, arenaMaxX);
                transform.position = new Vector3(lungeX, transform.position.y, 0f);
                GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.2f + new Vector3(sign * 1.0f, 0f, 0f), new Color(0.85f, 0.45f, 1f), 10, 4.5f, 0.12f);
                if (_player != null && Mathf.Abs(_player.transform.position.x - transform.position.x) < 2.8f && Mathf.Abs(_player.transform.position.y - transform.position.y) < 2.2f)
                {
                    _player.TakeDamage(1);
                }
                _stateTimer = 1.45f;
            }
            else if (card == BossAttackCardType.SilenceWave)
            {
                // 2/6 (33.3%): Low purple Silence Wave (1 dmg, jump cleanly over!)
                Vector3 spawn = transform.position + Vector3.up * 0.65f + new Vector3(sign * 1.2f, 0f, 0f);
                Projectile.Spawn(spawn, new Vector3(sign, 0f, 0f), 14.5f, 1, false, new Color(0.75f, 0.30f, 1f));
                GameFeelManager.Instance?.SpawnSoundRing(spawn, new Color(0.70f, 0.32f, 1f), 2.8f, 0.38f);
                OriFollowCamera.Instance?.Shake(0.15f, 0.12f);
                _stateTimer = 1.60f;
            }
            else
            {
                // 1/6 (16.7%): Heavy Armor Slam (2 dmg; if evaded, Boss is open/staggered!)
                Vector3 slamPos = transform.position + new Vector3(sign * 2.2f, 0.25f, 0f);
                GameFeelManager.Instance?.SpawnSoundRing(slamPos, new Color(1f, 0.30f, 0.35f), 4.6f, 0.45f);
                GameFeelManager.Instance?.SpawnSparkBurst(slamPos, new Color(1f, 0.40f, 0.32f), 20, 6.4f, 0.15f);
                OriFollowCamera.Instance?.Shake(0.28f, 0.24f);

                bool hitPlayer = false;
                if (_player != null && Mathf.Abs(_player.transform.position.x - slamPos.x) < 3.1f && Mathf.Abs(_player.transform.position.y - transform.position.y) < 2.0f)
                {
                    _player.TakeDamage(2);
                    hitPlayer = true;
                }

                if (!hitPlayer)
                {
                    // Player evaded Heavy Armor Slam -> Boss left wide open for 2.2s!
                    _staggerTimer = 2.2f;
                    TintBody(new Color(1f, 0.85f, 0.45f));
                    CurrentDeckStatus = "HEAVY SLAM EVADED — BOSS OPEN! COUNTER NOW!";
                    GameManager.Instance?.ShowSubtleToast("Heavy Armor Slam evaded — Guardian of Silence is wide open!", 2.0f);
                    GameManager.Instance?.NotifyStateChanged();
                }
                else
                {
                    _stateTimer = 1.85f;
                }
            }
        }

        public bool TakeDamage(int dmg, bool breaksShield)
        {
            if (!IsActive || IsDead) return false;

            if (_shieldHp > 0)
            {
                if (breaksShield)
                {
                    _shieldHp = Mathf.Max(0, _shieldHp - 2);
                    ArpeggioMusicManager.Instance?.PlayShieldClang();
                    GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.5f, new Color(1f, 0.86f, 0.35f), 20, 6.2f);
                    if (_shieldHp <= 0)
                    {
                        if (silenceShieldVisual != null) silenceShieldVisual.SetActive(false);
                        GameManager.Instance?.ShowSubtleToast("Silence Armor shattered!", 2.2f);
                        CurrentDeckStatus = "Silence Armor Broken!";
                    }
                    else
                    {
                        GameManager.Instance?.ShowSubtleToast($"Silence Armor cracked ({_shieldHp} Shield left) — Hit with Chord Smash [Q]!", 2.0f);
                        CurrentDeckStatus = $"SILENCE ARMOR ({_shieldHp} HP) — Chord Smash [Q]!";
                    }
                    GameManager.Instance?.NotifyStateChanged();
                    return true;
                }
                else
                {
                    ArpeggioMusicManager.Instance?.PlayShieldClang();
                    GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.5f, Color.white, 8, 3.6f, 0.11f);
                    GameManager.Instance?.ShowSubtleToast("Silence Armor blocks blades! Break it with Chord Smash [Q]!", 1.8f);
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

        private static string FormatCardName(BossAttackCardType c)
        {
            switch (c)
            {
                case BossAttackCardType.QuickSlashLunge: return "Quick Slash Lunge (50%)";
                case BossAttackCardType.SilenceWave: return "Silence Wave (33.3% — Jump!)";
                case BossAttackCardType.HeavyArmorSlam: return "HEAVY ARMOR SLAM (16.7% — 2 DMG!)";
                default: return c.ToString();
            }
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
                if (_matInstances == null || i >= _matInstances.Length || _matInstances[i] == null || _origColors[i] == null) continue;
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
