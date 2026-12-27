using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The straw hat as a parachute. While the button is held in the air the cat takes the hat off, holds it up with both paws and sinks slowly.
    /// A rising wind lifts the open hat and the cat with it. Without the hat a long fall ends hard.
    /// </summary>
    public partial class SamuraiCatController
    {
        public const float GlideFall = 3.4f;
        private float _airborne, _windTime, _glideTime, _glideGust;

        private bool _gliding;
        /// <summary>The hat is off and open. Talking, films, the map and a voice that is listened to put it back on the head.</summary>
        public bool IsGliding { get => _gliding && !Listening && (GameManager.Instance == null || GameManager.Instance.IsGameplayActive); private set => _gliding = value; }
        /// <summary>A rising wind holds the cat right now.</summary>
        public bool InWind => _windTime > 0f;
        /// <summary>Seconds since the feet left the ground or a wall.</summary>
        public float Airborne => _airborne;

        private void TickGlide(bool grounded, float dt)
        {
            TickFall(grounded, dt); _windTime -= dt; _airborne = grounded || IsClimbing || _carrier != null ? 0f : _airborne + dt;
            bool open = GameInput.GlideHeld && !grounded && _airborne > 0.10f && !_isDashing && !IsClimbing && _carrier == null && _slashCd <= 0f && _arcCd <= 0f && (InWind || _verticalVel < (IsGliding ? 4f : 1.5f));
            if (open && !IsGliding)
            {
                _glideTime = 0f; _glideGust = 0.9f; ArpeggioMusicManager.Instance?.PlayGust(); GameFeelManager.Instance?.Dust(transform.position + Vector3.up * 2.1f, 0f, 5, 0.42f, 2.4f);
                ArpeggioSession.SetFlag(GlidedFlag);
            }
            IsGliding = open; if (!open) return;
            _glideTime += dt; if ((_glideGust -= dt) > 0f) return;
            _glideGust = 0.5f; GameFeelManager.Instance?.Petals(transform.position + Vector3.up * 2.2f, 1, 1.2f, -_facingSign);
        }

        public const string GlidedFlag = "learned_glide", SavedCount = "hat_saves";
        private void CloseHat() { IsGliding = false; _airborne = 0f; _windTime = 0f; _fallTop = transform.position.y; _sore = 0; EndLesson(); LowerShield(); }

        // ==================== FALLING FAR ====================
        // Only the metres that are fallen at full speed count. The hat, the petals, a jump in the air or a wall start the count again.
        private const float FreeFall = 9f, HardDrop = 9f, HeavyDrop = 21f;
        private float _fallTop, _soreIn, _fallAsk; private int _sore; private bool _lesson, _wouldHurt;

        /// <summary>Metres fallen at full speed so far.</summary>
        public float FallenMetres => Mathf.Max(0f, _fallTop - transform.position.y);
        /// <summary>The ground is far enough down to hurt, and the hat is still on the head.</summary>
        public bool FallWillHurt { get; private set; }

        private void TickFall(bool grounded, float dt)
        {
            if (_sore > 0 && (_soreIn -= dt) <= 0f) { int n = _sore; _sore = 0; HardLanding(n); }
            float y = transform.position.y; if (grounded || IsClimbing || _carrier != null) { FallWillHurt = false; EndLesson(); return; }
            if (_verticalVel > -FreeFall)
            {
                if (IsGliding && _wouldHurt) { _wouldHurt = false; ArpeggioSession.Add(SavedCount, 1); } // the hat saved the cat from a hard landing
                _fallTop = y; FallWillHurt = false; if (IsGliding) EndLesson(); return;
            }
            if ((_fallAsk -= dt) <= 0f) { _fallAsk = 0.05f; FallWillHurt = !IsGliding && FarDown(out float ground) && _fallTop - ground >= HardDrop && y - ground > 2.5f; }
            if (FallWillHurt) _wouldHurt = true;
            // The first long falls: the world slows down until the button is found.
            if (!_lesson && FallWillHurt && _verticalVel < -15f && ArpeggioSession.Count(SavedCount) == 0) { _lesson = true; GameFeelManager.Instance?.SlowMotion(0.12f, 2.6f); GameManager.Instance?.SetHint(this, "Hold [F]. The hat catches the air and you *fall slowly*."); }
        }

        private void EndLesson() { if (!_lesson) return; _lesson = false; GameFeelManager.Instance?.EndSlowMotion(); GameManager.Instance?.SetHint(this, string.Empty); }

        /// <summary>Finds what the cat is falling towards. Water and clouds have their own rules.</summary>
        private bool FarDown(out float ground)
        {
            ground = float.NegativeInfinity; bool pit = false;
            foreach (var hit in Physics.RaycastAll(transform.position + Vector3.up * 0.5f, Vector3.down, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (hit.point.y <= ground || hit.transform.IsChildOf(transform) || hit.collider is CharacterController) continue; bool water = hit.collider.TryGetComponent<HazardVolume>(out _), pad = hit.collider.TryGetComponent<BouncePad>(out _);
                if (hit.collider.isTrigger && !water && !pad || hit.collider.TryGetComponent<BeastEnemyController>(out _)) continue; ground = hit.point.y; pit = water || pad;
            }
            return !pit && !float.IsNegativeInfinity(ground);
        }

        /// <summary>The feet touch the ground. A pillow or a drum may still catch the cat in the next moment.</summary>
        private void Land()
        {
            float drop = FallenMetres; _fallTop = transform.position.y; _wouldHurt = false; if (_verticalVel > -FreeFall || drop < HardDrop) return;
            _sore = drop >= HeavyDrop ? 2 : 1; _soreIn = 0.05f;
        }

        private void HardLanding(int life)
        {
            var feel = GameFeelManager.Instance; Vector3 p = transform.position; feel?.Dust(p, 0f, 12, 0.85f, 4.2f); feel?.SpawnSoundRing(p + Vector3.up * 0.1f, new Color(1f, 0.52f, 0.46f), 2.2f, 0.3f); TakeDamage(life, true);
            if (LifeCells > 0) GameManager.Instance?.ShowSubtleToast("*A hard landing.*   Hold [F] while you fall: the hat carries you", 3f);
        }

        /// <summary>A rising wind blows around the cat. It only lifts an open hat.</summary>
        public void FeelWind() => _windTime = 0.12f;
    }
}
