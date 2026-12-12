using System.IO;
using Awakening.Gameplay;
using Awakening.Gameplay.HorizonSanctuary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awakening.EditorTools
{
    /// <summary>
    /// Wires the Horizon Sanctuary scene (GDD Scene 3) and creates its two materials, without hand-written Unity YAML.
    /// Kept apart from <see cref="ProjectBootstrap"/> so scene work in other branches merges cleanly; it runs after it.
    ///  - M_SanctuarySky.mat: URP Unlit, opaque (sky dome and sea; textures come from property blocks at runtime)
    ///  - M_SanctuaryAdditive.mat: URP Particles/Unlit, additive (stars, glows, glitter, foam, motes)
    ///  - HorizonSanctuary.unity: one HorizonSanctuaryDirector with its materials and the Resonance tuning asset
    /// Runs by itself once on open when the scene has no director yet; re-run any time from Awakening > Set Up Horizon Sanctuary.
    /// </summary>
    [InitializeOnLoad]
    public static class SanctuaryBootstrap
    {
        const string Root = "Assets/_Awakening";
        const string MaterialsDir = Root + "/Art/Materials";
        const string ScenePath = Root + "/Scenes/HorizonSanctuary.unity";
        const string SkyPath = MaterialsDir + "/M_SanctuarySky.mat";
        const string AdditivePath = MaterialsDir + "/M_SanctuaryAdditive.mat";
        const string GreyboxPath = MaterialsDir + "/M_Greybox.mat";
        const string GlowPath = MaterialsDir + "/M_AstralGlow.mat";
        const string TuningPath = Root + "/Settings/Resonance/ResonanceTuning.asset";
        const string IgpuPath = Root + "/Settings/Rendering/URP_IntegratedGPU.asset";

        static int s_waits;

        static SanctuaryBootstrap()
        {
            EditorApplication.delayCall += AutoRun;
        }

        static void AutoRun()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            // Wait for the project bootstrap on a fresh clone (it creates the URP assets, shared materials and scenes).
            if (!File.Exists(IgpuPath) || !File.Exists(ScenePath) || !File.Exists(GreyboxPath))
            {
                if (++s_waits < 20) EditorApplication.delayCall += AutoRun;
                return;
            }
            if (File.Exists(SkyPath) && File.Exists(AdditivePath) && SceneHasDirector()) return;
            Debug.Log("[Awakening] Setting up the Horizon Sanctuary (Awakening > Set Up Horizon Sanctuary).");
            SetUp();
        }

        /// <summary>Cheap check without opening the scene: the director's script GUID appears in the scene file once wired.</summary>
        static bool SceneHasDirector()
        {
            var script = MonoScriptFor(typeof(HorizonSanctuaryDirector));
            if (script == null) return false;
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(script));
            return !string.IsNullOrEmpty(guid) && File.ReadAllText(ScenePath).Contains(guid);
        }

        static MonoScript MonoScriptFor(System.Type type)
        {
            foreach (var guid in AssetDatabase.FindAssets(type.Name + " t:MonoScript"))
            {
                var s = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                if (s != null && s.GetClass() == type) return s;
            }
            return null;
        }

        [MenuItem("Awakening/Set Up Horizon Sanctuary", priority = 20)]
        public static void SetUp()
        {
            var sky = EnsureMaterial(SkyPath, "Universal Render Pipeline/Unlit", additive: false);
            var additive = EnsureMaterial(AdditivePath, "Universal Render Pipeline/Particles/Unlit", additive: true);
            var greybox = AssetDatabase.LoadAssetAtPath<Material>(GreyboxPath);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(GlowPath);
            var tuning = AssetDatabase.LoadAssetAtPath<ResonanceTuningAsset>(TuningPath);
            if (greybox == null || glow == null || tuning == null)
            {
                Debug.LogWarning("[Awakening] Run Awakening > Set Up Project first; the Sanctuary uses its shared materials and tuning.");
                return;
            }
            WireScene(sky, additive, greybox, glow, tuning);
            AssetDatabase.SaveAssets();
        }

        static Material EnsureMaterial(string path, string shaderName, bool additive)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[Awakening] Shader '{shaderName}' not found. Is the URP package installed?");
                return null;
            }
            mat = new Material(shader);
            if (additive) SanctuaryArt.ConfigureTransparent(mat, additive: true);
            else mat.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static void WireScene(Material sky, Material additive, Material greybox, Material glow, ResonanceTuningAsset tuning)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string previous = SceneManager.GetActiveScene().path;

            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var director = Object.FindFirstObjectByType<HorizonSanctuaryDirector>();
            if (director == null) director = new GameObject("HorizonSanctuaryDirector").AddComponent<HorizonSanctuaryDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("sandMaterial").objectReferenceValue = greybox;
            so.FindProperty("glowMaterial").objectReferenceValue = glow;
            so.FindProperty("skyMaterial").objectReferenceValue = sky;
            so.FindProperty("additiveMaterial").objectReferenceValue = additive;
            so.FindProperty("tuning").objectReferenceValue = tuning;
            so.ApplyModifiedPropertiesWithoutUndo();

            // The Sanctuary keeps its view clear, so no post volume here (the Standard tier's grain and vignette stay off).
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureInBuild();

            if (!string.IsNullOrEmpty(previous) && previous != ScenePath && File.Exists(previous))
                EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        }

        static void EnsureInBuild()
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
                if (s.path == ScenePath) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes) { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
