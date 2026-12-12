using UnityEngine;

namespace Awakening.Audio
{
    /// <summary>
    /// Base for synthesized layers. Generates audio in OnAudioFilterRead on a looping silent 2D source,
    /// so there are no audio assets to ship and no main-thread cost. Fields read on the audio thread are plain
    /// floats written from the main thread; every change is smoothed per sample to avoid clicks.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public abstract class ProceduralVoice : MonoBehaviour
    {
        protected int SampleRate { get; private set; } = 48000;
        AudioSource _source;

        protected virtual void Awake()
        {
            SampleRate = AudioSettings.outputSampleRate;
            _source = GetComponent<AudioSource>();
            _source.clip = AudioClip.Create(GetType().Name + "_Carrier", SampleRate, 1, SampleRate, false);
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.playOnAwake = true;
            _source.ignoreListenerPause = false;
            _source.Play();
        }

        protected static float Smooth(float current, float target, float perSample) => current + (target - current) * perSample;
    }
}
