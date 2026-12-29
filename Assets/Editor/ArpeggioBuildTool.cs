using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Arpeggio.Editor
{
    public static class ArpeggioBuildTool
    {
        private static readonly string[] BuildScenes =
        {
            "Assets/Scenes/00_MainMenu.unity",
            "Assets/Scenes/01_MountainSanctuary.unity",
            "Assets/Scenes/02_BossSanctum.unity"
        };

        [MenuItem("Arpeggio/Build Windows Playtest (.exe)")]
        public static void BuildWindowsMenu()
        {
            BuildWindowsInternal(openFolderWhenDone: true);
        }

        public static void BuildWindowsCli()
        {
            BuildWindowsInternal(openFolderWhenDone: false);
        }

        /// <summary>The big valley version goes to its own folder; the Milestone 2 playtest build stays as it was.</summary>
        [MenuItem("Arpeggio/Build Windows Valley (.exe)")]
        public static void BuildValleyMenu() => BuildWindowsInternal(true, "Arpeggio_Valley");

        public static void BuildValleyCli() => BuildWindowsInternal(false, "Arpeggio_Valley");

        private static void BuildWindowsInternal(bool openFolderWhenDone, string folder = "Arpeggio_Playtest")
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string buildDir = Path.Combine(projectRoot, "Build", folder);
            string exePath = Path.Combine(buildDir, "Arpeggio.exe");

            Directory.CreateDirectory(buildDir);

            PlayerSettings.companyName = "SENG216_Group6";
            PlayerSettings.productName = "Arpeggio";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.fullScreenMode = folder == "Arpeggio_Playtest" ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow; PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/UI/AppIcon.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            EditorBuildSettings.scenes = BuildScenes
                .Select(path => new EditorBuildSettingsScene(path, true))
                .ToArray();

            var options = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                string readMe = Path.Combine(projectRoot, "ReadMe.txt"); if (File.Exists(readMe)) File.Copy(readMe, Path.Combine(buildDir, "ReadMe.txt"), true); // the course wants it next to the game as well
                Debug.Log($"[ArpeggioBuildTool] Windows build succeeded: {exePath} ({summary.totalSize / (1024f * 1024f):F1} MB, {summary.totalTime.TotalSeconds:F1}s)");
                if (openFolderWhenDone)
                    EditorUtility.RevealInFinder(exePath);
            }
            else
            {
                string msg = $"[ArpeggioBuildTool] Windows build failed: {summary.result} (Errors: {summary.totalErrors})";
                Debug.LogError(msg);
                if (!openFolderWhenDone)
                    throw new Exception(msg);
            }
        }
    }
}
