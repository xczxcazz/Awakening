using Awakening.Core;
using NUnit.Framework;

namespace Awakening.Tests
{
    /// <summary>Render-scale guard. Regression: Sneezy (Intel UHD 620) read 2 to 8 fps during scene load and always dropped to 75%.</summary>
    public class FrameRateGuardTests
    {
        static FrameRateGuardTuning T() => new FrameRateGuardTuning();

        /// <summary>Feeds frames at a steady fps for the given seconds; returns how many step-downs and step-ups happened.</summary>
        static (int down, int up) Run(FrameRateGuard g, float seconds, float fps)
        {
            int down = 0, up = 0;
            float dt = 1f / fps;
            for (float s = 0f; s < seconds; s += dt)
            {
                var a = g.Tick(dt);
                if (a == FrameRateGuardAction.StepDown) down++;
                if (a == FrameRateGuardAction.StepUp) up++;
            }
            return (down, up);
        }

        [Test]
        public void SlowSceneLoadThenFastSceneKeepsFullScale()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            // Loading and shader warm-up: a few huge frames, then 3 seconds at 4 fps.
            g.Tick(1.5f); g.Tick(0.9f);
            Run(g, 3f, 4f);
            Run(g, 30f, 200f);
            Assert.AreEqual(1f, g.Scale, 1e-4);
        }

        [Test]
        public void NoMeasurementDuringWarmupMinimum()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            Run(g, 1.9f, 200f);
            Assert.IsTrue(g.WarmingUp);
        }

        [Test]
        public void WarmupEndsOnceFramesAreSteady()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            Run(g, 2.5f, 120f);
            Assert.IsFalse(g.WarmingUp);
        }

        [Test]
        public void WarmupWaitsWhileFramesStillSpike()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            for (int i = 0; i < 25; i++) { Run(g, 0.1f, 120f); g.Tick(0.2f); } // a spike every few frames for 7.5 s
            Assert.IsTrue(g.WarmingUp);
        }

        [Test]
        public void WarmupGivesUpAtMaximumSoSlowMachinesStillGetHelp()
        {
            var t = T();
            var g = new FrameRateGuard(t, 1f, 1f);
            for (int i = 0; i < 200; i++) { g.Tick(0.03f); g.Tick(0.2f); } // never steady
            Assert.IsFalse(g.WarmingUp);
        }

        [Test]
        public void SustainedLowFpsStepsDownAfterWarmup()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            var r = Run(g, 2.1f + 2 * 2f + 0.5f, 25f);
            Assert.AreEqual(1, r.down);
            Assert.AreEqual(0.9f, g.Scale, 1e-4);
            Assert.IsTrue(g.WarmingUp, "a new scale settles before it is judged");
        }

        [Test]
        public void OneLowWindowIsNotEnough()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            Run(g, 2.5f, 100f);
            Run(g, 2.1f, 25f);
            Run(g, 10f, 100f);
            Assert.AreEqual(1f, g.Scale, 1e-4);
        }

        [Test]
        public void NeverGoesBelowMinimum()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            Run(g, 300f, 10f);
            Assert.AreEqual(0.6f, g.Scale, 1e-4);
        }

        [Test]
        public void StepsBackUpWhenHeadroomReturns()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            Run(g, 30f, 20f);
            Assert.Less(g.Scale, 1f);
            Run(g, 120f, 120f);
            Assert.AreEqual(1f, g.Scale, 1e-4);
        }

        [Test]
        public void NeverStepsAboveMaxScale()
        {
            var g = new FrameRateGuard(T(), 0.85f, 0.85f);
            Run(g, 120f, 300f);
            Assert.AreEqual(0.85f, g.Scale, 1e-4);
        }

        [Test]
        public void MiddleBandHoldsScaleSteady()
        {
            var g = new FrameRateGuard(T(), 0.8f, 1f);
            var r = Run(g, 120f, 50f);
            Assert.AreEqual(0, r.down + r.up);
        }

        [Test]
        public void HitchesAreLeftOutOfTheAverage()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            Run(g, 2.5f, 100f);
            for (int i = 0; i < 20; i++) { Run(g, 1f, 100f); g.Tick(0.5f); } // GC or streaming hitch each second
            Assert.AreEqual(1f, g.Scale, 1e-4);
        }

        [Test]
        public void RestartDropsPendingLowWindows()
        {
            var g = new FrameRateGuard(T(), 1f, 1f);
            Run(g, 2.5f, 100f);
            Run(g, 2.1f, 20f); // one low window
            g.Restart();        // scene change
            Assert.IsTrue(g.WarmingUp);
            Run(g, 2.5f, 100f);
            Run(g, 2.1f, 20f); // one low window again: still not two in a row
            Assert.AreEqual(1f, g.Scale, 1e-4);
        }
    }
}
