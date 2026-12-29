using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Arpeggio
{
    /// <summary>
    /// Three levels of picture quality. The first start guesses the level from the graphics card. If the game still runs slowly it goes one level down
    /// by itself and says so, but only until the player has chosen a level in the settings.
    /// </summary>
    public class PictureQuality : MonoBehaviour
    {
        private static readonly string[] Levels = { "PC Low", "PC Medium", "PC" }, Names = { "Low", "Medium", "High" };
        private const string Key = "arpeggio_quality", ChosenKey = "arpeggio_quality_chosen";
        private const float Settle = 5f, Window = 6f, TooSlow = 40f; // seconds, seconds, frames per second

        private static int _level = 2, _before = -1; private static bool _chosen;
        private float _calm, _time; private int _frames; private string _scene = "";

        public static int Level => _level;
        public static string Name => Names[_level];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            _before = QualitySettings.GetQualityLevel(); Application.quitting -= Restore; Application.quitting += Restore; SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
            Apply(PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) : Guess(SystemInfo.graphicsDeviceName, SystemInfo.graphicsDeviceVendorID, SystemInfo.graphicsMemorySize));
            _chosen = PlayerPrefs.GetInt(ChosenKey, 0) == 1; var go = new GameObject("PictureQuality"); DontDestroyOnLoad(go); go.AddComponent<PictureQuality>();
        }

        private static void Restore() { if (Application.isEditor && _before >= 0) QualitySettings.SetQualityLevel(_before, true); } // the project keeps its own level

        /// <summary>Graphics built into the processor start low, small cards in the middle, everything else high.</summary>
        public static int Guess(string card, int vendor, int memory)
        {
            const int Intel = 0x8086, Amd = 0x1002; card ??= "";
            if (vendor == Intel && card.IndexOf("Arc", StringComparison.Ordinal) < 0) return 0;
            if (vendor == Amd && (card.EndsWith("Graphics", StringComparison.Ordinal) || card.IndexOf("Vega", StringComparison.Ordinal) >= 0)) return 0;
            return memory < 2100 ? 0 : memory < 3500 ? 1 : 2;
        }

        /// <summary>The player's own choice: from now on nothing changes by itself.</summary>
        public static void Choose(int step) { Apply((_level + step + Names.Length) % Names.Length); PlayerPrefs.SetInt(Key, _level); PlayerPrefs.SetInt(ChosenKey, 1); _chosen = true; }

        private static void Apply(int level)
        {
            _level = Mathf.Clamp(level, 0, Names.Length - 1); int i = Array.IndexOf(QualitySettings.names, Levels[_level]); if (i >= 0 && i != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(i, true); Smooth();
        }

        private static void Loaded(Scene scene, LoadSceneMode mode) => Smooth();

        /// <summary>Clean edges: the thorough filter where there is room for it, the cheap one on the lowest level.</summary>
        private static void Smooth()
        {
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Include))
                if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var data)) { data.antialiasing = _level == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = _level == 2 ? AntialiasingQuality.High : AntialiasingQuality.Medium; }
        }

        private void Update()
        {
            if (_level == 0 || _chosen) { enabled = false; return; }
            var gm = GameManager.Instance; string scene = gm != null ? gm.gameObject.scene.name : "";
            if (gm == null || !gm.IsGameplayActive || !Application.isFocused || scene != _scene) { _scene = scene; _calm = _time = 0f; _frames = 0; return; }
            float dt = Time.unscaledDeltaTime; if ((_calm += dt) < Settle) return; // a scene that has just been loaded always stumbles at first
            _time += dt; _frames++; if (_time < Window) return; float fps = _frames / _time; _time = 0f; _frames = 0;
            if (fps >= TooSlow || Screen.currentResolution.refreshRateRatio.value < 50.0) return;
            Apply(_level - 1); PlayerPrefs.SetInt(Key, _level); _calm = 0f; gm.ShowSubtleToast("The picture is *lighter* now, so that the game runs smoothly. The settings can change it back.", 5f);
        }
    }
}
