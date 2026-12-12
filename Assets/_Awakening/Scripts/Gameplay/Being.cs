using System.Collections.Generic;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Any living being: player, NPC, animal. Every being has a golden thread to the shared field,
    /// visible in astral mode. Optional inner-state line is shown near the being while astral.
    /// </summary>
    public sealed class Being : MonoBehaviour
    {
        static readonly List<Being> s_All = new List<Being>();
        public static IReadOnlyList<Being> All => s_All;

        [SerializeField] string id;
        [SerializeField] string displayName;
        [Tooltip("Short inner-state line shown in astral mode, e.g. 'late for work, afraid of being let go'.")]
        [SerializeField, TextArea] string innerState;
        [SerializeField] float threadAnchorHeight = 1.2f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public string InnerState => innerState;
        public Vector3 ThreadAnchor => _anchor != null ? _anchor.position : transform.position + Vector3.up * threadAnchorHeight;
        Transform _anchor;

        /// <summary>Attach the golden thread to a moving point, e.g. the being's light form while clicked out.</summary>
        public void SetAnchor(Transform anchor) => _anchor = anchor;
        /// <summary>0 = gold and free, 1 = fully knotted. Threads darken with tension.</summary>
        public float Tension { get; set; }

        public void Configure(string beingId, string nameText, string inner, float tension)
        {
            id = beingId;
            displayName = nameText;
            innerState = inner;
            Tension = tension;
        }

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        public static int CountNear(Vector3 position, float radius, Component except)
        {
            int n = 0;
            float r2 = radius * radius;
            foreach (var b in s_All)
            {
                if (except != null && b.gameObject == except.gameObject) continue;
                if ((b.transform.position - position).sqrMagnitude <= r2) n++;
            }
            return n;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
