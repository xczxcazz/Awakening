using System.Collections.Generic;
using Awakening.Core;
using Awakening.Core.Sanctuary;
using Awakening.Gameplay.Beings;
using UnityEngine;
using UnityEngine.Rendering;

namespace Awakening.Gameplay.HorizonSanctuary
{
    /// <summary>
    /// Builds and runs the Horizon Sanctuary (GDD Scene 3) greybox at runtime, so the scene file stays one object and
    /// merge-friendly until real art lands: a calm shoreline at night under a nebula, a loved one waiting by the water,
    /// four shared memories that form as warm light when you walk to them together, a farewell when you are ready,
    /// and a small warm light (the Lantern, the future self) that walks you back.
    /// Rules live in Core (<see cref="SanctuarySession"/>); this class presents them and routes input.
    ///
    /// Hard rules honoured here: never gated (no meter check anywhere on this path); no physical violence; nothing
    /// distressing; no way into the water; leaving is always one hold away (Q / gamepad B) and always gentle.
    ///
    /// iGPU budget (UHD 620 floor): fog off, one directional moonlight with hard shadows, two per-vertex point lights
    /// (the loved one, the Lantern), Simple Lit sand, everything else unlit. Sky = one textured dome + one star mesh;
    /// sea = one textured quad + an additive glitter strip + two foam strips. About 60 draw calls with every memory shown.
    /// </summary>
    public sealed class HorizonSanctuaryDirector : MonoBehaviour
    {
        [Header("Materials (assigned by Awakening > Set Up Horizon Sanctuary)")]
        [SerializeField] Material sandMaterial;     // Simple Lit (M_Greybox)
        [SerializeField] Material glowMaterial;     // Unlit, alpha blended (M_AstralGlow)
        [SerializeField] Material skyMaterial;      // Unlit, opaque (M_SanctuarySky)
        [SerializeField] Material additiveMaterial; // Particles/Unlit, additive (M_SanctuaryAdditive)

        [Header("Tuning")]
        [SerializeField] ResonanceTuningAsset tuning;
        [SerializeField] SanctuaryTuning sanctuary = new SanctuaryTuning();
        [Tooltip("Which life's loved one to meet (1..7) when the scene is opened on its own. In a journey the current life decides.")]
        [SerializeField, Range(1, 7)] int life = 1;

        // Layout (metres). The sea is +z; the shore runs along x.
        static readonly Vector2[] EchoXZ = { new Vector2(-30f, -5f), new Vector2(-12f, -6f), new Vector2(8f, -5f), new Vector2(28f, -6f) };
        static readonly Vector2 FarewellXZ = new Vector2(46f, -3f);
        static readonly Vector2 PlayerStartXZ = new Vector2(-50f, -10f);
        static readonly Vector2 LovedOneStartXZ = new Vector2(-40f, -1.6f);
        static readonly Vector2 LanternStartXZ = new Vector2(-54f, -14f);
        static readonly Vector2 LanternAfterXZ = new Vector2(50f, -11f);
        static readonly Vector3 StarPoint = new Vector3(20f, 95f, 190f);
        const float MinX = -62f, MaxX = 62f, MinZ = -32f, WaterStopZ = 0.6f;

        Texture2D _disc, _nebula, _sea, _glitter, _foam;
        Transform _sky, _stars, _player, _lantern, _nightStar;
        Renderer _glitterR, _nightStarR, _lanternGlow;
        Renderer[] _foamR = new Renderer[2];
        Light _lanternLight;
        PlayerMotor _motor;
        CameraRig _rig;
        AstralModeController _astral;
        LovedOneView _lovedOne;
        readonly List<MemoryEchoView> _echoViews = new List<MemoryEchoView>();

        SanctuarySession _session;
        SanctuaryVisitContent _content;
        HoldGesture _leave;
        readonly Queue<(string text, float seconds)> _lines = new Queue<(string, float)>();
        float _lineFreeAt, _time, _starGlow;
        bool _lanternHintShown, _leaving;
        float _clickOutNoteAt;
        const float LanternHintAfterSeconds = 45f;
        const string AlreadyLightLine = "Here you are already light. There is nowhere further out to go.";
        Vector3 _lanternPos;
        MaterialPropertyBlock _block;
        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        static DialogueOverlay UI => DialogueOverlay.Instance;
        static ResonanceModel Model => ResonanceSystem.Instance != null ? ResonanceSystem.Instance.Model : null;
        bool IsAstral => _astral != null && _astral.IsAstral;

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            // In a journey, meet the loved one of the life being lived; opened on its own, the Inspector's choice.
            var journey = Journey.JourneyDirector.Instance;
            _content = SanctuaryContent.ForLife(journey != null ? journey.Save.life : life);
            _leave = new HoldGesture(sanctuary.leaveHoldSeconds);
            _disc = SanctuaryArt.SoftDisc();

            EnsureSystems();
            BuildLighting();
            BuildSky();
            BuildSea();
            BuildShore();
            BuildMotes();
            BuildLantern();
            BuildEchoes();
            BuildPlayer();
            BuildCamera();
            _motor.Bind(_rig, _player.GetChild(0));
            _astral.Bind(_motor, _rig);
            // The shore is already an astral place (Mike, Dec 15): no clicking out here. The player walks it as light.
            _astral.CanToggle = () => false;
            _lovedOne = LovedOneView.Create(transform, _content.LovedOne, SanctuaryArt.OnGround(LovedOneStartXZ.x, LovedOneStartXZ.y),
                SanctuaryArt.OrAlpha(glowMaterial), SanctuaryArt.OrAdditive(additiveMaterial), _disc);
            _lovedOne.Bind(_player);

            // Threads rise from every being toward the bright point over the sea.
            var field = new GameObject("SharedField").transform;
            field.SetParent(transform, false);
            field.position = new Vector3(0f, 30f, 60f);
            var web = new GameObject("ThreadWeb").AddComponent<ThreadWeb>();
            web.transform.SetParent(transform, false);
            web.Configure(SanctuaryArt.OrAlpha(glowMaterial), field);
            web.AlwaysVisible = true;
        }

        /// <summary>After the portal hands over the carried life (scene-loaded runs between Awake and Start).</summary>
        void Start()
        {
            var echoes = new GroundPoint[EchoXZ.Length];
            for (int i = 0; i < echoes.Length; i++) echoes[i] = new GroundPoint(EchoXZ[i].x, EchoXZ[i].y);
            var model = Model;
            _session = new SanctuarySession(_content, sanctuary, echoes, new GroundPoint(FarewellXZ.x, FarewellXZ.y),
                SanctuaryPortal.MemoryFor(model), model);
            _session.Met += OnMet;
            _session.EchoStarted += i => SanctuaryEvents.RaiseEchoStarted(_content.Echoes[i].Id);
            _session.EchoLine += (i, line) => Say(line, 6f);
            _session.EchoKept += OnEchoKept;
            _session.FarewellSaid += OnFarewellSaid;

            if (_session.Memory.FarewellSaid) _starGlow = 1f;

            if (!_session.Memory.ContentNoteSeen && UI != null)
            {
                _session.Memory.ContentNoteSeen = true;
                UI.Open("The Horizon Sanctuary", _content.ContentNote,
                    new DialogueOverlay.Option("Walk down to the water.", () => Say(_content.ArrivalHint, 5f)));
            }
            else
            {
                Say(_session.IsRevisit ? _content.RevisitGreeting[0] : _content.ArrivalHint, 5f);
            }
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
            systems.AddComponent<AstralLabels>();
            systems.AddComponent<PauseMenu>();
        }

        void BuildLighting()
        {
            // Fog off: it would grey the sky dome, and the Sanctuary keeps its view open whatever the meter says.
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.3f, 0.5f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.24f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.1f, 0.16f);

            var moon = FindFirstObjectByType<Light>();
            if (moon == null || moon.type != LightType.Directional)
            {
                moon = new GameObject("Moonlight").AddComponent<Light>();
                moon.type = LightType.Directional;
            }
            moon.name = "Moonlight";
            moon.color = new Color(0.72f, 0.74f, 1f);
            moon.intensity = 0.55f;
            moon.shadows = LightShadows.Hard;
            moon.transform.rotation = Quaternion.Euler(35f, 200f, 0f); // from over the sea, low
        }

        void BuildSky()
        {
            _sky = new GameObject("Sky").transform;
            _sky.SetParent(transform, false);
            _nebula = SanctuaryArt.Nebula();
            var dome = new GameObject("NebulaDome");
            dome.transform.SetParent(_sky, false);
            dome.AddComponent<MeshFilter>().sharedMesh = SanctuaryArt.SkyDome(300f);
            var r = dome.AddComponent<MeshRenderer>();
            r.sharedMaterial = SanctuaryArt.OrUnlit(skyMaterial);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            SanctuaryArt.Paint(r, Color.white, _nebula);

            _stars = new GameObject("Stars").transform;
            _stars.SetParent(_sky, false);
            _stars.gameObject.AddComponent<MeshFilter>().sharedMesh = SanctuaryArt.Stars(600, 280f);
            var sr = _stars.gameObject.AddComponent<MeshRenderer>();
            sr.sharedMaterial = SanctuaryArt.OrAdditive(additiveMaterial);
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
            SanctuaryArt.Paint(sr, Color.white, _disc);

            // The loved one's star, brightening after the farewell.
            _nightStarR = SanctuaryArt.GlowQuad(_sky, SanctuaryArt.OrAdditive(additiveMaterial), _disc, new Color(1f, 0.9f, 0.75f, 0f), StarPoint.normalized * 270f, 9f);
            _nightStar = _nightStarR.transform;
            _nightStar.gameObject.AddComponent<FaceCamera>();
        }

        void BuildSea()
        {
            _sea = SanctuaryArt.SeaGradient();
            var sea = new GameObject("Sea");
            sea.transform.SetParent(transform, false);
            sea.transform.position = new Vector3(0f, 0f, 150f);
            sea.AddComponent<MeshFilter>().sharedMesh = SanctuaryArt.FlatQuad(700f, 300f, "Sea");
            var r = sea.AddComponent<MeshRenderer>();
            r.sharedMaterial = SanctuaryArt.OrUnlit(skyMaterial);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            SanctuaryArt.Paint(r, Color.white, _sea);

            var add = SanctuaryArt.OrAdditive(additiveMaterial);
            _glitter = SanctuaryArt.Glitter();
            var path = new GameObject("LightPath");
            path.transform.SetParent(transform, false);
            path.transform.position = new Vector3(0f, 0.03f, 140f);
            path.AddComponent<MeshFilter>().sharedMesh = SanctuaryArt.FlatQuad(26f, 276f, "LightPath");
            _glitterR = path.AddComponent<MeshRenderer>();
            _glitterR.sharedMaterial = add;
            _glitterR.shadowCastingMode = ShadowCastingMode.Off;
            _glitterR.receiveShadows = false;
            SanctuaryArt.Paint(_glitterR, new Color(1f, 0.85f, 0.65f, 0.6f), _glitter);

            _foam = SanctuaryArt.Foam();
            for (int i = 0; i < 2; i++)
            {
                var f = new GameObject("Foam" + i);
                f.transform.SetParent(transform, false);
                f.AddComponent<MeshFilter>().sharedMesh = SanctuaryArt.FlatQuad(150f, 1.3f, "Foam");
                _foamR[i] = f.AddComponent<MeshRenderer>();
                _foamR[i].sharedMaterial = add;
                _foamR[i].shadowCastingMode = ShadowCastingMode.Off;
                _foamR[i].receiveShadows = false;
                SanctuaryArt.Paint(_foamR[i], new Color(0.85f, 0.9f, 1f, 0.3f), _foam);
            }
        }

        void BuildShore()
        {
            var beach = new GameObject("Shore");
            beach.transform.SetParent(transform, false);
            var mesh = SanctuaryArt.Beach(-80f, 80f, -60f, 14f, 1f);
            beach.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = beach.AddComponent<MeshRenderer>();
            r.sharedMaterial = SanctuaryArt.OrLit(sandMaterial);
            r.shadowCastingMode = ShadowCastingMode.Off;
            SanctuaryArt.Paint(r, SanctuaryArt.Sand);
            beach.AddComponent<MeshCollider>().sharedMesh = mesh;

            // Soft invisible edges. The water's edge stops you with your feet in the foam; there is no way into the sea.
            Wall("WaterEdge", new Vector3(0f, 1f, WaterStopZ + 0.5f), new Vector3(200f, 6f, 1f));
            Wall("WestEnd", new Vector3(MinX - 0.5f, 2f, -15f), new Vector3(1f, 10f, 80f));
            Wall("EastEnd", new Vector3(MaxX + 0.5f, 2f, -15f), new Vector3(1f, 10f, 80f));
            Wall("Dunes", new Vector3(0f, 3f, MinZ - 0.5f), new Vector3(200f, 10f, 1f));

            // Driftwood bench where the farewell is said.
            var bench = new GameObject("Bench").transform;
            bench.SetParent(transform, false);
            bench.position = SanctuaryArt.OnGround(FarewellXZ.x, FarewellXZ.y - 2.2f);
            var wood = SanctuaryArt.OrLit(sandMaterial);
            var woodColor = new Color(0.5f, 0.42f, 0.4f);
            SanctuaryArt.Primitive(PrimitiveType.Cube, bench, wood, woodColor, new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.12f, 0.5f), keepCollider: true);
            SanctuaryArt.Primitive(PrimitiveType.Cube, bench, wood, woodColor, new Vector3(-1f, 0.2f, 0f), new Vector3(0.2f, 0.4f, 0.4f));
            SanctuaryArt.Primitive(PrimitiveType.Cube, bench, wood, woodColor, new Vector3(1f, 0.2f, 0f), new Vector3(0.2f, 0.4f, 0.4f));

            // A few smooth stones along the shore for scale.
            var rnd = new System.Random(4);
            var stones = new GameObject("Stones").transform;
            stones.SetParent(transform, false);
            for (int i = 0; i < 14; i++)
            {
                float x = Mathf.Lerp(MinX + 4f, MaxX - 4f, (float)rnd.NextDouble());
                float z = Mathf.Lerp(-20f, -8f, (float)rnd.NextDouble());
                float s = Mathf.Lerp(0.3f, 0.9f, (float)rnd.NextDouble());
                var st = SanctuaryArt.Primitive(PrimitiveType.Sphere, stones, wood, new Color(0.45f, 0.42f, 0.5f),
                    SanctuaryArt.OnGround(x, z), new Vector3(s * 1.4f, s * 0.6f, s));
                st.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            }
        }

        void Wall(string name, Vector3 centre, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = centre;
            go.AddComponent<BoxCollider>().size = size;
        }

        void BuildMotes()
        {
            // Slow warm motes drifting up off the sand. 80 particles at most, additive, no lights, no collisions.
            var go = new GameObject("Motes");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 0.6f, -8f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new Color(1f, 0.85f, 0.6f, 0.8f);
            main.maxParticles = 80;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.004f;
            var emission = ps.emission;
            emission.rateOverTime = 6f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(120f, 0.5f, 18f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.15f;
            noise.frequency = 0.2f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = SanctuaryArt.OrAdditive(additiveMaterial);
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            SanctuaryArt.Paint(pr, Color.white, _disc);
            ps.Play();
        }

        void BuildLantern()
        {
            // The Lantern: the future self, the warm light that helped every earlier life (story arc). Here it marks the way back.
            _lantern = new GameObject("Lantern").transform;
            _lantern.SetParent(transform, false);
            _lanternPos = SanctuaryArt.OnGround(LanternStartXZ.x, LanternStartXZ.y) + Vector3.up * 1.4f;
            _lantern.position = _lanternPos;
            _lanternGlow = SanctuaryArt.GlowQuad(_lantern, SanctuaryArt.OrAdditive(additiveMaterial), _disc, new Color(1f, 0.85f, 0.6f, 0.9f), Vector3.zero, 0.8f);
            _lanternGlow.gameObject.AddComponent<FaceCamera>();
            var halo = SanctuaryArt.GlowQuad(_lantern, SanctuaryArt.OrAdditive(additiveMaterial), _disc, new Color(1f, 0.8f, 0.55f, 0.25f), Vector3.zero, 2.6f);
            halo.gameObject.AddComponent<FaceCamera>();
            _lanternLight = new GameObject("LanternLight").AddComponent<Light>();
            _lanternLight.transform.SetParent(_lantern, false);
            _lanternLight.type = LightType.Point;
            _lanternLight.color = new Color(1f, 0.82f, 0.6f);
            _lanternLight.range = 5f;
            _lanternLight.intensity = 0.9f;
            _lanternLight.shadows = LightShadows.None;
        }

        void BuildEchoes()
        {
            var root = new GameObject("Memories").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < _content.Echoes.Length && i < EchoXZ.Length; i++)
                _echoViews.Add(MemoryEchoView.Create(root, _content.Echoes[i], SanctuaryArt.OnGround(EchoXZ[i].x, EchoXZ[i].y),
                    SanctuaryArt.OrAlpha(glowMaterial), SanctuaryArt.OrAdditive(additiveMaterial), _disc));
        }

        void BuildPlayer()
        {
            var root = new GameObject("Player");
            root.transform.position = SanctuaryArt.OnGround(PlayerStartXZ.x, PlayerStartXZ.y) + Vector3.up * 0.1f;
            root.transform.rotation = Quaternion.LookRotation(new Vector3(1f, 0f, 0.6f));
            var cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f);
            cc.height = 2f;
            cc.radius = 0.35f;
            BeingFactory.Toy(root.transform, 1, SanctuaryArt.OrLit(sandMaterial), new Color(0.16f, 0.62f, 0.56f), hat: false, isPlayer: true, phone: false);
            // Here the player is their light form, as the loved one is (the body stays folded into the heart point).
            root.GetComponent<LightForm>().AlwaysAstral = true;
            root.AddComponent<Being>().Configure("player", "You", null, 0f);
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
            cam.backgroundColor = SanctuaryArt.Zenith;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 400f;
            cam.fieldOfView = 60f;
            cam.transform.position = _player.position + new Vector3(-6f, 3.5f, -3f);
            _rig = cam.GetComponent<CameraRig>();
            if (_rig == null) _rig = cam.gameObject.AddComponent<CameraRig>();
            _rig.SetTarget(_player);
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (_session == null || WorldTime.Paused) return;
            float dt = Time.deltaTime, realDt = Time.unscaledDeltaTime;
            _time += realDt;
            bool dialog = UI != null && UI.IsOpen;
            if (_motor != null) _motor.InputEnabled = !dialog && !_leaving;

            // Leaving is always one hold away, even mid-dialogue.
            if (!_leaving && _leave.Update(SanctuaryInput.LeaveHeld, realDt)) Leave();

            var model = Model;
            bool breathing = model != null && model.Breathing && !IsAstral;
            var player = new GroundPoint(_player.position.x, _player.position.z);
            _session.Tick(dt, player, _lovedOne.Ground, breathing);
            _lovedOne.Step(_session.Intent, _session.CompanionTarget, _session.CompanionSpeed, dt);

            float forming = 0f;
            for (int i = 0; i < _echoViews.Count; i++)
            {
                bool kept = _session.IsKept(i);
                _echoViews[i].Show(_session.Bloom(i), kept, _session.TargetEcho == i, dt);
                if (i == _session.ActiveEcho) forming = _session.Bloom(i);
            }
            SanctuaryEvents.Forming01 = forming;

            // Click-out is off here, so a press gets a gentle word instead of nothing.
            if (InputBridge.ClickOutPressed && !dialog && !_leaving && _time >= _clickOutNoteAt)
            {
                _clickOutNoteAt = _time + 8f;
                UI?.Toast(AlreadyLightLine, 4f);
            }

            // The Lantern used to be found by clicking out; now it is mentioned once the visit has settled.
            if (!_lanternHintShown && _time > LanternHintAfterSeconds && !dialog)
            {
                _lanternHintShown = true;
                Say(_content.LanternHint, 6f);
            }

            HandleInteract(player, dialog);
            ShowLines();
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            // Sky and sea follow the camera so the horizon never comes closer.
            Vector3 c = cam.transform.position;
            _sky.position = c;
            _stars.localRotation = Quaternion.Euler(0f, _time * 0.25f, 0f);
            var glitterPos = _glitterR.transform.position;
            _glitterR.transform.position = new Vector3(c.x, glitterPos.y, glitterPos.z);

            // Light path shimmer: scroll the glitter toward the shore.
            _glitterR.GetPropertyBlock(_block);
            _block.SetVector(BaseMapSt, new Vector4(1f, 6f, 0f, -_time * 0.05f));
            _glitterR.SetPropertyBlock(_block);

            // Two foam lines washing in and out, out of phase. Slow (about 8 s a wave), never flashing.
            for (int i = 0; i < 2; i++)
            {
                float phase = _time * 0.75f + i * Mathf.PI;
                float wash = Mathf.Sin(phase) * 0.5f + 0.5f;
                _foamR[i].transform.position = new Vector3(c.x, 0.04f + wash * 0.02f, Mathf.Lerp(2.6f, 0.4f, wash) + i * 0.8f);
                _foamR[i].GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", new Color(0.85f, 0.9f, 1f, 0.12f + 0.25f * wash));
                _block.SetVector(BaseMapSt, new Vector4(6f, 1f, c.x / 150f * 6f + i * 0.37f, 0f));
                _foamR[i].SetPropertyBlock(_block);
            }

            // The Lantern bobs gently and brightens while clicked out.
            const float astral = 1f;   // the shore is astral: the Lantern is always at its clicked-out brightness
            _lantern.position = Vector3.Lerp(_lantern.position, _lanternPos + Vector3.up * Mathf.Sin(_time * 1.3f) * 0.12f, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 0.6f));
            _lanternLight.intensity = 0.9f + astral * 0.8f;
            _lanternGlow.transform.localScale = Vector3.one * (0.8f + astral * 0.5f);

            // The loved one's star.
            SanctuaryArt.Paint(_nightStarR, new Color(1f, 0.9f, 0.75f, _starGlow * (0.85f + 0.15f * Mathf.Sin(_time * 0.6f))));
            if (_lovedOne.Risen) _starGlow = Mathf.MoveTowards(_starGlow, 1f, Time.unscaledDeltaTime * 0.3f);
        }

        void HandleInteract(GroundPoint player, bool dialog)
        {
            if (UI == null || dialog || _leaving || IsAstral)
            {
                UI?.Prompt(null);
                return;
            }
            float toLovedOne = GroundPoint.Distance(player, _lovedOne.Ground);
            float toLantern = Vector2.Distance(new Vector2(_player.position.x, _player.position.z), new Vector2(_lanternPos.x, _lanternPos.z));
            bool nearLovedOne = _session.Phase == SanctuaryPhase.Together && toLovedOne <= 3f;
            bool nearLantern = toLantern <= 2.8f;

            if (nearLovedOne) UI.Prompt("E: be with " + _content.LovedOne.Name);
            else if (nearLantern) UI.Prompt("E: go back");
            else UI.Prompt(_leave.Progress01 > 0f ? "Leaving..." : null);

            if (!InputBridge.InteractPressed) return;
            if (nearLovedOne) OpenCompanionMenu();
            else if (nearLantern)
                UI.Open("The little light", "It will walk you back. You can return to this shore whenever you like.",
                    new DialogueOverlay.Option("Go back now.", Leave),
                    new DialogueOverlay.Option("Stay a while longer.", null));
        }

        void OpenCompanionMenu()
        {
            var name = _content.LovedOne.Name;
            UI.Open(name, _session.AllKept ? "The shore is quiet. " + name + " is right here." : name + " waits beside you.",
                new DialogueOverlay.Option("Walk on together.", null),
                new DialogueOverlay.Option("Sit together a while.", SitTogether),
                new DialogueOverlay.Option("Say goodbye, when you're ready.", OpenFarewell));
        }

        void SitTogether()
        {
            _session.SitTogether(new GroundPoint(_player.position.x, _player.position.z));
            Say(_content.SitLine, 6f);
        }

        void OpenFarewell()
        {
            if (!_session.OpenFarewell()) return;
            var choices = _content.FarewellChoices;
            var options = new DialogueOverlay.Option[choices.Length + 1];
            for (int i = 0; i < choices.Length; i++)
            {
                int k = i;
                options[i] = new DialogueOverlay.Option(choices[i].Text, () => _session.SayFarewell(k));
            }
            options[choices.Length] = new DialogueOverlay.Option("(Not yet. Walk a little more.)", _session.NotYet);
            UI.Open(_content.LovedOne.Name, _content.FarewellPrompt, options);
        }

        // ------------------------------------------------------------------ session events

        void OnMet()
        {
            SanctuaryEvents.RaiseMet();
            var lines = _session.IsRevisit ? _content.RevisitGreeting : _content.Greeting;
            foreach (var line in lines) Say(line, 5f);
        }

        void OnEchoKept(int i)
        {
            var echo = _content.Echoes[i];
            SanctuaryEvents.RaiseEchoKept(echo.Id);
            Say(echo.Title + ". " + echo.Keepsake, 6f);
        }

        void OnFarewellSaid(string reply)
        {
            SanctuaryEvents.RaiseFarewell();
            Say(reply, 7f);
            foreach (var line in _content.FarewellRise) Say(line, 6f);
            Say(_content.AfterFarewellHint, 6f);
            _lovedOne.BeginRise(StarPoint.normalized * 270f + Camera.main.transform.position, sanctuary.farewellRiseSeconds);
            _lanternPos = SanctuaryArt.OnGround(LanternAfterXZ.x, LanternAfterXZ.y) + Vector3.up * 1.4f;
        }

        void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            UI?.Close();
            UI?.Prompt(null);
            SanctuaryPortal.Leave(sanctuary.fadeSeconds, _content.LeavingLine);
        }

        // ------------------------------------------------------------------ gentle text

        /// <summary>Queue a line; lines show one at a time so nothing is missed.</summary>
        void Say(string text, float seconds)
        {
            if (!string.IsNullOrEmpty(text)) _lines.Enqueue((text, seconds));
        }

        void ShowLines()
        {
            if (UI == null || _lines.Count == 0 || Time.unscaledTime < _lineFreeAt) return;
            var (text, seconds) = _lines.Dequeue();
            UI.Toast(text, seconds);
            _lineFreeAt = Time.unscaledTime + seconds + 0.4f;
        }

        GUIStyle _hintStyle;

        /// <summary>A faint, constant reminder of the way out, so nobody ever feels stuck here.</summary>
        void OnGUI()
        {
            if (_leaving || WorldTime.Paused || Event.current.type != EventType.Repaint) return;
            _hintStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.LowerLeft };
            var prev = GUI.color;
            float hold = _leave != null ? _leave.Progress01 : 0f;
            GUI.color = new Color(1f, 0.92f, 0.8f, 0.45f + 0.5f * hold);
            GUI.Label(new Rect(28f, Screen.height - 40f, 420f, 24f), hold > 0f ? "Going back..." : "Hold Q to go back whenever you like", _hintStyle);
            GUI.color = prev;
        }

        void OnDestroy()
        {
            SanctuaryEvents.Forming01 = 0f;
            foreach (var t in new Texture[] { _disc, _nebula, _sea, _glitter, _foam })
                if (t != null) Destroy(t);
        }
    }
}
