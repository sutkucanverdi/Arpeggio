using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Builds the complete mountainous 2.5D Ori-inspired Arpeggio sanctuary in Unity 6 URP:
    /// - Sculpted undulating multi-elevation mountain slopes, rocky valleys, waterfall canyon, and high Boss summit (ZERO flat Mario ground!)
    /// - Real CC0 Quaternius 3D .fbx trees (sakura-tinted), boulders, arches, columns, stairs, torches, bushes, flowers & mushrooms
    /// - HD-2D hand-painted watercolor character sprites (Samurai Cat with woven pack, 4 beast bandits, Shogun Kurokiba)
    /// - Zero-clutter Ori HUD, Ori-style Sanctuary World Map, and 3D Layered Animated Manga Story Cutscenes
    /// </summary>
    public static class ArpeggioSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainGame.unity";
        private const string MatDir = "Assets/Materials";
        private const string SettingsDir = "Assets/Settings";

        // Three sculpted mountainous terrain ribbons (smooth uphill/downhill slopes + waterfall gorge gap!)
        private static readonly Vector2[] WestMountainProfile =
        {
            new Vector2(-12f, 4.2f), new Vector2(-6f, 3.6f), new Vector2(0f, 3.0f), new Vector2(6f, 2.2f),
            new Vector2(12f, 1.8f),  new Vector2(18f, 2.6f), new Vector2(24f, 4.0f), new Vector2(30f, 5.4f),
            new Vector2(36f, 6.2f),  new Vector2(43f, 6.6f)
        };

        private static readonly Vector2[] GorgeIslandProfile =
        {
            new Vector2(56f, 6.0f), new Vector2(60f, 6.4f), new Vector2(65f, 6.1f)
        };

        private static readonly Vector2[] EastSummitProfile =
        {
            new Vector2(73f, 8.2f),  new Vector2(79f, 7.6f), new Vector2(85f, 5.6f), new Vector2(91f, 4.0f),
            new Vector2(97f, 3.0f),  new Vector2(104f, 3.2f), new Vector2(110f, 4.8f), new Vector2(116f, 7.2f),
            new Vector2(122f, 9.4f), new Vector2(128f, 10.4f), new Vector2(138f, 10.5f), new Vector2(150f, 10.5f),
            new Vector2(162f, 11.2f)
        };

        [MenuItem("Arpeggio/Rebuild Complete Mountain Sanctuary Scene")]
        public static void BuildCompleteSceneMenu()
        {
            BuildCompleteScene();
            CaptureEditorPreviewScreenshots();
        }

        public static void BuildCompleteScene()
        {
            EnsureFolders();
            ConfigureTextureImporters();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var slashMesh = ArpeggioMeshFactory.GetOrCreateSlashArc();
            var ridgeMesh = ArpeggioMeshFactory.GetOrCreateMountainRidge();
            var bellMesh = ArpeggioMeshFactory.GetOrCreateChimeBell();
            var crystalMesh = ArpeggioMeshFactory.GetOrCreateCrystal();
            var blossomMesh = ArpeggioMeshFactory.GetOrCreateBlossomCluster();

            var mats = CreateMaterials();

            // 1. Lighting, Sky & URP Post-Processing (Ori contrast + soft Bloom & Vignette)
            var sun = BuildLightingAndPostProcess();
            var skyBackdrop = BuildSkyBackdrop(mats["Sky"]);

            // 2. Ori 2.5D Follow Camera
            var camObj = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.11f, 0.22f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 180f;
            var camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camObj.AddComponent<AudioListener>();
            var followCam = camObj.AddComponent<OriFollowCamera>();

            // 3. Managers
            var mgrRoot = new GameObject("_Managers");
            var gm = mgrRoot.AddComponent<GameManager>();
            mgrRoot.AddComponent<GameFeelManager>();
            mgrRoot.AddComponent<ArpeggioMusicManager>();
            var atmo = mgrRoot.AddComponent<AtmosphereManager>();

            var petalPs = BuildSakuraPetalSystem(camObj.transform, mats["GlowPink"]);
            atmo.Configure(sun, mats["Sky"], petalPs);

            // 4. Sculpted Mountainous World + Real CC0 Quaternius 3D Assets!
            var worldRoot = new GameObject("SanctuaryWorld_Mountain25D");
            BuildParallaxMountainsAndWaterfall(worldRoot.transform, ridgeMesh, mats);
            BuildMountainTerrain(worldRoot.transform, mats);
            DecorateWithQuaterniusCC0Assets(worldRoot.transform, mats);
            BuildForegroundSilhouettes(worldRoot.transform, mats);

            // Chime Bounce Bells arching high across the Waterfall Canyon & Summit Climb!
            BuildChimeBounceChain(worldRoot.transform, bellMesh, mats);

            // 3 Ability Shrines perched organically on mountain ridges
            BuildAbilityShrine(worldRoot.transform, new Vector3(29f, SampleTerrainY(29f), 0f), AbilityType.WindDash, "[E] Attune Wind Dash Shrine", crystalMesh, mats);
            BuildAbilityShrine(worldRoot.transform, new Vector3(60.5f, SampleTerrainY(60.5f), 0f), AbilityType.SpiritArc, "[E] Attune Spirit Arc Shrine", crystalMesh, mats);
            BuildAbilityShrine(worldRoot.transform, new Vector3(88f, SampleTerrainY(88f), 0f), AbilityType.ChordSmash, "[E] Attune Chord Smash Shrine", crystalMesh, mats);

            // High Golden Bell Target overhanging Chime Waterfall Gorge (unseals Note Mi!)
            var targetBell = BuildResonanceBellTarget(worldRoot.transform, new Vector3(71.5f, 11.4f, 0f), bellMesh, NoteId.Mi, mats);

            // 4 Sacred Notes (Do, Mi, Sol, Si — fly directly into Kuro-Neko's woven backpack sack!)
            BuildSacredNote(worldRoot.transform, new Vector3(40f, SampleTerrainY(40f) + 1.6f, 0f), NoteId.Do, false, null, mats);
            BuildSacredNote(worldRoot.transform, new Vector3(76f, SampleTerrainY(76f) + 1.7f, 0f), NoteId.Mi, true, targetBell, mats);
            BuildSacredNote(worldRoot.transform, new Vector3(102f, SampleTerrainY(102f) + 1.8f, 0f), NoteId.Sol, false, null, mats);
            BuildSacredNote(worldRoot.transform, new Vector3(122f, SampleTerrainY(122f) + 2.0f, 0f), NoteId.Si, false, null, mats);

            // HD-2D Hand-Painted Japanese Beast-Warrior Bandits standing on the sculpted mountain terrain!
            BuildBeastEnemy(worldRoot.transform, new Vector3(20f, SampleTerrainY(20f), 0f), EnemyArchetype.LynxRonin, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(34f, SampleTerrainY(34f), 0f), EnemyArchetype.FerretNinja, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(69f, 9.2f, 0f), EnemyArchetype.WolfArcher, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(96f, SampleTerrainY(96f), 0f), EnemyArchetype.BoarBrute, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(111f, SampleTerrainY(111f), 0f), EnemyArchetype.LynxRonin, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(118f, SampleTerrainY(118f), 0f), EnemyArchetype.WolfArcher, mats);

            // Towering Sanctum Arch Gate at the Mountain Summit Entrance (X = 127)
            var gate = BuildSanctumGate(worldRoot.transform, new Vector3(127f, SampleTerrainY(127f), 0f), mats);

            // Moonlit Boss Summit: Giant Sakura Tree + Shogun Kurokiba + 4-Pedestal Resonance Altar!
            BuildSummitGreatSakura(worldRoot.transform, new Vector3(148f, SampleTerrainY(148f) - 0.5f, 8.2f), blossomMesh, mats);
            var boss = BuildWarlordBoss(worldRoot.transform, new Vector3(140f, SampleTerrainY(140f), 0f), mats);
            var altar = BuildResonanceAltar(worldRoot.transform, new Vector3(149f, SampleTerrainY(149f), 0f), mats);

            // 5. HD-2D Hand-Painted Samurai Cat Hero (with Woven Backpack Sack!)
            var cat = BuildSamuraiCat(new Vector3(2f, SampleTerrainY(2f) + 0.1f, 0f), slashMesh, mats);
            followCam.Configure(cat.transform, skyBackdrop.transform);

            // 6. Complete UI (Zero-Clutter Ori HUD + Ori World Map + 3D Layered Animated Manga Cutscenes + Title)
            BuildEventSystem();
            var ui = BuildCompleteUI();
            gm.ConfigureSceneRefs(cat, gate, boss, altar, ui.cutscene, ui.worldMap);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[ArpeggioSceneBuilder] Successfully built mountainous 2.5D scene with CC0 Quaternius assets & HD-2D watercolor characters!");
        }

        public static void BuildFromCommandLine()
        {
            BuildCompleteScene();
            CaptureEditorPreviewScreenshots();
        }

        public static void CaptureEditorPreviewScreenshots()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots"));
            Directory.CreateDirectory(outDir);

            var cam = Camera.main;
            if (cam == null) return;
            var sky = GameObject.Find("SkyBackdrop");
            var titleObj = GameObject.Find("TitleOverlay");
            if (titleObj != null) titleObj.SetActive(false);

            void Snap(Vector3 camPos, string filename, bool warmup = false)
            {
                cam.transform.position = camPos;
                cam.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);
                if (sky != null) sky.transform.position = new Vector3(camPos.x, camPos.y + 4.5f, 52f);
                if (warmup) RenderCameraToPng(cam, Path.Combine(outDir, filename), 1920, 1080);
                RenderCameraToPng(cam, Path.Combine(outDir, filename), 1920, 1080);
            }

            // Shot 1: Courtyard Mountain Overlook (Samurai Cat + Sloped Hills + Quaternius Trees & Arches)
            Snap(new Vector3(6.5f, 5.2f, -15.5f), "01_InitialSetup_Courtyard.png", warmup: true);
            // Shot 2: Spring Mountain Climb (Sloped Terrain + Lynx Ronin + Wind Dash Shrine + Sakura)
            Snap(new Vector3(26.0f, 6.8f, -16.5f), "02_SpringMountain_Climb.png");
            // Shot 3: Chime Waterfall Gorge (Waterfall + Hanging Chime Bells + Wolf Archer + Island Shrine)
            Snap(new Vector3(58.0f, 8.8f, -18.5f), "03_ChimeGorge_Waterfall.png");
            // Shot 4: Moonlit Boss Mountain Summit (Shogun Kurokiba + Giant Sakura Tree + Temple Pillars + Altar)
            Snap(new Vector3(143.5f, 13.4f, -18.5f), "04_BossSummit_Kurokiba.png");

            if (titleObj != null) titleObj.SetActive(true);
            var cat = Object.FindAnyObjectByType<SamuraiCatController>();
            if (cat != null)
            {
                cam.transform.position = cat.transform.position + new Vector3(0f, 2.4f, -14.8f);
                cam.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);
                if (sky != null) sky.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y + 4.5f, 52f);
            }

            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[ArpeggioSceneBuilder] Captured 4 mountainous 2.5D screenshots to " + outDir);
        }

        private static void RenderCameraToPng(Camera cam, string filePath, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevT = cam.targetTexture;
            var prevA = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            cam.targetTexture = prevT;
            RenderTexture.active = prevA;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }

        // ==================== EXACT TERRAIN HEIGHT SAMPLER ====================
        private static float SampleTerrainY(float x)
        {
            if (x <= 43f) return SampleProfile(WestMountainProfile, x);
            if (x >= 56f && x <= 65f) return SampleProfile(GorgeIslandProfile, x);
            if (x >= 73f) return SampleProfile(EastSummitProfile, x);
            return 6.0f;
        }

        private static float SampleProfile(Vector2[] pts, float x)
        {
            if (x <= pts[0].x) return pts[0].y;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                if (x >= pts[i].x && x <= pts[i + 1].x)
                {
                    float t = Mathf.InverseLerp(pts[i].x, pts[i + 1].x, x);
                    return Mathf.Lerp(pts[i].y, pts[i + 1].y, t);
                }
            }
            return pts[pts.Length - 1].y;
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(SettingsDir)) AssetDatabase.CreateFolder("Assets", "Settings");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        private static void ConfigureTextureImporters()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures/Story" }))
            {
                var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.maxTextureSize = 2048;
                    imp.SaveAndReimport();
                }
            }
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures/Characters" }))
            {
                var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.alphaIsTransparency = true;
                    imp.spritePixelsPerUnit = 260f;
                    imp.spritePivot = new Vector2(0.5f, 0.0f); // Bottom-center feet pivot!
                    imp.filterMode = FilterMode.Bilinear;
                    imp.mipmapEnabled = false;
                    var settings = new TextureImporterSettings();
                    imp.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    imp.SetTextureSettings(settings);
                    imp.SaveAndReimport();
                }
            }
        }

        // ==================== MATERIALS ====================
        private static Dictionary<string, Material> CreateMaterials()
        {
            var soft = Shader.Find("Arpeggio/SoftPainterly") ?? Shader.Find("Universal Render Pipeline/Lit");
            var sky = Shader.Find("Arpeggio/SkyBackdrop") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");

            var d = new Dictionary<string, Material>();
            d["Sky"] = MakeMat("Mat_SkyBackdrop", sky, Color.white);
            d["CliffRock"] = MakeSoftMat("Mat_CliffRock", soft, new Color(0.22f, 0.19f, 0.27f), new Color(0.11f, 0.10f, 0.18f), new Color(0.85f, 0.72f, 0.78f), 0.35f, 0.72f);
            d["MossTop"] = MakeSoftMat("Mat_MossTop", soft, new Color(0.28f, 0.44f, 0.32f), new Color(0.14f, 0.22f, 0.26f), new Color(0.88f, 0.96f, 0.78f), 0.55f, 0.25f);
            d["RockMossy"] = MakeSoftMat("Mat_RockMossy", soft, new Color(0.36f, 0.34f, 0.40f), new Color(0.16f, 0.15f, 0.24f), new Color(0.95f, 0.84f, 0.86f), 0.42f, 0.52f);
            d["TempleStone"] = MakeSoftMat("Mat_TempleStone", soft, new Color(0.54f, 0.50f, 0.54f), new Color(0.24f, 0.22f, 0.34f), new Color(1f, 0.90f, 0.84f), 0.45f, 0.38f);
            d["Bark"] = MakeSoftMat("Mat_TreeBark", soft, new Color(0.25f, 0.17f, 0.17f), new Color(0.12f, 0.09f, 0.16f), new Color(0.85f, 0.65f, 0.68f), 0.28f, 0.48f);
            d["SakuraPink"] = MakeSoftMat("Mat_SakuraPink", soft, new Color(0.98f, 0.68f, 0.78f), new Color(0.46f, 0.28f, 0.46f), new Color(1f, 0.92f, 0.96f), 0.72f, 0.20f);
            d["SakuraDeep"] = MakeSoftMat("Mat_SakuraDeep", soft, new Color(0.86f, 0.52f, 0.66f), new Color(0.36f, 0.20f, 0.38f), new Color(1f, 0.86f, 0.92f), 0.55f, 0.25f);
            d["FoliageGreen"] = MakeSoftMat("Mat_FoliageGreen", soft, new Color(0.24f, 0.46f, 0.34f), new Color(0.12f, 0.22f, 0.24f), new Color(0.75f, 0.95f, 0.76f), 0.50f, 0.30f);
            d["ToriiRed"] = MakeSoftMat("Mat_ToriiRed", soft, new Color(0.74f, 0.20f, 0.20f), new Color(0.28f, 0.10f, 0.18f), new Color(1f, 0.72f, 0.62f), 0.40f, 0.35f);
            d["FgSilhouette"] = MakeSoftMat("Mat_FgSilhouette", soft, new Color(0.07f, 0.06f, 0.11f), new Color(0.04f, 0.04f, 0.08f), new Color(0.36f, 0.26f, 0.38f), 0.20f, 0.75f);
            d["BgMountainNear"] = MakeSoftMat("Mat_BgMountainNear", soft, new Color(0.28f, 0.22f, 0.35f), new Color(0.18f, 0.14f, 0.26f), new Color(0.86f, 0.66f, 0.74f), 0.25f, 0.40f);
            d["BgMountainFar"] = MakeSoftMat("Mat_BgMountainFar", soft, new Color(0.44f, 0.33f, 0.46f), new Color(0.30f, 0.22f, 0.38f), new Color(0.96f, 0.78f, 0.76f), 0.18f, 0.20f);
            d["Waterfall"] = MakeTransparentMat("Mat_Waterfall", new Color(0.68f, 0.88f, 1.0f, 0.52f));

            d["GoldNote"] = MakeSoftMat("Mat_GoldNote", soft, new Color(1.0f, 0.85f, 0.32f), new Color(0.65f, 0.45f, 0.15f), Color.white, 1.0f, 0.05f, new Color(1f, 0.82f, 0.24f) * 1.55f);
            d["ChimeBell"] = MakeSoftMat("Mat_ChimeBell", soft, new Color(0.96f, 0.78f, 0.34f), new Color(0.45f, 0.32f, 0.16f), Color.white, 0.95f, 0.15f, new Color(1f, 0.78f, 0.28f) * 0.95f);
            d["ShrineCyan"] = MakeSoftMat("Mat_ShrineCyan", soft, new Color(0.35f, 0.92f, 1.0f), new Color(0.18f, 0.48f, 0.65f), Color.white, 1.1f, 0.05f, new Color(0.30f, 0.88f, 1.0f) * 1.5f);
            d["LanternGlow"] = MakeSoftMat("Mat_LanternGlow", soft, new Color(1.0f, 0.86f, 0.50f), new Color(0.8f, 0.55f, 0.25f), Color.white, 0.5f, 0.0f, new Color(1.0f, 0.78f, 0.35f) * 1.85f);
            d["VioletBarrier"] = MakeTransparentMat("Mat_VioletBarrier", new Color(0.62f, 0.25f, 0.95f, 0.32f));
            d["GlowCyan"] = MakeMat("Mat_GlowCyan", unlit, new Color(0.45f, 0.96f, 1.0f) * 1.7f);
            d["GlowPink"] = MakeMat("Mat_GlowPink", unlit, new Color(1.0f, 0.78f, 0.88f) * 1.3f);
            d["ContactShadow"] = MakeTransparentMat("Mat_ContactShadow", new Color(0.05f, 0.04f, 0.08f, 0.55f));
            d["HpRed"] = MakeMat("Mat_HpRed", unlit, new Color(0.95f, 0.30f, 0.32f));
            d["HpBg"] = MakeMat("Mat_HpBg", unlit, new Color(0.10f, 0.10f, 0.14f));
            return d;
        }

        private static Material MakeMat(string name, Shader shader, Color baseCol)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            else mat.color = baseCol;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeSoftMat(string name, Shader shader, Color baseCol, Color shadowTint, Color rimCol, float rimStr, float bottomDarken, Color? emission = null)
        {
            var mat = MakeMat(name, shader, baseCol);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", shadowTint);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", rimCol);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStr);
            if (mat.HasProperty("_BottomDarken")) mat.SetFloat("_BottomDarken", bottomDarken);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission ?? Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeTransparentMat(string name, Color col)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = MakeMat(name, sh, col);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ==================== LIGHTING, SKY & POST-PROCESSING ====================
        private static Light BuildLightingAndPostProcess()
        {
            var lightObj = new GameObject("Directional Light");
            var sun = lightObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.88f, 0.78f);
            sun.intensity = 1.42f;
            sun.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(32f, -28f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.24f, 0.19f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.32f, 0.23f, 0.33f);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 85f;

            var volObj = new GameObject("Global Volume");
            var vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            string profilePath = $"{SettingsDir}/ArpeggioVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, profilePath); }
            profile.components.Clear();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 0.86f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.68f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.72f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.26f;
            vig.smoothness.overrideState = true; vig.smoothness.value = 0.48f;
            vig.color.overrideState = true; vig.color.value = new Color(0.05f, 0.04f, 0.11f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.contrast.overrideState = true; colorAdj.contrast.value = 10f;
            colorAdj.saturation.overrideState = true; colorAdj.saturation.value = 14f;

            vol.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
            return sun;
        }

        private static GameObject BuildSkyBackdrop(Material skyMat)
        {
            var sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sky.name = "SkyBackdrop";
            Object.DestroyImmediate(sky.GetComponent<Collider>());
            sky.transform.position = new Vector3(0f, 8f, 52f);
            sky.transform.localScale = new Vector3(240f, 120f, 1f);
            var mr = sky.GetComponent<MeshRenderer>();
            mr.sharedMaterial = skyMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return sky;
        }

        private static ParticleSystem BuildSakuraPetalSystem(Transform parent, Material petalMat)
        {
            var go = new GameObject("SakuraPetals");
            go.transform.SetParent(parent);
            go.transform.localPosition = new Vector3(4f, 8f, 10f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 8.5f;
            main.startSpeed = 1.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startColor = new Color(1f, 0.80f, 0.88f, 0.9f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 18f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34f, 2f, 14f);
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-2.4f, -1.0f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.4f, -0.7f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = petalMat;
            return ps;
        }

        // ==================== SCULPTED MOUNTAINOUS TERRAIN ====================
        private static void BuildMountainTerrain(Transform root, Dictionary<string, Material> mats)
        {
            var terrainRoot = new GameObject("SculptedMountainTerrain");
            terrainRoot.transform.SetParent(root);

            SpawnRibbon(terrainRoot.transform, "Mountain_WestSpring", WestMountainProfile, mats);
            SpawnRibbon(terrainRoot.transform, "Mountain_GorgeSpire", GorgeIslandProfile, mats);
            SpawnRibbon(terrainRoot.transform, "Mountain_EastSummit", EastSummitProfile, mats);

            // High Cliff Ledge for Wolf Archer overlooking Chime Waterfall Gorge!
            Vector2[] archerCliff = { new Vector2(66.5f, 9.0f), new Vector2(70f, 9.2f), new Vector2(72.5f, 9.0f) };
            SpawnRibbon(terrainRoot.transform, "Ledge_ArcherCrag", archerCliff, mats, depthZ: 4.0f, bottomY: 6.2f);

            // Upper rocky shrine perch over Spring Foothills
            Vector2[] springCrag = { new Vector2(15f, 5.2f), new Vector2(18.5f, 5.4f), new Vector2(21.5f, 5.1f) };
            SpawnRibbon(terrainRoot.transform, "Ledge_SpringCrag", springCrag, mats, depthZ: 3.6f, bottomY: 3.9f);

            // Boundary Walls
            BuildInvisibleWall(terrainRoot.transform, "LeftBound", new Vector3(-11f, 8f, 0f));
            BuildInvisibleWall(terrainRoot.transform, "RightBound", new Vector3(160f, 14f, 0f));

            // Zone Triggers for Ori World Map Discovery & Atmosphere Shifts
            BuildZoneTrigger(root, "Zone_Courtyard", new Vector3(1f, 6f, 0f), new Vector3(24f, 16f, 8f), SanctuaryZone.Courtyard);
            BuildZoneTrigger(root, "Zone_SpringGarden", new Vector3(28f, 8f, 0f), new Vector3(30f, 18f, 8f), SanctuaryZone.SpringGarden);
            BuildZoneTrigger(root, "Zone_ChimeGorge", new Vector3(58f, 10f, 0f), new Vector3(30f, 22f, 8f), SanctuaryZone.ChimeGorge);
            BuildZoneTrigger(root, "Zone_LanternTerrace", new Vector3(90f, 8f, 0f), new Vector3(30f, 18f, 8f), SanctuaryZone.LanternTerrace);
            BuildZoneTrigger(root, "Zone_SilentBridge", new Vector3(116f, 10f, 0f), new Vector3(22f, 20f, 8f), SanctuaryZone.SilentBridge);
            BuildZoneTrigger(root, "Zone_BossSanctum", new Vector3(144f, 14f, 0f), new Vector3(36f, 22f, 8f), SanctuaryZone.BossSanctum);
        }

        private static void SpawnRibbon(Transform parent, string name, Vector2[] profile, Dictionary<string, Material> mats, float depthZ = 5.6f, float bottomY = -12f)
        {
            var mesh = ArpeggioMeshFactory.BuildAndSaveMountainRibbon($"Mesh_{name}", profile, depthZ, bottomY);
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { mats["MossTop"], mats["CliffRock"] };
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
        }

        private static void BuildParallaxMountainsAndWaterfall(Transform root, Mesh ridgeMesh, Dictionary<string, Material> mats)
        {
            var bg = new GameObject("ParallaxBackdrop");
            bg.transform.SetParent(root);

            // Towering multi-layered Japanese mountain ridges rising naturally with elevation!
            for (int i = 0; i < 7; i++)
            {
                float rx = -15f + i * 32f;
                float ry = (i >= 4) ? 2.5f : -2.0f;
                var far = new GameObject($"FarMountain_{i}");
                far.transform.SetParent(bg.transform);
                far.transform.position = new Vector3(rx, ry, 34f + (i % 2) * 6f);
                far.transform.localScale = new Vector3(1.25f, 1.55f, 1f);
                far.AddComponent<MeshFilter>().sharedMesh = ridgeMesh;
                far.AddComponent<MeshRenderer>().sharedMaterial = mats["BgMountainFar"];

                var mid = new GameObject($"MidMountain_{i}");
                mid.transform.SetParent(bg.transform);
                mid.transform.position = new Vector3(rx + 10f, ry - 1.5f, 20f + (i % 2) * 4f);
                mid.transform.localScale = new Vector3(0.95f, 1.05f, 1f);
                mid.AddComponent<MeshFilter>().sharedMesh = ridgeMesh;
                mid.AddComponent<MeshRenderer>().sharedMaterial = mats["BgMountainNear"];
            }

            // Misty deep valley abyss floor (no flat sky showing below canyons!)
            Prim(PrimitiveType.Cube, bg.transform, new Vector3(75f, -9f, 14f), new Vector3(260f, 14f, 44f), mats["BgMountainNear"], false);

            // Shimmering Misty Waterfall cascading down Chime Gorge!
            var wf = Prim(PrimitiveType.Quad, bg.transform, new Vector3(54f, 5.5f, 7.5f), new Vector3(7.5f, 24f, 1f), mats["Waterfall"], false);
            wf.name = "GorgeWaterfall";
            var wfMist = new GameObject("WaterfallGlow").AddComponent<Light>();
            wfMist.transform.SetParent(bg.transform);
            wfMist.transform.position = new Vector3(54f, 7.5f, 4f);
            wfMist.type = LightType.Point;
            wfMist.color = new Color(0.65f, 0.90f, 1.0f);
            wfMist.range = 16f;
            wfMist.intensity = 3.2f;
        }

        // ==================== REAL CC0 QUATERNIUS 3D MODELS ====================
        private static void DecorateWithQuaterniusCC0Assets(Transform root, Dictionary<string, Material> mats)
        {
            var deco = new GameObject("QuaterniusCC0_Environment");
            deco.transform.SetParent(root);

            string[] sakuraTreePaths =
            {
                "Assets/ThirdParty/Quaternius/FantasyNature/BigTree.fbx",
                "Assets/ThirdParty/Quaternius/FantasyNature/BigTree2.fbx",
                "Assets/ThirdParty/Quaternius/FantasyNature/Tree.fbx",
                "Assets/ThirdParty/Quaternius/FantasyNature/SmallTree.fbx",
                "Assets/ThirdParty/Quaternius/Platformer/Tree1.fbx",
                "Assets/ThirdParty/Quaternius/Platformer/Tree2.fbx",
            };
            string[] rockPaths =
            {
                "Assets/ThirdParty/Quaternius/Platformer/Rock1.fbx",
                "Assets/ThirdParty/Quaternius/Platformer/Rock2.fbx",
                "Assets/ThirdParty/Quaternius/Platformer/Rock3.fbx",
                "Assets/ThirdParty/Quaternius/Platformer/Rock4.fbx",
            };
            string[] foliagePaths =
            {
                "Assets/ThirdParty/Quaternius/FantasyNature/BigBush.fbx",
                "Assets/ThirdParty/Quaternius/FantasyNature/Bush.fbx",
                "Assets/ThirdParty/Quaternius/FantasyNature/Flower.fbx",
                "Assets/ThirdParty/Quaternius/FantasyNature/Flower2.fbx",
                "Assets/ThirdParty/Quaternius/FantasyNature/Mushroom.fbx",
                "Assets/ThirdParty/Quaternius/Platformer/Grass1.fbx",
            };

            // 1. Real 3D Quaternius Cherry-Blossom Trees rooted cleanly on the mountain hillsides!
            float[] treeXs = { -5f, 5f, 13f, 22f, 32f, 41f, 59f, 75f, 84f, 94f, 106f, 117f, 132f, 155f };
            for (int i = 0; i < treeXs.Length; i++)
            {
                float x = treeXs[i];
                float y = SampleTerrainY(x) - 0.35f;
                float z = (i % 2 == 0) ? 3.8f : 6.8f;
                float scale = (i % 3 == 0) ? 1.55f : 1.15f;
                var t = SpawnQuaterniusModel(sakuraTreePaths[i % sakuraTreePaths.Length], deco.transform, new Vector3(x, y, z), Quaternion.Euler(0f, i * 47f, 0f), scale);
                if (t != null) RetintTreeToSakura(t, mats["Bark"], i % 2 == 0 ? mats["SakuraPink"] : mats["SakuraDeep"]);
            }

            // 2. Real 3D Quaternius Rocks & Boulders sculpting jagged mountain cliffs!
            for (float x = -8f; x <= 156f; x += 6.5f)
            {
                if (x > 43.5f && x < 55.5f) continue;
                if (x > 65.5f && x < 72.5f) continue;
                float y = SampleTerrainY(x);
                int idx = Mathf.Abs(Mathf.RoundToInt(x)) % rockPaths.Length;
                // Back cliff boulders
                var rBack = SpawnQuaterniusModel(rockPaths[idx], deco.transform, new Vector3(x, y - 0.3f, 3.1f + (idx % 2) * 1.4f), Quaternion.Euler(0f, x * 23f, 0f), 1.3f + (idx % 3) * 0.45f);
                if (rBack != null) ApplyMaterialAll(rBack, mats["RockMossy"]);
                // Rocky lip trim along front cliff edge
                var rEdge = SpawnQuaterniusModel(rockPaths[(idx + 1) % rockPaths.Length], deco.transform, new Vector3(x + 1.5f, y - 1.15f, -2.5f), Quaternion.Euler(0f, x * 37f, 0f), 1.15f);
                if (rEdge != null) ApplyMaterialAll(rEdge, mats["CliffRock"]);
            }

            // 3. Real 3D Quaternius Bushes, Grass, Flowers & Mushrooms along the mossy mountain trail!
            for (float x = -4f; x <= 152f; x += 4.2f)
            {
                if (x > 42.5f && x < 56.5f) continue;
                if (x > 64.5f && x < 73.5f) continue;
                float y = SampleTerrainY(x);
                int idx = Mathf.Abs(Mathf.RoundToInt(x * 3f)) % foliagePaths.Length;
                float z = (idx % 2 == 0) ? 1.85f : -1.65f;
                var f = SpawnQuaterniusModel(foliagePaths[idx], deco.transform, new Vector3(x, y - 0.05f, z), Quaternion.Euler(0f, x * 41f, 0f), idx < 2 ? 0.85f : 1.0f);
                if (f != null) ApplyMaterialAll(f, idx == 2 || idx == 3 ? mats["SakuraPink"] : (idx == 4 ? mats["LanternGlow"] : mats["FoliageGreen"]));
            }

            // 4. Real 3D Quaternius Stone Arches, Columns, Stairs & Glowing Torches!
            float[] archXs = { 10.5f, 82.0f, 114.5f };
            foreach (float ax in archXs)
            {
                var arch = SpawnQuaterniusModel("Assets/ThirdParty/Quaternius/Dungeon/Arch.fbx", deco.transform, new Vector3(ax, SampleTerrainY(ax) - 0.1f, 2.3f), Quaternion.Euler(0f, 0f, 0f), 1.45f);
                if (arch != null) ApplyMaterialAll(arch, mats["TempleStone"]);
            }

            // Ancient Columns framing Shogun Kurokiba's Moonlit Boss Summit!
            float[] colXs = { 131f, 136f, 145f, 154f };
            foreach (float cx in colXs)
            {
                var col = SpawnQuaterniusModel("Assets/ThirdParty/Quaternius/Dungeon/Column.fbx", deco.transform, new Vector3(cx, SampleTerrainY(cx) - 0.1f, 3.2f), Quaternion.identity, 1.65f);
                if (col != null) ApplyMaterialAll(col, mats["TempleStone"]);
            }

            // Warm Glowing Quaternius Torches along the winding mountain sanctuary!
            float[] torchXs = { -1f, 10f, 24f, 37f, 58f, 77f, 92f, 108f, 120f, 133f, 146f };
            for (int i = 0; i < torchXs.Length; i++)
            {
                float tx = torchXs[i];
                float ty = SampleTerrainY(tx);
                var torch = SpawnQuaterniusModel("Assets/ThirdParty/Quaternius/Dungeon/Torch.fbx", deco.transform, new Vector3(tx, ty + 0.9f, 2.1f), Quaternion.identity, 1.35f);
                if (torch != null) ApplyMaterialAll(torch, mats["TempleStone"]);
                Prim(PrimitiveType.Sphere, deco.transform, new Vector3(tx, ty + 1.65f, 2.1f), Vector3.one * 0.28f, mats["LanternGlow"], false);
                if (i % 2 == 0)
                {
                    var l = new GameObject($"TorchLight_{i}").AddComponent<Light>();
                    l.transform.SetParent(deco.transform);
                    l.transform.position = new Vector3(tx, ty + 1.8f, 1.2f);
                    l.type = LightType.Point;
                    l.color = new Color(1f, 0.76f, 0.40f);
                    l.range = 10f;
                    l.intensity = 2.8f;
                }
            }
        }

        private static void BuildForegroundSilhouettes(Transform root, Dictionary<string, Material> mats)
        {
            var fg = new GameObject("OriForegroundSilhouettes");
            fg.transform.SetParent(root);
            float[] fgXs = { -4f, 16f, 43f, 74f, 103f, 134f };
            for (int i = 0; i < fgXs.Length; i++)
            {
                float y = SampleTerrainY(fgXs[i]) - 2.4f;
                var rock = SpawnQuaterniusModel("Assets/ThirdParty/Quaternius/Platformer/Rock2.fbx", fg.transform, new Vector3(fgXs[i], y, -4.6f), Quaternion.Euler(0f, i * 60f, 0f), 2.1f);
                if (rock != null) ApplyMaterialAll(rock, mats["FgSilhouette"]);
            }
        }

        private static GameObject SpawnQuaterniusModel(string assetPath, Transform parent, Vector3 pos, Quaternion rot, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = pos;
            inst.transform.rotation = rot;
            inst.transform.localScale = Vector3.one * scale;
            // Remove any extra colliders on decorative props so player movement stays buttery smooth!
            foreach (var col in inst.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(col);
            return inst;
        }

        private static void ApplyMaterialAll(GameObject go, Material mat)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var arr = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                r.sharedMaterials = arr;
            }
        }

        private static void RetintTreeToSakura(GameObject tree, Material barkMat, Material sakuraMat)
        {
            foreach (var r in tree.GetComponentsInChildren<Renderer>())
            {
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string mn = src[i] != null ? src[i].name.ToLower() : "";
                    bool isTrunk = mn.Contains("bark") || mn.Contains("wood") || mn.Contains("trunk") || mn.Contains("brown") || (src.Length >= 2 && i == 0);
                    dst[i] = isTrunk ? barkMat : sakuraMat;
                }
                r.sharedMaterials = dst;
            }
        }

        // ==================== CHIME BELLS, SHRINES, NOTES, GATE, ALTAR ====================
        private static void BuildChimeBounceChain(Transform parent, Mesh bellMesh, Dictionary<string, Material> mats)
        {
            var root = new GameObject("ChimeBounceBells");
            root.transform.SetParent(parent);

            Vector3[] positions =
            {
                new Vector3(46.8f, 7.8f, 0f),  // Gorge Bounce 1 (Do)
                new Vector3(51.6f, 9.2f, 0f),  // Gorge Bounce 2 (Mi)
                new Vector3(67.2f, 8.2f, 0f),  // Gorge Ascent to Archer Cliff (Sol)
                new Vector3(119.5f, 10.6f, 0f) // Silent Summit Ascent (Si)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                var go = new GameObject($"ChimeBell_{i}");
                go.transform.SetParent(root.transform);
                go.transform.position = positions[i];
                var sc = go.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 2.2f;

                var body = new GameObject("BellBody");
                body.transform.SetParent(go.transform, false);
                body.transform.localScale = Vector3.one * 1.25f;
                body.AddComponent<MeshFilter>().sharedMesh = bellMesh;
                var mr = body.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats["ChimeBell"];

                var halo = Prim(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * 0.36f, mats["LanternGlow"], false);
                var l = new GameObject("BellLight").AddComponent<Light>();
                l.transform.SetParent(go.transform, false);
                l.type = LightType.Point; l.color = new Color(1f, 0.86f, 0.42f); l.range = 7f; l.intensity = 2.2f;

                go.AddComponent<ChimeBounceBell>().Configure(i, mr, halo.transform, 14.8f);
            }
        }

        private static ResonanceBellTarget BuildResonanceBellTarget(Transform parent, Vector3 pos, Mesh bellMesh, NoteId pitch, Dictionary<string, Material> mats)
        {
            var go = new GameObject("ResonanceBellTarget");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var sc = go.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.5f;
            var vis = new GameObject("BellMesh");
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = Vector3.one * 1.9f;
            vis.AddComponent<MeshFilter>().sharedMesh = bellMesh;
            var mr = vis.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mats["ChimeBell"];
            var comp = go.AddComponent<ResonanceBellTarget>();
            comp.Configure(mr, pitch);
            return comp;
        }

        private static void BuildAbilityShrine(Transform parent, Vector3 pos, AbilityType ability, string prompt, Mesh crystalMesh, Dictionary<string, Material> mats)
        {
            var go = new GameObject($"Shrine_{ability}");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var sc = go.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 2.3f;

            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.35f, 1.1f), mats["TempleStone"], false);
            var crys = new GameObject("Crystal");
            crys.transform.SetParent(go.transform, false);
            crys.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            crys.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            var mr = crys.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mats["ShrineCyan"];

            var l = new GameObject("ShrineLight").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0f, 1.6f, -0.6f);
            l.type = LightType.Point; l.color = new Color(0.35f, 0.92f, 1f); l.range = 8f; l.intensity = 2.8f;

            go.AddComponent<AbilityShrine>().Configure(ability, prompt, mr);
        }

        private static void BuildSacredNote(Transform parent, Vector3 pos, NoteId note, bool sealedStart, ResonanceBellTarget bell, Dictionary<string, Material> mats)
        {
            var go = new GameObject($"SacredNote_{note}");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var sc = go.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.4f;

            Prim(PrimitiveType.Sphere, go.transform, new Vector3(-0.18f, -0.25f, 0f), new Vector3(0.55f, 0.42f, 0.42f), mats["GoldNote"], false);
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0.06f, 0.35f, 0f), new Vector3(0.11f, 0.62f, 0.11f), mats["GoldNote"], false);
            var flag = Prim(PrimitiveType.Cube, go.transform, new Vector3(0.30f, 0.78f, 0f), new Vector3(0.48f, 0.16f, 0.14f), mats["GoldNote"], false);
            flag.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);

            var l = new GameObject("NoteLight").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.type = LightType.Point; l.color = new Color(1f, 0.85f, 0.35f); l.range = 7f; l.intensity = 2.6f;

            GameObject seal = sealedStart ? Prim(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * 2.1f, mats["VioletBarrier"], false) : null;
            go.AddComponent<SacredNotePickup>().Configure(note, sealedStart, seal, bell);
        }

        private static SanctumGate BuildSanctumGate(Transform parent, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = new GameObject("SanctumGate");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var arch = SpawnQuaterniusModel("Assets/ThirdParty/Quaternius/Dungeon/Arch_Door.fbx", go.transform, new Vector3(0f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), 1.9f);
            if (arch != null) ApplyMaterialAll(arch, mats["TempleStone"]);
            else Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 5.5f, 0f), new Vector3(1.1f, 0.7f, 5.2f), mats["ToriiRed"], false);

            var barrier = Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 3.0f, 0f), new Vector3(0.45f, 6.2f, 4.4f), mats["VioletBarrier"], true);
            var gems = new Renderer[4];
            for (int i = 0; i < 4; i++)
                gems[i] = Prim(PrimitiveType.Sphere, go.transform, new Vector3(-0.7f, 2.0f + i * 0.9f, -1.6f), Vector3.one * 0.34f, mats["GoldNote"], false).GetComponent<Renderer>();

            var comp = go.AddComponent<SanctumGate>();
            comp.Configure(barrier, gems);
            return comp;
        }

        private static void BuildSummitGreatSakura(Transform parent, Vector3 pos, Mesh blossomMesh, Dictionary<string, Material> mats)
        {
            var t = SpawnQuaterniusModel("Assets/ThirdParty/Quaternius/FantasyNature/BigTree2.fbx", parent, pos, Quaternion.Euler(0f, 25f, 0f), 3.6f);
            if (t != null)
            {
                t.name = "GreatSakuraMusicTree";
                RetintTreeToSakura(t, mats["Bark"], mats["SakuraPink"]);
            }
            var glow = new GameObject("SummitTreeGlow").AddComponent<Light>();
            glow.transform.SetParent(parent);
            glow.transform.position = pos + new Vector3(0f, 7f, -2f);
            glow.type = LightType.Point; glow.color = new Color(1f, 0.80f, 0.88f); glow.range = 24f; glow.intensity = 3.6f;
        }

        private static ResonanceAltar BuildResonanceAltar(Transform parent, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = new GameObject("ResonanceAltar");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(7.5f, 4f, 5f); bc.center = new Vector3(0f, 2f, 0f);

            Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.25f, 0f), new Vector3(6.8f, 0.5f, 3.2f), mats["TempleStone"], false);
            var peds = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                float px = -2.25f + i * 1.5f;
                var p = Prim(PrimitiveType.Cylinder, go.transform, new Vector3(px, 0.9f + i * 0.15f, 0.6f), new Vector3(0.55f, 0.65f + i * 0.15f, 0.55f), mats["TempleStone"], false);
                peds[i] = Prim(PrimitiveType.Sphere, p.transform, new Vector3(0f, 1.25f, 0f), Vector3.one * 0.65f, mats["GoldNote"], false).GetComponent<Renderer>();
            }
            var comp = go.AddComponent<ResonanceAltar>();
            comp.Configure(peds);
            return comp;
        }

        // ==================== HD-2D HAND-PAINTED CHARACTERS (ZERO CAPSULES!) ====================
        private static SamuraiCatController BuildSamuraiCat(Vector3 spawnPos, Mesh slashMesh, Dictionary<string, Material> mats)
        {
            var go = new GameObject("PlayerSamuraiCat") { tag = "Player" };
            go.transform.position = spawnPos;

            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.radius = 0.45f;
            cc.height = 1.85f;
            cc.slopeLimit = 54f; // Smoothly climbs sculpted mountain slopes!
            cc.stepOffset = 0.65f;

            var vis = new GameObject("Visuals").transform;
            vis.SetParent(go.transform, false);

            // Crisp Hand-Painted Watercolor Samurai Cat Sprite (with Straw Hat & Woven Backpack Sack!)
            var spriteObj = new GameObject("CatSprite");
            spriteObj.transform.SetParent(vis, false);
            spriteObj.transform.localPosition = new Vector3(0f, 0f, 0f);
            spriteObj.transform.localScale = Vector3.one * 0.85f;
            var sr = spriteObj.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Characters/Char_SamuraiCat.png");
            sr.sortingOrder = 10;

            // Ground Contact Shadow Disc
            var shadow = Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.2f, 0.02f, 0.8f), mats["ContactShadow"], false);
            shadow.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Backpack Sack Anchor for incoming Sacred Notes (aligned directly to the woven pack on Kuro-Neko's back!)
            var sackAnchor = new GameObject("BackpackSackAnchor").transform;
            sackAnchor.SetParent(vis, false);
            sackAnchor.localPosition = new Vector3(-0.48f, 1.48f, 0f);

            // Warm Ori Hero Aura Light + Silky Cyan Flow Trail
            var heroLight = new GameObject("HeroAuraLight").AddComponent<Light>();
            heroLight.transform.SetParent(go.transform, false);
            heroLight.transform.localPosition = new Vector3(0f, 1.35f, -1.6f);
            heroLight.type = LightType.Point; heroLight.color = new Color(1f, 0.93f, 0.82f); heroLight.range = 8.5f; heroLight.intensity = 2.2f;

            var trailObj = new GameObject("FlowTrail");
            trailObj.transform.SetParent(go.transform, false);
            trailObj.transform.localPosition = new Vector3(0f, 1.1f, 0.08f);
            var tr = trailObj.AddComponent<TrailRenderer>();
            tr.time = 0.24f; tr.startWidth = 0.22f; tr.endWidth = 0.01f;
            tr.sharedMaterial = mats["GlowCyan"]; tr.shadowCastingMode = ShadowCastingMode.Off;

            var anim = go.AddComponent<SamuraiCatAnimator>();
            anim.Configure(vis, null, null, null, null, null, sackAnchor);

            var ctrl = go.AddComponent<SamuraiCatController>();
            ctrl.ConfigureLinks(sackAnchor, sr, anim, slashMesh, mats["GlowCyan"]);
            return ctrl;
        }

        private static void BuildBeastEnemy(Transform parent, Vector3 pos, EnemyArchetype type, Dictionary<string, Material> mats)
        {
            var go = new GameObject($"Enemy_{type}");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var cc = go.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 1.15f, 0f);
            cc.radius = type == EnemyArchetype.BoarBrute ? 0.78f : 0.55f;
            cc.height = type == EnemyArchetype.BoarBrute ? 2.5f : 2.1f;

            string texPath = type == EnemyArchetype.LynxRonin ? "Assets/Textures/Characters/Char_LynxRonin.png"
                           : type == EnemyArchetype.WolfArcher ? "Assets/Textures/Characters/Char_WolfArcher.png"
                           : type == EnemyArchetype.BoarBrute ? "Assets/Textures/Characters/Char_BoarBrute.png"
                           : "Assets/Textures/Characters/Char_FerretNinja.png";

            float sprScale = type == EnemyArchetype.BoarBrute ? 1.65f : (type == EnemyArchetype.FerretNinja ? 1.25f : 1.42f);

            var vis = new GameObject("SpriteVisual").transform;
            vis.SetParent(go.transform, false);
            vis.localScale = Vector3.one * sprScale;
            var sr = vis.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
            sr.sortingOrder = 8;

            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.3f, 0.02f, 0.8f), mats["ContactShadow"], false);

            GameObject shieldVis = type == EnemyArchetype.BoarBrute
                ? Prim(PrimitiveType.Sphere, go.transform, new Vector3(-0.6f, 1.25f, 0f), new Vector3(0.45f, 2.2f, 1.6f), mats["VioletBarrier"], false)
                : null;

            var barRoot = new GameObject("HpBar");
            barRoot.transform.SetParent(go.transform, false);
            barRoot.transform.localPosition = new Vector3(0f, type == EnemyArchetype.BoarBrute ? 3.2f : 2.75f, 0f);
            Prim(PrimitiveType.Cube, barRoot.transform, Vector3.zero, new Vector3(1.2f, 0.11f, 0.05f), mats["HpBg"], false);
            var fill = Prim(PrimitiveType.Cube, barRoot.transform, new Vector3(0f, 0f, -0.02f), new Vector3(1.14f, 0.07f, 0.05f), mats["HpRed"], false);
            barRoot.SetActive(false);

            go.AddComponent<BeastEnemyController>().Configure(type, new Renderer[] { sr }, shieldVis, barRoot, fill.transform, vis);
        }

        private static WarlordBossController BuildWarlordBoss(Transform parent, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = new GameObject("Boss_ShogunKurokiba");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var cc = go.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 2.0f, 0f);
            cc.radius = 1.15f;
            cc.height = 4.0f;

            var vis = new GameObject("BossSpriteVisual").transform;
            vis.SetParent(go.transform, false);
            vis.localScale = Vector3.one * 1.32f;
            var sr = vis.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Characters/Char_ShogunKurokiba.png");
            sr.sortingOrder = 9;

            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.02f, 1.2f), mats["ContactShadow"], false);

            var shield = Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 2.1f, 0f), Vector3.one * 4.4f, mats["VioletBarrier"], false);
            shield.SetActive(false);

            var bossLight = new GameObject("BossAuraLight").AddComponent<Light>();
            bossLight.transform.SetParent(go.transform, false);
            bossLight.transform.localPosition = new Vector3(0f, 2.4f, -1.8f);
            bossLight.type = LightType.Point; bossLight.color = new Color(0.76f, 0.42f, 1.0f); bossLight.range = 12f; bossLight.intensity = 2.6f;

            var comp = go.AddComponent<WarlordBossController>();
            comp.Configure(new Renderer[] { sr }, shield, 129f, 152f, vis);
            return comp;
        }

        // ==================== UI BUILDERS (IDENTICAL ZERO-CLUTTER ORI HUD + MAP + LAYERED MANGA) ====================
        private static void BuildInvisibleWall(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.AddComponent<BoxCollider>().size = new Vector3(1f, 28f, 8f);
        }

        private static void BuildZoneTrigger(Transform parent, string name, Vector3 pos, Vector3 size, SanctuaryZone z)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            go.AddComponent<ZoneTrigger>().Configure(z);
        }

        private static void BuildEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static (OriHudUI hud, OriWorldMapUI worldMap, LayeredMangaCutsceneUI cutscene, TitleScreenUI title) BuildCompleteUI()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObj = new GameObject("MainCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // 1. Zero-Clutter Ori HUD
            var hudRoot = MakeRect("OriHudRoot", canvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();
            var hud = hudRoot.gameObject.AddComponent<OriHudUI>();

            var sackNotes = new Image[4];
            for (int i = 0; i < 4; i++)
                sackNotes[i] = MakeImage($"PackNote_{i}", hudRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f + i * 38f, -46f), new Vector2(30f, 34f), Color.white);
            AddSoftShadow(MakeText("MapHintTag", hudRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(124f, -84f), new Vector2(180f, 26f), "[M] Sanctuary Map", font, 16, TextAnchor.MiddleLeft, new Color(0.92f, 0.90f, 0.96f, 0.65f)).gameObject);

            var lifeOrbs = new Image[5];
            var energyOrbs = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                lifeOrbs[i] = MakeImage($"LifeOrb_{i}", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-126f - i * 34f, 54f + i * 5f), new Vector2(28f, 28f), Color.white);
                energyOrbs[i] = MakeImage($"EnergyOrb_{i}", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(126f + i * 34f, 54f + i * 5f), new Vector2(28f, 28f), Color.white);
            }
            Vector2[] slotPos = { new Vector2(-46f, 58f), new Vector2(0f, 94f), new Vector2(46f, 58f), new Vector2(0f, 34f) };
            var rings = new Image[4];
            var glyphs = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                rings[i] = MakeImage($"SkillRing_{i}", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), slotPos[i], new Vector2(52f, 52f), Color.white);
                glyphs[i] = MakeImage($"SkillGlyph_{i}", rings[i].transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f), Color.white);
            }

            var bossRoot = MakeRect("BossBarRoot", hudRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(520f, 54f)).gameObject;
            var bossName = MakeText("BossName", bossRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(500f, 28f), "Shogun Kurokiba", font, 20, TextAnchor.MiddleCenter, new Color(0.96f, 0.88f, 1f));
            AddSoftShadow(bossName.gameObject);
            var bossBg = MakeImage("BossHpBg", bossRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(480f, 10f), new Color(0.12f, 0.10f, 0.18f, 0.72f));
            var bossFill = MakeImage("BossHpFill", bossBg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.84f, 0.28f, 0.56f, 0.95f));
            bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal;
            var bossShield = MakeText("BossShield", bossRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -8f), new Vector2(480f, 22f), "", font, 14, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.35f));

            var promptTxt = MakeText("PromptText", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(760f, 34f), "", font, 19, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.86f));
            AddSoftShadow(promptTxt.gameObject);
            var toastTxt = MakeText("ToastText", hudRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(880f, 36f), "", font, 20, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.72f));
            AddSoftShadow(toastTxt.gameObject);

            hud.Bind(hudGroup, lifeOrbs, energyOrbs, rings, glyphs, sackNotes, bossRoot, bossName, bossFill, bossShield, promptTxt, toastTxt);

            // 2. Ori World Map
            var mapUi = BuildOriWorldMap(canvasObj.transform, font);
            // 3. 3D Layered Animated Manga Story Cutscene Player
            var cutscene = BuildLayeredMangaCutscene(canvasObj.transform, font);
            // 4. Clean Translucent Title & Victory Overlay
            var title = BuildTitleAndVictory(canvasObj.transform, font);

            return (hud, mapUi, cutscene, title);
        }

        private static OriWorldMapUI BuildOriWorldMap(Transform canvasT, Font font)
        {
            var mapObj = MakeImage("OriWorldMapRoot", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.09f, 0.15f, 0.88f)).gameObject;
            var mapUi = mapObj.AddComponent<OriWorldMapUI>();
            AddSoftShadow(MakeText("MapTitle", mapObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(700f, 44f), "CHERRY-BLOSSOM SANCTUARY", font, 28, TextAnchor.MiddleCenter, new Color(0.68f, 0.94f, 1f)).gameObject);

            var content = MakeRect("MapContent", mapObj.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 440f));
            MakeImage("PathLine", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(920f, 6f), new Color(0.32f, 0.78f, 0.88f, 0.45f));

            string[] zoneNames = { "Courtyard", "Spring Ridge", "Chime Gorge", "Lantern Terrace", "Silent Ascent", "Boss Summit" };
            Vector2[] zonePos = { new Vector2(-430f, -18f), new Vector2(-265f, 24f), new Vector2(-85f, 52f), new Vector2(95f, -24f), new Vector2(260f, 34f), new Vector2(425f, 76f) };
            Vector2[] zoneSizes = { new Vector2(130f, 64f), new Vector2(160f, 76f), new Vector2(168f, 94f), new Vector2(150f, 72f), new Vector2(135f, 66f), new Vector2(175f, 92f) };
            var zoneImgs = new Image[6];
            for (int i = 0; i < 6; i++)
            {
                zoneImgs[i] = MakeImage($"MapZone_{i}", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), zonePos[i], zoneSizes[i], new Color(0.22f, 0.62f, 0.72f, 0.75f));
                MakeText($"Label_{i}", zoneImgs[i].transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -20f), new Vector2(160f, 24f), zoneNames[i], font, 14, TextAnchor.MiddleCenter, new Color(0.82f, 0.94f, 1f, 0.85f));
            }

            Vector2[] notePos = { new Vector2(-220f, 52f), new Vector2(-30f, 78f), new Vector2(135f, 8f), new Vector2(280f, 64f) };
            var noteImgs = new Image[4];
            for (int i = 0; i < 4; i++) noteImgs[i] = MakeImage($"MapNote_{i}", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), notePos[i], new Vector2(28f, 30f), new Color(1f, 0.85f, 0.30f));

            Vector2[] shrinePos = { new Vector2(-290f, 6f), new Vector2(-110f, 30f), new Vector2(70f, -38f) };
            var shrineImgs = new Image[3];
            for (int i = 0; i < 3; i++) shrineImgs[i] = MakeImage($"MapShrine_{i}", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), shrinePos[i], new Vector2(22f, 22f), new Color(0.45f, 0.96f, 1f));

            var catMarker = MakeImage("PlayerMapMarker", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f), new Color(1f, 0.94f, 0.78f)).rectTransform;
            var footer = MakeText("MapFooter", mapObj.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(1100f, 32f), "SANCTUARY MAP", font, 16, TextAnchor.MiddleCenter, new Color(0.75f, 0.90f, 0.98f, 0.82f));
            mapUi.Bind(mapObj, content, catMarker, zoneImgs, noteImgs, shrineImgs, footer);
            return mapUi;
        }

        private static LayeredMangaCutsceneUI BuildLayeredMangaCutscene(Transform canvasT, Font font)
        {
            var rootImg = MakeImage("MangaCutsceneRoot", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.05f, 0.09f, 0.96f));
            var fade = rootImg.gameObject.AddComponent<CanvasGroup>();
            var cutscene = rootImg.gameObject.AddComponent<LayeredMangaCutsceneUI>();
            var header = MakeText("ChapterHeader", rootImg.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(960f, 40f), "PROLOGUE", font, 22, TextAnchor.MiddleCenter, new Color(0.96f, 0.82f, 0.88f, 0.92f));

            var frame3D = MakeImage("MangaFrame3D", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 34f), new Vector2(1380f, 750f), new Color(0.98f, 0.96f, 0.92f, 1f)).rectTransform;
            var innerMask = MakeImage("PanelMask", frame3D, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-22f, -22f), Color.black);
            innerMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var artObj = new GameObject("PanelArtwork");
            artObj.transform.SetParent(innerMask.transform, false);
            var artImg = artObj.AddComponent<RawImage>();
            artImg.rectTransform.anchorMin = Vector2.zero; artImg.rectTransform.anchorMax = Vector2.one;
            artImg.rectTransform.offsetMin = Vector2.zero; artImg.rectTransform.offsetMax = Vector2.zero;

            var petals = new RectTransform[14];
            for (int i = 0; i < petals.Length; i++)
                petals[i] = MakeImage($"StoryPetal_{i}", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Random.Range(-920f, 920f), Random.Range(-500f, 500f)), new Vector2(Random.Range(14f, 26f), Random.Range(20f, 34f)), new Color(1f, 0.80f, 0.88f, Random.Range(0.45f, 0.82f))).rectTransform;

            var capBg = MakeImage("MangaCaptionBox", rootImg.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(1260f, 118f), new Color(0.08f, 0.07f, 0.12f, 0.90f));
            var speaker = MakeText("SpeakerTag", capBg.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(180f, -20f), new Vector2(320f, 28f), "NARRATOR", font, 16, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.42f));
            var caption = MakeText("CaptionText", capBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1180f, 74f), "", font, 22, TextAnchor.MiddleLeft, new Color(0.97f, 0.96f, 0.94f));
            var hint = MakeText("ContinueHint", rootImg.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(820f, 28f), "[SPACE / CLICK] CONTINUE", font, 15, TextAnchor.MiddleCenter, new Color(0.84f, 0.82f, 0.90f, 0.72f));

            var t1 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_01_Sanctuary.jpg");
            var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_02_SilenceRaid.jpg");
            var t3 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_03_CatVow.jpg");
            var t4 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_04_BossStandoff.jpg");
            var t5 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_05_HarmonyRestored.jpg");

            var intro = new[]
            {
                new LayeredMangaCutsceneUI.MangaPanelData { artwork = t1, speakerTag = "THE SINGING VALLEY", caption = "For generations, the Great Sakura Tree sang across the mountains—four sacred notes woven into wind, petals, and lantern light.", panStart = new Vector2(-24f, -6f), panEnd = new Vector2(24f, 8f), zoomStart = 1.06f, zoomEnd = 1.15f, tiltDegrees = 2.6f },
                new LayeredMangaCutsceneUI.MangaPanelData { artwork = t2, speakerTag = "THE RAID OF SILENCE", caption = "Until Shogun Kurokiba and his armored beast clan tore the four notes from the summit—leaving every hillside pale and silent.", panStart = new Vector2(26f, 6f), panEnd = new Vector2(-22f, -6f), zoomStart = 1.12f, zoomEnd = 1.05f, tiltDegrees = 3.0f },
                new LayeredMangaCutsceneUI.MangaPanelData { artwork = t3, speakerTag = "KURO-NEKO — WANDERING SAMURAI", caption = "With an empty woven pack on his back and steel at his side, one lone samurai cat climbs the mountains to restore the lost melody.", panStart = new Vector2(-18f, -4f), panEnd = new Vector2(20f, 6f), zoomStart = 1.05f, zoomEnd = 1.14f, tiltDegrees = 2.4f }
            };
            var preBoss = new[] { new LayeredMangaCutsceneUI.MangaPanelData { artwork = t4, speakerTag = "SUMMIT GATE — FINAL STANDOFF", caption = "All four sacred notes hum warmly inside Kuro-Neko's woven pack. Beyond the moonlit arch stands Shogun Kurokiba—blade drawn against the song.", panStart = new Vector2(-22f, 0f), panEnd = new Vector2(22f, 4f), zoomStart = 1.06f, zoomEnd = 1.15f, tiltDegrees = 2.8f } };
            var victory = new[] { new LayeredMangaCutsceneUI.MangaPanelData { artwork = t5, speakerTag = "ARPEGGIO RESTORED", caption = "Do, Mi, Sol, Si—the four notes rise from the woven pack into the dawn sky. The Great Sakura Tree blooms once more.", panStart = new Vector2(0f, -14f), panEnd = new Vector2(0f, 14f), zoomStart = 1.05f, zoomEnd = 1.14f, tiltDegrees = 2.0f } };

            cutscene.ConfigurePanels(intro, preBoss, victory);
            cutscene.BindUI(rootImg.gameObject, fade, frame3D, artImg, petals, header, speaker, caption, hint);
            return cutscene;
        }

        private static TitleScreenUI BuildTitleAndVictory(Transform canvasT, Font font)
        {
            var titleBg = MakeImage("TitleOverlay", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.04f, 0.10f, 0.56f)).gameObject;
            var ui = canvasT.gameObject.AddComponent<TitleScreenUI>();
            AddSoftShadow(MakeText("TitleLogo", titleBg.transform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(820f, 110f), "A R P E G G I O", font, 72, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.88f)).gameObject);
            AddSoftShadow(MakeText("TitleSub", titleBg.transform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(720f, 36f), "A 2.5D Samurai Cat Musical Adventure", font, 22, TextAnchor.MiddleCenter, new Color(0.95f, 0.78f, 0.86f)).gameObject);

            var playBtn = MakeButton("BtnPlay", titleBg.transform, new Vector2(0.5f, 0.44f), new Vector2(260f, 54f), "Play Story", font, new Color(0.76f, 0.30f, 0.42f, 0.92f));
            var ctrlBtn = MakeButton("BtnControls", titleBg.transform, new Vector2(0.5f, 0.36f), new Vector2(260f, 46f), "Controls", font, new Color(0.18f, 0.22f, 0.32f, 0.85f));
            var muteBtn = MakeButton("BtnMute", titleBg.transform, new Vector2(0.5f, 0.29f), new Vector2(260f, 44f), "Audio: On", font, new Color(0.18f, 0.22f, 0.32f, 0.85f));

            var ctrlPanel = MakeImage("ControlsModal", titleBg.transform, new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(860f, 115f), new Color(0.08f, 0.09f, 0.15f, 0.88f)).gameObject;
            MakeText("CtrlTxt", ctrlPanel.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -12f),
                "A / D: Move   •   SPACE: Jump / Double Jump / Arpeggio Bounce on Bells   •   M / TAB: Ori World Map\nLMB / J: Katana Combo (+Energy)   •   SHIFT: Wind Dash   •   RMB: Spirit Arc   •   Q: Chord Smash   •   E / 1-4: Interact & Altar",
                font, 17, TextAnchor.MiddleCenter, new Color(0.92f, 0.94f, 0.98f));

            var vicObj = MakeImage("VictoryOverlay", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.05f, 0.10f, 0.78f)).gameObject;
            MakeText("VicTitle", vicObj.transform, new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(800f, 80f), "HARMONY RESTORED", font, 56, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.42f));
            MakeText("VicSub", vicObj.transform, new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(720f, 40f), "Thank you for playing Arpeggio — Milestone 2 Prototype", font, 22, TextAnchor.MiddleCenter, Color.white);
            var replayBtn = MakeButton("BtnReplay", vicObj.transform, new Vector2(0.5f, 0.38f), new Vector2(240f, 52f), "Play Again", font, new Color(0.76f, 0.30f, 0.42f, 0.92f));

            ui.Bind(titleBg, ctrlPanel, playBtn, ctrlBtn, muteBtn, muteBtn.GetComponentInChildren<Text>(), vicObj, replayBtn);
            return ui;
        }

        private static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider) { var c = go.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); }
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.anchoredPosition = anchoredPos; rt.sizeDelta = sizeDelta;
            return rt;
        }

        private static Image MakeImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Color col)
        {
            var rt = MakeRect(name, parent, anchorMin, anchorMax, anchoredPos, sizeDelta);
            var img = rt.gameObject.AddComponent<Image>(); img.color = col; return img;
        }

        private static Text MakeText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, string content, Font font, int size, TextAnchor align, Color col)
        {
            var rt = MakeRect(name, parent, anchorMin, anchorMax, anchoredPos, sizeDelta);
            var txt = rt.gameObject.AddComponent<Text>(); txt.font = font; txt.fontSize = size; txt.alignment = align; txt.color = col; txt.text = content; return txt;
        }

        private static Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 size, string label, Font font, Color bg)
        {
            var img = MakeImage(name, parent, anchor, anchor, Vector2.zero, size, bg);
            var btn = img.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
            MakeText("Label", img.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, label, font, 22, TextAnchor.MiddleCenter, Color.white);
            return btn;
        }

        private static void AddSoftShadow(GameObject go)
        {
            var s = go.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.72f);
            s.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }
}
