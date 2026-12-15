using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Lively Ori-style procedural 3D animation for the Samurai Cat hero:
    /// - Smooth 3D walk/run bounce, forward pitch lean, squash & stretch (no sprite X-flipping!)
    /// - Wind-driven straw kasa hat tilt, flowing crimson scarf & tattered indigo cloak wave
    /// - Curving tabby tail sway, springy woven backpack bounce, stride limbs, and 3-hit katana swing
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

        [Header("Articulated Limbs (Optional)")]
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private Transform rightLegPivot;
        [SerializeField] private Transform leftLegPivot;

        private CharacterController _cc;
        private SamuraiCatController _ctrl;
        private Vector3 _lastPos;
        private bool _wasGrounded = true;
        private float _squashTimer;
        private float _slashAnimTimer;
        private int _slashStep;

        private bool _defaultsCached;
        private Quaternion _hatBaseRot = Quaternion.identity;
        private Quaternion _cloakBaseRot = Quaternion.identity;
        private Quaternion _scarfBaseRot = Quaternion.identity;
        private Quaternion _tailBaseRot = Quaternion.identity;
        private Quaternion _katanaBaseRot = Quaternion.identity;
        private Vector3 _sackBasePos;
        private Quaternion _headBaseRot = Quaternion.identity;
        private Quaternion _rArmBaseRot = Quaternion.identity;
        private Quaternion _lArmBaseRot = Quaternion.identity;
        private Quaternion _rLegBaseRot = Quaternion.identity;
        private Quaternion _lLegBaseRot = Quaternion.identity;

        public void Configure(Transform visuals, Transform hat, Transform cloak, Transform scarf, Transform tail, Transform katana, Transform sack)
        {
            visualsRoot = visuals;
            hatPivot = hat;
            cloakPivot = cloak;
            scarfPivot = scarf;
            tailPivot = tail;
            katanaPivot = katana;
            sackPivot = sack;
            _defaultsCached = false;
        }

        public void ConfigureLimbs(Transform head, Transform rightArm, Transform leftArm, Transform rightLeg, Transform leftLeg)
        {
            headPivot = head;
            rightArmPivot = rightArm;
            leftArmPivot = leftArm;
            rightLegPivot = rightLeg;
            leftLegPivot = leftLeg;
            _defaultsCached = false;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _ctrl = GetComponent<SamuraiCatController>();
            _lastPos = transform.position;
            CacheDefaults();
        }

        private void CacheDefaults()
        {
            if (_defaultsCached) return;
            _defaultsCached = true;
            if (hatPivot != null) _hatBaseRot = hatPivot.localRotation;
            if (cloakPivot != null) _cloakBaseRot = cloakPivot.localRotation;
            if (scarfPivot != null) _scarfBaseRot = scarfPivot.localRotation;
            if (tailPivot != null) _tailBaseRot = tailPivot.localRotation;
            if (katanaPivot != null) _katanaBaseRot = katanaPivot.localRotation;
            if (sackPivot != null) _sackBasePos = sackPivot.localPosition;
            if (headPivot != null) _headBaseRot = headPivot.localRotation;
            if (rightArmPivot != null) _rArmBaseRot = rightArmPivot.localRotation;
            if (leftArmPivot != null) _lArmBaseRot = leftArmPivot.localRotation;
            if (rightLegPivot != null) _rLegBaseRot = rightLegPivot.localRotation;
            if (leftLegPivot != null) _lLegBaseRot = leftLegPivot.localRotation;
        }

        public void TriggerSlashAnim(int step)
        {
            _slashStep = step;
            _slashAnimTimer = 0.22f;
        }

        private void LateUpdate()
        {
            if (visualsRoot == null) return;
            CacheDefaults();

            float dt = Mathf.Max(0.0001f, Time.deltaTime);
            float t = Time.time;

            float speedX = Mathf.Abs(transform.position.x - _lastPos.x) / dt;
            float velY = (transform.position.y - _lastPos.y) / dt;
            _lastPos = transform.position;

            bool grounded = _cc == null || _cc.isGrounded;
            if (!_wasGrounded && grounded) _squashTimer = 0.14f;
            _wasGrounded = grounded;

            bool running = speedX > 0.4f && grounded;
            bool dashing = _ctrl != null && _ctrl.IsDashing;

            // Lively 3D walk bounce & subtle idle breathing (visuals face +Z locally)
            float runCycle = t * 13.5f;
            float bob = running
                ? Mathf.Abs(Mathf.Sin(runCycle)) * 0.10f
                : Mathf.Sin(t * 2.5f) * 0.024f;

            float lungeZ = 0f;
            float leanX = dashing ? 18f : (running ? 11f : (!grounded ? Mathf.Clamp(-velY * 1.15f, -15f, 15f) : 0f));
            float twistY = 0f;

            if (_slashAnimTimer > 0f)
            {
                _slashAnimTimer = Mathf.Max(0f, _slashAnimTimer - dt);
                float progress = 1f - (_slashAnimTimer / 0.22f);
                float u = Mathf.Sin(progress * Mathf.PI);
                lungeZ = 0.24f * u;
                leanX = (_slashStep == 1 ? -8f : 16f) * u;
                twistY = (_slashStep == 1 ? -22f : 24f) * u;
            }

            visualsRoot.localPosition = new Vector3(0f, bob, lungeZ);
            visualsRoot.localRotation = Quaternion.Slerp(visualsRoot.localRotation, Quaternion.Euler(leanX, twistY, 0f), dt * 18f);

            // Soft Ori squash & stretch (strictly positive scale — facing handled by root Y rotation!)
            float sx = 1f, sy = 1f;
            if (_squashTimer > 0f)
            {
                _squashTimer -= dt;
                sx = 1.14f; sy = 0.87f;
            }
            else if (!grounded)
            {
                float st = Mathf.Clamp(velY * 0.018f, -0.09f, 0.14f);
                sx = 1f - st * 0.35f;
                sy = 1f + st;
            }
            else if (!running)
            {
                float breath = Mathf.Sin(t * 2.5f) * 0.022f;
                sx = 1f - breath * 0.45f;
                sy = 1f + breath;
            }
            visualsRoot.localScale = Vector3.Lerp(visualsRoot.localScale, new Vector3(sx, sy, sx), dt * 18f);

            // Straw hat wind tilt
            if (hatPivot != null)
            {
                float hatPitch = (running ? -5f : 0f) + Mathf.Sin(t * 2.3f) * 2.8f;
                float hatRoll = Mathf.Cos(t * 1.8f) * 3.2f;
                hatPivot.localRotation = _hatBaseRot * Quaternion.Euler(hatPitch, 0f, hatRoll);
            }

            if (headPivot != null)
            {
                float nod = running ? Mathf.Sin(runCycle * 2f) * 2.5f : Mathf.Sin(t * 2.5f) * 1.8f;
                headPivot.localRotation = _headBaseRot * Quaternion.Euler(nod, 0f, 0f);
            }

            // Cloak & crimson scarf wind ripple
            float windBoost = dashing ? 32f : (running ? 20f : 5f);
            float waveFreq = dashing ? 16f : (running ? 11.5f : 3.2f);
            if (cloakPivot != null)
            {
                float cPitch = windBoost + Mathf.Sin(t * waveFreq) * (running ? 9f : 3.5f);
                float cYaw = Mathf.Cos(t * (waveFreq * 0.7f)) * 5f;
                cloakPivot.localRotation = _cloakBaseRot * Quaternion.Euler(cPitch, cYaw, 0f);
            }
            if (scarfPivot != null)
            {
                float sPitch = windBoost * 0.75f + Mathf.Sin(t * waveFreq + 1.1f) * (running ? 10f : 4f);
                float sYaw = Mathf.Sin(t * (waveFreq * 0.6f)) * 6f;
                scarfPivot.localRotation = _scarfBaseRot * Quaternion.Euler(sPitch, sYaw, 0f);
            }

            // Curving tabby tail sway
            if (tailPivot != null)
            {
                float tYaw = Mathf.Sin(t * 3.4f) * 16f;
                float tPitch = (running ? 12f : 0f) + Mathf.Cos(t * 2.8f) * 6f;
                tailPivot.localRotation = _tailBaseRot * Quaternion.Euler(tPitch, tYaw, 0f);
            }

            // Woven backpack bounce (position only — never fights SamuraiCatController's scale pulse!)
            if (sackPivot != null)
            {
                float sackHop = running ? Mathf.Sin(runCycle * 2f - 0.6f) * 0.032f : Mathf.Sin(t * 2.5f - 0.4f) * 0.008f;
                sackPivot.localPosition = _sackBasePos + new Vector3(0f, sackHop, 0f);
            }

            // Articulated leg stride
            float strideAngle = running ? Mathf.Sin(runCycle) * 34f : (!grounded ? 18f : 0f);
            if (rightLegPivot != null)
                rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, _rLegBaseRot * Quaternion.Euler(strideAngle, 0f, 0f), dt * 18f);
            if (leftLegPivot != null)
                leftLegPivot.localRotation = Quaternion.Slerp(leftLegPivot.localRotation, _lLegBaseRot * Quaternion.Euler(-strideAngle, 0f, 0f), dt * 18f);

            // Left arm (bamboo staff) gentle swing
            if (leftArmPivot != null)
            {
                float lSwing = running ? Mathf.Sin(runCycle) * 18f : Mathf.Sin(t * 2.5f) * 2.5f;
                leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, _lArmBaseRot * Quaternion.Euler(lSwing, 0f, 0f), dt * 16f);
            }

            // Right arm & 3-hit Katana swing
            if (rightArmPivot != null)
            {
                Quaternion targetRArm;
                if (_slashAnimTimer > 0f)
                {
                    float progress = 1f - (_slashAnimTimer / 0.22f);
                    float sweep = Mathf.Lerp(-85f, 75f, progress);
                    if (_slashStep == 1)
                        targetRArm = _rArmBaseRot * Quaternion.Euler(sweep * 0.45f, -sweep, 32f);
                    else if (_slashStep == 2)
                        targetRArm = _rArmBaseRot * Quaternion.Euler(Mathf.Lerp(-110f, 82f, progress), 0f, -10f);
                    else
                        targetRArm = _rArmBaseRot * Quaternion.Euler(sweep * 0.55f, sweep, -26f);
                }
                else
                {
                    float rIdle = running ? -Mathf.Sin(runCycle) * 22f : Mathf.Sin(t * 2.5f + 0.5f) * 3f;
                    targetRArm = _rArmBaseRot * Quaternion.Euler(rIdle, 0f, 0f);
                }
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, targetRArm, dt * 26f);
            }

            if (katanaPivot != null)
            {
                Quaternion targetBlade = _slashAnimTimer > 0f
                    ? _katanaBaseRot * Quaternion.Euler(32f, 0f, _slashStep == 1 ? -18f : 18f)
                    : _katanaBaseRot;
                katanaPivot.localRotation = Quaternion.Slerp(katanaPivot.localRotation, targetBlade, dt * 24f);
            }
        }
    }
}
