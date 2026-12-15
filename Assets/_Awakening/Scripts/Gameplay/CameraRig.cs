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

        /// <summary>Embodied camera stays inside these bounds (small rooms). Null = unbounded.</summary>
        public Bounds? EmbodiedBounds { get; set; }
        /// <summary>Awareness stays inside these bounds while astral. Null = only the default floor height applies.</summary>
        public Bounds? AstralBounds { get; set; }
        /// <summary>Lowest awareness height while astral when no bounds are set.</summary>
        public float AstralMinHeight { get; set; } = 0.3f;

        /// <summary>Per-scene framing: orbit distance, look-at height, pitch limits and the starting angle.</summary>
        public void Configure(float orbitDistance, float lookHeight, float pitchMin, float pitchMax, float startYaw, float startPitch)
        {
            distance = orbitDistance;
            height = lookHeight;
            minPitch = pitchMin;
            maxPitch = pitchMax;
            _yaw = startYaw;
            _pitch = Mathf.Clamp(startPitch, pitchMin, pitchMax);
        }

        /// <summary>Snap to the embodied framing now, without easing (scene start, new visit).</summary>
        public void SnapToTarget()
        {
            if (target == null) return;
            Vector3 focus = target.position + Vector3.up * height;
            transform.position = Unblocked(focus, Clamp(focus + Quaternion.Euler(_pitch, _yaw, 0f) * new Vector3(0f, 0f, -distance), EmbodiedBounds));
            transform.LookAt(focus);
        }

        static Vector3 Clamp(Vector3 p, Bounds? b)
        {
            if (!b.HasValue) return p;
            var v = b.Value;
            return new Vector3(Mathf.Clamp(p.x, v.min.x, v.max.x), Mathf.Clamp(p.y, v.min.y, v.max.y), Mathf.Clamp(p.z, v.min.z, v.max.z));
        }

        const float CameraRadius = 0.25f;
        static readonly RaycastHit[] s_hits = new RaycastHit[16];
        bool _blocked;

        /// <summary>
        /// Keeps the embodied camera on the player's side of walls (Mike, Dec 13: in Dov's room the camera started
        /// behind a wall). Casts from the look-at point toward the wanted spot and stops short of the first static
        /// collider. Beings and the player themselves never push the camera in.
        /// </summary>
        Vector3 Unblocked(Vector3 focus, Vector3 wanted)
        {
            _blocked = false;
            Vector3 dir = wanted - focus;
            float len = dir.magnitude;
            if (len < 0.01f) return wanted;
            dir /= len;
            int n = Physics.SphereCastNonAlloc(focus, CameraRadius, dir, s_hits, len, ~0, QueryTriggerInteraction.Ignore);
            float best = len;
            for (int i = 0; i < n; i++)
            {
                var h = s_hits[i];
                if (h.collider == null || h.distance <= 0f) continue;   // started inside it (the player's own capsule)
                if (target != null && h.collider.transform.IsChildOf(target.root)) continue;
                if (h.collider is CharacterController || h.collider.GetComponentInParent<Being>() != null) continue;
                if (h.collider.GetComponent<WalkBarrier>() != null) continue;   // invisible edges stop feet, not the view
                if (h.distance < best) best = h.distance;
            }
            if (best >= len) return wanted;
            _blocked = true;
            return focus + dir * Mathf.Max(0.3f, best - 0.05f);
        }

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
                _astralPos = AstralBounds.HasValue ? Clamp(_astralPos, AstralBounds) : new Vector3(_astralPos.x, Mathf.Max(AstralMinHeight, _astralPos.y), _astralPos.z);
                transform.SetPositionAndRotation(_astralPos, rot);
                return;
            }

            if (target == null) return;
            _yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, minPitch, maxPitch);
            Vector3 focus = target.position + Vector3.up * height;
            Vector3 want = Unblocked(focus, Clamp(focus + Quaternion.Euler(_pitch, _yaw, 0f) * new Vector3(0f, 0f, -distance), EmbodiedBounds));
            // Pull in at once when a wall cuts in (never show the back of a wall); ease back out.
            float wantDist = (want - focus).sqrMagnitude, nowDist = (transform.position - focus).sqrMagnitude;
            transform.position = wantDist < nowDist - 0.01f && _blocked
                ? want
                : Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-followSharpness * dt));
            transform.LookAt(focus);
        }
    }
}
