using UnityEngine;

namespace Arpeggio
{
    /// <summary>Koi Lanterns: a boat that drifts, bobs, and dips a little under the cat.</summary>
    public class SwayingBoat : RideablePlatform
    {
        [SerializeField] private float driftX = 1.4f;
        [SerializeField] private float bobY = 0.16f;
        [SerializeField] private float speed = 0.8f;
        [SerializeField] private float phase;
        [SerializeField] private bool scenery; // moves in menus and films too

        public SwayingBoat Scenery() { scenery = true; return this; }

        private Vector3 _home;
        private float _time;
        private float _load;
        private bool _loadedThisFrame;

        public void Configure(float drift, float bob, float spd, float startPhase)
        {
            driftX = drift; bobY = bob; speed = spd; phase = startPhase;
        }

        private void Awake() => _home = transform.position;

        public override void OnStoodOn(SamuraiCatController cat) => _loadedThisFrame = true;

        private void Update()
        {
            FrameDelta = Vector3.zero;
            if (Paused && !scenery) return;
            _time += Time.deltaTime;
            if (_loadedThisFrame && _load <= 0f) WaterTouch.Drop(transform.position, 1.1f);
            _load = Mathf.MoveTowards(_load, _loadedThisFrame ? 1f : 0f, Time.deltaTime * 4f);
            _loadedThisFrame = false;

            Vector3 before = transform.position;
            float t = _time * speed + phase;
            transform.position = _home + new Vector3(Mathf.Sin(t) * driftX, Mathf.Sin(t * 1.7f) * bobY - _load * 0.14f, 0f);
            transform.rotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 2.2f, 0f, Mathf.Sin(t * 1.9f) * 1.4f);
            FrameDelta = transform.position - before;
        }
    }
}
