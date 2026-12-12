using UnityEngine;

namespace Awakening.Gameplay.MirrorChamber
{
    /// <summary>
    /// Marks a quad as a mirror. Presentation adds a <c>MirrorReflection</c> that renders one low-resolution
    /// reflection pass into it while <see cref="ReflectionWanted"/> is true (never while clicked out or in the hall).
    /// The quad faces its local -Z (Unity Quad); that is the side the room sees.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class MirrorSurface : MonoBehaviour
    {
        /// <summary>Set by the scene. False skips the reflection camera entirely.</summary>
        public bool ReflectionWanted { get; set; } = true;
        /// <summary>Tint over the reflection (glass colour).</summary>
        public Color Tint { get; set; } = new Color(0.62f, 0.62f, 0.75f);
        /// <summary>Added light, e.g. the visit's hue when the room is clear.</summary>
        public Color Glow { get; set; } = Color.clear;

        public Renderer Renderer { get; private set; }
        /// <summary>World-space normal of the reflecting side.</summary>
        public Vector3 Normal => -transform.forward;

        void Awake() => Renderer = GetComponent<Renderer>();
    }
}
