using System.Collections.Generic;
using Awakening.Core.Mirror;
using UnityEngine;

namespace Awakening.Gameplay.MirrorChamber
{
    /// <summary>
    /// The hall of glass behind the mirror (prototype buildDeep): a dark glass floor with a polar grid, a dais,
    /// a ring of mirror monoliths in every hue gathered so far (more each visit), sacred-geometry rings turning
    /// around the warm white light, and drifting motes.
    ///
    /// iGPU budget: no second reflection pass. The glass floor is faked by drawing the monoliths and the light
    /// a second time upside down below y = 0 at low strength, seen through the grid on a dark background.
    /// Everything is unlit additive: lines are one-pixel line meshes, motes are a single static particle system.
    /// </summary>
    public sealed class MirrorHall
    {
        public static readonly Vector3 Center = new Vector3(0f, 0f, -14f);
        public static readonly Vector3 LightPoint = new Vector3(0f, 7f, -14f);
        public const float DaisRadius = 2.2f;
        public const float WalkRadius = 11.5f;

        readonly GameObject _root;
        readonly List<(Renderer r, Color c, float baseA)> _fading = new List<(Renderer, Color, float)>();
        readonly List<(Transform t, float speed)> _rings = new List<(Transform, float)>();
        readonly Renderer _dais, _halo, _bindu, _core, _threads;
        readonly Transform _haloT, _binduT, _coreT, _motesT;
        readonly ParticleSystem _motes;
        readonly ParticleSystemRenderer _motesRenderer;
        readonly MaterialPropertyBlock _motesBlock = new MaterialPropertyBlock();
        ParticleSystem.Particle[] _moteParticles;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly Color _hue;

        public Transform Root => _root.transform;

        public MirrorHall(Transform parent, int visit, Material additive)
        {
            additive = MirrorArt.OrAdditive(additive);
            _root = new GameObject("HallOfGlass");
            _root.transform.SetParent(parent, false);
            _root.SetActive(false);

            var cur = MirrorVisitPlan.HueFor(visit);
            _hue = MirrorArt.Rgb(cur.Rgb);
            int gathered = MirrorVisitPlan.HuesGathered(visit);
            var hues = new Color[gathered];
            for (int i = 0; i < gathered; i++) hues[i] = MirrorArt.Rgb(MirrorVisitPlan.HueFor(i).Rgb);

            // Walkable glass: a floor collider and a ring of invisible walls at the walk radius.
            var floor = new GameObject("GlassFloorCollider").AddComponent<BoxCollider>();
            floor.transform.SetParent(_root.transform, false);
            floor.transform.position = Center + Vector3.down * 0.5f;
            floor.size = new Vector3(60f, 1f, 60f);
            for (int k = 0; k < 24; k++)
            {
                float a = k / 24f * Mathf.PI * 2f;
                var wall = new GameObject("Edge").AddComponent<BoxCollider>();
                wall.transform.SetParent(_root.transform, false);
                wall.transform.position = Center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (WalkRadius + 0.5f) + Vector3.up * 2f;
                wall.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                wall.size = new Vector3(3.4f, 4f, 0.5f);
            }

            // Polar grid on the glass.
            var grid = new List<Vector3>();
            for (float r = 3f; r <= 21f; r += 3f) MirrorArt.Circle(grid, Center + Vector3.up * 0.01f, Vector3.right, Vector3.forward, r, 64);
            for (int k = 0; k < 24; k++)
            {
                float a = k / 24f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                grid.Add(Center + d * 2.2f + Vector3.up * 0.01f);
                grid.Add(Center + d * 21f + Vector3.up * 0.01f);
            }
            LineMesh(grid, "Grid", _hue, 0.18f, additive);

            var daisLines = new List<Vector3>();
            for (int k = 0; k < 6; k++) MirrorArt.Circle(daisLines, Center + Vector3.up * 0.03f, Vector3.right, Vector3.forward, 1.7f + k * 0.1f, 48);
            _dais = LineMesh(daisLines, "Dais", _hue, 0.55f, additive);

            // Mirror monoliths, each with a dim upside-down twin below the glass.
            int n = MirrorVisitPlan.MonolithCount(visit);
            var threads = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f, h = 5f + ((i * 37) % 7) * 0.6f + visit * 0.4f, r = 13f + (i % 2) * 2.2f;
                var pos = Center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                var face = Quaternion.LookRotation(new Vector3(pos.x - Center.x, 0f, pos.z - Center.z));
                var c = hues[i % hues.Length];
                Monolith(pos + Vector3.up * h * 0.5f, face, new Vector3(1.3f, h, 1f), c, 0.6f, additive);
                Monolith(pos - Vector3.up * h * 0.5f, face * Quaternion.Euler(0f, 0f, 180f), new Vector3(1.3f, h, 1f), c, 0.12f, additive);
                threads.Add(pos + Vector3.up * h);
                threads.Add(LightPoint);
            }
            _threads = LineMesh(threads, "Threads", new Color(1f, 0.9f, 0.66f), 0f, additive);

            // Sacred-geometry rings around the light.
            int rings = MirrorVisitPlan.RingCount(visit);
            for (int i = 0; i < rings; i++)
            {
                var pts = new List<Vector3>();
                MirrorArt.Circle(pts, Vector3.zero, Vector3.right, Vector3.up, 1.6f + i * 1.1f, 80);
                var ring = LineMesh(pts, "Ring_" + i, hues[i % hues.Length], 0.5f, additive);
                ring.transform.position = LightPoint;
                ring.transform.rotation = Quaternion.Euler(i * 40f, i * 63f, i * 23f);
                _rings.Add((ring.transform, (i % 2 == 1 ? 1f : -1f) * (0.08f + i * 0.02f) * Mathf.Rad2Deg));
            }

            // The light: a warm halo (the "warm blanket"), the bindu, and a white core. Mostly white, warm (Mike's art note).
            _halo = Glow(LightPoint, 16f, new Color(1f, 0.9f, 0.75f), 0.35f, additive, out _haloT);
            _bindu = Glow(LightPoint, 6f, new Color(1f, 0.97f, 0.93f), 0.9f, additive, out _binduT);
            _core = Glow(LightPoint, 1.4f, Color.white, 1f, additive, out _coreT);
            Glow(new Vector3(LightPoint.x, -LightPoint.y, LightPoint.z), 5f, new Color(1f, 0.95f, 0.88f), 0.15f, additive, out _);

            // Motes in every gathered colour: one static particle system, no simulation cost.
            _motes = new GameObject("Motes").AddComponent<ParticleSystem>();
            _motes.transform.SetParent(_root.transform, false);
            _motes.transform.position = Center;
            _motesT = _motes.transform;
            var main = _motes.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 1000;
            var emission = _motes.emission;
            emission.enabled = false;
            _motesRenderer = _motes.GetComponent<ParticleSystemRenderer>();
            _motesRenderer.sharedMaterial = additive;
            _motesBlock.SetTexture(MirrorArt.BaseMap, MirrorArt.Glow);
            int count = Mathf.Min(900, 260 + 120 * visit);
            var parts = new ParticleSystem.Particle[count];
            var rng = new System.Random(visit * 31 + 5);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 2f + (float)rng.NextDouble() * 17f;
                parts[i].position = new Vector3(Mathf.Cos(a) * r, 0.4f + (float)rng.NextDouble() * 13f, Mathf.Sin(a) * r);
                parts[i].startSize = 0.3f;
                parts[i].startColor = hues[i % hues.Length];
                parts[i].startLifetime = parts[i].remainingLifetime = 1e6f;
            }
            // Particles are handed over on first activation: a system on an inactive object may drop them.
            _moteParticles = parts;
        }

        Renderer LineMesh(List<Vector3> pairs, string name, Color c, float baseA, Material additive)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = MirrorArt.Lines(pairs, name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = additive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _fading.Add((r, c, baseA));
            return r;
        }

        void Monolith(Vector3 pos, Quaternion rot, Vector3 scale, Color c, float baseA, Material additive)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(_root.transform, false);
            q.transform.SetPositionAndRotation(pos, rot);
            q.transform.localScale = scale;
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = additive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MirrorArt.Tint(r, Color.clear, MirrorArt.Monolith, _block);
            _fading.Add((r, c, baseA));
        }

        Renderer Glow(Vector3 pos, float size, Color c, float baseA, Material additive, out Transform t)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(_root.transform, false);
            q.transform.position = pos;
            q.transform.localScale = Vector3.one * size;
            q.AddComponent<Billboard>();
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = additive;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MirrorArt.Tint(r, Color.clear, MirrorArt.Glow, _block);
            _fading.Add((r, c, baseA));
            t = q.transform;
            return r;
        }

        public void SetActive(bool on)
        {
            _root.SetActive(on);
            if (!on || _moteParticles == null) return;
            _motes.SetParticles(_moteParticles, _moteParticles.Length);
            _motes.Pause();
            _moteParticles = null;
        }

        public static bool OnDais(Vector3 p) => new Vector2(p.x - Center.x, p.z - Center.z).magnitude < DaisRadius;

        /// <summary>
        /// <paramref name="reveal"/> 0..1 as the room folds away; <paramref name="glowUp"/> 0..1 as breaths on the dais
        /// reach the light; <paramref name="breathFill"/> the player's breath.
        /// </summary>
        public void Update(float reveal, float glowUp, float astral, float breathFill, bool onDais, float time, float dt)
        {
            if (!_root.activeSelf) return;
            foreach (var (r, c, baseA) in _fading)
            {
                float a = baseA * reveal;
                if (r == _threads) a = reveal * astral * 0.45f;
                else if (r == _dais) a = reveal * (0.4f + (onDais ? 0.3f + breathFill * 0.3f : 0f));
                else if (r == _core) a = reveal;
                foreach (var ring in _rings)
                    if (r.transform == ring.t) a = reveal * (0.35f + glowUp * 0.5f);
                MirrorArt.Tint(r, new Color(c.r, c.g, c.b, a), null, _block);
            }
            foreach (var (t, speed) in _rings) t.Rotate(speed * 0.3f * dt, 0f, speed * dt, Space.Self);
            _binduT.localScale = Vector3.one * (5f + Mathf.Sin(time * 1.2f) * 0.4f + glowUp * 6f + breathFill * 1.5f);
            _coreT.localScale = Vector3.one * (1.2f + glowUp * 1.5f);
            _haloT.localScale = Vector3.one * (14f + glowUp * 18f + Mathf.Sin(time * 0.5f) * 1.2f);
            _motesT.Rotate(0f, (0.02f + glowUp * 0.08f) * Mathf.Rad2Deg * dt, 0f);
            _motesBlock.SetColor(MirrorArt.BaseColor, new Color(1f, 1f, 1f, 0.85f * reveal));
            _motesRenderer.SetPropertyBlock(_motesBlock);
        }

        public void Destroy() => Object.Destroy(_root);
    }
}
