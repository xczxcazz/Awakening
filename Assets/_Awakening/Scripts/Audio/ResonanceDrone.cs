using Awakening.Core;
using Awakening.Gameplay;
using UnityEngine;

namespace Awakening.Audio
{
    /// <summary>
    /// Harmonic bed that follows the Resonance band (spec: Audio-visual mapping). Consonant when clear,
    /// beating and dull when distorted. Two chord banks crossfade over 2 s on band change.
    ///   Fractured: minor 2nd + tritone cluster, +-25 cents, low-pass 1.2 kHz
    ///   Clouded:   minor triad, +-12 cents, low-pass 3 kHz
    ///   Settled:   open fifth, +-4 cents, low-pass 8 kHz
    ///   Clear:     major / sus, in tune, full bandwidth
    ///   Luminous:  harmonic-series overtones
    ///   Radiant:   single just-intonation chord, quiet
    /// Ego Distortion adds up to 20 cents of detune on top (smoothed over 2 s).
    /// </summary>
    public sealed class ResonanceDrone : ProceduralVoice
    {
        [SerializeField] float rootHz = 110f;
        [SerializeField, Range(0f, 0.2f)] float level = 0.06f;

        static readonly float[][] Chords =
        {
            new[] { 1f, 16f / 15f, 45f / 32f },               // Fractured
            new[] { 1f, 6f / 5f, 3f / 2f },                   // Clouded
            new[] { 1f, 3f / 2f, 2f },                        // Settled
            new[] { 1f, 5f / 4f, 3f / 2f, 2f },               // Clear
            new[] { 1f, 2f, 3f, 4f, 5f, 6f },                 // Luminous
            new[] { 1f, 5f / 4f, 3f / 2f, 2f },               // Radiant (just intonation)
        };
        static readonly float[] DetuneCents = { 25f, 12f, 4f, 0f, 0f, 0f };
        static readonly float[] CutoffHz = { 1200f, 3000f, 8000f, 16000f, 16000f, 16000f };
        static readonly float[] BandLevel = { 1f, 0.9f, 0.8f, 0.8f, 0.7f, 0.45f };

        // Main thread -> audio thread.
        volatile int _band = 2, _prevBand = 2;
        float _targetDetune, _targetCutoff = 8000f, _targetGain;
        volatile bool _bandChanged;

        // Audio thread state.
        readonly double[] _phA = new double[12], _phB = new double[12];
        float _fade = 1f, _detune, _cutoff = 8000f, _gain, _lpL, _lpR;

        void Update()
        {
            var system = ResonanceSystem.Instance;
            if (system == null) return;
            int band = (int)system.Model.Band;
            if (band != _band)
            {
                _prevBand = _band;
                _band = band;
                _bandChanged = true;
            }
            float intensity = SettingsStore.Current.feedbackIntensity;
            _targetDetune = (DetuneCents[band] + system.AudioDistortion01 * 20f) * intensity;
            _targetCutoff = Mathf.Lerp(16000f, CutoffHz[band], intensity);
            _targetGain = WorldTime.Paused ? 0f : level * BandLevel[band];
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            double sr = SampleRate;
            float k = 1f / (0.5f * SampleRate);
            float fadeStep = 1f / (2f * SampleRate);
            if (_bandChanged)
            {
                _bandChanged = false;
                _fade = 0f;
                System.Array.Copy(_phA, _phB, _phA.Length);
            }
            var cur = Chords[_band];
            var prev = Chords[_prevBand];

            for (int i = 0; i < data.Length; i += channels)
            {
                _detune = Smooth(_detune, _targetDetune, k);
                _cutoff = Smooth(_cutoff, _targetCutoff, k);
                _gain = Smooth(_gain, _targetGain, k);
                _fade = System.Math.Min(1f, _fade + fadeStep);

                float spread = (float)System.Math.Pow(2.0, _detune / 1200.0);
                float l = 0f, r = 0f;
                Bank(cur, _phA, spread, sr, _fade, ref l, ref r);
                if (_fade < 1f) Bank(prev, _phB, spread, sr, 1f - _fade, ref l, ref r);

                // One-pole low-pass per channel.
                float a = 1f - (float)System.Math.Exp(-2.0 * System.Math.PI * _cutoff / sr);
                _lpL += (l - _lpL) * a;
                _lpR += (r - _lpR) * a;

                if (channels >= 2)
                {
                    data[i] += _lpL * _gain;
                    data[i + 1] += _lpR * _gain;
                }
                else
                {
                    data[i] += (_lpL + _lpR) * 0.5f * _gain;
                }
            }
        }

        void Bank(float[] ratios, double[] ph, float spread, double sr, float weight, ref float l, ref float r)
        {
            if (weight <= 0f) return;
            float norm = weight / ratios.Length;
            for (int v = 0; v < ratios.Length; v++)
            {
                double f = rootHz * ratios[v];
                // Left slightly flat, right slightly sharp: detune is heard as beating.
                int li = v * 2, ri = v * 2 + 1;
                l += (float)System.Math.Sin(ph[li]) * norm;
                r += (float)System.Math.Sin(ph[ri]) * norm;
                ph[li] += 2.0 * System.Math.PI * f / spread / sr;
                ph[ri] += 2.0 * System.Math.PI * f * spread / sr;
                if (ph[li] > 2.0 * System.Math.PI) ph[li] -= 2.0 * System.Math.PI;
                if (ph[ri] > 2.0 * System.Math.PI) ph[ri] -= 2.0 * System.Math.PI;
            }
        }
    }
}
