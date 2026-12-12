using Awakening.Core;
using Awakening.Core.Mirror;
using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>Designer-tunable wrapper around the engine-free tuning classes. Create via Assets > Create > Awakening.</summary>
    [CreateAssetMenu(menuName = "Awakening/Resonance Tuning", fileName = "ResonanceTuning")]
    public sealed class ResonanceTuningAsset : ScriptableObject
    {
        public ResonanceTuning resonance = new ResonanceTuning();
        public AstralTuning astral = new AstralTuning();
        public MirrorTuning mirror = new MirrorTuning();
    }
}
