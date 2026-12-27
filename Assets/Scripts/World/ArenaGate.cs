using UnityEngine;

namespace Arpeggio
{
    /// <summary>The gate between the bridge of the song and the arena. It folds open when the cat comes over the bridge and shuts behind it.</summary>
    public class ArenaGate : MonoBehaviour
    {
        private const float From = -12f, Ledge = 0.2f; // where the cat has to be for the gate to notice it
        [SerializeField] private Transform leaf, tip;  // the leaf hangs on the back post, the tip hangs on the leaf
        private float _open; private bool _want, _moving;

        /// <summary>0 shut, 1 folded away.</summary>
        public float Openness => _open;
        public void Configure(Transform first, Transform second) { leaf = first; tip = second; }

        private void Start() { _open = 0f; Pose(); }

        private void Update()
        {
            var way = SummitConcert.Instance; var cat = GameManager.Instance != null ? GameManager.Instance.Player : null; if (way == null || cat == null) return;
            bool want = !way.Arrived && (_want || cat.transform.position.x > From && cat.transform.position.y > Ledge);
            if (want != _want) { _want = want; _moving = true; if (want) ArpeggioMusicManager.Instance?.PlayGateUnseal(); }
            if (!_moving) return;
            _open = Mathf.MoveTowards(_open, _want ? 1f : 0f, Time.deltaTime / (_want ? 0.65f : 0.4f)); Pose();
            if (_open != (_want ? 1f : 0f)) return; _moving = false;
            if (!_want) { ArpeggioMusicManager.Instance?.PlaySlam(); OriFollowCamera.Instance?.Shake(0.16f, 0.25f); GameFeelManager.Instance?.Dust(transform.position, 0f); }
        }

        private void Pose()
        {
            float k = Mathf.SmoothStep(0f, 1f, _open); leaf.localRotation = Quaternion.Euler(0f, 90f * k, 0f); tip.localRotation = Quaternion.Euler(0f, -180f * k, 0f);
        }
    }
}
