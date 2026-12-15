using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>
    /// Marks an invisible collider that only stops the body (the Marketplace's square edge, the observatory terrace).
    /// The camera ignores it, so it never pulls the view in front of something the player can't see.
    /// </summary>
    public sealed class WalkBarrier : MonoBehaviour
    {
        /// <summary>Adds an invisible box barrier under <paramref name="parent"/>.</summary>
        public static BoxCollider Box(Transform parent, Vector3 position, Quaternion rotation, Vector3 size, string name = "WalkBarrier")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<WalkBarrier>();
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }
    }
}
