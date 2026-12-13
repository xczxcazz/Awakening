using System;

namespace Awakening.Core.Journey
{
    /// <summary>Scene names the game flow loads. The build lists them in <see cref="BuildOrder"/>, Title first.</summary>
    public static class GameScenes
    {
        public const string Title = "Title";
        public const string Marketplace = "Marketplace";
        public const string MirrorChamber = "MirrorChamber";
        public const string HorizonSanctuary = "HorizonSanctuary";
        public const string BinduSingularity = "BinduSingularity";
        public const string AkashicRecord = "AkashicRecord";
        /// <summary>Shared greybox stage for Lives 3 to 7: StoryStageDirector builds each chapter's set at runtime.</summary>
        public const string Stage = "Stage";

        public static readonly string[] BuildOrder = { Title, Marketplace, MirrorChamber, HorizonSanctuary, BinduSingularity, AkashicRecord, Stage };
    }

    public enum Chakra { Root, Sacral, SolarPlexus, Heart, Throat, ThirdEye, Crown }

    /// <summary>One playable stretch of a life, in one scene.</summary>
    public sealed class ChapterInfo
    {
        public readonly string Id;
        public readonly string Scene;
        public readonly string Title;

        public ChapterInfo(string id, string scene, string title)
        {
            Id = id;
            Scene = scene;
            Title = title;
        }
    }

    /// <summary>
    /// One of the seven lives (story-arc doc v2: one life per chakra, one city, Ashvara, across eras).
    /// A life with no chapters is not written yet; the journey pauses before it.
    /// Player characters are written with their name or "they": the player picks each body's look and pronouns.
    /// </summary>
    public sealed class LifeInfo
    {
        public readonly int Number;
        public readonly string Name;
        public readonly string Role;
        public readonly Chakra Chakra;
        /// <summary>The capacity this life opens (Steadiness, Self-worth, ...).</summary>
        public readonly string Capacity;
        /// <summary>Lines on the card that opens the life, shown one after another.</summary>
        public readonly string[] Opening;
        public readonly ChapterInfo[] Chapters;
        /// <summary>
        /// The life's loved one is written for the Horizon Sanctuary (SanctuaryContent.ForLife). Lives without one skip the
        /// shore between lives rather than meet the wrong person. The shore itself stays open during every life (never gated).
        /// </summary>
        public bool SanctuaryWritten { get; private set; }

        public LifeInfo WithSanctuary()
        {
            SanctuaryWritten = true;
            return this;
        }

        public LifeInfo(int number, string name, string role, Chakra chakra, string capacity, string[] opening, params ChapterInfo[] chapters)
        {
            Number = number;
            Name = name;
            Role = role;
            Chakra = chakra;
            Capacity = capacity;
            Opening = opening ?? Array.Empty<string>();
            Chapters = chapters ?? Array.Empty<ChapterInfo>();
        }

        public bool Playable => Chapters.Length > 0;
        /// <summary>The name at the start of a sentence ("The banyan").</summary>
        public string SentenceName => Name.Length > 0 ? char.ToUpperInvariant(Name[0]) + Name.Substring(1) : Name;
        public string ChakraName => Chakra == Chakra.SolarPlexus ? "Solar plexus" : Chakra == Chakra.ThirdEye ? "Third eye" : Chakra.ToString();
    }

    public static class LifeCatalog
    {
        public const int LifeCount = 7;

        static readonly LifeInfo[] Lives =
        {
            new LifeInfo(1, "Kai", "bike courier", Chakra.Root, "Steadiness",
                new[]
                {
                    "You are Kai, twenty-two, a bike courier in the river city of Ashvara.",
                    "Rent is due on Friday. The parcels keep coming.",
                    "Nani, who raised you, died last spring.",
                    "Today your route runs through the Lantern Market.",
                },
                new ChapterInfo("kai.market", GameScenes.Marketplace, "The Lantern Market")).WithSanctuary(),
            new LifeInfo(2, "Mira", "the quiet child", Chakra.Sacral, "Self-worth",
                new[]
                {
                    "You are Mira, nine years old, in Ashvara, about forty years before Kai.",
                    "Your father Dov taught physics until the budget cuts.",
                    "Now he marks everything you make the way he marked exams.",
                    "Your room is quiet. Tonight the mirror is not.",
                },
                new ChapterInfo("mira.mirror", GameScenes.MirrorChamber, "The Mirror Chamber")).WithSanctuary(),
            new LifeInfo(3, "Lena", "sky-survey astronomer", Chakra.SolarPlexus, "Responsibility",
                new[]
                {
                    "You are Lena, forty-six, lead of the Ashvara Observatory sky survey, in the same years as Kai.",
                    "Your team is mapping the dark sector: the matter no telescope can see directly.",
                    "The budget has been cut again. Someone has to decide what the survey can afford.",
                    "Tonight the sky over the market is too bright to measure.",
                },
                new ChapterInfo("lena.survey", GameScenes.Stage, "The Survey"),
                new ChapterInfo("lena.council", GameScenes.Stage, "The Council Chamber"),
                new ChapterInfo("lena.dome", GameScenes.Stage, "The Dome, Many Years Later")),
            new LifeInfo(4, "Sol", "home care aide", Chakra.Heart, "Forgiveness",
                new[]
                {
                    "You are Sol, thirty, a home care aide in Ashvara, a few years after Kai's courier days.",
                    "Sol's days are other people's mornings: pills, towels, small talk, patience.",
                    "Today there is a new client on Sol's list, a retired physics teacher.",
                },
                new ChapterInfo("sol.care", GameScenes.Stage, "Dov's Room")).WithSanctuary(),
            new LifeInfo(5, "Ama", "community radio host", Chakra.Throat, "Honest speech",
                new[]
                {
                    "You are Ama, a community radio host in Ashvara, a generation after Kai.",
                    "Ama's show is small and kind: market news, songs, callers who just want to talk.",
                    "Then one morning, a clip of Ama goes everywhere.",
                },
                new ChapterInfo("ama.echo", GameScenes.Stage, "Echo Square")).WithSanctuary(),
            new LifeInfo(6, "the banyan", "the tree at the market's heart", Chakra.ThirdEye, "Clear seeing",
                new[]
                {
                    "You are the banyan at the heart of the Lantern Market, three hundred years old.",
                    "You have no voice, no hands and no hurry.",
                    "Every life you have lived has passed beneath your branches.",
                },
                new ChapterInfo("banyan.witness", GameScenes.Stage, "The Banyan")),
            new LifeInfo(7, "Nani", "market gardener", Chakra.Crown, "Release",
                new[]
                {
                    "You are Nani, a market gardener in Ashvara, sixteen years before Kai's courier days.",
                    "The banyan's seedlings come up between your lettuces. You let them.",
                    "Your grandchild Kai is six, and wants you to watch the kite.",
                },
                new ChapterInfo("nani.garden", GameScenes.Stage, "The Garden under the Banyan")).WithSanctuary(),
        };

        /// <summary>Life 1..7. Out-of-range numbers are clamped.</summary>
        public static LifeInfo Get(int number) => Lives[Math.Max(1, Math.Min(LifeCount, number)) - 1];
    }
}
