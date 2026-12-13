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
            else if (life.Number == 3) LifeThree(record, moments);
            else if (life.Number == 4) LifeFour(record, moments);
            else if (life.Number == 5) LifeFive(record, moments);
            else if (life.Number == 6) LifeSix(record, moments);
            else if (life.Number == 7) LifeSeven(s, moments);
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

        static void LifeThree(LifeRecord r, List<ReviewMoment> m)
        {
            m.Add(new ReviewMoment("lena.report", "The report", "Lena's view",
                "Clean data, a clear cause, a budget that had to be cut somewhere.",
                Has(r, PassageText.Flags.LenaIDontKnow)
                    ? "Then three words in a round room that changed more than the data did: I don't know."
                    : "Certainty felt like safety. It was not the same thing."));
            m.Add(new ReviewMoment("teo.council", "Item four", "Teo's view",
                "The astronomer who erased his corner sits two seats away.",
                Has(r, PassageText.Flags.LenaLanterns) ? "She asks the vendors to design the lanterns with her. He brings oranges to the first meeting."
                : Has(r, PassageText.Flags.LenaDarkNight) ? "She proposes a night of candlelight. His daughter Rosa thinks it is the best idea anyone has ever had."
                : "She finds him a new corner. It isn't the same. She knows it, and says so."));
            m.Add(new ReviewMoment("lena.sky", "The open question", "The whole web",
                Has(r, PassageText.Flags.StoriesConnection) ? "Lena chose to live in the story of connection. The data allowed it."
                : Has(r, PassageText.Flags.StoriesChance) ? "Lena chose to live in the story of chance, and found it beautiful. The data allowed it."
                : "The structure in the sky was never explained. Both stories still fit."));
        }

        static void LifeFour(LifeRecord r, List<ReviewMoment> m)
        {
            m.Add(new ReviewMoment("dov.room", "Dov's room", "Dov's view",
                "A stranger folding his towels the other way. Everything is slipping lately, and he cannot remember why.",
                Has(r, PassageText.Flags.SolListened) ? "Then someone lets him finish a sentence about starlight, all the way to the end." : "The stranger keeps coming back. He doesn't know why. He is glad."));
            m.Add(new ReviewMoment("mira.call", "A phone call", "Mira's view",
                Has(r, PassageText.Flags.SolBridge)
                    ? "A carer's voice, asking nothing. Mira says maybe Sunday, and is surprised to mean it."
                    : "The phone does not ring. Mira's own door stays closed a while longer, and that is Mira's to open."));
        }

        static void LifeFive(LifeRecord r, List<ReviewMoment> m)
        {
            m.Add(new ReviewMoment("voice.view", "Echo Square", "The shouting voice's view",
                "Shout first, before they shout at you. It worked last spring, almost.",
                Has(r, PassageText.Flags.AmaHonest) ? "The radio host answers without a sneer. The voice doesn't know what to do with that, and goes quiet." : "The radio host walks on. The voice shouts at nobody for a while."));
            m.Add(new ReviewMoment("rosa.view", "On air", "Rosa's view",
                Has(r, PassageText.Flags.AmaKind) ? "Ama tells it straight and kind. Rosa hears her father's stall described the way he would have described it."
                : Has(r, PassageText.Flags.AmaContempt) ? "Ama tells it with fire. Rosa cheers, then winces at the names."
                : "Ama plays a song. Rosa listens to the whole thing, and then packs up the crates."));
        }

        static void LifeSix(LifeRecord r, List<ReviewMoment> m)
        {
            m.Add(new ReviewMoment("banyan.all", "Every era at once", "The banyan's view",
                "Ilan's charter, the merchant's nap, Nani's garden, Kai's bike against the trunk.",
                "Three hundred years, and none of it was in a hurry."));
            m.Add(new ReviewMoment("kai.blossom", "A blossom", "Kai's view",
                Has(r, PassageText.Flags.BanyanBlossom) ? "Something falls on Kai's shoulder. For a moment, missing Nani feels like being held." : "The leaves move overhead. Kai rides on."));
        }

        static void LifeSeven(GameSave s, List<ReviewMoment> m)
        {
            m.Add(new ReviewMoment("nani.dawn", "The garden at dawn", "Nani's view",
                "A kite that falls and is handed back. A young man told to put his oranges in the light.",
                "Small kindnesses, planted like seeds, in a city that would need them later."));
            m.Add(new ReviewMoment("web", "One web", "All seven lives",
                "Kai at Teo's stall. Mira at the mirror. Lena in the council chamber. Sol at Dov's bedside.",
                "Ama on air. The banyan's shade. Nani's garden.",
                "From here the threads are plain: every life was holding the others up."));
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
            switch (lifeNumber)
            {
                case 2: return new ReviewMoment("ahead", "A thread to the next life", "The next life",
                    "One thread runs to an observatory on the hill, in Kai's own years.", "The astronomer there once sat in Dov's physics class. Her name is Lena.");
                case 3: return new ReviewMoment("ahead", "A thread to the next life", "The next life",
                    "One thread runs to Dov again, old now, and to the carer who will knock on his door.", "The carer's name is Sol.");
                case 4: return new ReviewMoment("ahead", "A thread to the next life", "The next life",
                    "One thread runs a generation on, to a radio studio above a laundry.", "Teo's daughter Rosa will need a voice. The voice belongs to Ama.");
                case 5: return new ReviewMoment("ahead", "A thread to the next life", "The next life",
                    "One thread runs into the roots of the banyan Ama spoke for, which have been listening all along.");
                case 6: return new ReviewMoment("ahead", "A thread to the next life", "The next life",
                    "One thread runs to a garden in the banyan's shade, and a gardener whose knees ache in the mornings.", "Kai called them Nani.");
            }
            return new ReviewMoment("ahead", "A thread to the next life", "The next life", $"A thread runs on toward {next.SentenceName}.");
        }
    }
}
