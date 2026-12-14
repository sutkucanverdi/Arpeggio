using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Builds the complete Arpeggio 2.5D Unity 6 URP scene from scratch:
    /// soft Ori-inspired atmospheric lighting & Bloom/Vignette, Samurai Cat with woven backpack sack,
    /// 4 Japanese Beast-Warrior enemy archetypes, Shogun Kurokiba Boss, Chime Bounce Bell chains,
    /// zero-clutter Ori HUD, Ori-style World Map, and 3D Layered Animated Manga Cutscenes.
    /// </summary>
    public static class ArpeggioSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainGame.unity";
        private const string MatDir = "Assets/Materials";
        private const string SettingsDir = "Assets/Settings";

        [MenuItem("Arpeggio/Rebuild Complete Sanctuary Scene")]
        public static void BuildCompleteScene()
        {
            EnsureFolders();
            ConfigureStoryTextureImporters();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Meshes & Materials
            var hatMesh = ArpeggioMeshFactory.GetOrCreateStrawHat();
            var slashMesh = ArpeggioMeshFactory.GetOrCreateSlashArc();
            var blossomMesh = ArpeggioMeshFactory.GetOrCreateBlossomCluster();
            var ridgeMesh = ArpeggioMeshFactory.GetOrCreateMountainRidge();
            var bellMesh = ArpeggioMeshFactory.GetOrCreateChimeBell();
            var crystalMesh = ArpeggioMeshFactory.GetOrCreateCrystal();

            var mats = CreateMaterials();

            // 1. Lighting & URP Post-Processing (Ori-style soft bloom + vignette + contrast)
            var sun = BuildLightingAndPostProcess();
            var skyBackdrop = BuildSkyBackdrop(mats["Sky"]);

            // 2. Camera (Ori 2.5D SmoothDamp Follow)
            var camObj = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.25f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 160f;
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

            // Ambient drifting sakura petals attached to camera area
            var petalPs = BuildSakuraPetalSystem(camObj.transform, mats["GlowPink"]);
            atmo.Configure(sun, mats["Sky"], petalPs);

            // 4. World Root (6 Connected Zones from X = -8 to X = 148)
            var worldRoot = new GameObject("SanctuaryWorld_25D");
            BuildParallaxBackdrop(worldRoot.transform, ridgeMesh, blossomMesh, mats);
            BuildForegroundSilhouettes(worldRoot.transform, blossomMesh, mats);

            // Ground & Platforms
            BuildPlatformsAndZones(worldRoot.transform, blossomMesh, mats);

            // Signature Arpeggio Bounce Chime Bell chains!
            BuildChimeBounceChain(worldRoot.transform, bellMesh, mats);

            // Ability Shrines (3)
            BuildAbilityShrine(worldRoot.transform, new Vector3(26f, 0.5f, 0f), AbilityType.WindDash, "[E] Attune Wind Dash Shrine", crystalMesh, mats);
            BuildAbilityShrine(worldRoot.transform, new Vector3(56f, 2.5f, 0f), AbilityType.SpiritArc, "[E] Attune Spirit Arc Shrine", crystalMesh, mats);
            BuildAbilityShrine(worldRoot.transform, new Vector3(82f, 0.5f, 0f), AbilityType.ChordSmash, "[E] Attune Chord Smash Shrine", crystalMesh, mats);

            // High Golden Bell Target in Chime Gorge (unseals Note Mi!)
            var targetBell = BuildResonanceBellTarget(worldRoot.transform, new Vector3(64f, 6.2f, 0f), bellMesh, NoteId.Mi, mats);

            // 4 Sacred Notes (Do, Mi, Sol, Si — fly into Samurai Cat's woven backpack sack!)
            BuildSacredNote(worldRoot.transform, new Vector3(36f, 2.2f, 0f), NoteId.Do, false, null, mats);
            BuildSacredNote(worldRoot.transform, new Vector3(68f, 2.8f, 0f), NoteId.Mi, true, targetBell, mats);
            BuildSacredNote(worldRoot.transform, new Vector3(92f, 3.0f, 0f), NoteId.Sol, false, null, mats);
            BuildSacredNote(worldRoot.transform, new Vector3(107f, 4.4f, 0f), NoteId.Si, false, null, mats);

            // 4 Japanese Beast-Warrior Bandit Archetypes (Lynx Ronin, Wolf Archer, Boar Brute, Ferret Ninja)
            BuildBeastEnemy(worldRoot.transform, new Vector3(21f, 0.5f, 0f), EnemyArchetype.LynxRonin, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(32f, 0.5f, 0f), EnemyArchetype.FerretNinja, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(62f, 3.4f, 0f), EnemyArchetype.WolfArcher, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(87f, 0.5f, 0f), EnemyArchetype.BoarBrute, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(101f, 0.5f, 0f), EnemyArchetype.LynxRonin, mats);
            BuildBeastEnemy(worldRoot.transform, new Vector3(106f, 3.2f, 0f), EnemyArchetype.WolfArcher, mats);

            // Sealed Sanctum Gate (opens at 4/4 Notes in sack!)
            var gate = BuildSanctumGate(worldRoot.transform, new Vector3(112f, 0.5f, 0f), mats);

            // Boss Sanctum: Great Sakura Music Tree + Shogun Kurokiba + Resonance Altar
            BuildGreatSakuraTree(worldRoot.transform, new Vector3(137f, 0.5f, 7.5f), blossomMesh, mats);
            var boss = BuildWarlordBoss(worldRoot.transform, new Vector3(129f, 0.5f, 0f), mats);
            var altar = BuildResonanceAltar(worldRoot.transform, new Vector3(138f, 0.5f, 0f), mats);

            // 5. Samurai Cat Hero (Straw Hat + Red Scarf + Blue Cloak + Katana + Woven Backpack Sack!)
            var cat = BuildSamuraiCat(new Vector3(2f, 0.7f, 0f), hatMesh, slashMesh, mats);
            followCam.Configure(cat.transform, skyBackdrop.transform);

            // 6. UI Canvas (EventSystem + Zero-Clutter Ori HUD + Ori World Map + 3D Layered Manga Cutscene + Title)
            BuildEventSystem();
            var ui = BuildCompleteUI();

            // Wire GameManager
            gm.ConfigureSceneRefs(cat, gate, boss, altar, ui.cutscene, ui.worldMap);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);

            // Set as active build scene
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[ArpeggioSceneBuilder] Successfully built complete 2.5D Arpeggio scene at " + ScenePath);
        }

        /// <summary>
        /// Batchmode entry point: builds the scene and captures real high-res Unity screenshots for Milestone 2!
        /// </summary>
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

            var cat = Object.FindAnyObjectByType<SamuraiCatController>();
            var sky = GameObject.Find("SkyBackdrop");

            // Hide Title overlay for gameplay shots
            var titleObj = GameObject.Find("TitleOverlay");
            if (titleObj != null) titleObj.SetActive(false);

            // Shot 1: Courtyard Initial Setup (Warmup render first so URP lights & shaders initialize!)
            if (cat != null)
            {
                cam.transform.position = cat.transform.position + new Vector3(2.8f, 2.35f, -14.2f);
                cam.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);
                if (sky != null) sky.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y + 3.5f, 44f);
            }
            RenderCameraToPng(cam, Path.Combine(outDir, "01_InitialSetup_Courtyard.png"), 1920, 1080);
            RenderCameraToPng(cam, Path.Combine(outDir, "01_InitialSetup_Courtyard.png"), 1920, 1080);

            // Shot 2: Chime Gorge (Arpeggio Bounce Bells + Wolf Archer + Golden Bell)
            cam.transform.position = new Vector3(55f, 4.4f, -15.8f);
            cam.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);
            if (sky != null) sky.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y + 3.5f, 44f);
            RenderCameraToPng(cam, Path.Combine(outDir, "02_ChimeGorge_ArpeggioBounce.png"), 1920, 1080);

            // Shot 3: Boss Sanctum (Shogun Kurokiba + Great Sakura Tree + Resonance Altar)
            cam.transform.position = new Vector3(131f, 3.8f, -17.2f);
            cam.transform.rotation = Quaternion.Euler(5.0f, 0f, 0f);
            if (sky != null) sky.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y + 3.5f, 44f);
            RenderCameraToPng(cam, Path.Combine(outDir, "03_BossSanctum_Kurokiba.png"), 1920, 1080);

            // Restore Title overlay & camera back to Courtyard
            if (titleObj != null) titleObj.SetActive(true);
            if (cat != null)
            {
                cam.transform.position = cat.transform.position + new Vector3(0f, 2.35f, -14.8f);
                cam.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);
                if (sky != null) sky.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y + 3.5f, 44f);
            }

            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[ArpeggioSceneBuilder] Captured 3 gameplay screenshots to " + outDir);
        }

        private static void RenderCameraToPng(Camera cam, string filePath, int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            File.WriteAllBytes(filePath, tex.EncodeToPNG());

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(SettingsDir)) AssetDatabase.CreateFolder("Assets", "Settings");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        private static void ConfigureStoryTextureImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures/Story" });
            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.maxTextureSize = 2048;
                    imp.SaveAndReimport();
                }
            }
        }

        // ==================== MATERIALS ====================
        private static Dictionary<string, Material> CreateMaterials()
        {
            var softShader = Shader.Find("Arpeggio/SoftPainterly") ?? Shader.Find("Universal Render Pipeline/Lit");
            var skyShader = Shader.Find("Arpeggio/SkyBackdrop") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var unlitShader = Shader.Find("Universal Render Pipeline/Unlit");

            var d = new Dictionary<string, Material>();
            d["Sky"] = MakeMat("Mat_SkyBackdrop", skyShader, Color.white);
            d["GroundDark"] = MakeSoftMat("Mat_GroundDark", softShader, new Color(0.18f, 0.16f, 0.22f), new Color(0.15f, 0.14f, 0.24f), new Color(0.75f, 0.65f, 0.72f), 0.22f, 0.68f);
            d["MossTop"] = MakeSoftMat("Mat_MossTop", softShader, new Color(0.32f, 0.44f, 0.34f), new Color(0.18f, 0.24f, 0.28f), new Color(0.82f, 0.94f, 0.78f), 0.45f, 0.30f);
            d["StonePath"] = MakeSoftMat("Mat_StonePath", softShader, new Color(0.56f, 0.53f, 0.54f), new Color(0.28f, 0.26f, 0.38f), new Color(1f, 0.90f, 0.86f), 0.35f, 0.38f);
            d["Bark"] = MakeSoftMat("Mat_TreeBark", softShader, new Color(0.26f, 0.18f, 0.17f), new Color(0.16f, 0.12f, 0.20f), new Color(0.85f, 0.65f, 0.68f), 0.25f, 0.45f);
            d["SakuraPink"] = MakeSoftMat("Mat_SakuraPink", softShader, new Color(0.95f, 0.66f, 0.76f), new Color(0.48f, 0.30f, 0.46f), new Color(1f, 0.90f, 0.94f), 0.65f, 0.22f);
            d["SakuraSoft"] = MakeSoftMat("Mat_SakuraSoft", softShader, new Color(0.88f, 0.56f, 0.68f), new Color(0.38f, 0.24f, 0.40f), new Color(1f, 0.85f, 0.90f), 0.50f, 0.25f);
            d["ToriiRed"] = MakeSoftMat("Mat_ToriiRed", softShader, new Color(0.72f, 0.22f, 0.20f), new Color(0.30f, 0.12f, 0.20f), new Color(1f, 0.72f, 0.60f), 0.35f, 0.35f);
            d["FgSilhouette"] = MakeSoftMat("Mat_FgSilhouette", softShader, new Color(0.08f, 0.07f, 0.12f), new Color(0.05f, 0.05f, 0.09f), new Color(0.35f, 0.25f, 0.35f), 0.18f, 0.75f);
            d["BgMountainNear"] = MakeSoftMat("Mat_BgMountainNear", softShader, new Color(0.32f, 0.25f, 0.38f), new Color(0.22f, 0.18f, 0.30f), new Color(0.85f, 0.65f, 0.72f), 0.22f, 0.40f);
            d["BgMountainFar"] = MakeSoftMat("Mat_BgMountainFar", softShader, new Color(0.46f, 0.35f, 0.46f), new Color(0.34f, 0.26f, 0.40f), new Color(0.95f, 0.78f, 0.76f), 0.18f, 0.20f);

            // Samurai Cat Materials (bright luminous rim so he pops like Ori!)
            d["CatFur"] = MakeSoftMat("Mat_CatFur", softShader, new Color(0.86f, 0.66f, 0.44f), new Color(0.42f, 0.30f, 0.26f), new Color(1f, 0.95f, 0.85f), 0.85f, 0.15f);
            d["CatKimono"] = MakeSoftMat("Mat_CatKimono", softShader, new Color(0.22f, 0.20f, 0.24f), new Color(0.12f, 0.11f, 0.18f), new Color(0.85f, 0.92f, 1f), 0.65f, 0.20f);
            d["CatCloak"] = MakeSoftMat("Mat_CatCloak", softShader, new Color(0.24f, 0.36f, 0.56f), new Color(0.14f, 0.20f, 0.36f), new Color(0.75f, 0.90f, 1f), 0.75f, 0.22f);
            d["CatScarf"] = MakeSoftMat("Mat_CatScarf", softShader, new Color(0.86f, 0.20f, 0.22f), new Color(0.40f, 0.10f, 0.18f), new Color(1f, 0.76f, 0.72f), 0.70f, 0.15f);
            d["StrawHat"] = MakeSoftMat("Mat_StrawHat", softShader, new Color(0.88f, 0.76f, 0.50f), new Color(0.46f, 0.36f, 0.24f), new Color(1f, 0.96f, 0.80f), 0.78f, 0.18f);
            d["WovenSack"] = MakeSoftMat("Mat_WovenSack", softShader, new Color(0.78f, 0.64f, 0.42f), new Color(0.40f, 0.30f, 0.22f), new Color(1f, 0.90f, 0.62f), 0.72f, 0.20f);
            d["KatanaBlade"] = MakeSoftMat("Mat_KatanaBlade", softShader, new Color(0.88f, 0.95f, 1.0f), new Color(0.45f, 0.55f, 0.70f), Color.white, 1.1f, 0.05f, new Color(0.35f, 0.72f, 0.95f) * 0.6f);

            // Beast-Warrior Enemy Materials (Image 3 palette!)
            d["LynxArmor"] = MakeSoftMat("Mat_LynxArmor", softShader, new Color(0.56f, 0.22f, 0.24f), new Color(0.24f, 0.10f, 0.18f), new Color(1f, 0.68f, 0.60f), 0.55f, 0.28f);
            d["WolfHood"] = MakeSoftMat("Mat_WolfHood", softShader, new Color(0.48f, 0.42f, 0.32f), new Color(0.22f, 0.20f, 0.24f), new Color(0.95f, 0.86f, 0.68f), 0.50f, 0.30f);
            d["BoarIron"] = MakeSoftMat("Mat_BoarIron", softShader, new Color(0.30f, 0.32f, 0.36f), new Color(0.14f, 0.14f, 0.20f), new Color(0.80f, 0.84f, 0.92f), 0.55f, 0.35f);
            d["NinjaBlack"] = MakeSoftMat("Mat_NinjaBlack", softShader, new Color(0.16f, 0.16f, 0.22f), new Color(0.08f, 0.08f, 0.14f), new Color(0.75f, 0.78f, 0.95f), 0.62f, 0.25f);
            d["BossArmor"] = MakeSoftMat("Mat_BossArmor", softShader, new Color(0.16f, 0.14f, 0.22f), new Color(0.08f, 0.06f, 0.14f), new Color(0.78f, 0.42f, 1.0f), 0.95f, 0.25f);

            // Glowing Musical & Lantern Materials (trigger gentle URP Bloom!)
            d["GoldNote"] = MakeSoftMat("Mat_GoldNote", softShader, new Color(1.0f, 0.84f, 0.30f), new Color(0.65f, 0.45f, 0.15f), new Color(1f, 0.96f, 0.75f), 1.0f, 0.05f, new Color(1f, 0.80f, 0.22f) * 1.6f);
            d["ChimeBell"] = MakeSoftMat("Mat_ChimeBell", softShader, new Color(0.96f, 0.78f, 0.34f), new Color(0.45f, 0.32f, 0.16f), new Color(1f, 0.92f, 0.68f), 0.95f, 0.15f, new Color(1f, 0.78f, 0.26f) * 0.9f);
            d["ShrineCyan"] = MakeSoftMat("Mat_ShrineCyan", softShader, new Color(0.35f, 0.92f, 1.0f), new Color(0.18f, 0.48f, 0.65f), Color.white, 1.1f, 0.05f, new Color(0.30f, 0.88f, 1.0f) * 1.5f);
            d["LanternGlow"] = MakeSoftMat("Mat_LanternGlow", softShader, new Color(1.0f, 0.86f, 0.52f), new Color(0.8f, 0.55f, 0.25f), Color.white, 0.5f, 0.0f, new Color(1.0f, 0.78f, 0.35f) * 1.8f);
            d["VioletBarrier"] = MakeTransparentMat("Mat_VioletBarrier", new Color(0.62f, 0.25f, 0.95f, 0.30f));
            d["GlowCyan"] = MakeMat("Mat_GlowCyan", unlitShader, new Color(0.45f, 0.96f, 1.0f) * 1.7f);
            d["GlowPink"] = MakeMat("Mat_GlowPink", unlitShader, new Color(1.0f, 0.78f, 0.86f) * 1.25f);
            d["EyeAmber"] = MakeMat("Mat_EyeAmber", unlitShader, new Color(1.0f, 0.82f, 0.22f) * 2.0f);
            d["EyeViolet"] = MakeMat("Mat_EyeViolet", unlitShader, new Color(0.85f, 0.30f, 1.0f) * 2.4f);
            d["HpRed"] = MakeMat("Mat_HpRed", unlitShader, new Color(0.95f, 0.30f, 0.32f));
            d["HpBg"] = MakeMat("Mat_HpBg", unlitShader, new Color(0.10f, 0.10f, 0.14f));
            return d;
        }

        private static Material MakeMat(string name, Shader shader, Color baseCol)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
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
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ==================== LIGHTING & POST-PROCESS ====================
        private static Light BuildLightingAndPostProcess()
        {
            var lightObj = new GameObject("Directional Light");
            var sun = lightObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.88f, 0.78f);
            sun.intensity = 1.32f;
            sun.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(34f, -26f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.18f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.30f, 0.22f, 0.30f);
            RenderSettings.fogStartDistance = 16f;
            RenderSettings.fogEndDistance = 72f;

            // Global URP Post-Process Volume (Soft Bloom + Subtle Vignette + Warm Color)
            var volObj = new GameObject("Global Volume");
            var vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;

            string profilePath = $"{SettingsDir}/ArpeggioVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            profile.components.Clear();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 0.88f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.65f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.72f;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.28f;
            vig.smoothness.overrideState = true; vig.smoothness.value = 0.45f;
            vig.color.overrideState = true; vig.color.value = new Color(0.06f, 0.04f, 0.12f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.contrast.overrideState = true; colorAdj.contrast.value = 10f;
            colorAdj.saturation.overrideState = true; colorAdj.saturation.value = 12f;

            vol.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
            return sun;
        }

        private static GameObject BuildSkyBackdrop(Material skyMat)
        {
            var sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sky.name = "SkyBackdrop";
            Object.DestroyImmediate(sky.GetComponent<Collider>());
            sky.transform.position = new Vector3(0f, 6f, 44f);
            sky.transform.localScale = new Vector3(190f, 95f, 1f);
            var mr = sky.GetComponent<MeshRenderer>();
            mr.sharedMaterial = skyMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return sky;
        }

        private static ParticleSystem BuildSakuraPetalSystem(Transform parent, Material petalMat)
        {
            var go = new GameObject("SakuraPetals");
            go.transform.SetParent(parent);
            go.transform.localPosition = new Vector3(4f, 7f, 10f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 8.5f;
            main.startSpeed = 1.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startColor = new Color(1f, 0.80f, 0.88f, 0.9f);
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 16f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(32f, 2f, 14f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-2.2f, -1.0f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.4f, -0.7f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);

            var ren = ps.GetComponent<ParticleSystemRenderer>();
            ren.sharedMaterial = petalMat;
            return ps;
        }

        // ==================== PARALLAX ENVIRONMENT ====================
        private static void BuildParallaxBackdrop(Transform root, Mesh ridgeMesh, Mesh blossomMesh, Dictionary<string, Material> mats)
        {
            var bg = new GameObject("ParallaxBackground");
            bg.transform.SetParent(root);

            // Far & Mid Mountain Ridges
            for (int i = 0; i < 6; i++)
            {
                var far = new GameObject($"FarRidge_{i}");
                far.transform.SetParent(bg.transform);
                far.transform.position = new Vector3(-12f + i * 32f, -3.5f, 28f + (i % 2) * 5f);
                far.transform.localScale = new Vector3(1.1f, 1.35f, 1f);
                far.AddComponent<MeshFilter>().sharedMesh = ridgeMesh;
                far.AddComponent<MeshRenderer>().sharedMaterial = mats["BgMountainFar"];

                var near = new GameObject($"MidRidge_{i}");
                near.transform.SetParent(bg.transform);
                near.transform.position = new Vector3(-2f + i * 28f, -4.0f, 16f + (i % 2) * 3f);
                near.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                near.AddComponent<MeshFilter>().sharedMesh = ridgeMesh;
                near.AddComponent<MeshRenderer>().sharedMaterial = mats["BgMountainNear"];
            }

            // Misty Deep Valley Floor below Chime Gorge (eliminates flat sky band under chasm!)
            Prim(PrimitiveType.Cube, bg.transform, new Vector3(68f, -6.5f, 12f), new Vector3(220f, 10f, 34f), mats["BgMountainNear"], false);

            // Layered Cherry Blossom Trees & Warm Lanterns across the valley (trunks anchored cleanly below ground!)
            float[] treeXs = { -4f, 7f, 17f, 28f, 38f, 55f, 68f, 76f, 89f, 99f, 118f, 144f };
            for (int i = 0; i < treeXs.Length; i++)
            {
                float z = (i % 2 == 0) ? 5.2f : 8.5f;
                float s = (i % 2 == 0) ? 1.18f : 1.55f;
                BuildSakuraTree(bg.transform, new Vector3(treeXs[i], -0.4f, z), s, blossomMesh, mats);
            }

            // Warm Glowing Stone Lanterns along the walkable sanctuary
            float[] lanternXs = { 0f, 12f, 24f, 40f, 56f, 74f, 84f, 98f, 110f, 122f, 136f };
            for (int i = 0; i < lanternXs.Length; i++)
            {
                BuildStoneLantern(bg.transform, new Vector3(lanternXs[i], 0.5f, 2.2f), mats, i % 2 == 0);
            }

            // Vermilion Torii Gates marking transitions
            BuildToriiGate(bg.transform, new Vector3(14f, 0.5f, 2.6f), 1.0f, mats);
            BuildToriiGate(bg.transform, new Vector3(72f, 0.5f, 2.6f), 1.0f, mats);
        }

        private static void BuildForegroundSilhouettes(Transform root, Mesh blossomMesh, Dictionary<string, Material> mats)
        {
            var fg = new GameObject("ForegroundSilhouettes");
            fg.transform.SetParent(root);

            // Subtle dark Ori-style framing silhouettes at Z = -4.2 (never blocking gameplay!)
            float[] fgXs = { -3f, 22f, 50f, 80f, 108f };
            for (int i = 0; i < fgXs.Length; i++)
            {
                var bush = new GameObject($"FgBranch_{i}");
                bush.transform.SetParent(fg.transform);
                bush.transform.position = new Vector3(fgXs[i], -1.8f, -4.4f);
                bush.transform.localScale = new Vector3(2.4f, 1.3f, 0.8f);
                bush.AddComponent<MeshFilter>().sharedMesh = blossomMesh;
                var mr = bush.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats["FgSilhouette"];
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void BuildSakuraTree(Transform parent, Vector3 pos, float scale, Mesh blossomMesh, Dictionary<string, Material> mats)
        {
            var tree = new GameObject("SakuraTree");
            tree.transform.SetParent(parent);
            tree.transform.position = pos;
            tree.transform.localScale = Vector3.one * scale;

            // Curved sculptural trunk anchored deep into valley floor + proper upward branch!
            var t1 = Prim(PrimitiveType.Cylinder, tree.transform, new Vector3(0f, 1.1f, 0f), new Vector3(0.55f, 3.2f, 0.55f), mats["Bark"], false);
            t1.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);
            var t2 = Prim(PrimitiveType.Cylinder, tree.transform, new Vector3(0.55f, 3.4f, 0f), new Vector3(0.32f, 1.15f, 0.32f), mats["Bark"], false);
            t2.transform.localRotation = Quaternion.Euler(0f, 0f, -34f);

            // Multi-cluster soft pink canopy
            Vector3[] offsets = { new Vector3(-1.3f, 4.4f, 0f), new Vector3(0.4f, 5.1f, -0.3f), new Vector3(1.8f, 4.5f, 0.2f), new Vector3(0.2f, 4.1f, 0.6f) };
            float[] radii = { 1.75f, 2.25f, 1.65f, 1.45f };
            for (int i = 0; i < offsets.Length; i++)
            {
                var c = new GameObject($"Blossom_{i}");
                c.transform.SetParent(tree.transform);
                c.transform.localPosition = offsets[i];
                c.transform.localScale = Vector3.one * radii[i];
                c.AddComponent<MeshFilter>().sharedMesh = blossomMesh;
                c.AddComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? mats["SakuraPink"] : mats["SakuraSoft"];
            }
        }

        private static void BuildGreatSakuraTree(Transform parent, Vector3 pos, Mesh blossomMesh, Dictionary<string, Material> mats)
        {
            var tree = new GameObject("GreatSakuraMusicTree");
            tree.transform.SetParent(parent);
            tree.transform.position = pos;

            Prim(PrimitiveType.Cylinder, tree.transform, new Vector3(0f, 4.5f, 0f), new Vector3(2.2f, 5.0f, 2.2f), mats["Bark"], false);
            Vector3[] canopy = { new Vector3(-4.5f, 9.8f, 0f), new Vector3(0f, 11.4f, -0.6f), new Vector3(4.8f, 9.5f, 0.3f), new Vector3(0f, 8.8f, 1.8f) };
            float[] sizes = { 4.8f, 6.0f, 4.6f, 4.2f };
            for (int i = 0; i < canopy.Length; i++)
            {
                var c = new GameObject($"GreatBlossom_{i}");
                c.transform.SetParent(tree.transform);
                c.transform.localPosition = canopy[i];
                c.transform.localScale = Vector3.one * sizes[i];
                c.AddComponent<MeshFilter>().sharedMesh = blossomMesh;
                c.AddComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? mats["SakuraPink"] : mats["SakuraSoft"];
            }
        }

        private static void BuildStoneLantern(Transform parent, Vector3 pos, Dictionary<string, Material> mats, bool addLight)
        {
            var go = new GameObject("StoneLantern");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.26f, 0.65f, 0.26f), mats["StonePath"], false);
            Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.45f, 0.45f, 0.45f), mats["LanternGlow"], false);
            Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.82f, 0f), new Vector3(0.75f, 0.16f, 0.75f), mats["StonePath"], false);
            if (addLight)
            {
                var lObj = new GameObject("LanternLight");
                lObj.transform.SetParent(go.transform);
                lObj.transform.localPosition = new Vector3(0f, 1.45f, -0.6f);
                var l = lObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.80f, 0.45f);
                l.range = 8.5f;
                l.intensity = 2.4f;
            }
        }

        private static void BuildToriiGate(Transform parent, Vector3 pos, float scale, Dictionary<string, Material> mats)
        {
            var go = new GameObject("ToriiGate");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(-2.1f, 2.4f, 0f), new Vector3(0.32f, 2.4f, 0.32f), mats["ToriiRed"], false);
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(2.1f, 2.4f, 0f), new Vector3(0.32f, 2.4f, 0.32f), mats["ToriiRed"], false);
            Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 4.7f, 0f), new Vector3(5.8f, 0.42f, 0.65f), mats["ToriiRed"], false);
            Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 5.02f, 0f), new Vector3(6.2f, 0.22f, 0.78f), mats["GroundDark"], false);
            Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 3.8f, 0f), new Vector3(4.6f, 0.26f, 0.40f), mats["ToriiRed"], false);
        }

        // ==================== PLATFORMS & ZONES ====================
        private static void BuildPlatformsAndZones(Transform root, Mesh blossomMesh, Dictionary<string, Material> mats)
        {
            var geo = new GameObject("Platforms");
            geo.transform.SetParent(root);

            // Main Ground Segments (dark mossy cliff underside + crisp stone/moss top rim — NO giant flat brick wall!)
            BuildGroundedSlab(geo.transform, "Courtyard_Ground", -8f, 15f, 0.5f, mats);
            BuildGroundedSlab(geo.transform, "SpringGarden_Ground", 15f, 43f, 0.5f, mats);
            // Elevated spring ledges
            BuildFloatingLedge(geo.transform, "Spring_Ledge1", 23f, 29f, 2.6f, mats);
            BuildFloatingLedge(geo.transform, "Spring_NoteLedge", 33f, 39f, 1.5f, mats);

            // Chime Gorge (X = 43..72): wide gap crossed by Arpeggio Bounce Bells!
            BuildGroundedSlab(geo.transform, "Gorge_MidIsland", 53f, 59f, 2.5f, mats);
            BuildFloatingLedge(geo.transform, "Gorge_ArcherLedge", 59.5f, 65f, 3.4f, mats);
            BuildGroundedSlab(geo.transform, "Gorge_EastLanding", 66f, 73f, 1.8f, mats);

            // Lantern Terrace (X = 73..96)
            BuildGroundedSlab(geo.transform, "LanternTerrace_Ground", 73f, 96f, 0.5f, mats);
            BuildFloatingLedge(geo.transform, "Lantern_HighLedge", 89f, 95f, 2.2f, mats);

            // Silent Bridge (X = 96..113)
            BuildGroundedSlab(geo.transform, "SilentBridge_Ground", 96f, 113f, 0.5f, mats);
            BuildFloatingLedge(geo.transform, "SilentBridge_HighLedge", 104f, 110f, 3.2f, mats);

            // Boss Sanctum (X = 113..148)
            BuildGroundedSlab(geo.transform, "BossSanctum_Arena", 113f, 148f, 0.5f, mats);

            // Boundary Walls (left & right invisible clips)
            BuildInvisibleWall(geo.transform, "LeftBound", new Vector3(-8.5f, 5f, 0f));
            BuildInvisibleWall(geo.transform, "RightBound", new Vector3(147.5f, 5f, 0f));

            // Zone Triggers for Ori Map Fog-of-War & Atmosphere
            BuildZoneTrigger(root, "Zone_Courtyard", new Vector3(3f, 4f, 0f), new Vector3(22f, 12f, 6f), SanctuaryZone.Courtyard);
            BuildZoneTrigger(root, "Zone_SpringGarden", new Vector3(29f, 4f, 0f), new Vector3(28f, 14f, 6f), SanctuaryZone.SpringGarden);
            BuildZoneTrigger(root, "Zone_ChimeGorge", new Vector3(57f, 4f, 0f), new Vector3(28f, 16f, 6f), SanctuaryZone.ChimeGorge);
            BuildZoneTrigger(root, "Zone_LanternTerrace", new Vector3(84f, 4f, 0f), new Vector3(23f, 14f, 6f), SanctuaryZone.LanternTerrace);
            BuildZoneTrigger(root, "Zone_SilentBridge", new Vector3(104f, 4f, 0f), new Vector3(16f, 14f, 6f), SanctuaryZone.SilentBridge);
            BuildZoneTrigger(root, "Zone_BossSanctum", new Vector3(130f, 5f, 0f), new Vector3(34f, 16f, 6f), SanctuaryZone.BossSanctum);
        }

        private static void BuildGroundedSlab(Transform parent, string name, float x0, float x1, float topY, Dictionary<string, Material> mats)
        {
            float w = x1 - x0;
            float cx = (x0 + x1) * 0.5f;
            var slab = new GameObject(name);
            slab.transform.SetParent(parent);

            // Dark deep cliff mass underneath (recedes into shadow cleanly)
            var baseCol = Prim(PrimitiveType.Cube, slab.transform, new Vector3(cx, topY - 4.2f, 0f), new Vector3(w, 7.8f, 4.6f), mats["GroundDark"], true);
            // Crisp top mossy stone walking surface (collider on top!)
            var top = Prim(PrimitiveType.Cube, slab.transform, new Vector3(cx, topY - 0.25f, 0f), new Vector3(w + 0.2f, 0.50f, 5.0f), mats["MossTop"], true);
            // Subtle sunlit cobblestone runner along center
            Prim(PrimitiveType.Cube, slab.transform, new Vector3(cx, topY - 0.02f, 0f), new Vector3(w - 0.3f, 0.08f, 2.2f), mats["StonePath"], false);
        }

        private static void BuildFloatingLedge(Transform parent, string name, float x0, float x1, float topY, Dictionary<string, Material> mats)
        {
            float w = x1 - x0;
            float cx = (x0 + x1) * 0.5f;
            var ledge = new GameObject(name);
            ledge.transform.SetParent(parent);
            Prim(PrimitiveType.Cube, ledge.transform, new Vector3(cx, topY - 0.42f, 0f), new Vector3(w, 0.65f, 3.6f), mats["GroundDark"], true);
            Prim(PrimitiveType.Cube, ledge.transform, new Vector3(cx, topY - 0.12f, 0f), new Vector3(w + 0.16f, 0.24f, 3.9f), mats["MossTop"], true);
        }

        private static void BuildInvisibleWall(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(1f, 22f, 6f);
        }

        private static void BuildZoneTrigger(Transform parent, string name, Vector3 pos, Vector3 size, SanctuaryZone z)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            go.AddComponent<ZoneTrigger>().Configure(z);
        }

        // ==================== CHIME BOUNCE BELLS, NOTES, SHRINES, GATE, ALTAR ====================
        private static void BuildChimeBounceChain(Transform parent, Mesh bellMesh, Dictionary<string, Material> mats)
        {
            var root = new GameObject("ChimeBounceBells");
            root.transform.SetParent(parent);

            // Gorge Arpeggio Bounce Chain (Do -> Mi -> Sol -> Si!)
            Vector3[] positions =
            {
                new Vector3(45.5f, 3.2f, 0f),
                new Vector3(49.5f, 4.5f, 0f),
                new Vector3(61.0f, 4.9f, 0f),
                new Vector3(101.5f, 3.0f, 0f),
            };
            for (int i = 0; i < positions.Length; i++)
            {
                var go = new GameObject($"ChimeBell_{i}");
                go.transform.SetParent(root.transform);
                go.transform.position = positions[i];
                var sc = go.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 2.0f;

                var body = new GameObject("BellBody");
                body.transform.SetParent(go.transform);
                body.transform.localPosition = Vector3.zero;
                body.transform.localScale = Vector3.one * 1.15f;
                body.AddComponent<MeshFilter>().sharedMesh = bellMesh;
                var mr = body.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats["ChimeBell"];

                // Soft glowing halo sphere
                var halo = Prim(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * 1.25f, mats["GlowCyan"], false);
                halo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var haloMat = new Material(mats["GlowCyan"]);
                if (haloMat.HasProperty("_BaseColor")) haloMat.SetColor("_BaseColor", new Color(1f, 0.88f, 0.42f, 0.25f));
                halo.GetComponent<MeshRenderer>().material = haloMat;
                halo.transform.localScale = Vector3.one * 0.35f;

                var lObj = new GameObject("BellLight");
                lObj.transform.SetParent(go.transform);
                var l = lObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.86f, 0.42f);
                l.range = 6f;
                l.intensity = 2.0f;

                go.AddComponent<ChimeBounceBell>().Configure(i, mr, halo.transform);
            }
        }

        private static ResonanceBellTarget BuildResonanceBellTarget(Transform parent, Vector3 pos, Mesh bellMesh, NoteId pitch, Dictionary<string, Material> mats)
        {
            var go = new GameObject("ResonanceBellTarget");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 1.4f;

            var vis = new GameObject("BellMesh");
            vis.transform.SetParent(go.transform);
            vis.transform.localScale = Vector3.one * 1.8f;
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
            var sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 2.2f;

            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.35f, 1.1f), mats["StonePath"], false);
            var crys = new GameObject("Crystal");
            crys.transform.SetParent(go.transform);
            crys.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            crys.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            var mr = crys.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mats["ShrineCyan"];

            var l = new GameObject("ShrineLight").AddComponent<Light>();
            l.transform.SetParent(go.transform);
            l.transform.localPosition = new Vector3(0f, 1.6f, -0.5f);
            l.type = LightType.Point;
            l.color = new Color(0.35f, 0.92f, 1f);
            l.range = 7f;
            l.intensity = 2.6f;

            go.AddComponent<AbilityShrine>().Configure(ability, prompt, mr);
        }

        private static void BuildSacredNote(Transform parent, Vector3 pos, NoteId note, bool sealedStart, ResonanceBellTarget bell, Dictionary<string, Material> mats)
        {
            var go = new GameObject($"SacredNote_{note}");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var sc = go.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 1.35f;

            // Stylized 3D Golden Eighth Note (note head + stem + flag)
            Prim(PrimitiveType.Sphere, go.transform, new Vector3(-0.18f, -0.25f, 0f), new Vector3(0.55f, 0.42f, 0.42f), mats["GoldNote"], false);
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0.06f, 0.35f, 0f), new Vector3(0.11f, 0.62f, 0.11f), mats["GoldNote"], false);
            var flag = Prim(PrimitiveType.Cube, go.transform, new Vector3(0.30f, 0.78f, 0f), new Vector3(0.48f, 0.16f, 0.14f), mats["GoldNote"], false);
            flag.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);

            var l = new GameObject("NoteLight").AddComponent<Light>();
            l.transform.SetParent(go.transform);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.85f, 0.35f);
            l.range = 6.5f;
            l.intensity = 2.4f;

            GameObject seal = null;
            if (sealedStart)
            {
                seal = Prim(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * 2.1f, mats["VioletBarrier"], false);
            }

            go.AddComponent<SacredNotePickup>().Configure(note, sealedStart, seal, bell);
        }

        private static SanctumGate BuildSanctumGate(Transform parent, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = new GameObject("SanctumGate");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            // Towering stone & crimson sanctuary gate
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 3.2f, -1.8f), new Vector3(0.55f, 3.2f, 0.55f), mats["StonePath"], false);
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 3.2f, 1.8f), new Vector3(0.55f, 3.2f, 0.55f), mats["StonePath"], false);
            Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 6.4f, 0f), new Vector3(1.1f, 0.65f, 5.4f), mats["ToriiRed"], false);

            var barrier = Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 3.1f, 0f), new Vector3(0.45f, 6.2f, 4.2f), mats["VioletBarrier"], true);

            var gems = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                var g = Prim(PrimitiveType.Sphere, go.transform, new Vector3(-0.6f, 2.2f + i * 0.9f, -1.6f), Vector3.one * 0.34f, mats["GoldNote"], false);
                gems[i] = g.GetComponent<MeshRenderer>();
            }

            var comp = go.AddComponent<SanctumGate>();
            comp.Configure(barrier, gems);
            return comp;
        }

        private static ResonanceAltar BuildResonanceAltar(Transform parent, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = new GameObject("ResonanceAltar");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(7.5f, 4f, 5f);
            bc.center = new Vector3(0f, 2f, 0f);

            Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.25f, 0f), new Vector3(6.8f, 0.5f, 3.2f), mats["StonePath"], false);
            var peds = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                float px = -2.25f + i * 1.5f;
                var p = Prim(PrimitiveType.Cylinder, go.transform, new Vector3(px, 0.9f + i * 0.14f, 0.6f), new Vector3(0.55f, 0.65f + i * 0.14f, 0.55f), mats["StonePath"], false);
                var orb = Prim(PrimitiveType.Sphere, p.transform, new Vector3(0f, 1.25f, 0f), Vector3.one * 0.65f, mats["GoldNote"], false);
                peds[i] = orb.GetComponent<MeshRenderer>();
            }

            var comp = go.AddComponent<ResonanceAltar>();
            comp.Configure(peds);
            return comp;
        }

        // ==================== SAMURAI CAT HERO (STRAW HAT + CLOAK + WOVEN BACKPACK SACK!) ====================
        private static SamuraiCatController BuildSamuraiCat(Vector3 spawnPos, Mesh hatMesh, Mesh slashMesh, Dictionary<string, Material> mats)
        {
            var go = new GameObject("PlayerSamuraiCat") { tag = "Player" };
            go.transform.position = spawnPos;

            var cc = go.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.82f, 0f);
            cc.radius = 0.42f;
            cc.height = 1.62f;

            var vis = new GameObject("Visuals").transform;
            vis.SetParent(go.transform, false);
            vis.localPosition = Vector3.zero;

            // Kimono Torso & Legs
            Prim(PrimitiveType.Capsule, vis, new Vector3(0f, 0.66f, 0f), new Vector3(0.52f, 0.42f, 0.46f), mats["CatKimono"], false);
            Prim(PrimitiveType.Capsule, vis, new Vector3(-0.15f, 0.24f, 0f), new Vector3(0.18f, 0.24f, 0.18f), mats["CatFur"], false);
            Prim(PrimitiveType.Capsule, vis, new Vector3(0.15f, 0.24f, 0f), new Vector3(0.18f, 0.24f, 0.18f), mats["CatFur"], false);

            // Tabby Cat Head + Snout + Glowing Amber Eyes + Ears
            Prim(PrimitiveType.Sphere, vis, new Vector3(0f, 1.22f, 0.04f), new Vector3(0.52f, 0.46f, 0.50f), mats["CatFur"], false);
            Prim(PrimitiveType.Sphere, vis, new Vector3(-0.12f, 1.25f, 0.25f), Vector3.one * 0.09f, mats["EyeAmber"], false);
            Prim(PrimitiveType.Sphere, vis, new Vector3(0.12f, 1.25f, 0.25f), Vector3.one * 0.09f, mats["EyeAmber"], false);

            // Conical Woven Straw Hat (Kasa) + Ears poking through!
            var hatPivot = new GameObject("StrawHatPivot").transform;
            hatPivot.SetParent(vis, false);
            hatPivot.localPosition = new Vector3(0f, 1.44f, 0.02f);
            var hatObj = new GameObject("StrawHat");
            hatObj.transform.SetParent(hatPivot, false);
            hatObj.transform.localPosition = Vector3.zero;
            hatObj.transform.localScale = Vector3.one * 0.96f;
            hatObj.AddComponent<MeshFilter>().sharedMesh = hatMesh;
            hatObj.AddComponent<MeshRenderer>().sharedMaterial = mats["StrawHat"];
            // Cat ears poking cleanly above straw hat
            var earL = Prim(PrimitiveType.Cube, hatPivot, new Vector3(-0.20f, 0.22f, 0.05f), new Vector3(0.13f, 0.24f, 0.10f), mats["CatFur"], false);
            earL.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
            var earR = Prim(PrimitiveType.Cube, hatPivot, new Vector3(0.20f, 0.22f, 0.05f), new Vector3(0.13f, 0.24f, 0.10f), mats["CatFur"], false);
            earR.transform.localRotation = Quaternion.Euler(0f, 0f, -16f);

            // Crimson Samurai Scarf
            Prim(PrimitiveType.Cylinder, vis, new Vector3(0f, 0.98f, 0.02f), new Vector3(0.46f, 0.12f, 0.46f), mats["CatScarf"], false);
            var scarfPivot = new GameObject("ScarfPivot").transform;
            scarfPivot.SetParent(vis);
            scarfPivot.localPosition = new Vector3(0f, 0.96f, -0.22f);
            Prim(PrimitiveType.Cube, scarfPivot, new Vector3(0f, -0.24f, -0.18f), new Vector3(0.24f, 0.50f, 0.06f), mats["CatScarf"], false);

            // Indigo Tattered Cloak
            var cloakPivot = new GameObject("CloakPivot").transform;
            cloakPivot.SetParent(vis);
            cloakPivot.localPosition = new Vector3(0f, 0.92f, -0.16f);
            Prim(PrimitiveType.Cube, cloakPivot, new Vector3(0f, -0.34f, -0.14f), new Vector3(0.58f, 0.64f, 0.08f), mats["CatCloak"], false);

            // WOVEN BACKPACK SACK (Torba / Çuval) on the Cat's Back — stores the 4 Sacred Notes!
            var sackPivot = new GameObject("BackpackSackPivot").transform;
            sackPivot.SetParent(vis);
            sackPivot.localPosition = new Vector3(0f, 0.86f, -0.34f);
            var sackBody = Prim(PrimitiveType.Capsule, sackPivot, new Vector3(0f, -0.04f, 0f), new Vector3(0.42f, 0.34f, 0.34f), mats["WovenSack"], false);
            // Rolled straw mat on top of the sack (matching Image 2!)
            var sackRoll = Prim(PrimitiveType.Cylinder, sackPivot, new Vector3(0f, 0.26f, 0.02f), new Vector3(0.18f, 0.28f, 0.18f), mats["StrawHat"], false);
            sackRoll.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Tabby Tail
            var tailPivot = new GameObject("TailPivot").transform;
            tailPivot.SetParent(vis);
            tailPivot.localPosition = new Vector3(0f, 0.42f, -0.24f);
            Prim(PrimitiveType.Capsule, tailPivot, new Vector3(0f, 0f, -0.28f), new Vector3(0.11f, 0.34f, 0.11f), mats["CatFur"], false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Katana + Bamboo Chime Staff
            var katanaPivot = new GameObject("KatanaPivot").transform;
            katanaPivot.SetParent(vis);
            katanaPivot.localPosition = new Vector3(0.32f, 0.72f, 0.15f);
            Prim(PrimitiveType.Cube, katanaPivot, new Vector3(0f, 0.46f, 0.25f), new Vector3(0.05f, 1.05f, 0.09f), mats["KatanaBlade"], false);
            Prim(PrimitiveType.Cylinder, vis, new Vector3(-0.34f, 0.78f, 0.18f), new Vector3(0.06f, 0.82f, 0.06f), mats["StrawHat"], false);

            // Soft Ori Hero Glow Light & Luminous Flow Trail!
            var heroLight = new GameObject("HeroAuraLight").AddComponent<Light>();
            heroLight.transform.SetParent(go.transform);
            heroLight.transform.localPosition = new Vector3(0f, 1.15f, -1.2f);
            heroLight.type = LightType.Point;
            heroLight.color = new Color(1f, 0.92f, 0.80f);
            heroLight.range = 7.5f;
            heroLight.intensity = 1.9f;

            var trailObj = new GameObject("FlowTrail");
            trailObj.transform.SetParent(go.transform);
            trailObj.transform.localPosition = new Vector3(0f, 0.85f, -0.1f);
            var tr = trailObj.AddComponent<TrailRenderer>();
            tr.time = 0.24f;
            tr.startWidth = 0.22f;
            tr.endWidth = 0.01f;
            tr.sharedMaterial = mats["GlowCyan"];
            tr.shadowCastingMode = ShadowCastingMode.Off;

            var anim = go.AddComponent<SamuraiCatAnimator>();
            anim.Configure(vis, hatPivot, cloakPivot, scarfPivot, tailPivot, katanaPivot, sackPivot);

            var ctrl = go.AddComponent<SamuraiCatController>();
            ctrl.ConfigureLinks(sackPivot, sackBody.GetComponent<MeshRenderer>(), anim, slashMesh, mats["GlowCyan"]);
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // Face East (+X) cleanly after rigging children!
            return ctrl;
        }

        // ==================== JAPANESE BEAST-WARRIOR ENEMIES & BOSS ====================
        private static void BuildBeastEnemy(Transform parent, Vector3 pos, EnemyArchetype type, Dictionary<string, Material> mats)
        {
            var go = new GameObject($"Enemy_{type}");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var cc = go.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.radius = type == EnemyArchetype.BoarBrute ? 0.68f : 0.48f;
            cc.height = type == EnemyArchetype.BoarBrute ? 2.2f : 1.8f;

            var rends = new List<Renderer>();
            GameObject shieldVis = null;

            if (type == EnemyArchetype.LynxRonin)
            {
                rends.Add(Prim(PrimitiveType.Capsule, go.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.62f, 0.68f, 0.56f), mats["LynxArmor"], false).GetComponent<Renderer>());
                rends.Add(Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.56f, 0.05f), new Vector3(0.52f, 0.48f, 0.50f), mats["CatFur"], false).GetComponent<Renderer>());
                Prim(PrimitiveType.Cube, go.transform, new Vector3(-0.22f, 1.84f, 0f), new Vector3(0.10f, 0.26f, 0.10f), mats["CatFur"], false);
                Prim(PrimitiveType.Cube, go.transform, new Vector3(0.22f, 1.84f, 0f), new Vector3(0.10f, 0.26f, 0.10f), mats["CatFur"], false);
                Prim(PrimitiveType.Cube, go.transform, new Vector3(0.42f, 1.05f, 0.45f), new Vector3(0.06f, 1.25f, 0.08f), mats["KatanaBlade"], false)
                    .transform.localRotation = Quaternion.Euler(40f, 0f, 0f);
            }
            else if (type == EnemyArchetype.WolfArcher)
            {
                rends.Add(Prim(PrimitiveType.Capsule, go.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.56f, 0.62f, 0.50f), mats["WolfHood"], false).GetComponent<Renderer>());
                rends.Add(Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.38f, 0.06f), new Vector3(0.50f, 0.46f, 0.56f), mats["WolfHood"], false).GetComponent<Renderer>());
                // Pointed wolf ears, glowing eyes, hooded cloak, and curved bow
                Prim(PrimitiveType.Cube, go.transform, new Vector3(-0.18f, 1.66f, 0.02f), new Vector3(0.11f, 0.22f, 0.10f), mats["WolfHood"], false);
                Prim(PrimitiveType.Cube, go.transform, new Vector3(0.18f, 1.66f, 0.02f), new Vector3(0.11f, 0.22f, 0.10f), mats["WolfHood"], false);
                Prim(PrimitiveType.Sphere, go.transform, new Vector3(-0.11f, 1.40f, 0.28f), Vector3.one * 0.08f, mats["EyeAmber"], false);
                Prim(PrimitiveType.Sphere, go.transform, new Vector3(0.11f, 1.40f, 0.28f), Vector3.one * 0.08f, mats["EyeAmber"], false);
                Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.85f, -0.26f), new Vector3(0.58f, 0.90f, 0.10f), mats["Bark"], false);
                Prim(PrimitiveType.Cube, go.transform, new Vector3(0.18f, 0.96f, 0.52f), new Vector3(0.08f, 1.35f, 0.12f), mats["StrawHat"], false);
            }
            else if (type == EnemyArchetype.BoarBrute)
            {
                rends.Add(Prim(PrimitiveType.Capsule, go.transform, new Vector3(0f, 1.02f, 0f), new Vector3(0.95f, 0.85f, 0.85f), mats["BoarIron"], false).GetComponent<Renderer>());
                rends.Add(Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.82f, 0.12f), new Vector3(0.68f, 0.58f, 0.66f), mats["Bark"], false).GetComponent<Renderer>());
                // Ivory tusks & Battle Axe
                Prim(PrimitiveType.Cube, go.transform, new Vector3(-0.22f, 1.66f, 0.44f), new Vector3(0.08f, 0.26f, 0.08f), mats["StrawHat"], false);
                Prim(PrimitiveType.Cube, go.transform, new Vector3(0.22f, 1.66f, 0.44f), new Vector3(0.08f, 0.26f, 0.08f), mats["StrawHat"], false);
                Prim(PrimitiveType.Cube, go.transform, new Vector3(0.60f, 1.25f, 0.40f), new Vector3(0.12f, 1.70f, 0.48f), mats["BoarIron"], false);
                shieldVis = Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.05f, 0.72f), new Vector3(1.15f, 1.55f, 0.14f), mats["VioletBarrier"], false);
            }
            else // FerretNinja
            {
                rends.Add(Prim(PrimitiveType.Capsule, go.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.46f, 0.52f, 0.44f), mats["NinjaBlack"], false).GetComponent<Renderer>());
                rends.Add(Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.26f, 0.06f), new Vector3(0.42f, 0.38f, 0.44f), mats["NinjaBlack"], false).GetComponent<Renderer>());
                Prim(PrimitiveType.Sphere, go.transform, new Vector3(-0.10f, 1.28f, 0.25f), Vector3.one * 0.08f, mats["EyeAmber"], false);
                Prim(PrimitiveType.Sphere, go.transform, new Vector3(0.10f, 1.28f, 0.25f), Vector3.one * 0.08f, mats["EyeAmber"], false);
                Prim(PrimitiveType.Cube, go.transform, new Vector3(0.34f, 0.74f, 0.32f), new Vector3(0.06f, 0.45f, 0.06f), mats["KatanaBlade"], false);
            }

            // Minimal World HP Bar (hidden cleanly until damaged!)
            var barRoot = new GameObject("HpBar");
            barRoot.transform.SetParent(go.transform);
            barRoot.transform.localPosition = new Vector3(0f, type == EnemyArchetype.BoarBrute ? 2.55f : 2.15f, 0f);
            Prim(PrimitiveType.Cube, barRoot.transform, Vector3.zero, new Vector3(1.1f, 0.10f, 0.05f), mats["HpBg"], false);
            var fill = Prim(PrimitiveType.Cube, barRoot.transform, new Vector3(0f, 0f, -0.02f), new Vector3(1.06f, 0.07f, 0.05f), mats["HpRed"], false);
            barRoot.SetActive(false);

            go.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // Face West toward approaching Samurai Cat!
            go.AddComponent<BeastEnemyController>().Configure(type, rends.ToArray(), shieldVis, barRoot, fill.transform);
        }

        private static WarlordBossController BuildWarlordBoss(Transform parent, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = new GameObject("Boss_ShogunKurokiba");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var cc = go.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 1.65f, 0f);
            cc.radius = 1.0f;
            cc.height = 3.3f;

            var rends = new List<Renderer>();
            rends.Add(Prim(PrimitiveType.Capsule, go.transform, new Vector3(0f, 1.45f, 0f), new Vector3(1.35f, 1.25f, 1.10f), mats["BossArmor"], false).GetComponent<Renderer>());
            rends.Add(Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 2.75f, 0.12f), new Vector3(0.84f, 0.78f, 0.84f), mats["BossArmor"], false).GetComponent<Renderer>());
            // Broad Samurai Shoulder Pauldrons, Waist Skirt & Flowing Dark Cape
            var paulL = Prim(PrimitiveType.Cube, go.transform, new Vector3(-0.88f, 2.18f, 0f), new Vector3(0.55f, 0.48f, 0.95f), mats["BossArmor"], false);
            paulL.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            var paulR = Prim(PrimitiveType.Cube, go.transform, new Vector3(0.88f, 2.18f, 0f), new Vector3(0.55f, 0.48f, 0.95f), mats["BossArmor"], false);
            paulR.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            var cape = Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 1.35f, -0.68f), new Vector3(1.55f, 2.15f, 0.14f), mats["LynxArmor"], false);
            cape.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            Prim(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.75f, 0f), new Vector3(1.50f, 0.55f, 1.18f), mats["BossArmor"], false);
            // Samurai Kabuto Rim & Golden Horns
            Prim(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 2.98f, 0.08f), new Vector3(1.08f, 0.09f, 1.08f), mats["BossArmor"], false);
            var hL = Prim(PrimitiveType.Cube, go.transform, new Vector3(-0.42f, 3.42f, 0.18f), new Vector3(0.12f, 0.72f, 0.10f), mats["GoldNote"], false);
            hL.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            var hR = Prim(PrimitiveType.Cube, go.transform, new Vector3(0.42f, 3.42f, 0.18f), new Vector3(0.12f, 0.72f, 0.10f), mats["GoldNote"], false);
            hR.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
            // Glowing Violet Eyes & Giant Odachi Blade
            Prim(PrimitiveType.Sphere, go.transform, new Vector3(-0.18f, 2.80f, 0.46f), Vector3.one * 0.13f, mats["EyeViolet"], false);
            Prim(PrimitiveType.Sphere, go.transform, new Vector3(0.18f, 2.80f, 0.46f), Vector3.one * 0.13f, mats["EyeViolet"], false);
            var blade = Prim(PrimitiveType.Cube, go.transform, new Vector3(0.88f, 1.75f, 0.75f), new Vector3(0.10f, 2.65f, 0.16f), mats["KatanaBlade"], false);
            blade.transform.localRotation = Quaternion.Euler(38f, 0f, -12f);

            var shield = Prim(PrimitiveType.Sphere, go.transform, new Vector3(0f, 1.65f, 0f), Vector3.one * 3.3f, mats["VioletBarrier"], false);
            shield.SetActive(false); // Only activates during Boss Silence Guard attack!

            go.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // Face West toward approaching Samurai Cat!
            var comp = go.AddComponent<WarlordBossController>();
            comp.Configure(rends.ToArray(), shield, 114f, 136f);
            return comp;
        }

        // ==================== COMPLETE ZERO-CLUTTER UI + ORI MAP + LAYERED MANGA CUTSCENES ====================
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

            // --- 1. ZERO-CLUTTER ORI HUD ---
            var hudRoot = MakeRect("OriHudRoot", canvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();
            var hud = hudRoot.gameObject.AddComponent<OriHudUI>();

            // Top-Left: ONLY 4 tiny floating golden musical notes (pack tracker) + tiny [M] Map hint — NO BOXES!
            var sackNotes = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var n = MakeImage($"PackNote_{i}", hudRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f + i * 38f, -46f), new Vector2(30f, 34f), Color.white);
                sackNotes[i] = n;
            }
            var mapTag = MakeText("MapHintTag", hudRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(124f, -84f), new Vector2(180f, 26f), "[M] Sanctuary Map", font, 16, TextAnchor.MiddleLeft, new Color(0.92f, 0.90f, 0.96f, 0.65f));
            AddSoftShadow(mapTag.gameObject);

            // Bottom-Center: Floating Borderless Ori Orbs + Diamond Ability Cluster!
            var lifeOrbs = new Image[5];
            var energyOrbs = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                float lx = -126f - i * 34f;
                float ly = 54f + i * 5f; // Gentle Ori upward curve!
                lifeOrbs[i] = MakeImage($"LifeOrb_{i}", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(lx, ly), new Vector2(28f, 28f), Color.white);

                float rx = 126f + i * 34f;
                float ry = 54f + i * 5f;
                energyOrbs[i] = MakeImage($"EnergyOrb_{i}", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(rx, ry), new Vector2(28f, 28f), Color.white);
            }

            // Sleek Ori Diamond of 4 circular ability icons (center bottom)
            Vector2[] slotPos =
            {
                new Vector2(-46f, 58f), // Spirit Slash (Left)
                new Vector2(0f, 94f),   // Wind Dash (Top)
                new Vector2(46f, 58f),  // Spirit Arc (Right)
                new Vector2(0f, 34f),   // Chord Smash (Bottom)
            };
            var rings = new Image[4];
            var glyphs = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                rings[i] = MakeImage($"SkillRing_{i}", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), slotPos[i], new Vector2(52f, 52f), Color.white);
                glyphs[i] = MakeImage($"SkillGlyph_{i}", rings[i].transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f), Color.white);
            }

            // Boss Bar (Top-Center, sleek borderless strip — hidden until Boss active)
            var bossRoot = MakeRect("BossBarRoot", hudRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(520f, 54f)).gameObject;
            var bossName = MakeText("BossName", bossRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(500f, 28f), "Shogun Kurokiba", font, 20, TextAnchor.MiddleCenter, new Color(0.96f, 0.88f, 1f));
            AddSoftShadow(bossName.gameObject);
            var bossBg = MakeImage("BossHpBg", bossRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(480f, 10f), new Color(0.12f, 0.10f, 0.18f, 0.72f));
            var bossFill = MakeImage("BossHpFill", bossBg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.84f, 0.28f, 0.56f, 0.95f));
            bossFill.type = Image.Type.Filled;
            bossFill.fillMethod = Image.FillMethod.Horizontal;
            var bossShield = MakeText("BossShield", bossRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -8f), new Vector2(480f, 22f), "", font, 14, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.35f));

            // Subtle borderless Prompt & Toast texts
            var promptTxt = MakeText("PromptText", hudRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(760f, 34f), "", font, 19, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.86f));
            AddSoftShadow(promptTxt.gameObject);
            var toastTxt = MakeText("ToastText", hudRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(880f, 36f), "", font, 20, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.72f));
            AddSoftShadow(toastTxt.gameObject);

            hud.Bind(hudGroup, lifeOrbs, energyOrbs, rings, glyphs, sackNotes, bossRoot, bossName, bossFill, bossShield, promptTxt, toastTxt);

            // --- 2. ORI-STYLE TRANSLUCENT SANCTUARY WORLD MAP ([M] / [Tab]) ---
            var mapUi = BuildOriWorldMap(canvasObj.transform, font);

            // --- 3. 3D LAYERED ANIMATED MANGA STORY CUTSCENE PLAYER ---
            var cutscene = BuildLayeredMangaCutscene(canvasObj.transform, font);

            // --- 4. CLEAN TRANSLUCENT TITLE & VICTORY OVERLAY ---
            var title = BuildTitleAndVictory(canvasObj.transform, font);

            return (hud, mapUi, cutscene, title);
        }

        private static OriWorldMapUI BuildOriWorldMap(Transform canvasT, Font font)
        {
            var mapObj = MakeImage("OriWorldMapRoot", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.09f, 0.15f, 0.88f)).gameObject;
            var mapUi = mapObj.AddComponent<OriWorldMapUI>();

            var header = MakeText("MapTitle", mapObj.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(700f, 44f), "CHERRY-BLOSSOM SANCTUARY", font, 28, TextAnchor.MiddleCenter, new Color(0.68f, 0.94f, 1f));
            AddSoftShadow(header.gameObject);

            var content = MakeRect("MapContent", mapObj.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 420f));

            // Glowing connecting sanctuary path line
            MakeImage("PathLine", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 6f), new Color(0.32f, 0.78f, 0.88f, 0.45f));

            // 6 Connected Sanctuary Chambers
            string[] zoneNames = { "Courtyard", "Spring Garden", "Chime Gorge", "Lantern Terrace", "Silent Bridge", "Boss Sanctum" };
            Vector2[] zonePos =
            {
                new Vector2(-430f, -8f),
                new Vector2(-265f, 12f),
                new Vector2(-85f, 32f),
                new Vector2(95f, -4f),
                new Vector2(260f, 18f),
                new Vector2(425f, 6f),
            };
            Vector2[] zoneSizes =
            {
                new Vector2(130f, 64f),
                new Vector2(160f, 76f),
                new Vector2(168f, 94f),
                new Vector2(150f, 72f),
                new Vector2(135f, 66f),
                new Vector2(175f, 92f),
            };
            var zoneImgs = new Image[6];
            for (int i = 0; i < 6; i++)
            {
                zoneImgs[i] = MakeImage($"MapZone_{i}", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), zonePos[i], zoneSizes[i], new Color(0.22f, 0.62f, 0.72f, 0.75f));
                MakeText($"Label_{i}", zoneImgs[i].transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -20f), new Vector2(160f, 24f), zoneNames[i], font, 14, TextAnchor.MiddleCenter, new Color(0.82f, 0.94f, 1f, 0.85f));
            }

            // 4 Sacred Note Markers & 3 Shrine Markers
            Vector2[] notePos = { new Vector2(-220f, 36f), new Vector2(-30f, 52f), new Vector2(135f, 24f), new Vector2(280f, 44f) };
            var noteImgs = new Image[4];
            for (int i = 0; i < 4; i++)
                noteImgs[i] = MakeImage($"MapNote_{i}", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), notePos[i], new Vector2(28f, 30f), new Color(1f, 0.85f, 0.30f));

            Vector2[] shrinePos = { new Vector2(-290f, -12f), new Vector2(-110f, 10f), new Vector2(70f, -18f) };
            var shrineImgs = new Image[3];
            for (int i = 0; i < 3; i++)
                shrineImgs[i] = MakeImage($"MapShrine_{i}", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), shrinePos[i], new Vector2(22f, 22f), new Color(0.45f, 0.96f, 1f));

            // Live Samurai Cat Marker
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

            // 3D Tilted White-Bordered Manga Frame Container with Mask
            var frame3D = MakeImage("MangaFrame3D", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 34f), new Vector2(1380f, 750f), new Color(0.98f, 0.96f, 0.92f, 1f)).rectTransform;
            var innerMask = MakeImage("PanelMask", frame3D, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-22f, -22f), Color.black);
            innerMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var artObj = new GameObject("PanelArtwork");
            artObj.transform.SetParent(innerMask.transform, false);
            var artImg = artObj.AddComponent<RawImage>();
            var artRt = artImg.rectTransform;
            artRt.anchorMin = Vector2.zero;
            artRt.anchorMax = Vector2.one;
            artRt.offsetMin = Vector2.zero;
            artRt.offsetMax = Vector2.zero;

            // Foreground Drifting Sakura Petals Layer (14 petals moving in fast parallax over the frame!)
            var petals = new RectTransform[14];
            for (int i = 0; i < petals.Length; i++)
            {
                var p = MakeImage($"StoryPetal_{i}", rootImg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(Random.Range(-920f, 920f), Random.Range(-500f, 500f)),
                    new Vector2(Random.Range(14f, 26f), Random.Range(20f, 34f)),
                    new Color(1f, 0.80f, 0.88f, Random.Range(0.45f, 0.82f)));
                petals[i] = p.rectTransform;
            }

            // Stylized Manga Dialogue / Caption Strip at Bottom
            var capBg = MakeImage("MangaCaptionBox", rootImg.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(1260f, 118f), new Color(0.08f, 0.07f, 0.12f, 0.90f));
            var speaker = MakeText("SpeakerTag", capBg.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(180f, -20f), new Vector2(320f, 28f), "NARRATOR", font, 16, TextAnchor.MiddleLeft, new Color(1f, 0.84f, 0.42f));
            var caption = MakeText("CaptionText", capBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1180f, 74f), "", font, 22, TextAnchor.MiddleLeft, new Color(0.97f, 0.96f, 0.94f));
            var hint = MakeText("ContinueHint", rootImg.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(820f, 28f), "[SPACE / CLICK] CONTINUE", font, 15, TextAnchor.MiddleCenter, new Color(0.84f, 0.82f, 0.90f, 0.72f));

            // Load our 5 generated watercolor manga panels!
            var t1 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_01_Sanctuary.jpg");
            var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_02_SilenceRaid.jpg");
            var t3 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_03_CatVow.jpg");
            var t4 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_04_BossStandoff.jpg");
            var t5 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Story/Story_05_HarmonyRestored.jpg");

            var intro = new[]
            {
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t1, speakerTag = "THE SINGING VALLEY",
                    caption = "For generations, the Great Sakura Tree sang across the valley—four sacred notes woven into wind, petals, and lantern light.",
                    panStart = new Vector2(-24f, -6f), panEnd = new Vector2(24f, 8f), zoomStart = 1.06f, zoomEnd = 1.15f, tiltDegrees = 2.6f
                },
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t2, speakerTag = "THE RAID OF SILENCE",
                    caption = "Until Shogun Kurokiba and his armored beast clan tore the four notes from the tree—leaving every shrine pale and silent.",
                    panStart = new Vector2(26f, 6f), panEnd = new Vector2(-22f, -6f), zoomStart = 1.12f, zoomEnd = 1.05f, tiltDegrees = 3.0f
                },
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t3, speakerTag = "KURO-NEKO — WANDERING SAMURAI",
                    caption = "With an empty woven pack on his back and steel at his side, one lone samurai cat sets out to gather the lost melody.",
                    panStart = new Vector2(-18f, -4f), panEnd = new Vector2(20f, 6f), zoomStart = 1.05f, zoomEnd = 1.14f, tiltDegrees = 2.4f
                }
            };

            var preBoss = new[]
            {
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t4, speakerTag = "SANCTUM GATE — FINAL STANDOFF",
                    caption = "All four sacred notes hum softly inside Kuro-Neko's pack. Beyond the moonlit torii stands Shogun Kurokiba—blade drawn against the song.",
                    panStart = new Vector2(-22f, 0f), panEnd = new Vector2(22f, 4f), zoomStart = 1.06f, zoomEnd = 1.15f, tiltDegrees = 2.8f
                }
            };

            var victory = new[]
            {
                new LayeredMangaCutsceneUI.MangaPanelData
                {
                    artwork = t5, speakerTag = "ARPEGGIO RESTORED",
                    caption = "Do, Mi, Sol, Si—the four notes rise from the woven pack into the dawn sky. The Great Sakura Tree blooms once more.",
                    panStart = new Vector2(0f, -14f), panEnd = new Vector2(0f, 14f), zoomStart = 1.05f, zoomEnd = 1.14f, tiltDegrees = 2.0f
                }
            };

            cutscene.ConfigurePanels(intro, preBoss, victory);
            cutscene.BindUI(rootImg.gameObject, fade, frame3D, artImg, petals, header, speaker, caption, hint);
            return cutscene;
        }

        private static TitleScreenUI BuildTitleAndVictory(Transform canvasT, Font font)
        {
            var titleBg = MakeImage("TitleOverlay", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.04f, 0.10f, 0.56f)).gameObject;
            var ui = canvasT.gameObject.AddComponent<TitleScreenUI>();

            var logo = MakeText("TitleLogo", titleBg.transform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(820f, 110f), "A R P E G G I O", font, 72, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.88f));
            AddSoftShadow(logo.gameObject);
            var sub = MakeText("TitleSub", titleBg.transform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(720f, 36f), "A 2.5D Samurai Cat Musical Adventure", font, 22, TextAnchor.MiddleCenter, new Color(0.95f, 0.78f, 0.86f));
            AddSoftShadow(sub.gameObject);

            var playBtn = MakeButton("BtnPlay", titleBg.transform, new Vector2(0.5f, 0.44f), new Vector2(260f, 54f), "Play Story", font, new Color(0.76f, 0.30f, 0.42f, 0.92f));
            var ctrlBtn = MakeButton("BtnControls", titleBg.transform, new Vector2(0.5f, 0.36f), new Vector2(260f, 46f), "Controls", font, new Color(0.18f, 0.22f, 0.32f, 0.85f));
            var muteBtn = MakeButton("BtnMute", titleBg.transform, new Vector2(0.5f, 0.29f), new Vector2(260f, 44f), "Audio: On", font, new Color(0.18f, 0.22f, 0.32f, 0.85f));

            var ctrlPanel = MakeImage("ControlsModal", titleBg.transform, new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(860f, 115f), new Color(0.08f, 0.09f, 0.15f, 0.88f)).gameObject;
            MakeText("CtrlTxt", ctrlPanel.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -12f),
                "A / D: Move   •   SPACE: Jump / Double Jump / Arpeggio Bounce on Bells   •   M / TAB: Ori World Map\nLMB / J: Katana Combo (+Energy)   •   SHIFT: Wind Dash   •   RMB: Spirit Arc   •   Q: Chord Smash   •   E / 1-4: Interact & Altar",
                font, 17, TextAnchor.MiddleCenter, new Color(0.92f, 0.94f, 0.98f));

            // Victory Overlay (appears after Epilogue Manga Cutscene)
            var vicObj = MakeImage("VictoryOverlay", canvasT, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.05f, 0.10f, 0.78f)).gameObject;
            MakeText("VicTitle", vicObj.transform, new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.60f), Vector2.zero, new Vector2(800f, 80f), "HARMONY RESTORED", font, 56, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.42f));
            MakeText("VicSub", vicObj.transform, new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(720f, 40f), "Thank you for playing Arpeggio — Milestone 2 Prototype", font, 22, TextAnchor.MiddleCenter, Color.white);
            var replayBtn = MakeButton("BtnReplay", vicObj.transform, new Vector2(0.5f, 0.38f), new Vector2(240f, 52f), "Play Again", font, new Color(0.76f, 0.30f, 0.42f, 0.92f));

            ui.Bind(titleBg, ctrlPanel, playBtn, ctrlBtn, muteBtn, muteBtn.GetComponentInChildren<Text>(), vicObj, replayBtn);
            return ui;
        }

        // ==================== UI & PRIMITIVE HELPERS ====================
        private static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        private static Image MakeImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Color col)
        {
            var rt = MakeRect(name, parent, anchorMin, anchorMax, anchoredPos, sizeDelta);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = col;
            return img;
        }

        private static Text MakeText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, string content, Font font, int size, TextAnchor align, Color col)
        {
            var rt = MakeRect(name, parent, anchorMin, anchorMax, anchoredPos, sizeDelta);
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = col;
            txt.text = content;
            return txt;
        }

        private static Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 size, string label, Font font, Color bg)
        {
            var img = MakeImage(name, parent, anchor, anchor, Vector2.zero, size, bg);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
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
