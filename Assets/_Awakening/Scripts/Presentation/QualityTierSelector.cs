using Awakening.Core;
using Awakening.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Awakening.Presentation
{
    /// <summary>
    /// Picks the quality level at startup. Project rule: the flat PC game must run on integrated graphics,
    /// so "Auto" starts on the Integrated GPU tier unless the device is clearly a discrete GPU.
    /// Then hands frame times to <see cref="FrameRateGuard"/> (Core), which skips the load and shader warm-up after each
    /// scene load or unpause, lowers render scale under sustained low fps and raises it again when headroom returns.
    /// Quality level names come from the project bootstrap: "Integrated GPU" (index 0) and "Standard" (index 1).
    /// </summary>
    public sealed class QualityTierSelector : MonoBehaviour
    {
        public const string IntegratedLevelName = "Integrated GPU";
        public const string StandardLevelName = "Standard";

        [SerializeField] FrameRateGuardTuning guardTuning = new FrameRateGuardTuning();

        float _originalScale = -1f;
        UniversalRenderPipelineAsset _asset;
        FrameRateGuard _guard;
        bool _wasPaused;

        void Start()
        {
            Apply(SettingsStore.Current.qualityTier);
            SettingsStore.Changed += OnSettingsChanged;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            SettingsStore.Changed -= OnSettingsChanged;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            RestoreScale();
        }

        void OnSettingsChanged() => Apply(SettingsStore.Current.qualityTier);

        // Additive loads also compile shaders and stream assets, so they get a fresh warm-up.
        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => _guard?.Restart();

        public void Apply(QualityTier tier)
        {
            RestoreScale();
            bool integrated = tier == QualityTier.IntegratedGpu || (tier == QualityTier.Auto && LooksIntegrated());
            int index = FindLevel(integrated ? IntegratedLevelName : StandardLevelName);
            if (index >= 0 && QualitySettings.GetQualityLevel() != index) QualitySettings.SetQualityLevel(index, true);
            // Post-processing only on the Standard tier; the iGPU tier keeps the frame to a single forward pass.
            var cam = Camera.main;
            if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = !integrated;
            _asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_asset != null) _originalScale = _asset.renderScale;
            _guard = _asset != null ? new FrameRateGuard(guardTuning, _originalScale, _originalScale) : null;
            Debug.Log($"[Awakening] Quality tier: {QualitySettings.names[QualitySettings.GetQualityLevel()]} on '{SystemInfo.graphicsDeviceName}' ({SystemInfo.graphicsMemorySize} MB)");
        }

        /// <summary>Heuristic: shared-memory GPUs report small dedicated VRAM and well-known iGPU names.</summary>
        public static bool LooksIntegrated()
        {
            string n = SystemInfo.graphicsDeviceName.ToLowerInvariant();
            if (n.Contains("intel") || n.Contains("iris") || n.Contains("uhd") || n.Contains("vega") ||
                n.Contains("radeon(tm) graphics") || n.Contains("radeon graphics") || n.Contains("adreno") ||
                n.Contains("apple m") || n.Contains("780m") || n.Contains("890m") || n.Contains("8060s"))
            {
                // Intel Arc discrete cards report "Intel(R) Arc(TM) A770" etc. with real VRAM.
                return !(n.Contains("arc") && SystemInfo.graphicsMemorySize >= 6000);
            }
            return SystemInfo.graphicsMemorySize < 2048;
        }

        static int FindLevel(string name)
        {
            var names = QualitySettings.names;
            for (int i = 0; i < names.Length; i++) if (names[i] == name) return i;
            return -1;
        }

        void Update()
        {
            if (_asset == null || _guard == null) return;
            if (WorldTime.Paused) { _wasPaused = true; return; }
            if (_wasPaused) { _wasPaused = false; _guard.Restart(); }
            var action = _guard.Tick(Time.unscaledDeltaTime);
            if (action == FrameRateGuardAction.None) return;
            _asset.renderScale = _guard.Scale;
            Debug.Log($"[Awakening] {_guard.LastWindowFps:0} fps, render scale {(action == FrameRateGuardAction.StepDown ? "down" : "up")} to {_guard.Scale:0.00}");
        }

        void RestoreScale()
        {
            // The pipeline asset is shared; never leave a runtime change saved into it in the Editor.
            if (_asset != null && _originalScale > 0f) _asset.renderScale = _originalScale;
        }
    }
}
