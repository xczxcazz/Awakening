using System.Collections.Generic;
using System.Linq;
using Awakening.Core;
using Awakening.Core.Journey;
using Awakening.Core.Story;
using NUnit.Framework;

namespace Awakening.Tests.EditMode
{
    /// <summary>Lives 3 to 7: every chapter can be played to its end, whatever the player chooses, and holds the writing rules.</summary>
    public class StoryChapterTests
    {
        static readonly string[] Banned = { "kill", "suicide", "punch", "hit ", "slap", "blood", "weapon", "fight", "escape", "die young", "infant", "stupid", "worthless" };

        enum Strategy { First, Last, LookFirst }

        /// <summary>Plays the chapter the way a player might: always the first answer, always the last, or looking into every knot first.</summary>
        static ChapterRunner Play(ChapterScript c, Strategy how, IEnumerable<string> known = null)
        {
            var r = new ChapterRunner(c, known);
            if (how == Strategy.LookFirst)
                foreach (var b in c.Beings)
                    if (b.HasKnot) r.Inspected(b.Id);
            for (int guard = 0; guard < 200 && !r.Done; guard++)
            {
                var step = r.Current;
                switch (step.Kind)
                {
                    case StepKind.Reach: r.Reached(step.Target); break;
                    case StepKind.ClickOut: r.AstralEntered(); break;
                    case StepKind.Inspect: r.Inspected(step.Target); break;
                    case StepKind.Breathe: r.Breathed(); break;
                    case StepKind.Gaze: r.Gazed(how != Strategy.First); break;
                    case StepKind.Narrate: r.Narrated(); break;
                    case StepKind.Talk:
                    case StepKind.Choose:
                    {
                        var choices = r.ChoicesFor(step);
                        // A choice that does not complete keeps the step open: take it once (like a player would), then move on.
                        var pick = how == Strategy.Last ? choices.Last() : choices.First();
                        r.Chose(pick);
                        if (!pick.Completes) r.Chose(choices.First(x => x.Completes));
                        break;
                    }
                }
            }
            return r;
        }

        [Test]
        public void EveryLifeFromThreeToSevenHasItsChaptersWritten()
        {
            for (int n = 3; n <= LifeCatalog.LifeCount; n++)
            {
                var life = LifeCatalog.Get(n);
                Assert.IsTrue(life.Playable, life.Name);
                Assert.IsNotEmpty(life.Opening, life.Name);
                foreach (var ch in life.Chapters)
                {
                    Assert.AreEqual(GameScenes.Stage, ch.Scene, ch.Id);
                    var script = StoryChapters.Get(ch.Id);
                    Assert.IsNotNull(script, "no script for " + ch.Id);
                    Assert.AreEqual(ch.Title, script.Title, ch.Id);
                }
            }
            CollectionAssert.Contains(GameScenes.BuildOrder, GameScenes.Stage);
        }

        [Test]
        public void EveryChapterCanBePlayedToTheEndWhateverIsChosen()
        {
            foreach (var c in StoryChapters.All)
            foreach (Strategy how in System.Enum.GetValues(typeof(Strategy)))
                Assert.IsTrue(Play(c, how).Done, $"{c.Id} gets stuck playing {how}");
        }

        [Test]
        public void TargetsExistAndEveryTalkCanMoveOn()
        {
            foreach (var c in StoryChapters.All)
            {
                var ids = new HashSet<string>(c.Beings.Select(b => b.Id));
                Assert.AreEqual(c.Beings.Length, ids.Count, c.Id + ": duplicate being ids");
                foreach (var step in c.Steps)
                {
                    if (step.Kind == StepKind.Talk || step.Kind == StepKind.Inspect) CollectionAssert.Contains(ids, step.Target, $"{c.Id}: {step.Kind} {step.Target}");
                    if (step.Kind == StepKind.Inspect) Assert.IsTrue(c.Being(step.Target).HasKnot, $"{c.Id}: {step.Target} has no knot to look into");
                    if (step.Kind == StepKind.Reach) Assert.IsNotEmpty(step.Prompt, c.Id);
                    if (step.Kind == StepKind.Gaze)
                    {
                        Assert.IsNotNull(step.Left?.Ending, c.Id);
                        Assert.IsNotNull(step.Right?.Ending, c.Id);
                    }
                    foreach (var ch in step.Choices)
                    {
                        if (ch.Untangle != null) Assert.IsTrue(c.Being(ch.Untangle)?.HasKnot == true, $"{c.Id}: untangle {ch.Untangle}");
                        if (ch.RequiresInspected != null) CollectionAssert.Contains(ids, ch.RequiresInspected, c.Id);
                        if (ch.Act == ResonanceAct.Harm) Assert.IsFalse(ch.Completes, $"{c.Id}: harsh words never move the story on");
                    }
                    if (step.Kind == StepKind.Talk || step.Kind == StepKind.Choose)
                    {
                        // Both before and after looking into knots, at least one answer moves on.
                        var r = new ChapterRunner(c);
                        Assert.IsTrue(r.ChoicesFor(step).Any(x => x.Completes), $"{c.Id}: '{step.Title}' has no way on");
                        foreach (var b in c.Beings) r.Inspected(b.Id);
                        Assert.IsTrue(r.ChoicesFor(step).Any(x => x.Completes), $"{c.Id}: '{step.Title}' has no way on after looking");
                    }
                }
            }
        }

        static IEnumerable<string> Words(ChapterScript c)
        {
            yield return c.Title;
            foreach (var b in c.Beings)
            {
                yield return b.Name;
                yield return b.InnerState;
                if (b.HasKnot) { yield return b.KnotTitle; yield return b.KnotDistress; }
            }
            foreach (var s in c.Steps)
            {
                foreach (var t in new[] { s.Prompt, s.Intro, s.Title, s.Body }) if (t != null) yield return t;
                foreach (var l in s.Lines) yield return l;
                foreach (var g in new[] { s.Left, s.Right })
                    if (g != null) { yield return g.Title; foreach (var l in g.Ending) yield return l; }
                foreach (var ch in s.Choices)
                    foreach (var t in new[] { ch.Text, ch.Reply, ch.After }) if (t != null) yield return t;
            }
        }

        [Test]
        public void WordsHoldTheContentRules()
        {
            foreach (var c in StoryChapters.All)
            foreach (var line in Words(c))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(line), c.Id);
                foreach (char ch in line) Assert.IsFalse(char.IsDigit(ch), $"{c.Id}: no numbers: \"{line}\"");
                foreach (var b in Banned) StringAssert.DoesNotContain(b, line.ToLowerInvariant(), $"{c.Id}: \"{line}\"");
            }
        }

        [Test]
        public void LookingIntoAKnotUnlocksTheInformedAnswer()
        {
            var council = StoryChapters.Get("lena.council");
            var talk = council.Steps.First(s => s.Kind == StepKind.Talk);
            var r = new ChapterRunner(council);
            Assert.IsFalse(r.ChoicesFor(talk).Any(c => c.Act == ResonanceAct.InformedCompassion));
            r.Inspected("teo");
            Assert.IsTrue(r.ChoicesFor(talk).Any(c => c.Act == ResonanceAct.InformedCompassion));
            Assert.IsFalse(r.ChoicesFor(talk).Any(c => c.HiddenWhenInspected == "teo"));
        }

        [Test]
        public void TheBanyanRemembersWhatAmaSaid()
        {
            var banyan = StoryChapters.Get("banyan.witness");
            string Lines(params string[] known)
            {
                var r = new ChapterRunner(banyan, known);
                var seen = new List<string>();
                for (int guard = 0; guard < 200 && !r.Done; guard++)
                {
                    var s = r.Current;
                    if (s.Kind == StepKind.Narrate) { seen.AddRange(s.Lines); r.Narrated(); }
                    else if (s.Kind == StepKind.Breathe) r.Breathed();
                    else if (s.Kind == StepKind.ClickOut) r.AstralEntered();
                    else if (s.Kind == StepKind.Inspect) r.Inspected(s.Target);
                    else r.Chose(r.ChoicesFor(s).First(c => c.Completes));
                }
                return string.Join(" ", seen);
            }
            StringAssert.Contains("voted to keep you", Lines(PassageText.Flags.AmaKind));
            StringAssert.Contains("barely", Lines(PassageText.Flags.AmaContempt));
            StringAssert.Contains("No one spoke", Lines());
            StringAssert.DoesNotContain("No one spoke", Lines(PassageText.Flags.AmaKind));
        }

        [Test]
        public void ChoicesReportTheirFlagsOnce()
        {
            var dome = StoryChapters.Get("lena.dome");
            var r = new ChapterRunner(dome);
            var flags = new List<string>();
            r.FlagSet += flags.Add;
            r.Narrated();
            r.Breathed();
            r.Breathed();
            Assert.AreEqual(StepKind.Gaze, r.Current.Kind);
            r.Gazed(true);
            Assert.IsTrue(r.Done);
            CollectionAssert.AreEqual(new[] { PassageText.Flags.StoriesConnection }, flags);
        }

        [Test]
        public void FlagNamesMatchThePassages()
        {
            var set = new HashSet<string>();
            foreach (var c in StoryChapters.All)
            foreach (var s in c.Steps)
            {
                foreach (var ch in s.Choices) if (ch.Flag != null) set.Add(ch.Flag);
                if (s.Left?.Flag != null) set.Add(s.Left.Flag);
                if (s.Right?.Flag != null) set.Add(s.Right.Flag);
            }
            foreach (var f in new[] { PassageText.Flags.LenaIDontKnow, PassageText.Flags.LenaLanterns, PassageText.Flags.LenaDarkNight, PassageText.Flags.LenaRelocate,
                         PassageText.Flags.StoriesChance, PassageText.Flags.StoriesConnection, PassageText.Flags.SolBridge, PassageText.Flags.SolListened,
                         PassageText.Flags.SolBoundary, PassageText.Flags.AmaKind, PassageText.Flags.AmaContempt, PassageText.Flags.AmaSilent, PassageText.Flags.AmaHonest,
                         PassageText.Flags.BanyanEveryone, PassageText.Flags.BanyanBlossom, PassageText.Flags.NaniKite, PassageText.Flags.NaniTeo, PassageText.Flags.LenaAnomaly })
                CollectionAssert.Contains(set, f, "a passage reads a flag no chapter sets");
        }

        [Test]
        public void EarlierLivesFlagsReachLaterChapters()
        {
            var s = new GameSave { life = 6 };
            s.records.Add(new LifeRecord { life = 5, flags = new List<string> { PassageText.Flags.AmaKind } });
            s.SetFlag("banyan.everyone");
            var all = JourneyFlow.AllFlags(s);
            CollectionAssert.Contains(all, PassageText.Flags.AmaKind);
            CollectionAssert.Contains(all, "banyan.everyone");
        }

        [Test]
        public void EveryGazeChoiceExplainsBothReadings()
        {
            // Mike, Dec 13: a choice by looking must say what each light means before anything is chosen.
            foreach (var script in StoryChapters.All)
                foreach (var step in script.Steps)
                {
                    if (step.Kind != StepKind.Gaze) continue;
                    Assert.IsFalse(string.IsNullOrWhiteSpace(step.Left.Summary), script.Id + " left");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(step.Right.Summary), script.Id + " right");
                }
        }
    }
}
