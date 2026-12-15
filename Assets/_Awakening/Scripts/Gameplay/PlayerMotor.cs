using Awakening.Core;
using Awakening.Gameplay.HorizonSanctuary;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Embodied movement. Reports stillness and agitation to the Resonance model each frame.
    /// While astral the body sits in a meditative hold and ignores input.
    /// Walk safety (every scene, no per-scene setup): a step toward a floor edge is refused, so edges act as soft
    /// invisible barriers, and a body that slips through anyway is brought gently back to its last safe spot under
    /// a warm fade. Never a fail state, never a restart.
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
        readonly GroundSafetyTuning _safety = new GroundSafetyTuning();
        Vector3 _safeSpot;
        bool _hasSafeSpot, _returning;
        float _airborne, _safeCheckAt;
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
            Vector3 step = KeepOnGround(dir * speed * Time.deltaTime);
            _cc.Move(step + Vector3.up * _verticalVelocity * Time.deltaTime);
            WatchFooting();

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

        // ------------------------------------------------------------------ walk safety

        /// <summary>Drops the parts of a step that would carry the body off an edge, so it slides along the edge instead.</summary>
        Vector3 KeepOnGround(Vector3 step)
        {
            if (step.sqrMagnitude < 1e-8f || !_cc.isGrounded) return step;
            if (CanStand(step)) return step;
            var x = new Vector3(step.x, 0f, 0f);
            var z = new Vector3(0f, 0f, step.z);
            bool okX = x.sqrMagnitude > 1e-8f && CanStand(x);
            bool okZ = z.sqrMagnitude > 1e-8f && CanStand(z);
            return (okX ? x : Vector3.zero) + (okZ ? z : Vector3.zero);
        }

        bool CanStand(Vector3 step)
        {
            Vector3 ahead = step.normalized * (_cc.radius + 0.1f) + step;
            return GroundSafety.StepAllowed(DropBelow(transform.position + ahead), _safety);
        }

        /// <summary>How far down the ground is under a point at foot level (+infinity when there is none).</summary>
        float DropBelow(Vector3 foot)
        {
            const float above = 1f;
            float reach = above + _safety.maxStepDown + 0.5f;
            if (Physics.Raycast(foot + Vector3.up * above, Vector3.down, out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return foot.y - hit.point.y;
            return float.PositiveInfinity;
        }

        /// <summary>Remembers the last spot with ground all round; brings the body back there if it ever falls through.</summary>
        void WatchFooting()
        {
            if (!_hasSafeSpot)
            {
                _safeSpot = transform.position;
                _hasSafeSpot = true;
            }
            _airborne = _cc.isGrounded ? 0f : _airborne + Time.deltaTime;

            if (_cc.isGrounded && Time.unscaledTime >= _safeCheckAt)
            {
                _safeCheckAt = Time.unscaledTime + 0.25f;
                float m = _cc.radius + _safety.safeMargin;
                Vector3 p = transform.position;
                if (GroundSafety.StepAllowed(DropBelow(p + new Vector3(m, 0f, 0f)), _safety) &&
                    GroundSafety.StepAllowed(DropBelow(p + new Vector3(-m, 0f, 0f)), _safety) &&
                    GroundSafety.StepAllowed(DropBelow(p + new Vector3(0f, 0f, m)), _safety) &&
                    GroundSafety.StepAllowed(DropBelow(p + new Vector3(0f, 0f, -m)), _safety))
                    _safeSpot = p;
            }

            if (_returning || !GroundSafety.ShouldReturn(transform.position.y, _safeSpot.y, _airborne, _safety)) return;
            _returning = true;
            if (SanctuaryFader.Busy) ReturnToSafeSpot();
            else SanctuaryFader.Run(0.6f, null, ReturnToSafeSpot);
        }

        void ReturnToSafeSpot()
        {
            _cc.enabled = false;
            transform.position = _safeSpot + Vector3.up * 0.05f;
            _cc.enabled = true;
            _verticalVelocity = -1f;
            _airborne = 0f;
            _returning = false;
            if (DialogueOverlay.Instance != null) DialogueOverlay.Instance.Toast("You find your feet again.", 3f);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!InputBridge.Sprint) return;
            var being = hit.collider.GetComponentInParent<Being>();
            if (being != null && ResonanceSystem.Instance != null) ResonanceSystem.Instance.Model.Bump(being.Id);
        }
    }
}
