using System.Collections.Generic;
using Awakening.Core;
using Awakening.Core.Sanctuary;
using NUnit.Framework;

namespace Awakening.Tests
{
    /// <summary>Horizon Sanctuary rules (GDD 3.4, Scene 3). Engine-free, so they also run with dotnet test.</summary>
    public class HorizonSanctuaryTests
    {
        static readonly GroundPoint[] Echoes =
        {
            new GroundPoint(-30f, -4f), new GroundPoint(-12f, -4f), new GroundPoint(8f, -4f), new GroundPoint(28f, -4f),
        };
        static readonly GroundPoint Farewell = new GroundPoint(46f, -3f);

        static SanctuarySession Session(SanctuaryMemory memory = null, ResonanceModel model = null) =>
            new SanctuarySession(SanctuaryContent.Nani(), new SanctuaryTuning(), Echoes, Farewell, memory ?? new SanctuaryMemory(), model);

        static void Run(SanctuarySession s, float seconds, GroundPoint player, GroundPoint companion, bool breathing = false, float step = 0.1f)
        {
            for (float t = 0f; t < seconds; t += step) s.Tick(step, player, companion, breathing);
        }

        static void Meet(SanctuarySession s) => s.Tick(0.1f, new GroundPoint(0f, 0f), new GroundPoint(1f, 0f), false);

        /// <summary>Stand at echo i together until it is kept. Returns the seconds it took.</summary>
        static float KeepEcho(SanctuarySession s, int i, bool breathing = false)
        {
            var at = Echoes[i];
            var p = new GroundPoint(at.X + 1f, at.Z);
            var c = new GroundPoint(at.X - 1f, at.Z);
            float t = 0f;
            while (!s.IsKept(i) && t < 120f)
            {
                s.Tick(0.1f, p, c, breathing);
                t += 0.1f;
            }
            return t;
        }

        [Test]
        public void MeetingHappensWhenThePlayerReachesTheLovedOne()
        {
            var s = Session();
            bool met = false;
            s.Met += () => met = true;
            s.Tick(0.1f, new GroundPoint(0f, 0f), new GroundPoint(10f, 0f), false);
            Assert.AreEqual(SanctuaryPhase.Arrival, s.Phase);
            Assert.AreEqual(CompanionIntent.WaitByWater, s.Intent);
            s.Tick(0.1f, new GroundPoint(7f, 0f), new GroundPoint(10f, 0f), false);
            Assert.IsTrue(met);
            Assert.AreEqual(SanctuaryPhase.Together, s.Phase);
        }

        [Test]
        public void LovedOneLeadsWaitsAndComesBack()
        {
            var s = Session();
            Meet(s);
            var companion = new GroundPoint(-40f, -4f);

            s.Tick(0.1f, new GroundPoint(-42f, -4f), companion, false);
            Assert.AreEqual(CompanionIntent.Lead, s.Intent);
            Assert.AreEqual(0, s.TargetEcho);
            Assert.Greater(s.CompanionSpeed, 0f);

            s.Tick(0.1f, new GroundPoint(-50f, -4f), companion, false); // 10 m behind
            Assert.AreEqual(CompanionIntent.Wait, s.Intent);
            Assert.AreEqual(0f, s.CompanionSpeed);

            s.Tick(0.1f, new GroundPoint(-60f, -4f), companion, false); // 20 m away
            Assert.AreEqual(CompanionIntent.ComeBack, s.Intent);
            Assert.Less(GroundPoint.Distance(s.CompanionTarget, new GroundPoint(-60f, -4f)), 3f);
        }

        [Test]
        public void MemoryFormsOnlyWhenBothAreThere()
        {
            var s = Session();
            Meet(s);
            var at = Echoes[0];
            Run(s, 30f, new GroundPoint(at.X, at.Z), new GroundPoint(at.X + 10f, at.Z));
            Assert.AreEqual(0f, s.Bloom(0), 1e-5);
            Assert.IsFalse(s.IsKept(0));

            Run(s, 5f, new GroundPoint(at.X, at.Z), new GroundPoint(at.X + 1f, at.Z));
            Assert.Greater(s.Bloom(0), 0.2f);
            Assert.AreEqual(0, s.ActiveEcho);
        }

        [Test]
        public void BreathingWithAMemoryHelpsItFormSooner()
        {
            var calm = Session();
            Meet(calm);
            float plain = KeepEcho(calm, 0);
            var breath = Session();
            Meet(breath);
            float withBreath = KeepEcho(breath, 0, breathing: true);
            Assert.AreEqual(14f, plain, 0.25f);
            Assert.Less(withBreath, plain * 0.7f);
        }

        [Test]
        public void SteppingAwayFadesSlowlyAndLinesNeverRepeat()
        {
            var s = Session();
            Meet(s);
            var lines = new List<string>();
            s.EchoLine += (i, line) => lines.Add(line);
            var at = Echoes[1];
            var p = new GroundPoint(at.X, at.Z);
            var c = new GroundPoint(at.X + 1f, at.Z);

            Run(s, 7f, p, c);
            float half = s.Bloom(1);
            int shown = lines.Count;
            Assert.Greater(shown, 0);

            Run(s, 1f, new GroundPoint(at.X + 20f, at.Z), c); // a moment away
            Assert.Greater(s.Bloom(1), half - 0.1f, "nothing resets at once");

            Run(s, 60f, p, c);
            Assert.IsTrue(s.IsKept(1));
            Assert.AreEqual(SanctuaryContent.Nani().Echoes[1].Lines.Length, lines.Count);
            CollectionAssert.AllItemsAreUnique(lines);
        }

        [Test]
        public void NeverGated_FracturedPlayerGetsTheSameVisit()
        {
            var t = new ResonanceTuning();
            var model = new ResonanceModel(t);
            model.Apply(ResonanceAct.Harm);
            model.Apply(ResonanceAct.Harm);
            Assert.AreEqual(ResonanceBand.Fractured, model.Band);

            var low = Session(model: model);
            Meet(low);
            var high = Session();
            Meet(high);
            Assert.AreEqual(KeepEcho(high, 2), KeepEcho(low, 2), 1e-3);
            Assert.IsTrue(low.OpenFarewell());
        }

        [Test]
        public void KeptMemoryIsSelfCompassionOncePerLife()
        {
            var t = new ResonanceTuning();
            var model = new ResonanceModel(t);
            var memory = new SanctuaryMemory();
            var s = Session(memory, model);
            Meet(s);
            float c0 = model.Coherence;
            KeepEcho(s, 0);
            Assert.AreEqual(c0 + t.selfCompassionCoherence, model.Coherence, 1e-3);

            // Coming back later in the same life: the memory is already kept and pays nothing again.
            var again = Session(memory, model);
            Assert.IsTrue(again.IsKept(0));
            Assert.AreEqual(1f, again.Bloom(0));
            Assert.IsTrue(again.IsRevisit);
            float c1 = model.Coherence;
            Meet(again);
            KeepEcho(again, 0);
            Assert.AreEqual(c1, model.Coherence, 1e-3);
        }

        [Test]
        public void GriefIsNeverPunished()
        {
            var model = new ResonanceModel(new ResonanceTuning());
            var s = Session(model: model);
            float c = model.Coherence, d = model.Distortion;
            Meet(s);
            Run(s, 60f, new GroundPoint(-80f, 0f), new GroundPoint(-40f, -4f)); // wander off
            Run(s, 60f, new GroundPoint(0f, -20f), new GroundPoint(0f, -20f));   // stand still somewhere
            for (int i = 0; i < Echoes.Length; i++) KeepEcho(s, i);
            s.OpenFarewell();
            s.SayFarewell(1);
            Assert.GreaterOrEqual(model.Coherence, c);
            Assert.LessOrEqual(model.Distortion, d + 1e-4);
        }

        [Test]
        public void RevisitLeadsToTheNextUnkeptMemory()
        {
            var memory = new SanctuaryMemory();
            var s = Session(memory);
            Meet(s);
            KeepEcho(s, 0);
            KeepEcho(s, 1);

            var next = Session(memory);
            Meet(next);
            next.Tick(0.1f, new GroundPoint(-40f, -4f), new GroundPoint(-39f, -4f), false);
            Assert.AreEqual(2, next.TargetEcho);
        }

        [Test]
        public void LovedOneFollowsThePlayerToANearbyMemory()
        {
            var s = Session();
            Meet(s);
            s.Tick(0.1f, new GroundPoint(26f, -4f), new GroundPoint(23f, -4f), false);
            Assert.AreEqual(3, s.TargetEcho);
        }

        [Test]
        public void AllKeptLeadsToTheFarewellSpot()
        {
            var s = Session();
            Meet(s);
            for (int i = 0; i < Echoes.Length; i++) KeepEcho(s, i);
            Assert.IsTrue(s.AllKept);
            s.Tick(0.1f, new GroundPoint(30f, -4f), new GroundPoint(31f, -4f), false);
            Assert.AreEqual(-1, s.TargetEcho);
            Assert.AreEqual(CompanionIntent.Lead, s.Intent);
            Assert.Greater(s.CompanionTarget.X, 40f);
        }

        [Test]
        public void FarewellIsOpenFromTheStartAndCanWait()
        {
            var model = new ResonanceModel(new ResonanceTuning());
            var s = Session(model: model);
            Assert.IsFalse(s.OpenFarewell(), "meet first");
            Meet(s);
            Assert.IsTrue(s.OpenFarewell());
            s.NotYet();
            Assert.AreEqual(SanctuaryPhase.Together, s.Phase);

            Assert.IsTrue(s.OpenFarewell());
            float c = model.Coherence;
            string reply = s.SayFarewell(0);
            Assert.IsNotEmpty(reply);
            Assert.AreEqual(SanctuaryPhase.Afterglow, s.Phase);
            Assert.IsTrue(s.Memory.FarewellSaid);
            Assert.Greater(model.Coherence, c);
            Assert.IsNull(s.SayFarewell(0), "said once");
            s.Tick(0.1f, new GroundPoint(0f, 0f), new GroundPoint(1f, 0f), false);
            Assert.AreEqual(CompanionIntent.Rise, s.Intent);
        }

        [Test]
        public void SittingTogetherHoldsUntilThePlayerWalksAway()
        {
            var s = Session();
            Meet(s);
            var p = new GroundPoint(-20f, -6f);
            s.SitTogether(p);
            s.Tick(0.1f, p, new GroundPoint(-19f, -6f), false);
            Assert.AreEqual(CompanionIntent.Sit, s.Intent);
            s.Tick(0.1f, new GroundPoint(-16f, -6f), new GroundPoint(-19f, -6f), false);
            Assert.AreNotEqual(CompanionIntent.Sit, s.Intent);
        }

        [Test]
        public void HoldGestureFiresOnceAndBrushesDoNothing()
        {
            var h = new HoldGesture(1.5f);
            Assert.IsFalse(h.Update(true, 1f));
            Assert.IsFalse(h.Update(false, 0.1f));
            Assert.AreEqual(0f, h.Progress01);
            Assert.IsFalse(h.Update(true, 1f));
            Assert.IsTrue(h.Update(true, 0.6f));
            Assert.IsFalse(h.Update(true, 5f), "fires once per hold");
        }

        [Test]
        public void ContentStaysGentle()
        {
            // Guard rails for anyone writing Sanctuary content (see SanctuaryContent). Lower-case substrings.
            string[] banned =
            {
                " die", "died", "dying", "death", "dead", "kill", "funeral", "grave", "coffin", "hospital", "illness",
                "accident", "blood", "hurt", "hit ", "wound", "come with me", "join me", "follow me", "into the water",
                "into the sea", "infant", "baby",
            };
            for (int life = 1; life <= new ResonanceTuning().livesPerPlaythrough; life++)
            {
                var c = SanctuaryContent.ForLife(life);
                Assert.IsNotNull(c);
                var text = new List<string> { c.ContentNote, c.ArrivalHint, c.SitLine, c.FarewellPrompt, c.AfterFarewellHint, c.LanternHint, c.LeavingLine, c.LovedOne.InnerState };
                text.AddRange(c.Greeting);
                text.AddRange(c.RevisitGreeting);
                text.AddRange(c.FarewellRise);
                foreach (var f in c.FarewellChoices) { text.Add(f.Text); text.Add(f.Reply); }
                var ids = new HashSet<string>();
                foreach (var e in c.Echoes)
                {
                    Assert.IsTrue(ids.Add(e.Id), "unique echo ids");
                    Assert.Greater(e.Lines.Length, 0);
                    text.Add(e.Title);
                    text.Add(e.Keepsake);
                    text.AddRange(e.Lines);
                }
                foreach (var line in text)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(line));
                    string lower = " " + line.ToLowerInvariant();
                    foreach (var word in banned)
                        Assert.IsFalse(lower.Contains(word), $"'{word}' in: {line}");
                }
                StringAssert.Contains("hold Q", c.ContentNote, "the content note says how to leave");
            }
        }
    }
}
