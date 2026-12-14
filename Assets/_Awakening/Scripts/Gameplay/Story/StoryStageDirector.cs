using System.Collections.Generic;
using Awakening.Core;
using Awakening.Core.Journey;
using Awakening.Core.Story;
using Awakening.Gameplay.Beings;
using Awakening.Gameplay.HorizonSanctuary;
using Awakening.Gameplay.Journey;
using Awakening.Gameplay.MirrorChamber;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awakening.Gameplay.Story
{
    /// <summary>
    /// Plays one chapter of Lives 3 to 7 (<see cref="StoryChapters"/>) on a greybox set in the Stage scene.
    /// In a journey the chapter comes from <see cref="JourneyFlow.CurrentChapter"/>; opened on its own, a chooser lists them all.
    ///
    /// The engine-free <see cref="ChapterRunner"/> holds the order of steps; this class turns each step into the game's
    /// existing verbs: walk, speak (E), click out (Space), look into a knot (E while clicked out), breathe (hold B), choose.
    /// Harm is words only and never moves a story on; acts reach the meter with the spec's once-keys.
    ///
    /// Placed in the Stage scene by Awakening > Set Up Game Shell (so the Resonance system exists before sceneLoaded,
    /// and the soundscape, bindu-light and Sanctuary invitation install as in every other scene). If the scene is
    /// opened before that setup ran, it installs itself.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class StoryStageDirector : MonoBehaviour
    {
        const float TalkDistance = 3.6f, ReachDistance = 1.8f, LookDistance = 9f, GazeFocusSeconds = 0.8f, GazeCone = 0.985f, BodyGazeCone = 0.94f;

        [Header("Assigned by Awakening > Set Up Game Shell (falls back to ShellArt)")]
        [SerializeField] ResonanceTuningAsset tuning;
        [SerializeField] Material greyboxMaterial;
        [SerializeField] Material additiveMaterial;
        [Tooltip("Opened on its own: play this chapter id straight away (empty shows the chooser).")]
        [SerializeField] string standaloneChapter = "";

        ChapterScript _script;
        ChapterRunner _runner;
        AstralModeController _astral;
        MirrorChamberHud _hud;
        PlayerMotor _motor;
        CameraRig _rig;
        Transform _player, _stage;
        StageBuilder.Result _set;
        readonly Dictionary<string, Being> _beings = new Dictionary<string, Being>();
        readonly Dictionary<string, Knot> _knots = new Dictionary<string, Knot>();
        readonly Dictionary<string, int> _harmBy = new Dictionary<string, int>();
        readonly List<Vector3> _drifterHome = new List<Vector3>();
        Transform _marker, _lantern, _gazeLeft, _gazeRight;
        Renderer _lanternGlow, _gazeLeftGlow, _gazeRightGlow;
        float _t, _stepT, _lanternAlpha, _breathFill, _feedback, _lastHeldAt = -99f, _gazeL, _gazeR, _doneT = -1f;
        int _inspectTries;
        bool _standalone, _stepOpened, _gazeChosen, _completed;
        readonly Queue<(string line, float seconds)> _lines = new Queue<(string, float)>();
        System.Action _afterLines;
        float _lineUntil;

        static DialogueOverlay UI => DialogueOverlay.Instance;
        static ResonanceModel Model => ResonanceSystem.Instance != null ? ResonanceSystem.Instance.Model : null;
        bool IsAstral => _astral != null && _astral.IsAstral;
        /// <summary>A dialog or passage covers the screen.</summary>
        bool _gazeSeenLeft, _gazeSeenRight;
        bool DialogBusy => UI == null || UI.IsOpen || PassageOverlay.Covering;
        /// <summary>...or narration lines are still showing (steps that open by themselves wait for them).</summary>
        bool Busy => DialogBusy || _lines.Count > 0 || Time.unscaledTime < _lineUntil;

        // ------------------------------------------------------------------ install (fallback when the scene is still empty)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallForFirstScene() => Install(SceneManager.GetActiveScene());

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Install(scene);
        }

        static void Install(Scene scene)
        {
            if (scene.name == GameScenes.Stage && FindFirstObjectByType<StoryStageDirector>() == null)
                new GameObject("StoryStage", typeof(StoryStageDirector));
        }

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            var art = ShellArt.Get();
            if (art != null)
            {
                if (tuning == null) tuning = art.tuning;
                if (greyboxMaterial == null) greyboxMaterial = art.greybox;
                if (additiveMaterial == null) additiveMaterial = art.additive;
            }
            BuildCamera();
            EnsureSystems();

            var journey = JourneyDirector.Instance;
            _standalone = journey == null;
            var chapter = journey != null ? JourneyFlow.CurrentChapter(journey.Save) : null;
            var script = chapter != null ? StoryChapters.Get(chapter.Id) : StoryChapters.Get(standaloneChapter);
            if (script != null) Begin(script, journey != null ? JourneyFlow.AllFlags(journey.Save) : null);
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_script == null) ShowChooser();
        }

        void ShowChooser()
        {
            var options = new List<DialogueOverlay.Option>();
            foreach (var c in StoryChapters.All)
            {
                var pick = c;
                options.Add(new DialogueOverlay.Option(c.Title + "  (" + c.Id + ")", () => Begin(pick, null)));
            }
            UI?.Open("The Stage", "Lives three to seven play here. Pick a chapter to try on its own (no save).", options.ToArray());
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
            _hud = systems.AddComponent<MirrorChamberHud>();
            _astral.CanToggle = () => _player != null && (UI == null || !UI.IsOpen);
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
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 150f;
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            _rig = cam.GetComponent<CameraRig>();
            if (_rig == null) _rig = cam.gameObject.AddComponent<CameraRig>();
        }

        void Begin(ChapterScript script, IEnumerable<string> knownFlags)
        {
            _script = script;
            _stage = new GameObject("Set_" + script.Set).transform;
            _stage.SetParent(transform, false);
            _set = StageBuilder.Build(script.Set, _stage, greyboxMaterial, additiveMaterial);
            _rig.Camera.backgroundColor = _set.Sky;
            _rig.Camera.farClipPlane = Mathf.Max(150f, _set.FogEnd);   // the survey's market sits ~130 m out
            // The set's own palette for the Resonance feedback (fog colour and distance, sky). Without it the feedback
            // paints every set in the Marketplace's daylight beige: Lena's night observatory went white (Dec 13).
            var atmos = gameObject.AddComponent<AtmosphereProfile>();
            var grey = new Color(0.4f, 0.38f, 0.42f);
            atmos.Set(Color.Lerp(_set.FogColor, grey, 0.35f), _set.FogColor, Color.Lerp(_set.FogColor, new Color(0.12f, 0.14f, 0.3f), 0.6f),
                new Vector2(_set.FogEnd * 0.55f, _set.FogEnd));
            foreach (var d in _set.Drifters) _drifterHome.Add(d.position);

            SetSound(script.Set);
            BuildPlayer();
            foreach (var b in script.Beings) BuildBeing(b);
            BuildMarkerAndLantern();
            BuildThreads();

            _runner = new ChapterRunner(script, knownFlags);
            _runner.StepStarted += OnStepStarted;
            _runner.FlagSet += JourneyDirector.SetFlag;
            _runner.StepStarted += s => { if (s != null && s.Lantern) SoundHub.Play(SoundCue.Sparkle); };
            Queue(script.Title, 3.5f);
            OnStepStarted(_runner.Current);
        }

        void BuildPlayer()
        {
            var root = new GameObject("Player");
            root.transform.position = new Vector3(_script.PlayerX, 0f, _script.PlayerZ);
            var cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 1f, 0f);
            cc.height = 2f;
            cc.radius = _script.PlayerIsTree ? 1.3f : 0.35f;
            Transform visual;
            if (_script.PlayerIsTree)
            {
                visual = StageBuilder.Tree(root.transform, root.transform.position, 1f);
                BeingFactory.Spirit(root.transform, visual, new Color(0.6f, 1f, 0.7f), 61);
            }
            else visual = BeingFactory.Toy(root.transform, 3, greyboxMaterial, MirrorArt.Rgb(_script.PlayerColour), hat: false, isPlayer: true);
            root.AddComponent<Being>().Configure("player", "You", null, 0f);
            _player = root.transform;
            _motor = root.AddComponent<PlayerMotor>();
            _motor.Bind(_rig, visual);
            _motor.InputEnabled = !_script.PlayerIsTree;
            _astral.Bind(_motor, _rig);
            _rig.SetTarget(_player);
            if (_script.PlayerIsTree) _rig.Configure(13f, 4f, 2f, 55f, 0f, 14f);
            else _rig.Configure(6.5f, 1.5f, 5f, 60f, 0f, 16f);
            _rig.AstralBounds = _set.Area;
            _rig.SnapToTarget();
        }

        void BuildBeing(StageBeing b)
        {
            var root = new GameObject(b.Name);
            root.transform.position = new Vector3(b.X, 0f, b.Z);
            var toPlayer = new Vector3(_script.PlayerX - b.X, 0f, _script.PlayerZ - b.Z);
            if (toPlayer.sqrMagnitude > 0.01f) root.transform.rotation = Quaternion.LookRotation(toPlayer);
            var colour = MirrorArt.Rgb(b.Colour);
            float knotHeight = 1.35f;
            if (b.Kind == BeingKind.Voice)
            {
                // A voice in Echo Square: a floating light, no body.
                var glow = StageBuilder.Glow(root.transform, new Color(colour.r, colour.g, colour.b, 0.85f), new Vector3(0f, 2.2f, 0f), 1.1f);
                StageBuilder.Glow(glow.transform, new Color(1f, 1f, 1f, 0.5f), Vector3.zero, 0.35f);
                var anchor = new GameObject("Anchor").transform;
                anchor.SetParent(root.transform, false);
                anchor.localPosition = new Vector3(0f, 2.2f, 0f);
                root.AddComponent<Being>().SetAnchor(anchor);
                knotHeight = 2.2f;
            }
            else
            {
                int seed = 200 + _beings.Count * 7 + b.Id.Length;
                var visual = BeingFactory.Toy(root.transform, seed, greyboxMaterial, colour, hat: b.Hat);
                if (b.Kind == BeingKind.Child) { root.transform.localScale = Vector3.one * 0.68f; knotHeight = 1.35f; }
                if (b.Kind == BeingKind.Elder) visual.localRotation = Quaternion.Euler(6f, 0f, 0f);
                root.AddComponent<Being>();
            }
            var being = root.GetComponent<Being>();
            being.Configure(b.Id, b.Name, b.InnerState, b.Tension);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = Vector3.up;
            col.height = 2f;
            col.radius = 0.35f;
            _beings[b.Id] = being;
            if (b.HasKnot) _knots[b.Id] = MakeKnot(root.transform, KnotId(b.Id), b.KnotTitle ?? "Beneath the knot", b.KnotDistress, knotHeight);
        }

        void SetSound(StageSet set)
        {
            MusicMood mood; float bed;
            switch (set)
            {
                case StageSet.ObservatoryDome: mood = MusicMood.Night; bed = 0.12f; break;   // wind over the dome
                case StageSet.CouncilChamber: mood = MusicMood.Day; bed = 0.4f; break;       // a murmuring room
                case StageSet.CareRoom: mood = MusicMood.Tender; bed = 0.12f; break;         // a quiet room
                case StageSet.EchoSquare: mood = MusicMood.Night; bed = 1f; break;           // the city's chatter
                case StageSet.BanyanMarket: mood = MusicMood.Day; bed = 0.7f; break;         // the market below the leaves
                default: mood = MusicMood.Tender; bed = 0.3f; break;                         // the garden at dawn
            }
            SoundHub.SetScene(gameObject.scene.name, mood, bed);
        }

        string KnotId(string beingId) => "knot/" + _script.Id + "/" + beingId;

        Knot MakeKnot(Transform parent, string id, string title, string distress, float height)
        {
            var go = new GameObject("Knot");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, height / Mathf.Max(0.01f, parent.localScale.y), 0f);
            var knot = go.AddComponent<Knot>();
            knot.Configure(id, title, distress);
            KnotVisual.Attach(knot, null, additiveMaterial);
            return knot;
        }

        void BuildMarkerAndLantern()
        {
            _marker = new GameObject("Marker").transform;
            _marker.SetParent(transform, false);
            var disc = StageBuilder.Glow(_marker, new Color(1f, 0.85f, 0.55f, 0.75f), new Vector3(0f, 0.03f, 0f), 2.2f, face: false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            StageBuilder.Glow(_marker, new Color(1f, 0.85f, 0.55f, 0.5f), new Vector3(0f, 1.3f, 0f), 0.9f);
            _marker.gameObject.SetActive(false);

            // The Lantern: the future self, a small warm light at the shoulder when it matters (story arc).
            _lantern = new GameObject("Lantern").transform;
            _lantern.SetParent(transform, false);
            _lanternGlow = StageBuilder.Glow(_lantern, new Color(1f, 0.82f, 0.5f, 0f), Vector3.zero, 0.7f);
            _lantern.position = _player.position + Vector3.up * 2f;

            _gazeLeft = new GameObject("StoryOfChance").transform;
            _gazeRight = new GameObject("StoryOfConnection").transform;
            _gazeLeft.SetParent(transform, false);
            _gazeRight.SetParent(transform, false);
            _gazeLeftGlow = StageBuilder.Glow(_gazeLeft, Color.clear, Vector3.zero, 3f);
            _gazeRightGlow = StageBuilder.Glow(_gazeRight, Color.clear, Vector3.zero, 3f);
            _gazeLeft.gameObject.SetActive(false);
            _gazeRight.gameObject.SetActive(false);
        }

        void BuildThreads()
        {
            var field = new GameObject("SharedField").transform;
            field.SetParent(transform, false);
            field.position = new Vector3(0f, 12f, 0f);
            var web = new GameObject("ThreadWeb").AddComponent<ThreadWeb>();
            web.transform.SetParent(transform, false);
            web.Configure(SanctuaryArt.OrAdditive(additiveMaterial), field);
        }

        void OnEnable()
        {
            BreathInput.CycleCompleted += OnBreathCycle;
        }

        void OnDisable()
        {
            BreathInput.CycleCompleted -= OnBreathCycle;
            if (_astral != null) _astral.Toggled -= OnAstralToggled;
        }

        void OnAstralToggledHook()
        {
            _astral.Toggled -= OnAstralToggled;
            _astral.Toggled += OnAstralToggled;
        }

        void OnAstralToggled(bool on)
        {
            if (on) _runner?.AstralEntered();
        }

        // ------------------------------------------------------------------ steps

        void OnStepStarted(StoryStep step)
        {
            OnAstralToggledHook();
            _stepT = 0f;
            _stepOpened = false;
            _inspectTries = 0;
            _gazeL = _gazeR = 0f;
            _gazeChosen = false;
            if (step == null)
            {
                Finish();
                return;
            }
            if (!string.IsNullOrEmpty(step.Intro)) Queue(step.Intro, 5f);
            _marker.gameObject.SetActive(step.Kind == StepKind.Reach);
            if (step.Kind == StepKind.Reach) _marker.position = new Vector3(step.X, 0f, step.Z);
            if (_runner.Index > 0 && step.Kind == StepKind.Reach) SoundHub.Play(SoundCue.Sparkle);
            bool gaze = step.Kind == StepKind.Gaze;
            _gazeLeft.gameObject.SetActive(gaze);
            _gazeRight.gameObject.SetActive(gaze);
            if (gaze)
            {
                var basePos = _player.position;
                // Low enough to sit in the embodied camera's view (Mike, Dec 13: at 9 m up they were out of reach).
                _gazeLeft.position = basePos + new Vector3(-10f, 5f, 20f);
                _gazeRight.position = basePos + new Vector3(10f, 5f, 20f);
                _gazeSeenLeft = _gazeSeenRight = false;
                Queue("Turn to face each light to hear what it holds (right mouse button or right stick to look).", 6f);
            }
            if (step.Kind == StepKind.ClickOut && IsAstral) _runner.AstralEntered();
        }

        void Finish()
        {
            SoundHub.Play(SoundCue.Release);
            _marker.gameObject.SetActive(false);
            _doneT = 0f;
        }

        void OpenStep(StoryStep step)
        {
            _stepOpened = true;
            switch (step.Kind)
            {
                case StepKind.Narrate:
                    UI.Open(_script.Title, string.Join("\n\n", step.Lines), new DialogueOverlay.Option("Continue.", () => _runner.Narrated()));
                    break;
                case StepKind.Choose:
                    if (IsAstral) _astral.SetAstral(false);
                    OpenChoices(step, step.Title, step.Body);
                    break;
                case StepKind.Talk:
                    OpenChoices(step, step.Title, step.Body);
                    break;
            }
        }

        void OpenChoices(StoryStep step, string title, string body)
        {
            var options = new List<DialogueOverlay.Option>();
            foreach (var c in _runner.ChoicesFor(step))
            {
                var choice = c;
                options.Add(new DialogueOverlay.Option(choice.Text, () => OnChoice(step, choice)));
            }
            UI.Open(title, body, options.ToArray());
        }

        void OnChoice(StoryStep step, StoryChoice choice)
        {
            ApplyAct(step, choice);
            if (!string.IsNullOrEmpty(choice.Untangle) && _knots.TryGetValue(choice.Untangle, out var knot))
            {
                knot.Untangle();
                if (_beings.TryGetValue(choice.Untangle, out var untangled)) untangled.Tension = 0f;
            }
            if (choice.Tension != 0f && step.Target != null && _beings.TryGetValue(step.Target, out var speaker))
            {
                speaker.Tension = Mathf.Clamp01(speaker.Tension + choice.Tension);
                if (_knots.TryGetValue(step.Target, out var k)) k.Tightness = Mathf.Clamp(k.Tightness + choice.Tension * 2f, 0.55f, 1.6f);
            }

            void Done()
            {
                if (!string.IsNullOrEmpty(choice.After)) Queue(choice.After, 6f);
                _stepOpened = false;
                _runner.Chose(choice);
            }

            if (string.IsNullOrEmpty(choice.Reply)) Done();
            else UI.Open(step.Title ?? _script.Title, choice.Reply, new DialogueOverlay.Option("Continue.", Done));
        }

        void ApplyAct(StoryStep step, StoryChoice choice)
        {
            var model = Model;
            if (model == null) return;
            string key = _runner.OnceKeyFor(choice);
            string target = step.Target;
            switch (choice.Act)
            {
                case ResonanceAct.Neutral:
                    model.Apply(ResonanceAct.Neutral);
                    return;
                case ResonanceAct.InformedCompassion:
                    model.Apply(choice.Act, choice.Untangle != null ? KnotId(choice.Untangle) : key);
                    break;
                case ResonanceAct.Patient:
                case ResonanceAct.SelfCompassion:
                case ResonanceAct.InformedSelfCompassion:
                    model.Apply(choice.Act, key);
                    break;
                case ResonanceAct.Reactive:
                case ResonanceAct.Aggressive:
                    model.Apply(choice.Act);
                    return;
                case ResonanceAct.Harm:
                    if (model.Apply(ResonanceAct.Harm, key) && target != null) _harmBy[target] = model.LastHarmId;
                    return;
            }
            // A kind answer to someone this chapter's words wounded is the repair (spec: apology or restorative act).
            if (target != null && _harmBy.TryGetValue(target, out int harm))
            {
                model.Repair(harm);
                _harmBy.Remove(target);
            }
        }

        void OnBreathCycle(BreathQuality q)
        {
            if (_runner?.Current == null || _runner.Current.Kind != StepKind.Breathe || UI == null || UI.IsOpen) return;
            _feedback = q == BreathQuality.None ? -1f : 1f;
            _runner.Breathed();
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _t += dt;
            if (_runner == null || _player == null) return;
            _stepT += dt;
            UpdateLines();
            UpdateDrifters();
            UpdateLantern(dt);
            UpdateBreathHud(dt);
            if (WorldTime.Paused) return;

            if (_doneT >= 0f)
            {
                _doneT += dt;
                if (_doneT > 2.5f && !_completed && !Busy) Complete();
                return;
            }

            var step = _runner.Current;
            if (step == null) return;
            UI?.Prompt(DialogBusy ? null : step.Prompt);

            switch (step.Kind)
            {
                case StepKind.Reach:
                    if (!IsAstral && Flat(_player.position - _marker.position) < ReachDistance) _runner.Reached(step.Target);
                    break;
                case StepKind.Narrate:
                case StepKind.Choose:
                    if (!_stepOpened && !Busy && _stepT > 0.6f) OpenStep(step);
                    break;
                case StepKind.Talk:
                    if (!DialogBusy && !IsAstral && _beings.TryGetValue(step.Target, out var who) &&
                        Flat(_player.position - who.transform.position) < TalkDistance && InputBridge.InteractPressed)
                        OpenStep(step);
                    break;
                case StepKind.Gaze:
                    UpdateGaze(step, dt);
                    break;
            }
            UpdateInspection();
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        void UpdateInspection()
        {
            if (!IsAstral || UI == null || UI.IsOpen) return;
            var cam = _rig.Camera;
            foreach (var kv in _knots)
            {
                var knot = kv.Value;
                if (knot.Untangled) continue;
                Vector3 to = knot.transform.position - cam.transform.position;
                if (to.magnitude > LookDistance || Vector3.Dot(to.normalized, cam.transform.forward) < 0.85f) continue;
                string name = _beings.TryGetValue(kv.Key, out var b) ? b.DisplayName.Split(',')[0] : "them";
                UI.Prompt(_runner.IsInspected(kv.Key) ? "E  Look into " + name + "'s knot again" : "E  Look into the knot around " + name);
                if (InputBridge.InteractPressed) Inspect(kv.Key, knot);
                return;
            }
        }

        void Inspect(string beingId, Knot knot)
        {
            var system = ResonanceSystem.Instance;
            _inspectTries++;
            // The gate asks for a settled mind; after a second try the knot reads anyway, so nobody is stuck (greybox call).
            bool readable = system == null || system.ThreadInspectionGate.State == GateState.Open || _inspectTries >= 2;
            if (!readable)
            {
                UI.Open(knot.Title, "The knot is hard to read through your own static. Breathe with the light (hold B), then look again.",
                    new DialogueOverlay.Option("Keep looking.", null));
                return;
            }
            knot.Inspect();
            _runner.Inspected(beingId);
            UI.Open(knot.Title, knot.RootDistress,
                new DialogueOverlay.Option("Return to your body (and answer with this in mind).", () => _astral.SetAstral(false)),
                new DialogueOverlay.Option("Keep looking around.", null));
        }

        /// <summary>Clicked out, the screen centre must rest on the light. In the body the camera always aims at the
        /// player, so turning to face the light (yaw only, about 20 degrees) is enough.</summary>
        bool Resting(Transform cam, Vector3 light)
        {
            if (IsAstral) return Vector3.Dot((light - cam.position).normalized, cam.forward) > GazeCone;
            var to = light - _player.position;
            var fwd = cam.forward;
            to.y = 0f; fwd.y = 0f;
            return to.sqrMagnitude > 0.01f && fwd.sqrMagnitude > 0.01f && Vector3.Dot(to.normalized, fwd.normalized) > BodyGazeCone;
        }

        /// <summary>
        /// The two lights (Mike, Dec 13): looking at a light only shows what it means; nothing is chosen by looking.
        /// Once both have been seen, E while facing one asks to confirm. Clicked out, the screen centre must rest on
        /// the light; in the body, facing it is enough.
        /// </summary>
        void UpdateGaze(StoryStep step, float dt)
        {
            if (_gazeChosen) return;
            var cam = _rig.Camera.transform;
            float pulse = 0.85f + 0.15f * Mathf.Sin(_t * 1.6f);
            bool onLeft = Resting(cam, _gazeLeft.position), onRight = Resting(cam, _gazeRight.position);
            if (onLeft && onRight) onRight = false;
            _gazeL = Mathf.Clamp(_gazeL + (onLeft ? dt : -dt), 0f, GazeFocusSeconds);
            _gazeR = Mathf.Clamp(_gazeR + (onRight ? dt : -dt), 0f, GazeFocusSeconds);
            float l01 = _gazeL / GazeFocusSeconds, r01 = _gazeR / GazeFocusSeconds;
            SanctuaryArt.Paint(_gazeLeftGlow, MirrorArt.Rgb(step.Left.Colour, 0.55f + 0.45f * l01) * pulse);
            SanctuaryArt.Paint(_gazeRightGlow, MirrorArt.Rgb(step.Right.Colour, 0.55f + 0.45f * r01) * pulse);
            _gazeLeft.localScale = Vector3.one * (1f + 0.4f * l01);
            _gazeRight.localScale = Vector3.one * (1f + 0.4f * r01);
            if (DialogBusy) return;

            bool focusLeft = l01 >= 1f, focusRight = r01 >= 1f;
            if (focusLeft && !_gazeSeenLeft) { _gazeSeenLeft = true; SoundHub.Play(SoundCue.Sparkle); }
            if (focusRight && !_gazeSeenRight) { _gazeSeenRight = true; SoundHub.Play(SoundCue.Sparkle); }
            bool bothSeen = _gazeSeenLeft && _gazeSeenRight;

            if (focusLeft || focusRight)
            {
                bool right = focusRight;
                var option = right ? step.Right : step.Left;
                string next = bothSeen ? "E  Choose this story" : "Now turn to the other light, to the " + (right ? "left" : "right") + ".";
                UI?.Prompt(option.Title + ":  " + option.Summary + "\n" + next);
                if (bothSeen && InputBridge.InteractPressed)
                {
                    var other = right ? step.Left : step.Right;
                    UI.Open(option.Title, option.Summary + "\n\nThe other light: " + other.Title.ToLowerInvariant() + ".",
                        new DialogueOverlay.Option("Live in " + option.Title.ToLowerInvariant() + ".", () => ChooseGaze(step, right)),
                        new DialogueOverlay.Option("Keep looking.", null));
                }
            }
            else UI?.Prompt(bothSeen ? "Face the light you choose, then press E" : "Turn to face a light to hear what it holds");

            if (_stepT > 25f && !_gazeSeenLeft && !_gazeSeenRight && !Busy)
            {
                Queue("Two lights out over the market, one to each side. Turn to face one.", 5f);
                _stepT = 0f;
            }
        }

        void ChooseGaze(StoryStep step, bool right)
        {
            if (_gazeChosen) return;
            _gazeChosen = true;
            UI?.Prompt(null);
            SoundHub.Play(SoundCue.Threshold);
            var option = right ? step.Right : step.Left;
            (right ? _gazeLeft : _gazeRight).gameObject.SetActive(false);
            foreach (var line in option.Ending) Queue(line, 5f);
            // The game's only comment, the same for both (science path doc: the chance story is never mocked).
            Queue("Both stories fit what we know. You chose the one you'll live in.", 6f);
            _afterLines = () => _runner.Gazed(right);
        }

        void UpdateLantern(float dt)
        {
            bool on = _runner.Current != null && _runner.Current.Lantern;
            _lanternAlpha = Mathf.MoveTowards(_lanternAlpha, on ? 1f : 0f, dt * 0.5f);
            var target = _player.position + _rig.Camera.transform.right * 0.8f + Vector3.up * (_script.PlayerIsTree ? 5f : 2.1f + 0.1f * Mathf.Sin(_t * 1.3f));
            _lantern.position = Vector3.Lerp(_lantern.position, target, 1f - Mathf.Exp(-dt * 2f));
            SanctuaryArt.Paint(_lanternGlow, new Color(1f, 0.82f, 0.5f, 0.9f * _lanternAlpha));
        }

        void UpdateDrifters()
        {
            for (int i = 0; i < _set.Drifters.Count; i++)
            {
                float s = i * 1.7f;
                _set.Drifters[i].position = _drifterHome[i] + new Vector3(Mathf.Sin(_t * 0.3f + s) * 0.8f, Mathf.Sin(_t * 0.7f + s) * 0.3f, Mathf.Cos(_t * 0.25f + s) * 0.8f);
            }
        }

        void UpdateBreathHud(float dt)
        {
            var step = _runner.Current;
            bool breathing = step != null && step.Kind == StepKind.Breathe && !DialogBusy;
            bool held = InputBridge.BreathHeld && breathing;
            if (held) _lastHeldAt = _t;
            float cycle = Model != null ? Model.Tuning.BreathCycleSeconds : 6f;
            _breathFill = Mathf.Clamp01(_breathFill + (held ? 1f : -1f) * dt / (cycle * 0.5f));
            _feedback = Mathf.MoveTowards(_feedback, 0f, dt * 0.6f);
            _hud.BreathVisible = breathing;
            float phase = BreathInput.PacingPhase01;
            _hud.Guide = breathing ? 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f) : 0f;
            _hud.Fill = _breathFill;
            _hud.Feedback = _feedback;
            bool active = _t - _lastHeldAt < cycle * 1.5f;
            _hud.BreathText = !active ? "Hold B to breathe in as the ring grows"
                : phase < 0.5f ? "Breathe in  ·  hold B" : "Breathe out  ·  let go of B";
        }

        // ------------------------------------------------------------------ narration queue

        void Queue(string line, float seconds) => _lines.Enqueue((line, seconds));

        void UpdateLines()
        {
            if (Time.unscaledTime < _lineUntil || UI == null || UI.IsOpen) return;
            if (_lines.Count > 0)
            {
                var (line, seconds) = _lines.Dequeue();
                UI.Toast(line, seconds);
                _lineUntil = Time.unscaledTime + seconds;
                return;
            }
            if (_afterLines != null)
            {
                var a = _afterLines;
                _afterLines = null;
                a();
            }
        }

        // ------------------------------------------------------------------ end of chapter

        void Complete()
        {
            _completed = true;
            UI?.Prompt(null);
            if (!_standalone)
            {
                JourneyDirector.CompleteStep();
                return;
            }
            UI?.Open(_script.Title, "This chapter is complete. (Opened on its own: nothing is saved.)",
                new DialogueOverlay.Option("Play another chapter.", () => SceneManager.LoadScene(SceneManager.GetActiveScene().name)),
                new DialogueOverlay.Option("Stay here a while.", null));
        }
    }
}
