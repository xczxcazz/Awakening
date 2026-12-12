using Awakening.Core;

namespace Awakening.Audio
{
    /// <summary>
    /// The physical world's bed: band-limited noise with a slow, uneven swell that reads as a distant crowd
    /// (Marketplace), a room or a shoreline. On click-out it ducks and darkens, so the physical world recedes
    /// while the astral harmonics come forward. Placeholder until recorded ambience loops arrive; swap this
    /// for a small looping clip per scene then (keep the same duck and filter targets).
    /// </summary>
    public sealed class WorldBed : ProceduralVoice
    {
        // Main thread -> audio thread.
        internal float targetGain, targetCutoffHz = 900f;

        // Audio thread.
        uint _seedL = 0x9E3779B9u, _seedR = 0x7F4A7C15u;
        float _gain, _cutoff = 900f, _l1, _l2, _r1, _r2, _swell = 1f, _swellTarget = 1f;
        int _swellCounter;

        void OnAudioFilterRead(float[] data, int channels)
        {
            double sr = SampleRate;
            float kGain = Glide(0.6, sr), kSwell = Glide(1.2, sr);
            _cutoff += (targetCutoffHz - _cutoff) * 0.2f; // per buffer
            float k = LowPass(_cutoff, sr);
            float tGain = targetGain;
            // Two cascaded one-poles lose energy; this keeps the perceived level near the tuning value.
            float makeUp = 1.5f + 6000f / (_cutoff + 200f);

            for (int i = 0; i < data.Length; i += channels)
            {
                _gain += (tGain - _gain) * kGain;
                if (_gain < 1e-5f && tGain <= 0f) continue;

                // A new swell target roughly every 0.4 s: the murmur rises and falls like voices do.
                if (--_swellCounter <= 0)
                {
                    _swellCounter = (int)(sr * 0.4);
                    _swellTarget = 0.6f + 0.8f * Next01(ref _seedL);
                }
                _swell += (_swellTarget - _swell) * kSwell;

                float nl = Next01(ref _seedL) * 2f - 1f;
                float nr = Next01(ref _seedR) * 2f - 1f;
                _l1 += (nl - _l1) * k; _l2 += (_l1 - _l2) * k;
                _r1 += (nr - _r1) * k; _r2 += (_r1 - _r2) * k;

                float g = _gain * _swell * makeUp;
                if (channels >= 2)
                {
                    data[i] += _l2 * g;
                    data[i + 1] += _r2 * g;
                }
                else
                {
                    data[i] += (_l2 + _r2) * 0.5f * g;
                }
            }
        }

        /// <summary>xorshift32: allocation-free and thread-local, unlike System.Random.</summary>
        static float Next01(ref uint s)
        {
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            return (s >> 8) * (1f / 16777216f);
        }
    }
}
