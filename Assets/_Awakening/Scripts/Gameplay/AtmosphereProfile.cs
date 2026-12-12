using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Per-scene fog palette for the Resonance feedback (Presentation reads it every frame, so scenes can change it,
    /// e.g. the Mirror Chamber moving from the night room into the hall of glass). Without one, the feedback keeps
    /// its Marketplace daylight defaults.
    /// </summary>
    public sealed class AtmosphereProfile : MonoBehaviour
    {
        public static AtmosphereProfile Current { get; private set; }

        public Color fogDistorted = new Color(0.45f, 0.4f, 0.48f);
        public Color fogClear = new Color(0.86f, 0.82f, 0.74f);
        public Color astralFog = new Color(0.12f, 0.14f, 0.3f);
        /// <summary>Fog end distance from fully distorted (x) to fully clear (y), metres.</summary>
        public Vector2 fogEndRange = new Vector2(35f, 110f);

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this) Current = null;
        }

        public void Set(Color distorted, Color clear, Color astral, Vector2 endRange)
        {
            fogDistorted = distorted;
            fogClear = clear;
            astralFog = astral;
            fogEndRange = endRange;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
    }
}
