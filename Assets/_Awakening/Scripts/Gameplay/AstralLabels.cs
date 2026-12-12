using UnityEngine;

namespace Awakening.Gameplay
{
    /// <summary>Shows each being's inner state as a soft label while astral, fading with distance and perception radius.</summary>
    public sealed class AstralLabels : MonoBehaviour
    {
        [SerializeField] float maxDistance = 14f;
        GUIStyle _style;

        void OnGUI()
        {
            var astral = AstralModeController.Instance;
            var cam = Camera.main;
            if (astral == null || cam == null || astral.Blend < 0.05f) return;
            if (DialogueOverlay.Instance != null && DialogueOverlay.Instance.IsOpen) return;
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, fontSize = 13 };

            var prev = GUI.color;
            foreach (var b in Being.All)
            {
                if (string.IsNullOrEmpty(b.InnerState)) continue;
                Vector3 world = b.transform.position + Vector3.up * 2.5f;
                float d = Vector3.Distance(cam.transform.position, world);
                float a = astral.Blend * Mathf.Clamp01((maxDistance - d) / 6f) * AstralOnly.PerceptionFade(world);
                if (a < 0.02f) continue;
                Vector3 sp = cam.WorldToScreenPoint(world);
                if (sp.z <= 0f) continue;
                GUI.color = new Color(1f, 0.91f, 0.69f, a);
                GUI.Label(new Rect(sp.x - 120f, Screen.height - sp.y - 24f, 240f, 24f), b.InnerState, _style);
            }
            GUI.color = prev;
        }
    }
}
