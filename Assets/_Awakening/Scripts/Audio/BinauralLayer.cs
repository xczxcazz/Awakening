using Awakening.Core;
using Awakening.Gameplay;
using UnityEngine;

namespace Awakening.Audio
{
    /// <summary>
    /// Binaural / isochronic ambient layer. Project rule: ON by default, with an opt-out in settings.
    /// Headphones: a carrier tone in each ear, offset by the beat frequency (prototype: 200 / 206 Hz).
    /// Speakers: isochronic pulses (one tone gated at the beat frequency), since binaural beats need separate ears.
    /// Unity cannot reliably detect headphones on PC, so the player picks Headphones or Speakers in settings.
    /// Store and in-game text should call this an ambient aid, not a treatment.
    /// </summary>
    public sealed class BinauralLayer : ProceduralVoice
    {
        [SerializeField] float carrierHz = 200f;
        [Tooltip("Beat frequency by band, Fractured..Radiant. 6 Hz matches the browser prototype.")]
        [SerializeField] float[] beatHzByBand = { 6f, 6f, 6f, 6f, 6f, 6f };
        [SerializeField, Range(0f, 0.2f)] float level = 0.05f;
        [Tooltip("Fade the layer slightly up in astral mode.")]
        [SerializeField, Range(0f, 1f)] float astralBoost = 0.3f;

        // Written on main thread, read on audio thread.
        volatile bool _isochronic;
        float _targetGain, _targetBeat = 6f;

        // Audio-thread state.
        double _phaseL, _phaseR, _phaseGate;
        float _gain, _beat = 6f;

        void Update()
        {
            var prefs = SettingsStore.Current;
            _isochronic = prefs.audioOutput == AudioOutputMode.Speakers;
            float blend = AstralModeController.Instance != null ? AstralModeController.Instance.Blend : 0f;
            bool paused = WorldTime.Paused;
            _targetGain = prefs.binauralLayerEnabled && !paused ? level * (1f + astralBoost * blend) : 0f;
            var system = ResonanceSystem.Instance;
            if (system != null) _targetBeat = beatHzByBand[(int)system.Model.Band];
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            double sr = SampleRate;
            float k = 1f / (0.25f * SampleRate); // ~250 ms smoothing
            bool iso = _isochronic;
            for (int i = 0; i < data.Length; i += channels)
            {
                _gain = Smooth(_gain, _targetGain, k);
                _beat = Smooth(_beat, _targetBeat, k);
                if (_gain < 1e-5f)
                {
                    for (int c = 0; c < channels; c++) data[i + c] = 0f;
                    continue;
                }

                if (!iso && channels >= 2)
                {
                    float l = (float)System.Math.Sin(_phaseL) * _gain;
                    float r = (float)System.Math.Sin(_phaseR) * _gain;
                    _phaseL += 2.0 * System.Math.PI * carrierHz / sr;
                    _phaseR += 2.0 * System.Math.PI * (carrierHz + _beat) / sr;
                    data[i] = l;
                    data[i + 1] = r;
                    for (int c = 2; c < channels; c++) data[i + c] = 0f;
                }
                else
                {
                    // Raised-cosine gate: smooth pulses, no hard edges.
                    float gate = 0.5f - 0.5f * (float)System.Math.Cos(_phaseGate);
                    float s = (float)System.Math.Sin(_phaseL) * _gain * gate;
                    _phaseL += 2.0 * System.Math.PI * carrierHz / sr;
                    _phaseGate += 2.0 * System.Math.PI * _beat / sr;
                    for (int c = 0; c < channels; c++) data[i + c] = s;
                }
                if (_phaseL > 2.0 * System.Math.PI) _phaseL -= 2.0 * System.Math.PI;
                if (_phaseR > 2.0 * System.Math.PI) _phaseR -= 2.0 * System.Math.PI;
                if (_phaseGate > 2.0 * System.Math.PI) _phaseGate -= 2.0 * System.Math.PI;
            }
        }
    }
}
