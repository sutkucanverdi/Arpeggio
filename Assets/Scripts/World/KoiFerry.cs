using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Koi Lanterns: at the last pier the giant koi leaps out of the lake and carries the cat to the far shore.</summary>
    public class KoiFerry : MonoBehaviour
    {
        [SerializeField] private Transform koi;
        [SerializeField] private Transform seat;
        [SerializeField] private Vector3 landing;
        [SerializeField] private float arcHeight = 9f;
        [SerializeField] private float duration = 2.5f;

        private bool _busy;
        private Vector3 _hidden;

        public void Configure(Transform fish, Transform seatPoint, Vector3 landingPoint, float height)
        {
            koi = fish; seat = seatPoint; landing = landingPoint; arcHeight = height;
        }

        private void Start() => _hidden = koi.position;

        private void OnTriggerEnter(Collider other)
        {
            if (_busy || !other.TryGetComponent<SamuraiCatController>(out var cat)) return;
            StartCoroutine(Carry(cat));
        }

        private IEnumerator Carry(SamuraiCatController cat)
        {
            _busy = true;
            Vector3 seatOffset = seat.position - koi.position;
            Vector3 start = cat.transform.position - seatOffset;
            Vector3 end = landing + Vector3.up * 0.9f - seatOffset;

            // Rise under the cat first, then leap.
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                koi.position = Vector3.Lerp(start + new Vector3(-3f, -5f, 0f), start, Mathf.SmoothStep(0f, 1f, t));
                koi.rotation = Quaternion.Euler(0f, 0f, 40f);
                yield return null;
            }
            cat.BeginCarried(seat);
            ArpeggioMusicManager.Instance?.PlayShrineChime();
            GameFeelManager.Instance?.SpawnSparkBurst(start, new Color(0.75f, 0.95f, 1f), 34, 8f, 0.18f);
            GameManager.Instance?.ShowSubtleToast("The old koi remembers your master.", 3f);

            Vector3 last = koi.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y += 4f * arcHeight * t * (1f - t);
                koi.position = p;
                Vector3 v = p - last;
                if (v.sqrMagnitude > 1e-6f)
                    koi.rotation = Quaternion.Slerp(koi.rotation, Quaternion.Euler(Mathf.Sin(Time.time * 9f) * 7f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg), Time.deltaTime * 9f);
                last = p;
                yield return null;
            }
            cat.EndCarried(landing);

            Vector3 from = koi.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
            {
                koi.position = from + new Vector3(-9f * t, 3f * t - 26f * t * t, 5f * t);
                koi.rotation = Quaternion.Slerp(koi.rotation, Quaternion.Euler(0f, 0f, -70f), Time.deltaTime * 4f);
                yield return null;
            }
            koi.position = _hidden;
            _busy = false;
        }
    }
}
