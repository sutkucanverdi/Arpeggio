using UnityEngine;

namespace Arpeggio
{
    /// <summary>Waterfall Temple: a sheet of water that blocks the way until its Golden Bell is rung.</summary>
    public class WaterCurtain : MonoBehaviour
    {
        [SerializeField] private ResonanceBellTarget bell;
        [SerializeField] private Collider blocker;
        [SerializeField] private Transform sheet;
        [SerializeField] private Light glow;

        private float _open;
        private Vector3 _scale, _pos;

        public void Configure(ResonanceBellTarget goldenBell, Collider wall, Transform water, Light light)
        {
            bell = goldenBell; blocker = wall; sheet = water; glow = light;
        }

        private void Start()
        {
            _scale = sheet.localScale;
            _pos = sheet.localPosition;
            if (bell != null && bell.IsRung) { _open = 1f; Apply(); }
        }

        private void Update()
        {
            if (_open >= 1f || bell == null || !bell.IsRung) return;
            if (blocker.enabled) blocker.enabled = false;
            _open = Mathf.Min(1f, _open + Time.deltaTime / 1.3f);
            Apply();
        }

        private void Apply()
        {
            // The water thins out and draws back up to the spring above.
            float k = 1f - Mathf.SmoothStep(0f, 1f, _open);
            sheet.localScale = new Vector3(_scale.x * Mathf.Lerp(0.35f, 1f, k), _scale.y * k, _scale.z);
            sheet.localPosition = _pos + Vector3.up * (_scale.y * (1f - k) * 0.5f);
            sheet.gameObject.SetActive(k > 0.01f);
            if (glow != null) glow.intensity = 2.6f * k;
            if (_open >= 1f) blocker.enabled = false;
        }
    }
}
