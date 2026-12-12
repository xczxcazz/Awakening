using System;

namespace Awakening.Core
{
    /// <summary>
    /// Click-out settings. Decided by Mike: clicking out slows time, it does not freeze it.
    /// 0.15x matches the Marketplace browser prototype; the exact rate is still an open tuning question.
    /// </summary>
    [Serializable]
    public sealed class AstralTuning
    {
        /// <summary>World time scale while clicked out.</summary>
        public float astralTimeScale = 0.15f;
        /// <summary>Seconds (real time) for the visual blend between embodied and astral.</summary>
        public float transitionSeconds = 0.7f;
        /// <summary>Free-flight speed of awareness in astral mode, metres per real second.</summary>
        public float astralMoveSpeed = 6f;
        public float astralVerticalSpeed = 3f;
        /// <summary>Base perception radius by band (threads visible within), Fractured..Radiant, metres. 0 = whole scene.</summary>
        public float[] perceptionRadiusByBand = { 5f, 12f, 20f, 35f, 50f, 0f };
    }

    /// <summary>Pure helper for blending the world time scale between embodied (1) and astral.</summary>
    public static class AstralTime
    {
        /// <summary>Time scale for a blend value 0 (embodied) .. 1 (fully astral). Pause wins over everything.</summary>
        public static float TimeScaleFor(float astralBlend, float astralTimeScale, bool paused)
        {
            if (paused) return 0f;
            return MathUtil.Lerp(1f, astralTimeScale, astralBlend);
        }
    }
}
