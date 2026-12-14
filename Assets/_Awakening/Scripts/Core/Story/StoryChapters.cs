using System.Collections.Generic;

namespace Awakening.Core.Story
{
    /// <summary>
    /// Chapters for Lives 3 to 7, played on the shared greybox Stage scene (story arc v2 and the science path doc).
    /// Greybox first: Mike wants the whole story playable end to end before design polish (Dec 12).
    ///
    /// Writing rules (checked by StoryChapterTests): words, presence or walking away only, never physical harm;
    /// no numbers; no child is ever harmed; a life ends only in old age or at its story's natural end.
    /// Player characters are written with their name or "they": the player picks each body's look and pronouns.
    /// </summary>
    public static class StoryChapters
    {
        static Dictionary<string, ChapterScript> s_all;

        public static ChapterScript Get(string id)
        {
            s_all ??= Build();
            return id != null && s_all.TryGetValue(id, out var c) ? c : null;
        }

        public static IEnumerable<ChapterScript> All
        {
            get
            {
                s_all ??= Build();
                return s_all.Values;
            }
        }

        static Dictionary<string, ChapterScript> Build()
        {
            var d = new Dictionary<string, ChapterScript>();
            foreach (var c in new[] { LenaSurvey(), LenaCouncil(), LenaDome(), SolCare(), AmaEcho(), BanyanWitness(), NaniGarden() })
                d[c.Id] = c;
            return d;
        }

        // ------------------------------------------------------------------ helpers

        static StoryStep Narrate(params string[] lines) => new StoryStep { Kind = StepKind.Narrate, Lines = lines };
        static StoryStep Reach(string id, float x, float z, string prompt, string intro = null) => new StoryStep { Kind = StepKind.Reach, Target = id, X = x, Z = z, Prompt = prompt, Intro = intro };
        static StoryStep ClickOut(string prompt, string intro = null) => new StoryStep { Kind = StepKind.ClickOut, Prompt = prompt, Intro = intro };
        static StoryStep Inspect(string being, string prompt, string intro = null) => new StoryStep { Kind = StepKind.Inspect, Target = being, Prompt = prompt, Intro = intro };
        static StoryStep Breathe(int count, string prompt, string intro = null, bool lantern = false) => new StoryStep { Kind = StepKind.Breathe, Count = count, Prompt = prompt, Intro = intro, Lantern = lantern };
        static StoryStep Talk(string being, string prompt, string title, string body, params StoryChoice[] choices) => new StoryStep { Kind = StepKind.Talk, Target = being, Prompt = prompt, Title = title, Body = body, Choices = choices };
        static StoryStep Choose(string prompt, string title, string body, params StoryChoice[] choices) => new StoryStep { Kind = StepKind.Choose, Prompt = prompt, Title = title, Body = body, Choices = choices };

        static StoryChoice Say(string text, string reply, ResonanceAct act = ResonanceAct.Neutral, string flag = null, string after = null) =>
            new StoryChoice { Text = text, Reply = reply, Act = act, Flag = flag, After = after };

        static StoryChoice Stay(string text, string reply, ResonanceAct act, string after, float tension = 0f) =>
            new StoryChoice { Text = text, Reply = reply, Act = act, After = after, Completes = false, Tension = tension };

        // ------------------------------------------------------------------ Life 3: Lena (Solar plexus, Responsibility)

        static ChapterScript LenaSurvey() => new ChapterScript
        {
            Id = "lena.survey",
            Set = StageSet.ObservatoryDome,
            Title = "The Survey",
            PlayerX = 0f, PlayerZ = -6f,
            PlayerColour = 0x3d5a80,
            Beings = new[]
            {
                new StageBeing { Id = "oren", Name = "Oren, night technician", InnerState = "Hoping the survey survives the cuts", X = -5f, Z = 2f, Tension = 0.3f, Colour = 0x6d6875 },
            },
            Steps = new[]
            {
                Reach("console", 0f, 3.5f, "Walk to the survey console", "The Ashvara Observatory, after midnight. Everything here is clean, flat and labelled."),
                Choose(null, "Survey console",
                    "Sky brightness over the market sector is up again. The dark-sector map has a hole in it the exact shape of the Lantern Market's night stalls.",
                    Say("Log it. The cause is obvious: the stalls' lights.", "The log entry is clean and certain. Certainty feels good.", flag: "lena.certain"),
                    Say("Log it, and note what you don't know yet.", "You add one line: cause likely, not yet shown. It takes nothing away from the data.", ResonanceAct.SelfCompassion, "lena.careful")),
                ClickOut("Rest your eyes. Click out (Space)", "Something flickers at the edge of your vision."),
                Choose(null, "A glitch?",
                    "Threads of light run from the dome down to the market below, faint and orderly, like a correlation map. Your first thought: the instruments are failing.",
                    Say("Dismiss it. Noise.", "You let it go. Nothing makes you look again.", flag: "lena.dismissed"),
                    Say("Write it in the notebook: what would noise look like?", "Prediction: noise is random. It will not follow the crowd.", flag: "lena.notebook")),
                Reach("terrace", 7f, 7f, "Back in your body (Space), walk out to the terrace and look down at the market"),
                Choose(null, "The test",
                    "Below, the night market fills, stall by stall. On your tablet the faint structure fills in with it, point for point. It is not random. It follows the people.",
                    Say("Run it again with the lamps masked out.", "You mask every lamp. The structure stays. It follows the people, not the light.", flag: "lena.anomaly"),
                    Say("Sit with it. You don't know what this is.", "You don't. For the first time in years, not knowing feels like the beginning of something.", ResonanceAct.SelfCompassion, "lena.anomaly")),
                Choose("The report is due by morning", "The report",
                    "The council needs your recommendation by morning. Budget cuts. The data about the light is clear: the stalls nearest the hill must go dark or go. One of them is Teo's.",
                    Say("Sign it and stop thinking about it.", "You sign. The numbers are on your side. They always are.", flag: "lena.signed.cold"),
                    Say("Sign it, and add: the vendors must be heard before any vote.", "You sign, and that one extra line takes longer to write than the whole report.", ResonanceAct.Patient, "lena.signed.heard")),
            },
        };

        const string TeoCouncilKnot =
            "Twelve years on that corner. Rosa was born the year he opened. He hasn't told his family yet, and the letter in his pocket has your name on it.";

        static ChapterScript LenaCouncil() => new ChapterScript
        {
            Id = "lena.council",
            Set = StageSet.CouncilChamber,
            Title = "The Council Chamber",
            PlayerX = 0f, PlayerZ = -7f,
            PlayerColour = 0x3d5a80,
            Beings = new[]
            {
                new StageBeing { Id = "teo", Name = "Teo, fruit seller", InnerState = "Holding everything in order", X = -3f, Z = -3f, Tension = 0.85f, Colour = 0xa33b29, Hat = true, KnotTitle = "Beneath the knot", KnotDistress = TeoCouncilKnot },
                new StageBeing { Id = "venn", Name = "Councillor Venn", InnerState = "Wants this over before lunch", X = 0f, Z = 6f, Tension = 0.5f, Kind = BeingKind.Elder, Colour = 0x5c4d7d },
                new StageBeing { Id = "hana", Name = "Hana, lantern maker", InnerState = "Afraid her stall is next", X = 4f, Z = 1f, Tension = 0.6f, Colour = 0xe9c46a },
            },
            Steps = new[]
            {
                Narrate("The council chamber is round, and everyone in it can see everyone else.", "Your report is item four."),
                Talk("teo", "Teo is waiting by the door. Speak with him (E)", "Teo, fruit seller",
                    "\"So you're the astronomer. Twelve years on that corner, and you measured the sky and erased it.\"",
                    Stay("\"The data is unambiguous. It isn't personal.\"", "\"It's personal to me.\" He turns away.", ResonanceAct.Reactive,
                        "The room tightens around both of you. Try clicking out and looking at him.", 0.15f),
                    Stay("\"I'm sorry. I should never have written it.\"", "\"Then why did you?\" He doesn't wait for an answer.", ResonanceAct.Neutral,
                        "Guilt is not the same as care. Something else is needed."),
                    new StoryChoice { Text = "\"I don't know how to fix this. The data is real, and so are you.\"", HiddenWhenInspected = "teo",
                        Reply = "He looks at you for a long moment. \"...Neither do I.\"", Act = ResonanceAct.Patient, Flag = "lena.idontknow" },
                    new StoryChoice { Text = "\"I don't know how to fix this. Rosa was born the year you opened, wasn't she? Help me find a way.\"", RequiresInspected = "teo",
                        Reply = "His jaw loosens. \"...Rosa. Yes.\" He sits down beside you. \"All right. Let's find a way.\"",
                        Act = ResonanceAct.InformedCompassion, Untangle = "teo", Flag = "lena.idontknow" }),
                new StoryStep
                {
                    Kind = StepKind.Choose, Lantern = true, Prompt = "Item four", Title = "Item four",
                    Body = "The council asks what you propose. The data does not change. What you do with it can.",
                    Choices = new[]
                    {
                        Say("Co-design shielded lanterns with the vendors.", "Warm light, pointed down. The market stays, and the sky comes back, mostly.", ResonanceAct.Patient, "lena.choice.lanterns"),
                        Say("Propose a monthly dark-sky night, when the market dims to candlelight.", "Once a month the market glows the way it did a hundred years ago, and the whole city looks up.", ResonanceAct.Patient, "lena.choice.darknight"),
                        Say("Quietly help Teo find a new corner.", "A side street, two minutes away. It isn't the same corner. It is a corner.", ResonanceAct.Patient, "lena.choice.relocate"),
                    },
                },
                Breathe(2, "Hold B and breathe while the council votes", "A small warm light rests at your shoulder. Speaking up cost something.", lantern: true),
                Narrate("The vote passes. None of it fixes everything.", "On the way out, Teo nods to you."),
            },
        };

        static ChapterScript LenaDome() => new ChapterScript
        {
            Id = "lena.dome",
            Set = StageSet.ObservatoryDome,
            Title = "The Dome, Many Years Later",
            PlayerX = 0f, PlayerZ = -2f,
            PlayerColour = 0x8d99ae,
            Steps = new[]
            {
                Narrate("Many years later. Lena is old now, and the dome is quiet.",
                    "The paper went out long ago: an open question, signed by everyone who helped. Teo's name is on it."),
                Breathe(2, "Hold B and breathe under the open dome", "A small warm light rests on the console, the way it always has.", lantern: true),
                new StoryStep
                {
                    Kind = StepKind.Gaze,
                    Intro = "The sky holds two readings of what you saw tonight. Look at each light to hear it, then choose the one you will live in.",
                    Left = new GazeOption
                    {
                        Title = "The story of chance", Colour = 0x9fb4d9,
                        Summary = "What you saw has an ordinary cause you haven't found yet. A universe that holds us by chance, and is no less beautiful for it.", Flag = "stories.chance",
                        Ending = new[] { "The stars sharpen into precise, quiet points.", "A universe that happens to hold us, and is beautiful anyway.", "Lena watches until the sky goes pale." },
                    },
                    Right = new GazeOption
                    {
                        Title = "The story of connection", Colour = 0xffe2b0,
                        Summary = "What you saw is real: one field of awareness joining every star and every person in the market below.", Flag = "stories.connection",
                        Ending = new[] { "Threads of warm light run between every star and every window below.", "One field, held together by something that feels like love.", "Lena watches until the sky goes pale." },
                    },
                },
            },
        };

        // ------------------------------------------------------------------ Life 4: Sol (Heart, Forgiveness)

        const string DovKnot =
            "His father's voice, sharp and precise, taught him that being wrong was shameful. He has corrected the world ever since. Now his memory is going, and he is wrong all the time.";

        static ChapterScript SolCare() => new ChapterScript
        {
            Id = "sol.care",
            Set = StageSet.CareRoom,
            Title = "Dov's Room",
            PlayerX = 0f, PlayerZ = -1.5f,   // room to frame Sol and Dov from the start (Mike, Dec 13)
            PlayerColour = 0xe76f51,
            Beings = new[]
            {
                new StageBeing { Id = "dov", Name = "Dov Hollis", InnerState = "Afraid of forgetting who he was", X = 2.5f, Z = 2.5f, Tension = 0.75f, Kind = BeingKind.Elder, Colour = 0x6b6f8a, KnotTitle = "The weight around Dov", KnotDistress = DovKnot },
            },
            Steps = new[]
            {
                Narrate("Sol is thirty, a home care aide. Today's new client is Dov Hollis, a retired physics teacher.", "Sol doesn't know him. You may remember him."),
                Talk("dov", "Speak with Dov (E)", "Dov Hollis",
                    "\"You're late. And that is not how you fold a towel. Were you never taught anything?\"",
                    Stay("\"Maybe you should fold them yourself, then.\"", "\"Insolent.\" He turns to the window.", ResonanceAct.Reactive,
                        "Your chest tightens. Caring for someone does not mean taking every blow of words.", 0.15f),
                    Say("\"I'll fold them my way, Dov. I'll come back when you're ready to be kind.\"",
                        "He blinks, as if no one has said that to him in years. \"...Fine.\"", ResonanceAct.Patient, "sol.boundary")),
                ClickOut("Click out (Space) and look at Dov"),
                Inspect("dov", "Look into the heavy shape around Dov (E)", "You can't dissolve it for him. You can only stay."),
                Talk("dov", "Later. Speak with Dov again (E)", "Dov Hollis",
                    "\"Do you know what you're looking at, when you look at a star? Light that left before you were born.\"",
                    new StoryChoice { Text = "\"Tell me more.\"", HiddenWhenInspected = "dov", Act = ResonanceAct.Patient, Flag = "sol.listened",
                        Reply = "He talks for an hour: starlight, the double slit, how the world will not decide until it is looked at. You listen to all of it." },
                    new StoryChoice { Text = "\"Tell me more. Nobody let you finish, did they?\"", RequiresInspected = "dov", Act = ResonanceAct.InformedCompassion, Untangle = "dov", Flag = "sol.listened",
                        Reply = "He goes still. \"No. Nobody did.\" Then he tells you everything: starlight, the double slit, the universe waiting to be looked at. You listen to all of it." }),
                Choose(null, "A phone call",
                    "Dov has a grown child, Mira, who has not visited in years. You could call.",
                    Say("Call Mira and leave the door open, nothing more.", "Mira listens, says nothing for a long time, and then: \"Maybe Sunday.\"", ResonanceAct.Patient, "sol.bridge"),
                    Say("Leave it. It isn't yours to fix.", "You let it be. Some doors only open from the inside.", flag: "sol.nobridge")),
                Breathe(3, "Sit at Dov's bedside. Hold B and breathe with him",
                    "Evening. A small warm light rests on the bedside table, for him as much as for Sol.", lantern: true),
            },
        };

        // ------------------------------------------------------------------ Life 5: Ama (Throat, Honest speech)

        const string ShoutingVoiceKnot =
            "This voice lost a job last spring when a rumour spread about them. Being cruel first feels safer than being the next one.";

        static ChapterScript AmaEcho() => new ChapterScript
        {
            Id = "ama.echo",
            Set = StageSet.EchoSquare,
            Title = "Echo Square",
            PlayerX = 0f, PlayerZ = -8f,
            PlayerColour = 0x9b5de5,
            Beings = new[]
            {
                new StageBeing { Id = "voice", Name = "A shouting voice", InnerState = "Scared of being the next target", X = -3f, Z = -2f, Tension = 0.9f, Kind = BeingKind.Voice, Colour = 0xd62828, KnotTitle = "Beneath the voice", KnotDistress = ShoutingVoiceKnot },
                new StageBeing { Id = "laugh", Name = "A laughing voice", InnerState = "Wants to belong", X = 3f, Z = 0f, Tension = 0.5f, Kind = BeingKind.Voice, Colour = 0xf77f00 },
                new StageBeing { Id = "rosa", Name = "Rosa, fruit seller", InnerState = "Afraid of losing the family stall", X = -4f, Z = 5f, Tension = 0.6f, Colour = 0xa33b29, Hat = true },
            },
            Steps = new[]
            {
                Narrate("Ama hosts a small community radio show.",
                    "This morning a clip of Ama, cut to sound cruel, is everywhere. Echo Square is the city's feed, made into a plaza of floating voices."),
                Talk("voice", "A voice is shouting at you. Answer it (E)", "A shouting voice",
                    "\"There's the hypocrite. Go on, big voice. Say something now.\"",
                    Stay("\"At least I have a show. What do you have?\"", "The voice flinches, then doubles in size. So does the noise.", ResonanceAct.Harm,
                        "Harsh words echo back as dissonance. Try clicking out and looking at the voice.", 0.15f),
                    new StoryChoice { Text = "\"The clip was cut. I'm still sorry for how it sounded.\"", HiddenWhenInspected = "voice",
                        Reply = "The voice wavers. \"...Cut?\"", Act = ResonanceAct.Patient, Flag = "ama.honest" },
                    new StoryChoice { Text = "\"It's frightening when a rumour sticks to you. I know that now too.\"", RequiresInspected = "voice",
                        Reply = "The voice goes quiet, and its sharp edges soften into light.", Act = ResonanceAct.InformedCompassion, Untangle = "voice", Flag = "ama.honest" },
                    Say("(Say nothing and walk on.)", "You walk on. The voice keeps shouting at your back.")),
                Talk("rosa", "Rosa is looking for you. Speak with Rosa (E)", "Rosa, fruit seller",
                    "\"They're redeveloping the market. My father's stall, and the old banyan too. Ama, you have a microphone. Will you say something?\"",
                    Say("\"I'll tell it straight.\"", "Rosa breathes out. \"Thank you.\"", ResonanceAct.Patient, "ama.promise"),
                    Say("\"I'll think about it.\"", "Rosa nods, and doesn't hide the disappointment.")),
                Reach("booth", 0f, 9f, "Walk to the broadcast booth"),
                new StoryStep
                {
                    Kind = StepKind.Choose, Lantern = true, Prompt = "On air", Title = "On air",
                    Intro = "Somewhere in the noise, one quiet voice that only Ama can hear: steady now.",
                    Body = "The red light comes on. The whole city is listening, including the people who shamed you this morning.",
                    Choices = new[]
                    {
                        Say("Tell the truth and let them have it: name and shame the developers.", "It feels good for a minute. The square roars back, half for you and half against.", ResonanceAct.Aggressive, "ama.contempt"),
                        Say("Tell the truth without contempt: what is being lost, and who can still stop it.", "Your voice is steady. Across the city, people put down what they are doing and listen.", ResonanceAct.Patient, "ama.kind"),
                        Say("Play a song instead. It isn't worth it.", "The song is lovely. The demolition schedule does not change.", flag: "ama.silent"),
                    },
                },
            },
        };

        // ------------------------------------------------------------------ Life 6: the banyan (Third eye, Clear seeing)

        static ChapterScript BanyanWitness() => new ChapterScript
        {
            Id = "banyan.witness",
            Set = StageSet.BanyanMarket,
            Title = "The Banyan",
            PlayerIsTree = true,
            PlayerX = 0f, PlayerZ = 0f,
            Beings = new[]
            {
                new StageBeing { Id = "ilan", Name = "Ilan, archivist", InnerState = "Writing the market's first charter", X = -4f, Z = 3f, Tension = 0.2f, Kind = BeingKind.Elder, Colour = 0x7f5539 },
                new StageBeing { Id = "merchant", Name = "A merchant", InnerState = "Sneers at your roots, sleeps in your shade", X = 4f, Z = 3f, Tension = 0.6f, Colour = 0x606c38 },
                new StageBeing { Id = "nani", Name = "Young Nani", InnerState = "Planting a garden for someone not yet born", X = -5f, Z = -3f, Tension = 0.1f, Colour = 0x52b788 },
                new StageBeing { Id = "kai", Name = "Kai, courier", InnerState = "Missing Nani, so never standing still", X = 3f, Z = -4f, Tension = 0.7f, Colour = 0x2a9d8f,
                    KnotTitle = "Beneath the knot", KnotDistress = "Kai misses Nani so much it hurts to stand still. So Kai never stands still." },
                new StageBeing { Id = "ama", Name = "Ama, on the radio", InnerState = "Speaking for you", X = 6f, Z = -1f, Tension = 0.3f, Colour = 0x9b5de5 },
            },
            Steps = new[]
            {
                Narrate("You are the banyan at the heart of the Lantern Market.", "A tree can't walk or speak. Your roots touch every era at once, so three hundred years are all happening now."),
                Breathe(2, "Hold B. Let a season pass."),
                Choose(null, "Shade",
                    "A summer noon. Ilan writes the charter on one side of you. On the other, a merchant who sneered at your roots dozes off. Where does your shade fall?",
                    Stay("Only on Ilan, who loves you.", "The merchant wakes in the sun, cross. The shade felt good to give, and small.", ResonanceAct.Neutral, "A tree does not choose who rests beneath it."),
                    Say("On everyone beneath you.", "Ilan and the merchant both sleep, and wake up on the same side of an argument.", ResonanceAct.Patient, "banyan.everyone")),
                ClickOut("Click out (Space). Your roots run under every era"),
                Inspect("kai", "Look into the knot around Kai, leaning a bike on your trunk (E)"),
                Choose(null, "Presence", "A tree can't say anything. It can only be here.",
                    new StoryChoice { Text = "Let a blossom fall on Kai's shoulder.", RequiresInspected = "kai", Act = ResonanceAct.InformedCompassion, Untangle = "kai", Flag = "banyan.blossom",
                        Reply = "Kai looks up. For a moment, Kai stands completely still." },
                    new StoryChoice { Text = "Let the wind move your leaves over Kai.", HiddenWhenInspected = "kai", Act = ResonanceAct.Patient, Flag = "banyan.blossom",
                        Reply = "Kai glances up at the sound, then rides on." }),
                new StoryStep { Kind = StepKind.Narrate, OnlyIf = "ama.kind",
                    Lines = new[] { "Ama's broadcast carried. The city voted to keep you.", "Children not yet born will climb your roots." } },
                new StoryStep { Kind = StepKind.Narrate, OnlyIf = "ama.contempt",
                    Lines = new[] { "Ama's broadcast split the city. The vote was close, and went your way, barely." } },
                new StoryStep { Kind = StepKind.Narrate, Unless = new[] { "ama.kind", "ama.contempt" },
                    Lines = new[] { "No one spoke for you in time. The cutting is set for spring." } },
                Narrate("Either way, you let go at your natural end, and your seeds are already sprouting in Nani's garden."),
            },
        };

        // ------------------------------------------------------------------ Life 7: Nani (Crown, Release)

        static ChapterScript NaniGarden() => new ChapterScript
        {
            Id = "nani.garden",
            Set = StageSet.GardenDawn,
            Title = "The Garden under the Banyan",
            PlayerX = 0f, PlayerZ = -5f,
            PlayerColour = 0x52b788,
            Beings = new[]
            {
                new StageBeing { Id = "teo", Name = "Teo, nineteen", InnerState = "Scared his first stall will fail", X = 4f, Z = 1f, Tension = 0.5f, Colour = 0xa33b29, Hat = true },
                new StageBeing { Id = "kai", Name = "Kai, six", InnerState = "Wants Nani to watch the kite", X = -3f, Z = 2f, Tension = 0.1f, Kind = BeingKind.Child, Colour = 0x2a9d8f },
            },
            Steps = new[]
            {
                Narrate("You are Nani, seventy-four, market gardener.", "Sixteen years before Kai's courier days. The banyan shades your garden, and your knees ache in the mornings."),
                Talk("teo", "A young vendor is hovering at the corner. Speak with him (E)", "Teo, nineteen",
                    "\"Everyone says the corner by the banyan is unlucky. Should I even try?\"",
                    Say("\"Try. Put the oranges where the morning light hits them.\"", "He grins. It takes him a few more years to save up, but he opens on that corner.", ResonanceAct.Patient, "nani.teo")),
                Talk("kai", "Kai wants you to watch the kite (E)", "Kai, six",
                    "\"Nani! Watch! It's going to fly this time!\"",
                    Say("\"Again,\" you say. \"Again.\"", "The kite falls. You hand it back. It falls. You hand it back. It flies.", ResonanceAct.Patient, "nani.kite")),
                Reach("bench", -1.5f, 6f, "Walk to the bench by the lemon tree"),
                Breathe(3, "Hold B. Let go of the body, the people, the stories."),
                Choose(null, "Dawn",
                    "Years later, Nani's long life is closing, gently, in the garden at dawn. Is there anything left to hold?",
                    Say("Nothing. Only thanks.", "The light comes up over Ashvara.", ResonanceAct.SelfCompassion, "nani.release"),
                    Say("Kai will be all right. Let go.", "The light comes up over Ashvara.", ResonanceAct.SelfCompassion, "nani.release")),
            },
        };
    }
}
