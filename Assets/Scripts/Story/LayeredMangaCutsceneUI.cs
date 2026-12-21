using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// 3-Layer Animated Colorized Manga Comic Cutscene Player:
    /// - Back Layer: Painted watercolor-manga panel with slow Ken Burns pan/zoom inside a 3D-tilting frame.
    /// - Mid-Foreground Layer: Independent cutout characters (Samurai Cat, Shogun Kurokiba, Beast Bandits)
    ///   sliding smoothly at 2.4x parallax speed across the panel like a living anime-manga motion comic!
    /// - Front Layer: Fast drifting cherry-blossom petals & stylized dialogue caption with typewriter reveal.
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

            [Header("Sliding Foreground Layer 1 (Left / Hero Cutout)")]
            public Sprite fgLeftSprite;
            public Vector2 fgLeftStart = new Vector2(-420f, -60f);
            public Vector2 fgLeftEnd = new Vector2(-260f, -20f);
            public float fgLeftScale = 1.0f;

            [Header("Sliding Foreground Layer 2 (Right / Enemy Cutout)")]
            public Sprite fgRightSprite;
            public Vector2 fgRightStart = new Vector2(440f, -40f);
            public Vector2 fgRightEnd = new Vector2(280f, -10f);
            public float fgRightScale = 1.0f;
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
        [SerializeField] private Image fgLeftImage;
        [SerializeField] private Image fgRightImage;
        [SerializeField] private RectTransform[] foregroundPetals;
        [SerializeField] private Text chapterHeaderText;
        [SerializeField] private Text speakerText;
        [SerializeField] private Text captionText;
        [SerializeField] private Text continueHintText;

        private bool _playing;
        private bool _advanceRequested;
        private bool _skipRequested;
        private bool _petalsInitialized;
        private Vector2[] _petalVelocities;

        public void ConfigurePanels(MangaPanelData[] intro, MangaPanelData[] preBoss, MangaPanelData[] victory)
        {
            introPanels = intro;
            preBossPanels = preBoss;
            victoryPanels = victory;
        }

        public void BindUI(
            GameObject root, CanvasGroup fade, RectTransform frame3D, RawImage artImg,
            Image fgLeft, Image fgRight,
            RectTransform[] petals, Text header, Text speaker, Text caption, Text hint)
        {
            rootObj = root;
            rootFade = fade;
            frameContainer3D = frame3D;
            panelArtworkImage = artImg;
            fgLeftImage = fgLeft;
            fgRightImage = fgRight;
            foregroundPetals = petals;
            chapterHeaderText = header;
            speakerText = speaker;
            captionText = caption;
            continueHintText = hint;
        }

        private void Awake() => EnsurePetalsInitialized();

        private void Start()
        {
            EnsurePetalsInitialized();
            if (!_playing && rootObj != null) rootObj.SetActive(false);
        }

        private void EnsurePetalsInitialized()
        {
            if (_petalsInitialized || foregroundPetals == null) return;
            _petalsInitialized = true;
            _petalVelocities = new Vector2[foregroundPetals.Length];
            for (int i = 0; i < foregroundPetals.Length; i++)
            {
                if (foregroundPetals[i] != null && foregroundPetals[i].TryGetComponent<Image>(out var im))
                    im.sprite = ProceduralUiIcons.Petal;
                _petalVelocities[i] = new Vector2(UnityEngine.Random.Range(-85f, -40f), UnityEngine.Random.Range(-48f, -20f));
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
                _skipRequested = true;

            if (foregroundPetals != null && _petalVelocities != null)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < foregroundPetals.Length; i++)
                {
                    var p = foregroundPetals[i];
                    if (p == null) continue;
                    Vector2 pos = p.anchoredPosition + _petalVelocities[i] * dt;
                    pos.y += Mathf.Sin(Time.unscaledTime * 2.5f + i) * 20f * dt;
                    if (pos.x < -1020f) pos.x = 1020f;
                    if (pos.y < -600f) pos.y = 600f;
                    p.anchoredPosition = pos;
                    p.Rotate(0f, 0f, 32f * dt);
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

            yield return FadeCanvas(0f, 1f, 0.36f);

            for (int i = 0; i < seq.Length && !_skipRequested; i++)
            {
                var panel = seq[i];
                _advanceRequested = false;

                if (panelArtworkImage != null) panelArtworkImage.texture = panel.artwork;
                SetupForegroundCutout(fgLeftImage, panel.fgLeftSprite, panel.fgLeftStart, panel.fgLeftScale);
                SetupForegroundCutout(fgRightImage, panel.fgRightSprite, panel.fgRightStart, panel.fgRightScale);

                if (speakerText != null) speakerText.text = panel.speakerTag ?? string.Empty;
                if (captionText != null) captionText.text = string.Empty;
                if (continueHintText != null)
                    continueHintText.text = $"PANEL {i + 1}/{seq.Length}   •   [SPACE / CLICK] CONTINUE   •   [ESC] SKIP";

                float elapsed = 0f;
                float animDur = 6.2f;
                string fullText = panel.caption ?? string.Empty;
                if (fullText.StartsWith("Once, this valley"))
                    fullText = "Each night, four towns played a lullaby together. Then the Guardian stole one voice from each. By dawn, even the river had forgotten its song.";
                if (fullText.StartsWith("With his master"))
                    fullText = "One note still trembled in his master's flute: Do. Kuro-Neko would bring each town its voice back, then play their lullaby at the summit.";
                float typeSpeed = 44f;

                while (!_advanceRequested && !_skipRequested)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / animDur);
                    float smooth = t * t * (3f - 2f * t);
                    float fgEase = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / 4.2f), 3f);

                    // Back Layer: slow painterly drift & Ken Burns zoom
                    if (panelArtworkImage != null)
                    {
                        var rt = panelArtworkImage.rectTransform;
                        rt.anchoredPosition = Vector2.Lerp(panel.panStart, panel.panEnd, smooth);
                        rt.localScale = Vector3.one * Mathf.Lerp(panel.zoomStart, panel.zoomEnd, smooth);
                    }

                    // Mid-Foreground Layers: independent anime parallax cutout slide + gentle breathing!
                    AnimateForegroundCutout(fgLeftImage, panel.fgLeftSprite, panel.fgLeftStart, panel.fgLeftEnd, panel.fgLeftScale, fgEase, elapsed, 0f);
                    AnimateForegroundCutout(fgRightImage, panel.fgRightSprite, panel.fgRightStart, panel.fgRightEnd, panel.fgRightScale, fgEase, elapsed, 1.4f);

                    // 3D Manga Frame subtle depth sway
                    if (frameContainer3D != null)
                    {
                        float swayY = Mathf.Sin(elapsed * 0.65f) * panel.tiltDegrees;
                        float swayX = Mathf.Cos(elapsed * 0.45f) * (panel.tiltDegrees * 0.45f);
                        frameContainer3D.localRotation = Quaternion.Euler(swayX, swayY, Mathf.Lerp(-0.75f, 0.75f, smooth));
                    }

                    if (captionText != null)
                    {
                        int chars = Mathf.Clamp(Mathf.FloorToInt(elapsed * typeSpeed), 0, fullText.Length);
                        captionText.text = fullText.Substring(0, chars);
                    }

                    yield return null;
                }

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

            yield return FadeCanvas(1f, 0f, 0.34f);
            rootObj.SetActive(false);
            _playing = false;
            onComplete?.Invoke();
        }

        private static void SetupForegroundCutout(Image img, Sprite spr, Vector2 startPos, float scale)
        {
            if (img == null) return;
            bool has = spr != null;
            img.gameObject.SetActive(has);
            if (!has) return;
            img.sprite = spr;
            img.preserveAspect = true;
            img.rectTransform.anchoredPosition = startPos;
            img.rectTransform.localScale = Vector3.one * scale;
            img.color = new Color(1f, 1f, 1f, 0f);
        }

        private static void AnimateForegroundCutout(Image img, Sprite spr, Vector2 startPos, Vector2 endPos, float scale, float ease, float elapsed, float phase)
        {
            if (img == null || spr == null) return;
            float bob = Mathf.Sin(elapsed * 1.9f + phase) * 8f;
            img.rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, ease) + new Vector2(0f, bob);
            img.rectTransform.localScale = Vector3.one * (scale * Mathf.Lerp(0.96f, 1.04f, ease));
            float alpha = Mathf.Clamp01(elapsed / 0.45f);
            img.color = new Color(1f, 1f, 1f, alpha);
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
