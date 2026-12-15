using Awakening.Core.Beings;
using UnityEngine;
using UnityEngine.Rendering;

namespace Awakening.Gameplay.Beings
{
    /// <summary>
    /// The astral look of a being: a soft spirit of light (bright core, wide halo, a few motes circling it).
    /// As the player clicks out, the being's body folds into its heart point and the light blooms out of it;
    /// clicking back in reverses it. The being's golden thread and any dark knot attach to the light, so the knot
    /// reading still works: a tense being's light is dimmer, violet-tinged and unsteady, and its knot wraps it.
    /// The player's own light marks where the body sits.
    ///
    /// iGPU cost: 2 + motes camera-facing quads on the shared additive material, tinted by property block;
    /// all hidden (renderers disabled) while embodied.
    /// </summary>
    public sealed class LightForm : MonoBehaviour
    {
        Transform _anchor, _fold, _light, _core, _halo;
        Transform[] _motes;
        Renderer[] _lightRenderers, _foldRenderers;
        Being _being;
        Color _tint;
        bool _isPlayer, _knotsAttached, _foldVisible = true;
        float _phase;
        int _seed;
        MaterialPropertyBlock _block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        /// <summary>
        /// Shows the light form all the time, whatever the click-out is doing. For places that are already astral
        /// (the Horizon Sanctuary shore), so the player is light there like the loved one beside them.
        /// </summary>
        public bool AlwaysAstral { get; set; }

        /// <summary>Where the light sits (moves with the body). Threads and knots attach here.</summary>
        public Transform Light => _light;

        /// <summary>
        /// Adds a light form to <paramref name="root"/>. <paramref name="anchor"/> is the heart point it follows;
        /// <paramref name="fold"/> (optional) is the body visual it folds away while clicked out.
        /// </summary>
        public static LightForm Attach(Transform root, Transform anchor, Transform fold, Color toyColour, int seed, bool isPlayer = false)
        {
            var form = root.gameObject.AddComponent<LightForm>();
            form._anchor = anchor;
            form._fold = fold;
            form._tint = toyColour;
            form._seed = seed;
            form._isPlayer = isPlayer;
            form.Construct();
            return form;
        }

        void Construct()
        {
            _block = new MaterialPropertyBlock();
            _phase = BeingLook.Phase(_seed);
            var style = BeingStyleAsset.Current;
            var mat = style.lightMaterial != null ? style.lightMaterial : MirrorChamber.MirrorArt.OrAdditive(null);
            var tex = MirrorChamber.MirrorArt.Glow;

            _light = new GameObject("LightForm").transform;
            _light.SetParent(transform, false);
            _light.position = _anchor != null ? _anchor.position : transform.position + Vector3.up;
            _halo = Quad("Halo", mat, tex);
            _core = Quad("Core", mat, tex);
            int n = Mathf.Clamp(style.look.moteCount, 0, 8);
            _motes = new Transform[n];
            for (int i = 0; i < n; i++) _motes[i] = Quad("Mote", mat, tex);
            _lightRenderers = _light.GetComponentsInChildren<Renderer>(true);
            _foldRenderers = _fold != null ? _fold.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            SetLightVisible(false);
        }

        Transform Quad(string name, Material mat, Texture tex)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_light, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            // Draw before the knot (alpha blended, same centre) so a knot visibly darkens the light it wraps.
            r.sortingOrder = -1;
            r.GetPropertyBlock(_block);
            _block.SetTexture(BaseMap, tex);
            r.SetPropertyBlock(_block);
            return go.transform;
        }

        void Start()
        {
            _being = GetComponent<Being>();
            if (_being != null) _being.SetAnchor(_light);
        }

        /// <summary>Knots are built after the figure, so move them onto the light on the first frame.</summary>
        void AttachKnots()
        {
            _knotsAttached = true;
            foreach (var knot in GetComponentsInChildren<Knot>(true))
            {
                if (knot.transform.IsChildOf(_light)) continue;
                knot.transform.SetParent(_light, false);
                knot.transform.localPosition = Vector3.zero;
            }
        }

        void LateUpdate()
        {
            if (!_knotsAttached) AttachKnots();
            var style = BeingStyleAsset.Current;
            var t = style.look;
            float blend = AlwaysAstral ? 1f : AstralModeController.Instance != null ? AstralModeController.Instance.Blend : 0f;

            // Body folds into the heart.
            if (_fold != null)
            {
                float s = BeingLook.BodyScale(blend, t);
                _fold.localScale = Vector3.one * Mathf.Max(0.0001f, s);
                bool show = s > 0.001f;
                if (show != _foldVisible)
                {
                    _foldVisible = show;
                    foreach (var r in _foldRenderers) if (r != null) r.enabled = show;
                }
            }

            bool anchorLive = _anchor == null || _anchor.gameObject.activeInHierarchy;
            float amount = anchorLive ? BeingLook.LightAmount(blend, t) : 0f;
            if (_being != null && !_being.enabled) amount = 0f; // e.g. a loved one who has gone into the light
            float time = Time.unscaledTime;
            Vector3 heart = _anchor != null ? _anchor.position : transform.position + Vector3.up * t.heartHeight;
            float drift = t.floatAmount * Mathf.Sin(Mathf.PI * 2f * t.floatRate * time + _phase);
            _light.position = heart + Vector3.up * ((t.lightRise + drift) * amount);

            if (amount < 0.005f)
            {
                SetLightVisible(false);
                return;
            }
            SetLightVisible(true);

            var cam = Camera.main;
            Quaternion face = cam != null ? cam.transform.rotation : Quaternion.identity;
            float tension = _being != null ? _being.Tension : 0f;
            float resonance = ResonanceSystem.Instance != null ? ResonanceSystem.Instance.Model.Resonance : 70f;
            float bright = BeingLook.Brightness(resonance, tension, time, _phase, t);
            float bloom = BeingLook.Bloom(blend, t);
            // Beyond the band's perception radius a being's light dims but never vanishes (its body is folded away).
            float near = Mathf.Lerp(0.35f, 1f, AstralOnly.PerceptionFade(_light.position));

            Color toy = _isPlayer ? style.playerLight : _tint;
            var c = BeingStyleAsset.ToColor(BeingLook.LightColour(BeingStyleAsset.ToRgb(toy), BeingStyleAsset.ToRgb(style.warmWhite),
                BeingStyleAsset.ToRgb(style.knottedColour), tension, t));
            if (_isPlayer) c = Color.Lerp(style.warmWhite, style.playerLight, 0.6f);

            float a = amount * near;
            float stretch = t.spiritStretch;
            _core.rotation = face;
            _core.localScale = new Vector3(t.coreSize, t.coreSize * stretch, 1f) * (1f + 0.25f * bloom);
            Paint(_core, Color.Lerp(Color.white, c, 0.35f), Mathf.Clamp01(a * bright * (0.9f + bloom)));
            _halo.rotation = face;
            float halo = t.haloSize * (1f + 0.5f * bloom) * (0.85f + 0.15f * bright);
            _halo.localScale = new Vector3(halo, halo * stretch, 1f);
            Paint(_halo, c, Mathf.Clamp01(a * bright * 0.45f));

            for (int i = 0; i < _motes.Length; i++)
            {
                float k = i / (float)Mathf.Max(1, _motes.Length);
                float ang = time * t.moteSpeed * Mathf.PI * 2f * (i % 2 == 0 ? 1f : -0.8f) + k * Mathf.PI * 2f + _phase;
                float r = t.moteOrbit * (0.8f + 0.4f * Mathf.Sin(time * 0.7f + i * 1.9f)) * amount;
                var m = _motes[i];
                m.localPosition = new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(time * 0.9f + i * 2.1f) * 0.25f * stretch, Mathf.Sin(ang) * r);
                m.rotation = face;
                m.localScale = Vector3.one * t.moteSize;
                Paint(m, Color.Lerp(Color.white, c, 0.5f), Mathf.Clamp01(a * bright * 0.8f));
            }
        }

        readonly System.Collections.Generic.Dictionary<Transform, Renderer> _renderers = new System.Collections.Generic.Dictionary<Transform, Renderer>();

        void Paint(Transform part, Color c, float alpha)
        {
            if (!_renderers.TryGetValue(part, out var r)) _renderers[part] = r = part.GetComponent<Renderer>();
            c.a = alpha;
            r.GetPropertyBlock(_block);
            _block.SetColor(BaseColor, c);
            r.SetPropertyBlock(_block);
        }

        bool _lightVisible = true;

        void SetLightVisible(bool on)
        {
            if (on == _lightVisible) return;
            _lightVisible = on;
            foreach (var r in _lightRenderers) if (r != null) r.enabled = on;
        }

        void OnDisable()
        {
            // Never leave a body folded away if the light form is switched off.
            if (_fold != null) _fold.localScale = Vector3.one;
            foreach (var r in _foldRenderers) if (r != null) r.enabled = true;
            _foldVisible = true;
        }
    }
}
