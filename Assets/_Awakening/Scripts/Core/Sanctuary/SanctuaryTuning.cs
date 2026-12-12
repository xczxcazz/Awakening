using System;

namespace Awakening.Core.Sanctuary
{
    /// <summary>
    /// Every number in the Horizon Sanctuary rules (GDD 3.4 and Scene 3). Distances in metres, times in seconds of world time.
    /// None of these touch the meter: the Sanctuary's only meter effect is a SelfCompassion act per kept memory and
    /// one for the farewell, sized by <see cref="ResonanceTuning"/> (selfCompassionCoherence / selfCompassionDistortion).
    /// The Sanctuary is never gated (decided by Mike), so nothing here reads Resonance.
    /// </summary>
    [Serializable]
    public sealed class SanctuaryTuning
    {
        // ----- Walking together -----
        /// <summary>Player and loved one count as together inside this distance.</summary>
        public float togetherRadius = 4f;
        /// <summary>Past this distance the loved one stops and waits, turned toward the player.</summary>
        public float waitRadius = 6f;
        /// <summary>Past this distance the loved one walks back toward the player. They never leave you behind.</summary>
        public float returnRadius = 14f;
        /// <summary>How close the loved one comes when walking back to the player.</summary>
        public float returnStopDistance = 2.2f;
        /// <summary>Leading pace, slower than the player's walk (3.2 m/s) so the player sets the pace.</summary>
        public float companionWalkSpeed = 1.3f;
        public float companionReturnSpeed = 2f;
        /// <summary>The loved one stops this close to a memory's centre and waits there with it.</summary>
        public float companionStandAtEcho = 1.4f;
        /// <summary>When the player is this close to another unkept memory, the loved one goes there instead of the next in order.</summary>
        public float followPlayerToEchoRadius = 8f;
        /// <summary>Sitting together ends when the player moves this far from where they sat.</summary>
        public float sitBreakDistance = 2.5f;

        // ----- Memory echoes -----
        /// <summary>Both must be inside this radius of a memory for it to form.</summary>
        public float echoRadius = 3.5f;
        /// <summary>Seconds of standing together for a memory to form fully.</summary>
        public float echoBloomSeconds = 14f;
        /// <summary>Bloom speed multiplier while the player is breathing with it (breath key engaged).</summary>
        public float echoBreathMultiplier = 1.6f;
        /// <summary>Seconds for a fully formed but unfinished memory to fade back when you step away. Nothing resets at once.</summary>
        public float echoFadeBackSeconds = 30f;

        // ----- Coming and going -----
        /// <summary>Hold time to leave the Sanctuary from anywhere (long enough to avoid accidents, short enough to be easy).</summary>
        public float leaveHoldSeconds = 1.5f;
        /// <summary>Hold time to enter the Sanctuary from astral mode in other scenes.</summary>
        public float enterHoldSeconds = 1.2f;
        /// <summary>Warm fade to and from the Sanctuary, real seconds.</summary>
        public float fadeSeconds = 2.5f;

        // ----- Farewell -----
        /// <summary>Seconds for the loved one's light to rise into the stars after the farewell.</summary>
        public float farewellRiseSeconds = 12f;
    }
}
