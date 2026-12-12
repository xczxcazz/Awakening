using UnityEngine;
#if ENABLE_INPUT_SYSTEM && AWAKENING_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Awakening.Gameplay
{
    /// <summary>
    /// One place for all player input. Polls devices directly so the scaffold works with no action asset.
    /// Uses the Input System package when its backend is active, otherwise the legacy Input Manager.
    /// Replace with an InputActionAsset (and rebinding UI) once controls settle.
    ///
    /// Keyboard + mouse: WASD move, right- or left-drag or arrow keys look, Space click out/in, E interact, 1-4 choose,
    /// B hold to breathe in (release to breathe out), R/F rise/sink while astral, Shift sprint, Esc pause.
    /// Gamepad: left stick move, right stick look, North (Y/Triangle) click out, South (A/Cross) interact,
    /// Right trigger breathe, shoulders rise/sink, Start pause.
    /// No input anywhere strikes, shoves or injures (project rule: no physical violence).
    /// </summary>
    public static class InputBridge
    {
#if ENABLE_INPUT_SYSTEM && AWAKENING_INPUT_SYSTEM
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;
        static Gamepad G => Gamepad.current;

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (K != null)
                {
                    if (K.wKey.isPressed) v.y += 1f;
                    if (K.sKey.isPressed) v.y -= 1f;
                    if (K.dKey.isPressed) v.x += 1f;
                    if (K.aKey.isPressed) v.x -= 1f;
                }
                if (G != null) v += G.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        /// <summary>Look delta in degrees-ish units per frame.</summary>
        public static Vector2 Look
        {
            get
            {
                Vector2 v = Vector2.zero;
                // Right or left drag, so a touchpad works too (nothing else uses the left button).
                if (M != null && (M.rightButton.isPressed || M.leftButton.isPressed)) v += M.delta.ReadValue() * 0.15f;
                // Arrow keys turn and tilt, for touchpads and players who prefer keys.
                if (K != null)
                {
                    float keyRate = 90f * Time.unscaledDeltaTime;
                    if (K.rightArrowKey.isPressed) v.x += keyRate;
                    if (K.leftArrowKey.isPressed) v.x -= keyRate;
                    if (K.upArrowKey.isPressed) v.y += keyRate * 0.6f;
                    if (K.downArrowKey.isPressed) v.y -= keyRate * 0.6f;
                }
                if (G != null) v += G.rightStick.ReadValue() * 120f * Time.unscaledDeltaTime;
                return v;
            }
        }

        public static float Vertical
        {
            get
            {
                float v = 0f;
                if (K != null) { if (K.rKey.isPressed) v += 1f; if (K.fKey.isPressed) v -= 1f; }
                if (G != null) { if (G.rightShoulder.isPressed) v += 1f; if (G.leftShoulder.isPressed) v -= 1f; }
                return v;
            }
        }

        public static bool Sprint => (K != null && K.leftShiftKey.isPressed) || (G != null && G.leftStickButton.isPressed);
        public static bool ClickOutPressed => (K != null && K.spaceKey.wasPressedThisFrame) || (G != null && G.buttonNorth.wasPressedThisFrame);
        public static bool InteractPressed => (K != null && K.eKey.wasPressedThisFrame) || (G != null && G.buttonSouth.wasPressedThisFrame);
        public static bool BreathHeld => (K != null && K.bKey.isPressed) || (G != null && G.rightTrigger.ReadValue() > 0.5f);
        public static bool PausePressed => (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.startButton.wasPressedThisFrame);
        /// <summary>Cycle focus to the next target (Mirror Chamber thoughts): Tab or D-pad right.</summary>
        public static bool NextPressed => (K != null && K.tabKey.wasPressedThisFrame) || (G != null && G.dpad.right.wasPressedThisFrame);

        /// <summary>1-based dialogue choice pressed this frame, or 0.</summary>
        public static int ChoicePressed
        {
            get
            {
                if (K == null) return 0;
                if (K.digit1Key.wasPressedThisFrame) return 1;
                if (K.digit2Key.wasPressedThisFrame) return 2;
                if (K.digit3Key.wasPressedThisFrame) return 3;
                if (K.digit4Key.wasPressedThisFrame) return 4;
                return 0;
            }
        }
#else
        public static Vector2 Move => Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        public static Vector2 Look => Input.GetMouseButton(1) || Input.GetMouseButton(0) ? new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3f : Vector2.zero;
        public static float Vertical => (Input.GetKey(KeyCode.R) ? 1f : 0f) - (Input.GetKey(KeyCode.F) ? 1f : 0f);
        public static bool Sprint => Input.GetKey(KeyCode.LeftShift);
        public static bool ClickOutPressed => Input.GetKeyDown(KeyCode.Space);
        public static bool InteractPressed => Input.GetKeyDown(KeyCode.E);
        public static bool BreathHeld => Input.GetKey(KeyCode.B);
        public static bool PausePressed => Input.GetKeyDown(KeyCode.Escape);
        public static bool NextPressed => Input.GetKeyDown(KeyCode.Tab);
        public static int ChoicePressed =>
            Input.GetKeyDown(KeyCode.Alpha1) ? 1 : Input.GetKeyDown(KeyCode.Alpha2) ? 2 :
            Input.GetKeyDown(KeyCode.Alpha3) ? 3 : Input.GetKeyDown(KeyCode.Alpha4) ? 4 : 0;
#endif
    }
}
