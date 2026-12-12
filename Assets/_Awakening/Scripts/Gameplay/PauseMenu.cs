using Awakening.Core;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Placeholder pause and settings menu (IMGUI). Esc / Start toggles. Pausing freezes the world and every meter rate.
    /// Holds the opt-outs the project rules require: tone layer (on by default) and its volume, feedback intensity, breath assist.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        GUIStyle _box, _label;

        void Update()
        {
            if (InputBridge.PausePressed)
            {
                bool paused = !WorldTime.Paused;
                WorldTime.SetPaused(paused);
                if (!paused) CloseAndSave();
            }
        }

        void OnGUI()
        {
            if (!WorldTime.Paused) return;
            _box ??= new GUIStyle(GUI.skin.box) { padding = new RectOffset(20, 20, 16, 16) };
            _label ??= new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            var p = SettingsStore.Current;
            float w = 480f, h = 540f;
            GUILayout.BeginArea(new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h), _box);
            GUILayout.Label("<b>Paused</b>", new GUIStyle(_label) { richText = true, fontSize = 18 });
            GUILayout.Space(8f);

            p.binauralLayerEnabled = GUILayout.Toggle(p.binauralLayerEnabled, " Tone layer (binaural / isochronic), on by default");
            GUI.enabled = p.binauralLayerEnabled;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Listening on", _label, GUILayout.Width(140f));
            if (GUILayout.Toggle(p.audioOutput == AudioOutputMode.Headphones, " Headphones")) p.audioOutput = AudioOutputMode.Headphones;
            if (GUILayout.Toggle(p.audioOutput == AudioOutputMode.Speakers, " Speakers")) p.audioOutput = AudioOutputMode.Speakers;
            GUILayout.EndHorizontal();
            GUILayout.Label(p.audioOutput == AudioOutputMode.Headphones
                ? "<size=12>Headphones: a slightly different tone in each ear.</size>"
                : "<size=12>Speakers: one tone, gently pulsing.</size>", new GUIStyle(_label) { richText = true });
            GUILayout.Label("Tone layer volume", _label);
            p.toneLayerVolume = GUILayout.HorizontalSlider(p.toneLayerVolume, 0f, 1f);
            GUI.enabled = true;

            GUILayout.Label("Music and ambience volume", _label);
            p.soundscapeVolume = GUILayout.HorizontalSlider(p.soundscapeVolume, 0f, 1f);

            GUILayout.Label("Feedback intensity (static, narrowing, dissonance)", _label);
            p.feedbackIntensity = GUILayout.HorizontalSlider(p.feedbackIntensity, 0f, 1f);

            GUILayout.Label("Breath input", _label);
            p.breathAssist = (BreathAssistMode)GUILayout.SelectionGrid((int)p.breathAssist, new[] { "Hold B", "Tap per breath", "Auto-pace" }, 3);
            GUILayout.Label("Breath pace: slower ... faster", _label);
            p.breathTargetPerMinute = GUILayout.HorizontalSlider(p.breathTargetPerMinute, 4.5f, 7f);

            GUILayout.Label("Graphics", _label);
            p.qualityTier = (QualityTier)GUILayout.SelectionGrid((int)p.qualityTier, new[] { "Auto", "Integrated GPU", "Standard" }, 3);

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Resume"))
            {
                WorldTime.SetPaused(false);
                CloseAndSave();
            }
            GUILayout.EndArea();
        }

        static void CloseAndSave()
        {
            // The player has seen the audio options here, so the first-launch listening card is no longer needed.
            SettingsStore.Current.listeningPromptSeen = true;
            SettingsStore.Save();
        }
    }
}
