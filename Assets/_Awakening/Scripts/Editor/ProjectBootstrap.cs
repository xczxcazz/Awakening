using System.IO;
using System.Reflection;
using Awakening.Gameplay;
using Awakening.Gameplay.Marketplace;
using Awakening.Gameplay.MirrorChamber;
using Awakening.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Awakening.EditorTools
{
    /// <summary>
    /// One-click (and first-open automatic) project setup, so the repo carries code instead of hand-written Unity YAML:
    ///  - URP pipeline assets: "Integrated GPU" tier and "Standard" tier, sharing one forward renderer
    ///  - Quality levels with the iGPU tier as the default
    ///  - Greybox materials, a Resonance tuning asset and a post-processing profile (Standard tier only)
    ///  - Scenes for each GDD scene, with the Marketplace and the Mirror Chamber wired to their directors
    /// Safe to re-run: existing assets are kept and only missing pieces are created.
    ///
    /// Minimum spec (Mike, Dec 2026): a ~5-year-old laptop with 2021-era integrated graphics,
    /// e.g. Intel Iris Xe G7 80EU (i5-1135G7) or AMD Radeon Vega 7 (Ryzen 5 5500U), 8 GB dual-channel RAM. The iGPU tier targets 1080p at 30+ fps there.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectBootstrap
    {
        const string Root = "Assets/_Awakening";
        const string RenderingDir = Root + "/Settings/Rendering";
        const string ResonanceDir = Root + "/Settings/Resonance";
        const string MaterialsDir = Root + "/Art/Materials";
        const string ScenesDir = Root + "/Scenes";

        const string RendererPath = RenderingDir + "/URP_ForwardRenderer.asset";
        const string IgpuPath = RenderingDir + "/URP_IntegratedGPU.asset";
        const string StandardPath = RenderingDir + "/URP_Standard.asset";
        const string PostProfilePath = RenderingDir + "/PP_Resonance.asset";
        const string TuningPath = ResonanceDir + "/ResonanceTuning.asset";
        const string MirrorMaterialPath = MaterialsDir + "/M_Mirror.mat";

        static readonly string[] SceneNames =
        {
            "Title",             // Title screen (TitleScreen installs itself at runtime; see ShellBootstrap)
            "Marketplace",       // Scene 1: empathy and non-harm
            "MirrorChamber",     // Scene 2: self-love and ego reduction
            "HorizonSanctuary",  // Scene 3: visiting loved ones (never gated)
            "BinduSingularity",  // Scene 4: peak consciousness state
            "AkashicRecord",     // Archive and life review between lives
        };

        static ProjectBootstrap()
        {
            EditorApplication.delayCall += () =>
            {
                // Also re-runs once after pulling the Mirror Chamber, so its material and scene wiring appear without a menu click.
                if (Application.isBatchMode || (File.Exists(IgpuPath) && File.Exists(MirrorMaterialPath))) return;
                Debug.Log("[Awakening] Running project setup (Awakening > Set Up Project) to create missing assets.");
                SetUp();
            };
        }

        [MenuItem("Awakening/Set Up Project", priority = 0)]
        public static void SetUp()
        {
            EnsureFolders();
            var renderer = EnsureRenderer();
            var igpu = EnsurePipeline(IgpuPath, renderer, integrated: true);
            var standard = EnsurePipeline(StandardPath, renderer, integrated: false);
            ConfigureQuality(igpu, standard);
            GraphicsSettings.defaultRenderPipeline = igpu;

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.productName = "Awakening";
            PlayerSettings.companyName = "Awakening";

            var tuning = EnsureAsset<ResonanceTuningAsset>(TuningPath);
            var mats = EnsureMaterials();
            var profile = EnsurePostProfile();
            EnsureScenes(mats, tuning, profile);

            AssetDatabase.SaveAssets();
            Debug.Log("[Awakening] Setup complete. Open Assets/_Awakening/Scenes/Title.unity (whole game) or any scene, and press Play.");
        }

        // ------------------------------------------------------------------ folders and assets

        static void EnsureFolders()
        {
            foreach (var dir in new[] { RenderingDir, ResonanceDir, MaterialsDir, ScenesDir })
            {
                if (AssetDatabase.IsValidFolder(dir)) continue;
                Directory.CreateDirectory(dir);
            }
            AssetDatabase.Refresh();
        }

        static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ------------------------------------------------------------------ URP

        static ScriptableRendererData EnsureRenderer()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (existing != null) return existing;

            // URP's own helper sets the default post-process data; it is internal, so call it by reflection
            // and fall back to a plain instance if a future URP renames it.
            var create = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset", BindingFlags.NonPublic | BindingFlags.Static);
            if (create != null)
            {
                try
                {
                    var data = (ScriptableRendererData)create.Invoke(null, new object[] { RendererPath, RendererType.UniversalRenderer, false, "Renderer" });
                    if (data != null) return data;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[Awakening] URP CreateRendererAsset failed, using fallback: " + e.Message);
                }
            }
            var fallback = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(fallback, RendererPath);
            Debug.LogWarning("[Awakening] Created renderer without default post-process data. If post effects are missing on the Standard tier, assign PostProcessData on URP_ForwardRenderer.");
            return fallback;
        }

        static UniversalRenderPipelineAsset EnsurePipeline(string path, ScriptableRendererData renderer, bool integrated)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.useSRPBatcher = true;
            asset.supportsCameraOpaqueTexture = false;

            if (integrated)
            {
                // 2021-era iGPU (Iris Xe G7 80EU / Vega 7, 1080p30 low): no MSAA, no HDR, one shadow map, per-vertex extra lights,
                // slightly reduced render scale with bilinear upscale (no compute upscalers), no depth texture.
                asset.renderScale = 0.85f;
                asset.upscalingFilter = UpscalingFilterSelection.Linear;
                asset.msaaSampleCount = 1;
                asset.supportsHDR = false;
                asset.supportsCameraDepthTexture = false;
                asset.mainLightShadowmapResolution = 1024;
                asset.maxAdditionalLightsCount = 4;
                asset.colorGradingLutSize = 16;
            }
            else
            {
                asset.renderScale = 1f;
                asset.upscalingFilter = UpscalingFilterSelection.Auto;
                asset.msaaSampleCount = 2;
                asset.supportsHDR = true;
                asset.supportsCameraDepthTexture = true;
                asset.mainLightShadowmapResolution = 2048;
                asset.maxAdditionalLightsCount = 8;
                asset.colorGradingLutSize = 32;
            }
            SetLightingFields(asset, integrated);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>URP 17.7 made these setters internal, so write the serialized fields directly.</summary>
        static void SetLightingFields(UniversalRenderPipelineAsset asset, bool integrated)
        {
            var so = new SerializedObject(asset);
            so.FindProperty("m_MainLightRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
            so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
            var any = so.FindProperty("m_AnyShadowsSupported");
            if (any != null) any.boolValue = true;
            so.FindProperty("m_SoftShadowsSupported").boolValue = !integrated;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue =
                (int)(integrated ? LightRenderingMode.PerVertex : LightRenderingMode.PerPixel);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Rewrites the quality levels to exactly two tiers. Uses SerializedObject because Unity has no public API to add levels.</summary>
        static void ConfigureQuality(UniversalRenderPipelineAsset igpu, UniversalRenderPipelineAsset standard)
        {
            var qs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (qs == null || qs.Length == 0)
            {
                Debug.LogWarning("[Awakening] QualitySettings.asset not found; set quality levels by hand (see README).");
                return;
            }
            var so = new SerializedObject(qs[0]);
            var levels = so.FindProperty("m_QualitySettings");
            levels.arraySize = 2;
            Level(levels.GetArrayElementAtIndex(0), QualityTierSelector.IntegratedLevelName, igpu,
                shadowDistance: 25f, cascades: 1, vsync: 1, lodBias: 0.7f, aniso: 0, mipLimit: 0);
            Level(levels.GetArrayElementAtIndex(1), QualityTierSelector.StandardLevelName, standard,
                shadowDistance: 50f, cascades: 2, vsync: 1, lodBias: 1.5f, aniso: 1, mipLimit: 0);
            Set(so.FindProperty("m_CurrentQuality"), 0);

            // Default every platform to the iGPU tier; QualityTierSelector moves up on discrete GPUs.
            var perPlatform = so.FindProperty("m_PerPlatformDefaultQuality");
            if (perPlatform != null && perPlatform.isArray)
            {
                for (int i = 0; i < perPlatform.arraySize; i++)
                    Set(perPlatform.GetArrayElementAtIndex(i).FindPropertyRelative("second"), 0);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Level(SerializedProperty lvl, string name, RenderPipelineAsset pipeline,
            float shadowDistance, int cascades, int vsync, float lodBias, int aniso, int mipLimit)
        {
            var n = lvl.FindPropertyRelative("name");
            if (n != null) n.stringValue = name;
            var rp = lvl.FindPropertyRelative("customRenderPipeline");
            if (rp != null) rp.objectReferenceValue = pipeline;
            Set(lvl.FindPropertyRelative("shadowDistance"), shadowDistance);
            Set(lvl.FindPropertyRelative("shadowCascades"), cascades);
            Set(lvl.FindPropertyRelative("vSyncCount"), vsync);
            Set(lvl.FindPropertyRelative("lodBias"), lodBias);
            Set(lvl.FindPropertyRelative("anisotropicTextures"), aniso);
            Set(lvl.FindPropertyRelative("globalTextureMipmapLimit"), mipLimit);
            Set(lvl.FindPropertyRelative("antiAliasing"), 0);
            Set(lvl.FindPropertyRelative("softParticles"), 0);
            Set(lvl.FindPropertyRelative("realtimeReflectionProbes"), 0);
            Set(lvl.FindPropertyRelative("skinWeights"), name == QualityTierSelector.IntegratedLevelName ? 2 : 4);
        }

        static void Set(SerializedProperty p, float v)
        {
            if (p == null) return;
            switch (p.propertyType)
            {
                case SerializedPropertyType.Float: p.floatValue = v; break;
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Enum: p.intValue = (int)v; break;
                case SerializedPropertyType.Boolean: p.boolValue = v != 0f; break;
            }
        }

        // ------------------------------------------------------------------ materials and post

        public struct Materials
        {
            public Material Greybox, Glow, Additive, Mirror;
        }

        static Materials EnsureMaterials()
        {
            var greybox = EnsureMaterial(MaterialsDir + "/M_Greybox.mat", "Universal Render Pipeline/Simple Lit", transparent: false);
            var glow = EnsureMaterial(MaterialsDir + "/M_AstralGlow.mat", "Universal Render Pipeline/Unlit", transparent: true);
            // Additive, double-sided, textured through property blocks: glows, lines, monoliths, motes (Mirror Chamber).
            var additive = EnsureMaterial(MaterialsDir + "/M_AstralAdditive.mat", "Universal Render Pipeline/Particles/Unlit", transparent: true, additive: true);
            // Mirror glass: samples the one low-resolution reflection pass (Presentation/MirrorReflection).
            var mirror = EnsureMaterial(MirrorMaterialPath, "Awakening/MirrorSurface", transparent: false);
            return new Materials { Greybox = greybox, Glow = glow, Additive = additive, Mirror = mirror };
        }

        static Material EnsureMaterial(string path, string shaderName, bool transparent, bool additive = false)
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
            if (additive)
            {
                MirrorArt.ConfigureTransparent(mat, additive: true);
            }
            else if (transparent)
            {
                // URP Unlit, Transparent surface, alpha blend, no depth write.
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.SetColor("_BaseColor", new Color(1f, 0.83f, 0.48f, 0.8f));
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static VolumeProfile EnsurePostProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PostProfilePath);
            AddOverride<ColorAdjustments>(profile, c => c.saturation.overrideState = true);
            AddOverride<Vignette>(profile, v => v.intensity.overrideState = true);
            AddOverride<FilmGrain>(profile, g => g.intensity.overrideState = true);
            return profile;
        }

        static void AddOverride<T>(VolumeProfile profile, System.Action<T> setup) where T : VolumeComponent
        {
            var c = profile.Add<T>(false);
            c.name = typeof(T).Name;
            setup(c);
            AssetDatabase.AddObjectToAsset(c, profile);
        }

        // ------------------------------------------------------------------ scenes

        static void EnsureScenes(Materials mats, ResonanceTuningAsset tuning, VolumeProfile profile)
        {
            if (EditorSceneManager.GetActiveScene().isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var buildScenes = new EditorBuildSettingsScene[SceneNames.Length];
            for (int i = 0; i < SceneNames.Length; i++)
            {
                string path = $"{ScenesDir}/{SceneNames[i]}.unity";
                if (!File.Exists(path))
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                    if (SceneNames[i] == "Marketplace") PopulateMarketplace(mats, tuning, profile);
                    if (SceneNames[i] == "MirrorChamber") PopulateMirrorChamber(mats, tuning, profile);
                    EditorSceneManager.SaveScene(scene, path);
                }
                else if (SceneNames[i] == "MirrorChamber")
                {
                    // The scaffold created this scene empty; wire it once.
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    if (Object.FindFirstObjectByType<MirrorChamberDirector>() == null)
                    {
                        PopulateMirrorChamber(mats, tuning, profile);
                        EditorSceneManager.SaveScene(scene);
                    }
                }
                buildScenes[i] = new EditorBuildSettingsScene(path, true);
            }
            EditorBuildSettings.scenes = buildScenes;
            EditorSceneManager.OpenScene($"{ScenesDir}/Marketplace.unity");
        }

        static void PopulateMirrorChamber(Materials mats, ResonanceTuningAsset tuning, VolumeProfile profile)
        {
            var go = new GameObject("MirrorChamberDirector");
            var director = go.AddComponent<MirrorChamberDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("greyboxMaterial").objectReferenceValue = mats.Greybox;
            so.FindProperty("additiveMaterial").objectReferenceValue = mats.Additive;
            so.FindProperty("mirrorMaterial").objectReferenceValue = mats.Mirror;
            so.FindProperty("tuning").objectReferenceValue = tuning;
            so.ApplyModifiedPropertiesWithoutUndo();

            var volumeGo = new GameObject("ResonanceVolume (Standard tier only)");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static void PopulateMarketplace(Materials mats, ResonanceTuningAsset tuning, VolumeProfile profile)
        {
            var go = new GameObject("MarketplaceDirector");
            var director = go.AddComponent<MarketplaceDirector>();
            var so = new SerializedObject(director);
            foreach (var field in new[] { "groundMaterial", "stallMaterial", "buildingMaterial", "personMaterial", "playerMaterial", "vendorMaterial" })
                so.FindProperty(field).objectReferenceValue = mats.Greybox;
            so.FindProperty("threadMaterial").objectReferenceValue = mats.Glow;
            so.FindProperty("knotMaterial").objectReferenceValue = mats.Glow;
            so.FindProperty("tuning").objectReferenceValue = tuning;
            so.ApplyModifiedPropertiesWithoutUndo();

            var volumeGo = new GameObject("ResonanceVolume (Standard tier only)");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }
    }
}
