using System.Collections.Generic;
using Awakening.Gameplay.MirrorChamber;
using UnityEngine;

namespace Awakening.Gameplay.Story
{
    /// <summary>
    /// A yantra in the Sri Yantra tradition, drawn as one-pixel lines (one draw call per layer, iGPU friendly):
    /// nine interlocking triangles (four pointing up, five pointing down) around the bindu, two lotus rings
    /// (eight and sixteen petals), three circles and the square enclosure with four gates.
    ///
    /// Mike meditates on the bindu in the centre of his own musical yantra (Dec 12) and asked for this aesthetic
    /// in the game. Greybox stand-in for the Bindu scene only: the Sri Yantra thread's YantraMotif (PR 11, exact
    /// geometry, lit circuit by circuit per life) replaces it once that lands.
    /// </summary>
    public static class YantraArt
    {
        /// <summary>Triangles as (apex height, base height, base half-width) in a unit circle. Up: apex above base.</summary>
        static readonly Vector3[] Up =
        {
            new Vector3(0.95f, -0.78f, 0.62f),
            new Vector3(0.62f, -0.55f, 0.80f),
            new Vector3(0.36f, -0.30f, 0.62f),
            new Vector3(0.16f, -0.12f, 0.40f),
        };

        static readonly Vector3[] Down =
        {
            new Vector3(-1.00f, 0.66f, 0.75f),
            new Vector3(-0.80f, 0.50f, 0.86f),
            new Vector3(-0.58f, 0.30f, 0.72f),
            new Vector3(-0.40f, 0.12f, 0.52f),
            new Vector3(-0.24f, 0.04f, 0.30f),
        };

        public sealed class Layers
        {
            public Transform Root;
            /// <summary>Triangles, lotus petals, circles and square: tint each separately (they can breathe at different rates).</summary>
            public MeshRenderer Triangles, Lotus, Circles, Square;
        }

        /// <summary>Build a yantra of the given radius facing -z (toward a camera looking down +z), under <paramref name="parent"/>.</summary>
        public static Layers Build(Transform parent, Material additive, float radius, Color colour)
        {
            var root = new GameObject("Yantra").transform;
            root.SetParent(parent, false);
            var layers = new Layers { Root = root };

            var tri = new List<Vector3>();
            foreach (var t in Up) Triangle(tri, t, radius);
            foreach (var t in Down) Triangle(tri, t, radius);
            layers.Triangles = Layer(root, "Triangles", tri, additive, colour);

            var circles = new List<Vector3>();
            MirrorArt.Circle(circles, Vector3.zero, Vector3.right, Vector3.up, radius * 1.05f, 96);
            MirrorArt.Circle(circles, Vector3.zero, Vector3.right, Vector3.up, radius * 1.38f, 96);
            MirrorArt.Circle(circles, Vector3.zero, Vector3.right, Vector3.up, radius * 1.70f, 128);
            MirrorArt.Circle(circles, Vector3.zero, Vector3.right, Vector3.up, radius * 1.76f, 128);
            MirrorArt.Circle(circles, Vector3.zero, Vector3.right, Vector3.up, radius * 1.82f, 128);
            layers.Circles = Layer(root, "Circles", circles, additive, colour * 0.8f);

            var lotus = new List<Vector3>();
            Petals(lotus, 8, radius * 1.05f, radius * 1.36f);
            Petals(lotus, 16, radius * 1.38f, radius * 1.66f);
            layers.Lotus = Layer(root, "Lotus", lotus, additive, colour * 0.7f);

            var square = new List<Vector3>();
            for (int i = 0; i < 3; i++) Bhupura(square, radius * (2.0f + i * 0.08f), radius * (0.32f + i * 0.04f), radius * 0.18f);
            layers.Square = Layer(root, "Square", square, additive, colour * 0.55f);
            return layers;
        }

        static void Triangle(List<Vector3> pairs, Vector3 t, float r)
        {
            var apex = new Vector3(0f, t.x * r, 0f);
            var a = new Vector3(-t.z * r, t.y * r, 0f);
            var b = new Vector3(t.z * r, t.y * r, 0f);
            pairs.Add(apex); pairs.Add(a);
            pairs.Add(a); pairs.Add(b);
            pairs.Add(b); pairs.Add(apex);
        }

        static void Petals(List<Vector3> pairs, int count, float inner, float outer)
        {
            float span = Mathf.PI * 2f / count;
            for (int i = 0; i < count; i++)
            {
                float mid = (i + 0.5f) * span + Mathf.PI / 2f;
                Vector3 left = Polar(mid - span * 0.5f, inner), right = Polar(mid + span * 0.5f, inner), tip = Polar(mid, outer);
                Vector3 ctrlL = Polar(mid - span * 0.42f, (inner + outer) * 0.5f + (outer - inner) * 0.25f);
                Vector3 ctrlR = Polar(mid + span * 0.42f, (inner + outer) * 0.5f + (outer - inner) * 0.25f);
                Curve(pairs, left, ctrlL, tip, 8);
                Curve(pairs, right, ctrlR, tip, 8);
            }
        }

        static Vector3 Polar(float a, float r) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);

        static void Curve(List<Vector3> pairs, Vector3 a, Vector3 c, Vector3 b, int steps)
        {
            Vector3 prev = a;
            for (int s = 1; s <= steps; s++)
            {
                float t = s / (float)steps;
                Vector3 p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * c + t * t * b;
                pairs.Add(prev);
                pairs.Add(p);
                prev = p;
            }
        }

        /// <summary>The square enclosure with a T-shaped gate in the middle of each side.</summary>
        static void Bhupura(List<Vector3> pairs, float half, float gateHalf, float gateDepth)
        {
            for (int side = 0; side < 4; side++)
            {
                var rot = Quaternion.Euler(0f, 0f, side * 90f);
                Vector3 P(float x, float y) => rot * new Vector3(x, y, 0f);
                // Each side runs from corner to corner along y = -half, with the gate notch outward.
                pairs.Add(P(-half, -half)); pairs.Add(P(-gateHalf, -half));
                pairs.Add(P(-gateHalf, -half)); pairs.Add(P(-gateHalf, -half - gateDepth));
                pairs.Add(P(-gateHalf, -half - gateDepth)); pairs.Add(P(gateHalf, -half - gateDepth));
                pairs.Add(P(gateHalf, -half - gateDepth)); pairs.Add(P(gateHalf, -half));
                pairs.Add(P(gateHalf, -half)); pairs.Add(P(half, -half));
            }
        }

        static MeshRenderer Layer(Transform root, string name, List<Vector3> pairs, Material additive, Color colour)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = MirrorArt.Lines(pairs, "Yantra" + name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = additive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Tint(r, colour);
            return r;
        }

        static MaterialPropertyBlock s_block;

        public static void Tint(Renderer r, Color colour)
        {
            if (r == null) return;
            s_block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(s_block);
            s_block.SetColor(MirrorArt.BaseColor, colour);
            s_block.SetTexture(MirrorArt.BaseMap, Texture2D.whiteTexture);
            r.SetPropertyBlock(s_block);
        }

        public static void Tint(Layers l, Color colour)
        {
            Tint(l.Triangles, colour);
            Tint(l.Circles, colour * 0.8f);
            Tint(l.Lotus, colour * 0.7f);
            Tint(l.Square, colour * 0.55f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_block = null;
    }
}
