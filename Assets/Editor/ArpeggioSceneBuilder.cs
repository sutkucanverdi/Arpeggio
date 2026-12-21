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
    public static class ArpeggioSceneBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/00_MainMenu.unity";
        private const string MountainScenePath = "Assets/Scenes/01_MountainSanctuary.unity";
        private const string BossScenePath = "Assets/Scenes/02_BossSanctum.unity";
        private const string MatDir = "Assets/Materials";
        private const string SettingsDir = "Assets/Settings";

        // 01_MountainSanctuary sculpted mountainous terrain ribbons (climbing cleanly up to X = 134)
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

        private static readonly Vector2[] EastMountainProfile =
        {
            new Vector2(73f, 8.2f),  new Vector2(79f, 7.6f), new Vector2(85f, 5.6f), new Vector2(91f, 4.0f),
            new Vector2(97f, 3.0f),  new Vector2(104f, 3.2f), new Vector2(110f, 4.8f), new Vector2(116f, 7.2f),
            new Vector2(122f, 9.4f), new Vector2(127f, 10.2f), new Vector2(130f, 10.3f), new Vector2(134f, 10.6f)
        };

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

            BuildMainMenuScene(mats);
            BuildMountainSanctuaryScene(slashMesh, bellMesh, crystalMesh, mats);
            BuildBossSanctumScene(slashMesh, crystalMesh, mats);

            // Register all 3 scenes in exact order, removing obsolete MainGame.unity / SampleScene.unity
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(MountainScenePath, true),
                new EditorBuildSettingsScene(BossScenePath, true)
            };

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Debug.Log("[ArpeggioSceneBuilder] Successfully built all 3 scenes (00_MainMenu, 01_MountainSanctuary, 02_BossSanctum)!");
        }

        // ==================== SCENE 0: 00_MainMenu ====================
        private static void BuildMainMenuScene(Dictionary<string, Material> mats)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = BuildLightingAndPostProcess(
                new Color(1.0f, 0.88f, 0.78f), 1.40f,
                new Color(0.24f, 0.19f, 0.28f),
                new Color(0.32f, 0.23f, 0.33f));

            var cam = BuildMainCamera(new Vector3(0f, 3.6f, -15.0f), 2.5f, false);
            var backdrop = BuildParallaxBackdrop(
                cam, mats["ParallaxMenu"], zDepth: 52f, parallax: 0.08f,
                refX: 0f, refY: 3.6f, vertOffset: 1.0f,
                enableCrossfade: false, breathingDrift: true);

            var petalPs = BuildSakuraPetalSystem(cam.transform, mats["GlowPink"], 24f);

            var mgrRoot = new GameObject("_Managers");
            var gm = mgrRoot.AddComponent<GameManager>();
            gm.ConfigureSceneRole(ArpeggioSceneRole.MainMenu);
            mgrRoot.AddComponent<GameFeelManager>();
            var atmo = mgrRoot.AddComponent<AtmosphereManager>();
            atmo.Configure(sun, mats["ParallaxMenu"], petalPs);

            BuildStandaloneMusicManager();

            // Scenic foreground mountain overlook framing the live painted valley
            var scenicRoot = new GameObject("MainMenuScenicOverlook");
            SpawnRibbon(scenicRoot.transform, "Menu_OverlookTerrace", MainMenuOverlookProfile, mats, depthZ: 4.8f, bottomY: -10f);

            var treeLeft = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/FantasyNature/BigTree2.fbx", scenicRoot.transform, new Vector3(-7.4f, SampleProfile(MainMenuOverlookProfile, -7.4f) - 0.15f, 2.4f), Quaternion.Euler(0f, 28f, 0f), 7.6f);
            if (treeLeft != null) RetintTreeToSakura(treeLeft, mats["Bark"], mats["SakuraPink"]);

            var treeRight = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/FantasyNature/SmallTree.fbx", scenicRoot.transform, new Vector3(8.5f, SampleProfile(MainMenuOverlookProfile, 8.5f) - 0.15f, 3.4f), Quaternion.Euler(0f, -35f, 0f), 6.2f);
            if (treeRight != null) RetintTreeToSakura(treeRight, mats["Bark"], mats["SakuraDeep"]);

            float[] rockXs = { -9.2f, -6.0f, -2.2f, 4.5f, 8.2f };
            for (int i = 0; i < rockXs.Length; i++)
            {
                float rx = rockXs[i];
                float ry = SampleProfile(MainMenuOverlookProfile, rx) - 0.18f;
                float rockH = 1.9f + (i % 3) * 0.65f;
                var rock = SpawnQuaterniusAtHeight($"Assets/ThirdParty/Quaternius/Platformer/Rock{(i % 4) + 1}.fbx", scenicRoot.transform, new Vector3(rx, ry, 2.1f), Quaternion.Euler(0f, i * 42f, 0f), rockH);
                if (rock != null) ApplyMaterialAll(rock, mats["RockMossy"]);
            }

            float torchGroundY = SampleProfile(MainMenuOverlookProfile, -3.8f) - 0.05f;
            var torch = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/Dungeon/Torch.fbx", scenicRoot.transform, new Vector3(-3.8f, torchGroundY, 1.5f), Quaternion.identity, 1.8f, out var menuTorchBounds);
            if (torch != null) ApplyMaterialAll(torch, mats["TempleStone"]);
            Vector3 menuFlamePos = new Vector3(menuTorchBounds.center.x, menuTorchBounds.max.y + 0.05f, menuTorchBounds.center.z);
            Prim(PrimitiveType.Sphere, scenicRoot.transform, menuFlamePos, Vector3.one * 0.28f, mats["LanternGlow"], false);
            var tl = new GameObject("MenuTorchLight").AddComponent<Light>();
            tl.transform.SetParent(scenicRoot.transform);
            tl.transform.position = menuFlamePos + new Vector3(0f, 0.22f, -0.7f);
            tl.type = LightType.Point; tl.color = new Color(1f, 0.78f, 0.42f); tl.range = 10f; tl.intensity = 2.8f;

            // True 3D Samurai Cat standing peacefully on the overlook gazing east
            var heroGo = new GameObject("MenuSamuraiCat");
            heroGo.transform.SetParent(scenicRoot.transform);
            heroGo.transform.position = new Vector3(-5.2f, SampleProfile(MainMenuOverlookProfile, -5.2f), 0f);
            heroGo.transform.rotation = Quaternion.Euler(0f, 118f, 0f);
            BuildSamuraiCatVisualRig(heroGo.transform, mats, out _, out _, out _, out _);
            var menuShadow = Prim(PrimitiveType.Cylinder, heroGo.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.2f, 0.02f, 0.8f), mats["ContactShadow"], false);
            menuShadow.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            BuildEventSystem();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObj = CreateCanvasRoot();

            var cutscene = BuildLayeredMangaCutscene(canvasObj.transform, font, includeIntro: true, includePreBoss: false, includeVictory: false);
            var title = BuildTitleOverlay(canvasObj.transform, font);

            gm.ConfigureSceneRefs(null, null, null, null, cutscene, null);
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
            mgrRoot.AddComponent<GameFeelManager>();
            var atmo = mgrRoot.AddComponent<AtmosphereManager>();
            atmo.Configure(sun, mats["ParallaxSanctuary"], petalPs);

            BuildStandaloneMusicManager();

            var worldRoot = new GameObject("SanctuaryWorld_Mountain25D");
            BuildChimeGorgeWaterfalls(worldRoot.transform, mats);
            BuildMountainSanctuaryTerrain(worldRoot.transform, mats);
            DecorateSanctuaryWithQuaternius(worldRoot.transform, mats);
            BuildForegroundSilhouettes(worldRoot.transform, new[] { -4f, 16f, 42f, 74f, 102f, 125f }, SampleSanctuaryY, mats);

            BuildChimeBounceChain(worldRoot.transform, bellMesh, mats);

            BuildAbilityShrine(worldRoot.transform, new Vector3(29f, SampleSanctuaryY(29f), 0f), AbilityType.WindDash, "[E] Attune Wind Dash Shrine", crystalMesh, mats);
            BuildAbilityShrine(worldRoot.transform, new Vector3(60.5f, SampleSanctuaryY(60.5f), 0f), AbilityType.SpiritArc, "[E] Attune Spirit Arc Shrine", crystalMesh, mats);
            BuildAbilityShrine(worldRoot.transform, new Vector3(88f, SampleSanctuaryY(88f), 0f), AbilityType.ChordSmash, "[E] Attune Chord Smash Shrine", crystalMesh, mats);

            // Ori-style Spirit Save Wells (Press [E] to Kindle, Restore Life/Energy & Save Respawn Point)
            BuildSpiritSaveWell(worldRoot.transform, new Vector3(-1.2f, SampleSanctuaryY(-1.2f), 0f), "CourtyardWell", "Courtyard Spirit Well", true, crystalMesh, mats);
            BuildSpiritSaveWell(worldRoot.transform, new Vector3(63.2f, SampleSanctuaryY(63.2f), 0f), "ChimeGorgeWell", "Chime Gorge Spirit Well", false, crystalMesh, mats);
            BuildSpiritSaveWell(worldRoot.transform, new Vector3(124.2f, SampleSanctuaryY(124.2f), 0f), "SummitGateWell", "Summit Gate Spirit Well", false, crystalMesh, mats);

            var targetBell = BuildResonanceBellTarget(worldRoot.transform, new Vector3(71.5f, 11.4f, 0f), bellMesh, NoteId.Mi, mats);

            BuildSacredNote(worldRoot.transform, new Vector3(40f, SampleSanctuaryY(40f) + 1.6f, 0f), NoteId.Re, false, null, mats);
            BuildSacredNote(worldRoot.transform, new Vector3(76f, SampleSanctuaryY(76f) + 1.7f, 0f), NoteId.Mi, true, targetBell, mats);
            BuildSacredNote(worldRoot.transform, new Vector3(102f, SampleSanctuaryY(102f) + 1.8f, 0f), NoteId.Sol, false, null, mats);
            BuildSacredNote(worldRoot.transform, new Vector3(122f, SampleSanctuaryY(122f) + 2.0f, 0f), NoteId.La, false, null, mats);

            BuildBeastEnemy(worldRoot.transform, new Vector3(24.5f, SampleSanctuaryY(24.5f), 0f), EnemyArchetype.LynxRonin, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(34f, SampleSanctuaryY(34f), 0f), EnemyArchetype.FerretNinja, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(69f, 9.14f, 0f), EnemyArchetype.WolfArcher, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(96f, SampleSanctuaryY(96f), 0f), EnemyArchetype.BoarBrute, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(111f, SampleSanctuaryY(111f), 0f), EnemyArchetype.LynxRonin, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(118f, SampleSanctuaryY(118f), 0f), EnemyArchetype.WolfArcher, mats);

            // Towering Sanctum Gate & glowing Summit Portal right behind it at X ~ 128.5
            var gate = BuildSanctumGate(worldRoot.transform, new Vector3(127f, SampleSanctuaryY(127f), 0f), mats);
            BuildSanctumPortal(worldRoot.transform, new Vector3(129.0f, SampleSanctuaryY(129.0f) + 1.85f, 0f), crystalMesh, mats);

            var cat = BuildSamuraiCat(new Vector3(2f, SampleSanctuaryY(2f) + 0.1f, 0f), slashMesh, mats);
            followCam.Configure(cat.transform, backdrop.transform);

            BuildEventSystem();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObj = CreateCanvasRoot();
            BuildOriHud(canvasObj.transform, font);
            var mapUi = BuildOriWorldMap(canvasObj.transform, font, isBossScene: false);

            gm.ConfigureSceneRefs(cat, gate, null, null, null, mapUi);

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
            SpawnRibbon(worldRoot.transform, "Mountain_BossSummitTerrace", BossSummitProfile, mats, depthZ: 6.0f, bottomY: -12f);

            BuildInvisibleWall(worldRoot.transform, "LeftBound", new Vector3(-4.2f, 10f, 0f));
            BuildInvisibleWall(worldRoot.transform, "RightBound", new Vector3(32.5f, 10f, 0f));
            BuildZoneTrigger(worldRoot.transform, "Zone_BossSanctum", new Vector3(14f, 8f, 0f), new Vector3(46f, 24f, 8f), SanctuaryZone.BossSanctum);

            DecorateBossSummitWithQuaternius(worldRoot.transform, mats);
            BuildForegroundSilhouettes(worldRoot.transform, new[] { -3.5f, 7.5f, 22.5f, 32.0f }, SampleBossY, mats);

            // Moonlit Summit Spirit Well (Checkpoint before Shogun Kurokiba)
            BuildSpiritSaveWell(worldRoot.transform, new Vector3(0.5f, SampleBossY(0.5f), 0f), "BossSummitWell", "Moonlit Summit Spirit Well", true, crystalMesh, mats);

            // Shogun Kurokiba + 4-Pedestal Resonance Altar beneath the moonlit Great Sakura Spirit Tree
            var boss = BuildWarlordBoss(worldRoot.transform, new Vector3(19.5f, SampleBossY(19.5f), 0f), 2.0f, 27.0f, mats);
            var altar = BuildResonanceAltar(worldRoot.transform, new Vector3(27.5f, SampleBossY(27.5f), 0f), mats);

            var cat = BuildSamuraiCat(new Vector3(3.5f, SampleBossY(3.5f) + 0.1f, 0f), slashMesh, mats);
            followCam.Configure(cat.transform, backdrop.transform);

            BuildEventSystem();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObj = CreateCanvasRoot();
            BuildOriHud(canvasObj.transform, font);
            var mapUi = BuildOriWorldMap(canvasObj.transform, font, isBossScene: true);
            var cutscene = BuildLayeredMangaCutscene(canvasObj.transform, font, includeIntro: false, includePreBoss: true, includeVictory: true);
            var rhythmUi = BuildBambooFluteRhythmUI(canvasObj.transform, font);
            BuildVictoryOverlay(canvasObj.transform, font);

            gm.ConfigureSceneRefs(cat, null, boss, altar, cutscene, mapUi, rhythmUi);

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

                // Shot 2: Mountain Climb & Courtyard (Valley Backdrop _Blend = 0)
                cam.transform.position = new Vector3(11.5f, 5.2f, -15.5f);
                cam.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);
                if (rig != null) rig.SyncImmediate(cam);
                RenderCameraToPng(cam, Path.Combine(outDir, "02_MountainClimb_Courtyard.png"), 1920, 1080);

                // Shot 3: Chime Gorge Waterfall (Crossfade into Bg_02_ChimeGorgeWaterfall + Animated Waterfalls)
                cam.transform.position = new Vector3(62.0f, 8.8f, -18.5f);
                cam.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);
                if (rig != null) rig.SyncImmediate(cam);
                RenderCameraToPng(cam, Path.Combine(outDir, "03_ChimeGorge_Waterfall.png"), 1920, 1080);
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
        private static float SampleSanctuaryY(float x)
        {
            if (x <= 43f) return SampleProfile(WestMountainProfile, x);
            if (x >= 56f && x <= 65f) return SampleProfile(GorgeIslandProfile, x);
            if (x >= 73f) return SampleProfile(EastMountainProfile, x);
            return 6.0f;
        }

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
            d["HpRed"] = MakeMat("Mat_HpRed", unlit, new Color(0.95f, 0.30f, 0.32f));
            d["HpBg"] = MakeMat("Mat_HpBg", unlit, new Color(0.10f, 0.10f, 0.14f));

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
            profile.components.Clear();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 0.86f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.68f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.72f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.24f;
            vig.smoothness.overrideState = true; vig.smoothness.value = 0.48f;
            vig.color.overrideState = true; vig.color.value = new Color(0.05f, 0.04f, 0.11f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.contrast.overrideState = true; colorAdj.contrast.value = 10f;
            colorAdj.saturation.overrideState = true; colorAdj.saturation.value = 14f;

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
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = petalMat;
            return ps;
        }

        // ==================== SCENE 1 TERRAIN, WATERFALLS & PROPS ====================
        private static void BuildMountainSanctuaryTerrain(Transform root, Dictionary<string, Material> mats)
        {
            var terrainRoot = new GameObject("SculptedMountainTerrain");
            terrainRoot.transform.SetParent(root);

            SpawnRibbon(terrainRoot.transform, "Mountain_WestSpring", WestMountainProfile, mats);
            SpawnRibbon(terrainRoot.transform, "Mountain_GorgeSpire", GorgeIslandProfile, mats);
            SpawnRibbon(terrainRoot.transform, "Mountain_EastMountain", EastMountainProfile, mats);

            Vector2[] archerCliff = { new Vector2(66.5f, 9.0f), new Vector2(70f, 9.2f), new Vector2(72.5f, 9.0f) };
            SpawnRibbon(terrainRoot.transform, "Ledge_ArcherCrag", archerCliff, mats, depthZ: 4.0f, bottomY: 6.2f);

            Vector2[] springCrag = { new Vector2(15f, 5.2f), new Vector2(18.5f, 5.4f), new Vector2(21.5f, 5.1f) };
            SpawnRibbon(terrainRoot.transform, "Ledge_SpringCrag", springCrag, mats, depthZ: 3.6f, bottomY: 3.9f);

            BuildInvisibleWall(terrainRoot.transform, "LeftBound", new Vector3(-11f, 8f, 0f));
            BuildInvisibleWall(terrainRoot.transform, "RightBound", new Vector3(132.5f, 14f, 0f));

            BuildZoneTrigger(root, "Zone_Courtyard", new Vector3(1f, 6f, 0f), new Vector3(24f, 16f, 8f), SanctuaryZone.Courtyard);
            BuildZoneTrigger(root, "Zone_SpringGarden", new Vector3(28f, 8f, 0f), new Vector3(30f, 18f, 8f), SanctuaryZone.SpringGarden);
            BuildZoneTrigger(root, "Zone_ChimeGorge", new Vector3(58f, 10f, 0f), new Vector3(30f, 22f, 8f), SanctuaryZone.ChimeGorge);
            BuildZoneTrigger(root, "Zone_LanternTerrace", new Vector3(90f, 8f, 0f), new Vector3(30f, 18f, 8f), SanctuaryZone.LanternTerrace);
            BuildZoneTrigger(root, "Zone_SilentBridge", new Vector3(118f, 10f, 0f), new Vector3(24f, 20f, 8f), SanctuaryZone.SilentBridge);
        }

        private static void BuildChimeGorgeWaterfalls(Transform root, Dictionary<string, Material> mats)
        {
            var wfRoot = new GameObject("ChimeGorge_AnimatedWaterfalls");
            wfRoot.transform.SetParent(root);

            (Vector3 pos, Vector3 scale)[] cascades =
            {
                (new Vector3(49.2f, 3.8f, 8.2f), new Vector3(6.2f, 22f, 1f)),
                (new Vector3(54.2f, 5.2f, 11.4f), new Vector3(7.6f, 26f, 1f)),
                (new Vector3(68.2f, 3.6f, 9.6f), new Vector3(5.4f, 22f, 1f))
            };

            for (int i = 0; i < cascades.Length; i++)
            {
                var wf = Prim(PrimitiveType.Quad, wfRoot.transform, cascades[i].pos, cascades[i].scale, mats["AnimatedWaterfall"], false);
                wf.name = $"AnimatedWaterfall_{i}";
                wf.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

                var glow = new GameObject($"WaterfallGlow_{i}").AddComponent<Light>();
                glow.transform.SetParent(wfRoot.transform);
                glow.transform.position = new Vector3(cascades[i].pos.x, cascades[i].pos.y + 3.5f, 3.8f);
                glow.type = LightType.Point;
                glow.color = new Color(0.45f, 0.92f, 1.0f);
                glow.range = 17f;
                glow.intensity = 3.0f;
            }
        }

        private static void DecorateSanctuaryWithQuaternius(Transform root, Dictionary<string, Material> mats)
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
            float[] foliageHeights = { 1.75f, 1.35f, 0.85f, 0.90f, 0.75f, 1.05f };

            // Lush Ori-scale Sakura Trees (5.8m to 8.8m tall)
            float[] treeXs = { -5f, 5f, 13f, 22f, 32f, 41f, 59f, 75f, 84f, 94f, 106f, 117f, 132.5f };
            for (int i = 0; i < treeXs.Length; i++)
            {
                float x = treeXs[i];
                float y = SampleSanctuaryY(x) - 0.18f;
                float z = (i % 2 == 0) ? 3.8f : 6.4f;
                float treeH = 5.8f + (i % 4) * 0.95f;
                var t = SpawnQuaterniusAtHeight(sakuraTreePaths[i % sakuraTreePaths.Length], deco.transform, new Vector3(x, y, z), Quaternion.Euler(0f, i * 47f, 0f), treeH);
                if (t != null) RetintTreeToSakura(t, mats["Bark"], i % 2 == 0 ? mats["SakuraPink"] : mats["SakuraDeep"]);
            }

            // Sculpted Cliff Boulders (1.8m to 3.6m tall) along slopes and cliff ledges
            for (float x = -8f; x <= 132f; x += 6.5f)
            {
                if (x > 43.5f && x < 55.5f) continue;
                if (x > 65.5f && x < 72.5f) continue;
                float y = SampleSanctuaryY(x);
                int idx = Mathf.Abs(Mathf.RoundToInt(x)) % rockPaths.Length;
                float backH = 2.1f + (idx % 3) * 0.65f;
                var rBack = SpawnQuaterniusAtHeight(rockPaths[idx], deco.transform, new Vector3(x, y - 0.22f, 3.1f + (idx % 2) * 1.4f), Quaternion.Euler(0f, x * 23f, 0f), backH);
                if (rBack != null) ApplyMaterialAll(rBack, mats["RockMossy"]);
                float edgeH = 1.85f + ((idx + 1) % 3) * 0.55f;
                var rEdge = SpawnQuaterniusAtHeight(rockPaths[(idx + 1) % rockPaths.Length], deco.transform, new Vector3(x + 1.5f, y - 0.95f, -2.5f), Quaternion.Euler(0f, x * 37f, 0f), edgeH);
                if (rEdge != null) ApplyMaterialAll(rEdge, mats["CliffRock"]);
            }

            // Extra boulder clusters anchoring Chime Gorge canyon ledges
            float[] ledgeRockXs = { 42.0f, 56.8f, 64.2f, 74.0f };
            for (int i = 0; i < ledgeRockXs.Length; i++)
            {
                float lx = ledgeRockXs[i];
                var lr = SpawnQuaterniusAtHeight(rockPaths[i % rockPaths.Length], deco.transform, new Vector3(lx, SampleSanctuaryY(lx) - 0.28f, 2.5f), Quaternion.Euler(0f, i * 65f, 0f), 2.8f + (i % 2) * 0.7f);
                if (lr != null) ApplyMaterialAll(lr, mats["RockMossy"]);
            }

            // Bushes, grass, blossoms & glowing mushrooms (0.75m to 1.75m tall)
            for (float x = -4f; x <= 130f; x += 4.2f)
            {
                if (x > 42.5f && x < 56.5f) continue;
                if (x > 64.5f && x < 73.5f) continue;
                float y = SampleSanctuaryY(x);
                int idx = Mathf.Abs(Mathf.RoundToInt(x * 3f)) % foliagePaths.Length;
                float z = (idx % 2 == 0) ? 1.85f : -1.65f;
                var f = SpawnQuaterniusAtHeight(foliagePaths[idx], deco.transform, new Vector3(x, y - 0.06f, z), Quaternion.Euler(0f, x * 41f, 0f), foliageHeights[idx]);
                if (f != null) ApplyMaterialAll(f, idx == 2 || idx == 3 ? mats["SakuraPink"] : (idx == 4 ? mats["LanternGlow"] : mats["FoliageGreen"]));
            }

            // Ancient Stone Sanctuary Arches (5.8m to 6.5m tall)
            float[] archXs = { 10.5f, 82.0f, 114.5f };
            for (int i = 0; i < archXs.Length; i++)
            {
                float ax = archXs[i];
                var arch = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/Dungeon/Arch.fbx", deco.transform, new Vector3(ax, SampleSanctuaryY(ax) - 0.12f, 2.3f), Quaternion.identity, 6.2f);
                if (arch != null) ApplyMaterialAll(arch, mats["TempleStone"]);
            }

            // Grounded Stone Torches (1.8m tall) with flame perched right at bounds.max.y!
            float[] torchXs = { -1f, 10f, 24f, 37f, 58f, 77f, 92f, 108f, 120f, 126f };
            for (int i = 0; i < torchXs.Length; i++)
            {
                float tx = torchXs[i];
                float ty = SampleSanctuaryY(tx);
                var torch = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/Dungeon/Torch.fbx", deco.transform, new Vector3(tx, ty - 0.05f, 2.1f), Quaternion.identity, 1.8f, out var tb);
                if (torch != null) ApplyMaterialAll(torch, mats["TempleStone"]);
                Vector3 flamePos = new Vector3(tb.center.x, tb.max.y + 0.05f, tb.center.z);
                Prim(PrimitiveType.Sphere, deco.transform, flamePos, Vector3.one * 0.28f, mats["LanternGlow"], false);
                if (i % 2 == 0)
                {
                    var l = new GameObject($"TorchLight_{i}").AddComponent<Light>();
                    l.transform.SetParent(deco.transform);
                    l.transform.position = flamePos + new Vector3(0f, 0.22f, -0.9f);
                    l.type = LightType.Point; l.color = new Color(1f, 0.76f, 0.40f); l.range = 10f; l.intensity = 2.8f;
                }
            }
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

            // Side blossom trees framing far left & right edges (6.6m & 8.0m tall)
            var leftTree = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/FantasyNature/SmallTree.fbx", deco.transform, new Vector3(-5.0f, SampleBossY(-5.0f) - 0.18f, 4.4f), Quaternion.Euler(0f, 35f, 0f), 6.6f);
            if (leftTree != null) RetintTreeToSakura(leftTree, mats["Bark"], mats["SakuraDeep"]);
            var rightTree = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/FantasyNature/Tree.fbx", deco.transform, new Vector3(32.5f, SampleBossY(32.5f) - 0.18f, 4.8f), Quaternion.Euler(0f, -25f, 0f), 8.0f);
            if (rightTree != null) RetintTreeToSakura(rightTree, mats["Bark"], mats["SakuraPink"]);

            // Towering Great Sakura Music Tree (14.0m tall!) framing the Resonance Altar
            var greatTree = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/FantasyNature/BigTree.fbx", deco.transform, new Vector3(27.2f, SampleBossY(27.2f) - 0.25f, 6.4f), Quaternion.Euler(0f, -18f, 0f), 14.0f, out var greatBounds);
            if (greatTree != null)
            {
                greatTree.name = "GreatSakuraMusicTree";
                RetintTreeToSakura(greatTree, mats["Bark"], mats["SakuraPink"]);
                var treeGlow = new GameObject("GreatSakuraGlowLight").AddComponent<Light>();
                treeGlow.transform.SetParent(greatTree.transform);
                treeGlow.transform.position = new Vector3(greatBounds.center.x, greatBounds.min.y + 9.5f, greatBounds.center.z - 2.5f);
                treeGlow.type = LightType.Point; treeGlow.color = new Color(1f, 0.72f, 0.86f); treeGlow.range = 24f; treeGlow.intensity = 3.2f;
            }

            // Sculpted boulders (1.9m to 3.4m tall) along the summit rock terrace
            string[] rockPaths =
            {
                "Assets/ThirdParty/Quaternius/Platformer/Rock1.fbx",
                "Assets/ThirdParty/Quaternius/Platformer/Rock2.fbx",
                "Assets/ThirdParty/Quaternius/Platformer/Rock3.fbx",
                "Assets/ThirdParty/Quaternius/Platformer/Rock4.fbx"
            };
            for (float x = -7f; x <= 34f; x += 5.2f)
            {
                float y = SampleBossY(x);
                int idx = Mathf.Abs(Mathf.RoundToInt(x)) % rockPaths.Length;
                var rBack = SpawnQuaterniusAtHeight(rockPaths[idx], deco.transform, new Vector3(x, y - 0.24f, 3.3f), Quaternion.Euler(0f, x * 29f, 0f), 2.1f + (idx % 3) * 0.6f);
                if (rBack != null) ApplyMaterialAll(rBack, mats["RockMossy"]);
                var rFront = SpawnQuaterniusAtHeight(rockPaths[(idx + 1) % rockPaths.Length], deco.transform, new Vector3(x + 1.4f, y - 0.95f, -2.6f), Quaternion.Euler(0f, x * 41f, 0f), 1.85f + (idx % 2) * 0.55f);
                if (rFront != null) ApplyMaterialAll(rFront, mats["CliffRock"]);
            }

            // Grounded glowing torches (1.8m tall) across the moonlit arena
            float[] torchXs = { 0.0f, 7.8f, 15.5f, 23.2f, 29.8f };
            for (int i = 0; i < torchXs.Length; i++)
            {
                float tx = torchXs[i];
                float ty = SampleBossY(tx);
                var torch = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/Dungeon/Torch.fbx", deco.transform, new Vector3(tx, ty - 0.05f, 2.3f), Quaternion.identity, 1.8f, out var tb);
                if (torch != null) ApplyMaterialAll(torch, mats["TempleStone"]);
                Vector3 flamePos = new Vector3(tb.center.x, tb.max.y + 0.05f, tb.center.z);
                Prim(PrimitiveType.Sphere, deco.transform, flamePos, Vector3.one * 0.28f, mats["LanternGlow"], false);

                var l = new GameObject($"BossTorchLight_{i}").AddComponent<Light>();
                l.transform.SetParent(deco.transform);
                l.transform.position = flamePos + new Vector3(0f, 0.25f, -1.0f);
                l.type = LightType.Point; l.color = new Color(1f, 0.76f, 0.42f); l.range = 11f; l.intensity = 2.8f;
            }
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

        private static void BuildForegroundSilhouettes(Transform root, float[] fgXs, System.Func<float, float> sampleY, Dictionary<string, Material> mats)
        {
            var fg = new GameObject("OriForegroundSilhouettes");
            fg.transform.SetParent(root);
            for (int i = 0; i < fgXs.Length; i++)
            {
                float y = sampleY(fgXs[i]) - 1.65f;
                var rock = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/Platformer/Rock2.fbx", fg.transform, new Vector3(fgXs[i], y, -4.6f), Quaternion.Euler(0f, i * 60f, 0f), 2.8f + (i % 3) * 0.45f);
                if (rock != null) ApplyMaterialAll(rock, mats["FgSilhouette"]);
            }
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

        private static GameObject SpawnQuaterniusAttached(string assetPath, Transform parent, Vector3 localPos, Quaternion localRot, float desiredMaxSizeMeters)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[ArpeggioSceneBuilder] Missing Quaternius attachment FBX at {assetPath}");
                return null;
            }

            var root = new GameObject(prefab.name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.rotation = Quaternion.identity;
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
            float maxDim = Mathf.Max(0.0001f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            float factor = desiredMaxSizeMeters / maxDim;
            root.transform.localScale *= factor;
            root.transform.localRotation = localRot;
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

        private static void ApplyStylizedWeaponMaterials(GameObject go, Dictionary<string, Material> mats)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string mn = src[i] != null ? src[i].name.ToLowerInvariant() : string.Empty;
                    if (mn.Contains("gold")) dst[i] = mats["ChimeBell"];
                    else if (mn.Contains("black") || mn.Contains("darkwood")) dst[i] = mats["CatKimono"];
                    else if (mn.Contains("lightwood") || mn.Contains("wood")) dst[i] = mats["WovenSack"];
                    else if (mn.Contains("white")) dst[i] = mats["StrawHat"];
                    else if (mn.Contains("darksteel")) dst[i] = mats["BoarIron"];
                    else dst[i] = mats["KatanaBlade"];
                }
                r.sharedMaterials = dst;
            }
        }

        private static void ApplyKnightArchetypeMaterials(GameObject knight, Material armorMat, Material skinMat, Material bootsMat)
        {
            if (knight == null) return;
            foreach (var r in knight.GetComponentsInChildren<Renderer>(true))
            {
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string mn = src[i] != null ? src[i].name.ToLowerInvariant() : string.Empty;
                    if (mn.Contains("skin")) dst[i] = skinMat;
                    else if (mn.Contains("boot")) dst[i] = bootsMat;
                    else dst[i] = armorMat;
                }
                r.sharedMaterials = dst;
            }
        }

        private static void RetintTreeToSakura(GameObject tree, Material barkMat, Material sakuraMat)
        {
            foreach (var r in tree.GetComponentsInChildren<Renderer>(true))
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

        // ==================== CHIME BELLS, SHRINES, NOTES, GATE, PORTAL, ALTAR ====================
        private static void BuildChimeBounceChain(Transform parent, Mesh bellMesh, Dictionary<string, Material> mats)
        {
            var root = new GameObject("ChimeBounceBells");
            root.transform.SetParent(parent);

            Vector3[] positions =
            {
                new Vector3(46.8f, 7.8f, 0f),
                new Vector3(51.6f, 9.2f, 0f),
                new Vector3(67.2f, 8.2f, 0f),
                new Vector3(119.5f, 10.6f, 0f)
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

            var arch = SpawnQuaterniusAtHeight("Assets/ThirdParty/Quaternius/Dungeon/Arch_Door.fbx", go.transform, pos, Quaternion.Euler(0f, 90f, 0f), 6.6f);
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
        private static SamuraiCatController BuildSamuraiCat(Vector3 spawnPos, Mesh slashMesh, Dictionary<string, Material> mats)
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

            BuildSamuraiCatVisualRig(go.transform, mats, out _, out var sackPivot, out var sackRenderer, out var anim);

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
            ctrl.ConfigureLinks(sackPivot, sackRenderer, anim, slashMesh, mats["GlowCyan"]);
            return ctrl;
        }

        private static void BuildSamuraiCatVisualRig(
            Transform owner, Dictionary<string, Material> mats,
            out Transform visRoot, out Transform sackPivot, out Renderer sackRenderer, out SamuraiCatAnimator anim)
        {
            visRoot = new GameObject("Visuals").transform;
            visRoot.SetParent(owner, false);

            var crystalMesh = ArpeggioMeshFactory.GetOrCreateCrystal();
            var hatMesh = ArpeggioMeshFactory.GetOrCreateStrawHat();

            // Articulated Legs & Paws
            var rightLegPivot = new GameObject("RightLegPivot").transform;
            rightLegPivot.SetParent(visRoot, false);
            rightLegPivot.localPosition = new Vector3(0.14f, 0.52f, 0f);
            Prim(PrimitiveType.Cylinder, rightLegPivot, new Vector3(0f, -0.17f, 0f), new Vector3(0.20f, 0.18f, 0.22f), mats["CatKimono"], false);
            Prim(PrimitiveType.Capsule, rightLegPivot, new Vector3(0f, -0.35f, 0.02f), new Vector3(0.13f, 0.14f, 0.13f), mats["CatFur"], false);
            Prim(PrimitiveType.Sphere, rightLegPivot, new Vector3(0f, -0.45f, 0.06f), new Vector3(0.16f, 0.10f, 0.22f), mats["CatFur"], false);

            var leftLegPivot = new GameObject("LeftLegPivot").transform;
            leftLegPivot.SetParent(visRoot, false);
            leftLegPivot.localPosition = new Vector3(-0.14f, 0.52f, 0f);
            Prim(PrimitiveType.Cylinder, leftLegPivot, new Vector3(0f, -0.17f, 0f), new Vector3(0.20f, 0.18f, 0.22f), mats["CatKimono"], false);
            Prim(PrimitiveType.Capsule, leftLegPivot, new Vector3(0f, -0.35f, 0.02f), new Vector3(0.13f, 0.14f, 0.13f), mats["CatFur"], false);
            Prim(PrimitiveType.Sphere, leftLegPivot, new Vector3(0f, -0.45f, 0.06f), new Vector3(0.16f, 0.10f, 0.22f), mats["CatFur"], false);

            // Tapered Dark Kimono Torso + Hakama Skirt + Obi Sash + Gourd
            var torso = new GameObject("TorsoGroup").transform;
            torso.SetParent(visRoot, false);
            Prim(PrimitiveType.Cylinder, torso, new Vector3(0f, 0.56f, 0f), new Vector3(0.48f, 0.24f, 0.42f), mats["CatKimono"], false);
            Prim(PrimitiveType.Cylinder, torso, new Vector3(0f, 0.85f, 0f), new Vector3(0.42f, 0.28f, 0.34f), mats["CatKimono"], false);
            var lapelL = Prim(PrimitiveType.Cube, torso, new Vector3(-0.06f, 0.94f, 0.15f), new Vector3(0.14f, 0.24f, 0.06f), mats["CatKimono"], false);
            lapelL.transform.localRotation = Quaternion.Euler(-8f, 0f, -22f);
            var lapelR = Prim(PrimitiveType.Cube, torso, new Vector3(0.06f, 0.94f, 0.15f), new Vector3(0.14f, 0.24f, 0.06f), mats["CatKimono"], false);
            lapelR.transform.localRotation = Quaternion.Euler(-8f, 0f, 22f);
            Prim(PrimitiveType.Cylinder, torso, new Vector3(0f, 0.69f, 0f), new Vector3(0.45f, 0.06f, 0.37f), mats["CatScarf"], false);
            Prim(PrimitiveType.Sphere, torso, new Vector3(0.22f, 0.66f, 0.06f), new Vector3(0.14f, 0.19f, 0.14f), mats["WovenSack"], false);

            // Layered Crimson Samurai Scarf + Flowing Back Tail
            var scarfPivot = new GameObject("ScarfPivot").transform;
            scarfPivot.SetParent(visRoot, false);
            scarfPivot.localPosition = new Vector3(0f, 1.07f, 0f);
            Prim(PrimitiveType.Cylinder, scarfPivot, Vector3.zero, new Vector3(0.44f, 0.08f, 0.42f), mats["CatScarf"], false);
            var scarfTail = Prim(PrimitiveType.Cube, scarfPivot, new Vector3(0.04f, -0.06f, -0.34f), new Vector3(0.16f, 0.05f, 0.48f), mats["CatScarf"], false);
            scarfTail.transform.localRotation = Quaternion.Euler(20f, 10f, 0f);

            // Tattered Indigo-Blue Cloak
            var cloakPivot = new GameObject("CloakPivot").transform;
            cloakPivot.SetParent(visRoot, false);
            cloakPivot.localPosition = new Vector3(0f, 1.02f, -0.15f);
            var cloakMain = Prim(PrimitiveType.Cube, cloakPivot, new Vector3(0f, -0.26f, -0.14f), new Vector3(0.52f, 0.56f, 0.07f), mats["CatCloak"], false);
            cloakMain.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            var cloakTatterL = Prim(PrimitiveType.Cube, cloakPivot, new Vector3(-0.17f, -0.38f, -0.22f), new Vector3(0.20f, 0.42f, 0.06f), mats["CatCloak"], false);
            cloakTatterL.transform.localRotation = Quaternion.Euler(28f, 8f, -7f);
            var cloakTatterR = Prim(PrimitiveType.Cube, cloakPivot, new Vector3(0.17f, -0.36f, -0.21f), new Vector3(0.20f, 0.40f, 0.06f), mats["CatCloak"], false);
            cloakTatterR.transform.localRotation = Quaternion.Euler(26f, -8f, 7f);

            // Prominent 3D Woven Backpack Sack + Rolled Straw Mat
            sackPivot = new GameObject("BackpackSackPivot").transform;
            sackPivot.SetParent(visRoot, false);
            sackPivot.localPosition = new Vector3(0f, 0.88f, -0.33f);
            var sackBody = Prim(PrimitiveType.Sphere, sackPivot, Vector3.zero, new Vector3(0.46f, 0.52f, 0.36f), mats["WovenSack"], false);
            sackRenderer = sackBody.GetComponent<Renderer>();
            var strapL = Prim(PrimitiveType.Cube, sackPivot, new Vector3(-0.15f, 0.11f, 0.18f), new Vector3(0.06f, 0.32f, 0.28f), mats["WovenSack"], false);
            strapL.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            var strapR = Prim(PrimitiveType.Cube, sackPivot, new Vector3(0.15f, 0.11f, 0.18f), new Vector3(0.06f, 0.32f, 0.28f), mats["WovenSack"], false);
            strapR.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            var rolledMat = Prim(PrimitiveType.Cylinder, sackPivot, new Vector3(0f, 0.26f, -0.02f), new Vector3(0.16f, 0.24f, 0.16f), mats["StrawHat"], false);
            rolledMat.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Curving Tabby Tail
            var tailPivot = new GameObject("TailPivot").transform;
            tailPivot.SetParent(visRoot, false);
            tailPivot.localPosition = new Vector3(0f, 0.55f, -0.20f);
            var t1 = Prim(PrimitiveType.Capsule, tailPivot, new Vector3(0f, 0.02f, -0.18f), new Vector3(0.10f, 0.20f, 0.10f), mats["CatFur"], false);
            t1.transform.localRotation = Quaternion.Euler(-74f, 0f, 0f);
            var t2 = Prim(PrimitiveType.Capsule, tailPivot, new Vector3(0f, 0.15f, -0.38f), new Vector3(0.09f, 0.18f, 0.09f), mats["CatKimono"], false);
            t2.transform.localRotation = Quaternion.Euler(-42f, 0f, 0f);
            var t3 = Prim(PrimitiveType.Capsule, tailPivot, new Vector3(0f, 0.34f, -0.46f), new Vector3(0.08f, 0.15f, 0.08f), mats["CatFur"], false);
            t3.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            // Warm Tabby Fur Head, Muzzle, Pink Nose, Amber Eyes, Ears & Custom Mesh_StrawHat
            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(visRoot, false);
            headPivot.localPosition = new Vector3(0f, 1.28f, 0.03f);
            Prim(PrimitiveType.Sphere, headPivot, Vector3.zero, new Vector3(0.46f, 0.42f, 0.44f), mats["CatFur"], false);
            Prim(PrimitiveType.Sphere, headPivot, new Vector3(0f, -0.06f, 0.19f), new Vector3(0.22f, 0.14f, 0.16f), mats["StrawHat"], false);
            Prim(PrimitiveType.Sphere, headPivot, new Vector3(0f, -0.02f, 0.26f), new Vector3(0.075f, 0.055f, 0.05f), mats["PinkNose"], false);
            Prim(PrimitiveType.Sphere, headPivot, new Vector3(-0.10f, 0.03f, 0.19f), new Vector3(0.085f, 0.095f, 0.05f), mats["EyeAmber"], false);
            Prim(PrimitiveType.Sphere, headPivot, new Vector3(0.10f, 0.03f, 0.19f), new Vector3(0.085f, 0.095f, 0.05f), mats["EyeAmber"], false);

            var cheekL = Prim(PrimitiveType.Cube, headPivot, new Vector3(-0.21f, -0.04f, 0.08f), new Vector3(0.11f, 0.06f, 0.06f), mats["CatFur"], false);
            cheekL.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            var cheekR = Prim(PrimitiveType.Cube, headPivot, new Vector3(0.21f, -0.04f, 0.08f), new Vector3(0.11f, 0.06f, 0.06f), mats["CatFur"], false);
            cheekR.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);

            // Pointed ears poking cleanly through Mesh_StrawHat!
            BuildPointedEar(headPivot, new Vector3(-0.14f, 0.24f, 0.01f), Quaternion.Euler(0f, 0f, 15f), crystalMesh, mats["CatFur"], mats["PinkNose"], 0.24f);
            BuildPointedEar(headPivot, new Vector3(0.14f, 0.24f, 0.01f), Quaternion.Euler(0f, 0f, -15f), crystalMesh, mats["CatFur"], mats["PinkNose"], 0.24f);

            var hatPivot = new GameObject("StrawHatPivot").transform;
            hatPivot.SetParent(headPivot, false);
            hatPivot.localPosition = new Vector3(0f, 0.16f, 0f);
            var hatObj = new GameObject("Mesh_StrawHat");
            hatObj.transform.SetParent(hatPivot, false);
            hatObj.transform.localPosition = Vector3.zero;
            hatObj.transform.localScale = Vector3.one * 0.64f;
            hatObj.AddComponent<MeshFilter>().sharedMesh = hatMesh;
            hatObj.AddComponent<MeshRenderer>().sharedMaterial = mats["StrawHat"];

            // Right Arm + Real 3D Quaternius Katana.fbx (1.25m length)
            var rightArmPivot = new GameObject("RightArmPivot").transform;
            rightArmPivot.SetParent(visRoot, false);
            rightArmPivot.localPosition = new Vector3(0.25f, 0.96f, 0.02f);
            var sleeveR = Prim(PrimitiveType.Cylinder, rightArmPivot, new Vector3(0.04f, -0.14f, 0.07f), new Vector3(0.18f, 0.16f, 0.18f), mats["CatKimono"], false);
            sleeveR.transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
            Prim(PrimitiveType.Sphere, rightArmPivot, new Vector3(0.05f, -0.28f, 0.16f), new Vector3(0.13f, 0.13f, 0.15f), mats["CatFur"], false);

            var katanaPivot = new GameObject("KatanaPivot").transform;
            katanaPivot.SetParent(rightArmPivot, false);
            katanaPivot.localPosition = new Vector3(0.05f, -0.29f, 0.20f);
            var katana3D = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Knight/Katana.fbx", katanaPivot, Vector3.zero, Quaternion.Euler(58f, 0f, -6f), 1.25f);
            ApplyStylizedWeaponMaterials(katana3D, mats);

            // Left Arm + Bamboo Staff
            var leftArmPivot = new GameObject("LeftArmPivot").transform;
            leftArmPivot.SetParent(visRoot, false);
            leftArmPivot.localPosition = new Vector3(-0.25f, 0.96f, 0.02f);
            var sleeveL = Prim(PrimitiveType.Cylinder, leftArmPivot, new Vector3(-0.04f, -0.14f, 0.07f), new Vector3(0.18f, 0.16f, 0.18f), mats["CatKimono"], false);
            sleeveL.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            Prim(PrimitiveType.Sphere, leftArmPivot, new Vector3(-0.05f, -0.26f, 0.16f), new Vector3(0.13f, 0.13f, 0.15f), mats["CatFur"], false);
            var staff = Prim(PrimitiveType.Cylinder, leftArmPivot, new Vector3(-0.06f, -0.06f, 0.20f), new Vector3(0.055f, 0.78f, 0.055f), mats["BambooStaff"], false);
            staff.transform.localRotation = Quaternion.Euler(8f, 0f, 4f);

            anim = owner.gameObject.AddComponent<SamuraiCatAnimator>();
            anim.Configure(visRoot, hatPivot, cloakPivot, scarfPivot, tailPivot, katanaPivot, sackPivot);
            anim.ConfigureLimbs(headPivot, rightArmPivot, leftArmPivot, rightLegPivot, leftLegPivot);
        }

        private static void BuildPointedEar(Transform parent, Vector3 localPos, Quaternion localRot, Mesh crystalMesh, Material outerMat, Material innerMat, float scale)
        {
            var ear = new GameObject("CatEar");
            ear.transform.SetParent(parent, false);
            ear.transform.localPosition = localPos;
            ear.transform.localRotation = localRot;
            ear.transform.localScale = new Vector3(scale, scale * 1.15f, scale * 0.75f);
            ear.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            ear.AddComponent<MeshRenderer>().sharedMaterial = outerMat;

            var inner = new GameObject("InnerEar");
            inner.transform.SetParent(ear.transform, false);
            inner.transform.localPosition = new Vector3(0f, -0.04f, 0.14f);
            inner.transform.localScale = new Vector3(0.55f, 0.65f, 0.45f);
            inner.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            inner.AddComponent<MeshRenderer>().sharedMaterial = innerMat;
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

            Material armorMat = type == EnemyArchetype.LynxRonin ? mats["LynxArmor"]
                              : type == EnemyArchetype.WolfArcher ? mats["WolfHood"]
                              : type == EnemyArchetype.BoarBrute ? mats["BoarIron"]
                              : mats["NinjaBlack"];
            Material skinMat = type == EnemyArchetype.LynxRonin ? mats["CatFur"]
                             : type == EnemyArchetype.WolfArcher ? mats["WolfHood"]
                             : type == EnemyArchetype.BoarBrute ? mats["Bark"]
                             : mats["NinjaBlack"];

            BuildKnightBased3DCharacter(
                go.transform, targetH, armorMat, skinMat, mats["CatKimono"],
                out var vis, out var headRig, out var torsoBone, out var palmR, out var palmL);

            var crystalMesh = ArpeggioMeshFactory.GetOrCreateCrystal();
            float s = targetH / 2.05f;

            if (type == EnemyArchetype.LynxRonin)
            {
                var helm = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Knight/Helmet1.fbx", headRig, new Vector3(0f, 0.04f * s, 0f), Quaternion.identity, 0.56f * s);
                if (helm != null) ApplyMaterialAll(helm, mats["LynxArmor"]);
                BuildPointedEar(headRig, new Vector3(-0.16f * s, 0.25f * s, 0.02f * s), Quaternion.Euler(0f, 0f, 16f), crystalMesh, mats["CatFur"], mats["PinkNose"], 0.24f * s);
                BuildPointedEar(headRig, new Vector3(0.16f * s, 0.25f * s, 0.02f * s), Quaternion.Euler(0f, 0f, -16f), crystalMesh, mats["CatFur"], mats["PinkNose"], 0.24f * s);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(-0.08f * s, 0.02f * s, 0.22f * s), Vector3.one * (0.075f * s), mats["EyeAmber"], false);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(0.08f * s, 0.02f * s, 0.22f * s), Vector3.one * (0.075f * s), mats["EyeAmber"], false);

                AttachShoulderPads(vis, torsoBone, targetH, 0.88f, mats["LynxArmor"]);
                Prim(PrimitiveType.Cylinder, vis, new Vector3(0f, targetH * 0.73f, 0f), new Vector3(0.48f, 0.08f, 0.44f), mats["CatScarf"], false);

                var katana = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Knight/Katana.fbx", palmR, Vector3.zero, Quaternion.Euler(52f, 0f, -10f), 1.18f);
                ApplyStylizedWeaponMaterials(katana, mats);
            }
            else if (type == EnemyArchetype.WolfArcher)
            {
                var helm = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Knight/Helmet2.fbx", headRig, new Vector3(0f, 0.05f * s, 0f), Quaternion.identity, 0.60f * s);
                if (helm != null) ApplyMaterialAll(helm, mats["WolfHood"]);
                BuildPointedEar(headRig, new Vector3(-0.15f * s, 0.26f * s, 0.0f), Quaternion.Euler(-8f, 0f, 14f), crystalMesh, mats["WolfHood"], mats["CatFur"], 0.26f * s);
                BuildPointedEar(headRig, new Vector3(0.15f * s, 0.26f * s, 0.0f), Quaternion.Euler(-8f, 0f, -14f), crystalMesh, mats["WolfHood"], mats["CatFur"], 0.26f * s);
                Prim(PrimitiveType.Cube, headRig, new Vector3(0f, -0.04f * s, 0.24f * s), new Vector3(0.16f * s, 0.12f * s, 0.22f * s), mats["WolfHood"], false);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(-0.08f * s, 0.04f * s, 0.22f * s), Vector3.one * (0.075f * s), mats["EyeAmber"], false);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(0.08f * s, 0.04f * s, 0.22f * s), Vector3.one * (0.075f * s), mats["EyeAmber"], false);

                var bow = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Weapons/Bow_Wooden.fbx", palmL, Vector3.zero, Quaternion.Euler(8f, -90f, 0f), 1.45f);
                ApplyStylizedWeaponMaterials(bow, mats);
            }
            else if (type == EnemyArchetype.BoarBrute)
            {
                var helm = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Knight/Helmet3.fbx", headRig, new Vector3(0f, 0.06f * s, 0f), Quaternion.identity, 0.68f * s);
                if (helm != null) ApplyMaterialAll(helm, mats["BoarIron"]);
                Prim(PrimitiveType.Cylinder, headRig, new Vector3(0f, -0.05f * s, 0.24f * s), new Vector3(0.22f * s, 0.12f * s, 0.20f * s), mats["Bark"], false);
                var tuskL = Prim(PrimitiveType.Cylinder, headRig, new Vector3(-0.12f * s, -0.02f * s, 0.30f * s), new Vector3(0.05f * s, 0.14f * s, 0.05f * s), mats["IvoryTusk"], false);
                tuskL.transform.localRotation = Quaternion.Euler(28f, 0f, 22f);
                var tuskR = Prim(PrimitiveType.Cylinder, headRig, new Vector3(0.12f * s, -0.02f * s, 0.30f * s), new Vector3(0.05f * s, 0.14f * s, 0.05f * s), mats["IvoryTusk"], false);
                tuskR.transform.localRotation = Quaternion.Euler(28f, 0f, -22f);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(-0.09f * s, 0.05f * s, 0.22f * s), Vector3.one * (0.08f * s), mats["EyeAmber"], false);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(0.09f * s, 0.05f * s, 0.22f * s), Vector3.one * (0.08f * s), mats["EyeAmber"], false);

                AttachShoulderPads(vis, torsoBone, targetH, 1.15f, mats["BoarIron"]);

                var axe = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Weapons/Axe_Double.fbx", palmR, Vector3.zero, Quaternion.Euler(46f, 0f, -12f), 1.75f);
                ApplyStylizedWeaponMaterials(axe, mats);
                var roundShield = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Weapons/Shield_Round.fbx", palmL, new Vector3(0f, 0f, 0.12f), Quaternion.Euler(0f, 180f, 0f), 1.05f);
                ApplyStylizedWeaponMaterials(roundShield, mats);
            }
            else // FerretNinja
            {
                Prim(PrimitiveType.Sphere, headRig, new Vector3(0f, 0.02f * s, 0f), new Vector3(0.42f * s, 0.40f * s, 0.42f * s), mats["NinjaBlack"], false);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(-0.16f * s, 0.20f * s, 0.01f * s), new Vector3(0.12f * s, 0.14f * s, 0.08f * s), mats["NinjaBlack"], false);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(0.16f * s, 0.20f * s, 0.01f * s), new Vector3(0.12f * s, 0.14f * s, 0.08f * s), mats["NinjaBlack"], false);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(-0.08f * s, 0.03f * s, 0.20f * s), Vector3.one * (0.075f * s), mats["EyeAmber"], false);
                Prim(PrimitiveType.Sphere, headRig, new Vector3(0.08f * s, 0.03f * s, 0.20f * s), Vector3.one * (0.075f * s), mats["EyeAmber"], false);

                var scarf = Prim(PrimitiveType.Cube, vis, new Vector3(0f, targetH * 0.70f, -0.26f), new Vector3(0.16f, 0.06f, 0.56f), mats["CatScarf"], false);
                scarf.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);

                var dagR = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Weapons/Dagger.fbx", palmR, Vector3.zero, Quaternion.Euler(65f, 0f, -10f), 0.72f);
                ApplyStylizedWeaponMaterials(dagR, mats);
                var dagL = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Weapons/Dagger.fbx", palmL, Vector3.zero, Quaternion.Euler(65f, 0f, 10f), 0.72f);
                ApplyStylizedWeaponMaterials(dagL, mats);
            }

            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(1.3f, 0.02f, 0.8f), mats["ContactShadow"], false);

            GameObject shieldVis = type == EnemyArchetype.BoarBrute
                ? Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.32f, 0.75f), new Vector3(1.55f, 2.2f, 0.42f), mats["VioletBarrier"], false)
                : null;

            var barRoot = new GameObject("HpBar");
            barRoot.transform.SetParent(go.transform, false);
            barRoot.transform.localPosition = new Vector3(0f, targetH + 0.55f, 0f);
            Prim(PrimitiveType.Cube, barRoot.transform, Vector3.zero, new Vector3(1.2f, 0.11f, 0.05f), mats["HpBg"], false);
            var fill = Prim(PrimitiveType.Cube, barRoot.transform, new Vector3(0f, 0f, -0.02f), new Vector3(1.14f, 0.07f, 0.05f), mats["HpRed"], false);
            barRoot.SetActive(false);

            var rends = vis.GetComponentsInChildren<Renderer>(true);
            go.AddComponent<BeastEnemyController>().Configure(type, rends, shieldVis, barRoot, fill.transform, vis);
        }

        private static WarlordBossController BuildWarlordBoss(Transform parent, Vector3 pos, float minX, float maxX, Dictionary<string, Material> mats)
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

            BuildKnightBased3DCharacter(
                go.transform, bossHeight, mats["BossArmor"], mats["StrawHat"], mats["CatKimono"],
                out var vis, out var headRig, out var torsoBone, out var palmR, out _);

            float s = bossHeight / 2.05f;
            var helm = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Knight/Helmet3.fbx", headRig, new Vector3(0f, 0.06f * s, 0f), Quaternion.identity, 0.96f);
            if (helm != null) ApplyMaterialAll(helm, mats["BossArmor"]);

            // Golden samurai kabuto crescent horns
            var hornL = Prim(PrimitiveType.Cube, headRig, new Vector3(-0.18f * s, 0.36f * s, 0.14f * s), new Vector3(0.06f * s, 0.36f * s, 0.05f * s), mats["GoldNote"], false);
            hornL.transform.localRotation = Quaternion.Euler(14f, 0f, 34f);
            var hornR = Prim(PrimitiveType.Cube, headRig, new Vector3(0.18f * s, 0.36f * s, 0.14f * s), new Vector3(0.06f * s, 0.36f * s, 0.05f * s), mats["GoldNote"], false);
            hornR.transform.localRotation = Quaternion.Euler(14f, 0f, -34f);

            // White tiger snout, fangs & glowing violet eyes
            Prim(PrimitiveType.Sphere, headRig, new Vector3(0f, -0.05f * s, 0.22f * s), new Vector3(0.24f * s, 0.15f * s, 0.20f * s), mats["IvoryTusk"], false);
            Prim(PrimitiveType.Sphere, headRig, new Vector3(-0.09f * s, 0.04f * s, 0.22f * s), Vector3.one * (0.085f * s), mats["EyeViolet"], false);
            Prim(PrimitiveType.Sphere, headRig, new Vector3(0.09f * s, 0.04f * s, 0.22f * s), Vector3.one * (0.085f * s), mats["EyeViolet"], false);

            AttachShoulderPads(vis, torsoBone, bossHeight, 1.48f, mats["BossArmor"]);

            var warCape = Prim(PrimitiveType.Cube, vis, new Vector3(0f, bossHeight * 0.45f, -0.42f), new Vector3(1.15f, 1.75f, 0.10f), mats["CatScarf"], false);
            warCape.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);

            // Towering 2.45m Odachi Katana
            var odachi = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Knight/Katana.fbx", palmR, Vector3.zero, Quaternion.Euler(50f, 0f, -8f), 2.45f);
            ApplyStylizedWeaponMaterials(odachi, mats);

            var shadow = Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.02f, 1.2f), mats["ContactShadow"], false);
            shadow.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var shield = Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.85f, 0f), Vector3.one * 4.4f, mats["VioletBarrier"], false);
            shield.SetActive(false);

            var bossLight = new GameObject("BossAuraLight").AddComponent<Light>();
            bossLight.transform.SetParent(go.transform, false);
            bossLight.transform.localPosition = new Vector3(0.6f, 2.4f, 1.5f);
            bossLight.type = LightType.Point; bossLight.color = new Color(0.76f, 0.42f, 1.0f); bossLight.range = 12f; bossLight.intensity = 2.6f;

            var rends = vis.GetComponentsInChildren<Renderer>(true);
            var comp = go.AddComponent<WarlordBossController>();
            comp.Configure(rends, shield, minX, maxX, vis);
            return comp;
        }

        private static void BuildKnightBased3DCharacter(
            Transform owner, float targetHeightMeters, Material armorMat, Material skinMat, Material bootsMat,
            out Transform visRoot, out Transform headRig, out Transform torsoBone, out Transform palmR, out Transform palmL)
        {
            visRoot = new GameObject("Visuals3D").transform;
            visRoot.SetParent(owner, false);

            var knightRoot = SpawnQuaterniusAtHeight(
                "Assets/ThirdParty/Quaternius/Knight/KnightCharacter.fbx",
                visRoot, visRoot.position, Quaternion.identity, targetHeightMeters, out var charBounds);

            if (knightRoot != null)
            {
                foreach (var a in knightRoot.GetComponentsInChildren<Animator>(true))
                    Object.DestroyImmediate(a);

                ApplyKnightArchetypeMaterials(knightRoot, armorMat, skinMat, bootsMat);

                // Relax T-pose arms into an active 3D battle stance
                var upperArmR = FindChildRecursive(knightRoot.transform, "UpperArm.R");
                var lowerArmR = FindChildRecursive(knightRoot.transform, "LowerArm.R");
                var upperArmL = FindChildRecursive(knightRoot.transform, "UpperArm.L");
                var lowerArmL = FindChildRecursive(knightRoot.transform, "LowerArm.L");

                if (upperArmR != null) upperArmR.Rotate(visRoot.forward, -54f, Space.World);
                if (lowerArmR != null) lowerArmR.Rotate(visRoot.right, -52f, Space.World);
                if (upperArmL != null) upperArmL.Rotate(visRoot.forward, 54f, Space.World);
                if (lowerArmL != null) lowerArmL.Rotate(visRoot.right, -48f, Space.World);

                var headBone = FindChildRecursive(knightRoot.transform, "Head");
                var headEnd = FindChildRecursive(knightRoot.transform, "Head_end");
                torsoBone = FindChildRecursive(knightRoot.transform, "Torso");
                palmR = FindChildRecursive(knightRoot.transform, "Palm.R") ?? visRoot;
                palmL = FindChildRecursive(knightRoot.transform, "Palm.L") ?? visRoot;

                Transform headParent = headBone != null ? headBone : visRoot;
                Vector3 headTop = headEnd != null ? headEnd.position : visRoot.position + Vector3.up * charBounds.size.y;
                Vector3 headCenter = headBone != null ? Vector3.Lerp(headBone.position, headTop, 0.50f) : visRoot.position + Vector3.up * (targetHeightMeters * 0.86f);

                headRig = new GameObject("HeadRig").transform;
                headRig.SetParent(headParent, false);
                headRig.position = headCenter;
                headRig.rotation = visRoot.rotation;
                Vector3 hl = headParent.lossyScale;
                if (Mathf.Abs(hl.x) > 0.0001f && Mathf.Abs(hl.y) > 0.0001f && Mathf.Abs(hl.z) > 0.0001f)
                    headRig.localScale = new Vector3(1f / hl.x, 1f / hl.y, 1f / hl.z);
            }
            else
            {
                torsoBone = visRoot;
                palmR = visRoot;
                palmL = visRoot;
                headRig = new GameObject("HeadRig").transform;
                headRig.SetParent(visRoot, false);
                headRig.localPosition = new Vector3(0f, targetHeightMeters * 0.85f, 0f);
            }
        }

        private static void AttachShoulderPads(Transform visRoot, Transform torsoBone, float targetHeight, float padWidthMeters, Material mat)
        {
            Transform parent = torsoBone != null ? torsoBone : visRoot;
            var pads = SpawnQuaterniusAttached("Assets/ThirdParty/Quaternius/Knight/ShoulderPads.fbx", parent, Vector3.zero, Quaternion.identity, padWidthMeters);
            if (pads != null)
            {
                pads.transform.position = visRoot.position + Vector3.up * (targetHeight * 0.72f);
                pads.transform.rotation = visRoot.rotation;
                ApplyMaterialAll(pads, mat);
            }
        }

        private static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildRecursive(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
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
            var hudRoot = MakeRect("OriHudRoot", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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
            var bossName = MakeText("BossName", bossRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(540f, 28f), "Guardian of Silence", font, 20, TextAnchor.MiddleCenter, new Color(0.96f, 0.88f, 1f));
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
            return hud;
        }

        private static OriWorldMapUI BuildOriWorldMap(Transform canvasT, Font font, bool isBossScene)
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
            mapUi.ConfigureBounds(-10f, 134f, 940f, isBossScene, -4f, 34f);
            return mapUi;
        }

        private static LayeredMangaCutsceneUI BuildLayeredMangaCutscene(Transform canvasT, Font font, bool includeIntro, bool includePreBoss, bool includeVictory)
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

            // Mid-Foreground Layer: independent sliding anime character cutouts inside PanelMask
            var fgLeft = MakeImage("FgCutoutLeft", innerMask.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-420f, -60f), new Vector2(560f, 620f), Color.white);
            fgLeft.preserveAspect = true;
            fgLeft.raycastTarget = false;
            fgLeft.gameObject.SetActive(false);

            var fgRight = MakeImage("FgCutoutRight", innerMask.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(440f, -40f), new Vector2(580f, 640f), Color.white);
            fgRight.preserveAspect = true;
            fgRight.raycastTarget = false;
            fgRight.gameObject.SetActive(false);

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

            var sprCat = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Characters/Char_SamuraiCat.png");
            var sprBoss = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Characters/Char_ShogunKurokiba.png");
            var sprLynx = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Characters/Char_LynxRonin.png");
            var sprBoar = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/Characters/Char_BoarBrute.png");

            var intro = includeIntro ? new[]
            {
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t1, speakerTag = "PROLOGUE I — THE SILENCED VALLEY",
                    caption = "Once, this valley breathed as one song. When the Guardian of Silence shattered the melody and sealed its four notes, the world faded and temple guardians fell into blind rage.",
                    panStart = new Vector2(-24f, -6f), panEnd = new Vector2(24f, 8f), zoomStart = 1.06f, zoomEnd = 1.15f, tiltDegrees = 2.6f
                },
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t2, speakerTag = "PROLOGUE II — WHISKERS THROUGH SILENCE",
                    caption = "When every creature went deaf, only the elder flutist's small cat remained standing—for cats feel the earth's faint vibrations through their whiskers and paws even in absolute silence.",
                    panStart = new Vector2(26f, 6f), panEnd = new Vector2(-22f, -6f), zoomStart = 1.12f, zoomEnd = 1.05f, tiltDegrees = 3.0f,
                    fgLeftSprite = sprLynx != null ? sprLynx : sprBoar, fgLeftStart = new Vector2(-500f, -85f), fgLeftEnd = new Vector2(-280f, -45f), fgLeftScale = 0.90f,
                    fgRightSprite = sprBoss, fgRightStart = new Vector2(520f, -65f), fgRightEnd = new Vector2(280f, -25f), fgRightScale = 1.08f
                },
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t3, speakerTag = "PROLOGUE III — KURO-NEKO'S VOW",
                    caption = "With his master's sacred bamboo flute on his back and katana at his waist, Kuro-Neko set forth: recover the four lost notes, play the melody to shatter the Silence Armor, and return voice to his world.",
                    panStart = new Vector2(-18f, -4f), panEnd = new Vector2(20f, 6f), zoomStart = 1.05f, zoomEnd = 1.14f, tiltDegrees = 2.4f,
                    fgLeftSprite = sprCat, fgLeftStart = new Vector2(-460f, -90f), fgLeftEnd = new Vector2(-115f, -38f), fgLeftScale = 1.05f
                }
            } : null;

            var preBoss = includePreBoss ? new[]
            {
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t4, speakerTag = "SANCTUM GATE — THE GUARDIAN OF SILENCE",
                    caption = "The Guardian's armor is woven from pure silence—steel alone cannot pierce it. Raise your master's bamboo flute and fill the Harmony Bar to shatter the Silence Armor!",
                    panStart = new Vector2(-22f, 0f), panEnd = new Vector2(22f, 4f), zoomStart = 1.06f, zoomEnd = 1.15f, tiltDegrees = 2.8f,
                    fgLeftSprite = sprCat, fgLeftStart = new Vector2(-490f, -85f), fgLeftEnd = new Vector2(-260f, -35f), fgLeftScale = 1.00f,
                    fgRightSprite = sprBoss, fgRightStart = new Vector2(500f, -65f), fgRightEnd = new Vector2(265f, -20f), fgRightScale = 1.12f
                }
            } : null;

            var victory = includeVictory ? new[]
            {
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t5, speakerTag = "HARMONY RESTORED",
                    caption = "As the Guardian of Silence falls, Bamboo Flute, Taiko, Koto, and Temple Chimes unite across the sky. Color and music return to the Cherry-Blossom Sanctuary!",
                    panStart = new Vector2(0f, -14f), panEnd = new Vector2(0f, 14f), zoomStart = 1.05f, zoomEnd = 1.14f, tiltDegrees = 2.0f,
                    fgLeftSprite = sprCat, fgLeftStart = new Vector2(-410f, -90f), fgLeftEnd = new Vector2(-250f, -45f), fgLeftScale = 0.98f
                }
            } : null;

            cutscene.ConfigurePanels(intro, preBoss, victory);
            cutscene.BindUI(rootImg.gameObject, fade, frame3D, artImg, fgLeft, fgRight, petals, header, speaker, caption, hint);
            return cutscene;
        }

        private static TitleScreenUI BuildTitleOverlay(Transform canvasT, Font font)
        {
            var titleBg = MakeImage("TitleOverlay", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.04f, 0.10f, 0.24f)).gameObject;
            var ui = canvasT.gameObject.AddComponent<TitleScreenUI>();
            AddSoftShadow(MakeText("TitleLogo", titleBg.transform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(820f, 110f), "A R P E G G I O", font, 72, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.88f)).gameObject);
            AddSoftShadow(MakeText("TitleSub", titleBg.transform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(720f, 36f), "A 2.5D Samurai Cat Musical Adventure", font, 22, TextAnchor.MiddleCenter, new Color(0.95f, 0.78f, 0.86f)).gameObject);

            var continueBtn = MakeButton("BtnContinue", titleBg.transform, new Vector2(0.5f, 0.50f), new Vector2(260f, 52f), "Continue Saved", font, new Color(0.24f, 0.56f, 0.44f, 0.94f));
            var playBtn = MakeButton("BtnPlay", titleBg.transform, new Vector2(0.5f, 0.42f), new Vector2(260f, 52f), "Play Story", font, new Color(0.76f, 0.30f, 0.42f, 0.92f));
            var ctrlBtn = MakeButton("BtnControls", titleBg.transform, new Vector2(0.5f, 0.34f), new Vector2(260f, 44f), "Controls", font, new Color(0.18f, 0.22f, 0.32f, 0.85f));
            var muteBtn = MakeButton("BtnMute", titleBg.transform, new Vector2(0.5f, 0.27f), new Vector2(260f, 42f), "Audio: On", font, new Color(0.18f, 0.22f, 0.32f, 0.85f));

            var ctrlPanel = MakeImage("ControlsModal", titleBg.transform, new Vector2(0.5f, 0.13f), new Vector2(0.5f, 0.13f), Vector2.zero, new Vector2(920f, 122f), new Color(0.08f, 0.09f, 0.15f, 0.90f)).gameObject;
            MakeText("CtrlTxt", ctrlPanel.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -12f),
                "A / D: Move   •   SPACE / W: Jump & Bell Bounce   •   M / TAB: Sanctuary Map   •   E: Spirit Wells (Save) & Shrines\nLMB / J: Spirit Slash (+1E & 1d4 Crit)   •   RMB / K: Spirit Arc (1E)   •   SHIFT / L: Wind Dash (1E)   •   Q: Chord Smash (2E)\nPre-Boss Bamboo Flute Rhythm:  D (Do)  •  F (Re) • Space (Mi)  •  J (Sol)  •  K (La)",
                font, 16, TextAnchor.MiddleCenter, new Color(0.92f, 0.94f, 0.98f));

            ui.Bind(titleBg, ctrlPanel, playBtn, ctrlBtn, muteBtn, muteBtn.GetComponentInChildren<Text>(), null, null, continueBtn);
            return ui;
        }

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

            // 2. Hand-Painted Kuro-Neko Playing Realistic Segmented Bamboo Flute (aligned to exact 4 circular holes!)
            if (fluteSprite != null)
            {
                var fluteImg = MakeImage("KuroNekoBambooFluteArt", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40f, -210f), new Vector2(1960f, 1102f), Color.white);
                fluteImg.sprite = fluteSprite;
                fluteImg.preserveAspect = true;
                fluteImg.raycastTarget = false;
            }

            // 3. Delicate silvery-pink vertical wind threads + glowing hole target rings + crisp bottom labels (Do [D], Mi [F], Sol [J], Si [K])
            float[] holeXs = BambooFluteRhythmUI.FluteHoleXs;
            string[] noteNames = { "Do", "Re", "Mi", "Sol", "La" };
            string[] keyTags = { "[D]", "[F]", "[Space]", "[J]", "[K]" };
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
                var lbl = MakeText($"HoleLabel_{i}", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(holeXs[i], -282f), new Vector2(96f, 64f),
                    $"{noteNames[i]}\n{keyTags[i]}", font, 23, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.88f));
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
                "Catch each falling sakura petal on the bamboo flute: D (Do) • F (Re) • Space (Mi) • J (Sol) • K (La)", font, 21, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.84f));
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

        private static TitleScreenUI BuildVictoryOverlay(Transform canvasT, Font font)
        {
            var ui = canvasT.gameObject.AddComponent<TitleScreenUI>();
            var vicObj = MakeImage("VictoryOverlay", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.05f, 0.10f, 0.78f)).gameObject;
            MakeText("VicTitle", vicObj.transform, new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(800f, 80f), "HARMONY RESTORED", font, 56, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.42f));
            MakeText("VicSub", vicObj.transform, new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(720f, 40f), "Thank you for playing Arpeggio — Milestone 2 Prototype", font, 22, TextAnchor.MiddleCenter, Color.white);
            var replayBtn = MakeButton("BtnReplay", vicObj.transform, new Vector2(0.5f, 0.38f), new Vector2(240f, 52f), "Play Again", font, new Color(0.76f, 0.30f, 0.42f, 0.92f));

            ui.Bind(null, null, null, null, null, null, vicObj, replayBtn);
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
