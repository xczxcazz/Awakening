using Awakening.Core;
using Awakening.Gameplay;
using UnityEngine;

namespace Awakening.Presentation
{
    /// <summary>
    /// The meter, without numbers (project rule): a small bindu-light with a lotus of petals in the HUD corner.
    /// Band -> look (spec: The meter indicator):
    ///   Fractured: dim ember, closed bud, quick uneven pulse
    ///   Clouded:   warm amber, 2 petals
    ///   Settled:   soft gold, 4 petals, pulse matches the breath target
    ///   Clear:     pale gold with white core, 8 petals
    ///   Luminous:  white-gold halo, 12 petals turning slowly
    ///   Radiant:   pure white, fully open, petals dissolve into light
    /// Ego Distortion shows as a gentle tremor (motion under 3 Hz, never a flash).
    /// Placeholder drawn with IMGUI and generated textures; art direction is still open.
    /// </summary>
    public sealed class BinduLightIndicator : MonoBehaviour
    {
        [SerializeField] float size = 120f;
        [SerializeField] Vector2 margin = new Vector2(28f, 28f);

        static readonly int[] PetalsByBand = { 0, 2, 4, 8, 12, 16 };
        static readonly Color[] CoreByBand =
        {
            new Color(0.55f, 0.32f, 0.22f), new Color(1f, 0.69f, 0.3f), new Color(1f, 0.83f, 0.48f),
            new Color(1f, 0.93f, 0.75f), new Color(1f, 0.97f, 0.88f), Color.white,
        };

        Texture2D _soft, _petal;
        float _petalCount, _spin;
        Color _core;

        void Awake()
        {
            _soft = MakeSoftDisc(64);
            _petal = MakePetal(32, 64);
            _core = CoreByBand[2];
            _petalCount = PetalsByBand[2];
        }

        void OnDestroy()
        {
            if (_soft != null) Destroy(_soft);
            if (_petal != null) Destroy(_petal);
        }

        void OnGUI()
        {
            var system = ResonanceSystem.Instance;
            if (system == null || Event.current.type != EventType.Repaint) return;
            int band = (int)system.Model.Band;
            float r01 = system.VisualResonance01;
            float d01 = system.VisualDistortion01;
            float dt = Time.unscaledDeltaTime;

            _petalCount = Mathf.MoveTowards(_petalCount, PetalsByBand[band], dt * 2f);
            _core = Color.Lerp(_core, CoreByBand[band], 1f - Mathf.Exp(-dt * 2f));
            if (band >= (int)ResonanceBand.Luminous) _spin += dt * 6f;

            // Pulse: follows the breath pacing in Settled and above; quicker and uneven when Fractured.
            float pulse = band <= (int)ResonanceBand.Clouded
                ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.Lerp(2.4f, 1.4f, band) * Mathf.PI)
                : 0.5f - 0.5f * Mathf.Cos(BreathInput.PacingPhase01 * Mathf.PI * 2f);
            if (band == (int)ResonanceBand.Radiant) pulse = 0.5f;

            // Tremor from Ego Distortion: low-frequency positional wobble (< 3 Hz).
            float tremorPx = d01 * 4f;
            Vector2 tremor = new Vector2(Mathf.Sin(Time.unscaledTime * 13f), Mathf.Cos(Time.unscaledTime * 11f)) * tremorPx * 0.5f;

            Vector2 center = new Vector2(margin.x + size * 0.5f, margin.y + size * 0.5f) + tremor;
            var prevColor = GUI.color;
            var prevMatrix = GUI.matrix;

            // Halo
            float halo = size * Mathf.Lerp(0.35f, band == (int)ResonanceBand.Radiant ? 1.6f : 1f, r01) * (0.95f + 0.05f * pulse);
            GUI.color = new Color(_core.r, _core.g, _core.b, Mathf.Lerp(0.15f, 0.7f, r01));
            GUI.DrawTexture(new Rect(center.x - halo / 2f, center.y - halo / 2f, halo, halo), _soft);

            // Petals
            int n = Mathf.CeilToInt(_petalCount);
            float open = Mathf.Lerp(0.25f, 1f, r01);
            for (int i = 0; i < n; i++)
            {
                float fade = Mathf.Clamp01(_petalCount - i);
                if (band == (int)ResonanceBand.Radiant) fade *= 0.5f;
                float angle = _spin + i * 360f / Mathf.Max(1, n);
                GUIUtility.RotateAroundPivot(angle, center);
                float pw = size * 0.16f, ph = size * 0.38f * open;
                GUI.color = new Color(_core.r, _core.g, _core.b, 0.45f * fade);
                GUI.DrawTexture(new Rect(center.x - pw / 2f, center.y - ph - size * 0.06f, pw, ph), _petal);
                GUI.matrix = prevMatrix;
            }

            // Core light
            float core = size * Mathf.Lerp(0.09f, 0.16f, r01) * (0.9f + 0.2f * pulse);
            GUI.color = _core;
            GUI.DrawTexture(new Rect(center.x - core / 2f, center.y - core / 2f, core, core), _soft);

            GUI.color = prevColor;
        }

        static Texture2D MakeSoftDisc(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            tex.Apply();
            return tex;
        }

        static Texture2D MakePetal(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h;
                float halfWidth = Mathf.Sin(v * Mathf.PI) * 0.9f;
                float a = halfWidth > 0f ? Mathf.Clamp01(1f - Mathf.Abs(u) / halfWidth) : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Sqrt(a)));
            }
            tex.Apply();
            return tex;
        }
    }
}
