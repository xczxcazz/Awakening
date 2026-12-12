using Awakening.Core;
using NUnit.Framework;

namespace Awakening.Tests
{
    /// <summary>
    /// Rules from the Resonance Meter spec v0.1. These run in Unity's Test Runner (Edit Mode)
    /// and also outside Unity via tools/ResonanceTests (dotnet test), since Core has no engine references.
    /// </summary>
    public class ResonanceModelTests
    {
        static ResonanceTuning T() => new ResonanceTuning();

        static void Run(ResonanceModel m, float seconds, MotionSample motion, float step = 0.05f)
        {
            for (float s = 0f; s < seconds; s += step) m.Tick(step, motion);
        }

        [Test]
        public void ResonanceIsCoherenceMinusDistortion()
        {
            var m = new ResonanceModel(T());
            Assert.AreEqual(35f, m.Coherence, 1e-4); // 35 + M(0)
            Assert.AreEqual(0f, m.Distortion, 1e-4);
            m.Apply(ResonanceAct.Reactive);
            Assert.AreEqual(34f, m.Coherence, 1e-4);
            Assert.AreEqual(12f, m.Distortion, 1e-4);
            Assert.AreEqual(22f, m.Resonance, 1e-4);
        }

        [Test]
        public void NoIdleCoherenceDecay()
        {
            var m = new ResonanceModel(T());
            float c = m.Coherence;
            Run(m, 600f, MotionSample.Moving); // ten minutes of exploring
            Run(m, 600f, MotionSample.Still);  // ten minutes idle, no breath input
            Assert.AreEqual(c, m.Coherence, 1e-4);
        }

        [Test]
        public void StillnessNeedsBreathAndRespectsCeiling()
        {
            var t = T();
            var m = new ResonanceModel(t, maturity: 30f); // starts at C 65
            Run(m, 30f, MotionSample.Still);
            Assert.AreEqual(65f, m.Coherence, 1e-3, "no breath input, no stillness gain");

            float cycle = t.BreathCycleSeconds;
            for (int i = 0; i < 40; i++)
            {
                m.BreathCycle(cycle * 0.41f, cycle * 0.59f * (1f + 0.01f * (i % 5)));
                Run(m, cycle, MotionSample.Still);
            }
            Assert.LessOrEqual(m.Coherence, t.stillnessCeiling + 1e-3);
        }

        [Test]
        public void DistortionDecaysWithHalfLife()
        {
            var m = new ResonanceModel(T());
            m.Apply(ResonanceAct.Harm);
            Assert.AreEqual(30f, m.Distortion, 1e-4);
            Run(m, 2f, MotionSample.Moving);   // decay delay
            Run(m, 8f, MotionSample.Moving);   // one half-life
            Assert.AreEqual(15f, m.Distortion, 0.5f);
        }

        [Test]
        public void AstralModeDecaysDistortionFaster()
        {
            var a = new ResonanceModel(T());
            var b = new ResonanceModel(T()) { InAstral = true };
            a.Apply(ResonanceAct.Aggressive);
            b.Apply(ResonanceAct.Aggressive);
            Run(a, 10f, MotionSample.Moving);
            Run(b, 10f, MotionSample.Moving);
            Assert.Less(b.Distortion, a.Distortion);
        }

        [Test]
        public void ReactivitySpiralEscalatesAndPacedBreathResetsIt()
        {
            var t = T();
            var m = new ResonanceModel(t);
            m.Apply(ResonanceAct.Reactive);
            m.Apply(ResonanceAct.Reactive);
            Assert.AreEqual(1.25f, m.SpiralMultiplier, 1e-4);
            Assert.AreEqual(12f + 15f, m.Distortion, 1e-3);
            m.BreathCycle(t.BreathCycleSeconds * 0.4f, t.BreathCycleSeconds * 0.6f);
            Assert.AreEqual(1f, m.SpiralMultiplier, 1e-4);
        }

        [Test]
        public void CompassionCountsOncePerKey()
        {
            var m = new ResonanceModel(T());
            Assert.IsTrue(m.Apply(ResonanceAct.Patient, "teo/encounter-1"));
            float c = m.Coherence;
            Assert.IsFalse(m.Apply(ResonanceAct.Patient, "teo/encounter-1"));
            Assert.AreEqual(c, m.Coherence, 1e-4);
        }

        [Test]
        public void HarmThenRepairIsAlwaysNetNegative()
        {
            var m = new ResonanceModel(T());
            float c0 = m.Coherence;
            m.Apply(ResonanceAct.Harm, "teo");
            int id = m.LastHarmId;
            Assert.IsTrue(m.Repair(id));
            Assert.IsFalse(m.Repair(id));
            Assert.Less(m.Coherence, c0);
            Assert.AreEqual(15f, m.Distortion, 1e-3);
        }

        [Test]
        public void KnotUntangledClearsDistortionToResidueFloor()
        {
            var m = new ResonanceModel(T(), karmicResidue: 5f);
            m.Apply(ResonanceAct.Aggressive);
            Assert.IsTrue(m.UntangleKnot("teo"));
            Assert.AreEqual(5f, m.Distortion, 1e-4);
            Assert.AreEqual(1, m.KnotsUntangled);
        }

        [Test]
        public void CoherenceRecoversTowardFloorAfterHarm()
        {
            var t = T();
            var m = new ResonanceModel(t);
            for (int i = 0; i < 4; i++) m.Apply(ResonanceAct.Harm); // C 35 -> 3
            Assert.Less(m.Coherence, m.CoherenceFloor);
            Run(m, 600f, MotionSample.Moving);
            Assert.AreEqual(m.CoherenceFloor, m.Coherence, 1e-3);
        }

        [Test]
        public void BandHysteresisPreventsFlicker()
        {
            var t = T();
            var tracker = new BandTracker(t, 41f);
            Assert.AreEqual(ResonanceBand.Settled, tracker.Current);
            tracker.Update(38.5f);
            Assert.AreEqual(ResonanceBand.Settled, tracker.Current, "within 3 points of the boundary");
            tracker.Update(36.9f);
            Assert.AreEqual(ResonanceBand.Clouded, tracker.Current);
            tracker.Update(40f);
            Assert.AreEqual(ResonanceBand.Settled, tracker.Current);
        }

        [Test]
        public void BinduGateNeedsSixtySecondsOfNearZeroDistortion()
        {
            var t = T();
            var gate = ResonanceGate.BinduEntry(t);
            for (int i = 0; i < 59; i++) gate.Update(96f, 1f, 1f);
            Assert.AreEqual(GateState.Charging, gate.State);
            gate.Update(96f, 3f, 1f);
            Assert.AreEqual(GateState.Closed, gate.State, "D above 2 resets the hold");
            for (int i = 0; i < 60; i++) gate.Update(96f, 1f, 1f);
            Assert.AreEqual(GateState.Open, gate.State);
            gate.Update(91f, 1f, 1f);
            Assert.AreEqual(GateState.Open, gate.State, "closes only 5 below entry");
            gate.Update(89.9f, 1f, 1f);
            Assert.AreEqual(GateState.Closed, gate.State);
        }

        [Test]
        public void LifeReviewCarriesMaturityAndResidue()
        {
            var t = T();
            var m = new ResonanceModel(t, maturity: 10f); // C 45
            m.Apply(ResonanceAct.Harm, "stranger");       // unrepaired
            Run(m, 60f, MotionSample.Moving);
            var r = LifeReview.Compute(m);
            Assert.GreaterOrEqual(r.MaturityDelta, t.maturityDeltaMin);
            Assert.LessOrEqual(r.MaturityDelta, t.maturityDeltaMax);
            Assert.AreEqual(5f, r.NewResidue, 1e-4);
            var next = LifeReview.NextLife(t, r);
            Assert.AreEqual(35f + r.NewMaturity, next.Coherence, 1e-4);
            Assert.AreEqual(5f, next.Distortion, 1e-4, "residue is a D floor");
        }

        [Test]
        public void PauseFreezesEverything()
        {
            var m = new ResonanceModel(T());
            m.Apply(ResonanceAct.Harm);
            m.Paused = true;
            float d = m.Distortion;
            Run(m, 30f, MotionSample.Moving);
            Assert.AreEqual(d, m.Distortion, 1e-4);
            Assert.IsFalse(m.Apply(ResonanceAct.Patient, "x"));
        }

        [Test]
        public void AstralTimeSlowsButNeverFreezes()
        {
            Assert.AreEqual(0.15f, AstralTime.TimeScaleFor(1f, new AstralTuning().astralTimeScale, false), 1e-5);
            Assert.AreEqual(1f, AstralTime.TimeScaleFor(0f, 0.15f, false), 1e-5);
            Assert.AreEqual(0f, AstralTime.TimeScaleFor(1f, 0.15f, true), 1e-5);
        }
    }
}
