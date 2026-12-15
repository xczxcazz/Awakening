namespace Awakening.Core
{
    /// <summary>Numbers for the walk-safety rules. Not Resonance rules, so they live here, not in ResonanceTuning.</summary>
    public sealed class GroundSafetyTuning
    {
        /// <summary>A step is refused when the ground just ahead is further down than this (metres). Floor edges
        /// become soft invisible barriers in every scene, with no per-scene numbers.</summary>
        public float maxStepDown = 1.5f;
        /// <summary>A spot counts as safe to return to when ground is found this far out on every side (metres, beyond the body's radius).</summary>
        public float safeMargin = 0.6f;
        /// <summary>The net: falling this far below the last safe spot (metres) brings the player gently back to it.</summary>
        public float returnDrop = 6f;
        /// <summary>Or being off the ground this long (real seconds), whatever the height.</summary>
        public float returnAirborneSeconds = 4f;
    }

    /// <summary>
    /// Keeps the player from falling out of the world (Mike, Dec 15: walking off the Marketplace edge meant a new journey).
    /// Engine-free so it is tested with dotnet test; PlayerMotor does the ray casts and asks these questions.
    /// </summary>
    public static class GroundSafety
    {
        /// <summary>May the body step where the ground below is <paramref name="dropBelow"/> metres down? Pass
        /// float.PositiveInfinity when no ground was found at all.</summary>
        public static bool StepAllowed(float dropBelow, GroundSafetyTuning t) =>
            !float.IsNaN(dropBelow) && dropBelow <= t.maxStepDown;

        /// <summary>Has the body slipped through anyway (a gap, a missing collider) and should be brought back?</summary>
        public static bool ShouldReturn(float y, float safeY, float airborneSeconds, GroundSafetyTuning t) =>
            y < safeY - t.returnDrop || airborneSeconds > t.returnAirborneSeconds;
    }
}
