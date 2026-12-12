using Awakening.Core;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Scene-level owner of the current life's <see cref="ResonanceModel"/>. Ticks on real time, feeds gates,
    /// and is the single point other systems read from (feedback, audio, bindu-light).
    /// Never displays numbers (project rule); expose bands and smoothed values only.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class ResonanceSystem : MonoBehaviour
    {
        public static ResonanceSystem Instance { get; private set; }

        [SerializeField] ResonanceTuningAsset tuningAsset;
        [Tooltip("Inner Maturity carried in from previous lives (0 for life 1).")]
        [SerializeField, Range(0, 30)] float startingMaturity;

        ResonanceTuning _tuning;
        AstralTuning _astral;

        public ResonanceModel Model { get; private set; }
        public AstralTuning Astral => _astral;
        public ResonanceGate ThreadInspectionGate { get; private set; }
        public ResonanceGate AkashicGate { get; private set; }
        public ResonanceGate MirrorDeepGate { get; private set; }
        public ResonanceGate BinduPathGate { get; private set; }
        public ResonanceGate BinduEntryGate { get; private set; }

        /// <summary>Resonance smoothed for visuals (0.5 s) and audio (2 s), 0..1.</summary>
        public float VisualResonance01 { get; private set; }
        public float AudioResonance01 { get; private set; }
        /// <summary>Distortion smoothed for visuals, 0..1 of the D cap.</summary>
        public float VisualDistortion01 { get; private set; }
        public float AudioDistortion01 { get; private set; }

        /// <summary>Motion for this frame, set by the player controller.</summary>
        public MotionSample Motion { get; set; } = MotionSample.Moving;

        public event System.Action<ResonanceBand, ResonanceBand> BandChanged;

        /// <summary>Call before the component's GameObject activates (or before Awake) to use a specific tuning asset.</summary>
        public void SetTuning(ResonanceTuningAsset asset) => tuningAsset = asset;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            // Copy so runtime changes (breath pace setting) never write back into the asset in the Editor.
            _tuning = tuningAsset != null ? JsonUtility.FromJson<ResonanceTuning>(JsonUtility.ToJson(tuningAsset.resonance)) : new ResonanceTuning();
            _astral = tuningAsset != null ? JsonUtility.FromJson<AstralTuning>(JsonUtility.ToJson(tuningAsset.astral)) : new AstralTuning();
            ApplySettings();
            SettingsStore.Changed += ApplySettings;
            StartLife(new ResonanceModel(_tuning, startingMaturity));
        }

        void ApplySettings() => _tuning.breathTargetPerMinute = SettingsStore.Current.breathTargetPerMinute;

        public void StartLife(ResonanceModel model)
        {
            if (Model != null) Model.BandChanged -= OnBandChanged;
            Model = model;
            Model.BandChanged += OnBandChanged;
            ThreadInspectionGate = ResonanceGate.ThreadInspection(_tuning);
            AkashicGate = ResonanceGate.AkashicArchive(_tuning);
            MirrorDeepGate = ResonanceGate.MirrorDeepLayer(_tuning);
            BinduPathGate = ResonanceGate.BinduPath(_tuning);
            BinduEntryGate = ResonanceGate.BinduEntry(_tuning);
            VisualResonance01 = AudioResonance01 = Model.Resonance / 100f;
        }

        void OnBandChanged(ResonanceBand from, ResonanceBand to) => BandChanged?.Invoke(from, to);

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Model.Paused = WorldTime.Paused;
            Model.Tick(dt, Motion);
            if (!Model.Paused)
            {
                float r = Model.Resonance, d = Model.Distortion;
                ThreadInspectionGate.Update(r, d, dt);
                AkashicGate.Update(r, d, dt);
                MirrorDeepGate.Update(r, d, dt);
                BinduPathGate.Update(r, d, dt);
                BinduEntryGate.Update(r, d, dt);
            }

            float r01 = Model.Resonance / 100f;
            float d01 = Model.Distortion / _tuning.distortionCap;
            VisualResonance01 = Smooth(VisualResonance01, r01, 0.5f, dt);
            AudioResonance01 = Smooth(AudioResonance01, r01, 2f, dt);
            VisualDistortion01 = Smooth(VisualDistortion01, d01, 0.5f, dt);
            AudioDistortion01 = Smooth(AudioDistortion01, d01, 2f, dt);
        }

        static float Smooth(float current, float target, float seconds, float dt) =>
            Mathf.Lerp(current, target, 1f - Mathf.Exp(-dt * 3f / Mathf.Max(0.01f, seconds)));

        void OnDestroy()
        {
            SettingsStore.Changed -= ApplySettings;
            if (Instance == this) Instance = null;
        }
    }
}
