using Awakening.Core;
using Awakening.Gameplay;
using UnityEngine;

namespace Awakening.Audio
{
    /// <summary>
    /// First-launch card (placeholder IMGUI) that asks how the player is listening. The tone layer is already
    /// on (project rule); this only picks binaural vs isochronic and shows where the opt-out lives.
    /// Non-blocking, hidden while paused or in a dialogue, never shown again once answered.
    /// Text stays free of health claims.
    /// </summary>
    public sealed class ListeningPrompt : MonoBehaviour
    {
        const float Delay = 2.5f;
        float _shownAt = -1f, _waited;
        GUIStyle _box, _label;

        void Update()
        {
            if (_shownAt >= 0f) return;
            _waited += Time.unscaledDeltaTime;
            if (_waited >= Delay) _shownAt = Time.unscaledTime;
        }

        void OnGUI()
        {
            if (SettingsStore.Current.listeningPromptSeen)
            {
                Destroy(this);
                return;
            }
            if (_shownAt < 0f || WorldTime.Paused) return;
            if (DialogueOverlay.Instance != null && DialogueOverlay.Instance.IsOpen) return;

            _box ??= new GUIStyle(GUI.skin.box) { padding = new RectOffset(16, 16, 12, 12) };
            _label ??= new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            float w = 380f, h = 170f;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((Time.unscaledTime - _shownAt) / 0.8f));
            GUILayout.BeginArea(new Rect(20f, Screen.height - h - 20f, w, h), _box);
            GUILayout.Label("A soft tone layer moves with your inner state as you play. It is made for headphones. How are you listening?", _label);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Headphones")) Answer(AudioOutputMode.Headphones, true);
            if (GUILayout.Button("Speakers")) Answer(AudioOutputMode.Speakers, true);
            if (GUILayout.Button("Turn it off")) Answer(SettingsStore.Current.audioOutput, false);
            GUILayout.EndHorizontal();
            GUILayout.Label("<size=12>You can change this any time in the pause menu (Esc).</size>", new GUIStyle(_label) { richText = true });
            GUILayout.EndArea();
            GUI.color = Color.white;
        }

        void Answer(AudioOutputMode mode, bool enabled)
        {
            var p = SettingsStore.Current;
            p.audioOutput = mode;
            p.binauralLayerEnabled = enabled;
            p.listeningPromptSeen = true;
            SettingsStore.Save();
            Destroy(this);
        }
    }
}
