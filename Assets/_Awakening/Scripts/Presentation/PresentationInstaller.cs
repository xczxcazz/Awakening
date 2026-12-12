using Awakening.Gameplay;
using Awakening.Gameplay.MirrorChamber;
using UnityEngine;

namespace Awakening.Presentation
{
    /// <summary>
    /// Adds feedback, the bindu-light and quality selection to any scene with a ResonanceSystem, unless already placed,
    /// and a reflection pass to every <see cref="MirrorSurface"/>.
    /// </summary>
    static class PresentationInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Object.FindFirstObjectByType<QualityTierSelector>() == null)
                new GameObject("QualityTier", typeof(QualityTierSelector));
            if (ResonanceSystem.Instance == null) return;
            var cam = Camera.main;
            if (cam != null && cam.GetComponent<ResonanceFeedback>() == null) cam.gameObject.AddComponent<ResonanceFeedback>();
            if (Object.FindFirstObjectByType<BinduLightIndicator>() == null)
                new GameObject("BinduLight", typeof(BinduLightIndicator));
            foreach (var mirror in Object.FindObjectsByType<MirrorSurface>(FindObjectsSortMode.None))
                if (mirror.GetComponent<MirrorReflection>() == null) mirror.gameObject.AddComponent<MirrorReflection>();
        }
    }
}
