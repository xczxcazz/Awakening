using Awakening.Core;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Breath pacing from keyboard or controller only (mic and wearables wait for the VR release).
    /// Hold = inhale, release = exhale; a cycle completes on the next press.
    /// FollowAlong: one press per cycle. AutoPace: grants a loose cycle automatically for players who cannot use timed holds.
    /// </summary>
    public sealed class BreathInput : MonoBehaviour
    {
        enum Phase { Idle, Inhaling, Exhaling }

        Phase _phase = Phase.Idle;
        float _inhaleStart, _exhaleStart, _lastPress = -999f, _autoTimer;
        bool _wasHeld;

        /// <summary>0..1 position in the target breath cycle, for a pacing orb or the bindu-light pulse.</summary>
        public static float PacingPhase01 { get; private set; }
        public static BreathQuality LastQuality { get; private set; }
        /// <summary>Raised after every completed cycle with its score (None when off pace). Scenes use it to pace their own beats.</summary>
        public static event System.Action<BreathQuality> CycleCompleted;
        /// <summary>B pressed (breathing in) and released (breathing out). The soundscape plays a soft tone on each.</summary>
        public static event System.Action InhaleStarted, ExhaleStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Fast Enter Play Mode skips domain reload.
            PacingPhase01 = 0f;
            LastQuality = BreathQuality.None;
            CycleCompleted = null;
            InhaleStarted = null;
            ExhaleStarted = null;
        }

        void Update()
        {
            var system = ResonanceSystem.Instance;
            if (system == null || WorldTime.Paused) return;
            var model = system.Model;
            float now = Time.unscaledTime;
            float cycle = model.Tuning.BreathCycleSeconds;
            PacingPhase01 = (now % cycle) / cycle;

            var mode = SettingsStore.Current.breathAssist;
            bool held = InputBridge.BreathHeld;

            switch (mode)
            {
                case BreathAssistMode.Hold:
                    if (held && !_wasHeld)
                    {
                        if (_phase == Phase.Exhaling) Complete(model, _exhaleStart - _inhaleStart, now - _exhaleStart);
                        _phase = Phase.Inhaling;
                        _inhaleStart = now;
                        InhaleStarted?.Invoke();
                    }
                    else if (!held && _wasHeld && _phase == Phase.Inhaling)
                    {
                        _phase = Phase.Exhaling;
                        _exhaleStart = now;
                        ExhaleStarted?.Invoke();
                    }
                    // A cycle left hanging for twice the target length is abandoned.
                    if (_phase == Phase.Exhaling && now - _exhaleStart > cycle * 2f) _phase = Phase.Idle;
                    model.Breathing = _phase != Phase.Idle;
                    break;

                case BreathAssistMode.FollowAlong:
                    if (held && !_wasHeld)
                    {
                        float len = now - _lastPress;
                        if (len < cycle * 2f) Complete(model, len * 0.41f, len * 0.59f);
                        _lastPress = now;
                        InhaleStarted?.Invoke();
                    }
                    model.Breathing = now - _lastPress < cycle * 1.5f;
                    break;

                case BreathAssistMode.AutoPace:
                    _autoTimer += Time.unscaledDeltaTime;
                    if (_autoTimer >= cycle)
                    {
                        _autoTimer = 0f;
                        // Deliberately loose (about 20% off target) so auto-pace grants the loose-cycle gain only.
                        Complete(model, cycle * 0.5f, cycle * 0.7f);
                    }
                    model.Breathing = true;
                    break;
            }
            _wasHeld = held;
        }

        static void Complete(ResonanceModel model, float inhale, float exhale)
        {
            LastQuality = model.BreathCycle(inhale, exhale);
            CycleCompleted?.Invoke(LastQuality);
        }
    }
}
