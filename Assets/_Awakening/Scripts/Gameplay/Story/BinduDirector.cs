using System.Collections.Generic;
using Awakening.Core;
using Awakening.Core.Journey;
using Awakening.Core.Yantra;
using Awakening.Gameplay.HorizonSanctuary;
using Awakening.Gameplay.Journey;
using Awakening.Gameplay.MirrorChamber;
using Awakening.Gameplay.Yantra;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awakening.Gameplay.Story
{
    /// <summary>
    /// The Bindu Singularity (GDD Scene 4), after the seventh life. A great yantra hangs in the dark with the bindu,
    /// a point of white light with a warm gold edge, at its centre. Seven lights, one for each life and its chakra,
    /// lead toward it. Each breath (hold B) lights the next and draws awareness closer, until it rests in the bindu.
    /// Then the journey shows the Lantern reveal.
    ///
    /// After the ending (JourneyStep.Complete) Continue opens this scene for free practice: everything is lit and
    /// nothing ends; Esc opens the menu. No numbers, no gate: the Bindu is reached by breathing, never by score.
    /// Budget: one mesh for the yantra (exact Sri Yantra, YantraMotif), a few dozen additive quads, no lights needed.
    /// </summary>
    public sealed class BinduDirector : MonoBehaviour
    {
        const float StartZ = -46f, EndZ = -3.5f, YantraRadius = 6f;

        [Header("Assigned by Awakening > Set Up Game Shell (falls back to ShellArt)")]
        [SerializeField] ResonanceTuningAsset tuning;
        [SerializeField] Material additiveMaterial;

        static readonly Color[] ChakraColours =
        {
            new Color(1f, 0.32f, 0.26f), new Color(1f, 0.58f, 0.24f), new Color(1f, 0.86f, 0.3f), new Color(0.42f, 0.9f, 0.5f),
            new Color(0.36f, 0.62f, 1f), new Color(0.52f, 0.42f, 1f), new Color(0.92f, 0.82f, 1f),
        };

        Camera _cam;
        MirrorChamberHud _hud;
        YantraMotif _yantra;
        Transform _bindu;
        Renderer _core, _edge;
        readonly List<Renderer> _lifeLights = new List<Renderer>();
        readonly List<Vector3> _lifePositions = new List<Vector3>();
        readonly Queue<(string, float)> _lines = new Queue<(string, float)>();
        float _t, _lineUntil, _camZ, _breathFill, _feedback, _veil, _endT = -1f, _lastHeldAt = -99f;
        int _lit;
        bool _free, _completed;
        Material _add;

        static DialogueOverlay UI => DialogueOverlay.Instance;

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
            if (scene.name == GameScenes.BinduSingularity && FindFirstObjectByType<BinduDirector>() == null)
                new GameObject("Bindu", typeof(BinduDirector));
        }

        // ------------------------------------------------------------------ build

        void Awake()
        {
            var art = ShellArt.Get();
            if (art != null)
            {
                if (tuning == null) tuning = art.tuning;
                if (additiveMaterial == null) additiveMaterial = art.additive;
            }
            _add = SanctuaryArt.OrAdditive(additiveMaterial);

            var j = JourneyDirector.Instance;
            _free = j != null && j.Save.step == JourneyStep.Complete;

            SetUpCamera();
            SoundHub.SetScene(gameObject.scene.name, MusicMood.Open, 0f);
            EnsureSystems();
            Build();
            _lit = _free ? ChakraColours.Length : 0;
            _camZ = _free ? -16f : StartZ;
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_free)
            {
                Queue("The Bindu. Rest here as long as you like.", 5f);
                Queue("Hold B to breathe with the light. Esc opens the menu.", 6f);
            }
            else
            {
                Queue("Beyond the shore, beyond every life, one point of light.", 5f);
                Queue("Each breath draws you closer. Hold B to breathe in as the ring grows, let go to breathe out.", 7f);
            }
        }

        void OnEnable() => BreathInput.CycleCompleted += OnBreathCycle;
        void OnDisable() => BreathInput.CycleCompleted -= OnBreathCycle;

        void SetUpCamera()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                _cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.02f, 0.02f, 0.06f);
            _cam.fieldOfView = 55f;
            _cam.nearClipPlane = 0.05f;
            _cam.farClipPlane = 200f;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.2f, 0.25f);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
            // Keep the Resonance feedback from repainting the dark with the Marketplace's daylight fog colour.
            var night = _cam.backgroundColor;
            gameObject.AddComponent<AtmosphereProfile>().Set(night, night, night, new Vector2(150f, 200f));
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
            systems.AddComponent<BreathInput>();
            systems.AddComponent<DialogueOverlay>();
            systems.AddComponent<PauseMenu>();
            _hud = systems.AddComponent<MirrorChamberHud>();
        }

        void Build()
        {
            var disc = SanctuaryArt.SoftDisc();
            // The exact Sri Yantra (Core/Yantra): circuits light outside in, one per life, the bindu last.
            _yantra = YantraMotif.Create(transform, YantraMotif.Mode.Finale, YantraRadius, _add);
            _yantra.Approach01 = _free ? 1f : 1f / SriYantra.CircuitCount;

            _bindu = new GameObject("BinduPoint").transform;
            _bindu.SetParent(transform, false);
            _edge = Glow(_bindu, disc, new Color(1f, 0.74f, 0.4f, 0.55f), Vector3.zero, 1.8f);
            _core = Glow(_bindu, disc, new Color(1f, 0.98f, 0.94f, 1f), new Vector3(0f, 0f, -0.01f), 0.7f);

            // Seven lives along the way in, alternating sides, the colours of their chakras.
            for (int i = 0; i < ChakraColours.Length; i++)
            {
                float z = Mathf.Lerp(StartZ + 8f, EndZ - 4f, i / (ChakraColours.Length - 1f));
                var p = new Vector3((i % 2 == 0 ? -1f : 1f) * (2.4f - i * 0.2f), -1.2f + i * 0.35f, z);
                _lifePositions.Add(p);
                _lifeLights.Add(Glow(transform, disc, ChakraColours[i] * 0.25f, p, 0.9f));
            }

            // Far field: a scatter of faint motes so depth reads while drifting in.
            var rng = new System.Random(31);
            for (int i = 0; i < 90; i++)
            {
                var p = new Vector3((float)rng.NextDouble() * 70f - 35f, (float)rng.NextDouble() * 40f - 20f, (float)rng.NextDouble() * 80f - 50f);
                if (Mathf.Abs(p.x) < 4f && Mathf.Abs(p.y) < 4f) p.x += 8f;
                Glow(transform, disc, new Color(0.7f, 0.75f, 1f, 0.25f + 0.25f * (float)rng.NextDouble()), p, 0.2f + 0.3f * (float)rng.NextDouble());
            }
        }

        Renderer Glow(Transform parent, Texture disc, Color c, Vector3 pos, float size)
        {
            var r = SanctuaryArt.GlowQuad(parent, _add, disc, c, pos, size);
            r.gameObject.AddComponent<FaceCamera>();
            return r;
        }

        // ------------------------------------------------------------------ breath

        void OnBreathCycle(BreathQuality q)
        {
            if (UI != null && UI.IsOpen) return;
            _feedback = q == BreathQuality.None ? -1f : 1f;
            if (_free || _lit >= ChakraColours.Length) return;
            var life = LifeCatalog.Get(_lit + 1);
            Queue(life.SentenceName + " · " + life.ChakraName, 3.5f);
            SoundHub.Play(SoundCue.Sparkle);
            _lit++;
            if (_lit == ChakraColours.Length)
            {
                Queue("Every life you have lived is lit.", 4f);
                SoundHub.Play(SoundCue.Threshold);
                Queue("Rest now. Let the light come to you.", 5f);
                _endT = 0f;
            }
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _t += dt;
            UpdateLines();
            if (WorldTime.Paused) return;

            float cycle = ResonanceSystem.Instance != null ? ResonanceSystem.Instance.Model.Tuning.BreathCycleSeconds : 6f;
            bool held = InputBridge.BreathHeld && (UI == null || !UI.IsOpen);
            if (held) _lastHeldAt = _t;
            _breathFill = Mathf.Clamp01(_breathFill + (held ? 1f : -1f) * dt / (cycle * 0.5f));
            _feedback = Mathf.MoveTowards(_feedback, 0f, dt * 0.6f);

            // Drift in: each lit life brings awareness closer; the end glides the last stretch.
            float target = _endT >= 0f ? Mathf.Lerp(EndZ, -0.6f, Mathf.Clamp01(_endT / 10f)) : Mathf.Lerp(StartZ, EndZ, _lit / (float)ChakraColours.Length);
            if (_free) target = -16f + Mathf.Sin(_t * 0.05f) * 2f;
            _camZ = Mathf.Lerp(_camZ, target, 1f - Mathf.Exp(-dt * 0.35f));
            float sway = Mathf.Sin(_t * 0.17f) * 0.25f;
            _cam.transform.SetPositionAndRotation(new Vector3(sway, Mathf.Sin(_t * 0.11f) * 0.15f, _camZ), Quaternion.Euler(0f, 0f, Mathf.Sin(_t * 0.07f) * 1.5f));

            // The yantra turns very slowly and brightens with each breath; the bindu pulses with the breath.
            // Circuit 0 (the square) is lit on arrival, each lit life lights the next circuit inward (Life N =
            // circuit N), and the bindu lights as awareness comes to rest. Resonance can only add light.
            _yantra.transform.localRotation = Quaternion.Euler(0f, 0f, _t * 0.6f);
            int circuits = 1 + _lit + (_endT >= 0f ? 1 : 0);
            float approach = _free ? 1f : circuits / (float)SriYantra.CircuitCount;
            _yantra.Approach01 = Mathf.MoveTowards(_yantra.Approach01, approach, dt * 0.08f);
            _yantra.Intensity = 0.75f + 0.1f * (_lit / (float)ChakraColours.Length) + 0.3f * _breathFill;
            float pulse = 1f + 0.12f * _breathFill + 0.04f * Mathf.Sin(_t * 1.3f);
            _bindu.localScale = Vector3.one * pulse;
            for (int i = 0; i < _lifeLights.Count; i++)
            {
                bool on = i < _lit;
                SanctuaryArt.Paint(_lifeLights[i], on ? new Color(ChakraColours[i].r, ChakraColours[i].g, ChakraColours[i].b, 0.95f) : ChakraColours[i] * 0.22f);
                _lifeLights[i].transform.localScale = Vector3.one * (on ? 1.5f + 0.2f * Mathf.Sin(_t + i) : 0.9f);
            }

            _hud.BreathVisible = (UI == null || !UI.IsOpen) && _endT < 0f;
            float phase = BreathInput.PacingPhase01;
            _hud.Guide = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f);
            _hud.Fill = _breathFill;
            _hud.Feedback = _feedback;
            _hud.BreathText = _t - _lastHeldAt > cycle * 1.5f ? "Hold B to breathe in as the ring grows"
                : phase < 0.5f ? "Breathe in  ·  hold B" : "Breathe out  ·  let go of B";

            if (_endT >= 0f)
            {
                _endT += dt;
                _veil = Mathf.Clamp01((_endT - 6f) / 6f);
                _hud.Veil = _veil;
                if (_endT > 13f && !_completed) Complete();
            }
        }

        void Complete()
        {
            _completed = true;
            if (JourneyDirector.Instance != null)
            {
                JourneyDirector.CompleteStep();
                return;
            }
            _hud.Veil = 0f;
            UI?.Open("The Bindu", "In the journey, the Lantern reveal and the ending come next. (Opened on its own: nothing is saved.)",
                new DialogueOverlay.Option("Breathe here a while longer.", () => { _free = true; _endT = -1f; }));
        }

        void Queue(string line, float seconds) => _lines.Enqueue((line, seconds));

        void UpdateLines()
        {
            if (Time.unscaledTime < _lineUntil || UI == null || UI.IsOpen || _lines.Count == 0) return;
            var (line, seconds) = _lines.Dequeue();
            UI.Toast(line, seconds);
            _lineUntil = Time.unscaledTime + seconds;
        }
    }
}
