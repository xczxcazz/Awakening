using Awakening.Core;
using Awakening.Gameplay;
using UnityEngine;

namespace Awakening.Audio
{
    /// <summary>
    /// A low, rubbing hum at a knot of fear or pain, heard only in astral mode and only within the band's
    /// perception radius (the same fade the knot's visuals use). Tighter knots hum louder. When the knot is
    /// untangled the rub resolves from a semitone to a fifth and fades: the sound of something letting go.
    /// Lives on its own object that follows the knot, because the knot's renderer hides and shrinks.
    /// </summary>
    public sealed class KnotHum : ProceduralVoice
    {
        protected override bool Spatial => true;
        protected override int Priority => 160;

        Knot _knot;
        AudioTuning _tuning;
        float _resolveTime;

        // Main thread -> audio thread.
        internal float targetGain, targetInterval = 16f / 15f, targetRootHz = 110f;

        // Audio thread.
        double _phA, _phB, _phTrem;
        float _gain, _interval = 16f / 15f, _root = 110f;

        public Knot Knot => _knot;

        public static KnotHum Attach(Knot knot, AudioTuning tuning, Transform parent)
        {
            var go = new GameObject("KnotHum_" + knot.KnotId);
            go.transform.SetParent(parent, false);
            go.transform.position = knot.transform.position;
            var source = go.AddComponent<AudioSource>();
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.5f;
            source.maxDistance = tuning.knotHumMaxDistance;
            var hum = go.AddComponent<KnotHum>();
            hum._knot = knot;
            hum._tuning = tuning;
            return hum;
        }

        internal void Drive(float astralBlend, float rootHz, float volume)
        {
            if (_knot == null)
            {
                targetGain = 0f;
                return;
            }
            transform.position = _knot.transform.position;
            targetRootHz = rootHz;
            float presence = astralBlend * AstralOnly.PerceptionFade(_knot.transform.position);
            if (_knot.Untangled)
            {
                _resolveTime += Time.unscaledDeltaTime;
                float t = _resolveTime / Mathf.Max(0.1f, _tuning.knotResolveSeconds);
                targetInterval = 3f / 2f;
                // Hold through the resolve, then fade over the same time again.
                targetGain = _tuning.knotHumLevel * presence * volume * Mathf.Clamp01(2f - t);
            }
            else
            {
                targetInterval = 16f / 15f;
                targetGain = _tuning.knotHumLevel * presence * volume * Mathf.Clamp(_knot.Tightness, 0.3f, 1.6f);
            }
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            double sr = SampleRate;
            float kGain = Glide(0.4, sr), kInterval = Glide(1.0, sr);
            float tGain = targetGain, tInterval = targetInterval, tRoot = targetRootHz;
            for (int i = 0; i < data.Length; i += channels)
            {
                _gain += (tGain - _gain) * kGain;
                if (_gain < 1e-5f && tGain <= 0f)
                {
                    for (int c = 0; c < channels; c++) data[i + c] = 0f;
                    continue;
                }
                _interval += (tInterval - _interval) * kInterval;
                _root += (tRoot - _root) * kInterval;
                // Slow tremolo, close to the knot's visual pulse.
                float trem = 0.8f + 0.2f * FastSine.Cycles(_phTrem);
                float s = (FastSine.Cycles(_phA) + FastSine.Cycles(_phB)) * 0.5f * _gain * trem;
                _phA = FastSine.Advance(_phA, _root, sr);
                _phB = FastSine.Advance(_phB, _root * _interval, sr);
                _phTrem = FastSine.Advance(_phTrem, 0.35, sr);
                for (int c = 0; c < channels; c++) data[i + c] *= s; // keeps Unity's 3D pan and distance gains
            }
        }
    }
}
