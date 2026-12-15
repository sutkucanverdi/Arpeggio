using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Lively Ori-style procedural motion for the HD-2D hand-painted Samurai Cat sprite:
    /// crisp left/right facing flip, agile run hop & forward tilt, jump stretch, landing squash,
    /// and dynamic katana slash lunge + woven backpack golden pulse.
    /// </summary>
    public class SamuraiCatAnimator : MonoBehaviour
    {
        [SerializeField] private Transform visualsRoot;
        [SerializeField] private Transform sackPivot;

        private CharacterController _cc;
        private SamuraiCatController _ctrl;
        private Vector3 _lastPos;
        private bool _wasGrounded = true;
        private float _squashTimer;
        private float _slashAnimTimer;
        private int _slashStep;
        private float _curFlipX = 1f;

        public void Configure(Transform visuals, Transform hat, Transform cloak, Transform scarf, Transform tail, Transform katana, Transform sack)
        {
            visualsRoot = visuals;
            sackPivot = sack;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _ctrl = GetComponent<SamuraiCatController>();
            _lastPos = transform.position;
        }

        public void TriggerSlashAnim(int step)
        {
            _slashStep = step;
            _slashAnimTimer = 0.20f;
        }

        private void LateUpdate()
        {
            if (visualsRoot == null) return;
            float dt = Mathf.Max(0.0001f, Time.deltaTime);

            float speedX = Mathf.Abs(transform.position.x - _lastPos.x) / dt;
            float velY = (transform.position.y - _lastPos.y) / dt;
            _lastPos = transform.position;

            bool grounded = _cc == null || _cc.isGrounded;
            if (!_wasGrounded && grounded) _squashTimer = 0.14f;
            _wasGrounded = grounded;

            bool running = speedX > 0.4f && grounded;
            float facing = _ctrl != null ? _ctrl.FacingSign : 1f;
            _curFlipX = Mathf.MoveTowards(_curFlipX, facing, dt * 18f);
            float safeFlip = Mathf.Abs(_curFlipX) < 0.15f ? Mathf.Sign(facing) * 0.15f : _curFlipX;

            // Lively Ori bounce & subtle idle breathing
            float bob = running
                ? Mathf.Abs(Mathf.Sin(Time.time * 12.5f)) * 0.11f
                : Mathf.Sin(Time.time * 2.4f) * 0.03f;
            float lungeX = 0f;
            float tiltZ = running ? -facing * 7.5f : (!grounded ? Mathf.Clamp(-facing * velY * 0.8f, -12f, 12f) : 0f);

            if (_slashAnimTimer > 0f)
            {
                _slashAnimTimer -= dt;
                float u = Mathf.Sin((_slashAnimTimer / 0.20f) * Mathf.PI);
                lungeX = facing * 0.26f * u;
                tiltZ = -facing * (_slashStep == 1 ? -14f : 16f) * u;
            }

            visualsRoot.localPosition = new Vector3(lungeX, bob, 0f);
            visualsRoot.localRotation = Quaternion.Lerp(visualsRoot.localRotation, Quaternion.Euler(0f, 0f, tiltZ), dt * 18f);

            // Ori-soft squash & stretch
            float sx = 1f, sy = 1f;
            if (_squashTimer > 0f)
            {
                _squashTimer -= dt;
                sx = 1.15f; sy = 0.86f;
            }
            else if (!grounded)
            {
                float st = Mathf.Clamp(velY * 0.018f, -0.09f, 0.14f);
                sx = 1f - st * 0.35f;
                sy = 1f + st;
            }
            else if (!running)
            {
                float breath = Mathf.Sin(Time.time * 2.4f) * 0.025f;
                sx = 1f - breath * 0.5f;
                sy = 1f + breath;
            }

            Vector3 targetScale = new Vector3(safeFlip * sx, sy, 1f);
            visualsRoot.localScale = Vector3.Lerp(visualsRoot.localScale, targetScale, dt * 18f);
        }
    }
}
