using System;
using System.Collections.Generic;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Placeholder dialogue and toast UI drawn with IMGUI so the scaffold needs no prefabs.
    /// Replace with UI Toolkit once the look is designed. Shows words only, never meter numbers.
    /// </summary>
    public sealed class DialogueOverlay : MonoBehaviour
    {
        public struct Option
        {
            public string Text;
            public Action OnChosen;
            public Option(string text, Action onChosen) { Text = text; OnChosen = onChosen; }
        }

        public static DialogueOverlay Instance { get; private set; }

        string _title, _body, _toast, _prompt, _bubble;
        readonly List<Option> _options = new List<Option>();
        float _toastUntil, _bubbleUntil;
        Vector3 _bubbleWorld;
        bool _bubbleAngry;
        GUIStyle _box, _text, _button, _toastStyle, _bubbleStyle;

        public bool IsOpen { get; private set; }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Open(string title, string body, params Option[] options)
        {
            _title = title;
            _body = body;
            _options.Clear();
            _options.AddRange(options);
            IsOpen = true;
        }

        public void Close() => IsOpen = false;

        public void Toast(string text, float seconds = 3.5f)
        {
            _toast = text;
            _toastUntil = Time.unscaledTime + seconds;
        }

        public void Prompt(string text) => _prompt = text;

        public void Say(Vector3 worldPos, string text, bool angry, float seconds = 4f)
        {
            _bubble = text;
            _bubbleWorld = worldPos;
            _bubbleAngry = angry;
            _bubbleUntil = Time.unscaledTime + seconds;
        }

        void Update()
        {
            if (!IsOpen) return;
            int n = InputBridge.ChoicePressed;
            if (n > 0 && n <= _options.Count)
            {
                var chosen = _options[n - 1];
                IsOpen = false;
                chosen.OnChosen?.Invoke();
            }
        }

        void EnsureStyles()
        {
            if (_box != null) return;
            _box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18, 18, 14, 14) };
            _text = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16, richText = true };
            _button = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, wordWrap = true, fontSize = 15, padding = new RectOffset(10, 10, 6, 6) };
            _toastStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17, wordWrap = true };
            _bubbleStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        }

        void OnGUI()
        {
            EnsureStyles();
            float w = Screen.width, h = Screen.height;

            if (_bubble != null && Time.unscaledTime < _bubbleUntil && Camera.main != null &&
                (AstralModeController.Instance == null || AstralModeController.Instance.Blend < 0.5f))
            {
                Vector3 sp = Camera.main.WorldToScreenPoint(_bubbleWorld);
                if (sp.z > 0f)
                {
                    var prev = GUI.color;
                    if (_bubbleAngry) GUI.color = new Color(1f, 0.85f, 0.85f);
                    GUI.Box(new Rect(sp.x - 150f, h - sp.y - 60f, 300f, 54f), _bubble, _bubbleStyle);
                    GUI.color = prev;
                }
            }

            if (!string.IsNullOrEmpty(_toast) && Time.unscaledTime < _toastUntil)
                GUI.Label(new Rect(w * 0.2f, h * 0.12f, w * 0.6f, 60f), _toast, _toastStyle);

            if (!IsOpen && !string.IsNullOrEmpty(_prompt))
            {
                // Grows upward for longer prompts (the two lights' readings), one line stays where it always was.
                float pw = w * 0.5f, ph = Mathf.Max(30f, _toastStyle.CalcHeight(new GUIContent(_prompt), pw));
                GUI.Label(new Rect(w * 0.25f, h * 0.78f + 30f - ph, pw, ph), _prompt, _toastStyle);
            }

            if (!IsOpen) return;
            float bw = Mathf.Min(640f, w - 40f);
            float bh = 110f + _options.Count * 44f;
            var rect = new Rect((w - bw) * 0.5f, h - bh - 30f, bw, bh);
            GUILayout.BeginArea(rect, _box);
            GUILayout.Label("<b>" + _title + "</b>", _text);
            GUILayout.Label(_body, _text);
            GUILayout.Space(8f);
            for (int i = 0; i < _options.Count; i++)
            {
                if (GUILayout.Button((i + 1) + "   " + _options[i].Text, _button))
                {
                    var chosen = _options[i];
                    IsOpen = false;
                    chosen.OnChosen?.Invoke();
                    break;
                }
            }
            GUILayout.EndArea();
        }
    }
}
