using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Paints the world map from the world itself: photographs the finished scenes from the side and turns the pictures
    /// into watercolor. Rebuilt with the scenes, so the map always shows what is really there.
    /// </summary>
    public static class MapBaker
    {
        private const string Folder = "Assets/Textures/Map/", PortraitPath = "Assets/Resources/Ui/Portrait_KuroNeko.png";
        private const float X0 = -26f, TileW = 160f, Y0 = -56f, High = 160f, Ppm = 12f; private const int Tiles = 6;
        /// <summary>The summit is its own scene. On the map it stands at the end of the road.</summary>
        public static readonly Vector2 SummitShift = MapPainting.Summit; private static readonly Rect Summit = new Rect(-16f, -14f, 58f, 42f);

        public static List<OriWorldMapUI.Tile> TileList()
        {
            var l = new List<OriWorldMapUI.Tile>();
            for (int i = 0; i < Tiles; i++) l.Add(new OriWorldMapUI.Tile { picture = Ready(Folder + $"Valley_{i}.png"), area = new Rect(X0 + i * TileW, Y0, TileW, High) });
            l.Add(new OriWorldMapUI.Tile { picture = Ready(Folder + "Summit.png"), area = new Rect(Summit.position + SummitShift, Summit.size) }); return l;
        }

        private static Texture2D Ready(string path)
        {
            if (!File.Exists(path)) { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path, new Texture2D(4, 4).EncodeToPNG()); Import(path); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Import(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport); var im = (TextureImporter)AssetImporter.GetAtPath(path);
            if (im.maxTextureSize == 4096 && im.wrapMode == TextureWrapMode.Clamp && im.alphaIsTransparency) return;
            im.maxTextureSize = 4096; im.wrapMode = TextureWrapMode.Clamp; im.alphaIsTransparency = true; im.mipmapEnabled = true; im.npotScale = TextureImporterNPOTScale.None; im.textureCompression = TextureImporterCompression.CompressedHQ; im.SaveAndReimport();
        }

        /// <summary>Call with a saved scene open; the scene is changed here and must not be saved again.</summary>
        public static void Paint(bool summit)
        {
            foreach (var r in Object.FindObjectsByType<Renderer>())
            {
                string m = r.sharedMaterial != null ? r.sharedMaterial.name : ""; bool lead = r.GetComponentInParent<SamuraiCatController>() || r.GetComponentInParent<BeastEnemyController>() || r.GetComponentInParent<WarlordBossController>() || r.GetComponentInParent<SacredNotePickup>() || r.GetComponentInParent<Villager>() || r.GetComponentInParent<SummitConcert>() || r.GetComponentInParent<ParallaxBackdropRig>() || r.GetComponentInParent<HintSpot>() || r.GetComponentInParent<Camera>();
                if (lead || !(r is MeshRenderer) || m.Contains("Mist") || m.Contains("Shaft") || m.Contains("Dread") || m.Contains("Glow") || m.Contains("Barrier") || m.Contains("Gold")) r.enabled = false;
            }
            RenderSettings.fog = false; var route = Object.FindAnyObjectByType<ValleyRoute>();
            if (summit) { Shoot(Folder + "Summit.png", Summit, _ => 2f); return; }
            // The painting fades out below the way the cat walks.
            var low = new float[Tiles * 160 + 1]; for (int i = 0; i < low.Length; i++) { float x = X0 + i, best = float.MaxValue, near = float.MaxValue, y = 0f; foreach (var s in route.steps) { float d = Mathf.Max(0f, Mathf.Max(s.x0 - x, x - s.x1)); float at = Mathf.Min(s.y0, s.y1); if (d <= 3f) best = Mathf.Min(best, at); if (d < near) { near = d; y = at; } } low[i] = best < float.MaxValue ? best : y; }
            for (int k = 0; k < 6; k++) { var c = (float[])low.Clone(); for (int i = 1; i < c.Length - 1; i++) low[i] = (c[i - 1] + c[i] * 2f + c[i + 1]) * 0.25f; }
            for (int i = 0; i < Tiles; i++) Shoot(Folder + $"Valley_{i}.png", new Rect(X0 + i * TileW, Y0, TileW, High), x => low[Mathf.Clamp(Mathf.RoundToInt(x - X0), 0, low.Length - 1)]);
        }

        private static Camera Lens(float far)
        {
            var cam = new GameObject("MapLens").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.nearClipPlane = 0.5f; cam.farClipPlane = far; cam.allowHDR = false;
            var u = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); u.renderPostProcessing = false; u.renderShadows = true; return cam;
        }

        private static Color32[] Grab(Camera cam, int w, int h, bool ink)
        {
            var a = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); cam.targetTexture = a; cam.Render(); cam.Render(); cam.targetTexture = null; var b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            if (ink) { var mat = new Material(Shader.Find("Hidden/Arpeggio/MapInk")); var c = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(a, c, mat, 0); Graphics.Blit(c, b, mat, 1); RenderTexture.ReleaseTemporary(c); } else Graphics.Blit(a, b);
            RenderTexture.active = b; var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b); var p = t.GetPixels32(); Object.DestroyImmediate(t); return p;
        }

        private static void Shoot(string path, Rect area, System.Func<float, float> floor)
        {
            const float tilt = 3f; int w = Mathf.RoundToInt(area.width * Ppm / 4f) * 4, h = Mathf.RoundToInt(area.height * Ppm / 4f) * 4; var cam = Lens(75f); cam.orthographic = true; cam.orthographicSize = area.height * 0.5f; cam.aspect = area.width / area.height;
            cam.transform.rotation = Quaternion.Euler(tilt, 0f, 0f); cam.transform.position = new Vector3(area.center.x, area.center.y, 0f) - cam.transform.forward * 61f; // things more than about 14 m behind the path stay out
            var px = Grab(cam, w, h, true); Object.DestroyImmediate(cam.gameObject);
            for (int x = 0; x < w; x++)
            {
                float wx = area.x + (x + 0.5f) / w * area.width, f = floor(wx);
                for (int y = 0; y < h; y++) { float wy = area.y + (y + 0.5f) / h * area.height, n = Mathf.PerlinNoise(wx * 0.35f, wy * 0.35f) * 5f + Mathf.PerlinNoise(wx * 1.4f, wy * 1.4f) * 1.6f, keep = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(f - 13f, f - 4f, wy - n + 2.5f)); int i = y * w + x; px[i].a = (byte)(px[i].a * keep); }
            }
            Save(path, px, w, h);
        }

        private static void Save(string path, Color32[] px, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.SetPixels32(px); Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); Import(path);
        }

        /// <summary>The cat's face for the life display, taken from the model itself.</summary>
        public static void PaintPortrait()
        {
            var at = new GameObject("Sitter").transform; at.position = new Vector3(0f, 400f, 0f); at.rotation = Quaternion.Euler(0f, 158f, 0f); CharacterFactory.Build(CharacterFactory.Cast.KuroNeko, at, out _, out _);
            var b = new Bounds(at.position, Vector3.zero); foreach (var r in at.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); foreach (var (p, c, k) in new[] { (new Vector3(1.6f, 0.6f, -2f), new Color(1f, 0.80f, 0.56f), 7f), (new Vector3(-1.8f, 0.9f, 1f), new Color(0.5f, 0.7f, 1f), 9f) }) { var l = new GameObject("L").AddComponent<Light>(); l.transform.position = b.center + p; l.color = c; l.intensity = k; l.range = 6f; }
            RenderSettings.fog = false; const int n = 512; var cam = Lens(30f); cam.fieldOfView = 16f; cam.aspect = 1f; var face = new Vector3(b.center.x, b.max.y - b.size.y * 0.27f, b.center.z); cam.transform.position = face + new Vector3(0f, 0.10f, -b.size.y * 2.35f); cam.transform.LookAt(face);
            var px = Grab(cam, n, n, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f; if (v < 0.12f) { int i = y * n + x; px[i].a = (byte)(px[i].a * Mathf.Clamp01((0.86f - Mathf.Sqrt(u * u + v * v)) * 60f)); } }
            Save(PortraitPath, px, n, n);
        }
    }
}
