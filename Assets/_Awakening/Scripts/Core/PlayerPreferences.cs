using System;

namespace Awakening.Core
{
    public enum AudioOutputMode
    {
        /// <summary>Binaural beats (separate tones per ear). Default.</summary>
        Headphones,
        /// <summary>Isochronic pulses, since binaural beats need separate ears.</summary>
        Speakers,
    }

    public enum BreathAssistMode
    {
        /// <summary>Hold to inhale, release to exhale.</summary>
        Hold,
        /// <summary>Watch the pacing orb, press once per cycle.</summary>
        FollowAlong,
        /// <summary>Grants the loose-cycle gain automatically. Never require real breath holds.</summary>
        AutoPace,
    }

    public enum QualityTier
    {
        Auto,
        IntegratedGpu,
        Standard,
    }

    /// <summary>
    /// Player-facing settings. Project rule: the binaural/isochronic layer is ON by default, with an opt-out.
    /// Persisted by the Unity-side settings store.
    /// </summary>
    [Serializable]
    public sealed class PlayerPreferences
    {
        public bool binauralLayerEnabled = true;
        public AudioOutputMode audioOutput = AudioOutputMode.Headphones;
        /// <summary>Volume of the binaural / isochronic tone layer, 0..1.</summary>
        public float toneLayerVolume = 1f;
        /// <summary>Volume of the harmonic bed, world ambience and cues, 0..1.</summary>
        public float soundscapeVolume = 1f;
        /// <summary>Volume of the generative music (pads and bells), 0..1.</summary>
        public float musicVolume = 0.8f;
        /// <summary>Set once the player has answered the first-launch "headphones or speakers" card.</summary>
        public bool listeningPromptSeen;
        /// <summary>Scales static, aberration, FOV change and dissonance, 0..1. At 0 the bindu-light still shows the band.</summary>
        public float feedbackIntensity = 1f;
        public float breathTargetPerMinute = 5.5f;
        public BreathAssistMode breathAssist = BreathAssistMode.Hold;
        public QualityTier qualityTier = QualityTier.Auto;
        public bool showGroundingTransition = true;
        /// <summary>Borderless full screen at the desktop resolution (default), or a 1280x720 window.</summary>
        public bool fullscreen = true;
    }
}
