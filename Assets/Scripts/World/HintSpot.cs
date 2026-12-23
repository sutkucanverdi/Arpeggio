using UnityEngine;

namespace Arpeggio
{
    /// <summary>Teaches one thing at the place where it is needed. Goes quiet once the thing is done.</summary>
    public class HintSpot : MonoBehaviour
    {
        [SerializeField] private string text;
        [SerializeField] private string doneFlag;      // world flag that retires the hint
        [SerializeField] private int needsAbility = -1; // if locked, lockedText is shown instead
        [SerializeField] private string lockedText;

        private bool _inside;
        private Collider _area;

        private void Awake() => _area = GetComponent<Collider>();

        // A respawn or map travel moves the cat without an exit event.
        private void Update()
        {
            if (!_inside) return;
            var cat = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (cat != null && Mathf.Abs(cat.transform.position.x - _area.bounds.center.x) > _area.bounds.extents.x + 1f) Leave();
        }

        public void Configure(string message, string flag = "", int ability = -1, string locked = "")
        {
            text = message; doneFlag = flag; needsAbility = ability; lockedText = locked;
        }

        private bool Done => !string.IsNullOrEmpty(doneFlag) && ArpeggioSession.HasFlag(doneFlag);

        private void OnTriggerStay(Collider other)
        {
            if (!other.TryGetComponent<SamuraiCatController>(out _) || GameManager.Instance == null) return;
            if (Done) { Leave(); return; }
            _inside = true;
            bool locked = needsAbility >= 0 && !GameManager.Instance.IsAbilityUnlocked((AbilityType)needsAbility);
            GameManager.Instance.SetHint(this, locked ? lockedText : text);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<SamuraiCatController>(out _)) Leave();
        }

        private void Leave()
        {
            if (!_inside) return;
            _inside = false;
            GameManager.Instance?.SetHint(this, string.Empty);
        }
    }
}
