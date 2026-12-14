using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Updates active sanctuary zone, reveals fog-of-war on the Ori World Map, and triggers Pre-Boss story.
    /// </summary>
    public class ZoneTrigger : MonoBehaviour
    {
        [SerializeField] private SanctuaryZone zone = SanctuaryZone.SpringGarden;

        public void Configure(SanctuaryZone z) => zone = z;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<SamuraiCatController>() != null)
            {
                GameManager.Instance?.EnterZone(zone);
            }
        }
    }
}
