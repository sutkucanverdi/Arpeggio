using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// A moon gate with an instrument in it. Whoever takes the instrument learns its skill: flute, biwa or drum.
    /// </summary>
    public class AbilityShrine : MonoBehaviour, IInteractable
    {
        [SerializeField] private AbilityType grantsAbility = AbilityType.WindDash;
        [SerializeField] private string promptLabel = "[E] Attune Wind Dash Shrine";
        [SerializeField] private Renderer instrument;
        [SerializeField] private Light glow;
        [SerializeField] private GameObject beam; // light over the gate, seen from far away

        /// <summary>An instrument is on its way into the pack, and its card comes next.</summary>
        public static bool Giving { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => Giving = false;
        private void OnDisable() { if (_claimed && _given < 1f) Giving = false; }

        private bool _claimed;
        private float _given; private Vector3 _home; private SamuraiCatController _to; private float _note;
        public AbilityType GrantsAbility => grantsAbility;
        public bool IsClaimed => _claimed;

        public void Configure(AbilityType ability, string prompt, Renderer tool, Light lamp, GameObject ray)
        {
            grantsAbility = ability;
            promptLabel = prompt;
            instrument = tool;
            glow = lamp; beam = ray;
        }

        private void Start()
        {
            _home = instrument.transform.localPosition;
            bool alreadyUnlocked =
                (grantsAbility == AbilityType.WindDash && ArpeggioSession.WindDashUnlocked) ||
                (grantsAbility == AbilityType.SpiritArc && ArpeggioSession.SpiritArcUnlocked) ||
                (grantsAbility == AbilityType.ChordSmash && ArpeggioSession.ChordSmashUnlocked);
            if (alreadyUnlocked) { _claimed = true; _given = 1f; instrument.gameObject.SetActive(false); glow.intensity = 0.5f; beam.SetActive(false); }
        }

        private void Update()
        {
            if (_given >= 1f) return; var t = instrument.transform;
            if (!_claimed)
            {
                t.localPosition = _home + Vector3.up * Mathf.Sin(Time.time * 1.7f) * 0.10f; t.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.8f) * 26f, 0f); glow.intensity = 2.6f + Mathf.Sin(Time.time * 2.3f) * 0.6f;
                if ((_note -= Time.deltaTime) < 0f) { _note = 0.75f; GameFeelManager.Instance?.Notes(t.position + new Vector3(Random.Range(-0.8f, 0.8f), 0.5f, -0.3f), new Color(0.62f, 0.92f, 1f)); }
                return;
            }
            // The instrument flies into the cat's pack.
            _given = Mathf.Min(1f, _given + Time.deltaTime / 0.9f); float e = UiKit.Ease(_given); Vector3 from = transform.TransformPoint(_home); t.position = Vector3.Lerp(from, _to.GetSackWorldPosition(), e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 1.2f; t.localScale = Vector3.one * Mathf.Lerp(1f, 0.05f, e * e); t.Rotate(0f, 0f, Time.deltaTime * 520f);
            glow.intensity = Mathf.Lerp(6f, 0.5f, _given); if (_given >= 1f) { Giving = false; instrument.gameObject.SetActive(false); _to.PulseBackpackSack(); GameFeelManager.Instance?.SpawnSparkBurst(_to.GetSackWorldPosition(), new Color(0.62f, 0.94f, 1f), 18, 4.6f, 0.13f); SkillCard.Instance?.Show(grantsAbility); }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_claimed) return;
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
            {
                cat.SetNearbyInteractable(this, promptLabel);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
            {
                cat.ClearNearbyInteractable(this);
            }
        }

        public void Interact(SamuraiCatController player)
        {
            if (_claimed) return;
            _claimed = Giving = true; beam.SetActive(false);
            player.ClearNearbyInteractable(this);
            GameManager.Instance?.UnlockAbility(grantsAbility);
            GameFeelManager.Instance?.SpawnSoundRing(transform.position + Vector3.up * 1.3f, new Color(0.45f, 0.95f, 1f), 3.6f, 0.5f);

            _to = player;
        }
    }
}
