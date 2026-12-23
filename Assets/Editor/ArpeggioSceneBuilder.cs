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
    /// Builds the complete 3-Scene Unity 6 URP 2.5D Ori-inspired Arpeggio game:
    /// 0. Assets/Scenes/00_MainMenu.unity         — Live animated painted valley backdrop, petals, koto music, Title + 3-panel Manga Prologue
    /// 1. Assets/Scenes/01_MountainSanctuary.unity — Sculpted mountain climb, Valley -> Chime Gorge Waterfall parallax crossfade,
    ///                                               animated waterfalls, Quaternius 3D props, HD-2D heroes & enemies, Shrines, Notes, Gate + Portal
    /// 2. Assets/Scenes/02_BossSanctum.unity       — Moonlit Boss Summit backed by Bg_03_MoonlitBossSummit, Shogun Kurokiba, Resonance Altar, Cutscenes
    /// </summary>
    public static partial class ArpeggioSceneBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/00_MainMenu.unity";
        private const string MountainScenePath = "Assets/Scenes/01_MountainSanctuary.unity";
        private const string BossScenePath = "Assets/Scenes/02_BossSanctum.unity";
        private const string MatDir = "Assets/Materials";
        private const string SettingsDir = "Assets/Settings";

        // 02_BossSanctum sculpted moonlit mountain peak terrace
        private static readonly Vector2[] BossSummitProfile =
        {
            new Vector2(-10f, 2.4f), new Vector2(-4f, 3.8f), new Vector2(1f, 4.4f), new Vector2(9f, 4.5f),
            new Vector2(17f, 4.6f),  new Vector2(25f, 4.8f), new Vector2(31f, 4.4f), new Vector2(37f, 3.0f)
        };

        // 00_MainMenu scenic overlook terrace
        private static readonly Vector2[] MainMenuOverlookProfile =
        {
            new Vector2(-12f, 0.2f), new Vector2(-7f, 0.7f), new Vector2(-3f, 0.85f), new Vector2(1f, 0.25f),
            new Vector2(7f, -0.6f),  new Vector2(13f, -1.2f)
        };

        [MenuItem("Arpeggio/Rebuild All 3 Scenes")]
        public static void BuildAllScenesMenu()
        {
            BuildAllScenes();
            CaptureEditorPreviewScreenshots();
        }

        public static void BuildFromCommandLine()
        {
            BuildAllScenes();
            CaptureEditorPreviewScreenshots();
        }

        public static void BuildAllScenes()
        {
            EnsureFolders();
            ConfigureTextureImporters();

            var slashMesh = ArpeggioMeshFactory.GetOrCreateSlashArc();
            var bellMesh = ArpeggioMeshFactory.GetOrCreateChimeBell();
            var crystalMesh = ArpeggioMeshFactory.GetOrCreateCrystal();
            var mats = CreateMaterials();

            PrepareValleyMaterials();
            ValleyMeshes.Begin();
            BuildMainMenuScene(mats);
            BuildMountainSanctuaryScene(slashMesh, bellMesh, crystalMesh, mats);
            BuildBossSanctumScene(slashMesh, crystalMesh, mats);
            ValleyMeshes.End();

            // Register all 3 scenes in exact order, removing obsolete MainGame.unity / SampleScene.unity
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(MountainScenePath, true),
                new EditorBuildSettingsScene(BossScenePath, true)
            };

            AssetDatabase.SaveAssets();
            // Reload every scene and make sure no component got lost while saving.
            foreach (var path in new[] { BossScenePath, MountainScenePath, MainMenuScenePath })
            {
                var opened = EditorSceneManager.OpenScene(path, OpenSceneMode.Single); int lost = 0;
                foreach (var top in opened.GetRootGameObjects())
                    foreach (var child in top.GetComponentsInChildren<Transform>(true)) lost += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
                if (lost > 0) Debug.LogError($"[ArpeggioSceneBuilder] {path}: {lost} components lost their script. Each saved component needs its own file.");
            }
            Debug.Log("[ArpeggioSceneBuilder] Successfully built all 3 scenes (00_MainMenu, 01_MountainSanctuary, 02_BossSanctum)!");
        }

        // ==================== SCENE 0: 00_MainMenu ====================
        private static void BuildMainMenuScene(Dictionary<string, Material> mats)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = BuildLightingAndPostProcess(new Color(0.98f, 0.74f, 0.70f), 1.12f, new Color(0.30f, 0.28f, 0.44f), new Color(0.42f, 0.36f, 0.56f));
            var cam = BuildMainCamera(new Vector3(0.2f, 3.1f, -10.6f), 3.0f, false);
            cam.gameObject.AddComponent<TitleCamera>();
            var backdrop = BuildParallaxBackdrop(cam, mats["ParallaxMenu"], zDepth: 52f, parallax: 0.08f, refX: 0f, refY: 3.6f, vertOffset: 1.0f, enableCrossfade: false, breathingDrift: true);
            mats["ParallaxMenu"].SetColor("_Tint", new Color(0.78f, 0.70f, 0.98f)); EditorUtility.SetDirty(mats["ParallaxMenu"]);
            var petalPs = BuildSakuraPetalSystem(cam.transform, mats["GlowPink"], 22f);

            var mgrRoot = new GameObject("_Managers");
            var gm = mgrRoot.AddComponent<GameManager>();
            gm.ConfigureSceneRole(ArpeggioSceneRole.MainMenu);
            mgrRoot.AddComponent<GameFeelManager>();
            mgrRoot.AddComponent<AtmosphereManager>().Configure(sun, mats["ParallaxMenu"], petalPs);
            BuildStandaloneMusicManager();
            var lake = BuildLake(mats, 0f, false);

            BuildEventSystem();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObj = CreateCanvasRoot();

            var films = BuildCinema(m => { FourTowns(400f, m); SummitSet(800f, m); CliffSet(900f, m); }, mats, lake);
            BuildTitleOverlay(canvasObj.transform);

            gm.ConfigureSceneRefs(null, null, null, null, films, null);
            backdrop.GetComponent<ParallaxBackdropRig>().SyncImmediate(cam);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        // ==================== SCENE 1: 01_MountainSanctuary ====================
        private static void BuildMountainSanctuaryScene(Mesh slashMesh, Mesh bellMesh, Mesh crystalMesh, Dictionary<string, Material> mats)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = BuildLightingAndPostProcess(
                new Color(1.0f, 0.88f, 0.78f), 1.42f,
                new Color(0.24f, 0.19f, 0.28f),
                new Color(0.32f, 0.23f, 0.33f));

            var cam = BuildMainCamera(new Vector3(2f, 5.2f, -14.8f), 4.5f, true);
            var followCam = cam.GetComponent<OriFollowCamera>();

            var backdrop = BuildParallaxBackdrop(
                cam, mats["ParallaxSanctuary"], zDepth: 52f, parallax: 0.12f,
                refX: 64f, refY: 6f, vertOffset: 1.4f,
                enableCrossfade: true, startX: 42f, endX: 74f, breathingDrift: false);

            var petalPs = BuildSakuraPetalSystem(cam.transform, mats["GlowPink"], 18f);

            var mgrRoot = new GameObject("_Managers");
            var gm = mgrRoot.AddComponent<GameManager>();
            gm.ConfigureSceneRole(ArpeggioSceneRole.MountainSanctuary);
            mgrRoot.AddComponent<MapExplorer>();
            mgrRoot.AddComponent<RaiderWatch>();
            mgrRoot.AddComponent<GameFeelManager>();
            var atmo = mgrRoot.AddComponent<AtmosphereManager>();
            atmo.Configure(sun, mats["ParallaxSanctuary"], petalPs);

            BuildStandaloneMusicManager();

            var worldRoot = new GameObject("SanctuaryWorld_Valley");
            var gate = BuildValley(worldRoot.transform, crystalMesh, mats);
            var rig = backdrop.GetComponent<ParallaxBackdropRig>();
            ConfigureValleyBackdrop(rig);
            rig.SyncImmediate(cam);

            var cat = BuildSamuraiCat(new Vector3(2f, 3.3f, 0f), mats);
            followCam.SetLimits(-6f, 915f);
            followCam.Configure(cat.transform, backdrop.transform);

            BuildEventSystem();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObj = CreateCanvasRoot();
            BuildOriHud(canvasObj.transform, font);
            var mapUi = BuildOriWorldMap(canvasObj.transform, isBossScene: false);

            gm.ConfigureSceneRefs(cat, gate, null, null, BuildCinema(null, mats), mapUi);

            EditorSceneManager.SaveScene(scene, MountainScenePath);
        }

        // ==================== SCENE 2: 02_BossSanctum ====================
        private static void BuildBossSanctumScene(Mesh slashMesh, Mesh crystalMesh, Dictionary<string, Material> mats)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Cool moonlit indigo-lavender twilight matching Bg_03_MoonlitBossSummit (bright enough to read all 3D stonework & sakura!)
            var sun = BuildLightingAndPostProcess(
                new Color(0.84f, 0.84f, 1.0f), 1.42f,
                new Color(0.24f, 0.22f, 0.36f),
                new Color(0.16f, 0.14f, 0.28f));

            var cam = BuildMainCamera(new Vector3(3.5f, 6.8f, -17.0f), 4.5f, true);
            var followCam = cam.GetComponent<OriFollowCamera>();

            var backdrop = BuildParallaxBackdrop(
                cam, mats["ParallaxBossSummit"], zDepth: 52f, parallax: 0.12f,
                refX: 16f, refY: 6.5f, vertOffset: 1.6f,
                enableCrossfade: false, breathingDrift: false);

            var petalPs = BuildSakuraPetalSystem(cam.transform, mats["GlowPink"], 22f);

            var mgrRoot = new GameObject("_Managers");
            var gm = mgrRoot.AddComponent<GameManager>();
            gm.ConfigureSceneRole(ArpeggioSceneRole.BossSanctum);
            mgrRoot.AddComponent<GameFeelManager>();
            var atmo = mgrRoot.AddComponent<AtmosphereManager>();
            atmo.Configure(sun, mats["ParallaxBossSummit"], petalPs);

            BuildStandaloneMusicManager();

            var worldRoot = new GameObject("BossSummitWorld");
            UseValleyKit(worldRoot.transform, mats);
            Land(SanctuaryZone.SummitPath, false, 0.75f, BossSummitProfile);
            Distance(SanctuaryZone.SummitPath, -14f, 44f, _ => 2f, 77);

            BuildInvisibleWall(worldRoot.transform, "LeftBound", new Vector3(-4.2f, 10f, 0f));
            BuildInvisibleWall(worldRoot.transform, "RightBound", new Vector3(32.5f, 10f, 0f));
            BuildZoneTrigger(worldRoot.transform, "Zone_BossSanctum", new Vector3(14f, 8f, 0f), new Vector3(46f, 24f, 8f), SanctuaryZone.BossSanctum);

            DecorateBossSummitWithQuaternius(worldRoot.transform, mats);

            // Moonlit Summit Spirit Well (Checkpoint before Shogun Kurokiba)
            BuildSpiritSaveWell(worldRoot.transform, new Vector3(0.5f, SampleBossY(0.5f), 0f), "BossSummitWell", "Moonlit Summit Spirit Well", true, crystalMesh, mats);

            // Shogun Kurokiba + 4-Pedestal Resonance Altar beneath the moonlit Great Sakura Spirit Tree
            var boss = BuildWarlordBoss(worldRoot.transform, new Vector3(19.5f, SampleBossY(19.5f), 0f), -1.0f, 29.5f, mats, slashMesh);

            var cat = BuildSamuraiCat(new Vector3(3.5f, SampleBossY(3.5f) + 0.1f, 0f), mats);
            followCam.Configure(cat.transform, backdrop.transform);

            BuildEventSystem();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObj = CreateCanvasRoot();
            BuildOriHud(canvasObj.transform, font);
            var mapUi = BuildOriWorldMap(canvasObj.transform, isBossScene: true);
            var films = BuildCinema(m => { ArenaActors(m); FourTowns(400f, m); }, mats, BuildLake(mats, 300f, true));
            var rhythmUi = BuildBambooFluteRhythmUI(canvasObj.transform, font);
            BuildVictoryOverlay(canvasObj.transform);

            gm.ConfigureSceneRefs(cat, null, boss, null, films, mapUi, rhythmUi);

            EditorSceneManager.SaveScene(scene, BossScenePath);
        }

        // ==================== SCREENSHOT CAPTURE ACROSS ALL 3 SCENES ====================
        public static void CaptureEditorPreviewScreenshots()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots"));
            Directory.CreateDirectory(outDir);

            // 1. 00_MainMenu Sanctuary Valley
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 3.6f, -15.0f);
                cam.transform.rotation = Quaternion.Euler(2.5f, 0f, 0f);
                var rig = Object.FindAnyObjectByType<ParallaxBackdropRig>();
                if (rig != null) rig.SyncImmediate(cam);
                RenderCameraToPng(cam, Path.Combine(outDir, "01_MainMenu_Sanctuary.png"), 1920, 1080); // Warmup
                RenderCameraToPng(cam, Path.Combine(outDir, "01_MainMenu_Sanctuary.png"), 1920, 1080);
            }

            // 2 & 3. 01_MountainSanctuary (Courtyard/Climb & Chime Gorge Waterfall)
            EditorSceneManager.OpenScene(MountainScenePath, OpenSceneMode.Single);
            cam = Camera.main;
            if (cam != null)
            {
                var rig = Object.FindAnyObjectByType<ParallaxBackdropRig>();

                void Shot(string file, float x, float y)
                {
                    cam.transform.position = new Vector3(x, y + 2.9f, -17.6f);
                    cam.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);
                    if (rig != null) rig.SyncImmediate(cam);
                    RenderCameraToPng(cam, Path.Combine(outDir, file), 1920, 1080);
                }
                Shot("02_MountainClimb_Courtyard.png", 8f, 3.2f);
                Shot("03_ChimeGorge_Waterfall.png", 398f, 23.5f);
            }

            // 4. 02_BossSanctum (Moonlit Boss Summit)
            EditorSceneManager.OpenScene(BossScenePath, OpenSceneMode.Single);
            cam = Camera.main;
            if (cam != null)
            {
                var rig = Object.FindAnyObjectByType<ParallaxBackdropRig>();
                cam.transform.position = new Vector3(15.5f, 7.6f, -18.0f);
                cam.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);
                if (rig != null) rig.SyncImmediate(cam);
                RenderCameraToPng(cam, Path.Combine(outDir, "04_BossSummit_Moonlit.png"), 1920, 1080);
            }

            // Return cleanly to Main Menu without saving preview camera moves
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Debug.Log("[ArpeggioSceneBuilder] Captured all 4 1920x1080 PNG screenshots across the 3 scenes to " + outDir);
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

        // ==================== TERRAIN HEIGHT SAMPLERS ====================
        private static float SampleBossY(float x) => SampleProfile(BossSummitProfile, x);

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
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures/Backdrops", "Assets/Textures/Story" }))
            {
                var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.sRGBTexture = true;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.npotScale = TextureImporterNPOTScale.None;
                    imp.mipmapEnabled = false;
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
                    imp.spritePivot = new Vector2(0.5f, 0.0f);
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

            if (AssetDatabase.IsValidFolder("Assets/Textures/UI"))
            {
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures/UI" }))
                {
                    var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as TextureImporter;
                    if (imp != null)
                    {
                        imp.textureType = TextureImporterType.Sprite;
                        imp.spriteImportMode = SpriteImportMode.Single;
                        imp.alphaIsTransparency = true;
                        imp.filterMode = FilterMode.Bilinear;
                        imp.mipmapEnabled = false;
                        imp.maxTextureSize = 2048;
                        imp.SaveAndReimport();
                    }
                }
            }
        }

        // ==================== MATERIALS ====================
        private static Dictionary<string, Material> CreateMaterials()
        {
            var soft = Shader.Find("Arpeggio/SoftPainterly") ?? Shader.Find("Universal Render Pipeline/Lit");
            var parallaxSh = Shader.Find("Arpeggio/ParallaxBackdrop") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var waterfallSh = Shader.Find("Arpeggio/AnimatedWaterfall") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");

            var bgValley = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Backdrops/Bg_01_SanctuaryValley.jpg");
            var bgWaterfall = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Backdrops/Bg_02_ChimeGorgeWaterfall.jpg");
            var bgBoss = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Backdrops/Bg_03_MoonlitBossSummit.jpg");

            var d = new Dictionary<string, Material>();
            d["ParallaxMenu"] = MakeParallaxMat("Mat_ParallaxMenu", parallaxSh, bgValley, bgValley, new Color(0.32f, 0.26f, 0.42f, 0.24f));
            d["ParallaxSanctuary"] = MakeParallaxMat("Mat_ParallaxSanctuary", parallaxSh, bgValley, bgWaterfall, new Color(0.24f, 0.30f, 0.46f, 0.26f));
            d["ParallaxBossSummit"] = MakeParallaxMat("Mat_ParallaxBossSummit", parallaxSh, bgBoss, bgBoss, new Color(0.24f, 0.22f, 0.38f, 0.28f));

            d["AnimatedWaterfall"] = MakeWaterfallMat("Mat_AnimatedWaterfall", waterfallSh);

            d["CliffRock"] = MakeSoftMat("Mat_CliffRock", soft, new Color(0.34f, 0.30f, 0.40f), new Color(0.16f, 0.14f, 0.24f), new Color(0.95f, 0.84f, 0.90f), 0.50f, 0.55f);
            d["MossTop"] = MakeSoftMat("Mat_MossTop", soft, new Color(0.34f, 0.54f, 0.38f), new Color(0.18f, 0.28f, 0.30f), new Color(0.92f, 1.00f, 0.82f), 0.65f, 0.18f);
            d["RockMossy"] = MakeSoftMat("Mat_RockMossy", soft, new Color(0.44f, 0.42f, 0.50f), new Color(0.22f, 0.20f, 0.32f), new Color(1.00f, 0.90f, 0.92f), 0.55f, 0.40f);
            d["TempleStone"] = MakeSoftMat("Mat_TempleStone", soft, new Color(0.64f, 0.60f, 0.64f), new Color(0.30f, 0.28f, 0.40f), new Color(1f, 0.94f, 0.88f), 0.55f, 0.30f);
            d["Bark"] = MakeSoftMat("Mat_TreeBark", soft, new Color(0.25f, 0.17f, 0.17f), new Color(0.12f, 0.09f, 0.16f), new Color(0.85f, 0.65f, 0.68f), 0.28f, 0.48f);
            d["SakuraPink"] = MakeSoftMat("Mat_SakuraPink", soft, new Color(0.98f, 0.68f, 0.78f), new Color(0.46f, 0.28f, 0.46f), new Color(1f, 0.92f, 0.96f), 0.72f, 0.20f);
            d["SakuraDeep"] = MakeSoftMat("Mat_SakuraDeep", soft, new Color(0.86f, 0.52f, 0.66f), new Color(0.36f, 0.20f, 0.38f), new Color(1f, 0.86f, 0.92f), 0.55f, 0.25f);
            d["FoliageGreen"] = MakeSoftMat("Mat_FoliageGreen", soft, new Color(0.24f, 0.46f, 0.34f), new Color(0.12f, 0.22f, 0.24f), new Color(0.75f, 0.95f, 0.76f), 0.50f, 0.30f);
            d["ToriiRed"] = MakeSoftMat("Mat_ToriiRed", soft, new Color(0.74f, 0.20f, 0.20f), new Color(0.28f, 0.10f, 0.18f), new Color(1f, 0.72f, 0.62f), 0.40f, 0.35f);
            d["FgSilhouette"] = MakeSoftMat("Mat_FgSilhouette", soft, new Color(0.07f, 0.06f, 0.11f), new Color(0.04f, 0.04f, 0.08f), new Color(0.36f, 0.26f, 0.38f), 0.20f, 0.75f);

            d["GoldNote"] = MakeSoftMat("Mat_GoldNote", soft, new Color(1.0f, 0.85f, 0.32f), new Color(0.65f, 0.45f, 0.15f), Color.white, 1.0f, 0.05f, new Color(1f, 0.82f, 0.24f) * 1.55f);
            d["ChimeBell"] = MakeSoftMat("Mat_ChimeBell", soft, new Color(0.96f, 0.78f, 0.34f), new Color(0.45f, 0.32f, 0.16f), Color.white, 0.95f, 0.15f, new Color(1f, 0.78f, 0.28f) * 0.95f);
            d["ShrineCyan"] = MakeSoftMat("Mat_ShrineCyan", soft, new Color(0.35f, 0.92f, 1.0f), new Color(0.18f, 0.48f, 0.65f), Color.white, 1.1f, 0.05f, new Color(0.30f, 0.88f, 1.0f) * 1.5f);
            d["LanternGlow"] = MakeSoftMat("Mat_LanternGlow", soft, new Color(1.0f, 0.86f, 0.50f), new Color(0.8f, 0.55f, 0.25f), Color.white, 0.5f, 0.0f, new Color(1.0f, 0.78f, 0.35f) * 1.85f);
            d["VioletBarrier"] = MakeTransparentMat("Mat_VioletBarrier", new Color(0.62f, 0.25f, 0.95f, 0.32f));
            d["PortalCore"] = MakeTransparentMat("Mat_PortalCore", new Color(0.42f, 0.92f, 1.0f, 0.58f));
            d["GlowCyan"] = MakeMat("Mat_GlowCyan", unlit, new Color(0.45f, 0.96f, 1.0f) * 1.7f);
            d["GlowPink"] = MakeMat("Mat_GlowPink", unlit, new Color(1.0f, 0.78f, 0.88f) * 1.3f);
            d["ContactShadow"] = MakeTransparentMat("Mat_ContactShadow", new Color(0.05f, 0.04f, 0.08f, 0.55f));

            // 3D Character & Equipment Painterly Materials
            d["CatFur"] = MakeSoftMat("Mat_CatFur", soft, new Color(0.86f, 0.66f, 0.44f), new Color(0.42f, 0.30f, 0.26f), new Color(1f, 0.95f, 0.85f), 0.85f, 0.15f);
            d["CatKimono"] = MakeSoftMat("Mat_CatKimono", soft, new Color(0.22f, 0.20f, 0.24f), new Color(0.12f, 0.11f, 0.18f), new Color(0.85f, 0.92f, 1f), 0.65f, 0.20f);
            d["CatCloak"] = MakeSoftMat("Mat_CatCloak", soft, new Color(0.24f, 0.36f, 0.56f), new Color(0.14f, 0.20f, 0.36f), new Color(0.75f, 0.90f, 1f), 0.75f, 0.22f);
            d["CatScarf"] = MakeSoftMat("Mat_CatScarf", soft, new Color(0.86f, 0.20f, 0.22f), new Color(0.40f, 0.10f, 0.18f), new Color(1f, 0.76f, 0.72f), 0.70f, 0.15f);
            d["StrawHat"] = MakeSoftMat("Mat_StrawHat", soft, new Color(0.88f, 0.76f, 0.50f), new Color(0.46f, 0.36f, 0.24f), new Color(1f, 0.96f, 0.80f), 0.78f, 0.18f);
            d["WovenSack"] = MakeSoftMat("Mat_WovenSack", soft, new Color(0.78f, 0.64f, 0.42f), new Color(0.40f, 0.30f, 0.22f), new Color(1f, 0.90f, 0.62f), 0.72f, 0.20f);
            d["KatanaBlade"] = MakeSoftMat("Mat_KatanaBlade", soft, new Color(0.88f, 0.95f, 1.0f), new Color(0.45f, 0.55f, 0.70f), Color.white, 1.1f, 0.05f, new Color(0.35f, 0.72f, 0.95f) * 0.6f);
            d["EyeAmber"] = MakeMat("Mat_EyeAmber", unlit, new Color(2.0f, 1.64f, 0.44f));
            d["EyeViolet"] = MakeMat("Mat_EyeViolet", unlit, new Color(2.04f, 0.72f, 2.40f));
            d["PinkNose"] = MakeSoftMat("Mat_PinkNose", soft, new Color(0.95f, 0.54f, 0.62f), new Color(0.50f, 0.22f, 0.30f), Color.white, 0.4f, 0.10f);
            d["BambooStaff"] = MakeSoftMat("Mat_BambooStaff", soft, new Color(0.72f, 0.60f, 0.32f), new Color(0.36f, 0.28f, 0.16f), new Color(1f, 0.94f, 0.72f), 0.55f, 0.20f);
            d["IvoryTusk"] = MakeSoftMat("Mat_IvoryTusk", soft, new Color(0.96f, 0.92f, 0.80f), new Color(0.55f, 0.48f, 0.38f), Color.white, 0.65f, 0.12f);

            d["LynxArmor"] = MakeSoftMat("Mat_LynxArmor", soft, new Color(0.56f, 0.22f, 0.24f), new Color(0.24f, 0.10f, 0.18f), new Color(1f, 0.68f, 0.60f), 0.55f, 0.28f);
            d["WolfHood"] = MakeSoftMat("Mat_WolfHood", soft, new Color(0.48f, 0.42f, 0.32f), new Color(0.22f, 0.20f, 0.24f), new Color(0.95f, 0.86f, 0.68f), 0.50f, 0.30f);
            d["BoarIron"] = MakeSoftMat("Mat_BoarIron", soft, new Color(0.30f, 0.32f, 0.36f), new Color(0.14f, 0.14f, 0.20f), new Color(0.80f, 0.84f, 0.92f), 0.55f, 0.35f);
            d["NinjaBlack"] = MakeSoftMat("Mat_NinjaBlack", soft, new Color(0.16f, 0.16f, 0.22f), new Color(0.08f, 0.08f, 0.14f), new Color(0.75f, 0.78f, 0.95f), 0.62f, 0.25f);
            d["BossArmor"] = MakeSoftMat("Mat_BossArmor", soft, new Color(0.16f, 0.14f, 0.22f), new Color(0.08f, 0.06f, 0.14f), new Color(0.78f, 0.42f, 1.0f), 0.95f, 0.25f);
            return d;
        }

        private static Material MakeParallaxMat(string name, Shader shader, Texture2D mainTex, Texture2D secondTex, Color mistCol)
        {
            var mat = MakeMat(name, shader, Color.white);
            if (mat.HasProperty("_MainTex") && mainTex != null) mat.SetTexture("_MainTex", mainTex);
            if (mat.HasProperty("_SecondTex") && secondTex != null) mat.SetTexture("_SecondTex", secondTex);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_Tint")) mat.SetColor("_Tint", new Color(1f, 0.99f, 0.98f, 1f));
            if (mat.HasProperty("_Brightness")) mat.SetFloat("_Brightness", 1.18f);
            if (mat.HasProperty("_MistColor")) mat.SetColor("_MistColor", mistCol);
            if (mat.HasProperty("_MistHeight")) mat.SetFloat("_MistHeight", 0.20f);
            if (mat.HasProperty("_MistSpeed")) mat.SetFloat("_MistSpeed", 0.06f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeWaterfallMat(string name, Shader shader)
        {
            var mat = MakeMat(name, shader, new Color(0.24f, 0.78f, 0.94f, 0.68f));
            if (mat.HasProperty("_WaterColor")) mat.SetColor("_WaterColor", new Color(0.24f, 0.78f, 0.94f, 0.68f));
            if (mat.HasProperty("_FoamColor")) mat.SetColor("_FoamColor", new Color(0.86f, 0.99f, 1.0f, 1.0f));
            if (mat.HasProperty("_ScrollSpeed")) mat.SetFloat("_ScrollSpeed", 2.2f);
            if (mat.HasProperty("_StreakDensity")) mat.SetFloat("_StreakDensity", 18.0f);
            if (mat.HasProperty("_FoamPulse")) mat.SetFloat("_FoamPulse", 1.45f);
            if (mat.HasProperty("_EdgeSoftness")) mat.SetFloat("_EdgeSoftness", 0.24f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeMat(string name, Shader shader, Color baseCol)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            else if (mat.HasProperty("_Color")) mat.color = baseCol;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeSoftMat(string name, Shader shader, Color baseCol, Color shadowTint, Color rimCol, float rimStr, float bottomDarken, Color? emission = null)
        {
            var mat = MakeMat(name, shader, baseCol);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", shadowTint);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", rimCol);
            if (mat.HasProperty("_RimPower")) mat.SetFloat("_RimPower", 3.2f);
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

        // ==================== LIGHTING, CAMERA, BACKDROP & PETALS ====================
        private static Light BuildLightingAndPostProcess(Color sunCol, float sunIntensity, Color ambientCol, Color fogCol)
        {
            var lightObj = new GameObject("Directional Light");
            var sun = lightObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = sunCol;
            sun.intensity = sunIntensity;
            sun.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(32f, -28f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientCol;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 85f;

            var volObj = new GameObject("Global Volume");
            var vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            string profilePath = $"{SettingsDir}/ArpeggioVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, profilePath); }
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(profilePath)) if (old is VolumeComponent) AssetDatabase.RemoveObjectFromAsset(old);
            profile.components.Clear();
            // Every effect must be stored inside the profile file. Without this the game runs with no grading at all.
            T Effect<T>() where T : VolumeComponent { var e = profile.Add<T>(false); e.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(e, profile); return e; }

            var bloom = Effect<Bloom>();
            bloom.threshold.Override(0.92f); bloom.intensity.Override(0.40f); bloom.scatter.Override(0.66f); bloom.tint.Override(Color.white);

            var vig = Effect<Vignette>();
            vig.intensity.Override(0.24f); vig.smoothness.Override(0.48f); vig.color.Override(new Color(0.05f, 0.04f, 0.11f));

            var colorAdj = Effect<ColorAdjustments>();
            colorAdj.contrast.Override(13f); colorAdj.saturation.Override(12f); colorAdj.postExposure.Override(0.06f);

            Effect<Tonemapping>().mode.Override(TonemappingMode.None); // the paintings already hold their final colors

            vol.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
            return sun;
        }

        private static Camera BuildMainCamera(Vector3 pos, float pitchDegrees, bool addFollowCamera)
        {
            var camObj = new GameObject("Main Camera") { tag = "MainCamera" };
            camObj.transform.position = pos;
            camObj.transform.rotation = Quaternion.Euler(pitchDegrees, 0f, 0f);

            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.18f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 180f;

            var camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camObj.AddComponent<AudioListener>();

            if (addFollowCamera)
                camObj.AddComponent<OriFollowCamera>();

            return cam;
        }

        private static GameObject BuildParallaxBackdrop(
            Camera cam, Material backdropMat, float zDepth, float parallax,
            float refX, float refY, float vertOffset,
            bool enableCrossfade, float startX = 42f, float endX = 74f, bool breathingDrift = false)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ParallaxBackdropQuad";
            Object.DestroyImmediate(quad.GetComponent<Collider>());

            // True 16:9 aspect scale large enough to absorb 0.12x parallax offsets & camera zoom with zero edge clipping
            quad.transform.localScale = new Vector3(128f, 72f, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = backdropMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var rig = quad.AddComponent<ParallaxBackdropRig>();
            rig.Configure(cam, mr, zDepth, parallax, refX, refY, vertOffset, enableCrossfade, startX, endX, breathingDrift);
            rig.SyncImmediate(cam);
            return quad;
        }

        private static void BuildStandaloneMusicManager()
        {
            var musicRoot = new GameObject("_MusicManager");
            musicRoot.AddComponent<ArpeggioMusicManager>();
        }

        private static ParticleSystem BuildSakuraPetalSystem(Transform parent, Material petalMat, float rate)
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
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34f, 2f, 14f);
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-2.4f, -1.0f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.4f, -0.7f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            var rot = ps.main; rot.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var spin = ps.rotationOverLifetime; spin.enabled = true; spin.z = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
            var petal = MakeTransparentMat("Mat_Petal", new Color(1f, 0.92f, 0.95f, 1f));
            petal.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Foliage/Petal.png"));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = petal;
            return ps;
        }

        // ==================== SCENE 2 BOSS SUMMIT PROPS ====================
        private static void DecorateBossSummitWithQuaternius(Transform root, Dictionary<string, Material> mats)
        {
            var deco = new GameObject("QuaterniusCC0_BossArena");
            deco.transform.SetParent(root);

            // Ancient Summit Entrance Arch behind Kuro-Neko (6.6m tall)
            var entrance = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/Dungeon/Arch_Door.fbx", deco.transform, new Vector3(-2.0f, SampleBossY(-2.0f) - 0.12f, 0f), Quaternion.Euler(0f, 90f, 0f), 6.6f);
            if (entrance != null) ApplyMaterialAll(entrance, mats["TempleStone"]);

            // Ancient Stone Columns framing the duel (6.5m tall) while keeping the central Full Moon vista clear
            float[] colXs = { 1.0f, 6.2f, 24.5f, 30.8f };
            string[] colPaths = { "Assets/ThirdParty/Quaternius/Dungeon/Column.fbx", "Assets/ThirdParty/Quaternius/Dungeon/Column2.fbx" };
            for (int i = 0; i < colXs.Length; i++)
            {
                float cx = colXs[i];
                var col = SpawnQuaterniusAtHeight(colPaths[i % colPaths.Length], deco.transform, new Vector3(cx, SampleBossY(cx) - 0.10f, 3.2f + (i % 2) * 0.8f), Quaternion.Euler(0f, i * 18f, 0f), 6.5f);
                if (col != null) ApplyMaterialAll(col, mats["TempleStone"]);
            }

            // Great Sakura Music Tree behind the Resonance Altar
            var summit = _looks[SanctuaryZone.SummitPath];
            Tree(summit, 27.2f, SampleBossY(27.2f) - 0.2f, 6.0f, 5, 1.45f, -18f);
            Lamp(new Vector3(27.2f, SampleBossY(27.2f) + 8f, 2.5f), new Color(1f, 0.72f, 0.86f), 20f, 5f);

            foreach (float x in new[] { 7.8f, 15.5f, 23.2f, 31f }) StoneLamp(SanctuaryZone.SummitPath, x, SampleBossY(x), 2.3f);
        }

        private static GameObject SpawnQuaterniusAtHeight(string assetPath, Transform parent, Vector3 groundPos, Quaternion rot, float desiredHeightMeters)
        {
            return SpawnQuaterniusAtHeight(assetPath, parent, groundPos, rot, desiredHeightMeters, out _);
        }

        private static GameObject SpawnQuaterniusAtHeight(string assetPath, Transform parent, Vector3 groundPos, Quaternion rot, float desiredHeightMeters, out Bounds finalBounds)
        {
            finalBounds = new Bounds(groundPos, Vector3.zero);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[ArpeggioSceneBuilder] Missing Quaternius FBX at {assetPath}");
                return null;
            }

            // Pivot wrapper keeps each FBX's native axis conversion (-90 X / -180 X) intact while normalizing world meters
            var root = new GameObject(prefab.name);
            root.transform.SetParent(parent, false);
            root.transform.position = groundPos;
            root.transform.rotation = rot;
            root.transform.localScale = Vector3.one;
            if (parent != null)
            {
                Vector3 pl = parent.lossyScale;
                if (Mathf.Abs(pl.x) > 0.0001f && Mathf.Abs(pl.y) > 0.0001f && Mathf.Abs(pl.z) > 0.0001f)
                    root.transform.localScale = new Vector3(1f / pl.x, 1f / pl.y, 1f / pl.z);
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            Bounds b = ComputeWorldBounds(root);
            float factor = desiredHeightMeters / Mathf.Max(0.0001f, b.size.y);
            root.transform.localScale *= factor;

            b = ComputeWorldBounds(root);
            root.transform.position += new Vector3(0f, groundPos.y - b.min.y, 0f);
            finalBounds = ComputeWorldBounds(root);
            return root;
        }

        private static Bounds ComputeWorldBounds(GameObject go)
        {
            Bounds bounds = default;
            bool hasBounds = false;

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                    smr.updateWhenOffscreen = true;

                Bounds rb = r.bounds;
                if (rb.size.sqrMagnitude < 1e-10f && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                    rb = TransformBounds(mf.transform.localToWorldMatrix, mf.sharedMesh.bounds);
                if (rb.size.sqrMagnitude < 1e-10f) continue;

                if (!hasBounds) { bounds = rb; hasBounds = true; }
                else bounds.Encapsulate(rb);
            }

            if (!hasBounds)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    Bounds mb = TransformBounds(mf.transform.localToWorldMatrix, mf.sharedMesh.bounds);
                    if (!hasBounds) { bounds = mb; hasBounds = true; }
                    else bounds.Encapsulate(mb);
                }
            }

            return hasBounds ? bounds : new Bounds(go.transform.position, Vector3.one);
        }

        private static Bounds TransformBounds(Matrix4x4 mat, Bounds local)
        {
            Vector3 c = local.center;
            Vector3 e = local.extents;
            Bounds res = new Bounds(mat.MultiplyPoint3x4(c), Vector3.zero);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                res.Encapsulate(mat.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz)));
            return res;
        }

        private static void ApplyMaterialAll(GameObject go, Material mat)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                r.sharedMaterials = arr;
            }
        }

        // ==================== CHIME BELLS, SHRINES, NOTES, GATE, PORTAL, ALTAR ====================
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

        private static SanctumGate BuildSanctumGate(Transform parent, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = new GameObject("SanctumGate");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var barrier = Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 3.0f, 0f), new Vector3(0.45f, 6.2f, 4.4f), mats["VioletBarrier"], true);
            var gems = new Renderer[4];
            for (int i = 0; i < 4; i++)
                gems[i] = Prim(PrimitiveType.Sphere, go.transform, new Vector3(-0.7f, 2.0f + i * 0.9f, -1.6f), Vector3.one * 0.34f, mats["GoldNote"], false).GetComponent<Renderer>();

            var comp = go.AddComponent<SanctumGate>();
            comp.Configure(barrier, gems);
            return comp;
        }

        private static SanctumPortal BuildSanctumPortal(Transform parent, Vector3 pos, Mesh crystalMesh, Dictionary<string, Material> mats)
        {
            var go = new GameObject("SanctumPortal");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(2.2f, 4.2f, 3.2f);

            var core = Prim(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(2.1f, 0.05f, 3.1f), mats["PortalCore"], false);
            core.transform.localRotation = Quaternion.Euler(90f, 90f, 0f);
            var coreRend = core.GetComponent<Renderer>();
            coreRend.shadowCastingMode = ShadowCastingMode.Off;

            var ring = new GameObject("PortalRing").transform;
            ring.SetParent(go.transform, false);
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f;
                var node = new GameObject($"OrbNode_{i}");
                node.transform.SetParent(ring, false);
                node.transform.localPosition = new Vector3(0f, Mathf.Sin(a) * 1.6f, Mathf.Cos(a) * 1.15f);
                node.transform.localScale = Vector3.one * 0.36f;
                node.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
                node.AddComponent<MeshRenderer>().sharedMaterial = mats["ShrineCyan"];
            }

            var l = new GameObject("PortalLight").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.type = LightType.Point;
            l.color = new Color(0.45f, 0.94f, 1.0f);
            l.range = 10f;
            l.intensity = 1.4f;

            var comp = go.AddComponent<SanctumPortal>();
            comp.Configure(GameManager.SceneBossSanctum, ring, coreRend, l);
            return comp;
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

        // ==================== TRUE 3D CHARACTERS (SAMURAI CAT, BANDITS, SHOGUN KUROKIBA) ====================
        private static SamuraiCatController BuildSamuraiCat(Vector3 spawnPos, Dictionary<string, Material> mats)
        {
            var go = new GameObject("PlayerSamuraiCat") { tag = "Player" };
            go.transform.position = spawnPos;
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.radius = 0.45f;
            cc.height = 1.85f;
            cc.slopeLimit = 54f;
            cc.stepOffset = 0.65f;

            var anim = CharacterFactory.Build(CharacterFactory.Cast.KuroNeko, go.transform, out var sackPivot, out var sackRenderer);

            var shadow = Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.2f, 0.02f, 0.8f), mats["ContactShadow"], false);
            shadow.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var heroLight = new GameObject("HeroAuraLight").AddComponent<Light>();
            heroLight.transform.SetParent(go.transform, false);
            heroLight.transform.localPosition = new Vector3(0.4f, 1.65f, 0.95f);
            heroLight.type = LightType.Point; heroLight.color = new Color(1f, 0.93f, 0.82f); heroLight.range = 8.5f; heroLight.intensity = 2.2f;

            var trailObj = new GameObject("FlowTrail");
            trailObj.transform.SetParent(go.transform, false);
            trailObj.transform.localPosition = new Vector3(0f, 1.1f, 0.08f);
            var tr = trailObj.AddComponent<TrailRenderer>();
            tr.time = 0.24f; tr.startWidth = 0.22f; tr.endWidth = 0.01f;
            tr.sharedMaterial = mats["GlowCyan"]; tr.shadowCastingMode = ShadowCastingMode.Off;

            var ctrl = go.AddComponent<SamuraiCatController>();
            ctrl.ConfigureLinks(sackPivot, sackRenderer, anim);
            return ctrl;
        }

        private static void BuildBeastEnemy(Transform parent, Vector3 pos, EnemyArchetype type, Dictionary<string, Material> mats)
        {
            var go = new GameObject($"Enemy_{type}");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            float targetH = type == EnemyArchetype.BoarBrute ? 2.55f
                          : type == EnemyArchetype.FerretNinja ? 1.75f
                          : 2.05f;

            var cc = go.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, targetH * 0.52f, 0f);
            cc.radius = type == EnemyArchetype.BoarBrute ? 0.78f : (type == EnemyArchetype.FerretNinja ? 0.48f : 0.55f);
            cc.height = targetH + 0.10f;

            var cast = type == EnemyArchetype.LynxRonin ? CharacterFactory.Cast.Lynx : type == EnemyArchetype.WolfArcher ? CharacterFactory.Cast.Wolf : type == EnemyArchetype.BoarBrute ? CharacterFactory.Cast.Boar : CharacterFactory.Cast.Ferret;
            CharacterFactory.Build(cast, go.transform, out _, out _);
            var rends = go.GetComponentsInChildren<Renderer>(true);

            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.3f, 0.02f, 0.8f), mats["ContactShadow"], false);

            go.AddComponent<BeastEnemyController>().Configure(type, rends, targetH);
        }

        private static WarlordBossController BuildWarlordBoss(Transform parent, Vector3 pos, float minX, float maxX, Dictionary<string, Material> mats, Mesh wave)
        {
            var go = new GameObject("Boss_ShogunKurokiba");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, -90f, 0f);

            const float bossHeight = 3.45f;
            var cc = go.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, bossHeight * 0.5f, 0f);
            cc.radius = 1.05f;
            cc.height = bossHeight;

            CharacterFactory.Build(CharacterFactory.Cast.Guardian, go.transform, out _, out _);
            var rends = go.GetComponentsInChildren<Renderer>(true);

            var shadow = Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.02f, 1.2f), mats["ContactShadow"], false);
            shadow.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var shield = Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.85f, 0f), Vector3.one * 4.4f, mats["VioletBarrier"], false);
            shield.SetActive(false);

            var bossLight = new GameObject("BossAuraLight").AddComponent<Light>();
            bossLight.transform.SetParent(go.transform, false);
            bossLight.transform.localPosition = new Vector3(0.6f, 2.4f, 1.5f);
            bossLight.type = LightType.Point; bossLight.color = new Color(0.76f, 0.42f, 1.0f); bossLight.range = 12f; bossLight.intensity = 2.6f;

            var comp = go.AddComponent<WarlordBossController>();
            comp.Configure(rends, shield, minX, maxX, bossLight, NoteMesh(), wave);
            return comp;
        }

        // ==================== UI BUILDERS ====================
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

        private static GameObject CreateCanvasRoot()
        {
            var canvasObj = new GameObject("MainCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();
            return canvasObj;
        }

        private static OriHudUI BuildOriHud(Transform canvasT, Font font)
        {
            RectTransform Layer(string n) { var r = MakeRect(n, canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); return r; }
            Layer("RaiderBars").gameObject.AddComponent<EnemyBars>();
            var hud = Layer("OriHudRoot").gameObject.AddComponent<OriHudUI>();
            Layer("DialogueRoot").gameObject.AddComponent<DialogueUI>();
            Layer("MenuRoot").gameObject.AddComponent<MenuUI>();
            return hud;
        }

        private static void BuildTitleOverlay(Transform canvasT) =>
            MakeRect("TitleRoot", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<TitleScreenUI>();

        private static BambooFluteRhythmUI BuildBambooFluteRhythmUI(Transform canvasT, Font font)
        {
            // Soft moonlit translucent vignette so the painterly sakura world softly glows behind (ZERO ugly solid boxes!)
            var rootImg = MakeImage("BambooFluteRhythmRoot", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.04f, 0.10f, 0.72f));
            var ui = rootImg.gameObject.AddComponent<BambooFluteRhythmUI>();

            var branchSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/UI/Rhythm_SakuraBranch.png");
            var fluteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/UI/Rhythm_KuroNekoFlute.png");

            // 1. Hand-Painted Sakura Tree Branch overhanging across the upper frame (petals drift down from its blossoms!)
            if (branchSprite != null)
            {
                var branchImg = MakeImage("SakuraBranchArt", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40f, 255f), new Vector2(1280f, 485f), Color.white);
                branchImg.sprite = branchSprite;
                branchImg.preserveAspect = true;
                branchImg.raycastTarget = false;
            }

            // 2. Hand-Painted Kuro-Neko Playing Realistic Segmented Bamboo Flute (aligned to its finger holes!)
            if (fluteSprite != null)
            {
                var fluteImg = MakeImage("KuroNekoBambooFluteArt", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40f, -210f), new Vector2(1960f, 1102f), Color.white);
                fluteImg.sprite = fluteSprite;
                fluteImg.preserveAspect = true;
                fluteImg.raycastTarget = false;
            }

            // 3. Delicate silvery-pink vertical wind threads + glowing hole target rings + crisp bottom labels
            float[] holeXs = BambooFluteRhythmUI.FluteHoleXs;
            // The painting has four holes in this stretch, so the fifth (Do) is drawn on top of it.
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var holeRim = MakeImage("DoHoleRim", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(holeXs[0], BambooFluteRhythmUI.FluteHitY), new Vector2(31f, 27f), new Color(0.55f, 0.36f, 0.14f));
            holeRim.sprite = knob; holeRim.raycastTarget = false;
            var holeDark = MakeImage("DoHole", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(holeXs[0], BambooFluteRhythmUI.FluteHitY + 1f), new Vector2(26f, 23f), new Color(0.16f, 0.10f, 0.06f));
            holeDark.sprite = knob; holeDark.raycastTarget = false;
            string[] noteNames = { "Do", "Re", "Mi", "Sol", "La" };
            var holeRings = new Image[5];

            for (int i = 0; i < 5; i++)
            {
                // Subtle translucent vertical drop line from Sakura Branch (Y=+225) down to Bamboo Flute hole (Y=-190)
                var thread = MakeImage($"WindThread_{i}", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(holeXs[i], 18f), new Vector2(2.5f, 415f), new Color(1f, 0.88f, 0.94f, 0.28f));
                thread.raycastTarget = false;

                // Glowing circular halo centered directly over each dark circular bamboo finger hole
                holeRings[i] = MakeImage($"FluteHoleRing_{i}", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(holeXs[i], BambooFluteRhythmUI.FluteHitY), new Vector2(46f, 46f), new Color(1f, 0.92f, 0.72f, 0.52f));
                holeRings[i].raycastTarget = false;

                // Small pointer tick below the bamboo shaft
                var tick = MakeImage($"HoleTick_{i}", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(holeXs[i], -238f), new Vector2(2f, 26f), new Color(1f, 0.92f, 0.78f, 0.72f));
                tick.raycastTarget = false;

                // Crisp note + key label directly underneath each flute hole (just like Group 6's sketch!)
                var lbl = MakeText($"HoleLabel_{i}", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(holeXs[i], -270f), new Vector2(96f, 32f),
                    noteNames[i], font, 23, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.88f));
                lbl.fontStyle = FontStyle.Bold;
                AddSoftShadow(lbl.gameObject);
            }

            // 4. Falling Sakura Petals container (sits cleanly over the wind threads & flute holes!)
            var noteContainer = MakeRect("FallingSakuraPetals", rootImg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 5. Sleek Top Harmony Bar (with Sprite assigned at runtime so fillAmount works 0% -> 100%!)
            var titleTxt = MakeText("RhythmTitle", rootImg.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(980f, 40f),
                "PLAY THE BAMBOO FLUTE — SHATTER THE SILENCE ARMOR", font, 26, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.68f));
            titleTxt.fontStyle = FontStyle.Bold;
            AddSoftShadow(titleTxt.gameObject);

            var barBg = MakeImage("HarmonyBarBg", rootImg.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(680f, 22f), new Color(0.10f, 0.08f, 0.16f, 0.85f));
            var barFill = MakeImage("HarmonyBarFill", barBg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.96f, 0.56f, 0.76f, 1f));
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillOrigin = 0;
            barFill.fillAmount = 0f;

            // 75% Golden Threshold vertical tick on the Harmony Bar
            MakeImage("Threshold75Line", barBg.transform, new Vector2(0.75f, 0.5f), new Vector2(0.75f, 0.5f), Vector2.zero, new Vector2(4f, 32f), new Color(1f, 0.86f, 0.24f, 1f));
            var headerTxt = MakeText("HarmonyHeader", rootImg.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(920f, 28f),
                "HARMONY BAR: 0/16 (0%)  •  Reach 75% (12/16) to Shatter Silence Armor", font, 18, TextAnchor.MiddleCenter, Color.white);
            AddSoftShadow(headerTxt.gameObject);

            var fbTxt = MakeText("FeedbackText", rootImg.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(1020f, 36f),
                "Play each petal when it touches its hole", font, 21, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.84f));
            AddSoftShadow(fbTxt.gameObject);

            // 6. Clean End-of-Song Result Overlay
            var resPanel = MakeImage("RhythmResultPanel", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 370f), new Color(0.06f, 0.05f, 0.12f, 0.95f)).gameObject;
            var resTitle = MakeText("ResTitle", resPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(780f, 44f), "FULL GOLDEN HARMONY!", font, 30, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.32f));
            var resDetail = MakeText("ResDetail", resPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(760f, 175f), "", font, 19, TextAnchor.MiddleCenter, new Color(0.95f, 0.96f, 0.98f));
            var enterBtn = MakeButton("BtnEnterBoss", resPanel.transform, new Vector2(0.34f, 0.16f), new Vector2(240f, 50f), "Enter Boss Duel", font, new Color(0.76f, 0.30f, 0.42f, 0.95f));
            var replayBtn = MakeButton("BtnReplaySong", resPanel.transform, new Vector2(0.66f, 0.16f), new Vector2(240f, 50f), "Replay Song [R]", font, new Color(0.22f, 0.48f, 0.62f, 0.95f));

            ui.BindUI(rootImg.gameObject, noteContainer, barFill, headerTxt, fbTxt, holeRings, resPanel, resTitle, resDetail, enterBtn, replayBtn);
            return ui;
        }

        private static SpiritSaveWell BuildSpiritSaveWell(Transform parent, Vector3 groundPos, string id, string displayName, bool defaultStart, Mesh crystalMesh, Dictionary<string, Material> mats)
        {
            var go = new GameObject("SpiritSaveWell_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = groundPos;

            // Stone lantern pedestal + subtle golden halo ring (Ori Spirit Well silhouette)
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.24f, 0.65f), new Vector3(1.55f, 0.24f, 1.55f), mats["TempleStone"], false);
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.56f, 0.65f), new Vector3(0.72f, 0.32f, 0.72f), mats["TempleStone"], false);
            var basin = Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.92f, 0.65f), new Vector3(1.05f, 0.08f, 1.05f), mats["GoldNote"], false);
            basin.name = "SpiritBasinRing";

            var crystalObj = new GameObject("SpiritWellCrystal");
            crystalObj.transform.SetParent(go.transform, false);
            crystalObj.transform.localPosition = new Vector3(0f, 1.95f, 0.65f);
            crystalObj.transform.localScale = new Vector3(0.68f, 1.05f, 0.68f);
            crystalObj.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            var crystalRend = crystalObj.AddComponent<MeshRenderer>();
            crystalRend.sharedMaterial = mats["ShrineCyan"];

            var lightObj = new GameObject("SpiritWellLight");
            lightObj.transform.SetParent(go.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 2.2f, 0.1f);
            var pl = lightObj.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(1f, 0.88f, 0.48f);
            pl.intensity = 2.4f;
            pl.range = 9.5f;

            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.3f, 0f);
            col.size = new Vector3(3.0f, 3.0f, 3.2f);

            var well = go.AddComponent<SpiritSaveWell>();
            well.Configure(id, displayName, defaultStart, crystalObj.transform, crystalRend, pl);
            return well;
        }

        private static void BuildVictoryOverlay(Transform canvasT) =>
            MakeRect("VictoryRoot", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<VictoryUI>();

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
