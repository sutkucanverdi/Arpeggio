using UnityEngine;

namespace Arpeggio
{
    /// <summary>Pillow Town pillows and Bamboo Pass drums: land on one and it throws the cat up.</summary>
    public class BouncePad : MonoBehaviour
    {
        [SerializeField] private float upVelocity = 19f;
        [SerializeField] private int pitchStep;
        [SerializeField] private Transform visual;
        [SerializeField] private Color ringColor = new Color(1f, 0.82f, 0.92f);

        private float _squash;

        public void Configure(float velocity, int step, Transform vis, Color ring)
        {
            upVelocity = velocity; pitchStep = step; visual = vis; ringColor = ring;
        }

        private void OnTriggerEnter(Collider other) => TryBounce(other);
        private void OnTriggerStay(Collider other) => TryBounce(other);

        private void TryBounce(Collider other)
        {
            if (_squash > 0.55f) return;
            if (!other.TryGetComponent<SamuraiCatController>(out var cat) || cat.VerticalVelocity > 0.5f) return;
            cat.Bounce(upVelocity);
            _squash = 1f;
            ArpeggioMusicManager.Instance?.PlayChimeBounce(pitchStep);
            GameFeelManager.Instance?.SpawnSoundRing(cat.transform.position, ringColor, 2.4f, 0.35f);
        }

        private void Update()
        {
            if (_squash <= 0f) return;
            _squash = Mathf.Max(0f, _squash - Time.deltaTime * 1.7f);
            float wobble = Mathf.Cos((1f - _squash) * 15f) * _squash * 0.32f;
            if (visual != null) visual.localScale = new Vector3(1f + wobble * 0.5f, 1f - wobble, 1f + wobble * 0.5f);
        }
    }
}
