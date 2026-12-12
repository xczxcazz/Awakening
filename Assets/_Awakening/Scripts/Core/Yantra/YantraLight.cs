using System;

namespace Awakening.Core.Yantra
{
    /// <summary>Linear RGB, 0..1, so Core stays free of UnityEngine.Color.</summary>
    [Serializable]
    public struct YColor
    {
        public float r, g, b;
        public YColor(float r, float g, float b) { this.r = r; this.g = g; this.b = b; }
        public static YColor Lerp(YColor a, YColor c, float t)
        {
            t = MathUtil.Clamp01(t);
            return new YColor(a.r + (c.r - a.r) * t, a.g + (c.g - a.g) * t, a.b + (c.b - a.b) * t);
        }
    }

    /// <summary>
    /// How the yantra lights and sounds. Cosmetic and audio numbers only (no Resonance rules), so it lives apart
    /// from <see cref="ResonanceTuning"/>, like <see cref="Beings.BeingLookTuning"/>.
    /// </summary>
    [Serializable]
    public sealed class YantraTuning
    {
        // ---- Light
        /// <summary>Circuits lit at Resonance 0 and at full Resonance. 9 = all nine, bindu included.</summary>
        public float circuitsLitAtZero = 1f, circuitsLitAtFull = 9f;
        /// <summary>A circuit fades in over this much of the circuit count (soft edge between lit and unlit).</summary>
        public float circuitFadeWidth = 0.8f;
        /// <summary>Unlit circuits never vanish: the whole figure is always faintly there, waiting.</summary>
        public float unlitLevel = 0.12f;
        /// <summary>Ego Distortion dims the figure by up to this fraction (never flickers).</summary>
        public float distortionDim = 0.5f;
        /// <summary>Outer circuit colour (warm gold, earth) to inner circuits (Mike's Bindu: warm white, a blanket).</summary>
        public YColor outerColor = new YColor(1.00f, 0.62f, 0.28f);
        public YColor innerColor = new YColor(1.00f, 0.92f, 0.78f);
        public YColor binduColor = new YColor(1.00f, 0.98f, 0.94f);
        /// <summary>Distortion pulls colour toward a dull amber.</summary>
        public YColor distortedColor = new YColor(0.62f, 0.42f, 0.30f);
        /// <summary>Slow turn of the background motif, degrees per second. Zero in the finale.</summary>
        public float backgroundTurnDegPerSec = 1.2f;

        // ---- Sound: nine circuits, nine harmonics of the scene root
        /// <summary>Master level of the yantra voice before the soundscape volume.</summary>
        public float voiceLevel = 0.05f;
        /// <summary>Partial n is n x root. Higher partials are quieter by 1 / n^rolloff.</summary>
        public float partialRolloff = 1.1f;
        /// <summary>
        /// Most a partial is pulled off its true harmonic by Ego Distortion, in cents. Off-harmonic partials beat
        /// and stop fusing into one tone; at zero distortion all nine fuse and are heard as a single warm note.
        /// </summary>
        public float distortionSpreadCents = 22f;
        /// <summary>Each partial breathes with its own slow swell so the chord feels alive, never static.</summary>
        public float shimmerDepth = 0.25f;
        public float shimmerBaseHz = 0.05f;
    }

    /// <summary>Per-frame state of the nine circuits: brightness 0..1 and colour.</summary>
    public struct YantraGlow
    {
        public float c0, c1, c2, c3, c4, c5, c6, c7, c8;
        public float dim;      // 1 - distortion dim
        public float distort;  // 0..1, for colour

        public float this[int i]
        {
            get
            {
                switch (i)
                {
                    case 0: return c0; case 1: return c1; case 2: return c2; case 3: return c3; case 4: return c4;
                    case 5: return c5; case 6: return c6; case 7: return c7; default: return c8;
                }
            }
            set
            {
                switch (i)
                {
                    case 0: c0 = value; break; case 1: c1 = value; break; case 2: c2 = value; break;
                    case 3: c3 = value; break; case 4: c4 = value; break; case 5: c5 = value; break;
                    case 6: c6 = value; break; case 7: c7 = value; break; default: c8 = value; break;
                }
            }
        }
    }

    /// <summary>Pure rules: how far in the yantra is lit, what colour each circuit is, and what it sounds like.</summary>
    public static class YantraLight
    {
        /// <summary>
        /// Circuits light from the outside in, like walking the yantra toward its centre.
        /// </summary>
        /// <param name="resonance01">Smoothed visual Resonance, 0..1.</param>
        /// <param name="distortion01">Smoothed visual Ego Distortion, 0..1.</param>
        /// <param name="approach01">Extra light from walking inward in the finale (0 elsewhere). Never dims.</param>
        public static YantraGlow Glow(YantraTuning t, float resonance01, float distortion01, float approach01 = 0f)
        {
            float lit = CircuitsLit(t, resonance01, approach01);
            var g = new YantraGlow { distort = MathUtil.Clamp01(distortion01) };
            g.dim = 1f - t.distortionDim * g.distort;
            float w = Math.Max(0.05f, t.circuitFadeWidth);
            for (int i = 0; i < SriYantra.CircuitCount; i++)
            {
                // Circuit i is fully lit once lit >= i + 1, and starts to glow at lit = i + 1 - w.
                float x = MathUtil.Clamp01((lit - (i + 1 - w)) / w);
                float s = x * x * (3f - 2f * x);
                g[i] = t.unlitLevel + (1f - t.unlitLevel) * s;
            }
            return g;
        }

        public static float CircuitsLit(YantraTuning t, float resonance01, float approach01 = 0f)
        {
            float byResonance = MathUtil.Lerp(t.circuitsLitAtZero, t.circuitsLitAtFull, resonance01);
            float byApproach = SriYantra.CircuitCount * MathUtil.Clamp01(approach01);
            return MathUtil.Clamp(Math.Max(byResonance, byApproach), 0f, SriYantra.CircuitCount);
        }

        /// <summary>Colour of a circuit at full light, before dimming: warm gold outside to warm white at the bindu.</summary>
        public static YColor CircuitColor(YantraTuning t, int circuit, float distortion01)
        {
            YColor c = circuit >= SriYantra.BinduCircuit
                ? t.binduColor
                : YColor.Lerp(t.outerColor, t.innerColor, circuit / (float)(SriYantra.CircuitCount - 2));
            return YColor.Lerp(c, t.distortedColor, distortion01 * 0.6f);
        }

        /// <summary>Frequency ratio to the root of the voice for circuit <paramref name="circuit"/>: harmonic n = circuit + 1.</summary>
        public static float PartialRatio(YantraTuning t, int circuit, float distortion01)
        {
            int n = circuit + 1;
            if (n == 1) return 1f; // the ground never moves
            // Alternate sharp and flat, wider for higher partials, so the spread is audible as beating, not as a
            // new chord.
            float sign = (n & 1) == 0 ? 1f : -1f;
            float cents = sign * t.distortionSpreadCents * MathUtil.Clamp01(distortion01) * (n - 1) / 8f;
            return n * (float)Math.Pow(2.0, cents / 1200.0);
        }

        /// <summary>Gain of the partial for circuit <paramref name="circuit"/>: lit circuits sound, unlit ones are silent.</summary>
        public static float PartialGain(YantraTuning t, in YantraGlow glow, int circuit)
        {
            // Map brightness above the unlit floor to 0..1 so an unlit circuit is silent.
            float lit = MathUtil.Clamp01((glow[circuit] - t.unlitLevel) / Math.Max(0.001f, 1f - t.unlitLevel));
            return lit * t.voiceLevel / (float)Math.Pow(circuit + 1, t.partialRolloff);
        }
    }
}
