using System.Collections.Generic;
using Awakening.Core.Sanctuary;
using UnityEngine;

namespace Awakening.Gameplay.HorizonSanctuary
{
    /// <summary>
    /// A memory on the shore. Before it forms, a faint warm mark on the sand shows where it waits. While it forms, a small
    /// scene builds itself out of warm light (greybox shapes on the shared alpha material, faded by property blocks).
    /// Once kept, it stays softly lit for the rest of the visit, and on every later visit in this life.
    /// </summary>
    public sealed class MemoryEchoView : MonoBehaviour
    {
        struct Part
        {
            public Renderer Renderer;
            public Color Color;
            public float Delay; // 0..1: when in the bloom this piece appears
            public Vector3 Scale;
        }

        readonly List<Part> _parts = new List<Part>();
        Renderer _mark, _glow;
        Transform _kite;
        LineRenderer _string, _ribbon;
        float _shown, _t;
        Material _alpha;

        public static MemoryEchoView Create(Transform parent, MemoryEcho echo, Vector3 position, Material alpha, Material additive, Texture disc)
        {
            var root = new GameObject("Memory_" + echo.Id);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            // Face the sea, so the little scene reads from the beach path.
            root.transform.rotation = Quaternion.LookRotation(Vector3.back);
            var view = root.AddComponent<MemoryEchoView>();
            view._alpha = alpha;
            view.Build(echo.Vignette, additive, disc);
            return view;
        }

        void Build(EchoVignette vignette, Material additive, Texture disc)
        {
            _mark = SanctuaryArt.GlowQuad(transform, additive, disc, new Color(1f, 0.8f, 0.55f, 0.22f), new Vector3(0f, 0.05f, 0f), 4.5f);
            _mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _glow = SanctuaryArt.GlowQuad(transform, additive, disc, new Color(1f, 0.85f, 0.6f, 0f), new Vector3(0f, 1.2f, 0f), 4f);
            _glow.gameObject.AddComponent<FaceCamera>();

            var light = SanctuaryArt.MemoryLight;
            switch (vignette)
            {
                case EchoVignette.TeaAtTheWindow:
                    Add(PrimitiveType.Cube, light, new Vector3(0f, 0.75f, 0f), new Vector3(1.3f, 0.06f, 0.8f), 0f);         // table
                    for (int i = 0; i < 4; i++)
                        Add(PrimitiveType.Cube, light, new Vector3(i % 2 == 0 ? -0.55f : 0.55f, 0.37f, i < 2 ? -0.32f : 0.32f), new Vector3(0.06f, 0.74f, 0.06f), 0.05f);
                    Add(PrimitiveType.Cylinder, Color.white, new Vector3(-0.3f, 0.84f, 0.1f), new Vector3(0.12f, 0.05f, 0.12f), 0.35f); // cup
                    Add(PrimitiveType.Cylinder, Color.white, new Vector3(0.32f, 0.84f, -0.05f), new Vector3(0.12f, 0.05f, 0.12f), 0.45f); // the chipped cup
                    Add(PrimitiveType.Sphere, light, new Vector3(0f, 0.9f, 0.15f), new Vector3(0.28f, 0.22f, 0.28f), 0.55f);   // teapot
                    Add(PrimitiveType.Cube, light, new Vector3(0f, 1.6f, 0.75f), new Vector3(1.6f, 0.05f, 0.05f), 0.2f);        // window frame
                    Add(PrimitiveType.Cube, light, new Vector3(0f, 2.6f, 0.75f), new Vector3(1.6f, 0.05f, 0.05f), 0.2f);
                    Add(PrimitiveType.Cube, light, new Vector3(-0.8f, 2.1f, 0.75f), new Vector3(0.05f, 1f, 0.05f), 0.2f);
                    Add(PrimitiveType.Cube, light, new Vector3(0.8f, 2.1f, 0.75f), new Vector3(0.05f, 1f, 0.05f), 0.2f);
                    Add(PrimitiveType.Cube, new Color(0.7f, 0.8f, 1f), new Vector3(0f, 2.1f, 0.77f), new Vector3(1.55f, 0.95f, 0.01f), 0.7f); // rain on the glass
                    break;

                case EchoVignette.KiteOverTheMarket:
                    _kite = new GameObject("Kite").transform;
                    _kite.SetParent(transform, false);
                    _kite.localPosition = new Vector3(0.8f, 4.2f, 1.5f);
                    var kite = Add(PrimitiveType.Cube, new Color(1f, 0.75f, 0.55f), Vector3.zero, new Vector3(0.7f, 0.7f, 0.03f), 0.15f);
                    kite.transform.SetParent(_kite, false);
                    kite.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    var tail = Add(PrimitiveType.Cube, light, new Vector3(0f, -0.8f, 0f), new Vector3(0.03f, 0.9f, 0.03f), 0.3f);
                    tail.transform.SetParent(_kite, false);
                    _string = Line("String", 2, 0.015f);
                    Add(PrimitiveType.Cube, light, new Vector3(0f, 0.1f, 0f), new Vector3(2.4f, 0.2f, 2.4f), 0f);              // the rooftop
                    break;

                case EchoVignette.LemonTree:
                    Add(PrimitiveType.Cylinder, new Color(1f, 0.7f, 0.5f), new Vector3(0f, 0.25f, 0f), new Vector3(0.6f, 0.25f, 0.6f), 0f); // pot
                    Add(PrimitiveType.Cylinder, light, new Vector3(0f, 0.9f, 0f), new Vector3(0.07f, 0.45f, 0.07f), 0.2f);   // trunk
                    Add(PrimitiveType.Sphere, new Color(0.75f, 1f, 0.7f), new Vector3(0f, 1.55f, 0f), new Vector3(0.9f, 0.7f, 0.9f), 0.4f);
                    Add(PrimitiveType.Sphere, new Color(0.75f, 1f, 0.7f), new Vector3(0.3f, 1.4f, 0.1f), new Vector3(0.55f, 0.45f, 0.55f), 0.5f);
                    Add(PrimitiveType.Sphere, new Color(0.75f, 1f, 0.7f), new Vector3(-0.28f, 1.45f, -0.1f), new Vector3(0.55f, 0.45f, 0.55f), 0.5f);
                    Add(PrimitiveType.Sphere, new Color(1f, 0.95f, 0.4f), new Vector3(0.25f, 1.25f, 0.3f), Vector3.one * 0.12f, 0.75f); // lemons
                    Add(PrimitiveType.Sphere, new Color(1f, 0.95f, 0.4f), new Vector3(-0.2f, 1.3f, 0.28f), Vector3.one * 0.12f, 0.8f);
                    Add(PrimitiveType.Cube, light, new Vector3(0f, 1f, 0.9f), new Vector3(2f, 0.06f, 0.06f), 0.1f);          // balcony rail
                    break;

                case EchoVignette.EveningSong:
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (i - 3) * 0.45f;
                        Add(PrimitiveType.Sphere, new Color(1f, 0.85f, 0.55f), new Vector3(Mathf.Sin(a) * 2.2f, 1.6f + (i % 3) * 0.5f, Mathf.Cos(a) * 1.2f + 0.6f),
                            Vector3.one * 0.18f, 0.1f + i * 0.1f); // lamps coming on across the city
                    }
                    _ribbon = Line("Tune", 24, 0.03f);
                    break;
            }
        }

        GameObject Add(PrimitiveType type, Color color, Vector3 localPos, Vector3 scale, float delay)
        {
            var go = SanctuaryArt.Primitive(type, transform, _alpha, new Color(color.r, color.g, color.b, 0f), localPos, scale);
            var r = go.GetComponent<Renderer>();
            r.receiveShadows = false;
            r.enabled = false;
            _parts.Add(new Part { Renderer = r, Color = new Color(color.r, color.g, color.b, 0.8f), Delay = delay * 0.8f, Scale = scale });
            return go;
        }

        LineRenderer Line(string name, int points, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = points;
            lr.widthMultiplier = width;
            lr.sharedMaterial = _alpha;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        /// <summary>
        /// <paramref name="bloom"/> 0..1 from the session; <paramref name="kept"/> once fully formed.
        /// <paramref name="nearby"/> brightens the waiting mark when the loved one is leading here.
        /// </summary>
        public void Show(float bloom, bool kept, bool nearby, float dt)
        {
            _t += dt;
            float target = kept ? 1f : bloom;
            // Visual easing over the session's value, so a step away never pops.
            _shown = Mathf.MoveTowards(_shown, target, dt * 0.5f);

            foreach (var p in _parts)
            {
                float local = Mathf.Clamp01((_shown - p.Delay) / 0.25f);
                bool on = local > 0.001f;
                p.Renderer.enabled = on;
                if (!on) continue;
                float rise = Mathf.SmoothStep(0f, 1f, local);
                p.Renderer.transform.localScale = new Vector3(p.Scale.x, p.Scale.y * Mathf.Lerp(0.3f, 1f, rise), p.Scale.z);
                float breathe = kept ? 0.85f + 0.15f * Mathf.Sin(_t * 0.7f) : 1f;
                SanctuaryArt.Paint(p.Renderer, new Color(p.Color.r, p.Color.g, p.Color.b, p.Color.a * rise * breathe));
            }

            float markA = kept ? 0.12f : (nearby ? 0.3f : 0.18f) + 0.06f * Mathf.Sin(_t * 1.1f);
            SanctuaryArt.Paint(_mark, new Color(1f, 0.8f, 0.55f, markA * (1f - _shown * 0.5f)));
            SanctuaryArt.Paint(_glow, new Color(1f, 0.85f, 0.6f, 0.35f * _shown));

            if (_kite != null)
            {
                _kite.localPosition = new Vector3(0.8f + Mathf.Sin(_t * 0.6f) * 0.4f, 4.2f + Mathf.Sin(_t * 0.9f) * 0.25f, 1.5f);
                _string.enabled = _shown > 0.3f;
                _string.SetPosition(0, transform.TransformPoint(new Vector3(-0.2f, 1f, 0f)));
                _string.SetPosition(1, _kite.position);
                SanctuaryArt.Paint(_string, new Color(1f, 0.9f, 0.75f, 0.6f * Mathf.Clamp01((_shown - 0.3f) * 3f)));
            }

            if (_ribbon != null)
            {
                _ribbon.enabled = _shown > 0.4f;
                for (int i = 0; i < _ribbon.positionCount; i++)
                {
                    float u = i / (_ribbon.positionCount - 1f);
                    var p = new Vector3(Mathf.Lerp(-2f, 2f, u), 1.3f + Mathf.Sin(u * 9f + _t * 1.2f) * 0.18f, 0.2f);
                    _ribbon.SetPosition(i, transform.TransformPoint(p));
                }
                SanctuaryArt.Paint(_ribbon, new Color(1f, 0.85f, 0.6f, 0.7f * Mathf.Clamp01((_shown - 0.4f) * 3f)));
            }
        }
    }
}
