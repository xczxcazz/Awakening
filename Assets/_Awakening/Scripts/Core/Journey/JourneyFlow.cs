using System;
using System.Collections.Generic;

namespace Awakening.Core.Journey
{
    /// <summary>
    /// The order of play, engine-free so it is tested outside Unity.
    ///
    ///   Life n:   Opening card -> Chapter 1..k (scenes) -> Closing (the rest of the life, into old age)
    ///   Passage:  Release into light -> Akashic review (scene) -> Horizon Sanctuary (scene) -> Rebirth
    ///   Life n+1: Opening card -> ...
    ///
    /// A life ends only at its natural end (old age or the story's close), never as an escape (Mike, Dec 12).
    /// When the next life is not written yet the journey waits at <see cref="JourneyStep.ToBeContinued"/>, and
    /// moves on by itself once that life gains chapters.
    ///
    ///   After Life 7: Bindu (scene) -> Lantern (the reveal) -> Ending -> Complete (Continue opens the Bindu to rest in).
    /// </summary>
    public static class JourneyFlow
    {
        public static GameSave NewJourney() => new GameSave();

        public static bool IsSceneStep(JourneyStep step) =>
            step == JourneyStep.Chapter || step == JourneyStep.Review || step == JourneyStep.Sanctuary;

        /// <summary>Scene for the current step, or null for a full-screen passage.</summary>
        public static string SceneFor(GameSave s)
        {
            switch (s.step)
            {
                case JourneyStep.Chapter: return CurrentChapter(s)?.Scene;
                case JourneyStep.Review: return GameScenes.AkashicRecord;
                case JourneyStep.Sanctuary: return GameScenes.HorizonSanctuary;
                case JourneyStep.Bindu:
                case JourneyStep.Complete: return GameScenes.BinduSingularity;
                default: return null;
            }
        }

        public static LifeInfo CurrentLife(GameSave s) => LifeCatalog.Get(s.life);

        public static ChapterInfo CurrentChapter(GameSave s)
        {
            var life = CurrentLife(s);
            return s.step == JourneyStep.Chapter && s.chapter >= 0 && s.chapter < life.Chapters.Length ? life.Chapters[s.chapter] : null;
        }

        /// <summary>Is the current step the last chapter of its life?</summary>
        public static bool IsLastChapter(GameSave s) =>
            s.step == JourneyStep.Chapter && s.chapter == CurrentLife(s).Chapters.Length - 1;

        /// <summary>Repair a loaded save so every field points somewhere playable. Returns true if anything changed.</summary>
        public static bool Sanitize(GameSave s)
        {
            bool changed = false;
            if (s.flags == null) { s.flags = new List<string>(); changed = true; }
            if (s.records == null) { s.records = new List<LifeRecord>(); changed = true; }
            if (s.model == null) { s.model = new ResonanceSnapshot(); s.hasModel = false; changed = true; }
            if (s.life < 1 || s.life > LifeCatalog.LifeCount) { s.life = Math.Max(1, Math.Min(LifeCatalog.LifeCount, s.life)); changed = true; }
            if (!Enum.IsDefined(typeof(JourneyStep), s.step)) { s.step = JourneyStep.LifeOpening; s.chapter = 0; changed = true; }
            if (float.IsNaN(s.maturity) || s.maturity < 0f) { s.maturity = 0f; changed = true; }
            if (float.IsNaN(s.residue) || s.residue < 0f) { s.residue = 0f; changed = true; }

            var life = CurrentLife(s);
            if ((s.step == JourneyStep.LifeOpening || s.step == JourneyStep.Chapter) && !life.Playable)
            {
                // A life that lost its chapters (or a hand-edited save): wait for it after the life before.
                s.life = Math.Max(1, s.life - 1);
                s.step = JourneyStep.ToBeContinued;
                s.chapter = 0;
                return true;
            }
            if (s.step == JourneyStep.Chapter && (s.chapter < 0 || s.chapter >= life.Chapters.Length))
            {
                s.chapter = Math.Max(0, Math.Min(life.Chapters.Length - 1, s.chapter));
                changed = true;
            }
            if (s.step != JourneyStep.Chapter && s.chapter != 0) { s.chapter = 0; changed = true; }
            if (s.step >= JourneyStep.Bindu && s.life != LifeCatalog.LifeCount)
            {
                s.step = JourneyStep.ToBeContinued;
                changed = true;
            }
            if (s.step == JourneyStep.ToBeContinued && NextLifePlayable(s))
            {
                s.step = JourneyStep.Rebirth;
                changed = true;
            }
            if (s.step == JourneyStep.ToBeContinued && s.life == LifeCatalog.LifeCount)
            {
                s.step = JourneyStep.Bindu;
                changed = true;
            }
            return changed;
        }

        static bool NextLifePlayable(GameSave s) => s.life < LifeCatalog.LifeCount && LifeCatalog.Get(s.life + 1).Playable;

        /// <summary>After the review and the shore: the next life, the Bindu after the last life, or a wait.</summary>
        static JourneyStep AfterPassage(GameSave s) =>
            s.life == LifeCatalog.LifeCount ? JourneyStep.Bindu : NextLifePlayable(s) ? JourneyStep.Rebirth : JourneyStep.ToBeContinued;

        /// <summary>Story flags from every life lived so far and this one (later chapters answer earlier choices).</summary>
        public static List<string> AllFlags(GameSave s)
        {
            var all = new List<string>();
            if (s.records != null)
                foreach (var r in s.records)
                    if (r?.flags != null)
                        foreach (var f in r.flags)
                            if (!all.Contains(f)) all.Add(f);
            if (s.flags != null)
                foreach (var f in s.flags)
                    if (!all.Contains(f)) all.Add(f);
            return all;
        }

        public static bool HasFlagAnyLife(GameSave s, string flag) => AllFlags(s).Contains(flag);

        /// <summary>Move to the next step. Closing the last chapter needs <see cref="CloseLife"/> first for a real review.</summary>
        public static void Advance(GameSave s)
        {
            var life = CurrentLife(s);
            switch (s.step)
            {
                case JourneyStep.LifeOpening:
                    if (life.Playable) Go(s, JourneyStep.Chapter, 0);
                    else Go(s, JourneyStep.ToBeContinued);
                    break;
                case JourneyStep.Chapter:
                    if (s.chapter + 1 < life.Chapters.Length) Go(s, JourneyStep.Chapter, s.chapter + 1);
                    else Go(s, JourneyStep.LifeClosing);
                    break;
                case JourneyStep.LifeClosing:
                    if (s.RecordFor(s.life) == null) CloseLife(s, null);
                    Go(s, JourneyStep.Release);
                    break;
                case JourneyStep.Release:
                    Go(s, JourneyStep.Review);
                    break;
                case JourneyStep.Review:
                    if (life.SanctuaryWritten) Go(s, JourneyStep.Sanctuary);
                    else Go(s, AfterPassage(s));
                    break;
                case JourneyStep.Sanctuary:
                    Go(s, AfterPassage(s));
                    break;
                case JourneyStep.Rebirth:
                    if (!NextLifePlayable(s)) { Go(s, JourneyStep.ToBeContinued); break; }
                    BeginNextLife(s);
                    break;
                case JourneyStep.ToBeContinued:
                    if (NextLifePlayable(s)) Go(s, JourneyStep.Rebirth);
                    else if (s.life == LifeCatalog.LifeCount) Go(s, JourneyStep.Bindu);
                    break;
                case JourneyStep.Bindu:
                    Go(s, JourneyStep.Lantern);
                    break;
                case JourneyStep.Lantern:
                    Go(s, JourneyStep.Ending);
                    break;
                case JourneyStep.Ending:
                    Go(s, JourneyStep.Complete);
                    break;
                case JourneyStep.Complete:
                    break;
            }
        }

        /// <summary>
        /// Run the Akashic review for the life that just reached its natural end and store it.
        /// Uses the spec's <see cref="LifeReview"/>, so only Inner Maturity and unresolved harm carry over.
        /// With no model (a save from before the meter ran) the life adds nothing and takes nothing.
        /// </summary>
        public static LifeRecord CloseLife(GameSave s, ResonanceModel model)
        {
            var record = new LifeRecord { life = s.life, flags = new List<string>(s.flags ?? new List<string>()) };
            if (model != null)
            {
                var review = LifeReview.Compute(model);
                record.knotsUntangled = model.KnotsUntangled;
                record.repairedHarms = model.RepairedHarms;
                record.unrepairedHarms = model.UnrepairedHarms;
                record.maturityDelta = review.MaturityDelta;
                record.averageResonance = review.AverageResonance;
                record.endBand = model.Band;
                record.nextMaturity = review.NewMaturity;
                record.nextResidue = review.NewResidue;
            }
            else
            {
                record.nextMaturity = s.maturity;
                record.nextResidue = s.residue;
                record.endBand = ResonanceBand.Clouded;
            }
            s.records.RemoveAll(r => r == null || r.life == s.life);
            s.records.Add(record);
            return record;
        }

        static void BeginNextLife(GameSave s)
        {
            var record = s.RecordFor(s.life);
            s.maturity = record != null ? record.nextMaturity : s.maturity;
            s.residue = record != null ? record.nextResidue : s.residue;
            s.life++;
            s.flags.Clear();
            s.hasModel = false;
            s.model = new ResonanceSnapshot();
            Go(s, JourneyStep.LifeOpening);
        }

        static void Go(GameSave s, JourneyStep step, int chapter = 0)
        {
            s.step = step;
            s.chapter = chapter;
        }

        /// <summary>The meter for the current step: the saved one, or a fresh life from the carried maturity and residue.</summary>
        public static ResonanceModel ModelFor(GameSave s, ResonanceTuning tuning) =>
            s.hasModel && s.model != null ? ResonanceModel.Restore(tuning, s.model) : new ResonanceModel(tuning, s.maturity, s.residue);

        /// <summary>Store the running meter in the save.</summary>
        public static void StoreModel(GameSave s, ResonanceModel model)
        {
            if (model == null) return;
            s.model = model.Capture();
            s.hasModel = true;
        }

        /// <summary>One line for the Continue button. Words only: the meter never appears as a number.</summary>
        public static string Describe(GameSave s)
        {
            var life = CurrentLife(s);
            string who = $"Life {life.Number} · {life.SentenceName}";
            switch (s.step)
            {
                case JourneyStep.LifeOpening: return who + " · Beginning";
                case JourneyStep.Chapter: return who + " · " + (CurrentChapter(s)?.Title ?? "");
                case JourneyStep.LifeClosing:
                case JourneyStep.Release: return who + " · The end of a long life";
                case JourneyStep.Review: return "Between lives · The Akashic Record";
                case JourneyStep.Sanctuary: return "Between lives · The Horizon Sanctuary";
                case JourneyStep.Rebirth: return "Between lives · A new life";
                case JourneyStep.Bindu:
                case JourneyStep.Lantern:
                case JourneyStep.Ending: return "The Bindu";
                case JourneyStep.Complete: return "The journey is complete · Rest at the Bindu";
                default: return "End of the demo, for now";
            }
        }
    }
}
