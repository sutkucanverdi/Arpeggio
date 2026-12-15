using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Animated Colorized Manga Comic Cutscene Player:
    /// Renders our watercolor-manga story panels inside crisp manga frames with layered 2.5D/3D motion:
    /// - Smooth Ken Burns zoom & horizontal pan on the panel art
    /// - Subtle 3D perspective depth tilt (rotates gently like a living layered comic sheet)
    /// - Foreground drifting cherry-blossom petals at faster parallax speed
    /// - Stylized manga caption / dialogue box with smooth typewriter reveal
    /// </summary>
    public class LayeredMangaCutsceneUI : MonoBehaviour
    {
        [System.Serializable]
        public class MangaPanelData
        {
            public Texture2D artwork;
            public string speakerTag;
            [TextArea(2, 4)] public string caption;
            public Vector2 panStart = new Vector2(-18f, 0f);
            public Vector2 panEnd = new Vector2(18f, 4f);
            public float zoomStart = 1.06f;
            public float zoomEnd = 1.14f;
            public float tiltDegrees = 2.4f;
        }

        [Header("Cutscene Sequences")]
        [SerializeField] private MangaPanelData[] introPanels;
        [SerializeField] private MangaPanelData[] preBossPanels;
        [SerializeField] private MangaPanelData[] victoryPanels;

        [Header("UI Layers")]
        [SerializeField] private GameObject rootObj;
        [SerializeField] private CanvasGroup rootFade;
        [SerializeField] private RectTransform frameContainer3D;
        [SerializeField] private RawImage panelArtworkImage;
        [SerializeField] private RectTransform[] foregroundPetals;
        [SerializeField] private Text chapterHeaderText;
        [SerializeField] private Text speakerText;
        [SerializeField] private Text captionText;
        [SerializeField] private Text continueHintText;

        private bool _playing;
        private bool _advanceRequested;
        private bool _skipRequested;
        private Vector2[] _petalVelocities;

        public void ConfigurePanels(MangaPanelData[] intro, MangaPanelData[] preBoss, MangaPanelData[] victory)
        {
            introPanels = intro;
            preBossPanels = preBoss;
            victoryPanels = victory;
        }

        public void BindUI(
            GameObject root, CanvasGroup fade, RectTransform frame3D, RawImage artImg,
            RectTransform[] petals, Text header, Text speaker, Text caption, Text hint)
        {
            rootObj = root;
            rootFade = fade;
            frameContainer3D = frame3D;
            panelArtworkImage = artImg;
            foregroundPetals = petals;
            chapterHeaderText = header;
            speakerText = speaker;
            captionText = caption;
            continueHintText = hint;
        }

        private void Start()
        {
            EnsurePetalsInitialized();
            if (rootObj != null && !_playing) rootObj.SetActive(false);
        }

        private void EnsurePetalsInitialized()
        {
            if (_petalVelocities != null || foregroundPetals == null) return;
            _petalVelocities = new Vector2[foregroundPetals.Length];
            for (int i = 0; i < foregroundPetals.Length; i++)
            {
                if (foregroundPetals[i] != null && foregroundPetals[i].TryGetComponent<Image>(out var im))
                    im.sprite = ProceduralUiIcons.Petal;
                _petalVelocities[i] = new Vector2(UnityEngine.Random.Range(-75f, -35f), UnityEngine.Random.Range(-42f, -18f));
            }
        }

        private void Update()
        {
            if (!_playing) return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
                || (mouse != null && mouse.leftButton.wasPressedThisFrame))
            {
                _advanceRequested = true;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                _skipRequested = true;
            }

            // Animate foreground parallax petals across the top layer
            if (foregroundPetals != null && _petalVelocities != null)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < foregroundPetals.Length; i++)
                {
                    var p = foregroundPetals[i];
                    if (p == null) continue;
                    Vector2 pos = p.anchoredPosition + _petalVelocities[i] * dt;
                    pos.y += Mathf.Sin(Time.unscaledTime * 2.4f + i) * 18f * dt;
                    if (pos.x < -1020f) pos.x = 1020f;
                    if (pos.y < -600f) pos.y = 600f;
                    p.anchoredPosition = pos;
                    p.Rotate(0f, 0f, 28f * dt);
                }
            }
        }

        public void PlayCutscene(CutsceneId id, Action onComplete)
        {
            MangaPanelData[] seq = id == CutsceneId.Intro ? introPanels
                                 : id == CutsceneId.PreBoss ? preBossPanels
                                 : victoryPanels;

            string title = id == CutsceneId.Intro ? "PROLOGUE  —  THE SILENCED SANCTUARY"
                         : id == CutsceneId.PreBoss ? "ACT II  —  SHOGUN KUROKIBA"
                         : "EPILOGUE  —  ARPEGGIO RESTORED";

            if (seq == null || seq.Length == 0 || rootObj == null)
            {
                onComplete?.Invoke();
                return;
            }

            _playing = true;
            if (!rootObj.activeSelf) rootObj.SetActive(true);
            EnsurePetalsInitialized();
            StartCoroutine(RunSequence(seq, title, onComplete));
        }

        private IEnumerator RunSequence(MangaPanelData[] seq, string header, Action onComplete)
        {
            _playing = true;
            _skipRequested = false;
            rootObj.SetActive(true);
            if (chapterHeaderText != null) chapterHeaderText.text = header;

            // Fade in container
            yield return FadeCanvas(0f, 1f, 0.38f);

            for (int i = 0; i < seq.Length && !_skipRequested; i++)
            {
                var panel = seq[i];
                _advanceRequested = false;

                if (panelArtworkImage != null) panelArtworkImage.texture = panel.artwork;
                if (speakerText != null) speakerText.text = panel.speakerTag ?? string.Empty;
                if (captionText != null) captionText.text = string.Empty;
                if (continueHintText != null)
                    continueHintText.text = $"PANEL {i + 1}/{seq.Length}   •   [SPACE / CLICK] CONTINUE   •   [ESC] SKIP";

                float elapsed = 0f;
                float animDur = 6.5f;
                string fullText = panel.caption ?? string.Empty;
                float typeSpeed = 44f; // chars/sec

                while (!_advanceRequested && !_skipRequested)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / animDur);
                    float smooth = t * t * (3f - 2f * t);

                    // Layered 2.5D/3D Manga Panel Drift + Perspective Tilt
                    if (panelArtworkImage != null)
                    {
                        var rt = panelArtworkImage.rectTransform;
                        rt.anchoredPosition = Vector2.Lerp(panel.panStart, panel.panEnd, smooth);
                        rt.localScale = Vector3.one * Mathf.Lerp(panel.zoomStart, panel.zoomEnd, smooth);
                    }
                    if (frameContainer3D != null)
                    {
                        float swayY = Mathf.Sin(elapsed * 0.65f) * panel.tiltDegrees;
                        float swayX = Mathf.Cos(elapsed * 0.45f) * (panel.tiltDegrees * 0.45f);
                        frameContainer3D.localRotation = Quaternion.Euler(swayX, swayY, Mathf.Lerp(-0.7f, 0.7f, smooth));
                    }

                    // Typewriter reveal
                    if (captionText != null)
                    {
                        int chars = Mathf.Clamp(Mathf.FloorToInt(elapsed * typeSpeed), 0, fullText.Length);
                        captionText.text = fullText.Substring(0, chars);
                    }

                    yield return null;
                }

                // If user clicked mid-typewriter, reveal full text and wait 0.25s unless skipped
                if (!_skipRequested && captionText != null && captionText.text.Length < fullText.Length)
                {
                    captionText.text = fullText;
                    _advanceRequested = false;
                    float wait = 0f;
                    while (!_advanceRequested && !_skipRequested && wait < 4.5f)
                    {
                        wait += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }
            }

            yield return FadeCanvas(1f, 0f, 0.35f);
            rootObj.SetActive(false);
            _playing = false;
            onComplete?.Invoke();
        }

        private IEnumerator FadeCanvas(float from, float to, float dur)
        {
            if (rootFade == null) yield break;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                rootFade.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
                yield return null;
            }
            rootFade.alpha = to;
        }
    }
}
