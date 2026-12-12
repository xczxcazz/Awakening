using System;

namespace Awakening.Core
{
    /// <summary>
    /// Numbers for the adaptive render-scale guard. Not Resonance rules, so they live here rather than in ResonanceTuning.
    /// Times are real (unscaled) seconds.
    /// </summary>
    [Serializable]
    public sealed class FrameRateGuardTuning
    {
        /// <summary>Below this average fps a measuring window counts as "low".</summary>
        public float lowFps = 40f;
        /// <summary>At or above this average fps a window counts as "headroom". Kept well above lowFps so the scale does not flip-flop.</summary>
        public float highFps = 60f;
        /// <summary>Length of one measuring window.</summary>
        public float windowSeconds = 2f;
        /// <summary>Consecutive low windows before stepping the render scale down.</summary>
        public int lowWindowsToStepDown = 2;
        /// <summary>Consecutive headroom windows before stepping the render scale back up.</summary>
        public int highWindowsToStepUp = 3;
        public float minScale = 0.6f;
        public float step = 0.1f;

        // ----- Warm-up after a scene load, a pause or a scale change -----
        /// <summary>Never measure before this much time has passed (loading, first-use shader compiles).</summary>
        public float warmupMinSeconds = 2f;
        /// <summary>Stop waiting for stable frames after this long, so a machine that is simply slow still gets helped.</summary>
        public float warmupMaxSeconds = 10f;
        /// <summary>Frames in a row that must look steady before warm-up ends early.</summary>
        public int stableFrames = 30;
        /// <summary>Steady = no frame in the run took longer than this multiple of the run's average frame time.</summary>
        public float stableSpikeRatio = 2f;
        /// <summary>A single frame longer than this is a hitch (streaming, GC, late shader compile) and is left out of the average.</summary>
        public float hitchSeconds = 0.25f;
    }

    public enum FrameRateGuardAction { None, StepDown, StepUp }

    /// <summary>
    /// Engine-free render-scale guard. The presentation layer feeds it unscaled frame times and applies <see cref="Scale"/>.
    /// It ignores a warm-up period after <see cref="Restart"/> (scene load, unpause, tier change) because the first
    /// seconds of a scene include loading and shader warm-up, which on an Intel UHD 620 read as 2 to 8 fps even when the
    /// scene then runs at 200+ fps. After warm-up it averages windows of frames, skipping hitches, steps down after
    /// sustained low fps and back up toward <see cref="MaxScale"/> after sustained headroom.
    /// </summary>
    public sealed class FrameRateGuard
    {
        readonly FrameRateGuardTuning _t;
        readonly float[] _recent;
        int _recentCount;
        int _recentHead;

        float _sinceRestart;
        float _windowTime;
        int _windowFrames;
        int _lowStreak;
        int _highStreak;

        public float Scale { get; private set; }
        public float MaxScale { get; }
        public bool WarmingUp { get; private set; }
        /// <summary>Average fps of the last finished window, or 0 before the first one.</summary>
        public float LastWindowFps { get; private set; }

        public FrameRateGuard(FrameRateGuardTuning tuning, float startScale, float maxScale)
        {
            _t = tuning ?? new FrameRateGuardTuning();
            MaxScale = maxScale;
            Scale = MathUtil.Clamp(startScale, Math.Min(_t.minScale, maxScale), maxScale);
            _recent = new float[Math.Max(1, _t.stableFrames)];
            Restart();
        }

        /// <summary>Start a new warm-up and drop all measurements. Keeps the current scale.</summary>
        public void Restart()
        {
            WarmingUp = true;
            _sinceRestart = 0f;
            _recentCount = 0;
            _recentHead = 0;
            ResetWindow();
            _lowStreak = 0;
            _highStreak = 0;
        }

        /// <summary>Feed one frame's unscaled delta time. Returns what changed, if anything.</summary>
        public FrameRateGuardAction Tick(float unscaledDeltaTime)
        {
            if (unscaledDeltaTime <= 0f) return FrameRateGuardAction.None;

            if (WarmingUp)
            {
                _sinceRestart += unscaledDeltaTime;
                Remember(unscaledDeltaTime);
                if (_sinceRestart < _t.warmupMinSeconds) return FrameRateGuardAction.None;
                if (!IsStable() && _sinceRestart < _t.warmupMaxSeconds) return FrameRateGuardAction.None;
                WarmingUp = false;
                return FrameRateGuardAction.None; // measuring starts with the next frame
            }

            if (unscaledDeltaTime > _t.hitchSeconds) return FrameRateGuardAction.None;
            _windowTime += unscaledDeltaTime;
            _windowFrames++;
            if (_windowTime < _t.windowSeconds) return FrameRateGuardAction.None;

            float fps = _windowFrames / _windowTime;
            LastWindowFps = fps;
            ResetWindow();

            if (fps < _t.lowFps) { _lowStreak++; _highStreak = 0; }
            else if (fps >= _t.highFps) { _highStreak++; _lowStreak = 0; }
            else { _lowStreak = 0; _highStreak = 0; }

            if (_lowStreak >= _t.lowWindowsToStepDown && Scale > _t.minScale + 0.001f)
            {
                Scale = Math.Max(_t.minScale, Scale - _t.step);
                Restart(); // the new scale needs its own settle time before it is judged
                return FrameRateGuardAction.StepDown;
            }
            if (_highStreak >= _t.highWindowsToStepUp && Scale < MaxScale - 0.001f)
            {
                Scale = Math.Min(MaxScale, Scale + _t.step);
                Restart();
                return FrameRateGuardAction.StepUp;
            }
            return FrameRateGuardAction.None;
        }

        void ResetWindow()
        {
            _windowTime = 0f;
            _windowFrames = 0;
        }

        void Remember(float dt)
        {
            _recent[_recentHead] = dt;
            _recentHead = (_recentHead + 1) % _recent.Length;
            if (_recentCount < _recent.Length) _recentCount++;
        }

        bool IsStable()
        {
            if (_recentCount < _recent.Length) return false;
            float sum = 0f, max = 0f;
            for (int i = 0; i < _recentCount; i++)
            {
                sum += _recent[i];
                if (_recent[i] > max) max = _recent[i];
            }
            float mean = sum / _recentCount;
            return max <= mean * _t.stableSpikeRatio && max <= _t.hitchSeconds;
        }
    }
}
