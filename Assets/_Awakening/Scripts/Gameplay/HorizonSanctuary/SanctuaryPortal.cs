using System;
using Awakening.Core;
using Awakening.Core.Sanctuary;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM && AWAKENING_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Awakening.Gameplay.HorizonSanctuary
{
    /// <summary>
    /// Going to and from the Horizon Sanctuary. Never gated (decided by Mike): from any scene with a Resonance system,
    /// click out and hold H to go; on the shore, hold Q (or walk to the little light) to come back.
    ///
    /// The current life's <see cref="ResonanceModel"/> travels with the player, so the meter, once-only acts and the
    /// Sanctuary's kept memories carry over both ways. The scene left behind reloads fresh on return (greybox limitation:
    /// scene progress such as the Teo encounter is not saved yet).
    /// </summary>
    public static class SanctuaryPortal
    {
        public const string SceneName = "HorizonSanctuary";
        public const string DefaultReturnScene = "Marketplace";

        static ResonanceModel s_carried;
        static SanctuaryMemory s_memory;
        static ResonanceModel s_memoryOwner;

        /// <summary>
        /// Lets the game flow take over leaving the shore (between lives the shore leads on to the next life, not back).
        /// Return true when handled. Set by the journey; null when a scene runs on its own.
        /// </summary>
        public static Func<bool> LeaveOverride;

        /// <summary>Scene to return to when leaving the shore.</summary>
        public static string ReturnScene { get; private set; } = DefaultReturnScene;
        public static bool IsTravelling => SanctuaryFader.Busy;

        /// <summary>What the player has shared on the shore in this life. A new life (a new model) starts a new memory.</summary>
        public static SanctuaryMemory MemoryFor(ResonanceModel model)
        {
            if (s_memory == null || !ReferenceEquals(s_memoryOwner, model))
            {
                s_memory = new SanctuaryMemory();
                s_memoryOwner = model;
            }
            return s_memory;
        }

        /// <summary>Go to the shore from the current scene.</summary>
        public static void Enter(float fadeSeconds = 2.5f)
        {
            if (IsTravelling) return;
            var active = SceneManager.GetActiveScene().name;
            if (active == SceneName) return;
            ReturnScene = active;
            Travel(SceneName, fadeSeconds, null);
        }

        /// <summary>Leave the shore, back to the scene the player came from (the Marketplace when opened directly).</summary>
        public static void Leave(float fadeSeconds = 2.5f, string line = null)
        {
            if (IsTravelling) return;
            if (LeaveOverride != null && LeaveOverride()) return;
            string target = ReturnScene;
            if (string.IsNullOrEmpty(target) || target == SceneName || !Application.CanStreamedLevelBeLoaded(target)) target = DefaultReturnScene;
            Travel(target, fadeSeconds, line);
        }

        static void Travel(string scene, float fadeSeconds, string line)
        {
            if (AstralModeController.Instance != null) AstralModeController.Instance.SetAstral(false);
            s_carried = ResonanceSystem.Instance != null ? ResonanceSystem.Instance.Model : null;
            SanctuaryFader.Run(fadeSeconds, line, () => SceneManager.LoadScene(scene, LoadSceneMode.Single));
        }

        // ------------------------------------------------------------------ install and carry

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Fast Enter Play Mode (default in 6.7) skips domain reload.
            s_carried = null;
            s_memory = null;
            s_memoryOwner = null;
            LeaveOverride = null;
            ReturnScene = DefaultReturnScene;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Runs after the new scene's Awake calls and before its Start calls.</summary>
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (s_carried != null && ResonanceSystem.Instance != null)
            {
                ResonanceSystem.Instance.StartLife(s_carried);
                s_carried.InAstral = false;
            }
            s_carried = null;

            InstallInvitation(scene);
        }

        /// <summary>
        /// sceneLoaded does not fire for the scene that is already open when Play starts (Fast Enter Play Mode skips
        /// the scene reload), so the first scene gets its invitation here.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallForFirstScene() => InstallInvitation(SceneManager.GetActiveScene());

        static void InstallInvitation(Scene scene)
        {
            if (scene.name != SceneName && ResonanceSystem.Instance != null && UnityEngine.Object.FindFirstObjectByType<SanctuaryInvitation>() == null)
                new GameObject("SanctuaryInvitation", typeof(SanctuaryInvitation));
        }
    }

    /// <summary>The two Sanctuary holds. Kept here rather than in InputBridge so the Sanctuary merges cleanly with other scenes' input changes.</summary>
    public static class SanctuaryInput
    {
#if ENABLE_INPUT_SYSTEM && AWAKENING_INPUT_SYSTEM
        /// <summary>Hold to leave the shore: Q, or B / Circle on a gamepad.</summary>
        public static bool LeaveHeld => (Keyboard.current != null && Keyboard.current.qKey.isPressed) || (Gamepad.current != null && Gamepad.current.buttonEast.isPressed);
        /// <summary>Hold while clicked out to visit the shore: H, or D-pad up on a gamepad.</summary>
        public static bool VisitHeld => (Keyboard.current != null && Keyboard.current.hKey.isPressed) || (Gamepad.current != null && Gamepad.current.dpad.up.isPressed);
#else
        public static bool LeaveHeld => Input.GetKey(KeyCode.Q);
        public static bool VisitHeld => Input.GetKey(KeyCode.H);
#endif
    }

    /// <summary>
    /// Hooks for the soundscape (and anything else) to follow the Sanctuary without Gameplay referencing Audio.
    /// Kept acts already reach the soundscape on their own (a SelfCompassion act plays the Compassion cue).
    /// After the soundscape PR merges, SoundscapeDirector can add, for example:
    ///   SanctuaryEvents.EchoKept += _ => PlayCue(SoundCue.Release);
    ///   SetBedOverride(1f - 0.6f * SanctuaryEvents.Forming01)   // the waves hush while a memory forms
    /// </summary>
    public static class SanctuaryEvents
    {
        /// <summary>A memory began forming (echo id).</summary>
        public static event Action<string> EchoStarted;
        /// <summary>A memory fully formed (echo id).</summary>
        public static event Action<string> EchoKept;
        /// <summary>The loved one met the player.</summary>
        public static event Action Met;
        /// <summary>The farewell was said; the loved one rises as light.</summary>
        public static event Action FarewellSaid;
        /// <summary>0..1 bloom of the memory forming right now (0 when none). Read every frame.</summary>
        public static float Forming01 { get; internal set; }

        internal static void RaiseEchoStarted(string id) => EchoStarted?.Invoke(id);
        internal static void RaiseEchoKept(string id) => EchoKept?.Invoke(id);
        internal static void RaiseMet() => Met?.Invoke();
        internal static void RaiseFarewell() => FarewellSaid?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            EchoStarted = null;
            EchoKept = null;
            Met = null;
            FarewellSaid = null;
            Forming01 = 0f;
        }
    }
}
