namespace Awakening.Core
{
    /// <summary>
    /// Tags for choices and acts that move the meter. Dialogue and interactions are tagged with one of these.
    /// Project rule: no physical violence exists in the game. "Harm" is verbal, social or emotional only
    /// (cruelty, humiliation, deliberate emotional wounding). No input strikes, shoves or injures any being.
    /// </summary>
    public enum ResonanceAct
    {
        Neutral,
        /// <summary>Patient or compassionate choice. Once per NPC per encounter.</summary>
        Patient,
        /// <summary>Compassionate choice after inspecting that NPC's knot in astral mode. Once per knot.</summary>
        InformedCompassion,
        /// <summary>Mirror Chamber heavy form dissolved. Once per form.</summary>
        SelfCompassion,
        /// <summary>
        /// Mirror Chamber heavy form dissolved after the player looked at where the thought began (its root memory)
        /// and answered it from there. SelfCompassion scaled by the informed multiplier, mirroring InformedCompassion.
        /// Shares SelfCompassion's once-per-form key, so a form never pays twice.
        /// </summary>
        InformedSelfCompassion,
        /// <summary>Sarcasm, dismissal, judgment.</summary>
        Reactive,
        /// <summary>Shouting, threats, intimidation (verbal only).</summary>
        Aggressive,
        /// <summary>Cruelty, humiliation or deliberate emotional wounding. Logged for the Akashic Record.</summary>
        Harm,
    }

    /// <summary>Per-frame motion summary the player controller hands to the model.</summary>
    public readonly struct MotionSample
    {
        /// <summary>No locomotion this frame (VR later adds head speed thresholds).</summary>
        public readonly bool IsStill;
        /// <summary>Sprinting through crowds or spinning the camera faster than 180 deg/s.</summary>
        public readonly bool IsAgitated;

        public MotionSample(bool isStill, bool isAgitated)
        {
            IsStill = isStill;
            IsAgitated = isAgitated;
        }

        public static MotionSample Moving => new MotionSample(false, false);
        public static MotionSample Still => new MotionSample(true, false);
    }

    public enum BreathQuality
    {
        None,
        Loose,
        Paced,
    }
}
