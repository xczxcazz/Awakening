using System.IO;
using System.Linq;
using Awakening.Core.Journey;
using Awakening.Gameplay;
using Awakening.Gameplay.Journey;
using Awakening.Gameplay.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Awakening.EditorTools
{
    /// <summary>
    /// Sets up the game shell without hand-written Unity YAML:
    ///  - Scenes/Title.unity: an empty scene (camera and light); <see cref="TitleScreen"/> installs itself at runtime
    ///  - Settings/Shell/Resources/ShellArt.asset: materials for runtime-built scenes, so their shaders ship in builds
    ///  - Scenes/Stage.unity: the greybox stage for Lives 3 to 7, holding a <see cref="StoryStageDirector"/>
    ///  - BinduSingularity.unity gets a <see cref="BinduDirector"/> (the finale after the seventh life)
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
        const string TuningPath = Root + "/Settings/Resonance/ResonanceTuning.asset";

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
            if (File.Exists(ScenePath(GameScenes.Title)) && File.Exists(ScenePath(GameScenes.Stage)) && File.Exists(ShellArtPath) &&
                BuildListIsCurrent() && ShellArtIsCurrent() && BinduIsWired()) return;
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
            if (!EnsureStoryScenes(out bool changedScenes)) return false;
            if (changedScenes && !Application.isBatchMode)
            {
                string reopen = ScenePath(openTitle ? GameScenes.Title : GameScenes.Marketplace);
                if (File.Exists(reopen)) EditorSceneManager.OpenScene(reopen);
            }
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
            if (art.tuning == null) art.tuning = AssetDatabase.LoadAssetAtPath<ResonanceTuningAsset>(TuningPath);
            EditorUtility.SetDirty(art);
        }

        static bool BinduIsWired()
        {
            string bindu = ScenePath(GameScenes.BinduSingularity);
            return !File.Exists(bindu) || File.ReadAllText(bindu).Contains("m_Name: " + BinduObjectName);
        }

        static bool ShellArtIsCurrent()
        {
            var art = AssetDatabase.LoadAssetAtPath<ShellArt>(ShellArtPath);
            return art != null && art.tuning != null;
        }

        /// <summary>
        /// The Stage scene (Lives 3 to 7) and the Bindu scene each hold their director, so the Resonance system exists
        /// before sceneLoaded and the soundscape, bindu-light and Sanctuary invitation install as in the other scenes.
        /// </summary>
        static bool EnsureStoryScenes(out bool changed)
        {
            string stage = ScenePath(GameScenes.Stage), bindu = ScenePath(GameScenes.BinduSingularity);
            bool stageMissing = !File.Exists(stage);
            // The director's GameObject name marks a wired scene (cheaper than opening it).
            bool binduNeedsDirector = File.Exists(bindu) && !File.ReadAllText(bindu).Contains("m_Name: " + BinduObjectName);
            changed = stageMissing || binduNeedsDirector;
            if (!changed) return true;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            var art = AssetDatabase.LoadAssetAtPath<ShellArt>(ShellArtPath);
            if (stageMissing)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                var director = new GameObject("StoryStage").AddComponent<StoryStageDirector>();
                Assign(director, art);
                EditorSceneManager.SaveScene(scene, stage);
                Debug.Log("[Awakening] Created " + stage + " (Lives 3 to 7). Open it and press Play to pick a chapter.");
            }
            if (binduNeedsDirector)
            {
                var scene = EditorSceneManager.OpenScene(bindu, OpenSceneMode.Single);
                var director = new GameObject(BinduObjectName).AddComponent<BinduDirector>();
                Assign(director, art);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Awakening] Added the Bindu finale to " + bindu + ".");
            }
            return true;
        }

        const string BinduObjectName = "BinduDirector";

        static void Assign(Component director, ShellArt art)
        {
            if (art == null) return;
            var so = new SerializedObject(director);
            void Set(string field, Object value)
            {
                var prop = so.FindProperty(field);
                if (prop != null) prop.objectReferenceValue = value;
            }
            Set("tuning", art.tuning);
            Set("greyboxMaterial", art.greybox);
            Set("additiveMaterial", art.additive);
            so.ApplyModifiedPropertiesWithoutUndo();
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
