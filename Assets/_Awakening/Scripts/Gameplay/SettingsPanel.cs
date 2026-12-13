using Awakening.Core;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// The settings controls, shared by the title screen and the pause menu (IMGUI placeholder). Call inside a GUILayout area;
    /// the caller saves through <see cref="SettingsStore.Save"/> when the panel closes.
    /// Holds the opt-outs the project rules require: the tone layer is on by default and can be turned off here.
    /// </summary>
    public static class SettingsPanel
    {
        static GUIStyle s_small;

        public static void Draw(PlayerPreferences p, GUIStyle label)
        {
            s_small ??= new GUIStyle(label) { richText = true, fontSize = Mathf.Max(11, label.fontSize - 3) };

            p.binauralLayerEnabled = GUILayout.Toggle(p.binauralLayerEnabled, " Tone layer (binaural / isochronic), on by default");
            GUI.enabled = p.binauralLayerEnabled;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Listening on", label, GUILayout.Width(140f));
            if (GUILayout.Toggle(p.audioOutput == AudioOutputMode.Headphones, " Headphones")) p.audioOutput = AudioOutputMode.Headphones;
            if (GUILayout.Toggle(p.audioOutput == AudioOutputMode.Speakers, " Speakers")) p.audioOutput = AudioOutputMode.Speakers;
            GUILayout.EndHorizontal();
            GUILayout.Label(p.audioOutput == AudioOutputMode.Headphones
                ? "Headphones: a slightly different tone in each ear."
                : "Speakers: one tone, gently pulsing.", s_small);
            GUILayout.Label("Tone layer volume", label);
            p.toneLayerVolume = GUILayout.HorizontalSlider(p.toneLayerVolume, 0f, 1f);
            GUI.enabled = true;

            GUILayout.Label("Music volume", label);
            p.musicVolume = GUILayout.HorizontalSlider(p.musicVolume, 0f, 1f);

            GUILayout.Label("Ambience and sound cues volume", label);
            p.soundscapeVolume = GUILayout.HorizontalSlider(p.soundscapeVolume, 0f, 1f);

            GUILayout.Label("Feedback intensity (static, narrowing, dissonance)", label);
            p.feedbackIntensity = GUILayout.HorizontalSlider(p.feedbackIntensity, 0f, 1f);

            GUILayout.Label("Breath input", label);
            p.breathAssist = (BreathAssistMode)GUILayout.SelectionGrid((int)p.breathAssist, new[] { "Hold B", "Tap per breath", "Auto-pace" }, 3);
            GUILayout.Label("Breath pace: slower ... faster", label);
            p.breathTargetPerMinute = GUILayout.HorizontalSlider(p.breathTargetPerMinute, 4.5f, 7f);

            GUILayout.Label("Graphics", label);
            p.qualityTier = (QualityTier)GUILayout.SelectionGrid((int)p.qualityTier, new[] { "Auto", "Integrated GPU", "Standard" }, 3);
            p.fullscreen = GUILayout.Toggle(p.fullscreen, " Full screen (off: 1280 x 720 window)");
        }
    }
}
