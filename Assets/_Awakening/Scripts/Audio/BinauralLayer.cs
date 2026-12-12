using Awakening.Core;

namespace Awakening.Audio
{
    /// <summary>
    /// The tone layer. Project rule: ON by default, with an opt-out in settings.
    ///
    /// Headphones: a pure carrier in each ear, the right ear higher by the beat frequency (prototype: 200 / 206 Hz),
    /// so the beat forms between the ears. Speakers or a mono device: isochronic pulses instead, one carrier
    /// gated smoothly at the beat frequency, which works without separate ears. The two modes crossfade.
    ///
    /// The beat follows the Resonance band and drifts deeper on click-out (see <see cref="AudioTuning"/>).
    /// Player-facing text calls this a tone layer or ambient layer and makes no health claims.
    /// </summary>
    public sealed class BinauralLayer : ProceduralVoice
    {
        protected override bool BypassEffects => true;
        protected override int Priority => 0; // never virtualized

        // Main thread -> audio thread.
        internal float targetBinaural, targetIsochronic, targetCarrierHz = 200f, targetBeatHz = 6f;
        internal float beatGlideSeconds = 6f, modeCrossfadeSeconds = 0.8f;

        // Audio thread.
        double _phaseL, _phaseR, _phaseGate;
        float _binaural, _isochronic, _carrier = 200f, _beat = 6f;

        void OnAudioFilterRead(float[] data, int channels)
        {
            double sr = SampleRate;
            float kMode = Glide(modeCrossfadeSeconds, sr);
            float kBeat = Glide(beatGlideSeconds, sr);
            float kCarrier = Glide(1.0, sr);
            float tB = targetBinaural, tI = targetIsochronic, tC = targetCarrierHz, tBeat = targetBeatHz;
            bool stereo = channels >= 2;
            if (!stereo)
            {
                // Mono output: binaural beats are impossible, so whatever was meant for them pulses instead.
                tI += tB;
                tB = 0f;
            }

            for (int i = 0; i < data.Length; i += channels)
            {
                _binaural += (tB - _binaural) * kMode;
                _isochronic += (tI - _isochronic) * kMode;
                _beat += (tBeat - _beat) * kBeat;
                _carrier += (tC - _carrier) * kCarrier;

                if (_binaural < 1e-5f && _isochronic < 1e-5f)
                {
                    for (int c = 0; c < channels; c++) data[i + c] = 0f;
                    continue;
                }

                float left = FastSine.Cycles(_phaseL);
                float right = FastSine.Cycles(_phaseR);
                // Raised-cosine gate: soft pulses, no hard edges.
                float gate = 0.5f - 0.5f * FastSine.Cycles(_phaseGate + 0.25);
                float iso = left * gate * _isochronic;

                _phaseL = FastSine.Advance(_phaseL, _carrier, sr);
                _phaseR = FastSine.Advance(_phaseR, _carrier + _beat, sr);
                _phaseGate = FastSine.Advance(_phaseGate, _beat, sr);

                if (stereo)
                {
                    data[i] = left * _binaural + iso;
                    data[i + 1] = right * _binaural + iso;
                    for (int c = 2; c < channels; c++) data[i + c] = 0f;
                }
                else
                {
                    data[i] = iso;
                }
            }
        }
    }
}
