using Awakening.Core;
using UnityEngine;

namespace Awakening.Audio
{
    /// <summary>
    /// Inspector-tunable wrapper around <see cref="AudioTuning"/>. The audio setup (Awakening > Set Up Audio,
    /// also run on first open) creates it at Settings/Audio/Resources/AudioTuning.asset, where the
    /// soundscape loads it by name. Without it the code defaults are used.
    /// </summary>
    [CreateAssetMenu(menuName = "Awakening/Audio Tuning", fileName = "AudioTuning")]
    public sealed class AudioTuningAsset : ScriptableObject
    {
        public const string ResourceName = "AudioTuning";
        public AudioTuning audio = new AudioTuning();
    }
}
