using System;

namespace Awakening.Core.Journey
{
    /// <summary>
    /// Words for the full-screen passages between scenes. Present tense, calm, no numbers (the meter is never a number).
    /// A life ends only in old age or at its story's natural end, as a calm, conscious release into light (Mike, Dec 12).
    /// </summary>
    public static class PassageText
    {
        /// <summary>Story flags scenes set for the closing lines.</summary>
        public static class Flags
        {
            /// <summary>Teo's knot was untangled (Life 1).</summary>
            public const string TeoUntangled = "teo.untangled";
            /// <summary>The player answered Teo patiently at least once (Life 1).</summary>
            public const string TeoPatient = "teo.patient";
            /// <summary>The player visited Nani on the shore during Life 1.</summary>
            public const string VisitedSanctuary = "sanctuary.visited";
            /// <summary>Mira reached the warm light beyond the mirror (Life 2).</summary>
            public const string MirrorLight = "mirror.light";
            /// <summary>Mira traced a critical thought back to where it began (Life 2).</summary>
            public const string MirrorOrigin = "mirror.origin";

            // Lives 3 to 7 (set by StoryChapters choices; names kept here so passages and reviews read them).
            public const string LenaIDontKnow = "lena.idontknow";
            public const string LenaLanterns = "lena.choice.lanterns";
            public const string LenaDarkNight = "lena.choice.darknight";
            public const string LenaRelocate = "lena.choice.relocate";
            public const string LenaAnomaly = "lena.anomaly";
            public const string StoriesChance = "stories.chance";
            public const string StoriesConnection = "stories.connection";
            public const string SolBoundary = "sol.boundary";
            public const string SolListened = "sol.listened";
            public const string SolBridge = "sol.bridge";
            public const string AmaHonest = "ama.honest";
            public const string AmaKind = "ama.kind";
            public const string AmaContempt = "ama.contempt";
            public const string AmaSilent = "ama.silent";
            public const string BanyanEveryone = "banyan.everyone";
            public const string BanyanBlossom = "banyan.blossom";
            public const string NaniTeo = "nani.teo";
            public const string NaniKite = "nani.kite";
        }

        public static string Heading(GameSave s)
        {
            var life = LifeCatalog.Get(s.life);
            switch (s.step)
            {
                case JourneyStep.LifeOpening: return $"Life {life.Number} · {life.ChakraName} · {life.Capacity}";
                case JourneyStep.LifeClosing: return life.SentenceName;
                case JourneyStep.ToBeContinued: return "End of the demo, for now";
                case JourneyStep.Lantern: return "The Lantern";
                case JourneyStep.Ending: return "Awakening";
                default: return "";
            }
        }

        public static string[] Lines(GameSave s)
        {
            var life = LifeCatalog.Get(s.life);
            switch (s.step)
            {
                case JourneyStep.LifeOpening: return life.Opening;
                case JourneyStep.LifeClosing: return Closing(s, life);
                case JourneyStep.Release:
                    if (life.Number == 6)
                        return new[]
                        {
                            "One quiet season, at the natural end of a very long life, the banyan rests.",
                            "The leaves grow still. Awareness does not.",
                            "There is light, warm as a blanket, and the feeling of being loved by everyone at once.",
                            "Nothing is lost.",
                        };
                    return new[]
                    {
                        life.Number == 7
                            ? "At dawn in the garden, at the natural end of a long life, Nani rests."
                            : $"One quiet evening, at the natural end of a long life, {life.Name} rests.",
                        "The body grows still. Awareness does not.",
                        "There is light, warm as a blanket, and the feeling of being loved by everyone at once.",
                        "Nothing is lost.",
                    };
                case JourneyStep.Rebirth:
                    return new[]
                    {
                        "The shore softens into light, and the light gathers into a single point.",
                        "Somewhere in Ashvara, a new life is beginning.",
                    };
                case JourneyStep.ToBeContinued:
                {
                    var next = s.life < LifeCatalog.LifeCount ? LifeCatalog.Get(s.life + 1) : null;
                    if (next == null) return new[] { "Thank you for living " + LivedNames(s) + ".", "Continue on the title screen will take you on." };
                    return new[]
                    {
                        "Thank you for living " + LivedNames(s) + ".",
                        next != null ? $"The next life, {next.Name}'s, is still being written." : "The rest of the journey is still being written.",
                        "Your journey is saved. When the next life is ready, Continue on the title screen will take you there.",
                    };
                }
                case JourneyStep.Lantern: return Lantern(s);
                case JourneyStep.Ending: return Ending(s);
                default: return Array.Empty<string>();
            }
        }

        /// <summary>The reveal (story arc v2): the warm light that helped every earlier life was the player, from the far side of the journey.</summary>
        static string[] Lantern(GameSave s)
        {
            bool any(string f) => JourneyFlow.HasFlagAnyLife(s, f);
            var lines = new System.Collections.Generic.List<string>
            {
                "From the Bindu, every life is visible at once, like lanterns along a river.",
                "There was always a small warm light nearby when it mattered.",
            };
            if (any(Flags.LenaLanterns) || any(Flags.LenaDarkNight) || any(Flags.LenaRelocate))
                lines.Add("At Lena's shoulder in the council chamber, while she found the courage to speak.");
            lines.Add("On Dov's bedside table, for him as much as for Sol.");
            lines.Add("In the noise of Echo Square, one quiet voice: steady now.");
            lines.Add("On the shore, marking the way back.");
            lines.Add("It was you. It was always you, reaching back to help yourself.");
            lines.Add("You are the Lantern.");
            return lines.ToArray();
        }

        static string[] Ending(GameSave s) => new[]
        {
            "Seven lives, one city, one thread of light through all of them.",
            "Kai, Mira, Lena, Sol, Ama, the banyan and Nani were never separate. Neither is anyone you meet.",
            "Thank you for playing Awakening.",
            "Your journey is saved. Continue on the title screen opens the Bindu whenever you want to rest there.",
        };

        /// <summary>"Kai's life", "Kai's and Mira's lives", ...</summary>
        static string LivedNames(GameSave s)
        {
            var names = new System.Collections.Generic.List<string>();
            for (int n = 1; n <= s.life; n++) names.Add(LifeCatalog.Get(n).Name + "'s");
            if (names.Count == 1) return names[0] + " life";
            return string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1] + " lives";
        }

        static string[] Closing(GameSave s, LifeInfo life)
        {
            if (life.Number == 1)
            {
                bool visited = s.HasFlag(Flags.VisitedSanctuary);
                if (s.HasFlag(Flags.TeoUntangled))
                    return new[]
                    {
                        "That night Teo tells his family about the lease. They take it together.",
                        "A month later his stall opens again, two streets over. Kai is the first customer.",
                        "Kai rides the market route for years and learns the name of everyone on it.",
                        visited ? "Some evenings Kai sits by the river and feels Nani close." : "Kai keeps Nani's old kite above the door.",
                        "Kai grows old in Ashvara. The mornings are slow now, and kind.",
                    };
                if (s.HasFlag(Flags.TeoPatient))
                    return new[]
                    {
                        "Teo nods to Kai most mornings after that, though he never says why he was so sharp.",
                        "One spring his corner stands empty. Kai wonders where he went.",
                        "Kai rides the market route for years, a little steadier each season.",
                        "Kai grows old in Ashvara. The mornings are slow now, and kind.",
                    };
                return new[]
                {
                    "Kai rides the market route for years, always a little late, always in a hurry.",
                    "One spring Teo's corner stands empty. Kai barely notices.",
                    "Slowly, over many years, Kai learns to stop at the river and breathe.",
                    "Kai grows old in Ashvara. The mornings are slow now, and kinder than they were.",
                };
            }
            if (life.Number == 2)
                return new[]
                {
                    s.HasFlag(Flags.MirrorLight)
                        ? "Mira keeps the warm light from the mirror and goes back to it on hard nights."
                        : "Mira finds the quiet places in the house, and learns to breathe in them.",
                    "Mira keeps drawing, in secret at first, then not in secret.",
                    s.HasFlag(Flags.MirrorOrigin)
                        ? "When Dov's words come, Mira knows where they began, and that they were never the truth about Mira."
                        : "Dov's words still come sometimes. Mira learns to answer them kindly, from the inside.",
                    "At seventeen Mira leaves the quiet house with a sketchbook and a kinder inner voice.",
                    "Mira grows old in Ashvara. The mornings are slow now, and kind.",
                };
            bool has(string f) => s.HasFlag(f);
            switch (life.Number)
            {
                case 3:
                    return new[]
                    {
                        has(Flags.LenaLanterns) ? "The shielded lanterns go up that summer. The market is warmer, and the sky comes back, mostly."
                        : has(Flags.LenaDarkNight) ? "Once a month the market dims to candlelight, and half the city comes to look up."
                        : "Teo's new corner is two minutes from the old one. Some of his customers follow him.",
                        has(Flags.LenaIDontKnow) ? "Lena keeps saying \"I don't know\" for the rest of her career. Her students say it is the most useful thing she taught them."
                        : "Lena keeps the anomaly in a drawer for years, and takes it out on clear nights.",
                        "The structure in the data is never explained. It becomes an open question with many names on it.",
                        "Lena grows old under the dome. The nights are long now, and kind.",
                    };
                case 4:
                    return new[]
                    {
                        has(Flags.SolBridge) ? "Mira visits on a Sunday. Dov doesn't remember the old arguments. Mira does, and stays anyway."
                        : "No one else visits. Sol keeps coming, Tuesdays and Fridays, until the end.",
                        has(Flags.SolListened) ? "Dov explains starlight to Sol a hundred different ways. Sol listens every time." : "Some days Dov is sharp, some days he is gentle. Sol learns not to keep score.",
                        "One winter Dov's long life ends, gently, with the window open to the stars.",
                        has(Flags.SolBoundary) ? "Sol keeps the lesson: kindness has edges, and that is part of kindness." : "Sol learns, slowly, that caring for someone does not mean taking every blow of words.",
                        "Sol grows old in Ashvara. The mornings are slow now, and kind.",
                    };
                case 5:
                    return new[]
                    {
                        has(Flags.AmaKind) ? "The city listens. The market is saved, and so is the banyan."
                        : has(Flags.AmaContempt) ? "The city argues for months. The market is saved, barely, and some old friends stop calling."
                        : "The redevelopment goes ahead in part. Rosa's stall moves to the river.",
                        has(Flags.AmaHonest) ? "The clip is forgotten. What Ama said afterwards is not." : "The clip follows Ama for a few years, then fades.",
                        "Ama keeps the show for a long time, small and kind.",
                        "Ama grows old in Ashvara. The mornings are slow now, and kind.",
                    };
                case 6:
                    return new[]
                    {
                        has(Flags.BanyanEveryone) ? "Your shade falls on everyone, every summer, for a long time." : "Seasons turn. Your shade moves with the sun.",
                        "Children climb your roots. Couriers lean their bikes on you. Lovers carve nothing, because Ilan's charter asks them not to.",
                    };
                case 7:
                    return new[]
                    {
                        has(Flags.NaniKite) ? "Kai learns to fly the kite alone that summer, and keeps it for the rest of a long life." : "Kai keeps the kite, though it rarely flies.",
                        has(Flags.NaniTeo) ? "Teo's oranges glow in the morning light on the corner by the banyan." : "A young fruit seller opens on the corner by the banyan.",
                        "Nani's garden goes on growing, tended by neighbours.",
                    };
            }
            return new[] { $"{life.SentenceName} lives on in Ashvara, into a long old age." };
        }
    }
}
