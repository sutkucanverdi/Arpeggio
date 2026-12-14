using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Signature ARPEGGIO BOUNCE floating musical chime bell!
    /// When the Samurai Cat jumps near a Chime Bell and presses [Space], he launches rhythmically
    /// upward & forward while ringing an ascending arpeggio pitch (Do -> Mi -> Sol -> Si) and
    /// refreshing Double Jump & Wind Dash for effortless Ori-style aerial flow.
    /// </summary>
    public class ChimeBounceBell : MonoBehaviour
    {
        [SerializeField] private int pitchStepIndex = 0; // 0=Do, 1=Mi, 2=Sol, 3=Si
        [SerializeField] private float bounceUpVelocity = 14.5f;
        [SerializeField] private Renderer bellRenderer;
        [SerializeField] private Transform ringHalo;

        public float BounceUpVelocity => bounceUpVelocity;

        private float _swingTimer;
        private Vector3 _basePos;

        public void Configure(int step, Renderer rend, Transform halo, float upVel = 14.5f)
        {
            pitchStepIndex = step;
            bellRenderer = rend;
            ringHalo = halo;
            bounceUpVelocity = upVel;
        }

        private void Start()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            transform.position = _basePos + Vector3.up * (Mathf.Sin(Time.time * 2.4f + pitchStepIndex) * 0.14f);

            if (ringHalo != null)
            {
                float s = 1f + Mathf.Sin(Time.time * 4f + pitchStepIndex) * 0.08f;
                ringHalo.localScale = Vector3.one * s;
            }

            if (_swingTimer > 0f)
            {
                _swingTimer -= Time.deltaTime;
                float ang = Mathf.Sin(_swingTimer * 24f) * 22f * (_swingTimer / 0.8f);
                transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            }
        }

        public void TriggerRing()
        {
            _swingTimer = 0.8f;
            ArpeggioMusicManager.Instance?.PlayChimeBounce(pitchStepIndex);
            GameFeelManager.Instance?.SpawnSoundRing(transform.position, new Color(1f, 0.88f, 0.40f), 2.8f, 0.38f);
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position, new Color(1f, 0.90f, 0.45f), 12, 4.4f, 0.12f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
            {
                cat.SetNearbyBounceBell(this);
                GameManager.Instance?.SetPrompt("[Space] Arpeggio Bounce");
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
            {
                cat.ClearNearbyBounceBell(this);
                GameManager.Instance?.SetPrompt(string.Empty);
            }
        }
    }
}
