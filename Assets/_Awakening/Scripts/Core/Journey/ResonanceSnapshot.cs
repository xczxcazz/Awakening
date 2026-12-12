using System;
using System.Collections.Generic;

namespace Awakening.Core
{
    /// <summary>
    /// The saved part of a life's <see cref="ResonanceModel"/>: the meter, once-only acts, harms and the life statistics the
    /// Akashic review reads. Moment-to-moment state (breath queue, stillness timer, reactivity spiral) is not saved, so a
    /// resumed life starts calm-neutral on those. Plain fields and lists so Unity's JsonUtility can write it.
    /// </summary>
    [Serializable]
    public sealed class ResonanceSnapshot
    {
        public float coherence;
        public float distortion;
        public float maturity;
        public float karmicResidue;
        public float elapsed;
        public int knotsUntangled;
        public double weightedResonance;
        public double lifeSeconds;
        public int nextHarmId = 1;
        public int lastHarmId;
        public List<string> usedOnceKeys = new List<string>();
        public List<int> harmIds = new List<int>();
        public List<float> harmDistortion = new List<float>();
        public List<int> repairedHarms = new List<int>();
    }

    public sealed partial class ResonanceModel
    {
        /// <summary>Copy the state worth saving. The model is unchanged.</summary>
        public ResonanceSnapshot Capture()
        {
            var s = new ResonanceSnapshot
            {
                coherence = Coherence,
                distortion = Distortion,
                maturity = Maturity,
                karmicResidue = KarmicResidue,
                elapsed = Elapsed,
                knotsUntangled = KnotsUntangled,
                weightedResonance = _weightedResonance,
                lifeSeconds = _lifeSeconds,
                nextHarmId = _nextHarmId,
                lastHarmId = LastHarmId,
            };
            s.usedOnceKeys.AddRange(_usedOnceKeys);
            s.usedOnceKeys.Sort(StringComparer.Ordinal);
            foreach (var kv in _harmDistortion)
            {
                s.harmIds.Add(kv.Key);
                s.harmDistortion.Add(kv.Value);
            }
            s.repairedHarms.AddRange(_repairedHarms);
            return s;
        }

        /// <summary>Rebuild a life from a save. Values outside the tuning's ranges are clamped, never trusted.</summary>
        public static ResonanceModel Restore(ResonanceTuning tuning, ResonanceSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            return new ResonanceModel(tuning, snapshot);
        }

        ResonanceModel(ResonanceTuning tuning, ResonanceSnapshot s)
        {
            _t = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Maturity = MathUtil.Clamp(Finite(s.maturity), 0f, _t.maturityCap);
            KarmicResidue = MathUtil.Clamp(Finite(s.karmicResidue), 0f, _t.residueCap);
            Coherence = MathUtil.Clamp(Finite(s.coherence), 0f, _t.coherenceMax);
            Distortion = MathUtil.Clamp(Finite(s.distortion), KarmicResidue, _t.distortionCap);
            Elapsed = Math.Max(0f, Finite(s.elapsed));
            KnotsUntangled = Math.Max(0, s.knotsUntangled);
            _lifeSeconds = s.lifeSeconds > 0 && !double.IsInfinity(s.lifeSeconds) ? s.lifeSeconds : 0;
            _weightedResonance = _lifeSeconds > 0 ? Math.Max(0, Math.Min(s.weightedResonance, _lifeSeconds * 100.0)) : 0;
            if (s.usedOnceKeys != null)
                foreach (var k in s.usedOnceKeys)
                    if (!string.IsNullOrEmpty(k)) _usedOnceKeys.Add(k);
            int maxHarm = 0;
            if (s.harmIds != null && s.harmDistortion != null)
            {
                int n = Math.Min(s.harmIds.Count, s.harmDistortion.Count);
                for (int i = 0; i < n; i++)
                {
                    _harmDistortion[s.harmIds[i]] = Math.Max(0f, Finite(s.harmDistortion[i]));
                    maxHarm = Math.Max(maxHarm, s.harmIds[i]);
                }
            }
            if (s.repairedHarms != null)
                foreach (var id in s.repairedHarms)
                    if (_harmDistortion.ContainsKey(id)) _repairedHarms.Add(id);
            _nextHarmId = Math.Max(s.nextHarmId, maxHarm + 1);
            LastHarmId = s.lastHarmId;
            _band = new BandTracker(_t, Resonance);
        }

        static float Finite(float v) => float.IsNaN(v) || float.IsInfinity(v) ? 0f : v;
    }
}
