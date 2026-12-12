namespace Awakening.Core.Sanctuary
{
    /// <summary>The small scene a memory echo builds out of light. Presentation maps each to greybox shapes.</summary>
    public enum EchoVignette
    {
        TeaAtTheWindow,
        KiteOverTheMarket,
        LemonTree,
        EveningSong,
    }

    /// <summary>One shared memory that forms on the shore when the player and the loved one stand by it together.</summary>
    public sealed class MemoryEcho
    {
        public readonly string Id;
        public readonly string Title;
        public readonly EchoVignette Vignette;
        /// <summary>Revealed one at a time as the memory forms. Present tense, sensory, mostly non-verbal.</summary>
        public readonly string[] Lines;
        /// <summary>What the player keeps from it, shown once it has fully formed.</summary>
        public readonly string Keepsake;

        public MemoryEcho(string id, string title, EchoVignette vignette, string keepsake, params string[] lines)
        {
            Id = id;
            Title = title;
            Vignette = vignette;
            Keepsake = keepsake;
            Lines = lines;
        }
    }

    /// <summary>A departed loved one. Spirits are androgynous (Mike): content uses the name or "they".</summary>
    public sealed class LovedOne
    {
        public readonly string Id;
        public readonly string Name;
        /// <summary>Short line for astral mode, where beings show their inner state.</summary>
        public readonly string InnerState;

        public LovedOne(string id, string name, string innerState)
        {
            Id = id;
            Name = name;
            InnerState = innerState;
        }
    }

    public sealed class FarewellChoice
    {
        public readonly string Text;
        public readonly string Reply;

        public FarewellChoice(string text, string reply)
        {
            Text = text;
            Reply = reply;
        }
    }

    /// <summary>Everything one visit says. Kept apart from the rules so later lives can bring their own loved ones.</summary>
    public sealed class SanctuaryVisitContent
    {
        public string Id;
        public LovedOne LovedOne;
        /// <summary>Shown once, the first time a player arrives. Says what this place is and how to leave.</summary>
        public string ContentNote;
        public string ArrivalHint;
        public string[] Greeting;
        public string[] RevisitGreeting;
        public MemoryEcho[] Echoes;
        public string SitLine;
        public string FarewellPrompt;
        public FarewellChoice[] FarewellChoices;
        public string[] FarewellRise;
        public string AfterFarewellHint;
        public string LanternHint;
        public string LeavingLine;
    }

    /// <summary>
    /// Sanctuary writing. Rules for anyone adding to it (checked by HorizonSanctuaryTests.ContentStaysGentle):
    ///  - Warm, specific, sensory memories. No illness, no deathbed, no funeral, no accident, no physical harm.
    ///  - No child or infant deaths, ever. Childhood memories of the player are fine.
    ///  - The loved one never asks the player to follow, join or come with them. They rise as light into the sky;
    ///    nobody walks into the water. Leaving is always back up the shore, toward life.
    ///  - Mostly non-verbal: gestures, presence, a few short spoken lines at most.
    /// </summary>
    public static class SanctuaryContent
    {
        public const string LeaveKeys = "hold Q (gamepad: hold B / Circle)";

        /// <summary>Content for a life (1..7). Only Life 1 (Kai visits Nani) is written; later lives reuse it until their loved ones are written.</summary>
        public static SanctuaryVisitContent ForLife(int life) => Nani();

        /// <summary>Life 1: Kai, a courier in Ashvara, visits Nani, the grandparent who raised them (story arc v2).</summary>
        public static SanctuaryVisitContent Nani() => new SanctuaryVisitContent
        {
            Id = "life1-nani",
            LovedOne = new LovedOne("nani", "Nani", "At peace. So glad you came."),
            ContentNote =
                "This shore is a place to remember someone you love. Nothing here can go wrong, and nothing is timed. " +
                "Whenever you want to go back, " + LeaveKeys + ".",
            ArrivalHint = "Someone is waiting by the water.",
            Greeting = new[]
            {
                "Nani turns from the water, and the face you remember breaks into a smile.",
                "Nani holds out a hand. You walk together along the shore.",
            },
            RevisitGreeting = new[]
            {
                "Nani is by the water again, as if they never left.",
            },
            Echoes = new[]
            {
                new MemoryEcho("tea", "Tea at the window", EchoVignette.TeaAtTheWindow,
                    "Being listened to. You can give that now.",
                    "Rain on the glass. Two cups, one chipped. Nani always took the chipped one.",
                    "You talked about nothing for an hour. Nani listened like it was the best story in Ashvara.",
                    "Nani taps the chipped cup and smiles the same small smile."),
                new MemoryEcho("kite", "The kite over the market", EchoVignette.KiteOverTheMarket,
                    "Patience that never ran out.",
                    "A rooftop above the market, wind off the river, a paper kite patched twice.",
                    "It kept falling. Nani kept handing it back. \"Again,\" Nani said. \"Again.\"",
                    "Nani lifts an empty hand to the sky, as if the string were still there."),
                new MemoryEcho("lemon", "The lemon tree", EchoVignette.LemonTree,
                    "Some care is quiet. It still grows things.",
                    "A clay pot on the balcony and a seed you didn't believe in.",
                    "Nani watered it on the days you forgot, and never once said so.",
                    "Nani kneels and pats the earth around the little tree, twice, the way they always did."),
                new MemoryEcho("song", "The evening song", EchoVignette.EveningSong,
                    "The tune is yours to keep.",
                    "Lamps coming on across the city. Nani humming a tune with no words.",
                    "You never learned the words. There weren't any. It was only ever for you.",
                    "Nani hums it now, and you find you know it."),
            },
            SitLine = "You sit together on the warm sand and watch the waves. Nobody needs to say anything.",
            FarewellPrompt = "Nani looks at you, patient as ever. There is no hurry.",
            FarewellChoices = new[]
            {
                new FarewellChoice("Thank you.",
                    "Nani presses your hands between theirs. No words are needed. You can feel it: thank you, too."),
                new FarewellChoice("I miss you.",
                    "Nani nods. \"I know. Missing is love with nowhere to go. Give it to the people near you.\""),
                new FarewellChoice("I'll carry this with me.",
                    "Nani taps your chest, just over your heart. \"You always did. I'm in there.\""),
                new FarewellChoice("(Say nothing. Just stay.)",
                    "You stand together while the waves come in. It is enough. It was always enough."),
            },
            FarewellRise = new[]
            {
                "Nani's light grows warm and soft and rises slowly into the stars.",
                "One of them is a little brighter now.",
            },
            AfterFarewellHint = "Stay as long as you like. The little light up the shore will walk you back.",
            LanternHint = "Up the dunes, a small warm light waits. It feels familiar, like a friend you haven't met yet.",
            LeavingLine = "Go gently. This shore keeps everything.",
        };
    }
}
