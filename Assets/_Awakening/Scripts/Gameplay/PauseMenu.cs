using Awakening.Core;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Placeholder pause and settings menu (IMGUI). Esc / Start toggles. Pausing freezes the world and every meter rate.
    /// Settings come from <see cref="SettingsPanel"/> (shared with the title screen). In a journey started from the title
    /// screen it also offers "Save and return to title".
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        GUIStyle _box, _label;

        void Update()
        {
            // Passages between scenes are not pausable; they wait for the player anyway.
            if (InputBridge.PausePressed && !Journey.PassageOverlay.Covering)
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
            float w = 480f, h = 640f;
            GUILayout.BeginArea(new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h), _box);
            GUILayout.Label("<b>Paused</b>", new GUIStyle(_label) { richText = true, fontSize = 18 });
            GUILayout.Space(8f);

            SettingsPanel.Draw(p, _label);

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Resume"))
            {
                WorldTime.SetPaused(false);
                CloseAndSave();
            }
            if (Journey.JourneyDirector.Active && GUILayout.Button("Save and return to title"))
            {
                CloseAndSave();
                Journey.JourneyDirector.SaveAndExitToTitle();
            }
            if (GUILayout.Button(Journey.JourneyDirector.Active ? "Save and quit game" : "Quit game"))
            {
                CloseAndSave();
                if (Journey.JourneyDirector.Instance != null) Journey.JourneyDirector.Instance.SaveNow();
                QuitGame();
            }
            GUILayout.EndArea();
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static void CloseAndSave()
        {
            // The player has seen the audio options here, so the first-launch listening card is no longer needed.
            SettingsStore.Current.listeningPromptSeen = true;
            SettingsStore.Save();
        }
    }
}
