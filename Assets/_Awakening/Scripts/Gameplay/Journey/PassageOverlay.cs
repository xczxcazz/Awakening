using System;
using UnityEngine;

namespace Awakening.Gameplay.Journey
{
    public enum PassageMood
    {
        /// <summary>Deep night blue, pale text. Openings and waiting.</summary>
        Night,
        /// <summary>Warm dusk. A life's later years.</summary>
        Dusk,
        /// <summary>Warm white light (Mike's Bindu direction: a warm blanket, loved). Release and rebirth.</summary>
        Light,
    }

    /// <summary>
    /// Full-screen passage between scenes: fades to a mood colour, shows lines one by one, waits for the player,
    /// runs an action while the screen is covered (usually a scene load) and fades back out.
    /// Never black, never a flash. Chained passages stay covered. Lives across scene loads.
    /// Placeholder IMGUI, like the rest of the UI until the look is designed.
    /// </summary>
    public sealed class PassageOverlay : MonoBehaviour
    {
        const float FadeSeconds = 1.4f, LineSeconds = 1.1f, LineGap = 2.2f, HoldAfterLoad = 0.5f;

        static PassageOverlay s_instance;

        public static bool Covering => s_instance != null;

        PassageMood _mood;
        string _heading;
        string[] _lines = Array.Empty<string>();
        Action _whileCovered;
        bool _waitForPlayer, _continueClicked;

        float _cover, _phaseT;
        int _shown;           // lines revealed so far
        float _lineT;         // time since the last line appeared
        enum Phase { FadeIn, Lines, Covered, FadeOut }
        Phase _phase;
        Texture2D _tex;
        GUIStyle _headingStyle, _lineStyle, _hintStyle, _button;

        /// <summary>
        /// Show a passage. <paramref name="whileCovered"/> runs once the screen is fully covered and every line has been seen.
        /// If a passage is already showing, it is replaced without uncovering the screen.
        /// </summary>
        public static void Play(PassageMood mood, string heading, string[] lines, Action whileCovered, bool waitForPlayer = true)
        {
            if (s_instance == null)
            {
                var go = new GameObject("PassageOverlay");
                DontDestroyOnLoad(go);
                s_instance = go.AddComponent<PassageOverlay>();
                s_instance._cover = 0f;
                s_instance._phase = Phase.FadeIn;
            }
            else
            {
                s_instance._phase = s_instance._cover >= 1f ? Phase.Lines : Phase.FadeIn;
            }
            var o = s_instance;
            o._mood = mood;
            o._heading = heading;
            o._lines = lines ?? Array.Empty<string>();
            o._whileCovered = whileCovered;
            o._waitForPlayer = waitForPlayer && o._lines.Length > 0;
            o._shown = 0;
            o._lineT = LineGap;
            o._phaseT = 0f;
        }

        /// <summary>A plain fade across a scene load, no words.</summary>
        public static void Fade(PassageMood mood, Action whileCovered) => Play(mood, null, null, whileCovered, false);

        void Awake()
        {
            _tex = new Texture2D(1, 1);
            _tex.SetPixel(0, 0, Color.white);
            _tex.Apply();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _phaseT += dt;
            switch (_phase)
            {
                case Phase.FadeIn:
                    _cover = Mathf.Min(1f, _cover + dt / FadeSeconds);
                    if (_cover >= 1f) Next(Phase.Lines);
                    break;
                case Phase.Lines:
                    _lineT += dt;
                    bool pressed = AdvancePressed() || _continueClicked;
                    _continueClicked = false;
                    if (_shown < _lines.Length)
                    {
                        if (_lineT >= LineGap || (pressed && _lineT > 0.25f))
                        {
                            _shown++;
                            _lineT = 0f;
                        }
                    }
                    else if (!_waitForPlayer || (pressed && _lineT > 0.6f))
                    {
                        var act = _whileCovered;
                        _whileCovered = null;
                        Next(Phase.Covered);
                        act?.Invoke();
                    }
                    break;
                case Phase.Covered:
                    // Give the scene load a moment to settle (shader warm-up) before uncovering.
                    if (_phaseT >= HoldAfterLoad) Next(Phase.FadeOut);
                    break;
                case Phase.FadeOut:
                    _cover = Mathf.Max(0f, _cover - dt / FadeSeconds);
                    if (_cover <= 0f) Destroy(gameObject);
                    break;
            }
        }

        void Next(Phase p)
        {
            _phase = p;
            _phaseT = 0f;
        }

        static bool AdvancePressed() => InputBridge.InteractPressed || InputBridge.ClickOutPressed || InputBridge.ChoicePressed == 1;

        Color Background => _mood switch
        {
            PassageMood.Light => new Color(1f, 0.96f, 0.9f),
            PassageMood.Dusk => new Color(0.2f, 0.12f, 0.14f),
            _ => new Color(0.035f, 0.04f, 0.1f),
        };

        Color Ink => _mood == PassageMood.Light ? new Color(0.36f, 0.26f, 0.2f) : new Color(0.95f, 0.9f, 0.82f);

        void OnGUI()
        {
            GUI.depth = -2000;
            float w = Screen.width, h = Screen.height;
            var prev = GUI.color;
            GUI.color = new Color(Background.r, Background.g, Background.b, Mathf.SmoothStep(0f, 1f, _cover));
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _tex);

            int size = Mathf.Clamp(Mathf.RoundToInt(h / 38f), 16, 34);
            _headingStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _lineStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _hintStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            _button ??= new GUIStyle(GUI.skin.button);
            _headingStyle.fontSize = Mathf.RoundToInt(size * 0.8f);
            _lineStyle.fontSize = size;
            _hintStyle.fontSize = Mathf.RoundToInt(size * 0.65f);
            _button.fontSize = Mathf.RoundToInt(size * 0.7f);

            var ink = Ink;
            float textAlpha = _phase == Phase.FadeOut ? _cover : (_phase == Phase.FadeIn ? 0f : 1f);
            float colW = Mathf.Min(w * 0.7f, 900f), x = (w - colW) * 0.5f;
            float lineH = size * 3.2f;
            float top = h * 0.5f - (_lines.Length * lineH) * 0.5f;

            if (!string.IsNullOrEmpty(_heading))
            {
                GUI.color = new Color(ink.r, ink.g, ink.b, 0.7f * textAlpha);
                GUI.Label(new Rect(x, top - size * 3.5f, colW, size * 2f), _heading, _headingStyle);
            }
            for (int i = 0; i < _shown && i < _lines.Length; i++)
            {
                float a = i == _shown - 1 && _phase == Phase.Lines ? Mathf.Clamp01(_lineT / LineSeconds) : 1f;
                GUI.color = new Color(ink.r, ink.g, ink.b, a * textAlpha);
                GUI.Label(new Rect(x, top + i * lineH, colW, lineH), _lines[i], _lineStyle);
            }

            if (_phase == Phase.Lines && _waitForPlayer)
            {
                GUI.color = new Color(ink.r, ink.g, ink.b, 0.55f);
                bool allShown = _shown >= _lines.Length;
                var r = new Rect(w * 0.5f - 120f, h * 0.86f, 240f, size * 1.8f);
                if (allShown)
                {
                    if (GUI.Button(r, "Continue  (E)", _button)) _continueClicked = true;
                }
                else
                {
                    GUI.Label(r, "E  to go on", _hintStyle);
                }
            }
            GUI.color = prev;
        }

        void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
            if (s_instance == this) s_instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_instance = null;
    }
}
