using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Fluid procedural animation for the Samurai Cat hero:
    /// straw hat tilt, crimson scarf & blue tattered cloak flutter, bamboo staff sway,
    /// woven backpack sack bounce, katana slash swing, and Ori-soft squash/stretch.
    /// </summary>
    public class SamuraiCatAnimator : MonoBehaviour
    {
        [SerializeField] private Transform visualsRoot;
        [SerializeField] private Transform hatPivot;
        [SerializeField] private Transform cloakPivot;
        [SerializeField] private Transform scarfPivot;
        [SerializeField] private Transform tailPivot;
        [SerializeField] private Transform katanaPivot;
        [SerializeField] private Transform sackPivot;

        private CharacterController _cc;
        private Vector3 _lastPos;
        private bool _wasGrounded = true;
        private float _squashTimer;
        private float _slashAnimTimer;
        private int _slashStep;

        public void Configure(Transform visuals, Transform hat, Transform cloak, Transform scarf, Transform tail, Transform katana, Transform sack)
        {
            visualsRoot = visuals;
            hatPivot = hat;
            cloakPivot = cloak;
            scarfPivot = scarf;
            tailPivot = tail;
            katanaPivot = katana;
            sackPivot = sack;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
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

            // Soft bob & agile forward lean
            float bob = running ? Mathf.Abs(Mathf.Sin(Time.time * 11.5f)) * 0.08f : Mathf.Sin(Time.time * 2.2f) * 0.025f;
            visualsRoot.localPosition = new Vector3(0f, bob, 0f);
            float lean = running ? 10f : (!grounded ? Mathf.Clamp(velY * -0.9f, -12f, 12f) : 0f);
            visualsRoot.localRotation = Quaternion.Lerp(visualsRoot.localRotation, Quaternion.Euler(lean, 0f, 0f), dt * 14f);

            // Ori-like squash & stretch
            Vector3 targetScale = Vector3.one;
            if (_squashTimer > 0f)
            {
                _squashTimer -= dt;
                targetScale = new Vector3(1.16f, 0.85f, 1.12f);
            }
            else if (!grounded)
            {
                float st = Mathf.Clamp(velY * 0.022f, -0.10f, 0.16f);
                targetScale = new Vector3(1f - st * 0.35f, 1f + st, 1f - st * 0.35f);
            }
            visualsRoot.localScale = Vector3.Lerp(visualsRoot.localScale, targetScale, dt * 16f);

            // Straw Hat subtle wind tilt
            if (hatPivot != null)
            {
                float tilt = running ? -7f : Mathf.Sin(Time.time * 1.8f) * 2.2f;
                hatPivot.localRotation = Quaternion.Lerp(hatPivot.localRotation, Quaternion.Euler(tilt, 0f, 0f), dt * 10f);
            }

            // Blue Cloak & Red Scarf flow
            float wave = Mathf.Sin(Time.time * (running ? 13f : 3.2f));
            if (cloakPivot != null)
                cloakPivot.localRotation = Quaternion.Euler((running ? 34f : 12f) + wave * (running ? 14f : 4f), 0f, 0f);
            if (scarfPivot != null)
                scarfPivot.localRotation = Quaternion.Euler((running ? 46f : 18f) + wave * (running ? 18f : 6f), 0f, 0f);

            // Tail sway
            if (tailPivot != null)
            {
                float sway = Mathf.Sin(Time.time * (running ? 8f : 2.5f)) * 16f;
                tailPivot.localRotation = Quaternion.Euler(-42f + sway * 0.3f, sway, 0f);
            }

            // Woven Backpack Sack subtle bounce
            if (sackPivot != null)
            {
                float sackBob = running ? Mathf.Sin(Time.time * 11.5f - 0.6f) * 4f : 0f;
                sackPivot.localRotation = Quaternion.Euler(sackBob, 0f, 0f);
            }

            // Katana 3-hit swing
            if (katanaPivot != null)
            {
                if (_slashAnimTimer > 0f)
                {
                    _slashAnimTimer -= dt;
                    float u = 1f - (_slashAnimTimer / 0.20f);
                    float swing = _slashStep == 1
                        ? Mathf.Lerp(115f, -55f, u)
                        : Mathf.Lerp(-45f, 125f, u);
                    katanaPivot.localRotation = Quaternion.Euler(swing, 0f, -15f);
                }
                else
                {
                    katanaPivot.localRotation = Quaternion.Lerp(katanaPivot.localRotation, Quaternion.Euler(32f, 0f, -12f), dt * 14f);
                }
            }
        }
    }
}
