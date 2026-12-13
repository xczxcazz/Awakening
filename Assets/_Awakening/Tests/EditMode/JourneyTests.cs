using System.Collections.Generic;
using Awakening.Core;
using Awakening.Core.Journey;
using NUnit.Framework;

namespace Awakening.Tests
{
    /// <summary>Game flow (life, passage, next life), saves and the Resonance snapshot.</summary>
    public class JourneyTests
    {
        static ResonanceTuning T() => new ResonanceTuning();

        [Test]
        public void NewJourneyOpensLifeOneThenTheMarketplace()
        {
            var s = JourneyFlow.NewJourney();
            Assert.AreEqual(1, s.life);
            Assert.AreEqual(JourneyStep.LifeOpening, s.step);
            Assert.IsNull(JourneyFlow.SceneFor(s));
            JourneyFlow.Advance(s);
            Assert.AreEqual(JourneyStep.Chapter, s.step);
            Assert.AreEqual(GameScenes.Marketplace, JourneyFlow.SceneFor(s));
            Assert.IsTrue(JourneyFlow.IsLastChapter(s));
        }

        [Test]
        public void LifeOnePassesThroughReleaseReviewSanctuaryIntoLifeTwo()
        {
            var s = JourneyFlow.NewJourney();
            var steps = new List<JourneyStep>();
            for (int i = 0; i < 9; i++)
            {
                JourneyFlow.Advance(s);
                steps.Add(s.step);
            }
            CollectionAssert.AreEqual(new[]
            {
                JourneyStep.Chapter, JourneyStep.LifeClosing, JourneyStep.Release, JourneyStep.Review,
                JourneyStep.Sanctuary, JourneyStep.Rebirth, JourneyStep.LifeOpening, JourneyStep.Chapter, JourneyStep.LifeClosing,
            }, steps);
            Assert.AreEqual(2, s.life);
        }

        [Test]
        public void PassageScenesAreTheAkashicRecordThenTheSanctuary()
        {
            var s = new GameSave { step = JourneyStep.Review };
            Assert.AreEqual(GameScenes.AkashicRecord, JourneyFlow.SceneFor(s));
            s.step = JourneyStep.Sanctuary;
            Assert.AreEqual(GameScenes.HorizonSanctuary, JourneyFlow.SceneFor(s));
            s.step = JourneyStep.Release;
            Assert.IsNull(JourneyFlow.SceneFor(s), "release is a full-screen passage, not a scene");
        }

        [Test]
        public void AllSevenLivesPlayThroughToTheBindu()
        {
            var s = JourneyFlow.NewJourney();
            var shores = new List<int>();
            var lives = new List<int>();
            for (int guard = 0; guard < 200 && s.step != JourneyStep.Complete; guard++)
            {
                Assert.AreNotEqual(JourneyStep.ToBeContinued, s.step, "every life is written now");
                if (s.step == JourneyStep.LifeOpening) lives.Add(s.life);
                if (s.step == JourneyStep.Sanctuary) shores.Add(s.life);
                if (JourneyFlow.IsSceneStep(s.step)) Assert.IsNotNull(JourneyFlow.SceneFor(s), s.step + " in life " + s.life);
                JourneyFlow.Advance(s);
            }
            Assert.AreEqual(JourneyStep.Complete, s.step);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6, 7 }, lives);
            CollectionAssert.AreEqual(new[] { 1, 2, 4, 5, 7 }, shores, "lives with a loved one written for the shore");
            Assert.AreEqual(GameScenes.BinduSingularity, JourneyFlow.SceneFor(s), "Continue after the ending opens the Bindu");
            JourneyFlow.Advance(s);
            Assert.AreEqual(JourneyStep.Complete, s.step, "complete stays complete");
            Assert.AreEqual(7, s.records.Count);
        }

        [Test]
        public void TheLastLifeGoesToTheBinduThenTheLanternThenTheEnding()
        {
            var s = new GameSave { life = 7, step = JourneyStep.Sanctuary };
            var steps = new List<JourneyStep>();
            for (int i = 0; i < 4; i++)
            {
                JourneyFlow.Advance(s);
                steps.Add(s.step);
            }
            CollectionAssert.AreEqual(new[] { JourneyStep.Bindu, JourneyStep.Lantern, JourneyStep.Ending, JourneyStep.Complete }, steps);
            s.step = JourneyStep.Lantern;
            StringAssert.Contains("You are the Lantern", string.Join(" ", PassageText.Lines(s)));
        }

        [Test]
        public void ReviewCarriesMaturityAndResidueIntoTheNextLifeOnly()
        {
            var t = T();
            var model = new ResonanceModel(t);
            model.Apply(ResonanceAct.InformedCompassion, "knot/teo");
            model.UntangleKnot("knot/teo");
            for (int i = 0; i < 600; i++) model.Tick(0.1f, MotionSample.Moving);

            var s = new GameSave { step = JourneyStep.Chapter };
            s.SetFlag("teo.untangled");
            var record = JourneyFlow.CloseLife(s, model);
            Assert.AreEqual(1, record.knotsUntangled);
            Assert.Greater(record.maturityDelta, 0);
            Assert.Contains("teo.untangled", record.flags);

            JourneyFlow.Advance(s); // closing
            JourneyFlow.Advance(s); // release
            JourneyFlow.Advance(s); // review
            JourneyFlow.Advance(s); // sanctuary
            JourneyFlow.Advance(s); // rebirth
            JourneyFlow.Advance(s); // life 2 opening
            Assert.AreEqual(2, s.life);
            Assert.AreEqual(record.nextMaturity, s.maturity, 1e-4);
            Assert.IsFalse(s.hasModel);
            Assert.IsEmpty(s.flags, "story flags belong to one life");

            var next = JourneyFlow.ModelFor(s, t);
            Assert.AreEqual(t.StartCoherenceFor(record.nextMaturity), next.Coherence, 1e-4);
        }

        [Test]
        public void ClosingWithoutAModelStillReachesTheNextLife()
        {
            var s = new GameSave { step = JourneyStep.LifeClosing, maturity = 4f };
            JourneyFlow.Advance(s);
            Assert.IsNotNull(s.RecordFor(1));
            Assert.AreEqual(4f, s.RecordFor(1).nextMaturity, 1e-4);
        }

        [Test]
        public void ClosingALifeTwiceKeepsOneRecord()
        {
            var s = new GameSave();
            JourneyFlow.CloseLife(s, null);
            JourneyFlow.CloseLife(s, null);
            Assert.AreEqual(1, s.records.Count);
        }

        [Test]
        public void SanitizeRepairsBrokenSaves()
        {
            var s = new GameSave { life = 42, step = (JourneyStep)99, chapter = 5, flags = null, records = null, model = null, hasModel = true, maturity = float.NaN };
            Assert.IsTrue(JourneyFlow.Sanitize(s));
            Assert.That(s.life, Is.InRange(1, LifeCatalog.LifeCount));
            Assert.IsNotNull(s.flags);
            Assert.IsNotNull(s.records);
            Assert.IsFalse(s.hasModel);
            Assert.AreEqual(0f, s.maturity);

            var bad = new GameSave { life = 1, step = JourneyStep.Chapter, chapter = 9 };
            JourneyFlow.Sanitize(bad);
            Assert.AreEqual(0, bad.chapter);

            var oldWait = new GameSave { life = 2, step = JourneyStep.ToBeContinued };
            JourneyFlow.Sanitize(oldWait);
            Assert.AreEqual(JourneyStep.Rebirth, oldWait.step, "a save waiting for Life 3 moves on now Life 3 is written");

            var strayBindu = new GameSave { life = 3, step = JourneyStep.Bindu };
            JourneyFlow.Sanitize(strayBindu);
            Assert.AreEqual(JourneyStep.Rebirth, strayBindu.step, "the Bindu comes only after the seventh life");

            var good = JourneyFlow.NewJourney();
            Assert.IsFalse(JourneyFlow.Sanitize(good));
        }

        [Test]
        public void DescribeUsesWordsNotTheMeter()
        {
            var s = JourneyFlow.NewJourney();
            JourneyFlow.Advance(s);
            Assert.AreEqual("Life 1 · Kai · The Lantern Market", JourneyFlow.Describe(s));
            s.step = JourneyStep.Review;
            StringAssert.Contains("Akashic", JourneyFlow.Describe(s));
        }

        [Test]
        public void EveryWrittenLifeOpensWithLinesAndScenesFromTheBuild()
        {
            for (int n = 1; n <= LifeCatalog.LifeCount; n++)
            {
                var life = LifeCatalog.Get(n);
                Assert.AreEqual(n, life.Number);
                if (!life.Playable) continue;
                Assert.IsNotEmpty(life.Opening, $"life {n}");
                foreach (var c in life.Chapters)
                    CollectionAssert.Contains(GameScenes.BuildOrder, c.Scene, $"life {n} chapter {c.Id}");
            }
            Assert.AreEqual(GameScenes.Title, GameScenes.BuildOrder[0], "the build starts on the title screen");
        }

        // ------------------------------------------------------------------ snapshot

        [Test]
        public void SnapshotRoundTripsTheMeterOnceKeysAndHarms()
        {
            var t = T();
            var m = new ResonanceModel(t, maturity: 6f, karmicResidue: 2f);
            m.Apply(ResonanceAct.Patient, "teo/encounter-1");
            m.Apply(ResonanceAct.Harm, "words/teo");
            int harm = m.LastHarmId;
            m.Apply(ResonanceAct.Harm, "words/stranger");
            m.Repair(harm);
            for (int i = 0; i < 100; i++) m.Tick(0.1f, MotionSample.Moving);

            var r = ResonanceModel.Restore(t, m.Capture());
            Assert.AreEqual(m.Coherence, r.Coherence, 1e-4);
            Assert.AreEqual(m.Distortion, r.Distortion, 1e-4);
            Assert.AreEqual(m.Maturity, r.Maturity, 1e-4);
            Assert.AreEqual(m.KarmicResidue, r.KarmicResidue, 1e-4);
            Assert.AreEqual(m.Band, r.Band);
            Assert.AreEqual(m.RepairedHarms, r.RepairedHarms);
            Assert.AreEqual(m.UnrepairedHarms, r.UnrepairedHarms);
            Assert.AreEqual(m.AverageResonance, r.AverageResonance, 1e-6);
            Assert.AreEqual(m.Elapsed, r.Elapsed, 1e-4);

            float c = r.Coherence;
            Assert.IsFalse(r.Apply(ResonanceAct.Patient, "teo/encounter-1"), "once-only acts stay used after a reload");
            Assert.AreEqual(c, r.Coherence, 1e-4);
            Assert.IsFalse(r.Repair(harm), "a repaired harm stays repaired");

            r.Apply(ResonanceAct.Harm, "words/again");
            Assert.Greater(r.LastHarmId, harm + 1, "new harm ids never collide with saved ones");
        }

        [Test]
        public void SnapshotRestoreClampsBadValues()
        {
            var t = T();
            var s = new ResonanceSnapshot { coherence = 500f, distortion = -9f, maturity = float.NaN, karmicResidue = 4f, lifeSeconds = -3, usedOnceKeys = null, harmIds = null, repairedHarms = new List<int> { 7 } };
            var m = ResonanceModel.Restore(t, s);
            Assert.AreEqual(t.coherenceMax, m.Coherence, 1e-4);
            Assert.AreEqual(4f, m.Distortion, 1e-4, "distortion never sits below the residue floor");
            Assert.AreEqual(0f, m.Maturity, 1e-4);
            Assert.AreEqual(0, m.RepairedHarms, "a repair with no matching harm is dropped");
        }
    }
}

namespace Awakening.Tests
{
    public class PassageTextTests
    {
        static readonly string[] Banned = { "kill", "suicide", "punch", "hit ", "blood", "weapon", "fight", "escape", "die young", "infant" };

        static System.Collections.Generic.IEnumerable<GameSave> AllPassages()
        {
            foreach (JourneyStep step in System.Enum.GetValues(typeof(JourneyStep)))
            for (int life = 1; life <= LifeCatalog.LifeCount; life++)
            foreach (var flags in new[] { new string[0], new[] { PassageText.Flags.TeoPatient }, new[] { PassageText.Flags.TeoUntangled, PassageText.Flags.VisitedSanctuary },
                new[] { PassageText.Flags.LenaLanterns, PassageText.Flags.LenaIDontKnow, PassageText.Flags.SolBridge, PassageText.Flags.SolListened, PassageText.Flags.SolBoundary,
                    PassageText.Flags.AmaKind, PassageText.Flags.AmaHonest, PassageText.Flags.BanyanEveryone, PassageText.Flags.NaniKite, PassageText.Flags.NaniTeo },
                new[] { PassageText.Flags.LenaDarkNight, PassageText.Flags.AmaContempt },
                new[] { PassageText.Flags.LenaRelocate, PassageText.Flags.AmaSilent } })
            {
                var s = new GameSave { life = life, step = step };
                foreach (var f in flags) s.SetFlag(f);
                yield return s;
            }
        }

        [Test]
        public void PassagesAreWordsOnlyAndHoldTheContentRules()
        {
            foreach (var s in AllPassages())
            foreach (var line in PassageText.Lines(s))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(line), $"{s.step} life {s.life}");
                foreach (char c in line) Assert.IsFalse(char.IsDigit(c), $"no numbers in passages: \"{line}\"");
                foreach (var b in Banned) StringAssert.DoesNotContain(b, line.ToLowerInvariant(), $"\"{line}\"");
            }
        }

        [Test]
        public void KaisLaterYearsFollowWhatHappenedWithTeo()
        {
            var plain = new GameSave { step = JourneyStep.LifeClosing };
            var kind = new GameSave { step = JourneyStep.LifeClosing };
            kind.SetFlag(PassageText.Flags.TeoUntangled);
            Assert.AreNotEqual(PassageText.Lines(plain)[0], PassageText.Lines(kind)[0]);
            StringAssert.Contains("old", string.Join(" ", PassageText.Lines(plain)), "a life closes in old age");
            StringAssert.Contains("old", string.Join(" ", PassageText.Lines(kind)));
        }

        [Test]
        public void OpeningHeadingNamesTheChakraAndCapacity()
        {
            Assert.AreEqual("Life 1 · Root · Steadiness", PassageText.Heading(new GameSave()));
            Assert.AreEqual("Life 2 · Sacral · Self-worth", PassageText.Heading(new GameSave { life = 2 }));
        }
    }
}

namespace Awakening.Tests
{
    public class AkashicReviewTests
    {
        static GameSave Reviewed(int knots, int repaired, int unrepaired, int delta, params string[] flags)
        {
            var s = new GameSave { step = JourneyStep.Review };
            var r = new LifeRecord { life = 1, knotsUntangled = knots, repairedHarms = repaired, unrepairedHarms = unrepaired, maturityDelta = delta };
            r.flags.AddRange(flags);
            s.records.Add(r);
            return s;
        }

        [Test]
        public void LifeOneReviewShowsTeosViewAndAThreadToMira()
        {
            var moments = AkashicReview.For(Reviewed(1, 0, 0, 2, PassageText.Flags.TeoUntangled));
            Assert.IsTrue(System.Array.Exists(moments, m => m.Viewpoint == "Teo's view"));
            Assert.IsTrue(System.Array.Exists(moments, m => System.Array.Exists(m.Lines, l => l.Contains("Mira"))));
            Assert.LessOrEqual(moments.Length, 5, "a short review: a handful of spheres");
        }

        [Test]
        public void TeosViewFollowsWhatTheCourierDid()
        {
            string View(params string[] flags) => string.Join(" ", System.Array.Find(AkashicReview.For(Reviewed(0, 0, 0, 0, flags)), m => m.Id == "teo.view").Lines);
            Assert.AreNotEqual(View(), View(PassageText.Flags.TeoPatient));
            Assert.AreNotEqual(View(PassageText.Flags.TeoPatient), View(PassageText.Flags.TeoUntangled));
        }

        [Test]
        public void ReviewNeverShowsNumbersOrJudges()
        {
            foreach (var s in new[] { Reviewed(0, 0, 0, 0), Reviewed(1, 1, 2, 3, PassageText.Flags.TeoUntangled, PassageText.Flags.VisitedSanctuary), new GameSave { life = 2, step = JourneyStep.Review } })
            foreach (var m in AkashicReview.For(s))
            foreach (var line in m.Lines)
            {
                foreach (char c in line) Assert.IsFalse(char.IsDigit(c), line);
                foreach (var word in new[] { "fail", "wrong", "bad ", "punish", "score" })
                    StringAssert.DoesNotContain(word, line.ToLowerInvariant(), line);
            }
        }

        [Test]
        public void LaterLivesReviewsHoldTheSameRules()
        {
            var flagSets = new[]
            {
                new string[0],
                new[] { PassageText.Flags.LenaIDontKnow, PassageText.Flags.LenaLanterns, PassageText.Flags.StoriesConnection, PassageText.Flags.SolListened, PassageText.Flags.SolBridge,
                    PassageText.Flags.AmaHonest, PassageText.Flags.AmaKind, PassageText.Flags.BanyanBlossom },
                new[] { PassageText.Flags.LenaDarkNight, PassageText.Flags.StoriesChance, PassageText.Flags.AmaContempt },
            };
            for (int life = 3; life <= LifeCatalog.LifeCount; life++)
            foreach (var flags in flagSets)
            {
                var s = new GameSave { life = life, step = JourneyStep.Review };
                var r = new LifeRecord { life = life, unrepairedHarms = 1 };
                r.flags.AddRange(flags);
                s.records.Add(r);
                var moments = AkashicReview.For(s);
                Assert.LessOrEqual(moments.Length, 5, "life " + life);
                Assert.Greater(moments.Length, 2, "life " + life);
                foreach (var m in moments)
                foreach (var line in m.Lines)
                {
                    foreach (char c in line) Assert.IsFalse(char.IsDigit(c), line);
                    foreach (var word in new[] { "fail", "wrong", "bad ", "punish", "score" })
                        StringAssert.DoesNotContain(word, line.ToLowerInvariant(), line);
                }
            }
        }

        [Test]
        public void ReviewWorksWithoutARecord()
        {
            Assert.IsNotEmpty(AkashicReview.For(new GameSave { step = JourneyStep.Review }));
        }
    }
}

namespace Awakening.Tests
{
    public class LifeTwoTests
    {
        [Test]
        public void LifeTwoVisitsTheShoreThenLenaBegins()
        {
            var s = new GameSave { life = 2, step = JourneyStep.Chapter };
            var steps = new List<JourneyStep>();
            for (int i = 0; i < 6; i++)
            {
                JourneyFlow.Advance(s);
                steps.Add(s.step);
            }
            CollectionAssert.AreEqual(new[] { JourneyStep.LifeClosing, JourneyStep.Release, JourneyStep.Review, JourneyStep.Sanctuary, JourneyStep.Rebirth, JourneyStep.LifeOpening }, steps);
            Assert.AreEqual(3, s.life);
            StringAssert.Contains("Lena", string.Join(" ", PassageText.Lines(s)));
        }

        [Test]
        public void LifeOneStillVisitsTheShore()
        {
            var s = new GameSave { life = 1, step = JourneyStep.Review };
            JourneyFlow.Advance(s);
            Assert.AreEqual(JourneyStep.Sanctuary, s.step);
        }

        [Test]
        public void MirasLaterYearsAndReviewFollowTheMirror()
        {
            var plain = new GameSave { life = 2, step = JourneyStep.LifeClosing };
            var lit = new GameSave { life = 2, step = JourneyStep.LifeClosing };
            lit.SetFlag(PassageText.Flags.MirrorLight);
            Assert.AreNotEqual(PassageText.Lines(plain)[0], PassageText.Lines(lit)[0]);

            var review = new GameSave { life = 2, step = JourneyStep.Review };
            review.records.Add(new LifeRecord { life = 2 });
            var moments = AkashicReview.For(review);
            Assert.IsTrue(System.Array.Exists(moments, m => m.Viewpoint == "Dov's view"));
        }
    }
}
