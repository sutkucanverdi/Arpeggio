using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Glowing cyan spirit shrine unlocking Wind Dash, Spirit Arc, or Chord Smash.
    /// </summary>
    public class AbilityShrine : MonoBehaviour, IInteractable
    {
        [SerializeField] private AbilityType grantsAbility = AbilityType.WindDash;
        [SerializeField] private string promptLabel = "[E] Attune Wind Dash Shrine";
        [SerializeField] private Renderer crystalRenderer;

        private bool _claimed;
        public AbilityType GrantsAbility => grantsAbility;
        public bool IsClaimed => _claimed;

        public void Configure(AbilityType ability, string prompt, Renderer crystal)
        {
            grantsAbility = ability;
            promptLabel = prompt;
            crystalRenderer = crystal;
        }

        private void Start()
        {
            bool alreadyUnlocked =
                (grantsAbility == AbilityType.WindDash && ArpeggioSession.WindDashUnlocked) ||
                (grantsAbility == AbilityType.SpiritArc && ArpeggioSession.SpiritArcUnlocked) ||
                (grantsAbility == AbilityType.ChordSmash && ArpeggioSession.ChordSmashUnlocked);

            if (alreadyUnlocked)
            {
                _claimed = true;
                if (crystalRenderer != null && crystalRenderer.material != null)
                {
                    var m = crystalRenderer.material;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.35f, 0.45f, 0.52f));
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                }
            }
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
            _claimed = true;
            player.ClearNearbyInteractable(this);
            GameManager.Instance?.UnlockAbility(grantsAbility);
            GameFeelManager.Instance?.SpawnSoundRing(transform.position + Vector3.up * 1.3f, new Color(0.45f, 0.95f, 1f), 3.6f, 0.5f);

            if (crystalRenderer != null && crystalRenderer.material != null)
            {
                var m = crystalRenderer.material;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.35f, 0.45f, 0.52f));
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            }
        }
    }
}
