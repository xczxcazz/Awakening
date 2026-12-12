using Awakening.Core;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// The only writer of Time.timeScale. Combines pause and the astral slowdown so systems never fight over it.
    /// Physics step is scaled with time so slowed physics stays smooth.
    /// The Resonance meter ticks on unscaled (real) time: astral slows the world, not the player's inner state.
    /// </summary>
    public static class WorldTime
    {
        static float _baseFixedDelta = -1f;
        static float _astralBlend;
        static float _astralScale = 0.15f;

        public static bool Paused { get; private set; }
        public static float AstralBlend => _astralBlend;

        public static void SetPaused(bool paused)
        {
            Paused = paused;
            Apply();
        }

        public static void SetAstral(float blend, float astralTimeScale)
        {
            _astralBlend = Mathf.Clamp01(blend);
            _astralScale = astralTimeScale;
            Apply();
        }

        static void Apply()
        {
            if (_baseFixedDelta < 0f) _baseFixedDelta = Time.fixedDeltaTime;
            float scale = AstralTime.TimeScaleFor(_astralBlend, _astralScale, Paused);
            Time.timeScale = scale;
            if (scale > 0f) Time.fixedDeltaTime = _baseFixedDelta * scale;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Fast Enter Play Mode (default in Unity 6.7) skips domain reload, so reset by hand.
            Paused = false;
            _astralBlend = 0f;
            if (_baseFixedDelta > 0f) Time.fixedDeltaTime = _baseFixedDelta;
            _baseFixedDelta = -1f;
            Time.timeScale = 1f;
        }
    }
}
