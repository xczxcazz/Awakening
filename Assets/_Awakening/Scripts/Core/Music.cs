using System;
using System.Collections.Generic;

namespace Awakening.Core
{
    /// <summary>The colour of a scene's music. Keys and densities are in <see cref="MusicComposer"/>.</summary>
    public enum MusicMood
    {
        /// <summary>Daylight, bright major pentatonic (Marketplace, council chamber, the banyan).</summary>
        Day,
        /// <summary>Night, minor pentatonic, sparser (Mira's room, the observatory).</summary>
        Night,
        /// <summary>Gentle and low, major, unhurried (the shore, Dov's room, Nani's garden).</summary>
        Tender,
        /// <summary>Open fifths and long silences (the Bindu, the Akashic review, the title).</summary>
        Open,
    }

    /// <summary>One melody or chord bell to start now. Frequency = scene root x ratio.</summary>
    public struct MusicNote
    {
        public float ratio;
        public float gain;
        public float attack;
        public float decay;
        /// <summary>-1 left .. 1 right.</summary>
        public float pan;
    }

    /// <summary>
    /// Generative ambient music under the binaural layer (Mike, Dec 13: like the Expand app, the beat should sit
    /// inside music and ambience, not play alone). Engine-free and deterministic per seed, so it is tested in dotnet.
    ///
    /// A slow pad walks a four-chord loop in the mood's key; a bell melody random-walks the pentatonic scale over it,
    /// with plenty of rests. Higher Resonance bands play a little more; nothing ever reads as a score.
    /// All timing is in real seconds; the composer stands still while the game is paused.
    /// </summary>
    public sealed class MusicComposer
    {
        static readonly float[] MajorPenta = { 1f, 9f / 8f, 5f / 4f, 3f / 2f, 5f / 3f };
        static readonly float[] MinorPenta = { 1f, 6f / 5f, 4f / 3f, 3f / 2f, 9f / 5f };
        static readonly float[] OpenScale = { 1f, 9f / 8f, 3f / 2f, 5f / 3f, 15f / 8f };

        // Four-voice pad chords as ratios to the root (voiced around one octave above it).
        static readonly float[][] MajorLoop =
        {
            new[] { 1f, 3f / 2f, 2f, 5f / 2f },          // I
            new[] { 5f / 6f, 5f / 4f, 5f / 3f, 5f / 2f }, // vi
            new[] { 2f / 3f, 4f / 3f, 5f / 3f, 2f },      // IV
            new[] { 3f / 4f, 9f / 8f, 3f / 2f, 15f / 8f },// V
        };

        static readonly float[][] MinorLoop =
        {
            new[] { 1f, 6f / 5f, 3f / 2f, 2f },           // i
            new[] { 4f / 5f, 6f / 5f, 8f / 5f, 2f },      // VI
            new[] { 2f / 3f, 4f / 3f, 8f / 5f, 2f },      // iv
            new[] { 9f / 10f, 6f / 5f, 3f / 2f, 9f / 5f },// VII
        };

        static readonly float[][] OpenLoop =
        {
            new[] { 1f, 3f / 2f, 2f, 3f },
            new[] { 9f / 8f, 3f / 2f, 9f / 4f, 3f },
            new[] { 1f, 3f / 2f, 15f / 8f, 3f },
            new[] { 5f / 6f, 5f / 4f, 2f, 5f / 2f },
        };

        /// <summary>Chance of a melody note on each beat, by band (Fractured..Radiant).</summary>
        static readonly float[] DensityByBand = { 0.14f, 0.22f, 0.32f, 0.42f, 0.48f, 0.4f };

        public const float BeatSeconds = 1.1f;
        public const int BeatsPerChord = 8;
        public const int ScaleDegrees = 10; // two octaves of pentatonic

        uint _seed;
        float _beatClock;
        int _beat, _chord, _degree = 4;
        MusicMood _mood;

        public MusicComposer(int seed)
        {
            _seed = (uint)seed * 2654435761u + 1u;
        }

        public int ChordIndex => _chord;
        public MusicMood Mood => _mood;

        public float[] Chord => LoopFor(_mood)[_chord];

        public static float[] ScaleFor(MusicMood m) => m == MusicMood.Night ? MinorPenta : m == MusicMood.Open ? OpenScale : MajorPenta;

        static float[][] LoopFor(MusicMood m) => m == MusicMood.Night ? MinorLoop : m == MusicMood.Open ? OpenLoop : MajorLoop;

        /// <summary>Melody ratio for a scale degree 0..9 (two octaves, starting two octaves above the root).</summary>
        public static float RatioFor(MusicMood m, int degree)
        {
            var scale = ScaleFor(m);
            int d = Math.Max(0, Math.Min(ScaleDegrees - 1, degree));
            return scale[d % scale.Length] * (d < scale.Length ? 4f : 8f);
        }

        public static float Density(MusicMood m, ResonanceBand band)
        {
            float d = DensityByBand[(int)band];
            switch (m)
            {
                case MusicMood.Night: return d * 0.8f;
                case MusicMood.Tender: return d * 0.85f;
                case MusicMood.Open: return d * 0.55f;
                default: return d;
            }
        }

        /// <summary>
        /// Advance the music by <paramref name="dt"/> real seconds and add any notes that start now to
        /// <paramref name="started"/>. Returns true when the pad chord changed.
        /// </summary>
        public bool Tick(float dt, MusicMood mood, ResonanceBand band, bool paused, List<MusicNote> started)
        {
            if (paused || dt <= 0f) return false;
            bool chordChanged = false;
            if (mood != _mood)
            {
                _mood = mood;
                chordChanged = true;
            }
            _beatClock += Math.Min(dt, 1f);
            while (_beatClock >= BeatSeconds)
            {
                _beatClock -= BeatSeconds;
                _beat++;
                int perChord = mood == MusicMood.Open ? BeatsPerChord + 4 : BeatsPerChord;
                if (_beat % perChord == 0)
                {
                    _chord = (_chord + 1) % LoopFor(mood).Length;
                    chordChanged = true;
                    // A soft low bell marks the change, an octave over the chord's lowest note.
                    started?.Add(new MusicNote { ratio = LoopFor(mood)[_chord][0] * 2f, gain = 0.45f, attack = 0.08f, decay = 5f, pan = 0f });
                    continue;
                }
                if (Next01() >= Density(mood, band)) continue;
                // Random walk, mostly by step, sometimes a leap of a third; lean back toward the middle.
                float r = Next01();
                int step = r < 0.4f ? -1 : r < 0.8f ? 1 : r < 0.9f ? -2 : 2;
                if (_degree <= 1) step = Math.Abs(step);
                if (_degree >= ScaleDegrees - 2) step = -Math.Abs(step);
                _degree = Math.Max(0, Math.Min(ScaleDegrees - 1, _degree + step));
                started?.Add(new MusicNote
                {
                    ratio = RatioFor(mood, _degree),
                    gain = 0.55f + 0.45f * Next01(),
                    attack = 0.02f,
                    decay = 2.5f + 1.5f * Next01(),
                    pan = (Next01() * 2f - 1f) * 0.45f,
                });
            }
            return chordChanged;
        }

        float Next01()
        {
            _seed ^= _seed << 13;
            _seed ^= _seed >> 17;
            _seed ^= _seed << 5;
            return (_seed >> 8) * (1f / 16777216f);
        }
    }

    /// <summary>
    /// What scenes ask of the sound, without referencing the audio assembly (Gameplay cannot see Audio).
    /// Scenes call <see cref="SetScene"/> once when built and <see cref="Play"/> for one-shot cues; the soundscape listens.
    /// A scene setting is tied to the scene's name, so a scene that sets nothing gets its defaults back.
    /// </summary>
    public static class SoundHub
    {
        public struct SceneSound
        {
            public string scene;
            public MusicMood mood;
            /// <summary>World bed 0..1, or below zero to keep the tuning's value.</summary>
            public float worldBed;
            /// <summary>The scene wants a soundscape even without a Resonance system (title, Akashic review).</summary>
            public bool standalone;
        }

        static SceneSound s_scene;
        static bool s_hasScene;

        /// <summary>A scene asked for a cue.</summary>
        public static event Action<SoundCue> CueRequested;
        /// <summary>A scene described its sound (the soundscape installs itself for standalone scenes).</summary>
        public static event Action SceneSet;

        public static void Play(SoundCue cue) => CueRequested?.Invoke(cue);

        public static void SetScene(string sceneName, MusicMood mood, float worldBed = -1f, bool standalone = false)
        {
            s_scene = new SceneSound { scene = sceneName, mood = mood, worldBed = worldBed, standalone = standalone };
            s_hasScene = true;
            SceneSet?.Invoke();
        }

        /// <summary>The setting for this scene, if the scene made one.</summary>
        public static bool TryGet(string sceneName, out SceneSound sound)
        {
            sound = s_scene;
            return s_hasScene && s_scene.scene == sceneName;
        }

        /// <summary>Default mood when a scene says nothing.</summary>
        public static MusicMood DefaultMood(string sceneName)
        {
            switch (sceneName)
            {
                case "MirrorChamber": return MusicMood.Night;
                case "HorizonSanctuary": return MusicMood.Tender;
                case "BinduSingularity":
                case "AkashicRecord":
                case "Title": return MusicMood.Open;
                default: return MusicMood.Day;
            }
        }

        /// <summary>Fast Enter Play Mode skips domain reload: the Audio assembly calls this from its own reset.</summary>
        public static void Reset()
        {
            s_hasScene = false;
            s_scene = default;
            CueRequested = null;
            SceneSet = null;
        }
    }
}
