using System.IO;
using Awakening.Core.Journey;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Awakening.EditorTools
{
    /// <summary>
    /// Standalone Windows player that runs without Unity: Awakening > Build Windows Player, or from a terminal with
    /// tools/build-windows.ps1 (batch mode, Unity must be closed). Output:
    ///   Builds/Windows/Awakening.exe (plus its _Data folder and UnityPlayer.dll; keep them together)
    /// The script also zips that folder to Builds/Awakening-Windows-&lt;version&gt;.zip for copying to another PC.
    /// Mono scripting backend: it ships with the Windows editor, so no C++ toolchain is needed. 64-bit only.
    /// </summary>
    public static class WindowsBuild
    {
        public const string OutputDir = "Builds/Windows";
        public const string ExeName = "Awakening.exe";
        const string DefaultVersion = "0.1.0";

        [MenuItem("Awakening/Build Windows Player", priority = 50)]
        public static void BuildFromMenu()
        {
            var (ok, message) = Build();
            if (ok)
            {
                Debug.Log("[Awakening] " + message);
                EditorUtility.RevealInFinder(Path.Combine(OutputDir, ExeName));
            }
            else
            {
                Debug.LogError("[Awakening] " + message);
                EditorUtility.DisplayDialog("Windows build failed", message, "OK");
            }
        }

        /// <summary>For -executeMethod in batch mode. Exit code 0 on success.</summary>
        public static void BuildFromCommandLine()
        {
            var (ok, message) = Build();
            Debug.Log((ok ? "[Awakening] BUILD OK: " : "[Awakening] BUILD FAILED: ") + message);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static (bool ok, string message) Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                return (false, "Windows build support is not installed. In Unity Hub: Installs > 6000.7.0f1 > Add modules > Windows Build Support (Mono).");

            if (!ShellBootstrap.SetUp(openTitle: false)) return (false, "Cancelled: an open scene has unsaved changes.");
            var scenes = ShellBootstrap.ApplyBuildScenes();
            if (scenes.Length == 0 || !scenes[0].EndsWith("/" + GameScenes.Title + ".unity"))
                return (false, "The Title scene is missing. Run Awakening > Set Up Project, then Awakening > Set Up Game Shell.");

            ConfigurePlayer();

            var exe = Path.Combine(OutputDir, ExeName);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
                return (false, $"Build {summary.result} with {summary.totalErrors} error(s). See the Console (or Builds/build.log from the script).");

            double mb = summary.totalSize / (1024.0 * 1024.0);
            return (true, $"Built {exe} ({mb:0} MB) in {summary.totalTime.TotalMinutes:0.0} min. Copy the whole Builds/Windows folder to another PC.");
        }

        /// <summary>Player settings for a PC that may have only integrated graphics. Safe to re-run.</summary>
        static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Awakening";
            PlayerSettings.companyName = "Awakening";
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "1.0" || PlayerSettings.bundleVersion == "0.1")
                PlayerSettings.bundleVersion = DefaultVersion;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = false;
            PlayerSettings.usePlayerLog = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        }
    }
}
