using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Ori-style Spirit Well / Resonance Save Shrine.
    /// Pressing [E] near a Spirit Well kindles it as the active respawn checkpoint,
    /// restores full Life and Energy, and saves all collected Notes & Abilities to disk.
    /// </summary>
    public class SpiritSaveWell : MonoBehaviour, IInteractable
    {
        [SerializeField] private string wellId = "CourtyardWell";
        [SerializeField] private string wellDisplayName = "Courtyard Spirit Well";
        [SerializeField] private bool isDefaultStartingWell;
        [SerializeField] private Transform crystalTransform;
        [SerializeField] private Renderer crystalRenderer;
        [SerializeField] private Light wellLight;

        private bool _isActiveCheckpoint;
        private Vector3 _crystalBaseLocalPos;

        public string WellId => wellId;
        public string WellDisplayName => wellDisplayName;
        public bool IsDefaultStartingWell => isDefaultStartingWell;
        public bool IsActiveCheckpoint => _isActiveCheckpoint;
        public Vector3 RespawnPosition => new Vector3(transform.position.x, transform.position.y + 0.55f, 0f);

        public void Configure(string id, string displayName, bool defaultStart, Transform crystalT, Renderer crystalRend, Light pointLight)
        {
            wellId = id;
            wellDisplayName = displayName;
            isDefaultStartingWell = defaultStart;
            crystalTransform = crystalT;
            crystalRenderer = crystalRend;
            wellLight = pointLight;
        }

        private void Start()
        {
            if (crystalTransform != null)
                _crystalBaseLocalPos = crystalTransform.localPosition;

            bool matchesSaved = ArpeggioSession.HasCheckpoint && ArpeggioSession.CheckpointWellId == wellId;
            if (matchesSaved || (!ArpeggioSession.HasCheckpoint && isDefaultStartingWell))
            {
                SetVisualActive(true);
                if (!ArpeggioSession.HasCheckpoint && isDefaultStartingWell)
                {
                    ArpeggioSession.SetInitialCheckpoint(
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                        wellId,
                        wellDisplayName,
                        RespawnPosition);
                }
            }
            else
            {
                SetVisualActive(false);
            }
        }

        private void Update()
        {
            if (crystalTransform != null)
            {
                float speed = _isActiveCheckpoint ? 2.6f : 1.5f;
                float bob = Mathf.Sin(Time.time * speed + transform.position.x * 0.2f) * 0.14f;
                crystalTransform.localPosition = _crystalBaseLocalPos + Vector3.up * bob;
                crystalTransform.Rotate(0f, (_isActiveCheckpoint ? 65f : 28f) * Time.deltaTime, 0f, Space.World);
            }
            if (wellLight != null && _isActiveCheckpoint)
            {
                wellLight.intensity = 3.2f + Mathf.Sin(Time.time * 3.0f) * 0.45f;
            }
        }

        public void SetVisualActive(bool active)
        {
            _isActiveCheckpoint = active;
            if (crystalRenderer != null && crystalRenderer.material != null)
            {
                var m = crystalRenderer.material;
                Color baseCol = active ? new Color(1.0f, 0.88f, 0.42f) : new Color(0.45f, 0.86f, 0.98f);
                Color emCol = active ? new Color(1.0f, 0.82f, 0.28f) * 2.2f : new Color(0.30f, 0.72f, 0.92f) * 0.9f;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emCol);
            }
            if (wellLight != null)
            {
                wellLight.color = active ? new Color(1f, 0.88f, 0.48f) : new Color(0.45f, 0.88f, 1f);
                wellLight.intensity = active ? 3.2f : 1.5f;
                wellLight.range = active ? 11.5f : 7.5f;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out var cat))
            {
                string prompt = _isActiveCheckpoint
                    ? $"[E] Rest & Save at {wellDisplayName}"
                    : $"[E] Kindle {wellDisplayName} (Save & Restore)";
                cat.SetNearbyInteractable(this, prompt);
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
            GameManager.Instance?.ActivateSpiritWell(this);
            if (player != null)
            {
                player.SetNearbyInteractable(this, $"[E] Rest & Save at {wellDisplayName}");
            }
        }
    }
}
