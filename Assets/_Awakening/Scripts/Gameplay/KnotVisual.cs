using Awakening.Gameplay.HorizonSanctuary;
using UnityEngine;
using UnityEngine.Rendering;

namespace Awakening.Gameplay
{
    /// <summary>
    /// What a knot looks like while clicked out: a slowly turning tangle (a trefoil curve) wrapped around the being's
    /// light. Two lines on the same curve: a faint violet glow (additive) so it reads on dark sets, and a dark core
    /// strand (alpha blended) so it reads against the bright light it wraps. Hidden while embodied.
    ///
    /// Replaces the plain dark sphere (Mike, Dec 13: since beings became lights the knots were invisible; the
    /// sphere sat inside the light and the Stage sets drew it with an additive material, which cannot darken).
    /// iGPU cost: two LineRenderers of <see cref="Points"/> vertices each, no textures, property-block tints.
    /// </summary>
    [RequireComponent(typeof(Knot))]
    public sealed class KnotVisual : MonoBehaviour
    {
        const int Points = 96;
        /// <summary>Curve radius in the knot's local units (the Knot scales its transform to about 0.6).</summary>
        const float Radius = 1.25f;
        const float GlowWidth = 0.16f, StrandWidth = 0.055f;
        static readonly Color GlowColour = new Color(0.62f, 0.22f, 0.72f, 0.45f);
        static readonly Color StrandColour = new Color(0.1f, 0.04f, 0.14f, 0.92f);
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        LineRenderer _glow, _strand;
        MaterialPropertyBlock _block;
        Knot _knot;
        float _spin;

        /// <summary>Builds the visual on a knot. <paramref name="alpha"/> and <paramref name="additive"/> may be null
        /// (runtime fallbacks are made).</summary>
        public static KnotVisual Attach(Knot knot, Material alpha, Material additive)
        {
            var v = knot.gameObject.AddComponent<KnotVisual>();
            v._knot = knot;
            v._block = new MaterialPropertyBlock();
            v._glow = v.Line("KnotGlow", SanctuaryArt.OrAdditive(additive), 0);
            v._strand = v.Line("KnotStrand", SanctuaryArt.OrAlpha(alpha), 2);
            v._spin = Random.value * 360f;
            return v;
        }

        LineRenderer Line(string name, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = Points;
            lr.alignment = LineAlignment.View;
            lr.numCornerVertices = 0;
            lr.numCapVertices = 0;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.lightProbeUsage = LightProbeUsage.Off;
            lr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            lr.startColor = lr.endColor = Color.white;
            // The being's light quads draw at -1; the knot draws over them so it visibly wraps the light.
            lr.sortingOrder = order;
            var pts = new Vector3[Points];
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)Points * Mathf.PI * 2f;
                // Trefoil: a real knot, scaled so its widest point sits at Radius.
                var p = new Vector3(Mathf.Sin(t) + 2f * Mathf.Sin(2f * t), Mathf.Cos(t) - 2f * Mathf.Cos(2f * t), -Mathf.Sin(3f * t));
                pts[i] = p * (Radius / 3f);
            }
            lr.SetPositions(pts);
            lr.enabled = false;
            return lr;
        }

        void LateUpdate()
        {
            if (_knot == null) return;
            float blend = AstralModeController.Instance != null ? AstralModeController.Instance.Blend : 0f;
            float near = Mathf.Lerp(0.35f, 1f, AstralOnly.PerceptionFade(transform.position));
            float scale = transform.lossyScale.x;
            float a = blend * near * (scale > 0.02f ? 1f : 0f);
            bool on = a > 0.01f;
            _glow.enabled = _strand.enabled = on;
            if (!on) return;

            // Turns slowly, a little unevenly: a held tension, never a threat.
            _spin += Time.unscaledDeltaTime * (14f + 6f * Mathf.Sin(Time.unscaledTime * 0.7f));
            _glow.transform.localRotation = _strand.transform.localRotation = Quaternion.Euler(18f * Mathf.Sin(Time.unscaledTime * 0.4f), _spin, 0f);
            _glow.widthMultiplier = GlowWidth * scale;
            _strand.widthMultiplier = StrandWidth * scale;
            Paint(_glow, GlowColour, a);
            Paint(_strand, StrandColour, a);
        }

        void Paint(Renderer r, Color c, float a)
        {
            c.a *= a;
            r.GetPropertyBlock(_block);
            _block.SetColor(BaseColor, c);
            r.SetPropertyBlock(_block);
        }
    }
}
