using UnityEngine;

namespace Awakening.Gameplay.HorizonSanctuary
{
    /// <summary>Turns a quad to face the main camera each frame (glows, the loved one's light, the Lantern).</summary>
    public sealed class FaceCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, cam.transform.up);
        }
    }
}
