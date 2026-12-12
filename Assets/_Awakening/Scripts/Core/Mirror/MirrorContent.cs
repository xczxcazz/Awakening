using System.Collections.Generic;

namespace Awakening.Core.Mirror
{
    /// <summary>Where a critical thought began, and the answer the player can give once they have seen it.</summary>
    public sealed class ThoughtOrigin
    {
        public readonly string Memory;
        public readonly string InformedAnswer;

        public ThoughtOrigin(string memory, string informedAnswer)
        {
            Memory = memory;
            InformedAnswer = informedAnswer;
        }
    }

    /// <summary>
    /// A critical inner thought that appears as heavy geometry around the avatar (GDD Scene 2).
    /// Each has a general kind answer, and two origin memories that alternate between visits.
    /// </summary>
    public sealed class InnerThought
    {
        public readonly string Id;
        public readonly string Text;
        public readonly string KindAnswer;
        public readonly ThoughtOrigin[] Origins;

        public InnerThought(string id, string text, string kindAnswer, params ThoughtOrigin[] origins)
        {
            Id = id;
            Text = text;
            KindAnswer = kindAnswer;
            Origins = origins;
        }
    }

    /// <summary>One of the seven colours gathered across visits. RGB as 0xRRGGBB so Core stays engine-free.</summary>
    public readonly struct VisitHue
    {
        public readonly string Name;
        public readonly uint Rgb;

        public VisitHue(string name, uint rgb)
        {
            Name = name;
            Rgb = rgb;
        }

        public float R => ((Rgb >> 16) & 0xFF) / 255f;
        public float G => ((Rgb >> 8) & 0xFF) / 255f;
        public float B => (Rgb & 0xFF) / 255f;
    }

    /// <summary>
    /// Mirror Chamber writing, ported word for word from the browser prototype (mirror-chamber.html, Dec 12 2026).
    /// Kept in Core so the rules and tests can reach it; move to localized data once the writing settles.
    /// Tone rule: thoughts are answered kindly, never argued with or attacked. Nothing here is violent.
    /// </summary>
    public static class MirrorContent
    {
        public static readonly IReadOnlyList<VisitHue> Hues = new[]
        {
            new VisitHue("gold", 0xffcf5a),
            new VisitHue("rose", 0xff8fb1),
            new VisitHue("aqua", 0x6fe6e0),
            new VisitHue("violet", 0xb48cff),
            new VisitHue("green", 0x7fe39a),
            new VisitHue("pearl blue", 0xcfe0ff),
            new VisitHue("ember", 0xffa25a),
        };

        public static readonly IReadOnlyList<InnerThought> Thoughts = new[]
        {
            new InnerThought("mess", "I always mess things up.",
                "I made a mistake. Anyone who tries things makes them.",
                new ThoughtOrigin("Age nine. A glass of milk tipped over at dinner, and a tired voice said, \"Why are you always like this?\" The voice was tired, not cruel. You kept the words anyway.",
                    "You were nine, and it was only milk. That tired voice was never the truth about you."),
                new ThoughtOrigin("Your first job. A report went out with the wrong figures and your manager sighed in front of everyone. One sigh became a rule about who you are.",
                    "One sigh on one hard day. It was never a verdict on who I am.")),
            new InnerThought("behind", "I should be further along by now.",
                "I am where my path has brought me. I can keep walking from here.",
                new ThoughtOrigin("Two in the morning, scrolling through other people's best moments and measuring your ordinary Tuesday against them.",
                    "I was comparing my whole life to everyone else's best minutes. That was never a fair race."),
                new ThoughtOrigin("A reunion where everyone listed titles and houses, and you heard yourself apologise for your own life.",
                    "I don't owe anyone an apology for my own pace.")),
            new InnerThought("toomuch", "I'm too much for people.",
                "My feelings are allowed to take up space.",
                new ThoughtOrigin("A hard year, when a close friend stopped answering. You decided it was because you needed too much.",
                    "My friend had their own storm that year. Needing people is not a flaw."),
                new ThoughtOrigin("Being told to calm down every time you were excited as a child.",
                    "That bright, loud kid was not too much. They were alive.")),
            new InnerThought("notenough", "I'm not good enough.",
                "I don't have to earn my worth every day. It was there to begin with.",
                new ThoughtOrigin("A report card with one B among the A's, and the only question at home was about the B.",
                    "They asked about the B because they worried. I was enough, B and all."),
                new ThoughtOrigin("Standing by the fence while team names were called, and yours wasn't.",
                    "Not chosen that day is not the same as not worth choosing.")),
            new InnerThought("unseen", "Nobody really sees me.",
                "I can start by seeing myself, kindly.",
                new ThoughtOrigin("A birthday when nobody called until evening, and you pretended you hadn't been waiting.",
                    "Wanting to be seen is not needy. That small hurt deserves gentleness."),
                new ThoughtOrigin("A loud family table where everyone talked at once, and you learned that staying quiet kept the peace.",
                    "I learned to be quiet to keep the peace. I'm allowed to speak now.")),
            new InnerThought("lazy", "I'm lazy.",
                "Tiredness is information, not a flaw in my character.",
                new ThoughtOrigin("A burnout winter when getting out of bed took everything you had, and you called it laziness instead of exhaustion.",
                    "I was running on empty that winter. Resting was the bravest thing I did."),
                new ThoughtOrigin("A parent who worked double shifts. Sitting down ever since has felt like letting them down.",
                    "They worked that hard so I could rest sometimes. Resting honours them.")),
            new InnerThought("fraud", "Sooner or later they'll find out I'm a fraud.",
                "I'm learning as I go, like everyone else in the room.",
                new ThoughtOrigin("Your first week in a new role, certain the hiring had been a mistake.",
                    "They chose me for real reasons. Learning in public is not fraud."),
                new ThoughtOrigin("Praise you couldn't take in, because all you remembered was how hard it had been.",
                    "Struggling to do something doesn't make doing it fake.")),
            new InnerThought("ruin", "I ruin good things.",
                "Some things end. Endings are not proof that I'm broken.",
                new ThoughtOrigin("A relationship that ended quietly, and you have replayed your part in it ever since.",
                    "It took two people and two sets of old hurts. I can let my half be human."),
                new ThoughtOrigin("A friendship that faded after a move. You decided it was your fault for not writing more.",
                    "Distance happens. What was good between us was still real.")),
            new InnerThought("hardlove", "I'm hard to love.",
                "I can be loved while I'm still growing.",
                new ThoughtOrigin("Overhearing a grown-up call you \"a handful\" when you were small.",
                    "I was a small child with big feelings. I was always lovable."),
                new ThoughtOrigin("The arguments you start when you're scared, and the long silences after.",
                    "Fear sometimes speaks for me. Underneath it is someone who wants to be close.")),
            new InnerThought("wasted", "I've wasted too much time.",
                "The time I have now is still mine to use well.",
                new ThoughtOrigin("A birthday that ended in a zero, and the list of everything you had meant to do by then.",
                    "Those years were not wasted. They made the person who is still trying."),
                new ThoughtOrigin("Years in the wrong job because it felt safer than leaving.",
                    "I stayed to stay safe. That carried me until I was ready.")),
        };

        /// <summary>What the reflection says at the end of a visit, one per visit in turn.</summary>
        public static readonly IReadOnlyList<string> Keepsakes = new[]
        {
            "You were never the weight. You were the one carrying it, and you are allowed to set it down.",
            "Speak to yourself the way you just did. Often.",
            "Each harsh voice was once trying to protect you. You can thank it, and let it rest.",
            "Nothing in you has to be fixed before it can be loved.",
            "You are allowed to be a beginner, again and again.",
            "The light you saw in the mirror was there before the thoughts, and it is still there after.",
            "You are not behind. You are here.",
        };

        public const string AgreeLine = "\"It's true. That's just who I am.\"";
        public const string PushAwayLine = "Push it away. Not now.";

        /// <summary>Line that opens each visit (prototype introLine).</summary>
        public static string IntroLine(int visit)
        {
            if (visit == 0) return "Evening. Something heavy came home with you. The mirror is on the far wall.";
            string[] lines =
            {
                "The room feels a little warmer than you remember.",
                "Something is growing on the desk. New thoughts came home tonight.",
                "Something new waits in the mirror tonight.",
            };
            return lines[visit % lines.Length];
        }
    }
}
