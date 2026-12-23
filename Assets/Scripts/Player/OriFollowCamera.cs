using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Silky Ori-style 2.5D follow camera: fixed gentle downward pitch (no disorienting yaw LookAt),
    /// SmoothDamp velocity look-ahead, dynamic vista zoom, and crisp micro screen-shake.
    /// </summary>
    public class OriFollowCamera : MonoBehaviour
    {
        public static OriFollowCamera Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        [Header("Ori 2.5D Framing")]
        [SerializeField] private Transform target;
        [SerializeField] private Transform skyBackdrop;
        [SerializeField] private Vector3 baseOffset = new Vector3(0f, 3.75f, -15.8f);
        [SerializeField] private float fixedPitchDegrees = 4.5f;
        [SerializeField] private float lookAheadX = 2.8f;
        [SerializeField] private float smoothTimeX = 0.22f;
        [SerializeField] private float smoothTimeY = 0.28f;

        [SerializeField] private float minX = -9999f;
        [SerializeField] private float maxX = 9999f;

        private SamuraiCatController _cat;
        private Vector3 _velocity;
        private float _curLookAhead;
        private float _shakeTimer;
        private float _shakeIntensity, _lookY;

        private void Awake() => Instance = this;

        public void Configure(Transform followTarget, Transform sky)
        {
            target = followTarget;
            skyBackdrop = sky;
            if (target != null) _cat = target.GetComponent<SamuraiCatController>();
            SnapImmediate();
        }

        /// <summary>Keeps the edges of the world out of the picture.</summary>
        public void SetLimits(float left, float right) { minX = left; maxX = right; }

        private void Start()
        {
            if (target == null)
            {
                _cat = FindAnyObjectByType<SamuraiCatController>();
                if (_cat != null) target = _cat.transform;
            }
            else
            {
                _cat = target.GetComponent<SamuraiCatController>();
            }
            SnapImmediate();
        }

        public void SnapImmediate()
        {
            if (target == null) return;
            Vector3 p = target.position + baseOffset;
            transform.position = new Vector3(Mathf.Clamp(p.x, minX, maxX), p.y, p.z);
            _velocity = Vector3.zero;
            transform.rotation = Quaternion.Euler(fixedPitchDegrees, 0f, 0f);
            SyncSky();
        }

        /// <summary>0 = normal view, 1 = steps back and looks further ahead.</summary>
        public float Wide { get; set; }
        private Vector3? _focus;
        /// <summary>Leans in on a conversation.</summary>
        public void Focus(Vector3 middle) => _focus = middle;
        public void Release() => _focus = null;

        public void Shake(float intensity, float duration)
        {
            GameInput.Rumble(intensity * 2.3f, intensity * 1.6f, duration + 0.05f); // what shakes the screen also shakes the hands
            if (!GameSettings.Shake) return;
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float dir = _cat != null ? _cat.FacingSign : 1f;
            _curLookAhead = Mathf.Lerp(_curLookAhead, dir * (lookAheadX + 4.6f * Wide), Time.deltaTime * 4.2f);

            // Subtle zoom-out during boss fight for full arena readability
            float extraZ = Wide > 0f ? -6.5f * Wide : _cat != null && _cat.IsCarried ? -5.5f : 0f;

            // Look where the cat is going when it climbs or falls, and keep up with long drops.
            float vy = _cat != null ? _cat.VerticalVelocity : 0f, fall = Mathf.InverseLerp(-9f, -24f, vy); bool holds = _cat != null && _cat.IsClimbing;
            _lookY = Mathf.Lerp(_lookY, holds ? Mathf.Sign(_cat.ClimbSpeed) * (Mathf.Abs(_cat.ClimbSpeed) > 0.5f ? 1.5f : 0f) : _cat != null && !_cat.IsGrounded && !_cat.IsCarried ? -3.6f * fall : 0f, Time.deltaTime * (fall > 0f ? 6f : 2.4f));
            Vector3 desired = new Vector3(
                Mathf.Clamp(target.position.x + _curLookAhead, minX, maxX),
                target.position.y + baseOffset.y + 0.8f * Wide + _lookY,
                baseOffset.z + extraZ);

            if (_focus.HasValue) desired = new Vector3(_focus.Value.x, _focus.Value.y + 3.1f, -10.2f);
            float newX = Mathf.SmoothDamp(transform.position.x, desired.x, ref _velocity.x, _focus.HasValue ? 0.45f : smoothTimeX);
            float newY = Mathf.SmoothDamp(transform.position.y, desired.y, ref _velocity.y, _focus.HasValue ? smoothTimeY : Mathf.Lerp(smoothTimeY, 0.10f, fall));
            float newZ = Mathf.SmoothDamp(transform.position.z, desired.z, ref _velocity.z, 0.4f);

            Vector3 pos = new Vector3(newX, newY, newZ);
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                Vector2 jitter = Random.insideUnitCircle * _shakeIntensity;
                pos.x += jitter.x;
                pos.y += jitter.y;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.position = pos;
            transform.rotation = Quaternion.Euler(fixedPitchDegrees, 0f, 0f);
            SyncSky();
        }

        private void SyncSky()
        {
            if (skyBackdrop == null) return;
            if (skyBackdrop.TryGetComponent<ParallaxBackdropRig>(out var rig))
            {
                if (TryGetComponent<Camera>(out var cam)) rig.SyncImmediate(cam);
                return;
            }
            skyBackdrop.position = new Vector3(transform.position.x, transform.position.y + 3.5f, 44f);
        }
    }
}
