using Awakening.Core;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Embodied movement. Reports stillness and agitation to the Resonance model each frame.
    /// While astral the body sits in a meditative hold and ignores input.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] CameraRig cameraRig;
        [SerializeField] float walkSpeed = 3.2f;
        [SerializeField] float sprintSpeed = 5.5f;
        [SerializeField] float turnSharpness = 10f;
        [Tooltip("Beings within this radius while sprinting count as 'sprinting through a crowd'.")]
        [SerializeField] float crowdRadius = 3f;
        [SerializeField] int crowdCount = 2;
        [SerializeField] Transform visual;

        CharacterController _cc;
        float _verticalVelocity;
        bool _meditating;
        float _seatBlend;

        public bool IsMoving { get; private set; }
        /// <summary>When false (dialogue open, cutscene), movement input is ignored.</summary>
        public bool InputEnabled { get; set; } = true;
        /// <summary>Scene-driven slow-down, e.g. the weight of heavy thoughts in the Mirror Chamber. 1 = normal.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (cameraRig == null) cameraRig = FindFirstObjectByType<CameraRig>();
        }

        public void SetMeditating(bool on) => _meditating = on;

        public void Bind(CameraRig rig, Transform visualRoot)
        {
            cameraRig = rig;
            visual = visualRoot;
        }

        void Update()
        {
            Vector2 input = (_meditating || !InputEnabled || WorldTime.Paused) ? Vector2.zero : InputBridge.Move;
            bool sprint = InputBridge.Sprint && input.sqrMagnitude > 0.01f;
            float yaw = cameraRig != null ? cameraRig.Yaw : 0f;
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);
            float speed = (sprint ? sprintSpeed : walkSpeed) * SpeedMultiplier;

            _verticalVelocity = _cc.isGrounded ? -1f : _verticalVelocity + Physics.gravity.y * Time.deltaTime;
            _cc.Move((dir * speed + Vector3.up * _verticalVelocity) * Time.deltaTime);

            if (dir.sqrMagnitude > 0.001f)
            {
                var face = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, face, 1f - Mathf.Exp(-turnSharpness * Time.deltaTime));
            }

            IsMoving = input.sqrMagnitude > 0.01f;
            bool agitated = sprint && Being.CountNear(transform.position, crowdRadius, this) >= crowdCount;

            var system = ResonanceSystem.Instance;
            if (system != null) system.Motion = new MotionSample(!IsMoving, agitated);

            // Placeholder seated pose: lower the capsule visual while clicked out.
            _seatBlend = Mathf.MoveTowards(_seatBlend, _meditating ? 1f : 0f, Time.unscaledDeltaTime / 0.5f);
            if (visual != null) visual.localPosition = new Vector3(0f, Mathf.Lerp(1f, 0.6f, _seatBlend), 0f);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!InputBridge.Sprint) return;
            var being = hit.collider.GetComponentInParent<Being>();
            if (being != null && ResonanceSystem.Instance != null) ResonanceSystem.Instance.Model.Bump(being.Id);
        }
    }
}
