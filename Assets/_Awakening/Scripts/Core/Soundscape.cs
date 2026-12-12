using System;

namespace Awakening.Core
{
    /// <summary>What the soundscape needs to know this frame. Filled by the Unity-side director.</summary>
    public struct SoundscapeInput
    {
        public ResonanceBand band;
        /// <summary>Ego Distortion smoothed for audio (2 s), 0..1 of the D cap.</summary>
        public float distortion01;
        /// <summary>0 embodied .. 1 fully clicked out.</summary>
        public float astralBlend;
        public bool paused;
        /// <summary>The player is pacing their breath (any breath assist mode).</summary>
        public bool breathing;
        /// <summary>0..1 position in the target breath cycle.</summary>
        public float breathPhase01;
        /// <summary>Output channel count. Below 2, binaural beats are impossible and the layer goes isochronic.</summary>
        public int outputChannels;
        /// <summary>0..1 practice level from the reinforcement system (0 until the Practice Profile exists).</summary>
        public float practice01;
        /// <summary>0..1 world bed level of the current scene.</summary>
        public float sceneWorldBed;
    }

    /// <summary>Targets for every voice. Voices glide toward these per sample; nothing here is ever shown as a number.</summary>
    public struct SoundscapeMix
    {
        public float binauralGain;
        public float isochronicGain;
        public float carrierHz;
        public float beatHz;

        public ResonanceBand chord;
        public float droneGain;
        public float detuneCents;
        public float cutoffHz;
        public float shimmerGain;
        /// <summary>Fractional number of theme voices playing (0..themeRatios.Length); the fraction fades the next voice in.</summary>
        public float themeVoices;

        public float worldBedGain;
        public float worldBedCutoffHz;
    }

    /// <summary>
    /// Pure mapping from game state and player settings to soundscape targets. Engine-free so the rules
    /// (opt-out, speaker fallback, pause, astral shift, consonance by band) are covered by dotnet tests.
    /// </summary>
    public static class SoundscapeMixer
    {
        public static SoundscapeMix Mix(AudioTuning t, PlayerPreferences prefs, in SoundscapeInput input)
        {
            var mix = new SoundscapeMix();
            int band = (int)input.band;
            float astral = MathUtil.Clamp01(input.astralBlend);
            float intensity = MathUtil.Clamp01(prefs.feedbackIntensity);

            // Tone layer: on by default (project rule), off only by the player's choice. It keeps playing in the
            // pause menu so the player hears Headphones / Speakers / volume changes as they make them.
            mix.carrierHz = t.carrierHz;
            mix.beatHz = MathUtil.Clamp(t.beatHzByBand[band] + t.astralBeatOffsetHz * astral, t.beatMinHz, t.beatMaxHz);
            if (prefs.binauralLayerEnabled)
            {
                float level = (1f + t.astralToneBoost * astral) * MathUtil.Clamp01(prefs.toneLayerVolume);
                bool binaural = prefs.audioOutput == AudioOutputMode.Headphones && input.outputChannels >= 2;
                if (binaural) mix.binauralGain = t.binauralLevel * level;
                else mix.isochronicGain = t.isochronicLevel * level;
            }

            // Harmonic bed: consonance follows the band; distortion adds beating, scaled by feedback intensity.
            // The chord is set even while paused so nothing crossfades behind the pause menu.
            mix.chord = input.band;
            if (input.paused) return mix; // The bed, world and theme fall silent while paused; voices fade, never cut.

            float volume = MathUtil.Clamp01(prefs.soundscapeVolume);
            mix.detuneCents = (t.detuneCentsByBand[band] + input.distortion01 * t.distortionDetuneCents) * intensity;
            float cutoff = MathUtil.Lerp(t.openCutoffHz, t.cutoffHzByBand[band], intensity);
            float astralCutoff = Math.Max(cutoff, t.astralMinCutoffHz);
            mix.cutoffHz = MathUtil.Lerp(cutoff, astralCutoff, astral);
            float swell = input.breathing ? 1f + t.breathSwell * (2f * BreathEnvelope.Swell(input.breathPhase01, t.breathInhaleFraction) - 1f) : 1f;
            mix.droneGain = t.droneLevelByBand[band] * swell * volume;
            mix.shimmerGain = t.astralShimmerLevel * astral;

            float practice = MathUtil.Clamp01(input.practice01);
            if (t.fullThemeAtRadiant && input.band == ResonanceBand.Radiant) practice = 1f;
            mix.themeVoices = practice * t.themeRatios.Length;

            // The physical world recedes on click-out: quieter and duller, never gone.
            mix.worldBedGain = t.worldBedLevel * MathUtil.Clamp01(input.sceneWorldBed) * (1f - t.astralWorldDuck * astral) * volume;
            mix.worldBedCutoffHz = MathUtil.Lerp(t.worldBedCutoffHz, t.astralWorldCutoffHz, astral);
            return mix;
        }
    }

    /// <summary>Breath-synced swell: rises through the inhale, falls through the exhale, smooth at both ends.</summary>
    public static class BreathEnvelope
    {
        /// <returns>0 at the start of the inhale, 1 at the turn, back to 0 at the end of the exhale.</returns>
        public static float Swell(float phase01, float inhaleFraction)
        {
            float p = phase01 - (float)Math.Floor(phase01);
            float inhale = MathUtil.Clamp(inhaleFraction, 0.05f, 0.95f);
            float x = p < inhale ? p / inhale : 1f - (p - inhale) / (1f - inhale);
            return x * x * (3f - 2f * x); // smoothstep
        }
    }

    /// <summary>
    /// Chord voicings for the harmonic bed (ratios to the scene root) and a roughness measure used by the tests
    /// to keep the bed honest: every band up the ladder must sound smoother than the one below.
    /// </summary>
    public static class Harmony
    {
        static readonly float[][] Chords =
        {
            new[] { 1f, 16f / 15f, 6f / 5f, 45f / 32f },          // Fractured: semitone cluster over a tritone
            new[] { 1f, 6f / 5f, 3f / 2f },                       // Clouded: close minor triad
            new[] { 1f, 3f / 2f, 2f },                            // Settled: open fifth
            new[] { 1f, 3f / 2f, 2f, 5f / 2f },                   // Clear: open major, third voiced up a tenth
            new[] { 1f, 2f, 3f, 4f, 5f },                         // Luminous: harmonic series
            new[] { 1f, 2f, 3f, 4f, 5f, 6f, 8f },                 // Radiant: one just-intonation chord
        };

        public const int MaxChordVoices = 7;

        public static float[] ChordFor(ResonanceBand band) => Chords[(int)band];

        /// <summary>
        /// Sensory roughness of a set of pure tones (Plomp and Levelt curve, Sethares' parameterisation).
        /// Each ratio is played twice, flat and sharp by half of <paramref name="detuneCents"/>, as the drone does.
        /// Equal amplitudes summing to 1.
        /// </summary>
        public static double Roughness(float rootHz, float[] ratios, float detuneCents = 0f)
        {
            int n = ratios.Length * 2;
            var f = new double[n];
            double spread = Math.Pow(2.0, detuneCents / 2400.0);
            for (int i = 0; i < ratios.Length; i++)
            {
                f[i * 2] = rootHz * ratios[i] / spread;
                f[i * 2 + 1] = rootHz * ratios[i] * spread;
            }
            double a = 1.0 / n, total = 0.0;
            for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                double lo = Math.Min(f[i], f[j]);
                double d = Math.Abs(f[i] - f[j]);
                double s = 0.24 / (0.021 * lo + 19.0);
                total += a * a * (Math.Exp(-3.5 * s * d) - Math.Exp(-5.75 * s * d));
            }
            return total;
        }
    }

    /// <summary>Table sine for the audio thread: about 20x cheaper than Math.Sin on low-end laptop CPUs.</summary>
    public static class FastSine
    {
        public const int Size = 2048;
        static readonly float[] Table = Build();

        static float[] Build()
        {
            var t = new float[Size + 1];
            for (int i = 0; i <= Size; i++) t[i] = (float)Math.Sin(2.0 * Math.PI * i / Size);
            return t;
        }

        /// <summary>Sine of a phase given in cycles. Any value works; only the fractional part matters.</summary>
        public static float Cycles(double phase)
        {
            double p = phase - Math.Floor(phase);
            double x = p * Size;
            int i = (int)x;
            float frac = (float)(x - i);
            return Table[i] + (Table[i + 1] - Table[i]) * frac;
        }

        /// <summary>Advance a phase in cycles and keep it in [0, 1) so doubles never lose precision.</summary>
        public static double Advance(double phase, double hz, double sampleRate)
        {
            phase += hz / sampleRate;
            return phase >= 1.0 ? phase - Math.Floor(phase) : phase;
        }
    }
}
