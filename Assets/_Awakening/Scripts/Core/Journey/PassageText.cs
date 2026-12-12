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
        }

        public static string Heading(GameSave s)
        {
            var life = LifeCatalog.Get(s.life);
            switch (s.step)
            {
                case JourneyStep.LifeOpening: return $"Life {life.Number} · {life.ChakraName} · {life.Capacity}";
                case JourneyStep.LifeClosing: return life.Name;
                case JourneyStep.ToBeContinued: return "End of the demo, for now";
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
                    return new[]
                    {
                        $"One quiet evening, at the natural end of a long life, {life.Name} rests.",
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
                    return new[]
                    {
                        "Thank you for living " + LivedNames(s) + ".",
                        next != null ? $"The next life, {next.Name}'s, is still being written." : "The rest of the journey is still being written.",
                        "Your journey is saved. When the next life is ready, Continue on the title screen will take you there.",
                    };
                }
                default: return Array.Empty<string>();
            }
        }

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
            return new[] { $"{life.Name} lives on in Ashvara, into a long old age." };
        }
    }
}
