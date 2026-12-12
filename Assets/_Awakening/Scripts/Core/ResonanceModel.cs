using System;
using System.Collections.Generic;

namespace Awakening.Core
{
    /// <summary>
    /// The Resonance model from the Resonance Meter spec v0.1.
    ///
    ///   R = clamp(C - D, 0, 100)
    ///
    /// C (Coherence) is slow, earned state. D (Ego Distortion) is fast, reactive noise.
    /// Coherence never decays from idling (decided by Mike). Nothing here ends the game or locks the player out.
    ///
    /// Engine-free: tick it with real (unscaled) seconds. Astral mode slows the world, not the meter.
    /// </summary>
    public sealed partial class ResonanceModel
    {
        readonly ResonanceTuning _t;
        readonly BandTracker _band;

        // Once-only keys for compassion, knots, self-compassion forms.
        readonly HashSet<string> _usedOnceKeys = new HashSet<string>();
        // Bump cooldowns per NPC.
        readonly Dictionary<string, float> _lastBumpAt = new Dictionary<string, float>();
        // Harm events: id -> D added, for repair.
        readonly Dictionary<int, float> _harmDistortion = new Dictionary<int, float>();
        readonly HashSet<int> _repairedHarms = new HashSet<int>();
        int _nextHarmId = 1;

        // Breath state.
        readonly Queue<(float time, float gain)> _breathGains = new Queue<(float, float)>();
        readonly Queue<float> _recentCycleLengths = new Queue<float>();
        float _lastBreathAt = float.NegativeInfinity;

        // Stillness state.
        float _stillSeconds;

        // Spiral state.
        float _spiralMultiplier = 1f;
        float _lastReactiveAt = float.NegativeInfinity;

        // Decay state.
        float _lastDistortionEventAt = float.NegativeInfinity;
        float _agitationShare; // portion of D that came from agitation (capped)

        // Life statistics for the Akashic review.
        double _weightedResonance;
        double _lifeSeconds;

        public ResonanceModel(ResonanceTuning tuning, float maturity = 0f, float karmicResidue = 0f)
        {
            _t = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Maturity = MathUtil.Clamp(maturity, 0f, _t.maturityCap);
            KarmicResidue = MathUtil.Clamp(karmicResidue, 0f, _t.residueCap);
            Coherence = MathUtil.Clamp(_t.StartCoherenceFor(Maturity), 0f, _t.coherenceMax);
            Distortion = KarmicResidue;
            _band = new BandTracker(_t, Resonance);
        }

        public ResonanceTuning Tuning => _t;

        /// <summary>Coherence, 0..100. Slow.</summary>
        public float Coherence { get; private set; }
        /// <summary>Ego Distortion, 0..60. Fast.</summary>
        public float Distortion { get; private set; }
        /// <summary>Resonance, derived, 0..100. Never shown to the player as a number.</summary>
        public float Resonance => MathUtil.Clamp(Coherence - Distortion, 0f, 100f);
        /// <summary>Inner Maturity, 0..30. Carries across lives.</summary>
        public float Maturity { get; private set; }
        /// <summary>Karmic residue acts as a floor on D until cleared by role-reversal acts.</summary>
        public float KarmicResidue { get; private set; }
        public float CoherenceFloor => _t.FloorFor(Maturity);
        public ResonanceBand Band => _band.Current;

        /// <summary>True while clicked out. Stillness and breath gains pause; D decays faster.</summary>
        public bool InAstral { get; set; }
        /// <summary>All rates freeze while paused (menus). Review time excludes paused time.</summary>
        public bool Paused { get; set; }
        /// <summary>True while a breath cycle is in progress (the breath key is engaged).</summary>
        public bool Breathing { get; set; }

        /// <summary>Unpaused real seconds this life.</summary>
        public float Elapsed { get; private set; }
        public float SpiralMultiplier => _spiralMultiplier;

        public int KnotsUntangled { get; private set; }
        public int RepairedHarms => _repairedHarms.Count;
        public int UnrepairedHarms => _harmDistortion.Count - _repairedHarms.Count;
        public double AverageResonance => _lifeSeconds > 0 ? _weightedResonance / _lifeSeconds : Resonance;
        public double LifeSeconds => _lifeSeconds;

        /// <summary>Raised with (previous, current) when the band changes after hysteresis.</summary>
        public event Action<ResonanceBand, ResonanceBand> BandChanged;
        /// <summary>Raised when a harm is logged, for the Akashic Record.</summary>
        public event Action<int, string> HarmLogged;
        /// <summary>Raised after a tagged act takes effect (not when a once-only key was already used). Audio and feedback listen here.</summary>
        public event Action<ResonanceAct> ActApplied;
        /// <summary>Raised with the knot id when a scene objective knot is untangled.</summary>
        public event Action<string> KnotReleased;
        /// <summary>Raised for every scored breath cycle (Loose or Paced), including while clicked out.</summary>
        public event Action<BreathQuality> BreathCompleted;

        // ------------------------------------------------------------------ continuous

        /// <summary>Advance the model. <paramref name="realDt"/> is unscaled seconds; clamped to 0.1 s.</summary>
        public void Tick(float realDt, MotionSample motion)
        {
            if (Paused || realDt <= 0f) return;
            float dt = Math.Min(realDt, _t.maxDeltaTime);
            Elapsed += dt;

            // Active stillness: embodied, no locomotion, recent breath input, after warm-up.
            if (!InAstral && motion.IsStill)
            {
                _stillSeconds += dt;
                bool breathRecent = Elapsed - _lastBreathAt <= _t.stillnessNeedsBreathWithinSeconds;
                if (_stillSeconds >= _t.stillnessWarmupSeconds && breathRecent)
                {
                    float minute = (_stillSeconds - _t.stillnessWarmupSeconds) / 60f;
                    int idx = (int)minute;
                    float perMinute = idx < _t.stillnessGainPerMinute.Length
                        ? _t.stillnessGainPerMinute[idx]
                        : _t.stillnessGainAfterPerMinute;
                    if (Coherence < _t.stillnessCeiling)
                    {
                        Coherence = Math.Min(_t.stillnessCeiling, Coherence + perMinute / 60f * dt);
                    }
                    AddDistortionRaw(_t.stillnessDistortionPerSecond * dt);
                }
            }
            else
            {
                _stillSeconds = 0f;
            }

            // Agitation adds a little D, capped by its own share.
            if (motion.IsAgitated && _agitationShare < _t.agitationDistortionCap)
            {
                float add = Math.Min(_t.agitationDistortionPerSecond * dt, _t.agitationDistortionCap - _agitationShare);
                _agitationShare += add;
                AddDistortionRaw(add);
                _lastDistortionEventAt = Elapsed;
            }

            // D decay toward the karmic residue floor.
            if (Elapsed - _lastDistortionEventAt >= _t.distortionDecayDelaySeconds)
            {
                float halfLife = Breathing ? _t.distortionHalfLifeBreathing : _t.distortionHalfLifeCalm;
                if (InAstral) halfLife /= _t.astralDecayMultiplier;
                float before = Distortion;
                Distortion = MathUtil.DecayToward(Distortion, KarmicResidue, halfLife, dt);
                if (before > 0f) _agitationShare *= Distortion / before;
            }

            // C climbs back to its floor after harm. No idle decay, ever.
            float floor = CoherenceFloor;
            if (Coherence < floor)
            {
                Coherence = Math.Min(floor, Coherence + _t.coherenceRecoveryPerMinute / 60f * dt);
            }

            // Prune the rolling breath-gain window.
            while (_breathGains.Count > 0 && Elapsed - _breathGains.Peek().time > 60f) _breathGains.Dequeue();

            _weightedResonance += Resonance * dt;
            _lifeSeconds += dt;
            UpdateBand();
        }

        // ------------------------------------------------------------------ discrete events

        /// <summary>
        /// Apply a tagged choice or act. <paramref name="onceKey"/> enforces the spec's limits,
        /// e.g. "teo/encounter-1" for Patient or "knot/teo" for InformedCompassion. Returns false if the
        /// key was already used (no effect). Harm returns its id through <see cref="LastHarmId"/>.
        /// </summary>
        public bool Apply(ResonanceAct act, string onceKey = null)
        {
            if (Paused) return false;
            switch (act)
            {
                case ResonanceAct.Neutral:
                    ActApplied?.Invoke(act);
                    return true;
                case ResonanceAct.Patient:
                    if (!ConsumeOnce("patient:", onceKey)) return false;
                    AddCoherence(_t.patientCoherence);
                    AddDistortionRaw(_t.patientDistortion);
                    break;
                case ResonanceAct.InformedCompassion:
                    if (!ConsumeOnce("informed:", onceKey)) return false;
                    AddCoherence(_t.patientCoherence * _t.informedMultiplier);
                    AddDistortionRaw(_t.informedDistortion);
                    break;
                case ResonanceAct.SelfCompassion:
                    if (!ConsumeOnce("self:", onceKey)) return false;
                    AddCoherence(_t.selfCompassionCoherence);
                    AddDistortionRaw(_t.selfCompassionDistortion);
                    break;
                case ResonanceAct.InformedSelfCompassion:
                    if (!ConsumeOnce("self:", onceKey)) return false;
                    AddCoherence(_t.selfCompassionCoherence * _t.informedMultiplier);
                    AddDistortionRaw(_t.selfCompassionDistortion * _t.informedMultiplier);
                    break;
                case ResonanceAct.Reactive:
                    ApplyReactive(_t.reactiveCoherence, _t.reactiveDistortion);
                    break;
                case ResonanceAct.Aggressive:
                    ApplyReactive(_t.aggressiveCoherence, _t.aggressiveDistortion);
                    break;
                case ResonanceAct.Harm:
                    float added = ApplyReactive(_t.harmCoherence, _t.harmDistortion);
                    LastHarmId = _nextHarmId++;
                    _harmDistortion[LastHarmId] = added;
                    HarmLogged?.Invoke(LastHarmId, onceKey);
                    break;
            }
            UpdateBand();
            ActApplied?.Invoke(act);
            return true;
        }

        /// <summary>Id of the most recent harm, for a later <see cref="Repair"/>.</summary>
        public int LastHarmId { get; private set; }

        /// <summary>Apology or restorative act after own harm. Removes up to 50% of that harm's D, +2 C. Once per harm.</summary>
        public bool Repair(int harmId)
        {
            if (Paused || !_harmDistortion.TryGetValue(harmId, out float harmD) || _repairedHarms.Contains(harmId)) return false;
            _repairedHarms.Add(harmId);
            AddCoherence(_t.repairCoherence);
            AddDistortionRaw(-harmD * _t.repairDistortionFraction);
            UpdateBand();
            return true;
        }

        /// <summary>Scene objective met: both knots clear. +10 C and D drops to its floor. Once per knot.</summary>
        public bool UntangleKnot(string knotId)
        {
            if (Paused || !ConsumeOnce("untangled:", knotId)) return false;
            AddCoherence(_t.knotUntangledCoherence);
            Distortion = KarmicResidue;
            _agitationShare = 0f;
            KnotsUntangled++;
            UpdateBand();
            KnotReleased?.Invoke(knotId);
            return true;
        }

        /// <summary>Collision while running. +2 D, once per NPC per 10 s.</summary>
        public void Bump(string npcId)
        {
            if (Paused) return;
            if (npcId != null && _lastBumpAt.TryGetValue(npcId, out float at) && Elapsed - at < _t.bumpCooldownSeconds) return;
            if (npcId != null) _lastBumpAt[npcId] = Elapsed;
            AddDistortionRaw(_t.bumpDistortion);
            _lastDistortionEventAt = Elapsed;
            UpdateBand();
        }

        /// <summary>
        /// A completed breath cycle (keyboard or controller: hold to inhale, release to exhale).
        /// Gains pause in astral mode. Returns how the cycle was scored.
        /// </summary>
        public BreathQuality BreathCycle(float inhaleSeconds, float exhaleSeconds)
        {
            if (Paused) return BreathQuality.None;
            float length = inhaleSeconds + exhaleSeconds;
            if (length <= 0f) return BreathQuality.None;
            _lastBreathAt = Elapsed;

            float target = _t.BreathCycleSeconds;
            float error = Math.Abs(length - target) / target;
            BreathQuality q = error <= _t.breathTightTolerance ? BreathQuality.Paced
                : error <= _t.breathLooseTolerance ? BreathQuality.Loose
                : BreathQuality.None;
            if (q == BreathQuality.None) return q;
            BreathCompleted?.Invoke(q);

            // One paced cycle resets the reactivity spiral, even while clicked out.
            if (q == BreathQuality.Paced) _spiralMultiplier = 1f;
            if (InAstral) return q;

            float gainMult = LooksScripted(length) ? _t.breathMacroGainMultiplier : 1f;
            float dC = (q == BreathQuality.Paced ? _t.pacedBreathCoherence : _t.looseBreathCoherence) * gainMult;
            float dD = (q == BreathQuality.Paced ? _t.pacedBreathDistortion : _t.looseBreathDistortion) * gainMult;

            float used = 0f;
            foreach (var g in _breathGains) used += g.gain;
            dC = Math.Min(dC, _t.breathCoherenceCapPerMinute - used);
            // Breath shares the stillness ceiling (C 70): anything above Clear must come from compassionate action.
            dC = Math.Max(0f, Math.Min(dC, _t.stillnessCeiling - Coherence));
            if (dC > 0f)
            {
                AddCoherence(dC);
                _breathGains.Enqueue((Elapsed, dC));
            }
            AddDistortionRaw(dD);
            UpdateBand();
            return q;
        }

        /// <summary>Role-reversal act (helping someone in the position you once hurt) clears 5 residue.</summary>
        public void ClearResidue(float amount)
        {
            KarmicResidue = Math.Max(0f, KarmicResidue - amount);
        }

        // ------------------------------------------------------------------ helpers

        float ApplyReactive(float dC, float dD)
        {
            if (Elapsed - _lastReactiveAt <= _t.spiralWindowSeconds)
                _spiralMultiplier = Math.Min(_t.spiralCap, _spiralMultiplier * _t.spiralStep);
            else
                _spiralMultiplier = 1f;
            _lastReactiveAt = Elapsed;

            AddCoherence(dC);
            float before = Distortion;
            AddDistortionRaw(dD * _spiralMultiplier);
            _lastDistortionEventAt = Elapsed;
            return Distortion - before;
        }

        void AddCoherence(float delta)
        {
            Coherence = MathUtil.Clamp(Coherence + delta, 0f, _t.coherenceMax);
        }

        void AddDistortionRaw(float delta)
        {
            Distortion = MathUtil.Clamp(Distortion + delta, KarmicResidue, _t.distortionCap);
        }

        bool ConsumeOnce(string prefix, string key)
        {
            if (string.IsNullOrEmpty(key)) return true;
            return _usedOnceKeys.Add(prefix + key);
        }

        bool LooksScripted(float cycleLength)
        {
            _recentCycleLengths.Enqueue(cycleLength);
            while (_recentCycleLengths.Count > _t.breathMacroWindow) _recentCycleLengths.Dequeue();
            if (_recentCycleLengths.Count < _t.breathMacroWindow) return false;
            float min = float.MaxValue, max = float.MinValue, sum = 0f;
            foreach (var l in _recentCycleLengths)
            {
                if (l < min) min = l;
                if (l > max) max = l;
                sum += l;
            }
            float mean = sum / _recentCycleLengths.Count;
            return mean > 0f && (max - min) / mean < _t.breathMacroVariance;
        }

        void UpdateBand()
        {
            var before = _band.Current;
            if (_band.Update(Resonance)) BandChanged?.Invoke(before, _band.Current);
        }
    }
}
