using UnityEngine;

namespace Arpeggio
{
    /// <summary>What became of a blow that met the cat.</summary>
    public enum Guard { None, Held, Perfect }

    /// <summary>
    /// The straw hat as a shield: the same button as the parachute, pressed with both feet on the ground.
    /// It only covers the front. A blow that is simply held off costs Energy and pushes the cat back; without Energy the guard breaks.
    /// Raised at the very last moment it costs nothing, gives Energy, sends arrows and waves home and leaves the attacker wide open.
    /// The Guardian's red blows are too heavy for anything but that moment.
    /// </summary>
    public partial class SamuraiCatController
    {
        public const string BlockedFlag = "learned_block", BlockCount = "hat_blocks";
        private const float Exact = 0.24f, ShieldPace = 0.42f;
        private static readonly Color Straw = new Color(1f, 0.86f, 0.52f), PureGold = new Color(1f, 0.84f, 0.34f);
        private bool _armed, _shield, _caught; private float _pressedShield = -9f, _raisedAt = -9f, _loweredAt = -9f, _safeUntil = -9f, _shove, _turnAsk; private static NoteId _parryNote;

        /// <summary>The hat is held in front of the chest.</summary>
        public bool IsBlocking => _shield && !_isDashing && !IsClimbing && !Listening && (GameManager.Instance == null || GameManager.Instance.IsGameplayActive);

        private void LowerShield() { _shield = _armed = false; _shove = 0f; _raisedAt = -9f; }

        private void TickShield(bool grounded, float dt)
        {
            _shove = Mathf.MoveTowards(_shove, 0f, 34f * dt);
            if (GameInput.GlideDown && (grounded || _airborne < 0.10f))
            {
                // Hammering on the button is not timing: a hat that was just lowered without use comes up as a plain guard.
                _armed = true; _caught = false; _pressedShield = Time.time; _raisedAt = Time.time - _loweredAt > 0.35f ? Time.time : -9f;
            }
            if (!GameInput.GlideHeld) { if (_armed && !_caught) _loweredAt = Time.time; _armed = false; }
            if (IsGliding) _armed = false;
            bool on = _armed && grounded && !InWind && (_slashCd <= 0f || _pressedShield >= _slashedAt) && _arcCd <= 0f;
            if (on && !_shield) { ArpeggioMusicManager.Instance?.PlayGrab(); GameFeelManager.Instance?.Dust(transform.position + Vector3.right * _facingSign * 0.4f, _facingSign, 2, 0.35f, 1.4f); }
            _shield = on;
        }

        /// <summary>Behind the hat the cat keeps its eyes on the enemy and only turns when it is really meant.</summary>
        private void Heading(float inputX, float dt)
        {
            if (Mathf.Abs(inputX) < 0.01f) { _turnAsk = 0f; return; } float want = Mathf.Sign(inputX); if (!_shield || want == _facingSign) { _facingSign = want; _turnAsk = 0f; return; }
            if ((_turnAsk += dt) > 0.30f) { _facingSign = want; _turnAsk = 0f; }
        }

        /// <summary>A blow arrives from fromX. None: it goes through and hurts.</summary>
        public Guard Meet(float fromX, bool heavy = false)
        {
            if (!IsBlocking) return Guard.None; float dx = fromX - transform.position.x; if (Mathf.Abs(dx) > 0.35f && Mathf.Sign(dx) != _facingSign) return Guard.None; // from behind
            bool exact = Time.time - _raisedAt <= Exact; if (_invulnTimer > 0f && !exact) return Guard.None;
            var feel = GameFeelManager.Instance; var music = ArpeggioMusicManager.Instance; Vector3 at = transform.position + new Vector3(_facingSign * 0.85f, 0.95f, -0.3f);
            if (exact)
            {
                _caught = true; _safeUntil = Time.time + 0.35f; GainEnergy(1); Learned(); catAnimator?.Clang(1f);
                music?.PlayDeflect(); music?.PlayNoteTone(_parryNote, 1.1f); _parryNote = (NoteId)(((int)_parryNote + 1) % 5);
                feel?.Glint(at, PureGold, 1.5f); feel?.SpawnSoundRing(at, PureGold, heavy ? 4.6f : 2.8f, 0.36f); feel?.SpawnSparkBurst(at, PureGold, heavy ? 22 : 12, 6.5f, 0.14f); feel?.Petals(at, 8, 4.4f, _facingSign); feel?.Notes(at + Vector3.up * 0.6f, PureGold, 2);
                SlashArc.Show(transform.position + new Vector3(_facingSign * 0.2f, 0.95f, 0f), _facingSign, 1.55f, PureGold, 0.30f, true, 0f, 1.1f, 0.42f, 150f);
                OriFollowCamera.Instance?.Shake(0.16f, 0.14f); feel?.SlowMotion(0.25f, heavy ? 0.45f : 0.26f); return Guard.Perfect;
            }
            if (heavy || EnergyCells < 1)
            {
                GameManager.Instance?.ShowSubtleToast(heavy ? "*Too heavy.*   Raise the hat with [F] just before he strikes" : "*No Energy.*   The hat cannot hold", 2.2f);
                LowerShield(); music?.PlayGuardBreak(); feel?.SpawnSparkBurst(at, Straw, 18, 6f, 0.13f); return Guard.None;
            }
            _caught = true; _safeUntil = Time.time + 0.18f; SpendEnergy(1); Learned(); catAnimator?.Clang(0.7f); _shove = -_facingSign * 9.5f;
            music?.PlayShieldClang(); feel?.SpawnSparkBurst(at, Straw, 9, 4f, 0.10f); feel?.Dust(transform.position, -_facingSign, 5, 0.5f, 2.6f); feel?.HitStop(0.05f); OriFollowCamera.Instance?.Shake(0.10f, 0.10f); return Guard.Held;
        }

        private static void Learned() { ArpeggioSession.SetFlag(BlockedFlag); ArpeggioSession.Add(BlockCount, 1); }
    }
}
