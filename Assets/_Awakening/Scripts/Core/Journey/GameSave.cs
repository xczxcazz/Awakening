using System;
using System.Collections.Generic;

namespace Awakening.Core.Journey
{
    /// <summary>Where the player is in the journey. Scene steps load a scene; the others are full-screen passages.</summary>
    public enum JourneyStep
    {
        /// <summary>Card that opens a life (who you are, where).</summary>
        LifeOpening = 0,
        /// <summary>A playable chapter (scene) of the current life.</summary>
        Chapter = 1,
        /// <summary>The rest of the life in a few lines, into old age.</summary>
        LifeClosing = 2,
        /// <summary>Calm, conscious release into light at the life's natural end.</summary>
        Release = 3,
        /// <summary>The Akashic life review.</summary>
        Review = 4,
        /// <summary>The Horizon Sanctuary between lives.</summary>
        Sanctuary = 5,
        /// <summary>Emerging into the next life.</summary>
        Rebirth = 6,
        /// <summary>The next life is not written yet. The journey waits here.</summary>
        ToBeContinued = 7,
        /// <summary>After the seventh life: the Bindu Singularity (scene).</summary>
        Bindu = 8,
        /// <summary>The Lantern reveal: the warm light that helped every earlier life was the player.</summary>
        Lantern = 9,
        /// <summary>The closing card of the whole journey.</summary>
        Ending = 10,
        /// <summary>The journey is complete. Continue opens the Bindu for free practice.</summary>
        Complete = 11,
    }

    /// <summary>What the Akashic review keeps of a finished life. Never shown as numbers.</summary>
    [Serializable]
    public sealed class LifeRecord
    {
        public int life;
        public int knotsUntangled;
        public int repairedHarms;
        public int unrepairedHarms;
        public int maturityDelta;
        public double averageResonance;
        public ResonanceBand endBand;
        /// <summary>What the next life starts with (Inner Maturity and karmic residue).</summary>
        public float nextMaturity;
        public float nextResidue;
        public List<string> flags = new List<string>();
    }

    /// <summary>
    /// One save slot. Written by the Unity-side save store as JSON (JsonUtility), so only plain fields and lists.
    /// The current life's meter is saved as a <see cref="ResonanceSnapshot"/> when one is running; otherwise the
    /// next life starts from <see cref="maturity"/> and <see cref="residue"/> (spec: only those carry across lives).
    /// </summary>
    [Serializable]
    public sealed class GameSave
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int life = 1;
        public JourneyStep step = JourneyStep.LifeOpening;
        public int chapter;
        /// <summary>Inner Maturity and karmic residue the current life started with.</summary>
        public float maturity;
        public float residue;
        public bool hasModel;
        public ResonanceSnapshot model = new ResonanceSnapshot();
        /// <summary>Story progress in the current life, e.g. "teo.untangled". Cleared at rebirth.</summary>
        public List<string> flags = new List<string>();
        public List<LifeRecord> records = new List<LifeRecord>();
        /// <summary>Real seconds played, menus excluded.</summary>
        public double playSeconds;
        /// <summary>ISO 8601 UTC, set when written.</summary>
        public string savedAtUtc = "";

        public bool HasFlag(string flag) => flags != null && flags.Contains(flag);

        public void SetFlag(string flag)
        {
            flags ??= new List<string>();
            if (!string.IsNullOrEmpty(flag) && !flags.Contains(flag)) flags.Add(flag);
        }

        public LifeRecord RecordFor(int lifeNumber)
        {
            if (records == null) return null;
            for (int i = records.Count - 1; i >= 0; i--)
                if (records[i] != null && records[i].life == lifeNumber) return records[i];
            return null;
        }
    }
}
