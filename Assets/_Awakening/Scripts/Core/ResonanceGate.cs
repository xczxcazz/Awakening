namespace Awakening.Core
{
    public enum GateState
    {
        Closed,
        /// <summary>Entry conditions met; waiting for the hold time.</summary>
        Charging,
        Open,
    }

    /// <summary>
    /// A Resonance gate from the spec's Thresholds table. Opens when R (and optionally D) hold for a time;
    /// closes only when R drops <see cref="ResonanceTuning.gateExitMargin"/> below its entry value.
    /// Closing is always a fade with a breath prompt in presentation, never a hard eject.
    /// Click-out and the Horizon Sanctuary are never gated, so they have no gate object.
    /// </summary>
    public sealed class ResonanceGate
    {
        public readonly string Id;
        public readonly float EntryResonance;
        public readonly float HoldSeconds;
        public readonly float? MaxDistortion;
        readonly float _exitMargin;
        float _charge;

        public GateState State { get; private set; }
        /// <summary>0..1 progress through the hold, for subtle presentation cues (never a number on screen).</summary>
        public float Progress => HoldSeconds <= 0f ? (State == GateState.Open ? 1f : 0f) : MathUtil.Clamp01(_charge / HoldSeconds);

        public ResonanceGate(string id, float entryResonance, float holdSeconds, float exitMargin, float? maxDistortion = null)
        {
            Id = id;
            EntryResonance = entryResonance;
            HoldSeconds = holdSeconds;
            _exitMargin = exitMargin;
            MaxDistortion = maxDistortion;
        }

        /// <summary>Returns true when the state changed.</summary>
        public bool Update(float resonance, float distortion, float realDt)
        {
            var before = State;
            bool meets = resonance >= EntryResonance && (!MaxDistortion.HasValue || distortion <= MaxDistortion.Value);
            switch (State)
            {
                case GateState.Closed:
                case GateState.Charging:
                    if (meets)
                    {
                        _charge += realDt;
                        State = _charge >= HoldSeconds ? GateState.Open : GateState.Charging;
                    }
                    else
                    {
                        _charge = 0f;
                        State = GateState.Closed;
                    }
                    break;
                case GateState.Open:
                    if (resonance < EntryResonance - _exitMargin)
                    {
                        _charge = 0f;
                        State = GateState.Closed;
                    }
                    break;
            }
            return State != before;
        }

        public static ResonanceGate ThreadInspection(ResonanceTuning t) => new ResonanceGate("thread-inspection", t.threadInspectionR, 0f, t.gateExitMargin);
        public static ResonanceGate AkashicArchive(ResonanceTuning t) => new ResonanceGate("akashic-archive", t.akashicR, t.akashicHold, t.gateExitMargin);
        public static ResonanceGate MirrorDeepLayer(ResonanceTuning t) => new ResonanceGate("mirror-deep", t.mirrorDeepR, t.mirrorDeepHold, t.gateExitMargin);
        public static ResonanceGate BinduPath(ResonanceTuning t) => new ResonanceGate("bindu-path", t.binduPathR, t.binduPathHold, t.gateExitMargin);
        public static ResonanceGate BinduEntry(ResonanceTuning t) => new ResonanceGate("bindu-entry", t.binduEntryR, t.binduEntryHold, t.gateExitMargin, t.binduEntryMaxD);
    }
}
