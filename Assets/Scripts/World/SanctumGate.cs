using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Towering Sanctum Torii Gate sealed by violet mist until all 5 Sacred Notes rest in the cat's pack.
    /// </summary>
    public class SanctumGate : MonoBehaviour
    {
        [SerializeField] private GameObject barrierObject;
        [SerializeField] private Renderer[] socketGems = new Renderer[5];

        private bool _opened;

        public void Configure(GameObject barrier, Renderer[] gems)
        {
            barrierObject = barrier;
            socketGems = gems;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += RefreshSockets;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= RefreshSockets;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= RefreshSockets;
                GameManager.Instance.OnStateChanged += RefreshSockets;
                if (GameManager.Instance.CollectedNoteCount >= 5)
                {
                    _opened = true;
                    if (barrierObject != null) barrierObject.SetActive(false);
                }
            }
            RefreshSockets();
        }

        private void RefreshSockets()
        {
            var gm = GameManager.Instance;
            if (gm == null || socketGems == null) return;
            for (int i = 0; i < socketGems.Length && i < 5; i++)
            {
                if (socketGems[i] == null || socketGems[i].material == null) continue;
                bool lit = gm.HasNote((NoteId)i);
                Color c = lit ? new Color(1f, 0.86f, 0.32f) : new Color(0.24f, 0.22f, 0.30f);
                if (socketGems[i].material.HasProperty("_BaseColor")) socketGems[i].material.SetColor("_BaseColor", c);
                if (socketGems[i].material.HasProperty("_EmissionColor"))
                {
                    socketGems[i].material.EnableKeyword("_EMISSION");
                    socketGems[i].material.SetColor("_EmissionColor", lit ? c * 1.8f : Color.black);
                }
            }
        }

        public void UnsealGate()
        {
            if (_opened) return;
            _opened = true;
            if (barrierObject != null) barrierObject.SetActive(false);
            GameFeelManager.Instance?.SpawnSoundRing(transform.position + Vector3.up * 2.5f, new Color(1f, 0.86f, 0.35f), 5.5f, 0.7f);
            RefreshSockets();
        }
    }
}
