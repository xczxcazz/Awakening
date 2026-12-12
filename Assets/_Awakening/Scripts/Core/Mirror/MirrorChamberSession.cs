using System;
using System.Collections.Generic;

namespace Awakening.Core.Mirror
{
    public enum ThoughtState
    {
        /// <summary>Orbiting the avatar, weighing it down.</summary>
        Heavy,
        /// <summary>Answered kindly; dissolves with breath.</summary>
        Met,
        /// <summary>Pushed away into a corner; drifts back.</summary>
        Away,
        /// <summary>Turning into light.</summary>
        Dissolving,
        Gone,
    }

    public enum ThoughtAnswer
    {
        /// <summary>"It's true. That's just who I am." Self-judgment, tagged Reactive.</summary>
        Agree,
        /// <summary>Push it away. Neutral, like walking away from Teo; it comes back.</summary>
        PushAway,
        /// <summary>A general kind answer.</summary>
        Kind,
        /// <summary>An answer to where the thought began. Only offered after the origin was seen.</summary>
        Informed,
    }

    public enum MirrorPhase
    {
        /// <summary>Thoughts remain in the room.</summary>
        Room,
        /// <summary>Every thought dissolved; the mirror can open.</summary>
        Clear,
        /// <summary>Stepped through into the hall of glass.</summary>
        Hall,
        /// <summary>Reached the light; the visit is recorded.</summary>
        Finale,
    }

    public enum BreathUse
    {
        /// <summary>The cycle was off pace, or nothing was waiting on it.</summary>
        None,
        /// <summary>Moving while breathing; thoughts settle best in stillness.</summary>
        NotStill,
        /// <summary>Counted toward one or more thoughts.</summary>
        Thoughts,
        /// <summary>Counted toward the light in the hall.</summary>
        Light,
    }

    public sealed class ThoughtInstance
    {
        public readonly int Index;
        public readonly PlannedThought Plan;
        public ThoughtState State { get; internal set; }
        /// <summary>1 = normal; grows each time the player agrees with it.</summary>
        public float Mass { get; internal set; } = 1f;
        /// <summary>0..1 breath progress while Met.</summary>
        public float Progress { get; internal set; }
        public int BreathsNeeded { get; internal set; }
        public bool OriginSeen { get; internal set; }
        public bool AnsweredInformed { get; internal set; }
        public float AwayRemaining { get; internal set; }
        /// <summary>0..1 through the dissolve.</summary>
        public float DissolveT { get; internal set; }

        internal ThoughtInstance(int index, PlannedThought plan)
        {
            Index = index;
            Plan = plan;
        }

        public InnerThought Thought => Plan.Thought;
        public ThoughtOrigin Origin => Plan.Origin;
        public bool IsPresent => State == ThoughtState.Heavy || State == ThoughtState.Met || State == ThoughtState.Away;
    }

    /// <summary>
    /// Mirror Chamber (GDD Scene 2) rules for one visit, engine-free. Ported from the browser prototype:
    /// critical thoughts orbit the avatar as heavy forms. Agreeing makes them heavier; pushing one away only
    /// sends it to a corner for a while; answering it kindly and breathing with it dissolves it into light.
    /// Clicking out shows a thread from each thought down to the memory where it began; answering from there
    /// takes one breath instead of two. When the room is clear and the Mirror deep-layer gate is open
    /// (spec Thresholds: R 60 held 5 s), the mirror opens into a hall of glass. Three breaths on the dais
    /// reach the light and record the visit.
    ///
    /// Meter changes use the spec's tags only: Agree = Reactive, PushAway = Neutral, dissolve = SelfCompassion
    /// (InformedSelfCompassion after seeing the origin, once per form), seeing an origin = no gain (as with knots),
    /// reaching the light = the scene objective (UntangleKnot). Breath itself is scored by the ResonanceModel.
    /// </summary>
    public sealed class MirrorChamberSession
    {
        public const string ObjectiveKey = "mirror-chamber";

        readonly MirrorTuning _t;
        readonly ResonanceModel _model;
        readonly MirrorPractice _practice;
        readonly List<ThoughtInstance> _thoughts = new List<ThoughtInstance>();

        public MirrorChamberSession(MirrorTuning tuning, ResonanceModel model, MirrorPractice practice, IReadOnlyList<InnerThought> pool = null)
        {
            _t = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _model = model;
            _practice = practice ?? new MirrorPractice();
            Visit = _practice.visits;
            var plan = MirrorVisitPlan.Pick(_practice, _t, pool);
            for (int i = 0; i < plan.Count; i++) _thoughts.Add(new ThoughtInstance(i, plan[i]));
        }

        public int Visit { get; }
        public VisitHue Hue => MirrorVisitPlan.HueFor(Visit);
        public string Keepsake => MirrorVisitPlan.KeepsakeFor(Visit);
        public MirrorPhase Phase { get; private set; } = MirrorPhase.Room;
        public IReadOnlyList<ThoughtInstance> Thoughts => _thoughts;
        public MirrorPractice Practice => _practice;
        public int LightBreaths { get; private set; }

        public event Action<ThoughtInstance> ThoughtReturned;
        public event Action<ThoughtInstance> ThoughtDissolving;
        public event Action<ThoughtInstance> ThoughtGone;
        public event Action RoomCleared;
        public event Action SteppedThrough;
        public event Action Finale;

        /// <summary>Weight the avatar carries: heavy thoughts fully, met thoughts less as they dissolve.</summary>
        public float TotalMass
        {
            get
            {
                float m = 0f;
                foreach (var th in _thoughts)
                {
                    if (th.State == ThoughtState.Heavy) m += th.Mass;
                    else if (th.State == ThoughtState.Met) m += th.Mass * (1f - th.Progress * _t.metMassRelief);
                }
                return m;
            }
        }

        public float SpeedMultiplier => MathUtil.Clamp(1f - TotalMass * _t.slowPerMass, _t.minSpeedMultiplier, 1f);

        /// <summary>0..1 of thoughts turned to light, for the room's warmth and the drone's voices.</summary>
        public float ClearedFraction
        {
            get
            {
                if (_thoughts.Count == 0) return 1f;
                float s = 0f;
                foreach (var th in _thoughts)
                    s += th.State == ThoughtState.Gone ? 1f : th.State == ThoughtState.Dissolving ? th.DissolveT : 0f;
                return s / _thoughts.Count;
            }
        }

        public bool AnyMet
        {
            get
            {
                foreach (var th in _thoughts) if (th.State == ThoughtState.Met) return true;
                return false;
            }
        }

        /// <summary>The answers on offer, in order. The kind answer becomes the informed one once the origin is seen.</summary>
        public ThoughtAnswer[] AnswersFor(ThoughtInstance th) =>
            new[] { ThoughtAnswer.Agree, ThoughtAnswer.PushAway, th.OriginSeen ? ThoughtAnswer.Informed : ThoughtAnswer.Kind };

        public string LineFor(ThoughtInstance th, ThoughtAnswer a)
        {
            switch (a)
            {
                case ThoughtAnswer.Agree: return MirrorContent.AgreeLine;
                case ThoughtAnswer.PushAway: return MirrorContent.PushAwayLine;
                case ThoughtAnswer.Kind: return "\"" + th.Thought.KindAnswer + "\"";
                default: return "\"" + th.Origin.InformedAnswer + "\"";
            }
        }

        /// <summary>Answer a heavy thought. Returns false if the thought is not heavy or the answer is not on offer.</summary>
        public bool Answer(ThoughtInstance th, ThoughtAnswer answer)
        {
            if (th == null || th.State != ThoughtState.Heavy) return false;
            switch (answer)
            {
                case ThoughtAnswer.Agree:
                    _model?.Apply(ResonanceAct.Reactive);
                    th.Mass = Math.Min(_t.maxMass, th.Mass + _t.agreeMassStep);
                    return true;
                case ThoughtAnswer.PushAway:
                    _model?.Apply(ResonanceAct.Neutral);
                    th.State = ThoughtState.Away;
                    th.AwayRemaining = _t.awaySeconds;
                    return true;
                case ThoughtAnswer.Kind:
                case ThoughtAnswer.Informed:
                    bool informed = answer == ThoughtAnswer.Informed;
                    if (informed && !th.OriginSeen) return false;
                    th.State = ThoughtState.Met;
                    th.AnsweredInformed = informed;
                    th.BreathsNeeded = Math.Max(1, informed ? _t.informedBreaths : _t.kindBreaths);
                    th.Progress = 0f;
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Look at where a thought began (astral). <paramref name="readable"/> is the thread-inspection gate:
        /// below it the memory is too clouded to read and nothing changes. No meter gain, like inspecting a knot.
        /// Returns true the first time the origin is seen.
        /// </summary>
        public bool SeeOrigin(ThoughtInstance th, bool readable = true)
        {
            if (th == null || !readable || th.OriginSeen || !th.IsPresent) return false;
            th.OriginSeen = true;
            return true;
        }

        /// <summary>
        /// A breath cycle finished (quality from <see cref="ResonanceModel.BreathCycle"/>). Paced and loose cycles both count,
        /// so the auto-pace accessibility mode can finish the scene. Cycles taken while moving do not count.
        /// </summary>
        public BreathUse OnBreathCycle(BreathQuality quality, bool still, bool onDais = false)
        {
            bool waiting = AnyMet || (Phase == MirrorPhase.Hall && onDais);
            if (quality == BreathQuality.None || !waiting) return BreathUse.None;
            if (!still) return BreathUse.NotStill;

            if (Phase == MirrorPhase.Hall && onDais)
            {
                LightBreaths++;
                if (LightBreaths >= _t.finaleBreaths) CompleteVisit();
                return BreathUse.Light;
            }

            foreach (var th in _thoughts)
            {
                if (th.State != ThoughtState.Met) continue;
                th.Progress = Math.Min(1f, th.Progress + 1f / th.BreathsNeeded);
                if (th.Progress >= 0.999f) BeginDissolve(th);
            }
            return BreathUse.Thoughts;
        }

        /// <summary>Advance timers. Away timers run on world time (slowed while clicked out); the dissolve runs on real time.</summary>
        public void Tick(float worldDt, float realDt)
        {
            foreach (var th in _thoughts)
            {
                if (th.State == ThoughtState.Away)
                {
                    th.AwayRemaining -= worldDt;
                    if (th.AwayRemaining <= 0f)
                    {
                        th.State = ThoughtState.Heavy;
                        th.AwayRemaining = 0f;
                        ThoughtReturned?.Invoke(th);
                    }
                }
                else if (th.State == ThoughtState.Dissolving)
                {
                    th.DissolveT = Math.Min(1f, th.DissolveT + realDt / Math.Max(0.01f, _t.dissolveSeconds));
                    if (th.DissolveT >= 1f)
                    {
                        th.State = ThoughtState.Gone;
                        ThoughtGone?.Invoke(th);
                    }
                }
            }
            if (Phase == MirrorPhase.Room && _thoughts.TrueForAll(th => th.State == ThoughtState.Gone))
            {
                Phase = MirrorPhase.Clear;
                RoomCleared?.Invoke();
            }
        }

        /// <summary>The mirror opens when the room is clear and the deep-layer gate is open.</summary>
        public bool CanStepThrough(GateState mirrorDeepGate) => Phase == MirrorPhase.Clear && mirrorDeepGate == GateState.Open;

        public bool StepThrough(GateState mirrorDeepGate)
        {
            if (!CanStepThrough(mirrorDeepGate)) return false;
            Phase = MirrorPhase.Hall;
            LightBreaths = 0;
            SteppedThrough?.Invoke();
            return true;
        }

        void BeginDissolve(ThoughtInstance th)
        {
            th.State = ThoughtState.Dissolving;
            th.DissolveT = 0f;
            _model?.Apply(th.AnsweredInformed ? ResonanceAct.InformedSelfCompassion : ResonanceAct.SelfCompassion, "mirror/" + th.Thought.Id);
            _practice.RecordMet(th.Thought.Id);
            ThoughtDissolving?.Invoke(th);
        }

        void CompleteVisit()
        {
            if (Phase == MirrorPhase.Finale) return;
            Phase = MirrorPhase.Finale;
            _model?.UntangleKnot(ObjectiveKey);
            _practice.visits++;
            Finale?.Invoke();
        }
    }
}
