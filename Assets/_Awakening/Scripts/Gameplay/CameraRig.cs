using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Desktop camera: third-person orbit while embodied, free-floating awareness while astral.
    /// Runs on unscaled time so the camera stays responsive while the world is slowed.
    /// VR (later, OpenXR) replaces this rig; keep gameplay code talking to <see cref="Camera"/> only through here.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float distance = 7f;
        [SerializeField] float height = 1.6f;
        [SerializeField] float minPitch = 5f, maxPitch = 70f;
        [SerializeField] float followSharpness = 6f;

        float _yaw, _pitch = 20f;
        float _astralYaw, _astralPitch;
        Vector3 _astralPos;
        bool _astral;

        public Camera Camera { get; private set; }
        public float Yaw => _astral ? _astralYaw : _yaw;
        public bool InAstral => _astral;
        public Vector3 AstralPosition => _astralPos;

        void Awake() => Camera = GetComponent<Camera>();

        public void SetTarget(Transform t) => target = t;

        public void EnterAstral()
        {
            _astral = true;
            _astralPos = transform.position;
            var e = transform.rotation.eulerAngles;
            _astralYaw = e.y;
            _astralPitch = e.x > 180f ? e.x - 360f : e.x;
        }

        public void ExitAstral() => _astral = false;

        void LateUpdate()
        {
            if (WorldTime.Paused) return;
            float dt = Time.unscaledDeltaTime;
            Vector2 look = InputBridge.Look;

            if (_astral)
            {
                var tuning = ResonanceSystem.Instance != null ? ResonanceSystem.Instance.Astral : null;
                float speed = tuning != null ? tuning.astralMoveSpeed : 6f;
                float vSpeed = tuning != null ? tuning.astralVerticalSpeed : 3f;
                _astralYaw += look.x;
                _astralPitch = Mathf.Clamp(_astralPitch - look.y, -80f, 80f);
                var rot = Quaternion.Euler(_astralPitch, _astralYaw, 0f);
                Vector2 mv = InputBridge.Move;
                Vector3 move = rot * new Vector3(mv.x, 0f, mv.y) * speed + Vector3.up * InputBridge.Vertical * vSpeed;
                _astralPos += move * dt;
                _astralPos.y = Mathf.Max(0.3f, _astralPos.y);
                transform.SetPositionAndRotation(_astralPos, rot);
                return;
            }

            if (target == null) return;
            _yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, minPitch, maxPitch);
            Vector3 focus = target.position + Vector3.up * height;
            Vector3 want = focus + Quaternion.Euler(_pitch, _yaw, 0f) * new Vector3(0f, 0f, -distance);
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-followSharpness * dt));
            transform.LookAt(focus);
        }
    }
}
