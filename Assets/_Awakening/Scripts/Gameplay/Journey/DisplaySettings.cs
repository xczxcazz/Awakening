using UnityEngine;

namespace Awakening.Gameplay.Journey
{
    /// <summary>Applies the window mode from settings in the player build (the Editor's Game view is left alone).</summary>
    public static class DisplaySettings
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SettingsStore.Changed -= Apply;
            SettingsStore.Changed += Apply;
            Apply();
        }

        public static void Apply()
        {
            if (Application.isEditor) return;
            bool full = SettingsStore.Current.fullscreen;
            if (full && Screen.fullScreenMode != FullScreenMode.FullScreenWindow)
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else if (!full && Screen.fullScreenMode != FullScreenMode.Windowed)
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }
    }
}
