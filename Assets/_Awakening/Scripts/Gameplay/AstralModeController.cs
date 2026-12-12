using System;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// The click-out. One input leaves the body; the body stays seated in a meditative hold while awareness
    /// moves freely. The world keeps running at 0.15x (decided: slows, never freezes). Never gated by Resonance;
    /// Resonance only changes how far and how clearly the player perceives once out.
    /// </summary>
    public sealed class AstralModeController : MonoBehaviour
    {
        public static AstralModeController Instance { get; private set; }

        [SerializeField] PlayerMotor body;
        [SerializeField] CameraRig cameraRig;

        public bool IsAstral { get; private set; }
        /// <summary>0 embodied .. 1 fully astral, eased on real time. Drive every visual and audio crossfade from this.</summary>
        public float Blend { get; private set; }

        /// <summary>Raised on toggle with the new state.</summary>
        public event Action<bool> Toggled;

        /// <summary>Optional veto, e.g. while a dialogue is open.</summary>
        public Func<bool> CanToggle;

        void Awake()
        {
            Instance = this;
            if (body == null) body = FindFirstObjectByType<PlayerMotor>();
            if (cameraRig == null) cameraRig = FindFirstObjectByType<CameraRig>();
        }

        public void Bind(PlayerMotor motor, CameraRig rig)
        {
            body = motor;
            cameraRig = rig;
        }

        void Update()
        {
            if (!WorldTime.Paused && InputBridge.ClickOutPressed && (CanToggle == null || CanToggle()))
                SetAstral(!IsAstral);

            var system = ResonanceSystem.Instance;
            float seconds = system != null ? system.Astral.transitionSeconds : 0.7f;
            float scale = system != null ? system.Astral.astralTimeScale : 0.15f;
            float target = IsAstral ? 1f : 0f;
            Blend = Mathf.MoveTowards(Blend, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds));
            WorldTime.SetAstral(Blend, scale);
        }

        public void SetAstral(bool on)
        {
            if (on == IsAstral) return;
            IsAstral = on;
            var system = ResonanceSystem.Instance;
            if (system != null) system.Model.InAstral = on;
            if (body != null) body.SetMeditating(on);
            if (cameraRig != null)
            {
                if (on) cameraRig.EnterAstral();
                else cameraRig.ExitAstral();
            }
            Toggled?.Invoke(on);
        }

        void OnDisable()
        {
            if (IsAstral) SetAstral(false);
            WorldTime.SetAstral(0f, 1f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
