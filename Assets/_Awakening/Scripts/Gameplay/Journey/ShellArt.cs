using UnityEngine;

namespace Awakening.Gameplay.Journey
{
    /// <summary>
    /// Materials for scenes built entirely at runtime (title screen, Akashic review), loaded from Resources so their
    /// shaders ship in the player build. Created by Awakening > Set Up Game Shell at Settings/Shell/Resources/ShellArt.asset.
    /// Missing fields fall back to runtime materials (fine in the Editor, not guaranteed in a build).
    /// </summary>
    [CreateAssetMenu(menuName = "Awakening/Shell Art", fileName = ResourceName)]
    public sealed class ShellArt : ScriptableObject
    {
        public const string ResourceName = "ShellArt";

        [Tooltip("URP Particles/Unlit, additive (M_AstralAdditive).")]
        public Material additive;
        [Tooltip("URP Simple Lit (M_Greybox).")]
        public Material greybox;
        [Tooltip("Resonance tuning for scenes that build themselves (Stage, Bindu).")]
        public ResonanceTuningAsset tuning;

        static ShellArt s_loaded;
        static bool s_tried;

        public static ShellArt Get()
        {
            if (!s_tried)
            {
                s_tried = true;
                s_loaded = Resources.Load<ShellArt>(ResourceName);
                if (s_loaded == null) Debug.LogWarning("[Awakening] ShellArt not found. Run Awakening > Set Up Game Shell before building.");
            }
            return s_loaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_loaded = null;
            s_tried = false;
        }
    }
}
