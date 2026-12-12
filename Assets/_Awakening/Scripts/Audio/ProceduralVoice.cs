using UnityEngine;

namespace Awakening.Audio
{
    /// <summary>
    /// Base for synthesized layers. Each voice renders in OnAudioFilterRead on a looping, silent AudioSource,
    /// so there are no audio files to ship and almost no main-thread cost.
    ///
    /// Threading: the main thread only writes plain float/int fields (atomic on every target) and the audio
    /// thread glides toward them per sample, so changes never click. Never allocate or call Unity APIs in
    /// <c>OnAudioFilterRead</c>.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public abstract class ProceduralVoice : MonoBehaviour
    {
        /// <summary>Output sample rate, refreshed when the audio device changes.</summary>
        protected double SampleRate { get; private set; } = 48000.0;
        protected AudioSource Source { get; private set; }

        /// <summary>3D voices (knot hums) are panned and attenuated by Unity; 2D voices keep their stereo image.</summary>
        protected virtual bool Spatial => false;
        /// <summary>
        /// The binaural layer bypasses every effect and reverb zone: anything that blends the ears
        /// (reverb, spatializers) would erase the beat.
        /// </summary>
        protected virtual bool BypassEffects => false;
        protected virtual int Priority => 64;

        protected virtual void Awake()
        {
            Source = GetComponent<AudioSource>();
            // A short loop keeps the source alive; the content comes from OnAudioFilterRead. 2D voices loop silence.
            // Spatial voices loop a constant 1.0 and multiply it, so Unity's distance and pan gains survive
            // whether they are applied before or after the filter.
            Source.clip = AudioClip.Create(GetType().Name + "_Carrier", 1024, 1, AudioSettings.outputSampleRate, false);
            if (Spatial)
            {
                var ones = new float[1024];
                for (int i = 0; i < ones.Length; i++) ones[i] = 1f;
                Source.clip.SetData(ones, 0);
            }
            Source.loop = true;
            Source.playOnAwake = false;
            Source.spatialBlend = Spatial ? 1f : 0f;
            Source.dopplerLevel = 0f;
            Source.priority = Priority;
            Source.bypassEffects = BypassEffects;
            Source.bypassListenerEffects = BypassEffects;
            Source.bypassReverbZones = BypassEffects;
            Source.ignoreListenerPause = false;
            RefreshSampleRate();
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
        }

        protected virtual void OnEnable()
        {
            if (Source != null && !Source.isPlaying) Source.Play();
        }

        protected virtual void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
        }

        void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            // A device change (headphones unplugged, new output) stops every source and may change the rate.
            RefreshSampleRate();
            if (Source != null && isActiveAndEnabled && !Source.isPlaying) Source.Play();
        }

        void RefreshSampleRate()
        {
            int rate = AudioSettings.outputSampleRate;
            SampleRate = rate > 0 ? rate : 48000.0;
        }

        /// <summary>Per-sample one-pole glide coefficient for a time constant in seconds.</summary>
        protected static float Glide(double seconds, double sampleRate) =>
            (float)(1.0 - System.Math.Exp(-1.0 / (System.Math.Max(0.001, seconds) * sampleRate)));

        /// <summary>One-pole low-pass coefficient for a cutoff in Hz.</summary>
        protected static float LowPass(double cutoffHz, double sampleRate) =>
            (float)(1.0 - System.Math.Exp(-2.0 * System.Math.PI * cutoffHz / sampleRate));
    }
}
