using System.Collections.Generic;
using Awakening.Core;
using Awakening.Core.Mirror;
using Awakening.Gameplay.Beings;
using UnityEngine;

namespace Awakening.Gameplay.MirrorChamber
{
    /// <summary>
    /// Builds and runs the Mirror Chamber (GDD Scene 2) greybox at runtime from primitives, so the scene file stays
    /// one object and merge-friendly until real art lands. Ported from the browser prototype (mirror-chamber.html):
    /// a quiet bedroom at night, critical thoughts orbiting the avatar, a mirror on the far wall that opens into
    /// a hall of glass once the room is clear, and the warm white light at its centre.
    /// Rules live in Core (<see cref="MirrorChamberSession"/>); this class only presents them and routes input.
    ///
    /// iGPU budget: one directional moonlight with hard shadows, one desk lamp (per-vertex on the iGPU tier, so walls
    /// are subdivided), Simple Lit and unlit materials only, one low-resolution mirror reflection pass in the room
    /// and none in the hall (the glass floor is faked). Materials come from the project bootstrap.
    /// </summary>
    public sealed class MirrorChamberDirector : MonoBehaviour
    {
        [Header("Materials (assigned by the project bootstrap)")]
        [SerializeField] Material greyboxMaterial;
        [SerializeField] Material additiveMaterial;
        [SerializeField] Material mirrorMaterial;

        [Header("Tuning")]
        [SerializeField] ResonanceTuningAsset tuning;

        // Room: 10 x 8 x 3 m, mirror centred on the back wall (prototype dimensions).
        const float RX = 5f, RZ = 4f, RH = 3f;
        static readonly Vector3 MirrorCenter = new Vector3(0f, 1.3f, -RZ + 0.08f);
        static readonly Vector2 MirrorSize = new Vector2(1.5f, 2.3f);
        static readonly Vector3 StartPos = new Vector3(0f, 0f, 1.3f);

        static readonly Color WallColor = MirrorArt.Rgb(0x3b3856), WallClearColor = MirrorArt.Rgb(0x6a5f86);

        // Built once.
        GameObject _room;
        Transform _player, _visual;
        PlayerMotor _motor;
        CameraRig _rig;
        AstralModeController _astral;
        MirrorChamberHud _hud;
        AtmosphereProfile _atmos;
        MirrorSurface _mirror;
        Light _lamp;
        Renderer _window, _mirrorGlow, _frameGlow, _lampShade;
        readonly List<Renderer> _walls = new List<Renderer>();
        readonly List<Renderer> _overlays = new List<Renderer>();
        ParticleSystem _burst;
        MaterialPropertyBlock _blockStore; // lazy: Unity forbids creating it in a MonoBehaviour field initializer
        MaterialPropertyBlock _block => _blockStore ??= new MaterialPropertyBlock();
        MirrorTuning _mt;

        // Per visit.
        Transform _visitRoot;
        MirrorChamberSession _session;
        readonly List<ThoughtView> _views = new List<ThoughtView>();
        MirrorHall _hall;
        readonly List<(Transform t, float phase)> _motes = new List<(Transform, float)>();
        Transform _candle;
        Texture2D _windowTex;

        // Flow.
        int _focus;
        float _time, _breathFill, _guideStart = -99f, _lastHeldAt = -99f, _feedback, _veil;
        int _misses;
        float _hallReveal = -1f, _finaleT = -1f;
        bool _finaleDialogShown;

        static DialogueOverlay UI => DialogueOverlay.Instance;
        static ResonanceSystem Resonance => ResonanceSystem.Instance;
        float AstralBlend => _astral != null ? _astral.Blend : 0f;
        bool IsAstral => _astral != null && _astral.IsAstral;
        bool InHall => _session != null && (_session.Phase == MirrorPhase.Hall || _session.Phase == MirrorPhase.Finale);
        Color Hue => _session != null ? MirrorArt.Rgb(_session.Hue.Rgb) : Color.white;
        float BreathCycle => Resonance != null ? Resonance.Model.Tuning.BreathCycleSeconds : 60f / 5.5f;

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            _mt = tuning != null ? JsonUtility.FromJson<MirrorTuning>(JsonUtility.ToJson(tuning.mirror)) : new MirrorTuning();
            EnsureSystems();
            BuildLighting();
            BuildRoom();
            BuildPlayer();
            BuildCamera();
            _motor.Bind(_rig, _visual);
            _astral.Bind(_motor, _rig);
            _astral.CanToggle = () => UI == null || !UI.IsOpen;
            BeginVisit();
        }

        void OnEnable()
        {
            BreathInput.CycleCompleted += OnBreathCycle;
            if (_astral != null) _astral.Toggled += OnAstralToggled;
        }

        void Start() => UI?.Toast(MirrorContent.IntroLine(_session.Visit), 5f);

        void OnDisable()
        {
            BreathInput.CycleCompleted -= OnBreathCycle;
            if (_astral != null) _astral.Toggled -= OnAstralToggled;
        }

        void EnsureSystems()
        {
            if (ResonanceSystem.Instance == null)
            {
                var go = new GameObject("ResonanceSystem");
                go.SetActive(false);
                go.AddComponent<ResonanceSystem>().SetTuning(tuning);
                go.SetActive(true);
            }
            var systems = new GameObject("Systems");
            _astral = systems.AddComponent<AstralModeController>();
            systems.AddComponent<BreathInput>();
            systems.AddComponent<DialogueOverlay>();
            systems.AddComponent<PauseMenu>();
            _hud = systems.AddComponent<MirrorChamberHud>();
            _atmos = systems.AddComponent<AtmosphereProfile>();
            SetRoomAtmosphere();
        }

        void SetRoomAtmosphere() =>
            _atmos.Set(new Color(0.06f, 0.05f, 0.09f), new Color(0.1f, 0.09f, 0.17f), new Color(0.03f, 0.03f, 0.1f), new Vector2(10f, 40f));

        void SetHallAtmosphere() =>
            _atmos.Set(new Color(0.03f, 0.02f, 0.08f), new Color(0.02f, 0.016f, 0.1f), new Color(0.02f, 0.02f, 0.08f), new Vector2(40f, 75f));

        void BuildLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.36f, 0.5f);
            RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.1f, 0.08f, 0.12f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;

            // Moonlight through the window on the left wall. Reuse the scene's directional light if it has one.
            var moon = FindFirstObjectByType<Light>();
            if (moon == null || moon.type != LightType.Directional) moon = new GameObject("Moon").AddComponent<Light>();
            moon.name = "Moon";
            moon.type = LightType.Directional;
            moon.color = MirrorArt.Rgb(0x9fb6ff);
            moon.intensity = 0.35f;
            moon.shadows = LightShadows.Hard;
            moon.transform.rotation = Quaternion.LookRotation(new Vector3(0.85f, -0.5f, -0.15f));

            _lamp = new GameObject("DeskLamp").AddComponent<Light>();
            _lamp.type = LightType.Point;
            _lamp.color = MirrorArt.Rgb(0xffb870);
            _lamp.range = 9f;
            _lamp.intensity = 2f;
            _lamp.shadows = LightShadows.None;
            _lamp.transform.position = new Vector3(-3.6f, 1.55f, -2.4f);
        }

        void BuildRoom()
        {
            _room = new GameObject("Room");
            _room.transform.SetParent(transform, false);
            var room = _room.transform;

            // Shell: subdivided quads to draw, separate box colliders to walk against.
            Surface(room, new Vector3(0f, 0f, 0f), Vector3.up, new Vector2(RX * 2f, RZ * 2f), MirrorArt.Rgb(0x5a4232), false);
            _walls.Add(Surface(room, new Vector3(0f, RH / 2f, -RZ), Vector3.forward, new Vector2(RX * 2f, RH), WallColor, false));
            _walls.Add(Surface(room, new Vector3(0f, RH / 2f, RZ), Vector3.back, new Vector2(RX * 2f, RH), WallColor, false));
            _walls.Add(Surface(room, new Vector3(-RX, RH / 2f, 0f), Vector3.right, new Vector2(RZ * 2f, RH), WallColor, false));
            _walls.Add(Surface(room, new Vector3(RX, RH / 2f, 0f), Vector3.left, new Vector2(RZ * 2f, RH), WallColor, false));
            Surface(room, new Vector3(0f, RH, 0f), Vector3.down, new Vector2(RX * 2f, RZ * 2f), MirrorArt.Rgb(0x2a2840), false);
            Collider(room, new Vector3(0f, -0.5f, 0f), new Vector3(RX * 2f + 2f, 1f, RZ * 2f + 2f));
            Collider(room, new Vector3(0f, RH / 2f, -RZ - 0.5f), new Vector3(RX * 2f + 2f, RH, 1f));
            Collider(room, new Vector3(0f, RH / 2f, RZ + 0.5f), new Vector3(RX * 2f + 2f, RH, 1f));
            Collider(room, new Vector3(-RX - 0.5f, RH / 2f, 0f), new Vector3(1f, RH, RZ * 2f + 2f));
            Collider(room, new Vector3(RX + 0.5f, RH / 2f, 0f), new Vector3(1f, RH, RZ * 2f + 2f));

            // Sacred geometry that fades in on the walls and ceiling as thoughts dissolve.
            _overlays.Add(Surface(room, new Vector3(0f, RH / 2f, -RZ + 0.01f), Vector3.forward, new Vector2(RX * 2f, RH), Color.clear, true));
            _overlays.Add(Surface(room, new Vector3(0f, RH / 2f, RZ - 0.01f), Vector3.back, new Vector2(RX * 2f, RH), Color.clear, true));
            _overlays.Add(Surface(room, new Vector3(-RX + 0.01f, RH / 2f, 0f), Vector3.right, new Vector2(RZ * 2f, RH), Color.clear, true));
            _overlays.Add(Surface(room, new Vector3(RX - 0.01f, RH / 2f, 0f), Vector3.left, new Vector2(RZ * 2f, RH), Color.clear, true));
            _overlays.Add(Surface(room, new Vector3(0f, RH - 0.01f, 0f), Vector3.down, new Vector2(RX * 2f, RZ * 2f), Color.clear, true));

            // Rug, skirting, door.
            Cyl(room, MirrorArt.Rgb(0x5a3550), 1.9f, 0.02f, new Vector3(0f, 0.01f, -0.6f), solid: false);
            Box(room, MirrorArt.Rgb(0x2a2236), new Vector3(RX * 2f, 0.14f, 0.06f), new Vector3(0f, 0.07f, -RZ + 0.03f));
            Box(room, MirrorArt.Rgb(0x2a2236), new Vector3(RX * 2f, 0.14f, 0.06f), new Vector3(0f, 0.07f, RZ - 0.03f));
            Box(room, MirrorArt.Rgb(0x4a3426), new Vector3(1.1f, 2.2f, 0.08f), new Vector3(1.6f, 1.1f, RZ - 0.05f));
            Box(room, MirrorArt.Rgb(0xc9a860), new Vector3(0.1f, 0.1f, 0.1f), new Vector3(1.2f, 1.05f, RZ - 0.12f), solid: false);

            // Window on the left wall (its night texture changes with visits).
            var win = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(win.GetComponent<Collider>());
            win.name = "Window";
            win.transform.SetParent(room, false);
            win.transform.SetPositionAndRotation(new Vector3(-RX + 0.02f, 1.7f, 0.6f), Quaternion.LookRotation(Vector3.left));
            win.transform.localScale = new Vector3(2.2f, 1.5f, 1f);
            _window = win.GetComponent<Renderer>();
            _window.sharedMaterial = MirrorArt.OrAdditive(additiveMaterial);
            Box(room, MirrorArt.Rgb(0x2a2236), new Vector3(0.08f, 0.08f, 2.4f), new Vector3(-RX + 0.05f, 0.92f, 0.6f), solid: false);
            Box(room, MirrorArt.Rgb(0x2a2236), new Vector3(0.08f, 0.08f, 2.4f), new Vector3(-RX + 0.05f, 2.48f, 0.6f), solid: false);
            Box(room, MirrorArt.Rgb(0x2a2236), new Vector3(0.08f, 1.6f, 0.08f), new Vector3(-RX + 0.05f, 1.7f, 0.6f), solid: false);

            // Bed.
            Box(room, MirrorArt.Rgb(0x4a3426), new Vector3(2.1f, 0.45f, 3.0f), new Vector3(3.75f, 0.22f, 1.9f));
            Box(room, MirrorArt.Rgb(0xd8d0e0), new Vector3(1.95f, 0.2f, 2.85f), new Vector3(3.75f, 0.55f, 1.9f), solid: false);
            Box(room, MirrorArt.Rgb(0x6a5a9a), new Vector3(2.0f, 0.12f, 1.9f), new Vector3(3.75f, 0.68f, 2.35f), solid: false);
            Box(room, MirrorArt.Rgb(0xf0ecf4), new Vector3(0.8f, 0.16f, 0.45f), new Vector3(3.75f, 0.72f, 0.75f), solid: false);
            Box(room, MirrorArt.Rgb(0x4a3426), new Vector3(2.1f, 1.0f, 0.1f), new Vector3(3.75f, 0.5f, 0.4f));

            // Desk, drawer, lamp, notebook, chair.
            Box(room, MirrorArt.Rgb(0x5a4030), new Vector3(1.6f, 0.06f, 0.8f), new Vector3(-3.7f, 0.78f, -2.5f));
            foreach (var (x, z) in new[] { (-4.4f, -2.8f), (-3.0f, -2.8f), (-4.4f, -2.2f), (-3.0f, -2.2f) })
                Box(room, MirrorArt.Rgb(0x3a2a20), new Vector3(0.06f, 0.78f, 0.06f), new Vector3(x, 0.39f, z), solid: false);
            Box(room, MirrorArt.Rgb(0x3a2a20), new Vector3(0.55f, 0.5f, 0.5f), new Vector3(-3.7f, 0.25f, -1.9f));
            Cyl(room, MirrorArt.Rgb(0x2a2a30), 0.12f, 0.04f, new Vector3(-3.6f, 0.83f, -2.45f), solid: false);
            Cyl(room, MirrorArt.Rgb(0x2a2a30), 0.015f, 0.5f, new Vector3(-3.6f, 1.08f, -2.45f), solid: false);
            _lampShade = GlowQuad(room, new Vector3(-3.6f, 1.38f, -2.45f), 0.55f, new Color(1f, 0.85f, 0.63f, 0.9f));
            Box(room, MirrorArt.Rgb(0xe8e0d0), new Vector3(0.32f, 0.02f, 0.24f), new Vector3(-3.95f, 0.82f, -2.55f), solid: false);
            Box(room, MirrorArt.Rgb(0x4a3426), new Vector3(0.5f, 0.06f, 0.5f), new Vector3(-3.3f, 0.48f, -1.6f));
            Box(room, MirrorArt.Rgb(0x4a3426), new Vector3(0.5f, 0.6f, 0.05f), new Vector3(-3.3f, 0.8f, -1.37f), solid: false);

            // Bookshelf on the right wall.
            Box(room, MirrorArt.Rgb(0x4a3426), new Vector3(0.35f, 2.0f, 1.4f), new Vector3(RX - 0.2f, 1.0f, -2.3f));
            uint[] spines = { 0x8a3a3a, 0x3a5a8a, 0x8a7a3a, 0x4a7a5a, 0x6a4a7a };
            for (int s = 0; s < 3; s++)
            for (int b = 0; b < 7; b++)
            {
                if ((b + s * 3) % 5 == 4) continue;
                Box(room, MirrorArt.Rgb(spines[(b + s) % 5]), new Vector3(0.22f, 0.32f + ((b * 7 + s) % 3) * 0.05f, 0.12f),
                    new Vector3(RX - 0.28f, 0.38f + s * 0.62f, -2.85f + b * 0.16f), solid: false);
            }

            // The mirror: frame, glass (one reflection pass via Presentation), a glow behind the frame and one in front.
            var frame = MirrorArt.Rgb(0x6a5440);
            float fz = -RZ + 0.05f, top = MirrorCenter.y + MirrorSize.y / 2f + 0.06f, bottom = MirrorCenter.y - MirrorSize.y / 2f - 0.06f;
            Box(room, frame, new Vector3(MirrorSize.x + 0.24f, 0.12f, 0.08f), new Vector3(0f, top, fz), solid: false);
            Box(room, frame, new Vector3(MirrorSize.x + 0.24f, 0.12f, 0.08f), new Vector3(0f, bottom, fz), solid: false);
            Box(room, frame, new Vector3(0.12f, MirrorSize.y + 0.24f, 0.08f), new Vector3(-MirrorSize.x / 2f - 0.06f, MirrorCenter.y, fz), solid: false);
            Box(room, frame, new Vector3(0.12f, MirrorSize.y + 0.24f, 0.08f), new Vector3(MirrorSize.x / 2f + 0.06f, MirrorCenter.y, fz), solid: false);

            var fg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(fg.GetComponent<Collider>());
            fg.name = "FrameGlow";
            fg.transform.SetParent(room, false);
            fg.transform.SetPositionAndRotation(new Vector3(0f, MirrorCenter.y, -RZ + 0.015f), Quaternion.LookRotation(Vector3.back));
            fg.transform.localScale = new Vector3(MirrorSize.x + 0.7f, MirrorSize.y + 0.7f, 1f);
            _frameGlow = fg.GetComponent<Renderer>();
            _frameGlow.sharedMaterial = MirrorArt.OrAdditive(additiveMaterial);
            MirrorArt.Tint(_frameGlow, Color.clear, MirrorArt.Glow, _block);

            var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(glass.GetComponent<Collider>());
            glass.name = "MirrorGlass";
            glass.transform.SetParent(room, false);
            // Quad faces -Z; the room is on the +Z side of the back wall, so look toward -Z to face the room.
            glass.transform.SetPositionAndRotation(MirrorCenter, Quaternion.LookRotation(Vector3.back));
            glass.transform.localScale = new Vector3(MirrorSize.x, MirrorSize.y, 1f);
            var gr = glass.GetComponent<Renderer>();
            gr.sharedMaterial = mirrorMaterial != null ? mirrorMaterial : MirrorArt.OrOpaque(null);
            gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mirrorMaterial == null) MirrorArt.Tint(gr, new Color(0.45f, 0.45f, 0.58f), null, _block);
            _mirror = glass.AddComponent<MirrorSurface>();

            _mirrorGlow = GlowQuad(room, MirrorCenter + Vector3.forward * 0.2f, 3.2f, Color.clear);

            // Dissolve bursts: one particle system, emitted on demand, slowed with the world while clicked out.
            _burst = new GameObject("Bursts").AddComponent<ParticleSystem>();
            _burst.transform.SetParent(transform, false);
            var main = _burst.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 240;
            main.gravityModifier = -0.05f;
            main.startSpeed = 0f;
            var emission = _burst.emission;
            emission.enabled = false;
            var pr = _burst.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = MirrorArt.OrAdditive(additiveMaterial);
            MirrorArt.Tint(pr, Color.white, MirrorArt.Glow, _block);
            _burst.Play();
        }

        void BuildPlayer()
        {
            var root = new GameObject("Player");
            root.transform.SetPositionAndRotation(StartPos, Quaternion.Euler(0f, 180f, 0f));
            var cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f);
            cc.height = 2f;
            cc.radius = 0.3f;
            _visual = BeingFactory.Toy(root.transform, 1, greyboxMaterial, MirrorArt.Rgb(0x2a9d8f), hat: false, isPlayer: true);
            var being = root.AddComponent<Being>();
            being.Configure("player", "You", null, 0f);
            _motor = root.AddComponent<PlayerMotor>();
            _player = root.transform;
        }

        void BuildCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.075f, 0.16f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 120f;
            _rig = cam.GetComponent<CameraRig>();
            if (_rig == null) _rig = cam.gameObject.AddComponent<CameraRig>();
            _rig.SetTarget(_player);
        }

        // ------------------------------------------------------------------ visits

        void BeginVisit()
        {
            if (_visitRoot != null) Destroy(_visitRoot.gameObject);
            foreach (var v in _views) v.Destroy();
            _views.Clear();
            _hall?.Destroy();
            _motes.Clear();
            if (_windowTex != null) Destroy(_windowTex);

            if (_session != null) UnsubscribeSession();
            // Mira's quiet room: night music and a faint room tone under it (Mike, Dec 13: more sound in this room).
            SoundHub.SetScene(gameObject.scene.name, MusicMood.Night, 0.2f);
            _session = new MirrorChamberSession(_mt, Resonance != null ? Resonance.Model : null, MirrorPracticeStore.Current);
            _session.ThoughtReturned += OnThoughtReturned;
            _session.ThoughtDissolving += OnThoughtDissolving;
            _session.ThoughtGone += OnThoughtGone;
            _session.RoomCleared += OnRoomCleared;
            _session.SteppedThrough += OnSteppedThrough;
            _session.Finale += OnFinale;

            _visitRoot = new GameObject("Visit_" + _session.Visit).transform;
            _visitRoot.SetParent(transform, false);
            int v0 = _session.Visit;

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var sphereMesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            Destroy(sphere);
            foreach (var th in _session.Thoughts)
                _views.Add(new ThoughtView(th, _visitRoot, MirrorArt.Lump(sphereMesh, th.Index + v0 * 5 + 1), greyboxMaterial, additiveMaterial, _session.Thoughts.Count, StartPos));
            _hall = new MirrorHall(_visitRoot, v0, additiveMaterial);
            BuildKeepsakes(v0);
            _windowTex = MirrorArt.NightWindow(v0);
            MirrorArt.Tint(_window, Color.white, _windowTex, _block);

            _room.SetActive(true);
            _hall.SetActive(false);
            SetRoomAtmosphere();
            if (_astral.IsAstral) _astral.SetAstral(false);
            _hallReveal = _finaleT = -1f;
            _finaleDialogShown = false;
            _focus = 0;
            _veil = 0f;
            Teleport(StartPos, Quaternion.Euler(0f, 180f, 0f));
            _rig.Configure(3.6f, 1.45f, 3f, 60f, 180f, 17f);
            _rig.EmbodiedBounds = new Bounds(new Vector3(0f, 1.6f, 0f), new Vector3(RX * 2f - 0.5f, 2.4f, RZ * 2f - 0.5f));
            _rig.AstralBounds = new Bounds(new Vector3(0f, 0.1f, 0f), new Vector3(RX * 2f - 0.6f, 5.4f, RZ * 2f - 0.6f));
            _rig.SnapToTarget();
        }

        void UnsubscribeSession()
        {
            _session.ThoughtReturned -= OnThoughtReturned;
            _session.ThoughtDissolving -= OnThoughtDissolving;
            _session.ThoughtGone -= OnThoughtGone;
            _session.RoomCleared -= OnRoomCleared;
            _session.SteppedThrough -= OnSteppedThrough;
            _session.Finale -= OnFinale;
        }

        /// <summary>Keepsakes that gather in the room across visits (prototype buildDeco).</summary>
        void BuildKeepsakes(int v)
        {
            var deco = _visitRoot;
            if (v >= 1)
            {
                var plant = new GameObject("Plant").transform;
                plant.SetParent(deco, false);
                plant.position = new Vector3(-3.1f, 0.81f, -2.6f);
                plant.localScale = Vector3.one * Mathf.Min(1.5f, 0.5f + 0.2f * v);
                Cyl(plant, MirrorArt.Rgb(0xa0603a), 0.09f, 0.14f, new Vector3(0f, 0.07f, 0f), solid: false, local: true);
                for (int i = 0; i < 4 + v * 2 && i < 24; i++)
                {
                    float a = i * 2.4f, h = 0.18f + (i % 4) * 0.06f;
                    var leaf = Box(plant, MirrorArt.Rgb(i % 3 != 0 ? 0x4a9a5au : 0x6aba6au), new Vector3(0.1f, 0.24f, 0.06f),
                        new Vector3(Mathf.Cos(a) * 0.06f, 0.15f + h * 0.6f, Mathf.Sin(a) * 0.06f), solid: false, local: true);
                    leaf.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 34f, 0f, Mathf.Cos(a) * 34f);
                }
                if (v >= 5) GlowQuad(plant, plant.position + Vector3.up * 0.42f * plant.localScale.y, 0.12f, MirrorArt.Rgb(0xff9ac0, 0.9f));
            }
            if (v >= 2)
            {
                Cyl(deco, MirrorArt.Rgb(0xf4ecd8), 0.05f, 0.16f, new Vector3(-4.3f, 0.89f, -2.3f), solid: false);
                _candle = GlowQuad(deco, new Vector3(-4.3f, 1.03f, -2.3f), 0.28f, new Color(1f, 0.69f, 0.31f, 0.95f)).transform;
            }
            else _candle = null;
            for (int i = 0; i < Mathf.Min(v, 6); i++)
            {
                Box(deco, MirrorArt.Rgb(0x2a2030), new Vector3(0.03f, 0.2f, 0.16f), new Vector3(RX - 0.28f, 2.12f, -2.85f + i * 0.22f), solid: false);
                GlowQuadFacing(deco, new Vector3(RX - 0.3f, 2.12f, -2.85f + i * 0.22f), Vector3.left, new Vector2(0.11f, 0.15f),
                    MirrorArt.Rgb(MirrorVisitPlan.HueFor(i).Rgb, 0.9f));
            }
            if (v >= 3)
            {
                int gathered = Mathf.Min(v, 7);
                for (int i = 0; i < 24; i++)
                {
                    float t = i / 23f;
                    var pos = new Vector3(4.8f, 2.2f - Mathf.Sin(t * Mathf.PI) * 0.35f, 0.5f + t * 3f);
                    GlowQuad(deco, pos, 0.18f, MirrorArt.Rgb(MirrorVisitPlan.HueFor(i % gathered).Rgb, 0.9f));
                }
            }
            for (int i = 0; i < Mathf.Min(v, 7) * 2; i++) AddMote(MirrorArt.Rgb(MirrorVisitPlan.HueFor(i / 2).Rgb));
        }

        void AddMote(Color c)
        {
            var pos = new Vector3((Random.value - 0.5f) * 7f, 2.5f + Random.value * 0.3f, (Random.value - 0.5f) * 5f);
            var r = GlowQuad(_visitRoot, pos, 0.45f, c);
            _motes.Add((r.transform, Random.value * 6f));
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            if (_session == null || WorldTime.Paused) return;
            float dt = Time.unscaledDeltaTime, worldDt = Time.deltaTime;
            _time += dt;
            _session.Tick(worldDt, dt);
            UpdateBreath(dt);

            bool dialogOpen = UI != null && UI.IsOpen;
            bool finaleHold = _finaleT >= 0f && _finaleT < 5f;
            _motor.InputEnabled = !dialogOpen && !finaleHold;
            _motor.SpeedMultiplier = _session.SpeedMultiplier * (InHall ? 1.5f : 1f);

            float astral = AstralBlend;
            var hue = Hue;
            Vector3 body = _player.position;
            Vector3 chest = body + Vector3.up * Mathf.Lerp(1.25f, 0.65f, astral);
            bool mz = InMirrorZone();
            if (mz && (_focus >= _views.Count || _session.Thoughts[_focus].State != ThoughtState.Heavy)) NextFocus(keep: true);
            for (int i = 0; i < _views.Count && _room.activeSelf; i++)
            {
                var corner = new Vector3(i % 2 == 1 ? RX - 0.8f : -RX + 0.8f, 2.5f, -RZ + 0.8f + (i % 3) * 0.4f);
                bool focused = i == _focus && mz && !dialogOpen && _session.Thoughts[i].State == ThoughtState.Heavy;
                _views[i].Update(body, chest, astral, hue, _time, dt, worldDt, focused, _breathFill, corner);
            }

            // Slump under the weight (prototype: up to 0.45 rad), lifted while clicked out and at the finale.
            float slump = Mathf.Min(0.45f, _session.TotalMass * 0.09f) * (1f - astral) * Mathf.Rad2Deg;
            if (_finaleT >= 0f) slump = -8f;
            _visual.localRotation = Quaternion.Slerp(_visual.localRotation, Quaternion.Euler(slump, 0f, 0f), 1f - Mathf.Exp(-3f * dt));

            UpdateHall(dt, astral);
            UpdateRoomLook(astral, hue);
            UpdateHud(astral, mz, dialogOpen);
            if (!dialogOpen) UpdateInteraction(astral, mz);
        }

        bool InMirrorZone() => !InHall && _player.position.z < -1.2f && Mathf.Abs(_player.position.x) < 2.6f;

        void NextFocus(bool keep)
        {
            var live = new List<int>();
            for (int i = 0; i < _session.Thoughts.Count; i++)
                if (_session.Thoughts[i].State == ThoughtState.Heavy) live.Add(i);
            if (live.Count == 0) return;
            int cur = live.IndexOf(_focus);
            _focus = keep ? (cur >= 0 ? live[cur] : live[0]) : live[(cur + 1) % live.Count];
        }

        void UpdateBreath(float dt)
        {
            float cycle = BreathCycle;
            bool held = InputBridge.BreathHeld && (UI == null || !UI.IsOpen);
            if (held)
            {
                if (_time - _lastHeldAt > cycle * 1.5f) _guideStart = _time;
                _lastHeldAt = _time;
            }
            _breathFill = Mathf.Clamp01(_breathFill + (held ? 1f : -1f) * dt / (cycle * 0.5f));
            _feedback = Mathf.MoveTowards(_feedback, 0f, dt * 0.8f);
        }

        bool BreathingNow => _time - _lastHeldAt < BreathCycle * 1.5f;

        void OnBreathCycle(BreathQuality q)
        {
            if (_session == null) return;
            bool still = Resonance == null || Resonance.Motion.IsStill;
            bool onDais = InHall && MirrorHall.OnDais(_player.position);
            var use = _session.OnBreathCycle(q, still, onDais);
            switch (use)
            {
                case BreathUse.NotStill:
                    UI?.Toast("Breath settles best when you are standing still.", 2.6f);
                    break;
                case BreathUse.Thoughts:
                    _feedback = 1f;
                    break;
                case BreathUse.Light:
                    _feedback = 1f;
                    if (_session.Phase == MirrorPhase.Hall)
                        UI?.Toast(_session.LightBreaths == 1 ? "The light leans toward you." : "Your edges soften.", 2.5f);
                    break;
                default:
                    if (q == BreathQuality.None && (_session.AnyMet || onDais))
                    {
                        _feedback = -1f;
                        if (_misses++ % 2 == 0) UI?.Toast("Follow the ring: in while it grows, out while it shrinks.", 2.8f);
                    }
                    break;
            }
        }

        void UpdateHall(float dt, float astral)
        {
            if (_hallReveal < 0f) return;
            // Step-through: a slow warm veil (1.5 s up), the room folds away at its peak, then the hall fades in.
            _hallReveal = Mathf.Min(1f, _hallReveal + dt / 4f);
            if (_room.activeSelf)
            {
                _veil = Mathf.Min(0.85f, _veil + dt / 1.5f * 0.85f);
                if (_veil >= 0.85f)
                {
                    _room.SetActive(false);
                    foreach (var v in _views) v.SetVisible(false);
                    SetHallAtmosphere();
                    _rig.EmbodiedBounds = null;
                    _rig.AstralBounds = new Bounds(MirrorHall.Center + Vector3.up * 10f, new Vector3(40f, 19.2f, 40f));
                }
            }
            else if (_finaleT < 0f) _veil = Mathf.MoveTowards(_veil, 0f, dt / 2f);

            float glowUp = _finaleT >= 0f ? Mathf.Min(1f, _finaleT / 3f) : _session.LightBreaths / (float)Mathf.Max(1, _mt.finaleBreaths);
            bool onDais = MirrorHall.OnDais(_player.position);
            _hall.Update(_room.activeSelf ? 0f : _hallReveal, glowUp, astral, _breathFill, onDais, _time, dt);

            if (_finaleT >= 0f)
            {
                _finaleT += dt;
                // Bloom: a soft swell and release over about four seconds (prototype bloomT), never a flash.
                _veil = Mathf.Sin(Mathf.Clamp01(_finaleT / 4f) * Mathf.PI) * 0.55f;
                if (_finaleT >= 4.2f && !_finaleDialogShown) ShowKeepsake();
            }
        }

        void UpdateRoomLook(float astral, Color hue)
        {
            if (!_room.activeSelf) return;
            float c = _session.ClearedFraction;
            bool clear = _session.Phase == MirrorPhase.Clear;
            float opening = clear ? MirrorApproach01() : 0f;

            var wall = Color.Lerp(WallColor, WallClearColor, c);
            foreach (var w in _walls) MirrorArt.Tint(w, wall, null, _block);
            float overlayA = c * 0.22f + astral * 0.12f + (clear ? Mathf.Sin(_time * 0.8f) * 0.05f + 0.05f : 0f);
            foreach (var o in _overlays) MirrorArt.Tint(o, new Color(hue.r, hue.g, hue.b, overlayA), null, _block);

            _mirror.ReflectionWanted = astral < 0.5f;
            _mirror.Tint = Color.Lerp(new Color(0.62f, 0.62f, 0.75f), hue, clear ? 0.25f + Mathf.Sin(_time * 1.5f) * 0.08f : 0f);
            _mirror.Glow = hue * (opening * (0.45f + Mathf.Sin(_time * 1.5f) * 0.06f));
            float g = clear ? (0.15f + opening * 0.5f + Mathf.Sin(_time * 1.5f) * 0.1f) : 0f; // brightens visibly as the mirror nears opening
            MirrorArt.Tint(_mirrorGlow, new Color(hue.r, hue.g, hue.b, g), null, _block);
            MirrorArt.Tint(_frameGlow, new Color(hue.r, hue.g, hue.b, clear ? 0.35f + Mathf.Sin(_time * 2f) * 0.12f : 0f), null, _block);

            foreach (var (t, ph) in _motes)
            {
                if (t == null) continue;
                var p = t.position;
                t.position = new Vector3(p.x, 2.55f + Mathf.Sin(_time * 0.7f + ph) * 0.12f, p.z);
            }
            if (_candle != null) _candle.localScale = Vector3.one * (0.26f + Mathf.Sin(_time * 13f) * 0.02f + Random.value * 0.02f);

            // The desk lamp breathes with you and warms as the room clears.
            _lamp.intensity = (Mathf.Lerp(1.6f, 2.3f, c) + _breathFill * 0.8f) * (1f - astral * 0.6f);
            _lamp.color = Color.Lerp(MirrorArt.Rgb(0xffb870), MirrorArt.Rgb(0xffe2b0), c);
            MirrorArt.Tint(_lampShade, new Color(1f, 0.85f, 0.63f, 0.75f + _breathFill * 0.2f), null, _block);
        }

        /// <summary>
        /// 0..1 how close the mirror is to opening, for the glass glow and the prompt (never a number on screen).
        /// Climbs over the last 25 points of Resonance below the gate, then the gate's own hold fills the rest.
        /// </summary>
        float MirrorApproach01()
        {
            var gate = Resonance != null ? Resonance.MirrorDeepGate : null;
            if (gate == null || gate.State == GateState.Open) return 1f;
            float r = Resonance.Model != null ? Resonance.Model.Resonance : 0f;
            float climb = Mathf.Clamp01((r - (gate.EntryResonance - 25f)) / 25f);
            return climb * 0.8f + gate.Progress * 0.2f;
        }

        void UpdateHud(float astral, bool mz, bool dialogOpen)
        {
            _hud.Hue = Hue;
            _hud.Veil = _veil;
            _hud.Labels.Clear();
            var cam = Camera.main;
            if (_room.activeSelf && cam != null)
            {
                foreach (var v in _views)
                {
                    var th = v.Thought;
                    if (th.IsPresent && (mz || astral > 0.3f))
                    {
                        float a = IsAstral ? astral * Mathf.Clamp01((6f - Vector3.Distance(cam.transform.position, v.Form.position)) / 3f) : 1f;
                        _hud.Labels.Add(new MirrorChamberHud.Label
                        {
                            World = v.Form.position + Vector3.up * 0.45f,
                            Text = "\"" + th.Thought.Text + "\"",
                            Alpha = dialogOpen ? 0f : a,
                            Focused = th.Index == _focus && th.State == ThoughtState.Heavy && mz,
                            Warm = th.State == ThoughtState.Met,
                        });
                    }
                    if (astral > 0.3f && th.State != ThoughtState.Gone)
                    {
                        float ea = astral * Mathf.Clamp01((5f - Vector3.Distance(cam.transform.position, v.Echo.position)) / 2.5f);
                        _hud.Labels.Add(new MirrorChamberHud.Label
                        {
                            World = v.Echo.position + Vector3.up * 0.35f,
                            Text = th.OriginSeen ? "where it began" : "a memory",
                            Alpha = dialogOpen ? 0f : ea,
                            Small = true,
                            Warm = th.OriginSeen,
                        });
                    }
                }
            }

            bool onDais = InHall && _session.Phase == MirrorPhase.Hall && MirrorHall.OnDais(_player.position);
            _hud.BreathVisible = !dialogOpen && (BreathingNow || _session.AnyMet || onDais);
            float cycle = BreathCycle;
            float phase = BreathingNow ? ((_time - _guideStart) % cycle) / cycle : 0f;
            _hud.Guide = BreathingNow ? 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f) : 0f;
            _hud.GuidePhase01 = BreathingNow ? phase : -1f;   // the turn dings follow this room's own guide
            _hud.Fill = _breathFill;
            _hud.Feedback = _feedback;
            _hud.BreathText = !BreathingNow ? "Hold B to breathe in as the ring grows"
                : phase < 0.5f ? "Breathe in  ·  hold B" : "Breathe out  ·  let go of B";
        }

        void UpdateInteraction(float astral, bool mz)
        {
            if (UI == null) return;
            if (!IsAstral)
            {
                if (InHall)
                {
                    if (_session.Phase == MirrorPhase.Finale)
                    {
                        // After "Stay here a while": the reflection can be asked again, so the hall never becomes a dead end.
                        bool again = _finaleDialogShown && !UI.IsOpen;
                        UI.Prompt(again ? "E  Listen to your reflection again" : null);
                        if (again && InputBridge.InteractPressed) ShowKeepsake();
                    }
                    else if (MirrorHall.OnDais(_player.position)) UI.Prompt(BreathingNow ? "Stay with the ring" : "Hold B and breathe here");
                    else UI.Prompt(_hallReveal > 0.8f ? "Walk toward the light" : null);
                    return;
                }
                bool anyHeavy = _session.Thoughts.Count > 0 && _session.Thoughts[Mathf.Clamp(_focus, 0, _session.Thoughts.Count - 1)].State == ThoughtState.Heavy;
                int heavyCount = 0;
                foreach (var th in _session.Thoughts) if (th.State == ThoughtState.Heavy) heavyCount++;

                if (mz && heavyCount > 0 && anyHeavy)
                {
                    var th = _session.Thoughts[_focus];
                    UI.Prompt("E  Meet \"" + th.Thought.Text + "\"" + (heavyCount > 1 ? "   ·   Tab  next" : ""));
                    if (InputBridge.NextPressed) NextFocus(keep: false);
                    if (InputBridge.InteractPressed) Meet(th);
                }
                else if (_session.AnyMet && !BreathingNow) UI.Prompt("Hold B to breathe in as the ring grows");
                else if (_session.Phase == MirrorPhase.Clear && mz)
                {
                    var gate = Resonance != null ? Resonance.MirrorDeepGate.State : GateState.Open;
                    if (_session.CanStepThrough(gate))
                    {
                        UI.Prompt("E  Step through the mirror");
                        if (InputBridge.InteractPressed) _session.StepThrough(gate);
                    }
                    else
                    {
                        float near = MirrorApproach01();
                        UI.Prompt(near < 0.35f ? "Breathe with the ring. The mirror brightens as you settle."
                            : near < 0.8f ? "The mirror is brightening. Keep breathing with the ring."
                            : "Almost. Stay with the ring.");
                    }
                }
                else if (_session.Phase == MirrorPhase.Clear) UI.Prompt("The mirror is waiting");
                else if (!mz && heavyCount > 0 && !_session.AnyMet) UI.Prompt(_time < 8f ? "Walk to the mirror on the far wall" : null);
                else UI.Prompt(null);
                return;
            }

            // Astral: look at a thought or its glowing root to see where it began.
            var cam = Camera.main;
            if (cam == null || InHall)
            {
                UI.Prompt(InHall ? "Space to return" : null);
                return;
            }
            ThoughtView best = null;
            float bestDot = 0.85f;
            foreach (var v in _views)
            {
                if (!v.Thought.IsPresent) continue;
                foreach (var t in new[] { v.Echo, v.Form })
                {
                    Vector3 to = t.position - cam.transform.position;
                    float d = to.magnitude, dot = Vector3.Dot(to / Mathf.Max(0.001f, d), cam.transform.forward);
                    if (d < 5f && dot > bestDot)
                    {
                        bestDot = dot;
                        best = v;
                    }
                }
            }
            if (best != null)
            {
                UI.Prompt("E  See where \"" + best.Thought.Thought.Text.TrimEnd('.') + "\" began");
                if (InputBridge.InteractPressed) ShowOrigin(best.Thought);
            }
            else UI.Prompt("Look at a thought, or sink (F) to its glowing root below the floor");
        }

        // ------------------------------------------------------------------ dialogue

        void Meet(ThoughtInstance th)
        {
            var answers = _session.AnswersFor(th);
            var options = new DialogueOverlay.Option[answers.Length];
            for (int i = 0; i < answers.Length; i++)
            {
                var a = answers[i];
                options[i] = new DialogueOverlay.Option(_session.LineFor(th, a), () => Answer(th, a));
            }
            UI.Open("A thought you carry", "\"" + th.Thought.Text + "\"" + (th.Mass > 1.2f ? " It feels heavier than before." : ""), options);
        }

        void Answer(ThoughtInstance th, ThoughtAnswer a)
        {
            if (!_session.Answer(th, a)) return;
            string after;
            switch (a)
            {
                case ThoughtAnswer.Agree:
                    after = "It settles heavier on your shoulders. The room dims.";
                    break;
                case ThoughtAnswer.PushAway:
                    after = "It drifts into a corner. Thoughts pushed away tend to drift back.";
                    break;
                case ThoughtAnswer.Informed:
                    after = "It turns toward the light. One slow breath will let it go. Hold B as the ring grows.";
                    break;
                default:
                    after = "It softens. Breathe with it: hold B as the ring grows, release as it shrinks.";
                    break;
            }
            UI.Toast(after, 4.5f);
            NextFocus(keep: true);
        }

        void ShowOrigin(ThoughtInstance th)
        {
            bool readable = Resonance == null || Resonance.ThreadInspectionGate.State == GateState.Open;
            if (!readable)
            {
                UI.Open("A memory", "It is hard to make out through your own static. Let it settle, or breathe with the light, and look again.",
                    new DialogueOverlay.Option("Keep looking.", null));
                return;
            }
            _session.SeeOrigin(th);
            Journey.JourneyDirector.SetFlag(Core.Journey.PassageText.Flags.MirrorOrigin);
            UI.Open("Where \"" + th.Thought.Text.TrimEnd('.') + "\" began", th.Origin.Memory,
                new DialogueOverlay.Option("Return to your body and answer it from here.", () => _astral.SetAstral(false)),
                new DialogueOverlay.Option("Keep looking.", null));
        }

        void ShowKeepsake()
        {
            _finaleDialogShown = true;
            int v = _session.Visit;
            string body = _session.Keepsake + (v >= 6
                ? " All seven colours are with you now."
                : " The " + _session.Hue.Name + " light will stay with the room. Next time it brings " + MirrorVisitPlan.HueFor(v + 1).Name + ".");
            var newVisit = new DialogueOverlay.Option("Return to the room (a new visit)", () =>
            {
                BeginVisit();
                UI.Toast(MirrorContent.IntroLine(_session.Visit), 4.5f);
            });
            var stay = new DialogueOverlay.Option("Stay here a while", null);
            Journey.JourneyDirector.SetFlag(Core.Journey.PassageText.Flags.MirrorLight);
            if (Journey.JourneyDirector.Active)
            {
                // In the journey, one visit to the light completes Mira's chapter. Further visits stay open as practice.
                UI.Open("Your reflection says", body,
                    new DialogueOverlay.Option("Carry this light with you. (Mira grows up; this closes Mira's chapter.)", Journey.JourneyDirector.CompleteStep),
                    newVisit, stay);
                return;
            }
            UI.Open("Your reflection says", body, newVisit, stay);
        }

        // ------------------------------------------------------------------ session events

        void OnThoughtReturned(ThoughtInstance th)
        {
            SoundHub.Play(SoundCue.ThoughtStirs);
            UI?.Toast("\"" + th.Thought.Text + "\" drifted back.", 2.6f);
        }

        void OnThoughtDissolving(ThoughtInstance th)
        {
            Burst(_views[th.Index].Form.position, Hue, 60);
            SoundHub.Play(SoundCue.Release);
            MirrorPracticeStore.Save();
        }

        void OnThoughtGone(ThoughtInstance th)
        {
            Burst(_views[th.Index].Form.position, Hue, 30);
            SoundHub.Play(SoundCue.Sparkle);
            AddMote(Hue);
        }

        void OnRoomCleared()
        {
            UI?.Toast("The room is quiet. Your reflection is clear now.", 4.5f);
            SoundHub.Play(SoundCue.Compassion);
        }

        void OnSteppedThrough()
        {
            UI?.Toast("The room folds away into light.", 4f);
            SoundHub.Play(SoundCue.Threshold);
            SoundHub.SetScene(gameObject.scene.name, MusicMood.Open, 0f);
            _hall.SetActive(true);
            _hallReveal = 0f;
        }

        void OnFinale()
        {
            MirrorPracticeStore.Save();
            SoundHub.Play(SoundCue.Release);
            _finaleT = 0f;
        }

        void OnAstralToggled(bool on)
        {
            if (on && !InHall && _session != null)
            {
                foreach (var th in _session.Thoughts)
                {
                    if (th.OriginSeen || th.State != ThoughtState.Heavy) continue;
                    UI?.Toast("Each thought has a thread running down to where it began. Sink (F) to follow one.", 4.2f);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ helpers

        void Burst(Vector3 at, Color c, int n)
        {
            var p = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = false };
            for (int k = 0; k < n; k++)
            {
                float th = Random.value * Mathf.PI * 2f, ph = Random.value * Mathf.PI, sp = 0.4f + Random.value * 1.2f;
                p.velocity = new Vector3(Mathf.Cos(th) * Mathf.Sin(ph) * sp, Mathf.Abs(Mathf.Cos(ph)) * sp + 0.4f, Mathf.Sin(th) * Mathf.Sin(ph) * sp);
                p.startColor = Color.Lerp(c, Color.white, Random.value * 0.4f);
                p.startSize = 0.16f;
                p.startLifetime = 1.6f + Random.value * 1.4f;
                _burst.Emit(p, 1);
            }
        }

        void Teleport(Vector3 pos, Quaternion rot)
        {
            var cc = _player.GetComponent<CharacterController>();
            cc.enabled = false;
            _player.SetPositionAndRotation(pos, rot);
            cc.enabled = true;
        }

        Renderer Surface(Transform parent, Vector3 center, Vector3 normal, Vector2 size, Color c, bool overlay)
        {
            var go = new GameObject(overlay ? "Overlay" : "Surface");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = MirrorArt.Grid;
            var r = go.AddComponent<MeshRenderer>();
            Vector3 up = Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up;
            go.transform.SetPositionAndRotation(center, Quaternion.LookRotation(-normal, up));
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            if (overlay)
            {
                r.sharedMaterial = MirrorArt.OrAdditive(additiveMaterial);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // Tile the flower of life about once per metre and a half.
                var tex = MirrorArt.FlowerOfLife;
                MirrorArt.Tint(r, c, tex, _block);
                _block.SetVector("_BaseMap_ST", new Vector4(size.x / 1.5f, size.y / 1.5f, 0f, 0f));
                r.SetPropertyBlock(_block);
            }
            else
            {
                r.sharedMaterial = MirrorArt.OrOpaque(greyboxMaterial);
                MirrorArt.Tint(r, c, null, _block);
            }
            return r;
        }

        void Collider(Transform parent, Vector3 center, Vector3 size)
        {
            var bc = new GameObject("Collider").AddComponent<BoxCollider>();
            bc.transform.SetParent(parent, false);
            bc.transform.position = center;
            bc.size = size;
        }

        GameObject Box(Transform parent, Color c, Vector3 size, Vector3 pos, bool solid = true, bool local = false)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (!solid) Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(parent, false);
            if (local) b.transform.localPosition = pos;
            else b.transform.position = pos;
            b.transform.localScale = size;
            Paint(b, c);
            return b;
        }

        /// <summary>Cylinder by radius and height (Unity's primitive is radius 0.5, height 2).</summary>
        GameObject Cyl(Transform parent, Color c, float radius, float height, Vector3 pos, bool solid = true, bool local = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            if (!solid) Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            if (local) g.transform.localPosition = pos;
            else g.transform.position = pos;
            g.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            Paint(g, c);
            return g;
        }

        Renderer GlowQuad(Transform parent, Vector3 pos, float size, Color c)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.position = pos;
            q.transform.localScale = Vector3.one * size;
            q.AddComponent<Billboard>();
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = MirrorArt.OrAdditive(additiveMaterial);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MirrorArt.Tint(r, c, MirrorArt.Glow, _block);
            return r;
        }

        void GlowQuadFacing(Transform parent, Vector3 pos, Vector3 normal, Vector2 size, Color c)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-normal));
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = MirrorArt.OrAdditive(additiveMaterial);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MirrorArt.Tint(r, c, Texture2D.whiteTexture, _block);
        }

        void Paint(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MirrorArt.OrOpaque(greyboxMaterial);
            MirrorArt.Tint(r, c, null, _block);
        }
    }
}
