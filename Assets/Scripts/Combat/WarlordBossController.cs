using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Arpeggio
{
    public enum BossAttackCardType
    {
        QuickSlashLunge, SilenceWave, HeavyArmorSlam,          // first movement
        TwinSlash, FallingNotes, WavePair, LeapSlam            // second movement
    }

    /// <summary>
    /// Guardian of Silence, a duel in two movements.
    /// Both draw from a weighted deck of six cards that is never reshuffled before it is empty (Schell, Rule #9):
    ///   first  : 3 Quick Slash, 2 Silence Wave, 1 Heavy Slam
    ///   second : 2 Twin Slash, 2 Falling Notes, 1 Wave Pair, 1 Leap Slam
    /// A wave is followed by a cut when the cat stands close, and whoever only hammers on him is pushed away.
    /// Every blow shows its hit area on the ground first (DangerMark) and lands on the beat of the duel music.
    /// At half life he swallows the music. The five voices the cat carried home answer, and the song returns a semitone higher.
    /// </summary>
    public class WarlordBossController : MonoBehaviour
    {
        [Header("Boss Tuning")]
        [SerializeField] private string bossTitle = "Guardian of Silence";
        [SerializeField] private int maxHp = 160;
        [SerializeField] private float moveSpeed = 3.7f;
        [SerializeField] private float arenaMinX = -1.0f;
        [SerializeField] private float arenaMaxX = 29.5f;

        [Header("Visual Links")]
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private GameObject silenceShieldVisual;
        [SerializeField] private Light aura;
        [SerializeField] private Mesh noteMesh, waveMesh;

        public string BossTitle => bossTitle;
        public int CurrentHp => _hp;
        public int MaxHp => maxHp;
        public bool IsActive { get; private set; }
        public bool IsDead { get; private set; }
        public bool HasShield => _shieldHp > 0;
        public int ShieldHp => _shieldHp;
        /// <summary>Down on one knee: every blow counts double.</summary>
        public bool IsStaggered { get; private set; }
        public bool SecondMovement { get; private set; }
        public bool IsChanging { get; private set; }
        public string CurrentDeckStatus { get; private set; } = string.Empty;
        public static float FloorY { get; private set; }

        private static readonly Color Violet = new Color(0.60f, 0.12f, 0.98f), Red = new Color(0.98f, 0.10f, 0.16f), Ice = new Color(0.10f, 0.56f, 1f), Gold = new Color(1f, 0.84f, 0.36f);
        private readonly List<BossAttackCardType> _deck = new List<BossAttackCardType>(6);
        private readonly Stack<IEnumerator> _run = new Stack<IEnumerator>();
        private readonly List<IEnumerator> _side = new List<IEnumerator>();
        private readonly List<DangerMark> _marks = new List<DangerMark>();
        private readonly List<GameObject> _notes = new List<GameObject>();

        private int _hp, _shieldHp;
        private float _flashTimer, _windup, _kneel, _playerX, _playerVx, _embers;
        private float _auraBase;
        private SamuraiCatController _player;
        private CharacterMotion _motion;
        private Material[][] _mats;
        private Color[][] _origColors;
        private Color _tint; private float _tintAmount;
        private float _quiet; // 1 = the world has lost its color

        public void Configure(Renderer[] rends, GameObject shieldVis, float minX, float maxX, Light auraLight, Mesh note, Mesh wave)
        {
            bodyRenderers = rends; silenceShieldVisual = shieldVis; arenaMinX = minX; arenaMaxX = maxX; aura = auraLight; noteMesh = note; waveMesh = wave;
        }

        private void Start()
        {
            _motion = GetComponent<CharacterMotion>();
            _hp = maxHp; _shieldHp = 0;
            transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            // The cat may slip past him; only his blows hurt.
            if (TryGetComponent<Collider>(out var body)) body.isTrigger = true;
            if (silenceShieldVisual != null) silenceShieldVisual.SetActive(false);
            if (aura != null) _auraBase = aura.intensity;
            FloorY = transform.position.y;

            _mats = new Material[bodyRenderers.Length][]; _origColors = new Color[bodyRenderers.Length][];
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] == null || silenceShieldVisual != null && bodyRenderers[i].transform == silenceShieldVisual.transform) continue;
                _mats[i] = bodyRenderers[i].materials; _origColors[i] = new Color[_mats[i].Length];
                for (int s = 0; s < _mats[i].Length; s++) _origColors[i][s] = _mats[i][s].HasProperty("_BaseColor") ? _mats[i][s].GetColor("_BaseColor") : Color.white;
            }
            _player = FindAnyObjectByType<SamuraiCatController>();
        }

        private void OnDestroy() { if (_quiet > 0f) Hush.Clear(); }

        /// <summary>The same wave as in the films: gray spreads from him, color comes back from the cat.</summary>
        private void Wave(bool gray, Vector3 from, float radius) { Hush.Center = from; Hush.Inside = gray; Hush.Gray = 1f; Hush.Edge = 1f; Hush.Softness = 1.6f; Hush.Radius = radius; Hush.Apply(); }

        // ==================== DECK ====================
        private BossAttackCardType Draw()
        {
            if (_deck.Count == 0)
            {
                _deck.AddRange(SecondMovement
                    ? new[] { BossAttackCardType.TwinSlash, BossAttackCardType.TwinSlash, BossAttackCardType.FallingNotes, BossAttackCardType.FallingNotes, BossAttackCardType.WavePair, BossAttackCardType.LeapSlam }
                    : new[] { BossAttackCardType.QuickSlashLunge, BossAttackCardType.QuickSlashLunge, BossAttackCardType.QuickSlashLunge, BossAttackCardType.SilenceWave, BossAttackCardType.SilenceWave, BossAttackCardType.HeavyArmorSlam });
                for (int i = _deck.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (_deck[i], _deck[j]) = (_deck[j], _deck[i]); }
            }
            var card = _deck[_deck.Count - 1]; _deck.RemoveAt(_deck.Count - 1); return card;
        }

        private static string Advice(BossAttackCardType c)
        {
            switch (c)
            {
                case BossAttackCardType.QuickSlashLunge: return "*Quick Slash*   Leave the light, or raise the hat with [F]";
                case BossAttackCardType.SilenceWave: return "*Silence Wave*   Jump over it, or slash it back with [J]";
                case BossAttackCardType.HeavyArmorSlam: return "*Heavy Slam*   Get clear, or raise the hat [F] at the last moment";
                case BossAttackCardType.TwinSlash: return "*Twin Slash*   He comes back on the next beat";
                case BossAttackCardType.FallingNotes: return "*Falling Notes*   Keep moving. He cannot guard now";
                case BossAttackCardType.WavePair: return "*Two Waves*   Slash them back with [J]";
                default: return "*Leap*   Get clear. If he misses, he is wide open";
            }
        }

        private string _advice = ""; private float _sayFor;
        private void Say(string s, float seconds = 0f) { CurrentDeckStatus = s; _sayFor = seconds; GameManager.Instance?.NotifyStateChanged(); }

        // ==================== RUNNING ====================
        public void ActivateBoss(bool goldHarmonyShatteredArmor = false)
        {
            if (IsDead) return;
            IsActive = true; _deck.Clear(); SetArmor(goldHarmonyShatteredArmor ? 0 : 4);
            if (goldHarmonyShatteredArmor)
            {
                GameFeelManager.Instance?.SpawnSoundRing(transform.position + Vector3.up * 1.6f, Gold, 5.0f, 0.55f);
                GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 1.6f, Gold, 24, 6.2f);
            }
            if (ArpeggioSession.ReachedSecondMovement) { SecondMovement = true; _hp = maxHp / 2; SetArmor(4); ArpeggioMusicManager.Instance?.RaiseDuel(); }
            if (DemoTour.On && DemoTour.BossHp > 0) _hp = Mathf.Min(_hp, DemoTour.BossHp); // in the short demo a second try goes on where the first one ended
            Say(HasShield ? ArmorLine : "Your song broke his *Silence Armor*");
            Begin(Fight(1.6f));
        }

        private const string ArmorLine = "*Silence Armor*   Only a Chord Smash [Q] or a returned wave breaks it";

        private void SetArmor(int hp)
        {
            var gm = GameManager.Instance; if (gm != null && !gm.IsAbilityUnlocked(AbilityType.ChordSmash)) hp = 0; // never armor that nobody can break
            _shieldHp = hp; if (silenceShieldVisual != null) silenceShieldVisual.SetActive(hp > 0);
        }

        private void Begin(IEnumerator what) { _run.Clear(); _run.Push(what); }

        private void Update()
        {
            float dt = Time.deltaTime;
            Paint(dt);
            if (!IsActive || IsDead || GameManager.Instance != null && !GameManager.Instance.IsGameplayActive || dt <= 0f) return;
            if (_player == null) { _player = FindAnyObjectByType<SamuraiCatController>(); if (_player == null) return; }

            if (_sayFor > 0f && (_sayFor -= dt) <= 0f) Say(HasShield ? ArmorLine : _advice);
            float px = _player.transform.position.x; _playerVx = Mathf.Lerp(_playerVx, (px - _playerX) / dt, 1f - Mathf.Exp(-8f * dt)); _playerX = px;
            for (int i = _side.Count - 1; i >= 0; i--) if (!_side[i].MoveNext()) _side.RemoveAt(i);
            while (_run.Count > 0)
            {
                var top = _run.Peek(); if (!top.MoveNext()) { if (_run.Count > 0 && _run.Peek() == top) _run.Pop(); continue; }
                if (top.Current is IEnumerator inner) { _run.Push(inner); continue; }
                break;
            }

            if (_motion != null) { _motion.Windup = _windup; _motion.kneel = Mathf.MoveTowards(_motion.kneel, _kneel, dt * 5f); }
            if (SecondMovement && !IsChanging && (_embers -= dt) <= 0f)
            {
                _embers = 0.22f; GameFeelManager.Instance?.SpawnSparkBurst(transform.position + new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.4f, 2.8f), -0.5f), new Color(1f, 0.32f, 0.72f), 1, 2.2f, 0.12f);
            }
        }

        /// <summary>Nobody stands inside him: the cat steps out, and at the end of the ground he makes room himself.</summary>
        private void LateUpdate()
        {
            float dt = Time.deltaTime; if (!IsActive || IsDead || IsChanging || dt <= 0f || _player == null || GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;
            Vector3 cat = _player.transform.position; if (Mathf.Abs(cat.y - transform.position.y) > 2.2f) return;
            _player.StepClear(X, Room, dt); float left = Room - Mathf.Abs(_player.transform.position.x - X);
            if (left > 0.15f && (cat.x < arenaMinX + 0.6f || cat.x > arenaMaxX - 0.6f)) Place(X - Side * Mathf.Min(left, 4f * dt), Mathf.Max(0f, transform.position.y - DangerMark.Ground(X, FloorY)));
        }
        private const float Room = 1.45f;

        private static IEnumerator For(float seconds, Action<float> tick = null)
        {
            for (float t = 0f; t < seconds;) { t += Time.deltaTime; tick?.Invoke(Mathf.Clamp01(t / seconds)); yield return null; }
        }

        /// <summary>At least this long, and then until the music's next beat.</summary>
        private static float Beat(float atLeast, bool half = true) => ArpeggioMusicManager.Instance != null ? ArpeggioMusicManager.Instance.UntilBeat(atLeast, half) : atLeast;

        private float X => transform.position.x;
        private void Place(float x, float lift = 0f) { x = Mathf.Clamp(x, arenaMinX, arenaMaxX); transform.position = new Vector3(x, DangerMark.Ground(x, FloorY) + lift, 0f); }
        private float Side => _player.transform.position.x >= X ? 1f : -1f;
        private void Face(float side, float speed = 12f) => transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, side > 0f ? 90f : -90f, 0f), Time.deltaTime * speed);

        private DangerMark Mark(float a, float b, int dir, Color c, float height = 0.60f) { _marks.RemoveAll(m => m == null); var mark = DangerMark.Show(a, b, dir, c, height); _marks.Add(mark); return mark; }

        private Guard _met; private bool _thrown; private int _hidden; // how the last blow was met, and how often the cat only hid behind the hat
        private bool Hit(DangerMark m, int damage, float height, bool front = false)
        {
            _met = Guard.None; if (_player == null || !m.Covers(_player.transform.position.x) || _player.transform.position.y - DangerMark.Ground(_player.transform.position.x, FloorY) > height) return false;
            if (front) _met = _player.Meet(X, damage > 1); if (_met == Guard.Held) _hidden++; else if (_met == Guard.None) _player.TakeDamage(damage); return true;
        }

        // ==================== THE DUEL ====================
        private IEnumerator Fight(float first)
        {
            yield return Rest(first);
            while (true)
            {
                var card = Draw(); if (_hidden >= 2) card = SecondMovement ? BossAttackCardType.LeapSlam : BossAttackCardType.HeavyArmorSlam; _hidden = 0; _advice = Advice(card); if (!HasShield) Say(_advice);
                switch (card)
                {
                    case BossAttackCardType.QuickSlashLunge: yield return Slash(0.60f); if (!_thrown && _slashes++ % 2 == 1 && Close(6f)) yield return Slash(0.54f); break;
                    case BossAttackCardType.SilenceWave: yield return Waves(1); if (Close(4.5f)) yield return Slash(0.56f); break;
                    case BossAttackCardType.HeavyArmorSlam: yield return Slam(); break;
                    case BossAttackCardType.TwinSlash: yield return Slash(0.56f); if (!_thrown) yield return Slash(0.46f); if (!_thrown && _slashes++ % 2 == 1 && Close(6f)) yield return Slash(0.46f); break;
                    case BossAttackCardType.FallingNotes: yield return Notes(); break;
                    case BossAttackCardType.WavePair: yield return Waves(2); break;
                    default: yield return Leap(); break;
                }
                yield return Rest(SecondMovement ? 0.60f : 0.85f);
            }
        }

        private int _slashes, _pressed; private float _pressedAt, _pushAt;
        private bool Close(float reach) => Mathf.Abs(_player.transform.position.x - X) < reach;

        /// <summary>He was hammered on for too long: the ground around him lights up, and whoever stays is thrown back.</summary>
        private IEnumerator Push()
        {
            _pressed = 0; _pushAt = Time.time + 7f; float side = Side, c = X; var mark = Mark(c - 2.9f, c + 2.9f, 0, Violet, 0.60f); if (!HasShield) Say("*Breath of Silence*   Step back!", 1.6f); yield return Draw(Beat(0.56f), side, mark, Violet);
            Vector3 at = transform.position + Vector3.up * 1.2f; _motion?.Strike(2, 0.36f); GameFeelManager.Instance?.SpawnSoundRing(at, Violet, 6.2f, 0.40f); GameFeelManager.Instance?.Dust(transform.position, 0f, 16, 1.0f, 5.4f); ArpeggioMusicManager.Instance?.PlayHush(0.5f); OriFollowCamera.Instance?.Shake(0.18f, 0.18f);
            Hit(mark, 1, 2.4f, true); yield return For(0.20f);
        }

        private IEnumerator Rest(float seconds)
        {
            float speed = moveSpeed * (SecondMovement ? 1.35f : 1f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (_pressed >= 6 && Time.time > _pushAt) { yield return Push(); continue; }
                Face(Side); if (Mathf.Abs(_player.transform.position.x - X) > 3.6f) Place(X + Side * speed * Time.deltaTime); yield return null;
            }
        }

        private IEnumerator Draw(float seconds, float side, DangerMark mark, Color tint)
        {
            yield return For(seconds, u => { Face(side, 20f); mark.Fill(u); _windup = Mathf.Clamp01(u * 1.5f); _tint = tint; _tintAmount = u * 0.55f; });
            _windup = 0f; _tintAmount = 0f; mark.Strike();
        }

        private IEnumerator Slash(float atLeast)
        {
            float side = Side, from = X, to = Mathf.Clamp(from + side * 3.6f, arenaMinX, arenaMaxX);
            var mark = Mark(from - side * 0.5f, to + side * 2.5f, (int)side, Violet); yield return Draw(Beat(atLeast), side, mark, Violet);
            _motion?.Strike(1, 0.36f); ArpeggioMusicManager.Instance?.PlayRaiderSwing(0); SlashArc.Show(transform.position + new Vector3(side * 2.2f, 1.5f, 0f), side, 2.9f, Violet, 0.28f, true, -8f, 0.72f, 0.46f); GameFeelManager.Instance?.Dust(transform.position, -side, 8, 0.8f, 3.4f); OriFollowCamera.Instance?.Shake(0.10f, 0.10f);
            Hit(mark, 1, 1.7f, true); _thrown = _met == Guard.Perfect; // only on the beat, when the light is full
            if (_thrown) { yield return Open(1.15f); yield break; } if (_met == Guard.Held) to = from + side * Mathf.Clamp(Mathf.Abs(_player.transform.position.x - from) - 1.7f, 0f, 3.6f); // the hat stops him
            yield return For(0.12f, u => Place(Mathf.Lerp(from, to, u)));
        }

        private IEnumerator Waves(int count)
        {
            float side = Side;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) side = Side;
                var mark = Mark(X + side * 1.0f, side > 0f ? arenaMaxX + 2f : arenaMinX - 2f, (int)side, Ice, 0.30f); yield return Draw(Beat(i == 0 ? 0.64f : 0.46f), side, mark, Ice);
                _motion?.Strike(0, 0.34f); Vector3 at = transform.position + new Vector3(side * 0.6f, 0.85f, 0f);
                Projectile.SpawnWave(at, side, 14f, Ice, waveMesh); GameFeelManager.Instance?.SpawnSoundRing(at, Ice, 2.8f, 0.38f); ArpeggioMusicManager.Instance?.PlayHush(0.35f); OriFollowCamera.Instance?.Shake(0.12f, 0.12f);
                yield return For(0.16f);
            }
            yield return For(0.45f);
        }

        private IEnumerator Slam()
        {
            float side = Side, c = X + side * 2.3f; var mark = Mark(c - 3.1f, c + 3.1f, 0, Red, 0.85f); yield return Draw(Beat(0.88f), side, mark, Red);
            _motion?.Strike(2, 0.48f); yield return Land(mark, c);
        }

        private IEnumerator Leap()
        {
            float side = Side, from = X, to = Mathf.Clamp(_player.transform.position.x + Mathf.Clamp(_playerVx * 0.25f, -2f, 2f), arenaMinX, arenaMaxX), wait = Beat(1.10f), air = 0.52f;
            var mark = Mark(to - 3.3f, to + 3.3f, 0, Red, 0.85f);
            yield return For(wait, u =>
            {
                float t = u * wait; Face(side, 20f); mark.Fill(u); _tint = Red; _tintAmount = u * 0.55f; float k = Mathf.Clamp01((t - (wait - air)) / air); _windup = k > 0f ? 1f : Mathf.Clamp01(u * 2f); _kneel = k > 0f ? 0f : 0.45f;
                if (k > 0f) Place(Mathf.Lerp(from, to, k), Mathf.Sin(k * Mathf.PI) * 5.2f);
            });
            _windup = 0f; _tintAmount = 0f; Place(to); mark.Strike(); _motion?.Strike(2, 0.42f); yield return Land(mark, to);
        }

        private IEnumerator Land(DangerMark mark, float x)
        {
            Vector3 at = new Vector3(x, DangerMark.Ground(x, FloorY) + 0.3f, 0f);
            GameFeelManager.Instance?.SpawnSoundRing(at, Red, 4.6f, 0.45f); GameFeelManager.Instance?.SpawnSparkBurst(at, new Color(1f, 0.44f, 0.32f), 22, 6.8f, 0.15f); GameFeelManager.Instance?.Dust(at, 0f, 20, 1.2f, 6f); ArpeggioMusicManager.Instance?.PlaySlam(); OriFollowCamera.Instance?.Shake(0.30f, 0.26f);
            if (Hit(mark, 2, 1.9f, true) && _met != Guard.Perfect) { yield return For(0.9f); yield break; }
            yield return Open(SecondMovement ? 1.8f : 2.1f);
        }

        /// <summary>He missed, or was met by the hat at the right moment: on one knee, and wide open.</summary>
        private IEnumerator Open(float seconds)
        {
            IsStaggered = true; _kneel = 1f; if (!HasShield) Say("*He is wide open!*   Every blow counts double");
            yield return For(seconds, u => { _tint = Gold; _tintAmount = 0.30f + 0.12f * Mathf.Sin(u * 26f); });
            IsStaggered = false; _kneel = 0f; _tintAmount = 0f; yield return For(0.35f);
        }

        /// <summary>Dark notes fall where the cat is heading, one every half beat.</summary>
        private IEnumerator Notes()
        {
            if (_motion != null) _motion.act = CharacterMotion.Act.Reach; yield return For(0.35f, u => Face(Side));
            float fall = Beat(1.10f), step = ArpeggioMusicManager.Instance != null ? ArpeggioMusicManager.Instance.Beat : 0.7f;
            for (int i = 0; i < 6; i++)
            {
                float x = _player.transform.position.x + (i == 0 ? 0f : Mathf.Clamp(_playerVx * 0.45f, -3.4f, 3.4f)); _side.Add(FallingNote(Mathf.Clamp(x, arenaMinX - 1.5f, arenaMaxX + 1.5f), fall, i));
                if (i < 5) yield return For(step, u => { _tint = Violet; _tintAmount = 0.25f; });
            }
            yield return For(fall + 0.15f); Drop();
        }

        private void Drop() { if (_motion != null) _motion.act = CharacterMotion.Act.None; _tintAmount = 0f; _windup = 0f; }

        private IEnumerator FallingNote(float x, float fall, int index)
        {
            float y = DangerMark.Ground(x, FloorY); var mark = Mark(x - 1.55f, x + 1.55f, 0, Violet);
            var go = new GameObject("DarkNote"); _notes.Add(go); go.transform.localScale = Vector3.one * 1.5f; go.AddComponent<MeshFilter>().sharedMesh = noteMesh; var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default")); mat.SetColor("_BaseColor", new Color(0.40f, 0.10f, 0.86f) * 1.25f); mr.sharedMaterial = mat;
            for (float t = 0f; t < fall; t += Time.deltaTime)
            {
                float u = t / fall; mark.Fill(u); go.transform.position = new Vector3(x, y + 0.4f + 8.2f * (1f - u * u), 0f); go.transform.rotation = Quaternion.Euler(0f, t * 260f, 0f); yield return null;
            }
            mark.Strike(); Vector3 at = new Vector3(x, y + 0.5f, 0f); GameFeelManager.Instance?.SpawnSparkBurst(at, Violet, 12, 5f, 0.13f); GameFeelManager.Instance?.SpawnSoundRing(at, Violet, 1.7f, 0.3f); OriFollowCamera.Instance?.Shake(0.09f, 0.08f);
            ArpeggioMusicManager.Instance?.PlayTick(index); Hit(mark, 1, 1.8f); Destroy(mat); Destroy(go);
        }

        // ==================== SECOND MOVEMENT ====================
        private void ClearAttacks()
        {
            foreach (var m in _marks) if (m != null) m.Dismiss(); _marks.Clear(); foreach (var n in _notes) if (n != null) Destroy(n); _notes.Clear(); _side.Clear(); Projectile.ClearHostile();
            IsStaggered = false; _kneel = 0f; Drop();
        }

        /// <summary>The short demo walks past the rest of the duel: nothing of a blow that had begun stays behind, and the colors come back.</summary>
        public void StepAside() { ClearAttacks(); _run.Clear(); IsChanging = false; _quiet = 0f; Hush.Clear(); IsActive = false; gameObject.SetActive(false); }

        private IEnumerator TakeTheMusic()
        {
            var music = ArpeggioMusicManager.Instance; var feel = GameFeelManager.Instance; _deck.Clear(); Place(X);
            Say(""); _kneel = 1f; music?.HushDuel(); music?.PlayHush(1.2f); feel?.HitStop(0.12f); OriFollowCamera.Instance?.Shake(0.3f, 0.4f);
            for (int i = 0; i < 3; i++) { feel?.SpawnSoundRing(transform.position + Vector3.up * 1.6f, new Color(0.35f, 0.32f, 0.5f), 14f - i * 3f, 0.9f); yield return For(0.18f); }
            GameManager.Instance?.ShowTitle("SILENCE", "The Guardian swallows the last sound."); Vector3 heart = transform.position + Vector3.up * 1.5f; _quiet = 1f; yield return For(2.3f, u => { Face(Side); Wave(true, heart, 48f * u * u); });

            // Five voices came all this way with the cat. Now they answer.
            NoteId[] voices = { NoteId.Do, NoteId.Re, NoteId.Mi, NoteId.Sol, NoteId.La }; float half = 0.375f;
            for (int i = 0; i < 5; i++)
            {
                music?.PlayNoteTone(voices[i], 1.15f); Vector3 at = _player.transform.position + Vector3.up * 1.1f; feel?.SpawnSoundRing(at, Gold, 1.6f + i * 0.9f, 0.6f); feel?.SpawnSparkBurst(at, Gold, 6 + i * 2, 4f + i * 0.6f, 0.12f);
                _player.GainEnergy(1); if (i % 2 == 0) _player.Heal(1); float r0 = i * 1.8f, r1 = (i + 1) * 1.8f; yield return For(half, u => { Face(Side); Wave(false, _player.transform.position + Vector3.up, Mathf.Lerp(r0, r1, 1f - (1f - u) * (1f - u))); });
            }
            Vector3 song = _player.transform.position + Vector3.up; _side.Add(For(0.9f, u => { Wave(false, song, 9f + 45f * u * u); if (u >= 1f) { _quiet = 0f; Hush.Clear(); } }));
            _kneel = 0f; SecondMovement = true; ArpeggioSession.ReachedSecondMovement = true; SetArmor(4); music?.RaiseDuel(); music?.PlayChordSmash(); feel?.SpawnSoundRing(transform.position + Vector3.up * 1.6f, new Color(1f, 0.30f, 0.66f), 9f, 0.7f); feel?.SpawnSparkBurst(transform.position + Vector3.up * 1.6f, new Color(1f, 0.32f, 0.70f), 34, 8f, 0.17f); OriFollowCamera.Instance?.Shake(0.34f, 0.4f);
            if (_motion != null) _motion.act = CharacterMotion.Act.Reach; Say(HasShield ? ArmorLine : "The voices are with you"); yield return For(0.8f, u => Face(Side)); Drop(); IsChanging = false;
            yield return Fight(0.7f);
        }

        // ==================== TAKING DAMAGE ====================
        /// <summary>breaksShield: Chord Smash and returned waves, two points of armor each.</summary>
        public bool TakeDamage(int dmg, bool breaksShield)
        {
            if (!IsActive || IsDead) return false; var music = ArpeggioMusicManager.Instance; var feel = GameFeelManager.Instance; Vector3 chest = transform.position + Vector3.up * 1.5f;
            if (IsChanging) { music?.PlayShieldClang(); feel?.SpawnSparkBurst(chest, Color.white, 6, 3.4f, 0.10f); return false; }
            if (_shieldHp > 0)
            {
                music?.PlayShieldClang(); if (!breaksShield) { feel?.SpawnSparkBurst(chest, Color.white, 8, 3.6f, 0.11f); Say(ArmorLine); return false; }
                SetArmor(Mathf.Max(0, _shieldHp - 2)); music?.PlayGuardBreak(); feel?.SpawnSparkBurst(chest, Gold, 20, 6.2f); if (HasShield) Say("*Silence Armor* is cracked   Once more!", 1.8f); else { feel?.SpawnSoundRing(chest, Gold, 5f, 0.5f); Say("*Silence Armor* is broken!", 1.4f); }
                return true;
            }

            int half = maxHp / 2; _hp = Mathf.Max(SecondMovement ? 0 : half, _hp - dmg * (IsStaggered ? 2 : 1));
            if (!IsStaggered) { _pressed = Time.time - _pressedAt < 1.6f ? _pressed + 1 : 1; _pressedAt = Time.time; }
            _motion?.Hurt(); _flashTimer = 0.10f; { float from = _player != null && _player.transform.position.x > X ? -1f : 1f; music?.PlayEnemyHit(IsStaggered || dmg >= 3); feel?.Hit(chest - Vector3.right * from * 0.8f, from, IsStaggered ? Gold : new Color(1f, 0.65f, 0.85f), IsStaggered || dmg >= 3); feel?.Petals(chest, 4, 3.4f, from); } GameManager.Instance?.NotifyStateChanged();
            if (!SecondMovement && _hp <= half) { IsChanging = true; ClearAttacks(); Begin(TakeTheMusic()); } // also when a second try in the short demo begins at exactly half
            else if (_hp <= 0) StartCoroutine(Fall());
            return true;
        }

        private IEnumerator Fall()
        {
            IsDead = true; ClearAttacks(); _run.Clear(); var feel = GameFeelManager.Instance; Vector3 chest = transform.position + Vector3.up * 1.4f; if (silenceShieldVisual != null) silenceShieldVisual.SetActive(false);
            GameManager.Instance?.NotifyStateChanged(); feel?.SlowMotion(0.22f, 1.5f); feel?.SpawnSoundRing(chest, Gold, 8.0f, 0.7f); feel?.SpawnSparkBurst(chest, Gold, 36, 8f, 0.18f); OriFollowCamera.Instance?.Shake(0.34f, 0.3f); ArpeggioMusicManager.Instance?.PlayGateUnseal();
            for (float t = 0f; t < 1.7f;)
            {
                float dt = GameManager.Instance != null && !GameManager.Instance.IsGameplayActive ? 0f : Time.unscaledDeltaTime; t += dt; // the last film never begins under a pause menu
                if (_motion != null) _motion.kneel = Mathf.MoveTowards(_motion.kneel, 1f, dt * 1.6f); yield return null;
            }
            IsActive = false; GameManager.Instance?.HandleBossDefeated(); gameObject.SetActive(false);
        }

        // ==================== LOOKS ====================
        private void Paint(float dt)
        {
            _flashTimer -= dt; Color add = _flashTimer > 0f ? Color.white * 1.6f : _tint; float k = _flashTimer > 0f ? 0.85f : _tintAmount;
            if (_flashTimer <= 0f && _tintAmount <= 0f && SecondMovement && !IsDead) { add = new Color(1f, 0.30f, 0.62f); k = 0.16f + 0.05f * Mathf.Sin(Time.time * 3f); }
            for (int i = 0; i < _mats.Length; i++) if (_mats[i] != null) for (int s = 0; s < _mats[i].Length; s++) if (_mats[i][s] != null && _mats[i][s].HasProperty("_BaseColor")) _mats[i][s].SetColor("_BaseColor", Color.Lerp(_origColors[i][s], add, k));
            if (aura != null) { aura.color = Color.Lerp(aura.color, SecondMovement ? new Color(1f, 0.26f, 0.58f) : new Color(0.76f, 0.42f, 1f), dt * 3f); aura.intensity = _auraBase * (SecondMovement ? 2.1f : 1f) * (1f - _quiet * 0.7f); }
        }
    }
}
