using System;

namespace Awakening.Core
{
    /// <summary>Engine-free math helpers so Core compiles and tests without UnityEngine.</summary>
    public static class MathUtil
    {
        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        /// <summary>Exponential decay of <paramref name="value"/> toward <paramref name="floor"/> with the given half-life.</summary>
        public static float DecayToward(float value, float floor, float halfLifeSeconds, float dt)
        {
            if (value <= floor || halfLifeSeconds <= 0f) return value;
            return floor + (value - floor) * (float)Math.Pow(0.5, dt / halfLifeSeconds);
        }
    }
}
