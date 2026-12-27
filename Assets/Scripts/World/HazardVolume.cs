using UnityEngine;

namespace Arpeggio
{
    /// <summary>Water, clouds and pits: costs one Life and puts the cat back on the last solid ground.</summary>
    public class HazardVolume : MonoBehaviour
    {
        [SerializeField] private Color splashColor = new Color(0.65f, 0.92f, 1f);

        [SerializeField] private bool gentle; // carries the cat back without taking a Life

        public void Configure(Color splash, bool soft = false) { splashColor = splash; gentle = soft; }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent<SamuraiCatController>(out var cat) || cat.IsCarried) return;
            GameFeelManager.Instance?.SpawnSparkBurst(cat.transform.position + Vector3.up * 0.4f, splashColor, 22, 6.5f, 0.16f);
            WaterTouch.Drop(cat.transform.position, 1.6f);
            cat.HazardRespawn(gentle);
        }
    }
}
