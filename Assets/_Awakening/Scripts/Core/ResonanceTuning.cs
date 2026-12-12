using System;

namespace Awakening.Core
{
    /// <summary>
    /// Every tunable number from the Resonance Meter spec v0.1 (tuning table).
    /// Values marked GUESS in the spec are starting points for playtesting.
    /// In Unity this is wrapped by a ScriptableObject (ResonanceTuningAsset) so it can be tuned without code changes.
    /// Rates are per second of real (unscaled) time unless the name says otherwise.
    /// </summary>
    [Serializable]
    public sealed class ResonanceTuning
    {
        // ----- Ranges -----
        public float coherenceMax = 100f;
        public float distortionCap = 60f;
        public float maturityCap = 30f;

        // ----- Bands (lower bounds of Fractured..Radiant) -----
        public float[] bandLowerBounds = { 0f, 20f, 40f, 60f, 80f, 95f };
        public float bandHysteresis = 3f;
        public float gateExitMargin = 5f;

        // ----- Active stillness -----
        /// <summary>C gained per minute during minute 1, 2, 3 of continuous stillness.</summary>
        public float[] stillnessGainPerMinute = { 6f, 4f, 2f };
        public float stillnessGainAfterPerMinute = 0.5f;
        public float stillnessCeiling = 70f;
        public float stillnessWarmupSeconds = 5f;
        public float stillnessNeedsBreathWithinSeconds = 20f;
        public float stillnessDistortionPerSecond = -0.5f;

        // ----- Breath -----
        public float breathTargetPerMinute = 5.5f; // player setting, 4.5..7.0
        public float breathTargetMin = 4.5f;
        public float breathTargetMax = 7.0f;
        public float breathTightTolerance = 0.15f;
        public float breathLooseTolerance = 0.30f;
        public float pacedBreathCoherence = 1.0f;
        public float pacedBreathDistortion = -3f;
        public float looseBreathCoherence = 0.4f;
        public float looseBreathDistortion = -1.5f;
        public float breathCoherenceCapPerMinute = 8f;
        public int breathMacroWindow = 10;
        public float breathMacroVariance = 0.02f;
        public float breathMacroGainMultiplier = 0.5f;

        // ----- Choices and acts (dC, dD) -----
        public float patientCoherence = 4f, patientDistortion = -10f;
        public float informedMultiplier = 1.5f, informedDistortion = -15f;
        public float knotUntangledCoherence = 10f;
        public float selfCompassionCoherence = 3f, selfCompassionDistortion = -5f;
        public float repairCoherence = 2f, repairDistortionFraction = 0.5f;
        public float reactiveCoherence = -1f, reactiveDistortion = 12f;
        public float aggressiveCoherence = -3f, aggressiveDistortion = 20f;
        public float harmCoherence = -8f, harmDistortion = 30f;

        // ----- Reactivity spiral -----
        public float spiralWindowSeconds = 60f;
        public float spiralStep = 1.25f;
        public float spiralCap = 2.0f;

        // ----- Agitation and bumps -----
        public float agitationDistortionPerSecond = 0.5f;
        public float agitationDistortionCap = 15f;
        public float bumpDistortion = 2f;
        public float bumpCooldownSeconds = 10f;

        // ----- Decay and recovery -----
        public float distortionDecayDelaySeconds = 2f;
        public float distortionHalfLifeCalm = 8f;
        public float distortionHalfLifeBreathing = 4f;
        public float astralDecayMultiplier = 1.5f;
        /// <summary>Decided by Mike: Coherence never decays from idling. Not tunable; kept here for visibility.</summary>
        public const float CoherenceIdleDecay = 0f;
        public float coherenceRecoveryPerMinute = 2f;
        public float floorBase = 15f;
        public float floorPerMaturity = 0.5f;

        // ----- Reincarnation -----
        public float lifeStartBase = 35f;
        public float reviewBaseline = 40f;
        public float reviewDivisor = 10f;
        public float reviewKnotBonus = 2f;
        public float reviewRepairBonus = 1f;
        public int maturityDeltaMin = -2;
        public int maturityDeltaMax = 5;
        public float residuePerHarm = 5f;
        public float residueCap = 20f;
        public int livesPerPlaythrough = 7;

        // ----- Gates -----
        public float threadInspectionR = 40f;
        public float akashicR = 60f, akashicHold = 5f;
        public float mirrorDeepR = 50f, mirrorDeepHold = 5f; // was 60: Mike's Sneezy playtest found it took too long to open
        public float binduPathR = 80f, binduPathHold = 10f;
        public float binduEntryR = 95f, binduEntryMaxD = 2f, binduEntryHold = 60f;

        // ----- Engine safety -----
        public float maxDeltaTime = 0.1f;

        public float BreathCycleSeconds => 60f / MathUtil.Clamp(breathTargetPerMinute, breathTargetMin, breathTargetMax);
        public float FloorFor(float maturity) => floorBase + maturity * floorPerMaturity;
        public float StartCoherenceFor(float maturity) => lifeStartBase + maturity;
    }
}
