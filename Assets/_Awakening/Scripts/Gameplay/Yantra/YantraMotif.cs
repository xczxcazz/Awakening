using System;
using System.Collections.Generic;
using Awakening.Core.Yantra;
using Awakening.Gameplay.HorizonSanctuary;
using UnityEngine;

namespace Awakening.Gameplay.Yantra
{
    /// <summary>
    /// A Sri Yantra drawn in light, built procedurally from <see cref="SriYantra"/> (no textures or art files).
    /// Its nine circuits light from the outside in as Resonance rises; Ego Distortion dims it, never flickers it.
    ///
    /// Integrated-GPU budget: one mesh, one additive unlit material, one draw call, about 6k vertices. Vertex
    /// colours are rewritten on the CPU only when the light visibly changes. No shader of our own, no post effects.
    ///
    /// Uses: <see cref="Mode.Background"/> for quiet motifs (a floor inlay, a ceiling, a night sky), nearly
    /// invisible embodied and clear when clicked out. <see cref="Mode.Finale"/> for the Bindu Singularity, where the
    /// scene drives <see cref="Approach01"/> as the player walks inward. The figure lies in the local XY plane,
    /// facing local -Z; rotate the transform to lay it on a floor or hang it in the sky.
    /// </summary>
    public sealed class YantraMotif : MonoBehaviour
    {
        public enum Mode { Background, Finale }

        [SerializeField] Mode mode = Mode.Background;
        [Tooltip("Radius of the triangles' circle in metres. The whole figure is about 2.4x this.")]
        [SerializeField] float radius = 3f;
        [Tooltip("Width of a line of light, in metres at radius 1 (scaled with radius).")]
        [SerializeField] float lineWidth = 0.022f;
        [Tooltip("How visible the motif is while embodied (0..1). Clicked out it is fully visible.")]
        [SerializeField, Range(0f, 1f)] float embodiedVisibility = 0.15f;
        [Tooltip("Overall brightness.")]
        [SerializeField] float intensity = 1f;
        [Tooltip("URP Particles/Unlit, additive (M_AstralAdditive or M_SanctuaryAdditive). Falls back to a runtime material.")]
        [SerializeField] Material additiveMaterial;
        [SerializeField] YantraTuning tuning = new YantraTuning();
        [SerializeField] YantraLayout layout = new YantraLayout();

        /// <summary>0..1, how far the player has walked into the finale. Lights the figure up to the bindu. Never dims.</summary>
        public float Approach01 { get; set; }
        /// <summary>Overrides Resonance, for title screens and previews with no ResonanceSystem. Negative = use Resonance.</summary>
        public float ResonanceOverride01 { get; set; } = -1f;

        /// <summary>Overall brightness, e.g. swelling with the breath in the finale.</summary>
        public float Intensity { get => intensity; set => intensity = Mathf.Max(0f, value); }
        public Mode CurrentMode => mode;

        /// <summary>Raised when a motif has built its mesh. The audio assembly listens to give finale motifs a voice.</summary>
        public static event Action<YantraMotif> Built;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Built = null; // Fast Enter Play Mode keeps statics between plays

        /// <summary>This frame's circuit light, for the yantra voice and anything else that follows the figure.</summary>
        public YantraGlow Glow { get; private set; }
        public YantraTuning Tuning => tuning;
        public float Distortion01 { get; private set; }
        /// <summary>0..1 how much the figure is present right now (astral visibility x intensity), for its voice.</summary>
        public float Presence01 { get; private set; }

        Mesh _mesh;
        Texture2D _soft;
        Material _material;
        readonly List<Color32> _colors = new List<Color32>();
        readonly List<int> _vertexCircuit = new List<int>();
        float[] _lastLevels = new float[SriYantra.CircuitCount];
        float _lastDistort = -1f, _lastPresence = -1f;
        float _turn;

        /// <summary>Builds a motif in code, for scenes made by bootstraps.</summary>
        public static YantraMotif Create(Transform parent, Mode mode, float radius, Material additive = null)
        {
            var go = new GameObject(mode == Mode.Finale ? "SriYantra_Finale" : "SriYantra_Motif");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>();
            var motif = go.AddComponent<YantraMotif>();
            motif.mode = mode;
            motif.radius = radius;
            motif.additiveMaterial = additive;
            if (mode == Mode.Finale) motif.embodiedVisibility = 1f;
            motif.Build();
            return motif;
        }

        // Start, not Awake: Create() sets the fields after AddComponent and builds itself.
        void Start()
        {
            if (_mesh == null) Build();
        }

        void Build()
        {
            if (!TryGetComponent(out MeshFilter filter)) filter = gameObject.AddComponent<MeshFilter>();
            if (!TryGetComponent(out MeshRenderer renderer)) renderer = gameObject.AddComponent<MeshRenderer>();
            ReleaseGenerated();

            _soft = MakeSoftDisc(64);
            _material = new Material(additiveMaterial != null ? additiveMaterial : SanctuaryArt.OrAdditive(null))
            {
                name = "SriYantra_Additive", mainTexture = _soft, hideFlags = HideFlags.DontSave,
            };
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            _colors.Clear();
            _vertexCircuit.Clear();

            float w = lineWidth * radius * 0.5f;
            foreach (var s in SriYantra.Strokes(layout))
            {
                var a = new Vector3(s.a.x, s.a.y, 0f) * radius;
                var b = new Vector3(s.b.x, s.b.y, 0f) * radius;
                Vector3 dir = b - a;
                if (dir.sqrMagnitude < 1e-10f) continue;
                Vector3 n = new Vector3(-dir.y, dir.x, 0f).normalized * w;
                // Extend each piece by half a width so joints overlap instead of leaving gaps.
                Vector3 ext = dir.normalized * w * 0.5f;
                AddQuad(verts, uvs, tris, a - ext - n, a - ext + n, b + ext + n, b + ext - n, s.circuit, lineUv: true);
            }

            // The bindu: a soft point of light, larger than a line, at the heart of the innermost triangle.
            var c = new Vector3(SriYantra.Bindu.x, SriYantra.Bindu.y, 0f) * radius;
            float br = radius * 0.06f;
            AddQuad(verts, uvs, tris, c + new Vector3(-br, -br), c + new Vector3(-br, br), c + new Vector3(br, br), c + new Vector3(br, -br),
                SriYantra.BinduCircuit, lineUv: false);

            _mesh = new Mesh { name = "SriYantra", hideFlags = HideFlags.DontSave };
            if (verts.Count > 65000) _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.SetVertices(verts);
            _mesh.SetUVs(0, uvs);
            _mesh.SetTriangles(tris, 0);
            _mesh.SetColors(_colors);
            float e = layout.Extent * radius;
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(e * 2f, e * 2f, 0.1f));
            filter.sharedMesh = _mesh;
            _lastDistort = -1f; // force the first colour write
            Built?.Invoke(this);
        }

        void AddQuad(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int circuit, bool lineUv)
        {
            int i = v.Count;
            v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
            if (lineUv)
            {
                // Sample across the soft disc's middle row: a line with a soft, glowing edge.
                uv.Add(new Vector2(0f, 0.5f)); uv.Add(new Vector2(1f, 0.5f)); uv.Add(new Vector2(1f, 0.5f)); uv.Add(new Vector2(0f, 0.5f));
            }
            else
            {
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f));
            }
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            for (int k = 0; k < 4; k++) { _colors.Add(new Color32(0, 0, 0, 0)); _vertexCircuit.Add(circuit); }
        }

        void LateUpdate()
        {
            if (_mesh == null) return;
            var system = ResonanceSystem.Instance;
            float r01 = ResonanceOverride01 >= 0f ? ResonanceOverride01 : system != null ? system.VisualResonance01 : 0.5f;
            Distortion01 = system != null && ResonanceOverride01 < 0f ? system.VisualDistortion01 : 0f;
            var glow = YantraLight.Glow(tuning, r01, Distortion01, Approach01);
            Glow = glow;

            float astral = AstralModeController.Instance != null ? AstralModeController.Instance.Blend : 0f;
            float presence = Mathf.Lerp(embodiedVisibility, 1f, astral) * intensity;
            Presence01 = Mathf.Clamp01(presence);

            if (mode == Mode.Background && tuning.backgroundTurnDegPerSec != 0f)
            {
                // Unscaled time: the motif keeps its own slow pace through click-out slowdowns.
                _turn = Mathf.Repeat(_turn + tuning.backgroundTurnDegPerSec * Time.unscaledDeltaTime, 360f);
                transform.localRotation = Quaternion.AngleAxis(_turn, Vector3.forward);
            }

            if (!Changed(glow, presence)) return;
            for (int i = 0; i < _colors.Count; i++)
            {
                int c = _vertexCircuit[i];
                var col = YantraLight.CircuitColor(tuning, c, glow.distort);
                float a = Mathf.Clamp01(glow[c] * glow.dim * presence);
                _colors[i] = new Color(col.r, col.g, col.b, a);
            }
            _mesh.SetColors(_colors);
        }

        bool Changed(in YantraGlow glow, float presence)
        {
            const float eps = 0.004f;
            bool changed = Mathf.Abs(presence - _lastPresence) > eps || Mathf.Abs(glow.distort - _lastDistort) > eps;
            for (int i = 0; i < SriYantra.CircuitCount && !changed; i++) changed = Mathf.Abs(glow[i] - _lastLevels[i]) > eps;
            if (!changed) return false;
            for (int i = 0; i < SriYantra.CircuitCount; i++) _lastLevels[i] = glow[i];
            _lastDistort = glow.distort;
            _lastPresence = presence;
            return true;
        }

        void OnDestroy() => ReleaseGenerated();

        void ReleaseGenerated()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
            if (_soft != null) Destroy(_soft);
            _mesh = null; _material = null; _soft = null;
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
    }
}
