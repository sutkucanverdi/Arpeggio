using UnityEngine;

namespace Arpeggio
{
    /// <summary>Bamboo Pass: a raft that cracks when stepped on, drops, and floats back up later.</summary>
    public class CollapsingPlatform : RideablePlatform
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Collider ground;
        [SerializeField] private float holdSeconds = 1.0f;
        [SerializeField] private float returnSeconds = 3.0f;

        private enum State { Whole, Cracking, Fallen, Returning }
        private State _state;
        private float _timer;
        private float _fallSpeed;
        private Vector3 _home;

        public void Configure(Transform vis, Collider col, float hold)
        {
            visual = vis; ground = col; holdSeconds = hold;
        }

        private void Awake() => _home = visual != null ? visual.localPosition : Vector3.zero;

        public override void OnStoodOn(SamuraiCatController cat)
        {
            if (_state != State.Whole) return;
            _state = State.Cracking;
            _timer = holdSeconds;
            GameFeelManager.Instance?.SpawnSparkBurst(cat.transform.position, new Color(0.85f, 0.95f, 0.55f), 6, 2.4f, 0.09f);
        }

        public void ResetNow()
        {
            _state = State.Whole;
            _fallSpeed = 0f;
            if (visual != null) { visual.localPosition = _home; visual.localRotation = Quaternion.identity; visual.localScale = Vector3.one; }
            if (ground != null) ground.enabled = true;
        }

        private void Update()
        {
            if (Paused || visual == null) return;
            float dt = Time.deltaTime;
            switch (_state)
            {
                case State.Cracking:
                    _timer -= dt;
                    float shake = Mathf.Lerp(0.10f, 0.02f, _timer / holdSeconds);
                    visual.localPosition = _home + new Vector3(Mathf.Sin(Time.time * 47f) * shake, -shake * 0.6f, 0f);
                    visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 39f) * shake * 12f);
                    if (_timer <= 0f)
                    {
                        _state = State.Fallen;
                        _timer = returnSeconds;
                        _fallSpeed = 0f;
                        if (ground != null) ground.enabled = false;
                    }
                    break;
                case State.Fallen:
                    _timer -= dt;
                    _fallSpeed += 26f * dt;
                    visual.localPosition += Vector3.down * (_fallSpeed * dt);
                    visual.localRotation *= Quaternion.Euler(0f, 0f, 38f * dt);
                    if (_timer <= 0f)
                    {
                        _state = State.Returning;
                        _timer = 0f;
                        visual.localRotation = Quaternion.identity;
                    }
                    break;
                case State.Returning:
                    _timer += dt * 2.2f;
                    float k = Mathf.SmoothStep(0f, 1f, _timer);
                    visual.localPosition = _home + Vector3.down * ((1f - k) * 2.5f);
                    visual.localScale = Vector3.one * Mathf.Max(0.01f, k);
                    if (_timer >= 1f) ResetNow();
                    break;
            }
        }
    }
}
