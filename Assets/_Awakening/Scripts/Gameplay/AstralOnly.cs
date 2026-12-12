using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Shows renderers only while clicked out, fading with the astral blend.
    /// Uses MaterialPropertyBlock alpha so no per-object material copies are made (iGPU friendly).
    /// Materials should be transparent URP Unlit or Particles/Unlit.
    /// </summary>
    public sealed class AstralOnly : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Color color = new Color(1f, 0.83f, 0.48f, 0.9f);
        [Tooltip("If true, visibility also depends on the perception radius for the current band.")]
        [SerializeField] bool respectPerceptionRadius = true;

        Renderer[] _renderers;
        MaterialPropertyBlock _block;

        public Color Color { get => color; set => color = value; }

        void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            float blend = AstralModeController.Instance != null ? AstralModeController.Instance.Blend : 0f;
            float a = blend * color.a * (respectPerceptionRadius ? PerceptionFade(transform.position) : 1f);
            bool visible = a > 0.01f;
            var c = new Color(color.r, color.g, color.b, a);
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.enabled = visible;
                if (!visible) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColor, c);
                r.SetPropertyBlock(_block);
            }
        }

        /// <summary>1 inside the band's perception radius around the awareness point, fading to 0 over 5 m beyond it.</summary>
        public static float PerceptionFade(Vector3 position)
        {
            var system = ResonanceSystem.Instance;
            var cam = Camera.main;
            if (system == null || cam == null) return 1f;
            float radius = system.Astral.perceptionRadiusByBand[(int)system.Model.Band];
            if (radius <= 0f) return 1f;
            float d = Vector3.Distance(cam.transform.position, position);
            return Mathf.Clamp01(1f - (d - radius) / 5f);
        }
    }
}
