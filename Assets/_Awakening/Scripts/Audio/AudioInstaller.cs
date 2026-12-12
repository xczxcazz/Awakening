using Awakening.Gameplay;
using UnityEngine;

namespace Awakening.Audio
{
    /// <summary>Adds the ambient layers to any scene that has a ResonanceSystem, unless the scene already placed them.</summary>
    static class AudioInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (ResonanceSystem.Instance == null) return;
            if (Object.FindFirstObjectByType<BinauralLayer>() == null)
                new GameObject("BinauralLayer", typeof(AudioSource), typeof(BinauralLayer));
            if (Object.FindFirstObjectByType<ResonanceDrone>() == null)
                new GameObject("ResonanceDrone", typeof(AudioSource), typeof(ResonanceDrone));
        }
    }
}
