using System.Collections.Generic;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Golden threads linking every being to a shared central field, drawn in astral mode.
    /// One LineRenderer per being, few vertices, unlit additive material: cheap on integrated graphics.
    /// Threads darken toward violet with a being's tension and run gold when it eases.
    /// </summary>
    public sealed class ThreadWeb : MonoBehaviour
    {
        [SerializeField] Material threadMaterial;
        [SerializeField] Transform field;
        [SerializeField] int segments = 8;
        [SerializeField] float sag = 1.5f;
        [SerializeField] float width = 0.04f;
        [SerializeField] Color gold = new Color(1f, 0.83f, 0.48f, 0.8f);
        [SerializeField] Color knotted = new Color(0.42f, 0.29f, 0.48f, 0.8f);

        readonly Dictionary<Being, LineRenderer> _lines = new Dictionary<Being, LineRenderer>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock _block;

        /// <summary>Threads stay visible without clicking out (the shore, which is already an astral place).</summary>
        public bool AlwaysVisible { get; set; }

        public void Configure(Material material, Transform fieldPoint)
        {
            threadMaterial = material;
            field = fieldPoint;
        }

        void Awake() => _block = new MaterialPropertyBlock();

        void LateUpdate()
        {
            float blend = AlwaysVisible ? 1f : AstralModeController.Instance != null ? AstralModeController.Instance.Blend : 0f;
            Vector3 f = field != null ? field.position : transform.position;

            foreach (var being in Being.All)
            {
                if (!_lines.TryGetValue(being, out var lr) || lr == null)
                {
                    lr = CreateLine(being);
                    _lines[being] = lr;
                }
                float fade = blend * AstralOnly.PerceptionFade(being.transform.position);
                lr.enabled = fade > 0.01f;
                if (!lr.enabled) continue;

                Vector3 a = being.ThreadAnchor;
                for (int i = 0; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    Vector3 p = Vector3.Lerp(a, f, t);
                    p.y -= Mathf.Sin(t * Mathf.PI) * sag;
                    lr.SetPosition(i, p);
                }
                var c = Color.Lerp(gold, knotted, being.Tension);
                c.a *= fade;
                lr.GetPropertyBlock(_block);
                _block.SetColor(BaseColor, c);
                lr.SetPropertyBlock(_block);
            }
        }

        LineRenderer CreateLine(Being being)
        {
            var go = new GameObject("Thread_" + being.Id);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = segments + 1;
            lr.widthMultiplier = width;
            lr.sharedMaterial = threadMaterial;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.textureMode = LineTextureMode.Stretch;
            return lr;
        }
    }
}
