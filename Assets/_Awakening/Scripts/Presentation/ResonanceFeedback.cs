using Awakening.Core;
using Awakening.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Awakening.Presentation
{
    /// <summary>
    /// Maps Resonance to the world's look (spec: Audio-visual mapping). Never shows a number.
    /// Always on (cheap on integrated graphics): desktop camera FOV, fog distance and colour, ambient warmth.
    /// Optional on the Standard tier: a URP Volume driving saturation, vignette and film grain.
    /// Every effect scales with the player's feedback-intensity setting; at 0 the bindu-light still shows the band.
    /// Photosensitivity: nothing here flashes; values are smoothed over 0.5 s.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ResonanceFeedback : MonoBehaviour
    {
        [SerializeField] float baseFov = 60f;
        [Tooltip("Desktop FOV offset per band, Fractured..Radiant (spec: -15, -8, 0, +5, +10, +15).")]
        [SerializeField] float[] fovOffsetByBand = { -15f, -8f, 0f, 5f, 10f, 15f };
        [Tooltip("Static / grain per band (spec: 0.60, 0.35, 0.15, 0.05, 0, 0).")]
        [SerializeField] float[] grainByBand = { 0.6f, 0.35f, 0.15f, 0.05f, 0f, 0f };
        [SerializeField] float astralFovBonus = 15f;
        [SerializeField] float distortionFovNarrowing = 12f;
        [SerializeField] Vector2 fogEndRange = new Vector2(35f, 110f);
        [SerializeField] Color fogDistorted = new Color(0.45f, 0.4f, 0.48f);
        [SerializeField] Color fogClear = new Color(0.86f, 0.82f, 0.74f);
        [SerializeField] Color astralFog = new Color(0.12f, 0.14f, 0.3f);

        [Header("Optional post (Standard tier)")]
        [SerializeField] Volume volume;

        Camera _cam;
        ColorAdjustments _color;
        Vignette _vignette;
        FilmGrain _grain;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (volume == null) volume = FindFirstObjectByType<Volume>();
            if (volume != null && volume.profile != null)
            {
                volume.profile.TryGet(out _color);
                volume.profile.TryGet(out _vignette);
                volume.profile.TryGet(out _grain);
            }
        }

        void LateUpdate()
        {
            var system = ResonanceSystem.Instance;
            if (system == null) return;
            var t = system.Model.Tuning;
            float intensity = SettingsStore.Current.feedbackIntensity;
            float r = system.VisualResonance01 * 100f;
            float d01 = system.VisualDistortion01;
            float astral = AstralModeController.Instance != null ? AstralModeController.Instance.Blend : 0f;

            // FOV: interpolate band anchors on R, then the fast D overlay.
            float within = BandTracker.Interpolant(r, t, out var lower);
            int i = (int)lower;
            float offset = Mathf.Lerp(fovOffsetByBand[i], fovOffsetByBand[Mathf.Min(i + 1, fovOffsetByBand.Length - 1)], within);
            offset -= d01 * distortionFovNarrowing;
            _cam.fieldOfView = baseFov + offset * intensity + astralFovBonus * astral;

            // Fog: distortion pulls the world closer and greys it; clarity opens it up.
            // A scene's AtmosphereProfile (e.g. the Mirror Chamber's night room) overrides the daylight palette.
            var atmos = AtmosphereProfile.Current;
            Vector2 endRange = atmos != null ? atmos.fogEndRange : fogEndRange;
            Color distorted = atmos != null ? atmos.fogDistorted : fogDistorted;
            Color clear = atmos != null ? atmos.fogClear : fogClear;
            Color astralColor = atmos != null ? atmos.astralFog : astralFog;
            float r01 = system.VisualResonance01;
            float clarity = Mathf.Lerp(1f, r01, intensity);
            RenderSettings.fogEndDistance = Mathf.Lerp(endRange.x, endRange.y, clarity);
            RenderSettings.fogStartDistance = RenderSettings.fogEndDistance * 0.35f;
            var fog = Color.Lerp(distorted, clear, clarity);
            RenderSettings.fogColor = Color.Lerp(fog, astralColor, astral * 0.8f);
            _cam.backgroundColor = RenderSettings.fogColor;

            float grain = Mathf.Lerp(grainByBand[i], grainByBand[Mathf.Min(i + 1, grainByBand.Length - 1)], within) + d01 * 0.5f;
            if (_color != null) _color.saturation.value = Mathf.Lerp(-60f, 10f, clarity);
            if (_vignette != null) _vignette.intensity.value = Mathf.Clamp01((0.35f * (1f - clarity) + d01 * 0.2f) * intensity);
            if (_grain != null) _grain.intensity.value = Mathf.Clamp01(grain * intensity);
        }
    }
}
