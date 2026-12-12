using System;
using System.Collections.Generic;

namespace Awakening.Core.Mirror
{
    /// <summary>
    /// Scene rules for the Mirror Chamber that are not meter numbers. Every meter change goes through a
    /// <see cref="ResonanceAct"/> and <see cref="ResonanceTuning"/>; these only shape the scene.
    /// Values are the browser prototype's (mirror-chamber.html, Dec 12 2026) unless noted.
    /// </summary>
    [Serializable]
    public sealed class MirrorTuning
    {
        /// <summary>Thoughts per visit: index = visit number, the last entry repeats. Prototype: 3, then 4, then 5 from visit 3.</summary>
        public int[] thoughtsByVisit = { 3, 4, 4, 5 };
        /// <summary>Weight added each time the player agrees with a thought.</summary>
        public float agreeMassStep = 0.35f;
        public float maxMass = 1.9f;
        /// <summary>World seconds a pushed-away thought stays in the corner before it drifts back (slows with click-out).</summary>
        public float awaySeconds = 20f;
        /// <summary>Breath cycles to dissolve a thought answered kindly, or answered from its origin.</summary>
        public int kindBreaths = 2;
        public int informedBreaths = 1;
        /// <summary>Real seconds a thought takes to dissolve into light.</summary>
        public float dissolveSeconds = 2.5f;
        /// <summary>Breath cycles on the dais in the hall of glass to reach the light at the end of a visit.</summary>
        public int finaleBreaths = 3;
        /// <summary>Movement slows with carried weight: speed x clamp(1 - mass x this, min, 1).</summary>
        public float slowPerMass = 0.1f;
        public float minSpeedMultiplier = 0.45f;
        /// <summary>How much a thought being met still weighs as it dissolves (prototype 0.6).</summary>
        public float metMassRelief = 0.6f;
    }

    /// <summary>
    /// Practice record for the Mirror Chamber: visits completed and how often each thought was dissolved.
    /// Part of the Practice Profile (reinforcement design): it never changes Coherence or Ego Distortion,
    /// never decays and carries across playthroughs. Lists instead of a dictionary so Unity's JsonUtility can save it.
    /// </summary>
    [Serializable]
    public sealed class MirrorPractice
    {
        public int visits;
        public List<string> metIds = new List<string>();
        public List<int> metCounts = new List<int>();

        public int MetCount(string thoughtId)
        {
            int i = metIds.IndexOf(thoughtId);
            return i >= 0 && i < metCounts.Count ? metCounts[i] : 0;
        }

        public void RecordMet(string thoughtId)
        {
            int i = metIds.IndexOf(thoughtId);
            if (i < 0)
            {
                metIds.Add(thoughtId);
                metCounts.Add(1);
            }
            else
            {
                while (metCounts.Count <= i) metCounts.Add(0);
                metCounts[i]++;
            }
        }
    }

    /// <summary>A thought chosen for this visit and which of its two origins applies.</summary>
    public readonly struct PlannedThought
    {
        public readonly InnerThought Thought;
        public readonly int Variant;

        public PlannedThought(InnerThought thought, int variant)
        {
            Thought = thought;
            Variant = variant;
        }

        public ThoughtOrigin Origin => Thought.Origins[Variant % Thought.Origins.Length];
    }

    /// <summary>What changes from visit to visit. Each repeat brings new thoughts, a new hue and more of the hall.</summary>
    public static class MirrorVisitPlan
    {
        public static int ThoughtCount(int visit, MirrorTuning t)
        {
            var arr = t.thoughtsByVisit;
            if (arr == null || arr.Length == 0) return 3;
            return arr[Math.Min(Math.Max(visit, 0), arr.Length - 1)];
        }

        /// <summary>Least-met thoughts first, rotated by visit so the order varies. Origin alternates each time a thought is met.</summary>
        public static List<PlannedThought> Pick(MirrorPractice practice, MirrorTuning t, IReadOnlyList<InnerThought> pool = null)
        {
            pool ??= MirrorContent.Thoughts;
            int v = practice.visits;
            int n = Math.Min(ThoughtCount(v, t), pool.Count);
            var order = new List<(InnerThought d, int met, int rot)>();
            for (int i = 0; i < pool.Count; i++)
                order.Add((pool[i], practice.MetCount(pool[i].Id), (i * 7 + v * 3) % pool.Count));
            order.Sort((a, b) => a.met != b.met ? a.met.CompareTo(b.met) : a.rot.CompareTo(b.rot));
            var picked = new List<PlannedThought>(n);
            for (int i = 0; i < n; i++) picked.Add(new PlannedThought(order[i].d, order[i].met % 2));
            return picked;
        }

        public static VisitHue HueFor(int visit) => MirrorContent.Hues[Mod(visit, MirrorContent.Hues.Count)];
        public static string KeepsakeFor(int visit) => MirrorContent.Keepsakes[Mod(visit, MirrorContent.Keepsakes.Count)];

        /// <summary>Hues gathered so far, including this visit's, at most seven.</summary>
        public static int HuesGathered(int visit) => Math.Min(Math.Max(visit, 0) + 1, MirrorContent.Hues.Count);

        /// <summary>Mirror monoliths in the hall of glass (prototype: min(36, 10 + 4v)).</summary>
        public static int MonolithCount(int visit) => Math.Min(36, 10 + 4 * Math.Max(visit, 0));

        /// <summary>Sacred-geometry rings around the light (prototype: 3 + v), capped for the iGPU budget.</summary>
        public static int RingCount(int visit) => Math.Min(10, 3 + Math.Max(visit, 0));

        static int Mod(int a, int n) => ((a % n) + n) % n;
    }
}
