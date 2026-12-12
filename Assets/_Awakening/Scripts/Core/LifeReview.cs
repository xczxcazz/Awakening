using System;

namespace Awakening.Core
{
    /// <summary>Outcome of the Akashic life review, carried into the next life.</summary>
    public readonly struct LifeReviewResult
    {
        public readonly double AverageResonance;
        public readonly int MaturityDelta;
        public readonly float NewMaturity;
        public readonly float NewResidue;
        public readonly float NextStartCoherence;
        public readonly float NextFloor;

        public LifeReviewResult(double avg, int delta, float maturity, float residue, float startC, float floor)
        {
            AverageResonance = avg;
            MaturityDelta = delta;
            NewMaturity = maturity;
            NewResidue = residue;
            NextStartCoherence = startC;
            NextFloor = floor;
        }
    }

    /// <summary>
    /// Persistence across reincarnation (spec section "Persistence across reincarnation").
    /// Only Inner Maturity and unresolved harm carry over. Voluntary death runs the same review: never a reset.
    /// </summary>
    public static class LifeReview
    {
        public static LifeReviewResult Compute(ResonanceModel life)
        {
            var t = life.Tuning;
            double avg = life.AverageResonance;
            double bonus = life.KnotsUntangled * t.reviewKnotBonus + life.RepairedHarms * t.reviewRepairBonus;
            int delta = (int)Math.Round((avg - t.reviewBaseline) / t.reviewDivisor + bonus, MidpointRounding.AwayFromZero);
            delta = Math.Max(t.maturityDeltaMin, Math.Min(t.maturityDeltaMax, delta));

            float maturity = MathUtil.Clamp(life.Maturity + delta, 0f, t.maturityCap);
            float residue = MathUtil.Clamp(life.KarmicResidue + life.UnrepairedHarms * t.residuePerHarm, 0f, t.residueCap);
            return new LifeReviewResult(avg, delta, maturity, residue, t.StartCoherenceFor(maturity), t.FloorFor(maturity));
        }

        /// <summary>Build the next life's model from a review.</summary>
        public static ResonanceModel NextLife(ResonanceTuning t, LifeReviewResult review) =>
            new ResonanceModel(t, review.NewMaturity, review.NewResidue);
    }
}
