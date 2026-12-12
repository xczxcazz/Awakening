using System.IO;
using System.Linq;
using Awakening.Core.Journey;
using Awakening.Gameplay.Journey;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Awakening.EditorTools
{
    /// <summary>
    /// Sets up the game shell without hand-written Unity YAML:
    ///  - Scenes/Title.unity: an empty scene (camera and light); <see cref="TitleScreen"/> installs itself at runtime
    ///  - Settings/Shell/Resources/ShellArt.asset: materials for runtime-built scenes, so their shaders ship in builds
    ///  - Build scene list in <see cref="GameScenes.BuildOrder"/>, Title first
    /// Runs by itself once on open when something is missing; re-run any time from Awakening > Set Up Game Shell.
    /// The Windows build (<see cref="WindowsBuild"/>) runs it first, so a build is never missing the title screen.
    /// </summary>
    [InitializeOnLoad]
    public static class ShellBootstrap
    {
        const string Root = "Assets/_Awakening";
        const string ScenesDir = Root + "/Scenes";
        const string ShellResources = Root + "/Settings/Shell/Resources";
        const string ShellArtPath = ShellResources + "/" + ShellArt.ResourceName + ".asset";
        const string AdditivePath = Root + "/Art/Materials/M_AstralAdditive.mat";
        const string GreyboxPath = Root + "/Art/Materials/M_Greybox.mat";
        const string IgpuPath = Root + "/Settings/Rendering/URP_IntegratedGPU.asset";

        public static string ScenePath(string name) => $"{ScenesDir}/{name}.unity";

        static int s_waits;

        static ShellBootstrap()
        {
            EditorApplication.delayCall += AutoRun;
        }

        static void AutoRun()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            // On a fresh clone, wait for the project bootstrap (URP assets, materials, scenes).
            if (!File.Exists(IgpuPath) || !File.Exists(AdditivePath))
            {
                if (++s_waits < 20) EditorApplication.delayCall += AutoRun;
                return;
            }
            if (File.Exists(ScenePath(GameScenes.Title)) && File.Exists(ShellArtPath) && BuildListIsCurrent()) return;
            Debug.Log("[Awakening] Setting up the game shell (Awakening > Set Up Game Shell).");
            SetUp();
        }

        [MenuItem("Awakening/Set Up Game Shell", priority = 30)]
        public static void SetUp() => SetUp(openTitle: true);

        /// <summary>Returns false if the user cancelled saving an open scene.</summary>
        public static bool SetUp(bool openTitle)
        {
            if (!EnsureTitleScene(openTitle)) return false;
            EnsureShellArt();
            ApplyBuildScenes();
            AssetDatabase.SaveAssets();
            return true;
        }

        static bool EnsureTitleScene(bool open)
        {
            string path = ScenePath(GameScenes.Title);
            if (File.Exists(path)) return true;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[Awakening] Created " + path + ". Open it and press Play to start from the title screen.");
            if (!open && !Application.isBatchMode) EditorSceneManager.OpenScene(ScenePath(GameScenes.Marketplace));
            return true;
        }

        static void EnsureShellArt()
        {
            var art = AssetDatabase.LoadAssetAtPath<ShellArt>(ShellArtPath);
            if (art == null)
            {
                Directory.CreateDirectory(ShellResources);
                AssetDatabase.Refresh();
                art = ScriptableObject.CreateInstance<ShellArt>();
                AssetDatabase.CreateAsset(art, ShellArtPath);
            }
            if (art.additive == null) art.additive = AssetDatabase.LoadAssetAtPath<Material>(AdditivePath);
            if (art.greybox == null) art.greybox = AssetDatabase.LoadAssetAtPath<Material>(GreyboxPath);
            EditorUtility.SetDirty(art);
        }

        static bool BuildListIsCurrent()
        {
            var current = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var wanted = WantedScenes();
            return current.SequenceEqual(wanted);
        }

        static string[] WantedScenes() => GameScenes.BuildOrder.Select(ScenePath).Where(File.Exists).ToArray();

        /// <summary>Exactly the game's scenes, Title first. Missing scenes are skipped with a warning.</summary>
        public static string[] ApplyBuildScenes()
        {
            foreach (var name in GameScenes.BuildOrder)
                if (!File.Exists(ScenePath(name))) Debug.LogWarning($"[Awakening] Scene {name} is missing; run Awakening > Set Up Project.");
            var paths = WantedScenes();
            EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            return paths;
        }
    }
}
