using System;
using System.Collections.Generic;

namespace Awakening.Core.Story
{
    /// <summary>The greybox set a chapter is built on (Gameplay/Story/StageBuilder makes each one from primitives).</summary>
    public enum StageSet
    {
        ObservatoryDome,
        CouncilChamber,
        CareRoom,
        EchoSquare,
        BanyanMarket,
        GardenDawn,
    }

    public enum BeingKind
    {
        Person,
        /// <summary>A floating voice in Echo Square: a small light with a speech mark.</summary>
        Voice,
        /// <summary>A child (alive and well; no child is ever harmed in this game).</summary>
        Child,
        Elder,
    }

    /// <summary>Someone on the stage. Toy figure in the body, light form when clicked out (PR 8 look).</summary>
    public sealed class StageBeing
    {
        public string Id;
        public string Name;
        /// <summary>Shown in astral mode above the being.</summary>
        public string InnerState;
        public float X, Z;
        /// <summary>0..1, how tight their thread looks.</summary>
        public float Tension;
        public BeingKind Kind = BeingKind.Person;
        /// <summary>Body colour, 0xRRGGBB.</summary>
        public uint Colour = 0x8a7f74;
        public bool Hat;
        /// <summary>A knot readable in astral mode. Null for none.</summary>
        public string KnotTitle, KnotDistress;

        public bool HasKnot => !string.IsNullOrEmpty(KnotDistress);
    }

    public enum StepKind
    {
        /// <summary>Walk to a marker (a soft light on the floor).</summary>
        Reach,
        /// <summary>Speak with a being (E nearby); choices follow.</summary>
        Talk,
        /// <summary>Click out (Space).</summary>
        ClickOut,
        /// <summary>While clicked out, look into a being's knot (E).</summary>
        Inspect,
        /// <summary>Breathe with the ring (hold B) a number of times.</summary>
        Breathe,
        /// <summary>A choice that is not a conversation: a notebook, a report, a moment.</summary>
        Choose,
        /// <summary>Two lights; the player chooses by where they rest their attention. No menu, no prompt (Two Stories).</summary>
        Gaze,
        /// <summary>A few lines over the scene, then on.</summary>
        Narrate,
    }

    /// <summary>One answer in a conversation or choice. Every option is words, presence or walking away: never physical harm.</summary>
    public sealed class StoryChoice
    {
        public string Text;
        /// <summary>Their answer, or what happens.</summary>
        public string Reply;
        /// <summary>Line shown after the reply closes.</summary>
        public string After;
        public ResonanceAct Act = ResonanceAct.Neutral;
        /// <summary>Once-only key for the act (spec limits); defaults to chapter + step.</summary>
        public string OnceKey;
        public string Flag;
        /// <summary>Untangle this being's knot (scene objective, once).</summary>
        public string Untangle;
        /// <summary>Only offered once this being's knot has been looked into.</summary>
        public string RequiresInspected;
        /// <summary>Not offered once this being's knot has been looked into (an informed version replaces it).</summary>
        public string HiddenWhenInspected;
        /// <summary>False keeps the step open (a choice that does not move things on, like snapping back).</summary>
        public bool Completes = true;
        /// <summary>Change to the speaker's tension, -1..1.</summary>
        public float Tension;
    }

    public sealed class GazeOption
    {
        public string Title;
        /// <summary>One line on what this reading means, shown while the player looks at it, before any choice
        /// (Mike, Dec 13: you must know both stories before you pick one).</summary>
        public string Summary;
        /// <summary>0xRRGGBB of the light.</summary>
        public uint Colour;
        public string Flag;
        /// <summary>What plays once it is chosen. The game adds no comment.</summary>
        public string[] Ending;
    }

    public sealed class StoryStep
    {
        public StepKind Kind;
        /// <summary>Being id (Talk, Inspect) or marker id (Reach).</summary>
        public string Target;
        /// <summary>Hint line at the bottom of the screen while this step is open.</summary>
        public string Prompt;
        /// <summary>Line shown as the step begins.</summary>
        public string Intro;
        /// <summary>Talk and Choose: the panel's heading and text.</summary>
        public string Title, Body;
        public StoryChoice[] Choices = Array.Empty<StoryChoice>();
        /// <summary>Breathe: cycles needed. Narrate: unused.</summary>
        public int Count;
        /// <summary>Reach: where the marker stands.</summary>
        public float X, Z;
        /// <summary>Gaze: the two readings, left and right. Narrate: the lines.</summary>
        public GazeOption Left, Right;
        public string[] Lines = Array.Empty<string>();
        /// <summary>The Lantern (the future self) glows beside the player during this step.</summary>
        public bool Lantern;
        /// <summary>Only play this step if this flag is set (this life or an earlier one).</summary>
        public string OnlyIf;
        /// <summary>Skip this step if any of these flags is set.</summary>
        public string[] Unless;
    }

    /// <summary>One chapter on a greybox stage: who is there and what happens, in order.</summary>
    public sealed class ChapterScript
    {
        public string Id;
        public StageSet Set;
        public string Title;
        /// <summary>The player is rooted in place (Life 6, the banyan): only awareness moves.</summary>
        public bool PlayerIsTree;
        public float PlayerX, PlayerZ;
        /// <summary>Player body colour, 0xRRGGBB.</summary>
        public uint PlayerColour = 0x2a9d8f;
        public StageBeing[] Beings = Array.Empty<StageBeing>();
        public StoryStep[] Steps = Array.Empty<StoryStep>();

        public StageBeing Being(string id)
        {
            foreach (var b in Beings) if (b.Id == id) return b;
            return null;
        }
    }

    /// <summary>
    /// Runs a chapter's steps in order. Engine-free: the stage reports what the player did and asks what to show.
    /// Knots can be looked into at any time (not only in an Inspect step); doing so unlocks informed answers.
    /// </summary>
    public sealed class ChapterRunner
    {
        readonly HashSet<string> _inspected = new HashSet<string>();
        readonly HashSet<string> _flags = new HashSet<string>();
        int _index;
        int _breaths;

        readonly HashSet<string> _known;

        /// <param name="knownFlags">Story flags from this life and earlier lives, for steps that only play after certain choices.</param>
        public ChapterRunner(ChapterScript script, IEnumerable<string> knownFlags = null)
        {
            Script = script ?? throw new ArgumentNullException(nameof(script));
            _known = knownFlags != null ? new HashSet<string>(knownFlags) : new HashSet<string>();
            SkipUnplayable();
        }

        bool Plays(StoryStep step)
        {
            if (!string.IsNullOrEmpty(step.OnlyIf) && !_known.Contains(step.OnlyIf) && !_flags.Contains(step.OnlyIf)) return false;
            if (step.Unless != null)
                foreach (var f in step.Unless)
                    if (_known.Contains(f) || _flags.Contains(f)) return false;
            return true;
        }

        void SkipUnplayable()
        {
            while (_index < Script.Steps.Length && !Plays(Script.Steps[_index])) _index++;
        }

        public ChapterScript Script { get; }
        public int Index => _index;
        public StoryStep Current => _index < Script.Steps.Length ? Script.Steps[_index] : null;
        public bool Done => _index >= Script.Steps.Length;
        public int BreathsThisStep => _breaths;
        public IEnumerable<string> Flags => _flags;

        /// <summary>Raised with the new step (null when the chapter is done).</summary>
        public event Action<StoryStep> StepStarted;
        /// <summary>A choice set a flag (the stage forwards it to the journey).</summary>
        public event Action<string> FlagSet;

        public bool IsInspected(string beingId) => beingId != null && _inspected.Contains(beingId);

        /// <summary>Choices to show for a Talk or Choose step, after the informed / uninformed filter.</summary>
        public List<StoryChoice> ChoicesFor(StoryStep step)
        {
            var list = new List<StoryChoice>();
            if (step == null) return list;
            foreach (var c in step.Choices)
            {
                if (c.RequiresInspected != null && !IsInspected(c.RequiresInspected)) continue;
                if (c.HiddenWhenInspected != null && IsInspected(c.HiddenWhenInspected)) continue;
                list.Add(c);
            }
            return list;
        }

        public string OnceKeyFor(StoryChoice c) => c.OnceKey ?? Script.Id + "/" + _index;

        // ------------------------------------------------------------------ events from the stage

        public void Reached(string markerId)
        {
            if (Is(StepKind.Reach) && Current.Target == markerId) Next();
        }

        public void AstralEntered()
        {
            if (Is(StepKind.ClickOut)) Next();
        }

        public void Inspected(string beingId)
        {
            if (beingId == null) return;
            _inspected.Add(beingId);
            if (Is(StepKind.Inspect) && Current.Target == beingId) Next();
        }

        /// <summary>A scored breath cycle (loose or paced).</summary>
        public void Breathed()
        {
            if (!Is(StepKind.Breathe)) return;
            _breaths++;
            if (_breaths >= Math.Max(1, Current.Count)) Next();
        }

        /// <summary>The player picked a choice in the current Talk or Choose step.</summary>
        public void Chose(StoryChoice choice)
        {
            if (Current == null || (Current.Kind != StepKind.Talk && Current.Kind != StepKind.Choose)) return;
            if (!string.IsNullOrEmpty(choice.Flag) && _flags.Add(choice.Flag)) FlagSet?.Invoke(choice.Flag);
            if (choice.Completes) Next();
        }

        public void Gazed(bool right)
        {
            if (!Is(StepKind.Gaze)) return;
            var o = right ? Current.Right : Current.Left;
            if (o != null && !string.IsNullOrEmpty(o.Flag) && _flags.Add(o.Flag)) FlagSet?.Invoke(o.Flag);
            Next();
        }

        /// <summary>A Narrate step has been shown.</summary>
        public void Narrated()
        {
            if (Is(StepKind.Narrate)) Next();
        }

        bool Is(StepKind k) => Current != null && Current.Kind == k;

        void Next()
        {
            _index++;
            SkipUnplayable();
            _breaths = 0;
            StepStarted?.Invoke(Current);
        }
    }
}
