using System.Collections.Concurrent;
using Awakening.Core;

namespace Awakening.Audio
{
    /// <summary>
    /// The music layer: a warm four-voice pad that crossfades from chord to chord, and soft bells with a stereo
    /// echo, both written by <see cref="MusicComposer"/> on the main thread. Sits under and around the tone layer,
    /// so the binaural beat is never the only thing the player hears (Mike, Dec 13).
    ///
    /// Two pad banks crossfade (no pitch glides). Bells come through a lock-free queue into a fixed pool.
    /// The echo buffers are allocated once, on the main thread; nothing allocates on the audio thread.
    /// </summary>
    public sealed class MusicVoice : ProceduralVoice
    {
        const int PadVoices = 4, BellPool = 16;
        const int MaxEchoSamples = 192000; // 2 s at 96 kHz

        struct Bell
        {
            public double phase, phase2, phase3, hz;
            public float time, gain, attack, decay, panL, panR;
            public bool active;
        }

        // Main thread -> audio thread.
        internal float targetPadGain, targetMelodyGain, padCutoffHz = 1400f, crossfadeSeconds = 3f;
        internal float echoSeconds = 0.42f, echoFeedback = 0.38f, echoMix = 0.35f;
        readonly float[] _pendingChord = new float[PadVoices];
        volatile int _chordVersion;
        readonly ConcurrentQueue<Bell> _requests = new ConcurrentQueue<Bell>();

        // Audio thread.
        readonly double[,] _bankHz = new double[2, PadVoices];
        readonly double[,] _bankPhase = new double[2, PadVoices * 2];
        readonly float[] _bankGain = new float[2];
        int _activeBank, _seenVersion;
        float _padGain, _melodyGain, _lpL, _lpR;
        readonly Bell[] _bells = new Bell[BellPool];
        float[] _echoL, _echoR;
        int _echoPos;

        protected override void Awake()
        {
            base.Awake();
            _echoL = new float[MaxEchoSamples];
            _echoR = new float[MaxEchoSamples];
        }

        /// <summary>Main thread: the pad's next chord, as frequencies in Hz.</summary>
        public void SetChord(float[] ratios, float rootHz)
        {
            for (int i = 0; i < PadVoices; i++) _pendingChord[i] = ratios[i % ratios.Length] * rootHz;
            _chordVersion++;
        }

        /// <summary>Main thread: start a bell.</summary>
        public void Ring(in MusicNote note, float rootHz)
        {
            if (_requests.Count > 8) return;
            double angle = (note.pan + 1.0) * 0.25 * System.Math.PI;
            _requests.Enqueue(new Bell
            {
                hz = rootHz * note.ratio,
                gain = note.gain,
                attack = System.Math.Max(0.005f, note.attack),
                decay = System.Math.Max(0.2f, note.decay),
                panL = (float)System.Math.Cos(angle) * 1.4142f,
                panR = (float)System.Math.Sin(angle) * 1.4142f,
                active = true,
            });
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (_echoL == null) return;
            double sr = SampleRate;
            float dt = (float)(1.0 / sr);

            if (_seenVersion != _chordVersion)
            {
                _seenVersion = _chordVersion;
                int next = 1 - _activeBank;
                for (int v = 0; v < PadVoices; v++) _bankHz[next, v] = _pendingChord[v];
                _activeBank = next;
            }
            while (_requests.TryDequeue(out var b))
            {
                for (int n = 0; n < _bells.Length; n++)
                {
                    if (_bells[n].active) continue;
                    _bells[n] = b;
                    break;
                }
            }

            float kGain = Glide(1.5, sr), kFade = Glide(System.Math.Max(0.2, crossfadeSeconds) / 3.0, sr);
            float kLp = LowPass(padCutoffHz, sr);
            float tPad = targetPadGain, tMel = targetMelodyGain;
            int echoLen = System.Math.Max(1, System.Math.Min(MaxEchoSamples - 1, (int)(echoSeconds * sr)));
            int echoLenR = System.Math.Max(1, System.Math.Min(MaxEchoSamples - 1, (int)(echoSeconds * 1.37 * sr)));
            float fb = echoFeedback, mix = echoMix;
            double detune = 1.0017; // about 3 cents: a slow chorus between each voice's two oscillators

            for (int i = 0; i < data.Length; i += channels)
            {
                _padGain += (tPad - _padGain) * kGain;
                _melodyGain += (tMel - _melodyGain) * kGain;
                _bankGain[_activeBank] += (1f - _bankGain[_activeBank]) * kFade;
                _bankGain[1 - _activeBank] += (0f - _bankGain[1 - _activeBank]) * kFade;

                // Pad: two banks, each voice two slightly detuned sines with a soft second harmonic.
                float padL = 0f, padR = 0f;
                for (int bank = 0; bank < 2; bank++)
                {
                    float g = _bankGain[bank];
                    if (g < 1e-4f) continue;
                    for (int v = 0; v < PadVoices; v++)
                    {
                        double hz = _bankHz[bank, v];
                        if (hz <= 0.0) continue;
                        int a = v * 2;
                        _bankPhase[bank, a] = FastSine.Advance(_bankPhase[bank, a], hz / detune, sr);
                        _bankPhase[bank, a + 1] = FastSine.Advance(_bankPhase[bank, a + 1], hz * detune, sr);
                        float s1 = FastSine.Cycles(_bankPhase[bank, a]) + 0.2f * FastSine.Cycles(_bankPhase[bank, a] * 2.0);
                        float s2 = FastSine.Cycles(_bankPhase[bank, a + 1]) + 0.2f * FastSine.Cycles(_bankPhase[bank, a + 1] * 2.0);
                        padL += s1 * g;
                        padR += s2 * g;
                    }
                }
                _lpL += (padL - _lpL) * kLp;
                _lpR += (padR - _lpR) * kLp;
                float pg = _padGain * 0.25f;

                // Bells: a sine with a faint octave and a faint twelfth, struck then ringing out.
                float bl = 0f, br = 0f;
                for (int n = 0; n < _bells.Length; n++)
                {
                    if (!_bells[n].active) continue;
                    ref var bell = ref _bells[n];
                    float t = bell.time;
                    float env = t < bell.attack ? t / bell.attack : Decay((t - bell.attack) / bell.decay);
                    bell.time += dt;
                    if (t > bell.attack + bell.decay) { bell.active = false; continue; }
                    float s = FastSine.Cycles(bell.phase) + 0.18f * FastSine.Cycles(bell.phase2) + 0.06f * FastSine.Cycles(bell.phase3);
                    bell.phase = FastSine.Advance(bell.phase, bell.hz, sr);
                    bell.phase2 = FastSine.Advance(bell.phase2, bell.hz * 2.0, sr);
                    bell.phase3 = FastSine.Advance(bell.phase3, bell.hz * 3.0, sr);
                    s *= env * bell.gain;
                    bl += s * bell.panL;
                    br += s * bell.panR;
                }
                bl *= _melodyGain;
                br *= _melodyGain;

                // Stereo echo (ping-pong lengths differ per ear for width).
                int rl = _echoPos - echoLen; if (rl < 0) rl += MaxEchoSamples;
                int rr = _echoPos - echoLenR; if (rr < 0) rr += MaxEchoSamples;
                float el = _echoL[rl], er = _echoR[rr];
                _echoL[_echoPos] = bl + er * fb;
                _echoR[_echoPos] = br + el * fb;
                if (++_echoPos >= MaxEchoSamples) _echoPos = 0;

                float outL = _lpL * pg + bl + el * mix;
                float outR = _lpR * pg + br + er * mix;
                if (channels >= 2)
                {
                    data[i] += outL;
                    data[i + 1] += outR;
                }
                else
                {
                    data[i] += (outL + outR) * 0.5f;
                }
            }
        }

        static float Decay(float x)
        {
            if (x >= 1f) return 0f;
            float k = 1f - x;
            return k * k * k;
        }
    }
}
