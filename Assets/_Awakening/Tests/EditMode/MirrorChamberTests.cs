using System.Linq;
using Awakening.Core;
using Awakening.Core.Mirror;
using NUnit.Framework;

namespace Awakening.Tests
{
    /// <summary>Mirror Chamber (GDD Scene 2) rules, ported from the browser prototype and tied to the Resonance spec v0.1.</summary>
    public class MirrorChamberTests
    {
        static MirrorTuning MT() => new MirrorTuning();
        static ResonanceModel Model() => new ResonanceModel(new ResonanceTuning());

        static MirrorChamberSession NewSession(ResonanceModel m = null, MirrorPractice p = null) =>
            new MirrorChamberSession(MT(), m ?? Model(), p ?? new MirrorPractice());

        static void Dissolve(MirrorChamberSession s, ThoughtInstance th, bool informed = false)
        {
            if (informed) s.SeeOrigin(th);
            Assert.IsTrue(s.Answer(th, informed ? ThoughtAnswer.Informed : ThoughtAnswer.Kind));
            while (th.State == ThoughtState.Met) s.OnBreathCycle(BreathQuality.Paced, still: true);
        }

        static void ClearRoom(MirrorChamberSession s)
        {
            foreach (var th in s.Thoughts) Dissolve(s, th);
            s.Tick(0.1f, 10f);
        }

        [Test]
        public void FirstVisitHasThreeThoughtsAndLaterVisitsMore()
        {
            Assert.AreEqual(3, NewSession().Thoughts.Count);
            Assert.AreEqual(4, NewSession(p: new MirrorPractice { visits = 1 }).Thoughts.Count);
            Assert.AreEqual(5, NewSession(p: new MirrorPractice { visits = 3 }).Thoughts.Count);
            Assert.AreEqual(5, NewSession(p: new MirrorPractice { visits = 40 }).Thoughts.Count);
        }

        [Test]
        public void VisitPlanBringsLeastMetThoughtsAndAlternatesOrigins()
        {
            var p = new MirrorPractice();
            var first = MirrorVisitPlan.Pick(p, MT()).Select(x => x.Thought.Id).ToList();
            foreach (var id in first) p.RecordMet(id);
            p.visits = 1;
            var second = MirrorVisitPlan.Pick(p, MT());
            Assert.IsFalse(second.Any(x => first.Contains(x.Thought.Id)), "unmet thoughts come first");

            var again = new MirrorPractice();
            again.RecordMet("mess");
            Assert.AreEqual(1, again.MetCount("mess"));
            var plan = MirrorVisitPlan.Pick(again, MT(), new[] { MirrorContent.Thoughts[0] });
            Assert.AreEqual(1, plan[0].Variant, "the second meeting uses the other origin");
        }

        [Test]
        public void HuesCycleThroughSevenAndKeepsakesRotate()
        {
            Assert.AreEqual(7, MirrorContent.Hues.Count);
            Assert.AreEqual("gold", MirrorVisitPlan.HueFor(0).Name);
            Assert.AreEqual("gold", MirrorVisitPlan.HueFor(7).Name);
            Assert.AreEqual(7, MirrorVisitPlan.HuesGathered(12));
            Assert.AreNotEqual(MirrorVisitPlan.KeepsakeFor(0), MirrorVisitPlan.KeepsakeFor(1));
            Assert.AreEqual(36, MirrorVisitPlan.MonolithCount(50));
        }

        [Test]
        public void AgreeingIsSelfJudgmentAndAddsWeight()
        {
            var m = Model();
            var s = NewSession(m);
            var th = s.Thoughts[0];
            float before = s.TotalMass;
            Assert.IsTrue(s.Answer(th, ThoughtAnswer.Agree));
            Assert.AreEqual(12f, m.Distortion, 1e-4, "tagged Reactive (spec: judgment)");
            Assert.Greater(s.TotalMass, before);
            for (int i = 0; i < 10; i++) s.Answer(th, ThoughtAnswer.Agree);
            Assert.AreEqual(MT().maxMass, th.Mass, 1e-4);
            Assert.AreEqual(ThoughtState.Heavy, th.State);
            Assert.GreaterOrEqual(s.SpeedMultiplier, MT().minSpeedMultiplier);
        }

        [Test]
        public void PushedAwayThoughtsDriftBackOnWorldTime()
        {
            var m = Model();
            var s = NewSession(m);
            var th = s.Thoughts[0];
            float c = m.Coherence;
            s.Answer(th, ThoughtAnswer.PushAway);
            Assert.AreEqual(c, m.Coherence, 1e-4, "Neutral, like walking away");
            Assert.AreEqual(0f, m.Distortion, 1e-4);
            Assert.AreEqual(ThoughtState.Away, th.State);

            ThoughtInstance returned = null;
            s.ThoughtReturned += t => returned = t;
            s.Tick(worldDt: 19f, realDt: 100f);
            Assert.AreEqual(ThoughtState.Away, th.State, "real time alone does not bring it back");
            s.Tick(worldDt: 1.5f, realDt: 0f);
            Assert.AreEqual(ThoughtState.Heavy, th.State);
            Assert.AreSame(th, returned);
        }

        [Test]
        public void KindAnswerDissolvesAfterTwoBreathsAsSelfCompassion()
        {
            var m = Model();
            var s = NewSession(m);
            var th = s.Thoughts[0];
            s.Answer(th, ThoughtAnswer.Kind);
            Assert.AreEqual(ThoughtState.Met, th.State);
            float c = m.Coherence;
            Assert.AreEqual(BreathUse.Thoughts, s.OnBreathCycle(BreathQuality.Paced, true));
            Assert.AreEqual(ThoughtState.Met, th.State);
            Assert.AreEqual(c, m.Coherence, 1e-4, "answering alone moves nothing; dissolving does");
            s.OnBreathCycle(BreathQuality.Paced, true);
            Assert.AreEqual(ThoughtState.Dissolving, th.State);
            Assert.AreEqual(c + 3f, m.Coherence, 1e-4);
            Assert.AreEqual(1, s.Practice.MetCount(th.Thought.Id));
            s.Tick(0f, 2.6f);
            Assert.AreEqual(ThoughtState.Gone, th.State);
        }

        [Test]
        public void SeeingTheOriginGivesNoGainButTheInformedAnswerTakesOneBreathAndPaysMore()
        {
            var m = Model();
            var s = NewSession(m);
            var th = s.Thoughts[0];
            Assert.IsFalse(s.Answer(th, ThoughtAnswer.Informed), "not offered before the origin is seen");
            Assert.IsFalse(s.SeeOrigin(th, readable: false), "too clouded below the thread-inspection gate");
            float c = m.Coherence;
            Assert.IsTrue(s.SeeOrigin(th));
            Assert.AreEqual(c, m.Coherence, 1e-4);
            Assert.IsFalse(s.SeeOrigin(th), "only the first look counts");
            CollectionAssert.Contains(s.AnswersFor(th), ThoughtAnswer.Informed);
            CollectionAssert.DoesNotContain(s.AnswersFor(th), ThoughtAnswer.Kind);

            s.Answer(th, ThoughtAnswer.Informed);
            s.OnBreathCycle(BreathQuality.Paced, true);
            Assert.AreEqual(ThoughtState.Dissolving, th.State);
            Assert.AreEqual(c + 4.5f, m.Coherence, 1e-4, "SelfCompassion x informed multiplier");
        }

        [Test]
        public void EachFormPaysOnlyOncePerLife()
        {
            var m = Model();
            var p = new MirrorPractice();
            var a = NewSession(m, p);
            Dissolve(a, a.Thoughts[0]);
            float c = m.Coherence;
            var b = new MirrorChamberSession(MT(), m, new MirrorPractice(), new[] { a.Thoughts[0].Thought });
            Dissolve(b, b.Thoughts[0], informed: true);
            Assert.AreEqual(c, m.Coherence, 1e-4);
            Assert.AreEqual(ThoughtState.Dissolving, b.Thoughts[0].State, "the practice still happens");
        }

        [Test]
        public void BreathWhileMovingOrOffPaceDoesNotCountButLooseDoes()
        {
            var s = NewSession();
            var th = s.Thoughts[0];
            Assert.AreEqual(BreathUse.None, s.OnBreathCycle(BreathQuality.Paced, true), "nothing waiting yet");
            s.Answer(th, ThoughtAnswer.Kind);
            Assert.AreEqual(BreathUse.NotStill, s.OnBreathCycle(BreathQuality.Paced, still: false));
            Assert.AreEqual(BreathUse.None, s.OnBreathCycle(BreathQuality.None, true));
            Assert.AreEqual(0f, th.Progress, 1e-4);
            s.OnBreathCycle(BreathQuality.Loose, true);
            s.OnBreathCycle(BreathQuality.Loose, true);
            Assert.AreEqual(ThoughtState.Dissolving, th.State, "auto-pace (loose cycles) can finish the scene");
        }

        [Test]
        public void MirrorOpensOnlyWhenClearAndDeepGateOpen()
        {
            var s = NewSession();
            Assert.IsFalse(s.CanStepThrough(GateState.Open));
            int cleared = 0;
            s.RoomCleared += () => cleared++;
            ClearRoom(s);
            Assert.AreEqual(MirrorPhase.Clear, s.Phase);
            Assert.AreEqual(1, cleared);
            Assert.AreEqual(1f, s.ClearedFraction, 1e-4);
            Assert.AreEqual(0f, s.TotalMass, 1e-4);
            Assert.IsFalse(s.StepThrough(GateState.Charging));
            Assert.IsTrue(s.StepThrough(GateState.Open));
            Assert.AreEqual(MirrorPhase.Hall, s.Phase);
        }

        [Test]
        public void ThreeBreathsOnTheDaisReachTheLightAndRecordTheVisit()
        {
            var m = Model();
            var p = new MirrorPractice();
            var s = NewSession(m, p);
            ClearRoom(s);
            s.StepThrough(GateState.Open);
            Assert.AreEqual(BreathUse.None, s.OnBreathCycle(BreathQuality.Paced, true, onDais: false));
            bool finale = false;
            s.Finale += () => finale = true;
            s.OnBreathCycle(BreathQuality.Paced, true, onDais: true);
            s.OnBreathCycle(BreathQuality.Paced, true, onDais: true);
            Assert.IsFalse(finale);
            int knots = m.KnotsUntangled;
            s.OnBreathCycle(BreathQuality.Paced, true, onDais: true);
            Assert.IsTrue(finale);
            Assert.AreEqual(MirrorPhase.Finale, s.Phase);
            Assert.AreEqual(1, p.visits);
            Assert.AreEqual(knots + 1, m.KnotsUntangled, "the scene objective counts in the life review");

            var next = NewSession(m, p);
            Assert.AreEqual(1, next.Visit);
            Assert.AreEqual("rose", next.Hue.Name);
        }
    }
}
