using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Minimal translucent title overlay floating over the live animated cherry-blossom sanctuary.
    /// </summary>
    public class TitleScreenUI : MonoBehaviour
    {
        [SerializeField] private GameObject titleRoot;
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteButtonLabel;
        [SerializeField] private GameObject victoryOverlay;
        [SerializeField] private Button replayButton;

        public void Bind(
            GameObject root, GameObject ctrlPanel,
            Button playBtn, Button ctrlBtn, Button muteBtn, Text muteLbl,
            GameObject vicOverlay, Button replayBtn, Button continueBtn = null)
        {
            titleRoot = root;
            controlsPanel = ctrlPanel;
            playButton = playBtn;
            continueButton = continueBtn;
            controlsButton = ctrlBtn;
            muteButton = muteBtn;
            muteButtonLabel = muteLbl;
            victoryOverlay = vicOverlay;
            replayButton = replayBtn;
        }

        private void Start()
        {
            if (controlsPanel != null)
                foreach (var label in controlsPanel.GetComponentsInChildren<Text>(true))
                    label.text = label.text.Replace("F (Mi)", "F (Re) • Space (Mi)").Replace("K (Si)", "K (La)");
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(OnContinueClicked);
                continueButton.gameObject.SetActive(ArpeggioSession.HasDiskSave());
            }
            if (controlsButton != null) controlsButton.onClick.AddListener(OnToggleControls);
            if (muteButton != null) muteButton.onClick.AddListener(OnToggleMute);
            if (replayButton != null) replayButton.onClick.AddListener(() => GameManager.Instance?.ReturnToMainMenu());

            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (victoryOverlay != null) victoryOverlay.SetActive(false);
            if (muteButtonLabel != null && ArpeggioMusicManager.Instance != null)
                muteButtonLabel.text = ArpeggioMusicManager.Instance.IsMuted ? "Audio: Muted" : "Audio: On";

            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += OnGameStateChanged;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= OnGameStateChanged;
        }

        private void OnPlayClicked()
        {
            if (titleRoot != null) titleRoot.SetActive(false);
            GameManager.Instance?.BeginStoryFromTitle(true);
        }

        private void OnContinueClicked()
        {
            if (titleRoot != null) titleRoot.SetActive(false);
            GameManager.Instance?.ContinueSavedGame();
        }

        private void OnToggleControls()
        {
            if (controlsPanel != null) controlsPanel.SetActive(!controlsPanel.activeSelf);
        }

        private void OnToggleMute()
        {
            ArpeggioMusicManager.Instance?.ToggleMute();
            if (muteButtonLabel != null && ArpeggioMusicManager.Instance != null)
                muteButtonLabel.text = ArpeggioMusicManager.Instance.IsMuted ? "Audio: Muted" : "Audio: On";
        }

        private void OnGameStateChanged()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (victoryOverlay != null)
                victoryOverlay.SetActive(gm.IsVictory && !gm.IsCutsceneOpen);
        }
    }
}
