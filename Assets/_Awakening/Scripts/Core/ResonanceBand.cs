namespace Awakening.Core
{
    /// <summary>
    /// The six Resonance bands from the Resonance Meter spec v0.1.
    /// Bands are never shown to the player as numbers or names on the HUD;
    /// they drive the bindu-light, the world's look and the soundscape.
    /// </summary>
    public enum ResonanceBand
    {
        Fractured = 0, // R 0-19
        Clouded = 1,   // R 20-39
        Settled = 2,   // R 40-59
        Clear = 3,     // R 60-79
        Luminous = 4,  // R 80-94
        Radiant = 5,   // R 95-100
    }

    /// <summary>
    /// Maps Resonance to a band with hysteresis so feedback does not flicker at a boundary.
    /// Moving up happens at the band's lower bound; moving down needs R to fall
    /// <see cref="ResonanceTuning.bandHysteresis"/> below the current band's lower bound.
    /// </summary>
    public sealed class BandTracker
    {
        readonly ResonanceTuning _tuning;

        public ResonanceBand Current { get; private set; }

        public BandTracker(ResonanceTuning tuning, float initialResonance)
        {
            _tuning = tuning;
            Current = RawBand(initialResonance, tuning);
        }

        public static ResonanceBand RawBand(float r, ResonanceTuning t)
        {
            var bounds = t.bandLowerBounds;
            for (int i = bounds.Length - 1; i >= 0; i--)
            {
                if (r >= bounds[i]) return (ResonanceBand)i;
            }
            return ResonanceBand.Fractured;
        }

        /// <summary>Returns true when the band changed.</summary>
        public bool Update(float r)
        {
            var before = Current;
            var raw = RawBand(r, _tuning);
            if (raw > Current)
            {
                Current = raw;
            }
            else
            {
                // Step down one band at a time while R sits clearly below the current band.
                while (Current > ResonanceBand.Fractured &&
                       r < _tuning.bandLowerBounds[(int)Current] - _tuning.bandHysteresis)
                {
                    Current--;
                }
            }
            return Current != before;
        }

        /// <summary>0..1 position of R inside its raw band, for smooth interpolation of feedback.</summary>
        public static float Interpolant(float r, ResonanceTuning t, out ResonanceBand lower)
        {
            lower = RawBand(r, t);
            int i = (int)lower;
            float lo = t.bandLowerBounds[i];
            float hi = i + 1 < t.bandLowerBounds.Length ? t.bandLowerBounds[i + 1] : 100f;
            return hi > lo ? MathUtil.Clamp01((r - lo) / (hi - lo)) : 0f;
        }
    }
}
