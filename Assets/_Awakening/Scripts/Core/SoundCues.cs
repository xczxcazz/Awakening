namespace Awakening.Core
{
    /// <summary>One-shot cues the soundscape plays on game events. Any scene can request one.</summary>
    public enum SoundCue
    {
        /// <summary>Leaving the body: a rising, airy arpeggio.</summary>
        ClickOut,
        /// <summary>Returning to the body: the same notes settling downward.</summary>
        ClickIn,
        /// <summary>Patient, informed-compassion or self-compassion act: a warm major bell.</summary>
        Compassion,
        /// <summary>A knot untangled or a heavy form dissolved: a slow harmonic-series crescendo.</summary>
        Release,
        /// <summary>Reactive, aggressive or harmful words: a soft, low, muffled rub. Information, not punishment.</summary>
        Reactive,
        /// <summary>Resonance moved up a band: a rising fifth.</summary>
        BandRise,
        /// <summary>Resonance moved down a band: a soft falling minor third.</summary>
        BandFall,
        /// <summary>A paced breath cycle completed: a barely-there octave chime.</summary>
        BreathPaced,
        /// <summary>Breathing in (B pressed): a soft tone that swells upward. Never a breathing sound (Mike, Dec 13).</summary>
        BreathIn,
        /// <summary>Breathing out (B released): the same tones settling downward.</summary>
        BreathOut,
        /// <summary>A heavy thought drifts back (Mirror Chamber): a low, soft minor third. Information, not alarm.</summary>
        ThoughtStirs,
        /// <summary>A small light freed (a thought gone, a mote added): two quick high chimes.</summary>
        Sparkle,
        /// <summary>Crossing a threshold (through the mirror, into the hall): a long rising harmonic arpeggio.</summary>
        Threshold,
        /// <summary>The breath ring turns from in to out: one clear, bright ding (Mike, Dec 13: make the turn audible).</summary>
        BreathTurnOut,
        /// <summary>The breath ring turns from out to in: the same ding a fourth lower, so the two turns are told apart.</summary>
        BreathTurnIn,
    }

    /// <summary>One sine partial of a cue: frequency as a ratio to the scene root, with a simple attack/decay envelope.</summary>
    public readonly struct CueNote
    {
        public readonly float ratio;
        public readonly float gain;
        public readonly float delay;
        public readonly float attack;
        public readonly float decay;
        /// <summary>-1 left .. 1 right.</summary>
        public readonly float pan;

        public CueNote(float ratio, float gain, float delay, float attack, float decay, float pan = 0f)
        {
            this.ratio = ratio;
            this.gain = gain;
            this.delay = delay;
            this.attack = attack;
            this.decay = decay;
            this.pan = pan;
        }

        public float EndTime => delay + attack + decay;

        /// <summary>Envelope at <paramref name="t"/> seconds after the cue starts: linear attack, exponential-like decay.</summary>
        public float Envelope(float t)
        {
            float local = t - delay;
            if (local < 0f) return 0f;
            if (local < attack) return gain * (local / attack);
            float d = (local - attack) / decay;
            if (d >= 1f) return 0f;
            float k = 1f - d;
            return gain * k * k * k;
        }
    }

    /// <summary>Cue voicings. Ratios are relative to the scene root, so cues sit in the scene's key.</summary>
    public static class CueLibrary
    {
        static readonly CueNote[][] Cues =
        {
            // ClickOut: 4-5-6-8 rising, panned outward, long airy tails.
            new[]
            {
                new CueNote(4f, 0.5f, 0.00f, 0.02f, 1.8f, -0.3f),
                new CueNote(5f, 0.45f, 0.07f, 0.02f, 1.8f, 0.3f),
                new CueNote(6f, 0.4f, 0.14f, 0.02f, 1.9f, -0.5f),
                new CueNote(8f, 0.35f, 0.21f, 0.02f, 2.2f, 0.5f),
            },
            // ClickIn: 8-6-5-4 settling, centred.
            new[]
            {
                new CueNote(8f, 0.3f, 0.00f, 0.02f, 1.2f, 0.2f),
                new CueNote(6f, 0.35f, 0.06f, 0.02f, 1.2f, -0.2f),
                new CueNote(5f, 0.4f, 0.12f, 0.02f, 1.3f, 0.1f),
                new CueNote(4f, 0.5f, 0.18f, 0.03f, 1.6f, 0f),
            },
            // Compassion: major triad bell over the octave, a breath of delay between notes.
            new[]
            {
                new CueNote(2f, 0.45f, 0.00f, 0.03f, 2.4f, 0f),
                new CueNote(5f / 2f, 0.4f, 0.09f, 0.03f, 2.4f, -0.25f),
                new CueNote(3f, 0.4f, 0.18f, 0.03f, 2.6f, 0.25f),
                new CueNote(4f, 0.25f, 0.30f, 0.05f, 2.8f, 0f),
            },
            // Release: harmonic series 2..8, slow swell, the reinforcement crescendo.
            new[]
            {
                new CueNote(2f, 0.5f, 0.0f, 0.6f, 3.0f, 0f),
                new CueNote(3f, 0.42f, 0.25f, 0.6f, 3.0f, -0.3f),
                new CueNote(4f, 0.38f, 0.50f, 0.6f, 3.0f, 0.3f),
                new CueNote(5f, 0.34f, 0.75f, 0.6f, 3.0f, -0.5f),
                new CueNote(6f, 0.3f, 1.00f, 0.6f, 3.0f, 0.5f),
                new CueNote(8f, 0.26f, 1.25f, 0.6f, 3.0f, 0f),
            },
            // Reactive: root and a semitone above, low and short. The drone carries the lasting dissonance.
            new[]
            {
                new CueNote(1f, 0.55f, 0.0f, 0.04f, 1.1f, 0f),
                new CueNote(16f / 15f, 0.5f, 0.0f, 0.04f, 1.1f, 0f),
            },
            // BandRise: a fifth, rising.
            new[]
            {
                new CueNote(2f, 0.4f, 0.0f, 0.15f, 2.0f, -0.2f),
                new CueNote(3f, 0.4f, 0.35f, 0.15f, 2.4f, 0.2f),
            },
            // BandFall: a minor third, falling, soft.
            new[]
            {
                new CueNote(12f / 5f, 0.3f, 0.0f, 0.2f, 1.6f, 0.1f),
                new CueNote(2f, 0.3f, 0.4f, 0.2f, 1.8f, -0.1f),
            },
            // BreathPaced: one octave chime.
            new[]
            {
                new CueNote(4f, 0.6f, 0.0f, 0.08f, 1.4f, 0f),
            },
            // BreathIn: root, fifth, octave swelling in one after another, like filling up.
            new[]
            {
                new CueNote(2f, 0.5f, 0.0f, 1.2f, 2.6f, -0.15f),
                new CueNote(3f, 0.4f, 0.5f, 1.1f, 2.6f, 0.15f),
                new CueNote(4f, 0.3f, 1.0f, 1.0f, 2.8f, 0f),
            },
            // BreathOut: octave, fifth, root, settling.
            new[]
            {
                new CueNote(4f, 0.3f, 0.0f, 0.3f, 2.6f, 0f),
                new CueNote(3f, 0.4f, 0.4f, 0.3f, 2.8f, 0.15f),
                new CueNote(2f, 0.5f, 0.8f, 0.4f, 3.2f, -0.15f),
            },
            // ThoughtStirs: a soft low minor third, slow to arrive.
            new[]
            {
                new CueNote(1f, 0.5f, 0.0f, 0.5f, 2.0f, -0.2f),
                new CueNote(6f / 5f, 0.4f, 0.3f, 0.5f, 2.0f, 0.2f),
            },
            // Sparkle: two quick high chimes.
            new[]
            {
                new CueNote(6f, 0.4f, 0.0f, 0.01f, 0.9f, -0.4f),
                new CueNote(8f, 0.35f, 0.12f, 0.01f, 1.1f, 0.4f),
            },
            // Threshold: harmonic series rising slowly to the high octave.
            new[]
            {
                new CueNote(2f, 0.45f, 0.0f, 0.6f, 3.4f, 0f),
                new CueNote(3f, 0.4f, 0.3f, 0.6f, 3.4f, -0.3f),
                new CueNote(4f, 0.36f, 0.6f, 0.6f, 3.4f, 0.3f),
                new CueNote(5f, 0.32f, 0.9f, 0.6f, 3.3f, -0.5f),
                new CueNote(6f, 0.28f, 1.2f, 0.6f, 3.2f, 0.5f),
                new CueNote(8f, 0.3f, 1.4f, 0.6f, 3.0f, 0f),
            },
            // BreathTurnOut: a struck bell, the octave above the melody's range with a faint upper partial.
            new[]
            {
                new CueNote(8f, 0.6f, 0.0f, 0.005f, 1.3f, 0f),
                new CueNote(16f, 0.12f, 0.0f, 0.005f, 0.5f, 0f),
            },
            // BreathTurnIn: the same bell a fourth lower.
            new[]
            {
                new CueNote(6f, 0.6f, 0.0f, 0.005f, 1.3f, 0f),
                new CueNote(12f, 0.12f, 0.0f, 0.005f, 0.5f, 0f),
            },
        };

        public static CueNote[] Notes(SoundCue cue) => Cues[(int)cue];

        public static int Count => Cues.Length;

        /// <summary>Which cue a tagged act plays, if any. Neutral acts are silent.</summary>
        public static bool TryCueForAct(ResonanceAct act, out SoundCue cue)
        {
            switch (act)
            {
                case ResonanceAct.Patient:
                case ResonanceAct.InformedCompassion:
                case ResonanceAct.SelfCompassion:
                case ResonanceAct.InformedSelfCompassion:
                    cue = SoundCue.Compassion;
                    return true;
                case ResonanceAct.Reactive:
                case ResonanceAct.Aggressive:
                case ResonanceAct.Harm:
                    cue = SoundCue.Reactive;
                    return true;
                default:
                    cue = default;
                    return false;
            }
        }

        /// <summary>
        /// The breath guide's turns from its pacing phase (0..1, in for the first half, out for the second) on two
        /// frames in a row: crossing the middle is the turn to breathing out, wrapping round is the turn back in.
        /// </summary>
        public static bool TryBreathTurn(float previousPhase01, float phase01, out SoundCue cue)
        {
            if (previousPhase01 < 0.5f && phase01 >= 0.5f) { cue = SoundCue.BreathTurnOut; return true; }
            if (phase01 < previousPhase01 && previousPhase01 - phase01 > 0.5f) { cue = SoundCue.BreathTurnIn; return true; }
            cue = default;
            return false;
        }

        /// <summary>Level multiplier for a cue from the tuning (reactive and breath cues sit lower).</summary>
        public static float LevelFor(SoundCue cue, AudioTuning t)
        {
            switch (cue)
            {
                case SoundCue.Reactive:
                case SoundCue.BandFall:
                    return t.cueLevel * t.reactiveCueScale;
                case SoundCue.BreathPaced:
                    return t.cueLevel * t.breathCueScale;
                case SoundCue.BreathIn:
                case SoundCue.BreathOut:
                    return t.cueLevel * t.breathToneScale;
                case SoundCue.ThoughtStirs:
                    return t.cueLevel * t.reactiveCueScale;
                case SoundCue.BreathTurnOut:
                case SoundCue.BreathTurnIn:
                    return t.cueLevel * t.breathTurnScale;
                default:
                    return t.cueLevel;
            }
        }
    }
}
