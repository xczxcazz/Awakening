using Awakening.Core;
using Awakening.Core.Yantra;
using Awakening.Gameplay;
using Awakening.Gameplay.Yantra;
using UnityEngine;

namespace Awakening.Audio
{
    /// <summary>
    /// The yantra's sound: nine circuits, nine harmonics of the scene's root. Each lit circuit adds the next
    /// partial (the outer square is the root itself, the bindu the ninth). When Ego Distortion is low the partials
    /// sit on exact whole-number ratios and the ear fuses them into one warm note: many voices heard as one.
    /// Distortion pulls them slightly off, so they beat against each other and come apart.
    ///
    /// Add next to a <see cref="YantraMotif"/>. Background motifs usually stay silent (the soundscape already
    /// carries the scene); the finale uses it. Follows the soundscape volume and the scene's root.
    /// </summary>
    [RequireComponent(typeof(YantraMotif))]
    public sealed class YantraVoice : ProceduralVoice
    {
        [Tooltip("Level relative to the tuning's voice level.")]
        [SerializeField] float level = 1f;

        YantraMotif _motif;

        // After SubsystemRegistration, when YantraMotif clears its event, so this subscription survives.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Register()
        {
            YantraMotif.Built -= OnMotifBuilt;
            YantraMotif.Built += OnMotifBuilt;
        }

        /// <summary>Finale motifs sing; background motifs stay silent (the scene's soundscape carries them).</summary>
        static void OnMotifBuilt(YantraMotif motif)
        {
            if (motif.CurrentMode == YantraMotif.Mode.Finale && !motif.TryGetComponent(out YantraVoice _))
                motif.gameObject.AddComponent<YantraVoice>();
        }

        // Main thread -> audio thread.
        readonly float[] _targetGain = new float[SriYantra.CircuitCount];
        readonly float[] _targetRatio = new float[SriYantra.CircuitCount];
        float _targetRoot = 130.81f, _shimmerDepth, _shimmerHz;

        // Audio thread.
        readonly double[] _phase = new double[SriYantra.CircuitCount];
        readonly double[] _shimmerPhase = new double[SriYantra.CircuitCount];
        readonly float[] _gain = new float[SriYantra.CircuitCount];
        readonly float[] _ratio = new float[SriYantra.CircuitCount];
        float _root = 130.81f;

        protected override void Awake()
        {
            base.Awake();
            _motif = GetComponent<YantraMotif>();
            for (int i = 0; i < SriYantra.CircuitCount; i++) _ratio[i] = _targetRatio[i] = i + 1;
            // Spread the shimmer phases so the partials never swell together.
            for (int i = 0; i < SriYantra.CircuitCount; i++) _shimmerPhase[i] = i * 0.37 % 1.0;
        }

        void Update()
        {
            if (_motif == null) return;
            var t = _motif.Tuning;
            var glow = _motif.Glow;
            float volume = Mathf.Clamp01(SettingsStore.Current.soundscapeVolume) * level * _motif.Presence01;
            for (int c = 0; c < SriYantra.CircuitCount; c++)
            {
                _targetGain[c] = YantraLight.PartialGain(t, glow, c) * volume;
                _targetRatio[c] = YantraLight.PartialRatio(t, c, _motif.Distortion01);
            }
            var director = SoundscapeDirector.Instance;
            if (director != null) _targetRoot = director.Profile.rootHz;
            _shimmerDepth = t.shimmerDepth;
            _shimmerHz = t.shimmerBaseHz;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            double sr = SampleRate;
            float kGain = Glide(1.5, sr), kPitch = Glide(2.0, sr);
            float depth = _shimmerDepth, shHz = _shimmerHz, tRoot = _targetRoot;
            for (int i = 0; i < data.Length; i += channels)
            {
                _root += (tRoot - _root) * kPitch;
                float left = 0f, right = 0f;
                for (int c = 0; c < SriYantra.CircuitCount; c++)
                {
                    _gain[c] += (_targetGain[c] - _gain[c]) * kGain;
                    _ratio[c] += (_targetRatio[c] - _ratio[c]) * kPitch;
                    if (_gain[c] < 1e-6f) continue;
                    float shimmer = 1f - depth * 0.5f * (1f - FastSine.Cycles(_shimmerPhase[c]));
                    float s = FastSine.Cycles(_phase[c]) * _gain[c] * shimmer;
                    _phase[c] = FastSine.Advance(_phase[c], _root * _ratio[c], sr);
                    _shimmerPhase[c] = FastSine.Advance(_shimmerPhase[c], shHz * (1f + c * 0.37f), sr);
                    // A gentle, fixed stereo spread: the root in the middle, partials fanned left and right.
                    float pan = c == 0 ? 0.5f : (c & 1) == 0 ? 0.5f + 0.04f * c : 0.5f - 0.04f * c;
                    left += s * (1f - pan) * 2f;
                    right += s * pan * 2f;
                }
                if (channels == 1) data[i] += (left + right) * 0.5f;
                else
                {
                    data[i] += left;
                    data[i + 1] += right;
                }
            }
        }
    }
}
