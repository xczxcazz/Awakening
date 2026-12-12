using UnityEngine;

namespace Awakening.Gameplay.MirrorChamber
{
    /// <summary>Keeps a quad facing the active camera (glows, candle flame, the bindu).</summary>
    public sealed class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
