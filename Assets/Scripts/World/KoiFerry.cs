using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>Koi Lanterns: at the last pier the giant koi leaps out of the lake and carries the cat to the far shore. The cat rides low, on one knee, and holds its hat.</summary>
    public class KoiFerry : MonoBehaviour
    {
        [SerializeField] private Transform koi;
        [SerializeField] private Transform seat;
        [SerializeField] private Vector3 landing;
        [SerializeField] private float from;
        [SerializeField] private float to;
        [SerializeField] private float waterY;
        [SerializeField] private float arcHeight = 9f;
        [SerializeField] private float duration = 2.3f;

        private bool _busy;
        private Vector3 _hidden;

        /// <summary>The fish itself stays over the water: it leaps at x = leap and dives back in at x = dive.</summary>
        public void Configure(Transform fish, Transform seatPoint, Vector3 landingPoint, float leap, float dive, float water, float height)
        {
            koi = fish; seat = seatPoint; landing = landingPoint; from = leap; to = dive; waterY = water; arcHeight = height;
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
            float y0 = cat.transform.position.y - 0.4f, y1 = landing.y - 2f;
            Vector3 At(float t) => new Vector3(Mathf.Lerp(from, to, Mathf.Sin(Mathf.Clamp01(t / 1.15f) * Mathf.PI * 0.5f)), Mathf.LerpUnclamped(y0, y1, t) + 4f * arcHeight * t * (1f - t), landing.z);
            void Place(float t)
            {
                Vector3 p = At(t), v = At(t + 0.02f) - p; koi.position = p;
                koi.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 9f) * 7f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
            }
            var hop = new GameObject("KoiRide").transform; Vector3 stood = cat.transform.position; hop.position = stood; cat.BeginCarried(hop);
            ArpeggioMusicManager.Instance?.PlayShrineChime(); GameManager.Instance?.ShowSubtleToast("The old koi remembers your master.", 3f);

            // Out of the lake beside the pier; the cat jumps onto its back. Whoever goes back to a spring on the way is no longer the koi's guest: the fish finishes its leap alone.
            bool wet = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
            {
                Place(-0.30f * (1f - t)); float e = Mathf.SmoothStep(0f, 1f, t);
                if (wet && koi.position.y > waterY - 2f) { wet = false; Splash(koi.position.x); }
                hop.position = Vector3.Lerp(stood, seat.position, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 1.6f; yield return null;
            }
            float r = 0f; const float leave = 0.80f; if (cat.IsCarriedBy(hop)) { cat.Riding = true; ArpeggioMusicManager.Instance?.PlayLand(0.5f); }
            for (; r < leave; r += Time.deltaTime / duration) { Place(r); hop.position = seat.position; if (cat.IsCarriedBy(hop)) cat.RideTilt = Mathf.DeltaAngle(0f, koi.eulerAngles.z); yield return null; }

            // The cat leaps ashore while the fish falls back into its own water.
            Vector3 off = hop.position; bool riding = cat.IsCarriedBy(hop), dry = true; float a = 0f;
            if (riding) { cat.Riding = false; cat.Tumble(); ArpeggioMusicManager.Instance?.PlayHarmonicJump(true); GameFeelManager.Instance?.SpawnSoundRing(off, new Color(0.75f, 0.95f, 1f), 2.4f, 0.4f); }
            while (riding || koi.position.y > waterY - 9f)
            {
                r += Time.deltaTime / duration; Place(r); if (dry && koi.position.y < waterY + 1.5f) { dry = false; Splash(koi.position.x); }
                if (riding && (riding = cat.IsCarriedBy(hop)))
                {
                    a += Time.deltaTime / 0.7f; hop.position = Vector3.Lerp(off, landing, a) + Vector3.up * Mathf.Sin(Mathf.Clamp01(a) * Mathf.PI) * 1.8f;
                    if (a >= 1f) { riding = false; cat.EndCarried(landing); GameFeelManager.Instance?.Dust(landing, 0f); }
                }
                yield return null;
            }
            Destroy(hop.gameObject); koi.position = _hidden; _busy = false;
        }

        private void Splash(float x)
        {
            WaterTouch.Drop(new Vector3(x, waterY, landing.z), 2f); var fx = GameFeelManager.Instance; if (fx == null) return; var p = new Vector3(x, waterY + 0.2f, landing.z);
            fx.SpawnSparkBurst(p, new Color(0.75f, 0.95f, 1f), 40, 9f, 0.20f); fx.SpawnSoundRing(p, new Color(0.80f, 0.96f, 1f), 5f, 0.7f); fx.Dust(p, 0f, 12, 1.1f, 4.5f);
        }
    }
}
