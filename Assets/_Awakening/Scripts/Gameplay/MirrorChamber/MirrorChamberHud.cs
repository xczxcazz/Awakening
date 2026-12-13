using System.Collections.Generic;
using UnityEngine;

namespace Awakening.Gameplay.MirrorChamber
{
    /// <summary>
    /// Mirror Chamber placeholder HUD in IMGUI, like the rest of the scaffold: world labels for thoughts and their
    /// origins, the breath ring (guide ring grows and shrinks at the breath target; your own disc fills while you
    /// hold), and a soft veil for stepping through the mirror and reaching the light.
    /// Words and shapes only, never meter numbers. The veil ramps over seconds, never flashes.
    /// </summary>
    public sealed class MirrorChamberHud : MonoBehaviour
    {
        public struct Label
        {
            public Vector3 World;
            public string Text;
            public float Alpha;
            public bool Focused, Warm, Small;
        }

        public readonly List<Label> Labels = new List<Label>();

        /// <summary>Show the breath ring.</summary>
        public bool BreathVisible { get; set; }
        /// <summary>0..1 guide size (target pace) and 0..1 your breath.</summary>
        public float Guide { get; set; }
        public float Fill { get; set; }
        /// <summary>+1 after a counted cycle, -1 after an off-pace one, fading to 0.</summary>
        public float Feedback { get; set; }
        public string BreathText { get; set; }
        public Color Hue { get; set; } = Color.white;
        /// <summary>0..1 warm white veil over the screen.</summary>
        public float Veil { get; set; }

        GUIStyle _label, _labelSmall, _ringText;
        Texture2D _white;

        float _lastPhase = -1f;

        /// <summary>The guide ring's own phase (0..1, in then out) when a scene paces it itself (the Mirror Chamber
        /// starts its guide on the first breath); negative = no guide running, so no dings. Left at NaN, the shared
        /// <see cref="BreathInput.PacingPhase01"/> is used (Stage chapters, Bindu).</summary>
        public float GuidePhase01 { get; set; } = float.NaN;

        /// <summary>A ding at each turn of the guide ring, only while the ring is shown (Mike, Dec 13).</summary>
        void Update()
        {
            if (WorldTime.Paused || !BreathVisible) { _lastPhase = -1f; return; }
            float phase = float.IsNaN(GuidePhase01) ? BreathInput.PacingPhase01 : GuidePhase01;
            if (phase < 0f) { _lastPhase = -1f; return; }
            if (_lastPhase >= 0f && Awakening.Core.CueLibrary.TryBreathTurn(_lastPhase, phase, out var cue))
                Awakening.Core.SoundHub.Play(cue);
            _lastPhase = phase;
        }

                void EnsureStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, wordWrap = true, fontStyle = FontStyle.Italic };
            _labelSmall = new GUIStyle(_label) { fontSize = 13 };
            _ringText = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            _white = Texture2D.whiteTexture;
        }

        void OnGUI()
        {
            EnsureStyles();
            float w = Screen.width, h = Screen.height;
            var cam = Camera.main;
            var prev = GUI.color;

            if (cam != null)
            {
                foreach (var l in Labels)
                {
                    if (l.Alpha <= 0.01f) continue;
                    Vector3 sp = cam.WorldToScreenPoint(l.World);
                    if (sp.z <= 0f) continue;
                    var c = l.Warm ? Color.Lerp(Hue, Color.white, 0.5f) : l.Focused ? Color.white : new Color(0.86f, 0.82f, 0.95f);
                    c.a = l.Alpha;
                    var style = l.Small ? _labelSmall : _label;
                    var rect = new Rect(sp.x - 150f, h - sp.y - 22f, 300f, 44f);
                    GUI.color = new Color(0f, 0f, 0f, l.Alpha * 0.6f);
                    GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), l.Text, style);
                    GUI.color = c;
                    GUI.Label(rect, l.Focused ? "› " + l.Text + " ‹" : l.Text, style);
                }
            }

            if (BreathVisible)
            {
                float cx = w * 0.5f, cy = h * 0.66f;
                float guideR = 16f + Guide * 30f, fillR = 8f + Fill * 30f;
                var ringColor = Feedback > 0.05f ? Hue : Feedback < -0.05f ? new Color(0.79f, 0.54f, 0.63f) : Color.white;
                ringColor.a = 0.75f + Mathf.Abs(Feedback) * 0.25f;
                GUI.color = new Color(Hue.r, Hue.g, Hue.b, 0.55f);
                GUI.DrawTexture(new Rect(cx - fillR, cy - fillR, fillR * 2f, fillR * 2f), MirrorArt.Disc);
                GUI.color = ringColor;
                float gr = guideR * (1f + Mathf.Abs(Feedback) * 0.06f);
                GUI.DrawTexture(new Rect(cx - gr, cy - gr, gr * 2f, gr * 2f), MirrorArt.Ring);
                GUI.color = Color.white;
                if (!string.IsNullOrEmpty(BreathText))
                    GUI.Label(new Rect(cx - 140f, cy + 50f, 280f, 24f), BreathText, _ringText);
            }

            if (Veil > 0.005f)
            {
                GUI.color = new Color(1f, 0.97f, 0.9f, Mathf.Clamp01(Veil));
                GUI.DrawTexture(new Rect(0f, 0f, w, h), _white);
            }
            GUI.color = prev;
        }
    }
}
