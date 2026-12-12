using System;

namespace Awakening.Core.Beings
{
    /// <summary>
    /// Shape, motion and light numbers for how beings look: simple toy-like figures while embodied, and spirits of
    /// light while the player is clicked out. Cosmetic only, so it lives apart from <see cref="ResonanceTuning"/>.
    /// Exposed on the BeingStyle asset (Settings/Look/Resources) so it can be tweaked live in Play Mode.
    /// All lengths in metres, rates in Hz, angles in degrees.
    /// </summary>
    [Serializable]
    public sealed class BeingLookTuning
    {
        // ---- Transition (fractions of the click-out blend, 0 embodied .. 1 astral)
        /// <summary>The toy body has folded fully into its light by this blend.</summary>
        public float bodyFoldEnd = 0.6f;
        /// <summary>The light starts to show at this blend.</summary>
        public float lightStart = 0.15f;
        /// <summary>Extra brightness of the brief bloom while body turns into light (0 = none).</summary>
        public float bloomStrength = 0.7f;

        // ---- Toy proportions (a big friendly head on a small rounded body, stick arms and stubby legs)
        public float bodyHeight = 0.9f;
        public float bodyWidth = 0.62f;
        public float headSize = 0.58f;
        public float limbThickness = 0.11f;
        public float armLength = 0.5f;
        public float legLength = 0.36f;
        public float eyeSize = 0.08f;
        public float eyeSpacing = 0.18f;
        public float cheekSize = 0.1f;
        /// <summary>Height of the heart point above the feet: where the body folds into light and threads attach.</summary>
        public float heartHeight = 1.0f;

        // ---- Toy motion
        public float breatheRate = 0.22f;
        public float breatheAmount = 0.03f;
        public float idleSway = 2.5f;
        public float idleHeadTilt = 6f;
        /// <summary>Steps per metre walked.</summary>
        public float stepsPerMetre = 1.4f;
        public float walkBob = 0.06f;
        public float walkWaddle = 5f;
        public float armSwing = 35f;
        public float legSwing = 30f;
        /// <summary>Speed (m/s) at which the walk cycle is at full size.</summary>
        public float fullWalkSpeed = 1.6f;

        // ---- Phones (Mike, Dec 12 2026: nearly everyone holds a little flat rectangle and looks down at it)
        /// <summary>Chance (0..1) that a being holds a phone.</summary>
        public float phoneChance = 1f;
        /// <summary>Chance (0..1) that the phone is in the left hand instead of the right.</summary>
        public float phoneLeftHandChance = 0.15f;
        /// <summary>Whether the player's own figure holds one too.</summary>
        public bool playerHasPhone = false; // only the NPCs carry phones (Mike, Sneezy playtest)
        /// <summary>How far the phone arm is raised forward from hanging (degrees).</summary>
        public float phoneArmRaise = 65f;
        /// <summary>How far the phone arm turns in toward the middle of the body (degrees).</summary>
        public float phoneArmInward = 30f;
        /// <summary>Head tilt down toward the phone (degrees). Not a full hunch.</summary>
        public float phoneHeadDown = 28f;
        /// <summary>Tilt of the phone toward the face (degrees).</summary>
        public float phoneTilt = 50f;
        public float phoneWidth = 0.09f;
        public float phoneLength = 0.16f;
        public float phoneThickness = 0.016f;
        /// <summary>Average seconds between glances up from the phone.</summary>
        public float glanceEvery = 9f;
        /// <summary>How long a glance up lasts (seconds).</summary>
        public float glanceSeconds = 1.6f;

        // ---- Light form
        public float coreSize = 0.42f;
        public float haloSize = 1.7f;
        /// <summary>Vertical stretch of the light, so it reads as a soft spirit rather than a perfect ball.</summary>
        public float spiritStretch = 1.25f;
        /// <summary>How far the light rises above the heart point once out.</summary>
        public float lightRise = 0.15f;
        public float floatAmount = 0.08f;
        public float floatRate = 0.35f;
        public float pulseRate = 0.5f;
        public float pulseAmount = 0.12f;
        public int moteCount = 3;
        public float moteSize = 0.13f;
        public float moteOrbit = 0.42f;
        public float moteSpeed = 0.6f;
        /// <summary>How much of the being's toy colour survives in its light (0 = pure warm white).</summary>
        public float colourInLight = 0.4f;
        /// <summary>How far tension pulls the light toward the knotted colour.</summary>
        public float tensionTint = 0.55f;
        /// <summary>How much tension dims the light (it never goes dark).</summary>
        public float tensionDim = 0.4f;
        /// <summary>Unsteadiness of a tense being's light.</summary>
        public float tensionFlicker = 0.2f;
        /// <summary>
        /// Light brightness when the player's Resonance is 0, relative to 1 at Resonance 100. Kept close to 1 on purpose:
        /// the meter is never shown as a number, the world only gets a little clearer as the player settles.
        /// </summary>
        public float brightnessAtLowResonance = 0.75f;
    }

    /// <summary>Engine-free colour for look maths (linear 0..1 channels).</summary>
    public readonly struct Rgb : IEquatable<Rgb>
    {
        public readonly float R, G, B;
        public Rgb(float r, float g, float b) { R = r; G = g; B = b; }
        public static Rgb Lerp(Rgb a, Rgb b, float t)
        {
            t = MathUtil.Clamp01(t);
            return new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }
        public float Luma => 0.2126f * R + 0.7152f * G + 0.0722f * B;
        public bool Equals(Rgb o) => R == o.R && G == o.G && B == o.B;
        public override bool Equals(object obj) => obj is Rgb o && Equals(o);
        public override int GetHashCode() => (R, G, B).GetHashCode();
        public override string ToString() => $"({R:0.###}, {G:0.###}, {B:0.###})";
    }

    /// <summary>One frame of toy motion, applied by the figure view. Angles in degrees, offsets in metres.</summary>
    public struct ToyPose
    {
        public float Bob;
        public float Waddle;
        public float ArmSwing;
        public float LegSwing;
        public float HeadTilt;
        /// <summary>Uniform body scale for breathing, around 1.</summary>
        public float Breath;
    }

    /// <summary>Pure functions behind the being look, so the feel can be tested and tuned without the engine.</summary>
    public static class BeingLook
    {
        const float TwoPi = (float)(Math.PI * 2.0);

        static float SmoothStep(float edge0, float edge1, float x)
        {
            if (edge1 <= edge0) return x >= edge1 ? 1f : 0f;
            float t = MathUtil.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Scale of the toy body for a click-out blend: 1 embodied, folding to 0 into the heart light.</summary>
        public static float BodyScale(float blend, BeingLookTuning t) => 1f - SmoothStep(0f, t.bodyFoldEnd, blend);

        /// <summary>Visibility of the light form for a click-out blend: 0 embodied, 1 fully out.</summary>
        public static float LightAmount(float blend, BeingLookTuning t) => SmoothStep(t.lightStart, 1f, blend);

        /// <summary>A brief swell of extra light while the body becomes light (either direction); 0 at both ends.</summary>
        public static float Bloom(float blend, BeingLookTuning t)
        {
            float span = Math.Max(0.01f, t.bodyFoldEnd - t.lightStart);
            float k = MathUtil.Clamp01((blend - t.lightStart) / span);
            return t.bloomStrength * (float)Math.Sin(k * Math.PI);
        }

        /// <summary>
        /// Colour of a being's light: warm white carrying a little of its toy colour, drawn toward the knotted colour
        /// by tension (0 free .. 1 fully knotted).
        /// </summary>
        public static Rgb LightColour(Rgb toyColour, Rgb warmWhite, Rgb knotted, float tension, BeingLookTuning t)
        {
            var own = Rgb.Lerp(warmWhite, toyColour, t.colourInLight);
            return Rgb.Lerp(own, knotted, MathUtil.Clamp01(tension) * t.tensionTint);
        }

        /// <summary>
        /// Light brightness multiplier. Breathes slowly, dims and wavers a little with tension, and is a touch clearer
        /// when the player's Resonance (0..100) is high. Never below a visible floor.
        /// </summary>
        public static float Brightness(float resonance, float tension, float time, float phase, BeingLookTuning t)
        {
            tension = MathUtil.Clamp01(tension);
            float clarity = MathUtil.Lerp(t.brightnessAtLowResonance, 1f, MathUtil.Clamp01(resonance / 100f));
            float pulse = 1f + t.pulseAmount * (float)Math.Sin(TwoPi * t.pulseRate * time + phase);
            // Two out-of-step waves make an uneasy flicker rather than a steady beat.
            float waver = (float)(Math.Sin(time * 7.3f + phase * 3f) * Math.Sin(time * 3.1f + phase));
            float flicker = 1f - tension * t.tensionFlicker * (0.5f + 0.5f * waver);
            float calm = 1f - tension * t.tensionDim;
            return Math.Max(0.15f, clarity * pulse * flicker * calm);
        }

        /// <summary>
        /// Toy pose for this frame. <paramref name="stride"/> is the walk-cycle angle (radians), advanced by distance
        /// walked; <paramref name="speed"/> is ground speed in m/s; <paramref name="time"/> drives idle breathing.
        /// </summary>
        public static ToyPose Pose(float time, float phase, float stride, float speed, BeingLookTuning t)
        {
            float walk = MathUtil.Clamp01(speed / Math.Max(0.01f, t.fullWalkSpeed));
            float idle = 1f - walk;
            float s = (float)Math.Sin(stride);
            float breath = (float)Math.Sin(TwoPi * t.breatheRate * time + phase);
            return new ToyPose
            {
                Bob = walk * t.walkBob * Math.Abs((float)Math.Sin(stride)),
                Waddle = walk * t.walkWaddle * s + idle * t.idleSway * (float)Math.Sin(TwoPi * t.breatheRate * 0.5f * time + phase * 1.7f),
                ArmSwing = walk * t.armSwing * s,
                LegSwing = walk * t.legSwing * s,
                HeadTilt = idle * t.idleHeadTilt * (float)Math.Sin(TwoPi * 0.07f * time + phase * 2.3f),
                Breath = 1f + t.breatheAmount * breath,
            };
        }

        /// <summary>Whether the being with this seed holds a phone.</summary>
        public static bool HasPhone(int seed, BeingLookTuning t) => Pick(seed, 8, 1000) < t.phoneChance * 1000f;

        /// <summary>Whether the phone is in the left hand (mostly right).</summary>
        public static bool PhoneInLeftHand(int seed, BeingLookTuning t) => Pick(seed, 9, 1000) < t.phoneLeftHandChance * 1000f;

        /// <summary>
        /// How much a phone holder is looking down at it: 1 most of the time, easing to 0 for a short glance up every
        /// <see cref="BeingLookTuning.glanceEvery"/> seconds or so. Each being glances on its own schedule.
        /// </summary>
        public static float PhoneGaze(float time, float phase, BeingLookTuning t)
        {
            float every = Math.Max(t.glanceSeconds + 0.5f, t.glanceEvery);
            // Phase spreads beings across the cycle and stretches each one's period a little.
            float period = every * (0.8f + 0.4f * (phase / TwoPi));
            float local = (time + phase / TwoPi * period) % period;
            if (local < 0f) local += period;
            float g = Math.Max(0.01f, t.glanceSeconds);
            if (local >= g) return 1f;
            float k = local / g; // 0..1 through the glance
            float up = (float)Math.Sin(k * Math.PI);
            return 1f - MathUtil.Clamp01(up * 1.6f);
        }

        /// <summary>Walk-cycle angle advanced by <paramref name="metres"/> walked.</summary>
        public static float AdvanceStride(float stride, float metres, BeingLookTuning t)
        {
            stride += metres * t.stepsPerMetre * (float)Math.PI;
            return stride % TwoPi;
        }

        /// <summary>Deterministic pick in [0, count) for a seed and a channel, so each being keeps its colours.</summary>
        public static int Pick(int seed, int channel, int count)
        {
            if (count <= 0) return 0;
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ (uint)(channel + 1) * 2246822519u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (int)(h % (uint)count);
            }
        }

        /// <summary>Stable 0..2π phase per seed so beings breathe and pulse out of step with each other.</summary>
        public static float Phase(int seed) => Pick(seed, 99, 1000) / 1000f * TwoPi;
    }
}
