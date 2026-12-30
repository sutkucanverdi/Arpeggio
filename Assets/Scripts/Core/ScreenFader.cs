using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Persistent smooth black ScreenFader for Ori-style cross-scene transitions
    /// (00_MainMenu -> 01_MountainSanctuary -> 02_BossSanctum).
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        private Image _overlayImage;
        private bool _isTransitioning;

        public bool IsTransitioning => _isTransitioning;

        public static ScreenFader EnsureInstance()
        {
            if (Instance != null) return Instance;

            var go = new GameObject("_ScreenFader");
            var fader = go.AddComponent<ScreenFader>();
            return fader;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            BuildOverlayCanvas();
        }

        private void BuildOverlayCanvas()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var imgGo = new GameObject("FadeOverlay");
            imgGo.transform.SetParent(transform, false);
            var rt = imgGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _overlayImage = imgGo.AddComponent<Image>();
            _overlayImage.color = new Color(0f, 0f, 0f, 0f);
            _overlayImage.raycastTarget = false;
        }

        public void TransitionToScene(string sceneName, float fadeOutDuration = 0.45f, float fadeInDuration = 0.50f)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            StartCoroutine(InTurn(() => TransitionCo(sceneName, fadeOutDuration, fadeInDuration)));
        }

        public void FadeAction(Action midpointAction, float fadeOutDuration = 0.35f, float fadeInDuration = 0.42f, Action onComplete = null)
        {
            StartCoroutine(InTurn(() => FadeActionCo(midpointAction, fadeOutDuration, fadeInDuration, onComplete)));
        }

        /// <summary>
        /// Whoever asks while another fade still runs (the first half second of every scene) waits for a turn. The game has already stopped for this fade:
        /// if it were dropped, nothing would ever start the game again. What a scene asked for ends with that scene.
        /// </summary>
        private IEnumerator InTurn(Func<IEnumerator> fade)
        {
            var asked = SceneManager.GetActiveScene();
            while (_isTransitioning) yield return null;
            if (asked != SceneManager.GetActiveScene()) yield break;
            _isTransitioning = true; yield return fade();
        }

        private IEnumerator FadeActionCo(Action midpointAction, float fadeOutDuration, float fadeInDuration, Action onComplete)
        {
            _isTransitioning = true;
            Time.timeScale = 1f;
            if (_overlayImage != null) _overlayImage.raycastTarget = true;

            yield return FadeAlpha(0f, 1f, fadeOutDuration);
            midpointAction?.Invoke();
            yield return null;
            yield return FadeAlpha(1f, 0f, fadeInDuration);

            if (_overlayImage != null) _overlayImage.raycastTarget = false;
            _isTransitioning = false;
            onComplete?.Invoke();
        }

        private IEnumerator TransitionCo(string sceneName, float fadeOutDuration, float fadeInDuration)
        {
            _isTransitioning = true;
            Time.timeScale = 1f;
            if (_overlayImage != null) _overlayImage.raycastTarget = true;

            yield return FadeAlpha(0f, 1f, fadeOutDuration);
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return FadeAlpha(1f, 0f, fadeInDuration);

            if (_overlayImage != null) _overlayImage.raycastTarget = false;
            _isTransitioning = false;
        }

        private IEnumerator FadeAlpha(float from, float to, float duration)
        {
            if (_overlayImage == null) yield break;
            if (duration <= 0.001f)
            {
                _overlayImage.color = new Color(0f, 0f, 0f, to);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smooth = t * t * (3f - 2f * t);
                _overlayImage.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, smooth));
                yield return null;
            }
            _overlayImage.color = new Color(0f, 0f, 0f, to);
        }
    }
}
