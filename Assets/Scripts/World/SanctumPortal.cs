using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Glowing Summit Portal placed directly behind the unsealed SanctumGate in 01_MountainSanctuary.
    /// Once all 4 Sacred Notes rest inside Kuro-Neko's woven backpack sack, touching the portal
    /// (or pressing [E]) fades smoothly to black and loads 02_BossSanctum.
    /// </summary>
    public class SanctumPortal : MonoBehaviour, IInteractable
    {
        [SerializeField] private string targetSceneName = GameManager.SceneBossSanctum;
        [SerializeField] private Transform portalRing;
        [SerializeField] private Renderer coreRenderer;
        [SerializeField] private Light portalLight;

        private bool _triggered;
        private bool _isAwakened;

        public void Configure(string targetScene, Transform ring, Renderer core, Light lightComp)
        {
            targetSceneName = targetScene;
            portalRing = ring;
            coreRenderer = core;
            portalLight = lightComp;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += RefreshVisualState;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= RefreshVisualState;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= RefreshVisualState;
                GameManager.Instance.OnStateChanged += RefreshVisualState;
            }
            RefreshVisualState();
        }

        private void Update()
        {
            if (portalRing != null)
            {
                float rotSpeed = _isAwakened ? 42f : 12f;
                portalRing.Rotate(0f, 0f, rotSpeed * Time.deltaTime);
                float pulse = _isAwakened ? 1f + Mathf.Sin(Time.time * 3.4f) * 0.07f : 0.92f;
                portalRing.localScale = Vector3.one * pulse;
            }
        }

        private void RefreshVisualState()
        {
            var gm = GameManager.Instance;
            _isAwakened = gm != null && gm.CollectedNoteCount >= 4;

            if (coreRenderer != null && coreRenderer.material != null)
            {
                Color c = _isAwakened ? new Color(0.45f, 0.96f, 1.0f, 0.72f) : new Color(0.32f, 0.24f, 0.48f, 0.28f);
                var m = coreRenderer.material;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                else m.color = c;
            }

            if (portalLight != null)
            {
                portalLight.color = _isAwakened ? new Color(0.55f, 0.95f, 1.0f) : new Color(0.45f, 0.32f, 0.75f);
                portalLight.intensity = _isAwakened ? 4.2f : 1.1f;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered) return;
            if (!other.TryGetComponent<SamuraiCatController>(out var cat)) return;

            var gm = GameManager.Instance;
            if (gm != null && gm.CollectedNoteCount < 4)
            {
                cat.SetNearbyInteractable(this, $"[E] Summit Portal (Need 4 Sacred Notes: {gm.CollectedNoteCount}/4)");
                gm.ShowSubtleToast($"Recover all 4 Sacred Notes ({gm.CollectedNoteCount}/4) to enter the Summit.", 2.6f);
                return;
            }

            ActivatePortalTransition(cat);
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
            if (_triggered) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.CollectedNoteCount < 4)
            {
                gm.ShowSubtleToast($"Need all 4 Sacred Notes in pack ({gm.CollectedNoteCount}/4).", 2.4f);
                return;
            }
            ActivatePortalTransition(player);
        }

        private void ActivatePortalTransition(SamuraiCatController cat)
        {
            if (_triggered) return;
            _triggered = true;
            if (cat != null) cat.ClearNearbyInteractable(this);

            ArpeggioMusicManager.Instance?.PlayGateUnseal();
            GameFeelManager.Instance?.SpawnSoundRing(transform.position, new Color(0.48f, 0.96f, 1f), 4.5f, 0.5f);
            GameFeelManager.Instance?.SpawnSparkBurst(transform.position, new Color(1f, 0.88f, 0.42f), 22, 6f, 0.16f);

            if (GameManager.Instance != null)
                GameManager.Instance.LoadSceneWithFade(targetSceneName);
            else
                ScreenFader.EnsureInstance().TransitionToScene(targetSceneName);
        }
    }
}
