using Awakening.Core;
using NUnit.Framework;

namespace Awakening.Tests
{
    /// <summary>Walk safety: floor edges hold, and anyone who slips through is brought back (never a restart).</summary>
    public class GroundSafetyTests
    {
        static readonly GroundSafetyTuning T = new GroundSafetyTuning();

        [Test]
        public void FlatGroundAndSmallStepsAreAllowed()
        {
            Assert.IsTrue(GroundSafety.StepAllowed(0f, T));
            Assert.IsTrue(GroundSafety.StepAllowed(-0.4f, T));   // a step up, a dune
            Assert.IsTrue(GroundSafety.StepAllowed(T.maxStepDown, T));
        }

        [Test]
        public void TheEdgeOfTheWorldHolds()
        {
            Assert.IsFalse(GroundSafety.StepAllowed(float.PositiveInfinity, T));
            Assert.IsFalse(GroundSafety.StepAllowed(T.maxStepDown + 0.01f, T));
            Assert.IsFalse(GroundSafety.StepAllowed(float.NaN, T));
        }

        [Test]
        public void WalkingAndShortHopsNeverTriggerTheNet()
        {
            Assert.IsFalse(GroundSafety.ShouldReturn(0f, 0f, 0f, T));
            Assert.IsFalse(GroundSafety.ShouldReturn(-1f, 0f, 0.5f, T));
            Assert.IsFalse(GroundSafety.ShouldReturn(3f, 0f, 0f, T));     // up on a dune above the safe spot
        }

        [Test]
        public void FallingThroughBringsThePlayerBack()
        {
            Assert.IsTrue(GroundSafety.ShouldReturn(-T.returnDrop - 0.1f, 0f, 1f, T));
            Assert.IsTrue(GroundSafety.ShouldReturn(0f, 0f, T.returnAirborneSeconds + 0.1f, T));
        }
    }
}
