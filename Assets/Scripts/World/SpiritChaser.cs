using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Bamboo Pass: the hollow dragon that hunts sound. It rises out of the mist when the cat runs onto the rafts and stays
    /// in sight behind it: the further ahead the cat is, the faster it flies. It gives up at the next island.
    /// </summary>
    public class SpiritChaser : MonoBehaviour
    {
        [SerializeField] private HollowDragon dragon;
        [SerializeField] private float startX, endX;
        [SerializeField] private float headStart = 8.6f;
        [SerializeField] private float maxGap = 6.2f;
        [SerializeField] private CollapsingPlatform[] rafts;

        private const float Bite = 2.3f; // from the middle of its head to its teeth

        private SamuraiCatController _cat;
        private bool _hunting;
        private float _x, _y, _rise, _leave, _snap, _growl;

        public bool IsHunting => _hunting;
        private static SpiritChaser _current;
        /// <summary>Is the hollow dragon after the cat right now?</summary>
        public static bool Hunting => _current != null && _current._hunting;
        /// <summary>For tests: how far its teeth are behind the cat.</summary>
        public float Gap => _cat != null ? _cat.transform.position.x - _x - Bite : 99f;
        public HollowDragon Dragon => dragon;

        public void Configure(HollowDragon body, float fromX, float toX, CollapsingPlatform[] raftList)
        {
            dragon = body; startX = fromX; endX = toX; rafts = raftList;
        }

        private void Start()
        {
            _cat = FindAnyObjectByType<SamuraiCatController>();
            if (_cat != null) _cat.HazardRespawned += ResetHunt;
        }

        private void OnDestroy()
        {
            if (_cat != null) _cat.HazardRespawned -= ResetHunt;
        }

        public void ResetHunt()
        {
            if (_hunting) _leave = 1.5f; _hunting = false;
            if (rafts != null) foreach (var r in rafts) if (r != null) r.ResetNow();
        }

        /// <summary>The first decks of the Bamboo Crown hang over the last raft. It does not hunt up there.</summary>
        private bool Crown(float x, float y) => rafts != null && rafts.Length > 0 && rafts[rafts.Length - 1] != null && x > endX - 8f && y > rafts[rafts.Length - 1].transform.position.y + 11f;

        private void Update()
        {
            if (_cat == null || (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)) return;
            float dt = Time.deltaTime, cx = _cat.transform.position.x, cy = _cat.transform.position.y;
            bool inside = cx > startX && cx < endX && (rafts == null || rafts.Length == 0 || rafts[0] == null || cy < rafts[0].transform.position.y + 15f) && !Crown(cx, cy);

            if (!_hunting && inside)
            {
                _hunting = true; _current = this; _x = cx - headStart - Bite; _y = cy - 6f; _rise = 0f; _leave = 0f; _growl = 2.4f; _snap = 0f; dragon.Appear(new Vector3(_x, _y, -0.4f), new Vector3(_x - 6f, _y - 9f, 3f));
                GameManager.Instance?.ShowSubtleToast("Something heard you. Run!", 2.2f); ArpeggioMusicManager.Instance?.PlayRoar(); OriFollowCamera.Instance?.Shake(0.22f, 0.9f); GameInput.Rumble(0.6f, 0.3f, 0.6f);
            }
            else if (_hunting && !inside) { ResetHunt(); ArpeggioMusicManager.Instance?.PlayRoar(0.4f); }

            if (!_hunting)
            {
                if (_leave <= 0f) { if (dragon.Shown) dragon.Show(false); return; }
                _leave -= dt; _x += 4f * dt; _y -= Mathf.Lerp(16f, 3f, _leave / 1.5f) * dt; dragon.Pose(new Vector3(_x, _y, -0.4f), 0.15f, dt); return; // it dives back into the mist
            }

            // Far behind it flies faster than the cat runs, close behind it takes its time: always near, never a sure catch.
            float gap = cx - _x - Bite; bool high = cy > _y + 3.2f; _rise = Mathf.MoveTowards(_rise, 1f, dt / 0.8f); float speed = Mathf.Lerp(4.6f, 9.6f, Mathf.InverseLerp(1.0f, 5.6f, gap));
            _x += speed * dt; _x = Mathf.Max(_x, cx - Bite - Mathf.Lerp(headStart, maxGap, _rise)); if (high) _x = Mathf.Min(_x, Mathf.Max(_x - speed * dt, cx - Bite - 1.4f)); // the cat is up in the air: it waits below
            _y = Mathf.Lerp(_y, cy + 1.75f, 1f - Mathf.Exp(-dt * Mathf.Lerp(5.5f, 2.6f, _rise))); gap = cx - _x - Bite; _snap -= dt;
            if ((_growl -= dt) <= 0f) { _growl = Random.Range(2.6f, 4f); ArpeggioMusicManager.Instance?.PlayRoar(0.45f); OriFollowCamera.Instance?.Shake(0.05f, 0.4f); }
            if (gap < 1.9f && _snap <= 0f && !high) { _snap = 0.75f; ArpeggioMusicManager.Instance?.PlaySnap(); }
            float open = high ? 0.35f : Mathf.InverseLerp(5.5f, 1.4f, gap); if (_snap > 0.5f) open = 0f;
            dragon.Pose(new Vector3(_x, _y + Mathf.Sin(Time.time * 2.3f) * 0.32f, -0.4f), open, dt);
            if (gap < 0.15f && Mathf.Abs(cy + 0.8f - _y) < 2.6f) { ArpeggioMusicManager.Instance?.PlaySnap(); OriFollowCamera.Instance?.Shake(0.3f, 0.4f); _cat.HazardRespawn(); }
        }
    }
}
