using System;
using Awakening.Core;
using Awakening.Core.Journey;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awakening.Gameplay.Journey
{
    /// <summary>
    /// Runs the game from the title screen: loads each step's scene or passage (<see cref="JourneyFlow"/>), hands each
    /// scene the current life's Resonance model, and saves. Lives across scene loads while a journey is running.
    ///
    /// Scenes opened straight from the Editor (no title screen) run without it, exactly as before, so every scene stays
    /// playable on its own. Scene code reports progress through the static helpers, which are no-ops when no journey runs:
    ///   <see cref="SetFlag"/>       story progress for the closing lines, e.g. PassageText.Flags.TeoUntangled
    ///   <see cref="CompleteStep"/>  this scene's part is done: move on (the last chapter closes the life)
    ///
    /// Saves: when each step begins, every two minutes, on "Save and return to title", and when the game quits.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class JourneyDirector : MonoBehaviour
    {
        const float AutosaveSeconds = 120f;

        public static JourneyDirector Instance { get; private set; }
        public static bool Active => Instance != null;

        /// <summary>Raised after a step's scene has loaded and has the life's model (or when a passage starts).</summary>
        public static event Action<JourneyStep> StepEntered;

        public GameSave Save { get; private set; }
        public JourneyStep Step => Save.step;

        string _expectScene;
        float _autosaveT;
        bool _leaving, _completeWhenClear;

        // ------------------------------------------------------------------ entry points

        public static void StartNew() => Begin(JourneyFlow.NewJourney());

        /// <summary>Resume the saved journey. False if there is no readable save.</summary>
        public static bool Continue()
        {
            var save = SaveStore.Load();
            if (save == null) return false;
            Begin(save);
            return true;
        }

        static void Begin(GameSave save)
        {
            if (Instance == null)
            {
                var go = new GameObject("Journey");
                DontDestroyOnLoad(go);
                Instance = go.AddComponent<JourneyDirector>();
            }
            Instance.Save = save;
            Instance._leaving = false;
            Instance.Enter();
        }

        /// <summary>Record story progress for this life. No-op outside a journey.</summary>
        public static void SetFlag(string flag)
        {
            if (Instance != null) Instance.Save.SetFlag(flag);
        }

        public static bool HasFlag(string flag) => Instance != null && Instance.Save.HasFlag(flag);

        /// <summary>The current scene's part is done. No-op outside a journey or during a transition.</summary>
        public static void CompleteStep()
        {
            var j = Instance;
            if (j == null || j._leaving) return;
            if (PassageOverlay.Covering || j._expectScene != null)
            {
                // Mid-transition (the scene is still fading in): finish it first, then move on.
                j._completeWhenClear = true;
                return;
            }
            j._completeWhenClear = false;
            var model = LiveModel;
            if (model != null && JourneyFlow.IsSceneStep(j.Save.step)) JourneyFlow.StoreModel(j.Save, model);
            if (JourneyFlow.IsLastChapter(j.Save)) JourneyFlow.CloseLife(j.Save, model);
            JourneyFlow.Advance(j.Save);
            j.Enter();
        }

        /// <summary>Save, then go back to the title screen.</summary>
        public static void SaveAndExitToTitle()
        {
            var j = Instance;
            if (j == null || j._leaving) return;
            j.SaveNow();
            j._leaving = true;
            LeaveScene();
            PassageOverlay.Fade(PassageMood.Night, () =>
            {
                if (j != null) Destroy(j.gameObject);
                SceneManager.LoadScene(GameScenes.Title);
            });
        }

        // ------------------------------------------------------------------ steps

        void Enter()
        {
            string scene = JourneyFlow.SceneFor(Save);
            SaveStore.Write(Save);
            if (scene != null)
            {
                _expectScene = scene;
                LeaveScene();
                PassageOverlay.Fade(MoodFor(Save.step), () => SceneManager.LoadScene(scene, LoadSceneMode.Single));
                return;
            }
            LeaveScene();
            PassageOverlay.Play(MoodFor(Save.step), PassageText.Heading(Save), PassageText.Lines(Save), OnPassageDone);
            StepEntered?.Invoke(Save.step);
        }

        void OnPassageDone()
        {
            if (Save.step == JourneyStep.Ending)
            {
                // The whole journey is complete. Saved as Complete, so Continue opens the Bindu to rest in.
                JourneyFlow.Advance(Save);
                SaveStore.Write(Save);
                _leaving = true;
                Destroy(gameObject);
                SceneManager.LoadScene(GameScenes.Title);
                return;
            }
            if (Save.step == JourneyStep.ToBeContinued)
            {
                // Nothing more to play yet: back to the title, where Continue will pick up once the next life is written.
                _leaving = true;
                Destroy(gameObject);
                SceneManager.LoadScene(GameScenes.Title);
                return;
            }
            JourneyFlow.Advance(Save);
            Enter();
        }

        static PassageMood MoodFor(JourneyStep step) => step switch
        {
            JourneyStep.LifeClosing => PassageMood.Dusk,
            JourneyStep.Release => PassageMood.Light,
            JourneyStep.Review => PassageMood.Light,
            JourneyStep.Sanctuary => PassageMood.Light,
            JourneyStep.Rebirth => PassageMood.Light,
            JourneyStep.Bindu => PassageMood.Light,
            JourneyStep.Lantern => PassageMood.Light,
            JourneyStep.Ending => PassageMood.Light,
            JourneyStep.Complete => PassageMood.Light,
            _ => PassageMood.Night,
        };

        /// <summary>Before covering the screen: back in the body, unpaused, so nothing carries a frozen clock into the next scene.</summary>
        static void LeaveScene()
        {
            if (AstralModeController.Instance != null) AstralModeController.Instance.SetAstral(false);
            if (WorldTime.Paused) WorldTime.SetPaused(false);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || _expectScene == null || scene.name != _expectScene) return;
            _expectScene = null;
            var system = ResonanceSystem.Instance;
            if (system != null && system.Model != null)
            {
                var model = JourneyFlow.ModelFor(Save, system.Model.Tuning);
                system.StartLife(model);
                JourneyFlow.StoreModel(Save, model);
            }
            SaveStore.Write(Save);
            _autosaveT = 0f;
            StepEntered?.Invoke(Save.step);
        }

        // ------------------------------------------------------------------ saving

        static ResonanceModel LiveModel => ResonanceSystem.Instance != null ? ResonanceSystem.Instance.Model : null;

        public void SaveNow()
        {
            if (_leaving || Save == null) return;
            // Only scene steps own a running meter; passages keep the one stored when their scene ended.
            if (JourneyFlow.IsSceneStep(Save.step) && _expectScene == null && LiveModel != null)
                JourneyFlow.StoreModel(Save, LiveModel);
            SaveStore.Write(Save);
        }

        void Update()
        {
            if (Save == null) return;
            if (_completeWhenClear && !PassageOverlay.Covering && _expectScene == null) CompleteStep();
            if (!WorldTime.Paused) Save.playSeconds += Time.unscaledDeltaTime;
            _autosaveT += Time.unscaledDeltaTime;
            if (_autosaveT >= AutosaveSeconds && !PassageOverlay.Covering)
            {
                _autosaveT = 0f;
                SaveNow();
            }
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
        void OnApplicationQuit() => SaveNow();

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            StepEntered = null;
        }
    }
}
