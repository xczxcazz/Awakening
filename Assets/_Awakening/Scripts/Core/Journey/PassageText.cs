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
        }

        public static string Heading(GameSave s)
        {
            var life = LifeCatalog.Get(s.life);
            switch (s.step)
            {
                case JourneyStep.LifeOpening: return $"Life {life.Number} · {life.ChakraName} · {life.Capacity}";
                case JourneyStep.LifeClosing: return life.Name;
                case JourneyStep.ToBeContinued: return "To be continued";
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
                    return new[]
                    {
                        "The next life is still being written.",
                        "Your journey is saved. When the next life is ready, Continue will take you there.",
                    };
                default: return Array.Empty<string>();
            }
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
            return new[] { $"{life.Name} lives on in Ashvara, into a long old age." };
        }
    }
}
