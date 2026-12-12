using System.Collections.Generic;

namespace Awakening.Core.Journey
{
    /// <summary>One memory sphere in the Akashic review: a moment seen again, often through someone else's eyes.</summary>
    public sealed class ReviewMoment
    {
        public readonly string Id;
        public readonly string Title;
        /// <summary>Whose view this is, shown under the title ("Teo's view").</summary>
        public readonly string Viewpoint;
        public readonly string[] Lines;

        public ReviewMoment(string id, string title, string viewpoint, params string[] lines)
        {
            Id = id;
            Title = title;
            Viewpoint = viewpoint;
            Lines = lines;
        }
    }

    /// <summary>
    /// Words for the Akashic life review (story arc: "replay up to three key moments from another character's view,
    /// threads from earlier lives light up"). Reads the life's <see cref="LifeRecord"/>; never shows the meter as a number
    /// and never judges: harm that was not repaired is "waiting to be met again", not a failure.
    /// </summary>
    public static class AkashicReview
    {
        public static ReviewMoment[] For(GameSave s)
        {
            var record = s.RecordFor(s.life) ?? new LifeRecord { life = s.life };
            var life = LifeCatalog.Get(s.life);
            var moments = new List<ReviewMoment>();
            if (life.Number == 1) LifeOne(record, moments);
            else if (life.Number == 2) LifeTwo(record, moments);
            else moments.Add(new ReviewMoment("life", life.Name + "'s life", life.Name, $"{life.Name}'s life rests here, every thread of it."));
            moments.Add(Ripples(record, life));
            var ahead = ThreadAhead(s.life);
            if (ahead != null) moments.Add(ahead);
            return moments.ToArray();
        }

        static bool Has(LifeRecord r, string flag) => r.flags != null && r.flags.Contains(flag);

        static void LifeOne(LifeRecord r, List<ReviewMoment> m)
        {
            m.Add(new ReviewMoment("kai.morning", "The courier's morning", "Kai's view",
                "Rent due on Friday. Parcels stacked on the bike rack. Nani's old kite above the door.",
                "Kai rides fast, because stopping means feeling how much Nani is missed."));

            if (Has(r, PassageText.Flags.TeoUntangled))
                m.Add(new ReviewMoment("teo.view", "At the fruit stall", "Teo's view",
                    "The letter is still in his apron pocket. A courier clips the crates and something in him snaps.",
                    "The courier does not snap back. The courier stays, and asks about his day as if it mattered.",
                    "That night Teo sleeps for the first time in a week. He tells his daughter Rosa about the lease."));
            else if (Has(r, PassageText.Flags.TeoPatient))
                m.Add(new ReviewMoment("teo.view", "At the fruit stall", "Teo's view",
                    "The letter is still in his apron pocket. A courier clips the crates and something in him snaps.",
                    "The courier apologises. It takes a little of the heat out of the morning.",
                    "The letter stays in his pocket for a long time after."));
            else
                m.Add(new ReviewMoment("teo.view", "At the fruit stall", "Teo's view",
                    "The letter is still in his apron pocket. A courier clips the crates and something in him snaps.",
                    "Then the courier is gone, one more person in a hurry.",
                    "He carries the letter home alone. It was never about the courier."));

            if (Has(r, PassageText.Flags.VisitedSanctuary))
                m.Add(new ReviewMoment("nani.shore", "On the shore", "Nani's view",
                    "Kai came to the water, still out of breath from the day.",
                    "Nani walked at Kai's pace, the way they always had."));
        }

        static void LifeTwo(LifeRecord r, List<ReviewMoment> m)
        {
            m.Add(new ReviewMoment("mira.room", "The quiet room", "Mira's view",
                "A drawing on the desk with a red line through it. A house that goes quiet when the front door opens.",
                Has(r, PassageText.Flags.MirrorLight)
                    ? "Then the mirror, and a warm light that did not ask Mira to be anything else."
                    : "Then the mirror, and the first time Mira answered the voice back, gently."));
            m.Add(new ReviewMoment("dov.view", "At the kitchen table", "Dov's view",
                "A letter from the school board in his pocket. Twenty years of teaching, and a budget line ended it.",
                "He hears his own father's voice come out of his mouth, sharp and precise, and he cannot stop it.",
                "The voice was handed to him long before it reached Mira. It was inherited, never deserved."));
        }

        static ReviewMoment Ripples(LifeRecord r, LifeInfo life)
        {
            var lines = new List<string>();
            if (r.knotsUntangled > 0) lines.Add("A knot loosened, and a thread ran gold between two strangers.");
            if (r.repairedHarms > 0) lines.Add("Sharp words were taken back, and the threads they touched healed cleaner.");
            if (r.unrepairedHarms > 0) lines.Add("Some sharp words were never taken back. They wait, softly, to be met again in another life.");
            if (r.maturityDelta > 0) lines.Add($"Something steadier comes with you from {life.Name}'s life.");
            else lines.Add("Whatever was learned, nothing is lost. The thread goes on.");
            return new ReviewMoment("ripples", "What rippled outward", "The whole web", lines.ToArray());
        }

        static ReviewMoment ThreadAhead(int lifeNumber)
        {
            var next = LifeCatalog.Get(lifeNumber + 1);
            if (lifeNumber >= LifeCatalog.LifeCount || !next.Playable) return null;
            if (lifeNumber == 1)
                return new ReviewMoment("ahead", "A thread running back in time", "The next life",
                    "One thread from this life runs back forty years, to a quiet child in a quiet house.",
                    "The child's name is Mira.");
            return new ReviewMoment("ahead", "A thread to the next life", "The next life", $"A thread runs on toward {next.Name}.");
        }
    }
}
