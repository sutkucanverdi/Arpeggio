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
        [SerializeField] private Vector3 baseOffset = new Vector3(0f, 2.35f, -14.8f);
        [SerializeField] private float fixedPitchDegrees = 4.5f;
        [SerializeField] private float lookAheadX = 2.1f;
        [SerializeField] private float smoothTimeX = 0.22f;
        [SerializeField] private float smoothTimeY = 0.28f;

        private SamuraiCatController _cat;
        private Vector3 _velocity;
        private float _curLookAhead;
        private float _shakeTimer;
        private float _shakeIntensity;

        private void Awake() => Instance = this;

        public void Configure(Transform followTarget, Transform sky)
        {
            target = followTarget;
            skyBackdrop = sky;
            if (target != null) _cat = target.GetComponent<SamuraiCatController>();
            SnapImmediate();
        }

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
            transform.position = target.position + baseOffset;
            transform.rotation = Quaternion.Euler(fixedPitchDegrees, 0f, 0f);
            SyncSky();
        }

        public void Shake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float dir = _cat != null ? _cat.FacingSign : 1f;
            _curLookAhead = Mathf.Lerp(_curLookAhead, dir * lookAheadX, Time.deltaTime * 4.2f);

            // Subtle zoom-out during boss fight for full arena readability
            float extraZ = (GameManager.Instance != null && GameManager.Instance.CurrentZone == SanctuaryZone.BossSanctum) ? -2.2f : 0f;

            Vector3 desired = new Vector3(
                target.position.x + _curLookAhead,
                target.position.y + baseOffset.y,
                baseOffset.z + extraZ);

            float newX = Mathf.SmoothDamp(transform.position.x, desired.x, ref _velocity.x, smoothTimeX);
            float newY = Mathf.SmoothDamp(transform.position.y, desired.y, ref _velocity.y, smoothTimeY);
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
