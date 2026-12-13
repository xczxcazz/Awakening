using Awakening.Core.Sanctuary;
using UnityEngine;

namespace Awakening.Gameplay.HorizonSanctuary
{
    /// <summary>
    /// In other scenes, while clicked out, a quiet line offers the shore. Hold H to go, clicked out or in the body
    /// (Mike missed H in the Marketplace on Dec 13; from the body the hold now works too). No meter check, ever.
    /// </summary>
    public sealed class SanctuaryInvitation : MonoBehaviour
    {
        HoldGesture _hold;
        GUIStyle _style;

        void Awake() => _hold = new HoldGesture(new SanctuaryTuning().enterHoldSeconds);

        void Update()
        {
            var astral = AstralModeController.Instance;
            bool offered = astral != null && !WorldTime.Paused && !SanctuaryPortal.IsTravelling &&
                           (DialogueOverlay.Instance == null || !DialogueOverlay.Instance.IsOpen);
            if (_hold.Update(offered && SanctuaryInput.VisitHeld, Time.unscaledDeltaTime)) SanctuaryPortal.Enter();
        }

        void OnGUI()
        {
            var astral = AstralModeController.Instance;
            if (astral == null || WorldTime.Paused || SanctuaryPortal.IsTravelling) return;
            if (astral.Blend < 0.05f && _hold.Progress01 <= 0f) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.LowerLeft };
            var prev = GUI.color;
            GUI.color = new Color(1f, 0.9f, 0.72f, 0.75f * Mathf.Max(astral.Blend, _hold.Progress01 > 0f ? 1f : 0f));
            string text = _hold.Progress01 > 0f ? "Going to the shore..." : "Hold H: the Horizon Sanctuary";
            GUI.Label(new Rect(28f, Screen.height - 60f, 360f, 26f), text, _style);
            GUI.color = prev;
        }
    }
}
