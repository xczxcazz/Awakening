using Awakening.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awakening.Presentation
{
    /// <summary>
    /// <see cref="PresentationInstaller"/> runs once, for the first scene. Scenes loaded later (the trip to and from the
    /// Horizon Sanctuary) need the same pieces, so this adds whatever is missing on every single-mode scene load:
    /// quality selection, the Resonance feedback on the main camera, and the bindu-light. Idempotent with the installer.
    /// </summary>
    static class SceneChangeInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
            // Fast Enter Play Mode (default in 6.7) skips domain reload, so unhook before hooking.
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (Object.FindFirstObjectByType<QualityTierSelector>() == null)
                new GameObject("QualityTier", typeof(QualityTierSelector));
            if (ResonanceSystem.Instance == null) return;
            var cam = Camera.main;
            if (cam != null && cam.GetComponent<ResonanceFeedback>() == null) cam.gameObject.AddComponent<ResonanceFeedback>();
            if (Object.FindFirstObjectByType<BinduLightIndicator>() == null)
                new GameObject("BinduLight", typeof(BinduLightIndicator));
        }
    }
}
