using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// The straw hat as a parachute. While the button is held in the air the cat takes the hat off, holds it up with both paws and sinks slowly.
    /// In a rising wind the open hat catches more air: the cat rises faster and higher than without it.
    /// </summary>
    public partial class SamuraiCatController
    {
        public const float GlideFall = 3.4f;
        private float _airborne, _windTime, _glideTime, _glideGust;

        /// <summary>The hat is off and open.</summary>
        public bool IsGliding { get; private set; }
        /// <summary>A rising wind holds the cat right now.</summary>
        public bool InWind => _windTime > 0f;
        /// <summary>Seconds since the feet left the ground or a wall.</summary>
        public float Airborne => _airborne;

        private void TickGlide(bool grounded, float dt)
        {
            _windTime -= dt; _airborne = grounded || IsClimbing || _carrier != null ? 0f : _airborne + dt;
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

        public const string GlidedFlag = "learned_glide";
        private void CloseHat() { IsGliding = false; _airborne = 0f; _windTime = 0f; }
    }
}
