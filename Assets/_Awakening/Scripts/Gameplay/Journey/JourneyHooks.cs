using Awakening.Core.Journey;
using Awakening.Gameplay.HorizonSanctuary;
using UnityEngine;

namespace Awakening.Gameplay.Journey
{
    /// <summary>
    /// Connects existing scenes to the journey without changing how they play on their own:
    ///  - Between lives, leaving the Horizon Sanctuary leads on to the next life instead of back to the market.
    ///  - Meeting the loved one on a visit during a life is remembered for the life's closing and review.
    /// </summary>
    static class JourneyHooks
    {
        // After SanctuaryPortal and SanctuaryEvents reset their statics (SubsystemRegistration).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SanctuaryPortal.LeaveOverride = LeaveShore;
            SanctuaryEvents.Met -= OnMet;
            SanctuaryEvents.Met += OnMet;
        }

        static bool LeaveShore()
        {
            var j = JourneyDirector.Instance;
            if (j == null || j.Step != JourneyStep.Sanctuary) return false;
            JourneyDirector.CompleteStep();
            return true;
        }

        static void OnMet()
        {
            var j = JourneyDirector.Instance;
            if (j != null && j.Step == JourneyStep.Chapter) JourneyDirector.SetFlag(PassageText.Flags.VisitedSanctuary);
        }
    }
}
