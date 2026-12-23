using UnityEngine;

namespace Arpeggio
{
    /// <summary>Pillow Town: three kittens sleep under the silence. Wake them all to free La.</summary>
    public class SleepingKitten : MonoBehaviour, IInteractable
    {
        [SerializeField] private string flag = "kitten_0";
        [SerializeField] private GameObject asleep;
        [SerializeField] private GameObject awake;
        [SerializeField] private SacredNotePickup note;
        [SerializeField] private string[] allFlags;

        private bool _woken;
        private float _hop;
        private Vector3 _awakeHome;

        public string Flag => flag;

        public void Configure(string id, GameObject sleepVis, GameObject awakeVis, SacredNotePickup sealedNote, string[] flags)
        {
            flag = id; asleep = sleepVis; awake = awakeVis; note = sealedNote; allFlags = flags;
        }

        private void Start()
        {
            _awakeHome = awake.transform.localPosition;
            _woken = ArpeggioSession.HasFlag(flag);
            asleep.SetActive(!_woken);
            awake.SetActive(_woken);
            if (CountAwake() == allFlags.Length) note?.Unseal();
        }

        private int CountAwake()
        {
            int n = 0;
            foreach (var f in allFlags) if (ArpeggioSession.HasFlag(f)) n++;
            return n;
        }

        private void Update()
        {
            if (!_woken)
            {
                float breath = 1f + Mathf.Sin(Time.time * 1.9f + transform.position.x) * 0.035f;
                asleep.transform.localScale = new Vector3(1f, breath, 1f);
                return;
            }
            _hop += Time.deltaTime;
            float beat = Mathf.Repeat(_hop, 1.5f); // hops on every second beat of the lullaby
            float y = beat < 0.36f ? Mathf.Sin(beat / 0.36f * Mathf.PI) * 0.32f : 0f;
            awake.transform.localPosition = _awakeHome + Vector3.up * y;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_woken && other.TryGetComponent<SamuraiCatController>(out var cat))
                cat.SetNearbyInteractable(this, "Press [E] to wake the *kitten*");
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat)) cat.ClearNearbyInteractable(this);
        }

        public void Interact(SamuraiCatController player)
        {
            if (_woken) return;
            _woken = true;
            ArpeggioSession.SetFlag(flag);
            Quests.Signal("kitten");
            asleep.SetActive(false);
            awake.SetActive(true);
            player.ClearNearbyInteractable(this);
            ArpeggioMusicManager.Instance?.PlayCrit();
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.86f, 0.55f), 16, 3.6f, 0.12f);
            int n = CountAwake();
            if (n >= allFlags.Length)
            {
                note?.Unseal();
                ArpeggioSession.SetFlag("kitten_all");
                GameManager.Instance?.ShowSubtleToast("All three kittens are awake. La is free!", 3.4f);
            }
            else GameManager.Instance?.ShowSubtleToast($"Kitten awake  {n}/{allFlags.Length}", 2.4f);
        }
    }
}
