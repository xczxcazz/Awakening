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

        /// <summary>
        /// Content for a life (1..7): Kai meets Nani, Mira meets Pella, Sol meets Dov, Ama meets Bea, and at the end of
        /// Nani's life everyone the player has been gathers on the shore. Lena (3) and the banyan (6) have no shore visit
        /// between lives (LifeInfo.SanctuaryWritten); the shore stays open during those lives and shows Nani, who waits for everyone.
        /// </summary>
        public static SanctuaryVisitContent ForLife(int life)
        {
            switch (life)
            {
                case 2: return Pella();
                case 4: return Dov();
                case 5: return Bea();
                case 7: return Gathering();
                default: return Nani();
            }
        }

        static string Note() =>
            "This shore is a place to remember someone you love. Nothing here can go wrong, and nothing is timed. " +
            "Whenever you want to go back, " + LeaveKeys + ".";

        static FarewellChoice[] Farewells(string name) => new[]
        {
            new FarewellChoice("Thank you.", $"{name} presses your hands. No words are needed. You can feel it: thank you, too."),
            new FarewellChoice("I miss you.", $"{name} nods. \"Missing is love with nowhere to go. Give it to the people near you.\""),
            new FarewellChoice("I'll carry this with me.", $"{name} taps your chest, just over your heart. \"I'm in there.\""),
            new FarewellChoice("(Say nothing. Just stay.)", "You stand together while the waves come in. It is enough."),
        };

        /// <summary>Life 2: Mira visits Pella, the neighbour upstairs who pinned every drawing to the wall.</summary>
        public static SanctuaryVisitContent Pella() => new SanctuaryVisitContent
        {
            Id = "life2-pella",
            LovedOne = new LovedOne("pella", "Pella", "Proud of you. Always was."),
            ContentNote = Note(),
            ArrivalHint = "Someone with paint on their sleeves is waiting by the water.",
            Greeting = new[]
            {
                "Pella, from the flat upstairs, turns from the water with a pencil behind one ear.",
                "\"Show me what you've been drawing,\" Pella says, and you walk together along the shore.",
            },
            RevisitGreeting = new[] { "Pella is sketching the waves again, and makes room for you on the sand." },
            Echoes = new[]
            {
                new MemoryEcho("pella.tea", "Cocoa upstairs", EchoVignette.TeaAtTheWindow,
                    "A safe place can be one flight of stairs away. You can be one for someone.",
                    "The flat upstairs smells of turpentine and oranges. The door is never locked.",
                    "On quiet-house nights Mira climbs the stairs, and Pella makes cocoa without asking why.",
                    "Pella pushes a cup across the table that isn't there, and winks."),
                new MemoryEcho("pella.kite", "The drawing on the wall", EchoVignette.KiteOverTheMarket,
                    "Someone saw you before you could see yourself.",
                    "A drawing of a kite over the market, the one with the red line through it at home.",
                    "Pella pins it to the wall, right in the middle, and steps back. \"Look at that sky.\"",
                    "Pella points at the real sky now, as if it were the drawing."),
                new MemoryEcho("pella.lemon", "Window boxes", EchoVignette.LemonTree,
                    "Growing takes as long as it takes.",
                    "Basil and marigolds in a window box, and a lemon seedling Pella swore would fruit.",
                    "It took years. Pella never once hurried it, or Mira.",
                    "Pella brushes the soil off their fingers, satisfied."),
                new MemoryEcho("pella.song", "The radio on the stairs", EchoVignette.EveningSong,
                    "Joy is allowed, even in a quiet house.",
                    "Pella's radio, always too loud, playing songs from before Mira was born.",
                    "Pella dances badly on purpose until Mira laughs.",
                    "Pella sways now, just a little, to music only the two of you can hear."),
            },
            SitLine = "You sit together on the warm sand. Pella draws the horizon in the sand with one finger.",
            FarewellPrompt = "Pella waits, patient as ever. There is no hurry.",
            FarewellChoices = Farewells("Pella"),
            FarewellRise = new[] { "Pella's light grows warm and soft and rises slowly into the stars.", "One of them is a little brighter now." },
            AfterFarewellHint = "Stay as long as you like. The little light up the shore will walk you back.",
            LanternHint = "Up the dunes, a small warm light waits. It feels familiar, like a friend you haven't met yet.",
            LeavingLine = "Go gently. This shore keeps everything.",
        };

        /// <summary>Life 4: Sol visits Dov, gentle at last, the old physics teacher Sol cared for.</summary>
        public static SanctuaryVisitContent Dov() => new SanctuaryVisitContent
        {
            Id = "life4-dov",
            LovedOne = new LovedOne("dov", "Dov", "Not afraid of being wrong any more."),
            ContentNote = Note(),
            ArrivalHint = "Someone is looking up at the sky by the water.",
            Greeting = new[]
            {
                "Dov stands at the water's edge, looking up. He remembers everything here.",
                "\"You folded the towels your way,\" he says, and laughs. You walk together along the shore.",
            },
            RevisitGreeting = new[] { "Dov is by the water again, counting stars and losing count, and not minding." },
            Echoes = new[]
            {
                new MemoryEcho("dov.tea", "Tea by the window", EchoVignette.TeaAtTheWindow,
                    "Patience is a kind of respect.",
                    "Two cups at the window of Dov's room. Dov complains about the tea, every time.",
                    "Every time, Sol makes it the same way. Every time, Dov drinks all of it.",
                    "Dov raises an invisible cup to you, solemnly."),
                new MemoryEcho("dov.kite", "Starlight", EchoVignette.KiteOverTheMarket,
                    "Being heard all the way to the end of a thought.",
                    "Dov's hands, drawing a path of light from a star to the window.",
                    "\"It left before you were born, and it arrived just for you.\"",
                    "Dov points up. One star seems to point back."),
                new MemoryEcho("dov.lemon", "The good days", EchoVignette.LemonTree,
                    "The good days count. They count more.",
                    "A good day: Dov remembers Sol's name, and the name of every moon of every planet.",
                    "He is so pleased with himself that Sol laughs, and then he laughs too.",
                    "Dov bows, like a teacher at the end of a lecture."),
                new MemoryEcho("dov.song", "What he never said", EchoVignette.EveningSong,
                    "Some apologies arrive late. They still arrive.",
                    "Dov, quiet for once, watching Sol fold a towel.",
                    "\"Tell Mira I was proud,\" he said once, and then forgot he had said it.",
                    "Dov says it again now, and does not forget."),
            },
            SitLine = "You sit together on the warm sand. Dov explains the waves, then stops, and just watches them.",
            FarewellPrompt = "Dov looks at you. For once he is not in a hurry to be right.",
            FarewellChoices = Farewells("Dov"),
            FarewellRise = new[] { "Dov's light grows warm and soft and rises slowly into the stars.", "He finds his place among them, exactly where the light was going." },
            AfterFarewellHint = "Stay as long as you like. The little light up the shore will walk you back.",
            LanternHint = "Up the dunes, a small warm light waits. It feels familiar, like a friend you haven't met yet.",
            LeavingLine = "Go gently. This shore keeps everything.",
        };

        /// <summary>Life 5: Ama visits Bea, who started the radio show and handed Ama the microphone.</summary>
        public static SanctuaryVisitContent Bea() => new SanctuaryVisitContent
        {
            Id = "life5-bea",
            LovedOne = new LovedOne("bea", "Bea", "Listening, the way good radio listens."),
            ContentNote = Note(),
            ArrivalHint = "Someone is humming into the wind by the water.",
            Greeting = new[]
            {
                "Bea, who started the show long before Ama, turns from the water with a grin.",
                "\"You kept it small and kind,\" Bea says. \"Good.\" You walk together along the shore.",
            },
            RevisitGreeting = new[] { "Bea is by the water again, talking to the waves as if they were callers." },
            Echoes = new[]
            {
                new MemoryEcho("bea.tea", "The studio kettle", EchoVignette.TeaAtTheWindow,
                    "Listening first is half of speaking well.",
                    "A tiny studio above a laundry, a kettle that whistles during every broadcast.",
                    "Bea leaves it whistling. \"People like to know we're real.\"",
                    "Bea whistles, exactly like the kettle."),
                new MemoryEcho("bea.kite", "The first time on air", EchoVignette.KiteOverTheMarket,
                    "Your voice was always enough.",
                    "The red light, and Ama's voice shaking on the first word.",
                    "Bea, behind the glass, gives two thumbs up and mouths: slower.",
                    "Bea mouths it again now, smiling: slower."),
                new MemoryEcho("bea.lemon", "The callers", EchoVignette.LemonTree,
                    "Everyone wants to be heard. Most only need to be.",
                    "A caller who rings every week to talk about her tomatoes.",
                    "Bea listens to every word as if the city depended on it. Maybe it did.",
                    "Bea holds an imaginary phone to their ear and nods along."),
                new MemoryEcho("bea.song", "Sign-off song", EchoVignette.EveningSong,
                    "End every day kindly.",
                    "The song Bea played at the end of every show, for years.",
                    "Ama played it too, after Bea handed over the microphone.",
                    "Bea hums the first line, and leaves the rest for you."),
            },
            SitLine = "You sit together on the warm sand. For once, neither of you needs to say anything at all.",
            FarewellPrompt = "Bea waits, the way the best hosts wait. There is no hurry.",
            FarewellChoices = Farewells("Bea"),
            FarewellRise = new[] { "Bea's light grows warm and soft and rises slowly into the stars.", "One of them is a little brighter now." },
            AfterFarewellHint = "Stay as long as you like. The little light up the shore will walk you back.",
            LanternHint = "Up the dunes, a small warm light waits. It feels familiar, like a friend you haven't met yet.",
            LeavingLine = "Go gently. This shore keeps everything.",
        };

        /// <summary>Life 7: at the end of Nani's life, everyone the player has been gathers on the shore. Then the Bindu.</summary>
        public static SanctuaryVisitContent Gathering() => new SanctuaryVisitContent
        {
            Id = "life7-gathering",
            LovedOne = new LovedOne("everyone", "Everyone you have been", "Kai, Mira, Lena, Sol, Ama and the banyan, as one light."),
            ContentNote = Note(),
            ArrivalHint = "The shore is full of lights tonight. They have been waiting for you.",
            Greeting = new[]
            {
                "Kai, Mira, Lena, Sol and Ama stand by the water, and the banyan's light sways among them.",
                "They are all you, and all glad to see you. You walk together along the shore.",
            },
            RevisitGreeting = new[] { "They are all still here. They were never anywhere else." },
            Echoes = new[]
            {
                new MemoryEcho("all.tea", "Two cups", EchoVignette.TeaAtTheWindow,
                    "Every kindness you gave came back around.",
                    "Nani's chipped cup. Pella's cocoa. Dov's tea, complained about and finished.",
                    "The same small kindness, passed from hand to hand across a hundred years.",
                    "Every light on the shore raises a cup."),
                new MemoryEcho("all.kite", "The kite", EchoVignette.KiteOverTheMarket,
                    "Again. Again. Until it flies.",
                    "Nani hands Kai the kite. Mira draws it. Lena watches it cross the stars.",
                    "It falls, and someone always hands it back.",
                    "The kite flies now, over the whole shore."),
                new MemoryEcho("all.lemon", "The tree", EchoVignette.LemonTree,
                    "You were the shade, and the one resting in it.",
                    "The banyan's seed in Nani's garden. The lemon tree on Kai's balcony. Pella's window box.",
                    "Everything you planted grew, even when you didn't see it.",
                    "The banyan's light settles over all of you, like shade."),
                new MemoryEcho("all.song", "One song", EchoVignette.EveningSong,
                    "It was only ever one song.",
                    "Nani's tune with no words. Bea's sign-off song. Dov's stars.",
                    "They turn out to be the same melody, played in different rooms.",
                    "Everyone hums it now, and you find you know all of it."),
            },
            SitLine = "You sit together on the warm sand, all of you, and watch a single point of light grow on the horizon.",
            FarewellPrompt = "The lights turn toward the horizon. Something is calling, gently. There is no hurry.",
            FarewellChoices = new[]
            {
                new FarewellChoice("Thank you, all of you.", "Every light brightens at once. You can feel it: thank you, too."),
                new FarewellChoice("I'm ready.", "Kai squeezes your hand. Mira smiles. \"We know.\""),
                new FarewellChoice("(Say nothing. Just stay.)", "You stand together while the waves come in. It is enough. It was always enough."),
            },
            FarewellRise = new[] { "The lights rise together, slowly, and become one.", "On the horizon, a single point of white light is waiting." },
            AfterFarewellHint = "Stay as long as you like. When you are ready, the little light up the shore leads on.",
            LanternHint = "Up the dunes, a small warm light waits. This time, you know exactly who it is.",
            LeavingLine = "Go gently. This shore keeps everything.",
        };

        /// <summary>Life 1: Kai, a courier in Ashvara, visits Nani, the grandparent who raised them (story arc v2).</summary>
        public static SanctuaryVisitContent Nani() => new SanctuaryVisitContent
        {
            Id = "life1-nani",
            LovedOne = new LovedOne("nani", "Nani", "At peace. So glad you came."),
            ContentNote = Note(),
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
