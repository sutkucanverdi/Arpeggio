using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Bamboo Pass: the hollow spirit that hunts sound. It starts when the cat runs onto the rafts,
    /// never falls too far behind, and gives up at the next island.
    /// </summary>
    public class SpiritChaser : MonoBehaviour
    {
        [SerializeField] private Transform body;
        [SerializeField] private float startX, endX;
        [SerializeField] private float speed = 7.1f;
        [SerializeField] private float headStart = 11f;
        [SerializeField] private float maxGap = 11.5f;
        [SerializeField] private CollapsingPlatform[] rafts;

        private SamuraiCatController _cat;
        private bool _hunting;
        private float _x, _y, _fade;

        public bool IsHunting => _hunting;
        private static SpiritChaser _current;
        /// <summary>Is a hollow spirit after the cat right now?</summary>
        public static bool Hunting => _current != null && _current._hunting;

        public void Configure(Transform vis, float fromX, float toX, CollapsingPlatform[] raftList)
        {
            body = vis; startX = fromX; endX = toX; rafts = raftList;
        }

        private void Start()
        {
            _cat = FindAnyObjectByType<SamuraiCatController>();
            if (_cat != null) _cat.HazardRespawned += ResetHunt;
            body.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_cat != null) _cat.HazardRespawned -= ResetHunt;
        }

        public void ResetHunt()
        {
            _hunting = false;
            if (rafts != null) foreach (var r in rafts) if (r != null) r.ResetNow();
        }

        private void Update()
        {
            if (_cat == null || (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)) return;
            float cx = _cat.transform.position.x;
            bool inside = cx > startX && cx < endX && (rafts == null || rafts.Length == 0 || rafts[0] == null || _cat.transform.position.y < rafts[0].transform.position.y + 15f); // it does not hunt in the crowns

            if (!_hunting && inside)
            {
                _hunting = true; _current = this;
                _x = cx - headStart;
                _y = _cat.transform.position.y;
                body.gameObject.SetActive(true);
                GameManager.Instance?.ShowSubtleToast("Something heard you. Run!", 2.2f);
                OriFollowCamera.Instance?.Shake(0.18f, 0.5f);
            }
            else if (_hunting && !inside)
            {
                ResetHunt();
            }

            _fade = Mathf.MoveTowards(_fade, _hunting ? 1f : 0f, Time.deltaTime * 1.6f);
            if (_fade <= 0f) { if (body.gameObject.activeSelf) body.gameObject.SetActive(false); return; }

            if (_hunting)
            {
                _x = Mathf.Max(_x + speed * Time.deltaTime, cx - maxGap);
                _y = Mathf.Lerp(_y, _cat.transform.position.y, Time.deltaTime * 1.6f);
                if (_x > cx - 1.6f)
                {
                    _cat.HazardRespawn();
                    return;
                }
            }
            else _x -= Time.deltaTime * 5f;

            body.position = new Vector3(_x, _y + 4.2f + Mathf.Sin(Time.time * 2.1f) * 0.4f, -1.5f); // above the ground and in front of the springs
            body.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, _fade) * (1f + Mathf.Sin(Time.time * 5f) * 0.03f);
        }
    }
}
