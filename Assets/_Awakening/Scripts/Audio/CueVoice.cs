using System.Collections.Concurrent;
using Awakening.Core;

namespace Awakening.Audio
{
    /// <summary>
    /// One-shot cues (click-out, compassion, release, band changes, paced breath) rendered as soft sine bells
    /// from <see cref="CueLibrary"/>. Requests cross to the audio thread through a lock-free queue; notes play
    /// from a fixed pool, so nothing allocates while audio runs.
    /// </summary>
    public sealed class CueVoice : ProceduralVoice
    {
        struct Request
        {
            public SoundCue cue;
            public float level;
            public float rootHz;
        }

        struct Note
        {
            public CueNote def;
            public double phase, phase2;
            public double hz;
            public float time, level, panL, panR;
            public bool active;
        }

        readonly ConcurrentQueue<Request> _requests = new ConcurrentQueue<Request>();
        Note[] _notes = new Note[24];

        internal void SetPolyphony(int notes)
        {
            if (notes > 0 && notes != _notes.Length) _notes = new Note[notes]; // main thread, before playback starts
        }

        /// <summary>Main thread. Queues a cue at the given level in the scene's key.</summary>
        public void Play(SoundCue cue, float level, float rootHz)
        {
            if (level <= 0f || _requests.Count > 16) return; // a burst of events never piles up
            _requests.Enqueue(new Request { cue = cue, level = level, rootHz = rootHz });
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            var notes = _notes;
            while (_requests.TryDequeue(out var req)) Spawn(notes, req);

            double sr = SampleRate;
            float dt = (float)(1.0 / sr);
            for (int n = 0; n < notes.Length; n++)
            {
                if (!notes[n].active) continue;
                ref var note = ref notes[n];
                for (int i = 0; i < data.Length; i += channels)
                {
                    if (note.time > note.def.EndTime) break;
                    float env = note.def.Envelope(note.time);
                    note.time += dt;
                    // A sine with a faint octave: bell-like, with nothing rough to it.
                    float s = (FastSine.Cycles(note.phase) + 0.15f * FastSine.Cycles(note.phase2)) * env * note.level;
                    note.phase = FastSine.Advance(note.phase, note.hz, sr);
                    note.phase2 = FastSine.Advance(note.phase2, note.hz * 2.0, sr);
                    if (channels >= 2)
                    {
                        data[i] += s * note.panL;
                        data[i + 1] += s * note.panR;
                    }
                    else
                    {
                        data[i] += s;
                    }
                }
                if (note.time > note.def.EndTime) note.active = false;
            }
        }

        static void Spawn(Note[] notes, in Request req)
        {
            var defs = CueLibrary.Notes(req.cue);
            int slot = 0;
            foreach (var def in defs)
            {
                while (slot < notes.Length && notes[slot].active) slot++;
                if (slot >= notes.Length) return; // pool full: drop the rest of this cue
                // Constant-power pan.
                double angle = (def.pan + 1.0) * 0.25 * System.Math.PI;
                notes[slot] = new Note
                {
                    def = def,
                    hz = req.rootHz * def.ratio,
                    level = req.level,
                    panL = (float)System.Math.Cos(angle) * 1.4142f,
                    panR = (float)System.Math.Sin(angle) * 1.4142f,
                    active = true,
                };
            }
        }
    }
}
