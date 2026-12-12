using Awakening.Core;

namespace Awakening.Audio
{
    /// <summary>
    /// The harmonic bed. Its consonance is one of the Resonance meter's aesthetic indicators (never a number):
    /// a semitone cluster when Fractured, a close minor triad when Clouded, an open fifth when Settled,
    /// an open major chord when Clear, the harmonic series when Luminous and one just-intonation chord at Radiant
    /// (voicings and the roughness test live in <see cref="Harmony"/>).
    ///
    /// Ego Distortion detunes the ears against each other (heard as beating) and closes a low-pass.
    /// Click-out opens the filter and adds a slow stereo shimmer two octaves up. Paced breathing swells the bed.
    /// The personal theme (pentatonic voices above the root) fades in with practice.
    ///
    /// CPU: at most 2 x 7 chord voices during a 2 s crossfade, plus 2 shimmer and 5 theme voices, all table sines.
    /// </summary>
    public sealed class ResonanceDrone : ProceduralVoice
    {
        // Main thread -> audio thread.
        internal int targetChord = (int)ResonanceBand.Settled;
        internal float targetGain, targetDetuneCents, targetCutoffHz = 8000f, targetShimmer, targetThemeVoices, targetRootHz = 110f;
        internal float chordCrossfadeSeconds = 2f, themeLevel = 0.25f, shimmerRateHz = 0.08f;
        internal float[] themeRatios = { 3f, 4f, 4.5f, 5f, 6f };

        const int Max = Harmony.MaxChordVoices;
        const int ThemeMax = 8;

        // Audio thread.
        readonly double[] _curL = new double[Max], _curR = new double[Max], _prevL = new double[Max], _prevR = new double[Max];
        readonly double[] _theme = new double[ThemeMax];
        double _shimA, _shimB, _shimLfo;
        int _chord = (int)ResonanceBand.Settled, _prevChord = (int)ResonanceBand.Settled;
        float _fade = 1f, _gain, _detune, _cutoff = 8000f, _shimmer, _themeVoices, _root = 110f, _lpL, _lpR;

        void OnAudioFilterRead(float[] data, int channels)
        {
            double sr = SampleRate;
            float kSlow = Glide(0.5, sr), kRoot = Glide(3.0, sr), kTheme = Glide(4.0, sr);
            float fadeStep = (float)(1.0 / (System.Math.Max(0.05, chordCrossfadeSeconds) * sr));
            float tGain = targetGain, tDetune = targetDetuneCents, tCutoff = targetCutoffHz, tShim = targetShimmer;
            float tTheme = targetThemeVoices, tRoot = targetRootHz;
            var themes = themeRatios;
            int themeCount = System.Math.Min(themes.Length, ThemeMax);

            // Start a crossfade only once the last one finished, so a fast band change never cuts a chord off.
            int wanted = targetChord;
            if (wanted != _chord && _fade >= 1f)
            {
                _prevChord = _chord;
                _chord = wanted;
                System.Array.Copy(_curL, _prevL, Max);
                System.Array.Copy(_curR, _prevR, Max);
                _fade = 0f;
            }
            // Cutoff glides slowly, so the filter coefficient is computed once per buffer (~20 ms).
            float k = LowPass(_cutoff, sr);
            var cur = Harmony.ChordFor((ResonanceBand)_chord);
            var prev = Harmony.ChordFor((ResonanceBand)_prevChord);

            for (int i = 0; i < data.Length; i += channels)
            {
                _gain += (tGain - _gain) * kSlow;
                _detune += (tDetune - _detune) * kSlow;
                _cutoff += (tCutoff - _cutoff) * kSlow;
                _shimmer += (tShim - _shimmer) * kSlow;
                _themeVoices += (tTheme - _themeVoices) * kTheme;
                _root += (tRoot - _root) * kRoot;
                if (_fade < 1f) _fade = System.Math.Min(1f, _fade + fadeStep);

                if (_gain < 1e-5f && tGain <= 0f) continue; // silent: leave the buffer as it is

                // Detune: left ear flat, right ear sharp, by half the spread each.
                double spread = 1.0 + _detune * 0.000289; // ~2^(cents/2400) for small cents
                float l = 0f, r = 0f;
                Bank(cur, _curL, _curR, spread, sr, _fade, ref l, ref r);
                if (_fade < 1f) Bank(prev, _prevL, _prevR, spread, sr, 1f - _fade, ref l, ref r);

                // Personal theme: pentatonic voices fade in one by one, alternating sides.
                if (_themeVoices > 0.001f)
                {
                    for (int v = 0; v < themeCount; v++)
                    {
                        float w = _themeVoices - v;
                        if (w <= 0f) break;
                        if (w > 1f) w = 1f;
                        double f = _root * themes[v];
                        float s = FastSine.Cycles(_theme[v]) * w * themeLevel / themeCount;
                        _theme[v] = FastSine.Advance(_theme[v], f, sr);
                        float side = (v & 1) == 0 ? 0.35f : -0.35f;
                        l += s * (1f - side);
                        r += s * (1f + side);
                    }
                }

                // Astral shimmer: two partials high up, slowly drifting across the stereo field.
                if (_shimmer > 0.001f)
                {
                    float a = FastSine.Cycles(_shimA), b = FastSine.Cycles(_shimB);
                    float pan = FastSine.Cycles(_shimLfo);
                    _shimA = FastSine.Advance(_shimA, _root * 4.0, sr);
                    _shimB = FastSine.Advance(_shimB, _root * 6.0, sr);
                    _shimLfo = FastSine.Advance(_shimLfo, shimmerRateHz, sr);
                    float s = (a * 0.6f + b * 0.4f) * _shimmer * 0.5f;
                    l += s * (1f + pan * 0.6f);
                    r += s * (1f - pan * 0.6f);
                }

                _lpL += (l - _lpL) * k;
                _lpR += (r - _lpR) * k;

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

        void Bank(float[] ratios, double[] phL, double[] phR, double spread, double sr, float weight, ref float l, ref float r)
        {
            if (weight <= 0f) return;
            int n = System.Math.Min(ratios.Length, Max);
            float norm = weight / n;
            for (int v = 0; v < n; v++)
            {
                double f = _root * ratios[v];
                l += FastSine.Cycles(phL[v]) * norm;
                r += FastSine.Cycles(phR[v]) * norm;
                phL[v] = FastSine.Advance(phL[v], f / spread, sr);
                phR[v] = FastSine.Advance(phR[v], f * spread, sr);
            }
        }
    }
}
