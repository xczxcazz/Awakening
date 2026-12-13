using System;

namespace Awakening.Core
{
    /// <summary>
    /// Every tunable number of the adaptive soundscape. Wrapped in Unity by AudioTuningAsset
    /// (Settings/Audio/Resources/AudioTuning.asset) so it can be tuned in the Inspector without code changes.
    /// Gains are linear amplitudes before the player's volume settings. Times are real (unscaled) seconds.
    ///
    /// Spec sources: GDD section 5 (binaural/isochronic layer, breath-synced cues, consonance and dissonance
    /// tied to player actions), Resonance Meter spec v0.1 "Audio-visual mapping", the reinforcement system doc
    /// (personal theme grows with practice), and the project rule that the tone layer is on by default.
    /// </summary>
    [Serializable]
    public sealed class AudioTuning
    {
        // ----- Tone layer (binaural on headphones, isochronic on speakers) -----

        /// <summary>Carrier in the left ear; the right ear plays carrier + beat. Browser prototype: 200 / 206 Hz.</summary>
        public float carrierHz = 200f;
        /// <summary>
        /// Beat frequency by band, Fractured..Radiant. Starts in the alpha range when the player is unsettled
        /// and leads gently down into theta as they settle. Clear matches the browser prototype's 6 Hz.
        /// </summary>
        public float[] beatHzByBand = { 10f, 9f, 7.5f, 6f, 5f, 4.5f };
        /// <summary>Added to the beat when fully clicked out: awareness drifts a little deeper.</summary>
        public float astralBeatOffsetHz = -1.5f;
        public float beatMinHz = 3.5f;
        public float beatMaxHz = 12f;
        /// <summary>Seconds for the beat to glide to a new band's value.</summary>
        public float beatGlideSeconds = 6f;

        public float binauralLevel = 0.05f;
        /// <summary>Isochronic pulses read louder than steady tones, so they sit lower.</summary>
        public float isochronicLevel = 0.035f;
        /// <summary>Tone layer rises by this fraction when fully clicked out.</summary>
        public float astralToneBoost = 0.3f;
        /// <summary>Crossfade when the player switches Headphones / Speakers.</summary>
        public float modeCrossfadeSeconds = 0.8f;

        // ----- Harmonic bed (the Resonance drone) -----

        /// <summary>Drone level by band, Fractured..Radiant. Radiant is quiet: the stillness is the point.</summary>
        public float[] droneLevelByBand = { 0.06f, 0.055f, 0.05f, 0.05f, 0.045f, 0.03f };
        /// <summary>Base detune by band (left ear flat, right ear sharp, heard as beating), cents.</summary>
        public float[] detuneCentsByBand = { 25f, 12f, 4f, 0f, 0f, 0f };
        /// <summary>Extra detune at full Ego Distortion, cents. Scaled by the feedback intensity setting.</summary>
        public float distortionDetuneCents = 20f;
        /// <summary>Low-pass cutoff by band, Hz. Distortion muffles; clarity opens the sound.</summary>
        public float[] cutoffHzByBand = { 1200f, 3000f, 8000f, 16000f, 16000f, 16000f };
        public float openCutoffHz = 16000f;
        public float chordCrossfadeSeconds = 2f;
        /// <summary>Drone swells with the pacing breath: +/- this fraction of its level while the player is breathing.</summary>
        public float breathSwell = 0.25f;
        /// <summary>Inhale share of a breath cycle (matches BreathInput's follow-along split, 41 / 59).</summary>
        public float breathInhaleFraction = 0.41f;

        // ----- Astral shift (click-out) -----

        /// <summary>Upper partials (octave and twelfth) that shimmer in while clicked out, relative to the drone.</summary>
        public float astralShimmerLevel = 0.35f;
        /// <summary>Slow stereo drift of the shimmer, Hz.</summary>
        public float astralShimmerRateHz = 0.08f;
        /// <summary>In astral mode the drone's cutoff opens at least this far, whatever the band.</summary>
        public float astralMinCutoffHz = 6000f;
        /// <summary>The world bed ducks by this fraction and dulls to the astral cutoff: the physical world recedes.</summary>
        public float astralWorldDuck = 0.65f;
        public float worldBedCutoffHz = 900f;
        public float astralWorldCutoffHz = 260f;
        public float worldBedLevel = 0.035f;
        /// <summary>Horizon Sanctuary: the waves hush by this fraction while a shared memory forms (scaled by how far it has formed).</summary>
        public float sanctuaryMemoryBedDuck = 0.6f;

        // ----- Personal theme (reinforcement system: grows with practice, all stems at the Bindu) -----

        /// <summary>Pentatonic voices above the drone that fade in as practice grows. Until the Practice Profile
        /// lands this follows <c>SoundscapeDirector.SetPracticeLevel</c> (default 0).</summary>
        public float[] themeRatios = { 3f, 4f, 9f / 2f, 5f, 6f };
        public float themeLevel = 0.25f;
        /// <summary>At the Bindu (Radiant) every theme voice plays, whatever the practice level.</summary>
        public bool fullThemeAtRadiant = true;

        // ----- One-shot cues (click-out, choices, knots, band changes) -----

        public float cueLevel = 0.09f;
        /// <summary>Reactive cues are softer: dissonance is information, never a punishment.</summary>
        public float reactiveCueScale = 0.6f;
        /// <summary>Paced-breath chime; very quiet so it never nags.</summary>
        public float breathCueScale = 0.25f;
        public int maxConcurrentCueNotes = 24;
        /// <summary>Tones on each breath in and out (hold B). Soft, but clearly there: Mike asked for a pleasant tone (Dec 13).</summary>
        public float breathToneScale = 0.55f;
        /// <summary>Breath turn dings (ring turns in to out and back) relative to cueLevel: clearly heard, short.</summary>
        public float breathTurnScale = 0.7f;

        // ----- Music (generative pads and bell melody under the tone layer; Mike, Dec 13: like the Expand app) -----

        /// <summary>Pad level (four slow voices walking the mood's chord loop).</summary>
        public float musicPadLevel = 0.06f;
        /// <summary>Bell melody level.</summary>
        public float musicMelodyLevel = 0.1f;
        /// <summary>Pad low-pass, Hz: warm, never bright.</summary>
        public float musicPadCutoffHz = 1400f;
        /// <summary>Seconds for the pad to crossfade to a new chord.</summary>
        public float musicChordCrossfadeSeconds = 3f;
        /// <summary>Stereo echo on the bells: delay (s), feedback and wet mix. Gives the dry sines a room to ring in.</summary>
        public float musicEchoSeconds = 0.42f;
        public float musicEchoFeedback = 0.38f;
        public float musicEchoMix = 0.35f;
        /// <summary>Music fades to this share of its level in the pause menu and to this share while clicked out.</summary>
        public float musicPausedLevel = 0.35f;
        public float musicAstralLevel = 0.7f;

        // ----- Knot hum (3D, astral only) -----

        public float knotHumLevel = 0.04f;
        public float knotHumMaxDistance = 18f;
        public int maxKnotVoices = 4;
        /// <summary>Seconds for an untangled knot's hum to resolve to a fifth and fade.</summary>
        public float knotResolveSeconds = 3f;

        // ----- Scenes -----

        /// <summary>Per-scene key and world bed. Scenes not listed use the first entry's root and no bed.</summary>
        public SceneSoundProfile[] sceneProfiles =
        {
            new SceneSoundProfile("Marketplace", 110f, 1f),       // A2, crowd murmur
            new SceneSoundProfile("MirrorChamber", 98f, 0f),      // G2, quiet room
            new SceneSoundProfile("HorizonSanctuary", 87.31f, 0.4f), // F2, soft shoreline wash
            new SceneSoundProfile("BinduSingularity", 130.81f, 0f),  // C3
            new SceneSoundProfile("AkashicRecord", 116.54f, 0f),     // A#2
        };

        /// <summary>
        /// Scenes added after the AudioTuning asset was saved (its serialized list wins over the initializer above).
        /// Lives 3 to 7 refine the Stage's bed per set through SoundHub.
        /// </summary>
        static readonly SceneSoundProfile[] LaterScenes =
        {
            new SceneSoundProfile("Stage", 103.83f, 0.4f),   // G#2
            new SceneSoundProfile("Title", 130.81f, 0f),     // C3, the Bindu's key
        };

        public SceneSoundProfile ProfileFor(string sceneName)
        {
            foreach (var p in sceneProfiles)
                if (p.scene == sceneName) return p;
            foreach (var p in LaterScenes)
                if (p.scene == sceneName) return p;
            float root = sceneProfiles.Length > 0 ? sceneProfiles[0].rootHz : 110f;
            return new SceneSoundProfile(sceneName, root, 0f);
        }
    }

    [Serializable]
    public struct SceneSoundProfile
    {
        public string scene;
        public float rootHz;
        /// <summary>0..1 level of the scene's world bed (crowd, room, sea), before the astral duck.</summary>
        public float worldBed;

        public SceneSoundProfile(string scene, float rootHz, float worldBed)
        {
            this.scene = scene;
            this.rootHz = rootHz;
            this.worldBed = worldBed;
        }
    }
}
