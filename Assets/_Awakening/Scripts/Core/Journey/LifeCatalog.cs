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

        public static readonly string[] BuildOrder = { Title, Marketplace, MirrorChamber, HorizonSanctuary, BinduSingularity, AkashicRecord };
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
        /// The life's loved one is written for the Horizon Sanctuary. Only Nani (Life 1) exists so far; other lives skip the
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
                new ChapterInfo("mira.mirror", GameScenes.MirrorChamber, "The Mirror Chamber")),
            new LifeInfo(3, "Lena", "sky-survey astronomer", Chakra.SolarPlexus, "Responsibility", null),
            new LifeInfo(4, "Sol", "home care aide", Chakra.Heart, "Forgiveness", null),
            new LifeInfo(5, "Ama", "community radio host", Chakra.Throat, "Honest speech", null),
            new LifeInfo(6, "The banyan", "the tree at the market's heart", Chakra.ThirdEye, "Clear seeing", null),
            new LifeInfo(7, "Nani", "market gardener", Chakra.Crown, "Release", null),
        };

        /// <summary>Life 1..7. Out-of-range numbers are clamped.</summary>
        public static LifeInfo Get(int number) => Lives[Math.Max(1, Math.Min(LifeCount, number)) - 1];
    }
}
