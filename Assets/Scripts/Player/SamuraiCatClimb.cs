using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Climbing. The cat takes hold when it touches a climbable wall or pole in the air and pushes towards it (or holds up).
    /// Every metre plucks the next note, so a long wall is a scale.
    /// </summary>
    public partial class SamuraiCatController
    {
        private const float ClimbUp = 5.6f, ClimbDown = 8f, NoteEvery = 0.95f;

        private ClimbSurface _climb, _left;
        private float _climbLock, _leapTime, _leapX, _hop, _mantle, _climbed, _climbSide = -1f;
        private Vector3 _overFrom, _overTo;

        public bool IsClimbing => _climb != null || _mantle > 0f;
        /// <summary>Metres per second along the wall, for the animation.</summary>
        public float ClimbSpeed { get; private set; }
        public bool Mantling => _mantle > 0f;

        private void EndClimb() { _climb = null; _mantle = 0f; _hop = 0f; ClimbSpeed = 0f; if (!_cc.enabled && _carrier == null) _cc.enabled = true; }

        private bool TryGrab(float inputX)
        {
            if (_verticalVel > 5.5f || _isDashing) return false;
            Vector3 p = transform.position; float up = GameInput.Climb;
            foreach (var s in ClimbSurface.All)
            {
                if (s == _left && _climbLock > 0f || p.y < s.Bottom - 0.4f || p.y > s.Top - 0.45f) continue;
                float x = s.X(p.y), side = s.Side != 0 ? s.Side : p.x < x ? -1f : 1f, off = p.x - (x + side * s.Reach);
                if (Mathf.Abs(off) > (s.Side == 0 ? 0.70f : 0.40f) || s.Side != 0 && off * side < -0.35f) continue;
                if (inputX * -side < 0.3f && up < 0.5f && !(s.Side == 0 && _leapTime > 0f)) continue;
                if (GroundBelow(0f, out var hit) && hit.distance < 1.28f && up < 0.5f) continue; // feet still on the ground
                _climb = s; _climbSide = side; _climbed = 0f; _verticalVel = 0f; _leapTime = 0f; _hop = 0f; _jumpBufferTimer = 0f; _coyoteTimer = 0f; _launched = false; _platform = null; CloseHat();
                _canDoubleJump = true; _thirdStep = ArpeggioSession.Count("up_step") > 0; _wasGrounded = false;
                ArpeggioMusicManager.Instance?.PlayGrab(); GameFeelManager.Instance?.Dust(p + new Vector3(-side * 0.4f, 0.9f, 0f), side, 4, 0.34f, 1.4f);
                return true;
            }
            return false;
        }

        /// <summary>Runs instead of walking and falling while the cat holds on. Returns false when it does not.</summary>
        private bool TickClimb()
        {
            float dt = Time.deltaTime; if (_climbLock > 0f) _climbLock -= dt;
            if (_mantle > 0f)
            {
                _mantle -= dt / 0.26f; float t = 1f - Mathf.Clamp01(_mantle);
                transform.position = new Vector3(Mathf.Lerp(_overFrom.x, _overTo.x, Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.65f)), Mathf.Lerp(_overFrom.y, _overTo.y, Mathf.SmoothStep(0f, 1f, t / 0.62f)), 0f);
                if (_mantle <= 0f) { _cc.enabled = true; _verticalVel = -2f; ClimbSpeed = 0f; }
                return true;
            }
            float inputX = GameInput.Move;
            if (_climb == null && (_cc.isGrounded && GameInput.Climb < 0.5f || !TryGrab(inputX))) return false;
            if (!_climb.isActiveAndEnabled) { EndClimb(); return false; }

            Vector3 p = transform.position; float up = GameInput.Climb, side = _climbSide; bool pole = _climb.Side == 0, toward = inputX * -side > 0.3f;
            _facingSign = -side; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _facingSign >= 0f ? 90f : -90f, 0f), dt * 20f);
            _verticalVel = 0f; _currentHorizVel = 0f; _stride = 0f;

            if (GameInput.LeapDown)
            {
                if (toward && !pole && _climb.Top - p.y > 2.6f) { _hop = 0.24f; ArpeggioMusicManager.Instance?.PlayHarmonicJump(false); GameFeelManager.Instance?.Dust(p + Vector3.up * 0.3f, side, 4, 0.36f, 1.6f); }
                else { Leap(pole && Mathf.Abs(inputX) > 0.3f ? Mathf.Sign(inputX) : side); return true; }
            }
            float speed = up > 0f ? up * ClimbUp : up * ClimbDown; if (_hop > 0f) { _hop -= dt; speed = 11.5f; }

            // Over the edge
            if (_climb.Ledge && speed > 0f && p.y > _climb.Top - 1.15f)
            {
                _overFrom = p; _overTo = new Vector3(_climb.X(_climb.Top) - side * 0.75f, _climb.Top + 0.04f, 0f); _climb = null; _hop = 0f; _mantle = 1f; ClimbSpeed = 3f; _cc.enabled = false;
                ArpeggioMusicManager.Instance?.PlayStep(); return true;
            }
            if (!_climb.Ledge && speed > 0f && p.y > _climb.Top - 1.3f) speed = 0f;

            float x = _climb.X(p.y + speed * dt) + side * _climb.Reach;
            var hit = _cc.Move(new Vector3(Mathf.Clamp(x - p.x, -9f * dt, 9f * dt), speed * dt, 0f)); LockZ();
            if ((hit & CollisionFlags.Below) != 0 && up < 0f || transform.position.y < _climb.Bottom - 0.3f) { _left = _climb; _climbLock = 0.25f; EndClimb(); return true; }

            float moved = transform.position.y - p.y; ClimbSpeed = dt > 0f ? moved / dt : 0f; _climbed += Mathf.Abs(moved);
            if (_climbed > NoteEvery)
            {
                _climbed = 0f; int step = Mathf.Max(0, Mathf.RoundToInt((transform.position.y - _climb.Bottom) / NoteEvery)) % 18; ArpeggioMusicManager.Instance?.PlayRung(step < 10 ? step : 18 - step);
                GameFeelManager.Instance?.Notes(transform.position + new Vector3(-side * 0.3f, 1.7f, -0.4f), new Color(1f, 0.84f, 0.46f), 1);
            }
            return true;
        }

        private void Leap(float dir)
        {
            _left = _climb; _climbLock = 0.42f; EndClimb(); _verticalVel = 12.4f; _leapTime = 0.17f; _leapX = dir; _facingSign = dir; _launched = true; _jumpBufferTimer = 0f; _coyoteTimer = 0f;
            ArpeggioMusicManager.Instance?.PlayHarmonicJump(false); GameFeelManager.Instance?.Dust(transform.position + Vector3.up * 0.4f, dir, 5, 0.40f, 2f);
        }

        /// <summary>Wind that carries the cat: up when speed is positive, or slows its fall when it is negative.</summary>
        public void Carry(float speed, float pull)
        {
            if (IsClimbing || _isDashing || _carrier != null || speed > 0f && _verticalVel > speed || speed <= 0f && _verticalVel > speed) return;
            if (speed > 0f) _windTime = 0.12f;
            if (speed > 0f && _cc.isGrounded && _verticalVel < 5f) _verticalVel = 5f; // lifts the feet off the ground first
            _verticalVel = Mathf.MoveTowards(_verticalVel, speed, pull * Time.deltaTime); _launched = true; _canDoubleJump = true;
        }
    }
}
