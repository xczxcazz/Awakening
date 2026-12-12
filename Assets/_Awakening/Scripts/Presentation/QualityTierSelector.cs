using Awakening.Core;
using Awakening.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Awakening.Presentation
{
    /// <summary>
    /// Picks the quality level at startup. Project rule: the flat PC game must run on integrated graphics,
    /// so "Auto" starts on the Integrated GPU tier unless the device is clearly a discrete GPU.
    /// Then watches frame time and lowers render scale if the frame rate sits under 40 fps (ported from the prototype).
    /// Quality level names come from the project bootstrap: "Integrated GPU" (index 0) and "Standard" (index 1).
    /// </summary>
    public sealed class QualityTierSelector : MonoBehaviour
    {
        public const string IntegratedLevelName = "Integrated GPU";
        public const string StandardLevelName = "Standard";

        [SerializeField] float lowFps = 40f;
        [SerializeField] float sampleSeconds = 3f;
        [SerializeField] float minRenderScale = 0.6f;
        [SerializeField] float stepDown = 0.1f;

        float _accum;
        int _frames;
        float _originalScale = -1f;
        UniversalRenderPipelineAsset _asset;

        void Start()
        {
            Apply(SettingsStore.Current.qualityTier);
            SettingsStore.Changed += OnSettingsChanged;
        }

        void OnDestroy()
        {
            SettingsStore.Changed -= OnSettingsChanged;
            RestoreScale();
        }

        void OnSettingsChanged() => Apply(SettingsStore.Current.qualityTier);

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
            if (_asset == null || WorldTime.Paused) return;
            _accum += Time.unscaledDeltaTime;
            _frames++;
            if (_accum < sampleSeconds) return;
            float fps = _frames / _accum;
            _accum = 0f;
            _frames = 0;
            if (fps < lowFps && _asset.renderScale > minRenderScale + 0.001f)
            {
                _asset.renderScale = Mathf.Max(minRenderScale, _asset.renderScale - stepDown);
                Debug.Log($"[Awakening] {fps:0} fps, render scale -> {_asset.renderScale:0.00}");
            }
        }

        void RestoreScale()
        {
            // The pipeline asset is shared; never leave a runtime change saved into it in the Editor.
            if (_asset != null && _originalScale > 0f) _asset.renderScale = _originalScale;
        }
    }
}
