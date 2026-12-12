using System;
using System.Collections.Generic;
using Awakening.Core;
using NUnit.Framework;

namespace Awakening.Tests
{
    /// <summary>
    /// Rules for the adaptive soundscape: the tone layer is on by default with an opt-out, speakers and mono
    /// fall back to isochronic pulses, the harmonic bed grows smoother up the bands, and click-out shifts the mix.
    /// </summary>
    public class SoundscapeTests
    {
        static AudioTuning T() => new AudioTuning();

        static SoundscapeInput Input(ResonanceBand band = ResonanceBand.Settled, float astral = 0f, float distortion = 0f,
            bool paused = false, int channels = 2) => new SoundscapeInput
        {
            band = band,
            astralBlend = astral,
            distortion01 = distortion,
            paused = paused,
            outputChannels = channels,
            sceneWorldBed = 1f,
        };

        [Test]
        public void ToneLayerIsOnByDefaultAsBinauralOnHeadphones()
        {
            var prefs = new PlayerPreferences();
            Assert.IsTrue(prefs.binauralLayerEnabled, "project rule: on by default");
            Assert.AreEqual(AudioOutputMode.Headphones, prefs.audioOutput);
            var mix = SoundscapeMixer.Mix(T(), prefs, Input());
            Assert.Greater(mix.binauralGain, 0f);
            Assert.AreEqual(0f, mix.isochronicGain);
            Assert.AreEqual(200f, mix.carrierHz, 1e-4, "prototype carrier");
        }

        [Test]
        public void OptOutSilencesTheToneLayerOnly()
        {
            var prefs = new PlayerPreferences { binauralLayerEnabled = false };
            var mix = SoundscapeMixer.Mix(T(), prefs, Input());
            Assert.AreEqual(0f, mix.binauralGain);
            Assert.AreEqual(0f, mix.isochronicGain);
            Assert.Greater(mix.droneGain, 0f, "the harmonic bed is music, not the tone layer; it stays");
        }

        [Test]
        public void SpeakersAndMonoFallBackToIsochronic()
        {
            var speakers = SoundscapeMixer.Mix(T(), new PlayerPreferences { audioOutput = AudioOutputMode.Speakers }, Input());
            Assert.AreEqual(0f, speakers.binauralGain);
            Assert.Greater(speakers.isochronicGain, 0f);

            var mono = SoundscapeMixer.Mix(T(), new PlayerPreferences(), Input(channels: 1));
            Assert.AreEqual(0f, mono.binauralGain, "binaural beats need two ears");
            Assert.Greater(mono.isochronicGain, 0f);
        }

        [Test]
        public void PauseSilencesTheWorldButKeepsTheToneLayerForAuditioning()
        {
            var mix = SoundscapeMixer.Mix(T(), new PlayerPreferences(), Input(paused: true));
            Assert.Greater(mix.binauralGain, 0f, "heard while changing Headphones / Speakers / volume");
            Assert.AreEqual(0f, mix.droneGain);
            Assert.AreEqual(0f, mix.shimmerGain);
            Assert.AreEqual(ResonanceBand.Settled, mix.chord, "chord holds, so nothing crossfades behind the menu");
            Assert.AreEqual(0f, mix.worldBedGain);
        }

        [Test]
        public void BeatSettlesDeeperAsResonanceRises()
        {
            var t = T();
            var prefs = new PlayerPreferences();
            float previous = float.MaxValue;
            foreach (ResonanceBand band in Enum.GetValues(typeof(ResonanceBand)))
            {
                float beat = SoundscapeMixer.Mix(t, prefs, Input(band)).beatHz;
                Assert.LessOrEqual(beat, previous, band.ToString());
                Assert.That(beat, Is.InRange(t.beatMinHz, t.beatMaxHz));
                previous = beat;
            }
            Assert.AreEqual(6f, SoundscapeMixer.Mix(t, prefs, Input(ResonanceBand.Clear)).beatHz, 1e-4, "prototype's 6 Hz at Clear");
        }

        [Test]
        public void ClickOutShiftsTheMix()
        {
            var t = T();
            var prefs = new PlayerPreferences();
            var body = SoundscapeMixer.Mix(t, prefs, Input(ResonanceBand.Clouded));
            var astral = SoundscapeMixer.Mix(t, prefs, Input(ResonanceBand.Clouded, astral: 1f));
            Assert.Less(astral.beatHz, body.beatHz, "beat drifts deeper");
            Assert.Greater(astral.binauralGain, body.binauralGain, "tone layer comes forward");
            Assert.Greater(astral.shimmerGain, 0f);
            Assert.AreEqual(0f, body.shimmerGain);
            Assert.GreaterOrEqual(astral.cutoffHz, t.astralMinCutoffHz, "the bed opens up even when clouded");
            Assert.Less(astral.worldBedGain, body.worldBedGain, "the physical world recedes");
            Assert.Greater(astral.worldBedGain, 0f, "but never vanishes: time slows, it does not stop");
            Assert.Less(astral.worldBedCutoffHz, body.worldBedCutoffHz);
        }

        [Test]
        public void DistortionDetunesAndIntensityScalesIt()
        {
            var t = T();
            var calm = SoundscapeMixer.Mix(t, new PlayerPreferences(), Input(ResonanceBand.Clear));
            var stirred = SoundscapeMixer.Mix(t, new PlayerPreferences(), Input(ResonanceBand.Clear, distortion: 1f));
            Assert.AreEqual(0f, calm.detuneCents, 1e-4);
            Assert.AreEqual(t.distortionDetuneCents, stirred.detuneCents, 1e-4);

            var gentle = SoundscapeMixer.Mix(t, new PlayerPreferences { feedbackIntensity = 0f }, Input(ResonanceBand.Fractured, distortion: 1f));
            Assert.AreEqual(0f, gentle.detuneCents, 1e-4, "feedback intensity 0 removes dissonance");
            Assert.AreEqual(t.openCutoffHz, gentle.cutoffHz, 1e-2, "and muffling");
        }

        [Test]
        public void VolumesScaleTheirLayers()
        {
            var t = T();
            var full = SoundscapeMixer.Mix(t, new PlayerPreferences(), Input());
            var half = SoundscapeMixer.Mix(t, new PlayerPreferences { toneLayerVolume = 0.5f, soundscapeVolume = 0.5f }, Input());
            Assert.AreEqual(full.binauralGain * 0.5f, half.binauralGain, 1e-6);
            Assert.AreEqual(full.droneGain * 0.5f, half.droneGain, 1e-6);
            Assert.AreEqual(full.worldBedGain * 0.5f, half.worldBedGain, 1e-6);
        }

        [Test]
        public void ThemeGrowsWithPracticeAndIsWholeAtRadiant()
        {
            var t = T();
            var prefs = new PlayerPreferences();
            var none = Input(ResonanceBand.Clear);
            var some = none;
            some.practice01 = 0.4f;
            Assert.AreEqual(0f, SoundscapeMixer.Mix(t, prefs, none).themeVoices, 1e-4);
            Assert.AreEqual(0.4f * t.themeRatios.Length, SoundscapeMixer.Mix(t, prefs, some).themeVoices, 1e-4);
            Assert.AreEqual(t.themeRatios.Length, SoundscapeMixer.Mix(t, prefs, Input(ResonanceBand.Radiant)).themeVoices, 1e-4);
        }

        [Test]
        public void BreathSwellFollowsTheCycle()
        {
            Assert.AreEqual(0f, BreathEnvelope.Swell(0f, 0.41f), 1e-5);
            Assert.AreEqual(1f, BreathEnvelope.Swell(0.41f, 0.41f), 1e-5);
            Assert.AreEqual(0f, BreathEnvelope.Swell(0.9999f, 0.41f), 1e-3);
            Assert.Greater(BreathEnvelope.Swell(0.3f, 0.41f), BreathEnvelope.Swell(0.1f, 0.41f), "rises on the inhale");
            Assert.Less(BreathEnvelope.Swell(0.8f, 0.41f), BreathEnvelope.Swell(0.5f, 0.41f), "falls on the exhale");

            var t = T();
            var breathing = Input();
            breathing.breathing = true;
            breathing.breathPhase01 = 0.41f;
            var still = Input();
            float peak = SoundscapeMixer.Mix(t, new PlayerPreferences(), breathing).droneGain;
            float flat = SoundscapeMixer.Mix(t, new PlayerPreferences(), still).droneGain;
            Assert.AreEqual(flat * (1f + t.breathSwell), peak, 1e-6);
        }

        [TestCase(87.31f)]
        [TestCase(98f)]
        [TestCase(110f)]
        [TestCase(116.54f)]
        [TestCase(130.81f)]
        public void HarmonicBedGrowsSmootherUpTheBands(float rootHz)
        {
            double previous = double.MaxValue;
            foreach (ResonanceBand band in Enum.GetValues(typeof(ResonanceBand)))
            {
                double r = Harmony.Roughness(rootHz, Harmony.ChordFor(band));
                Assert.Less(r, previous, $"{band} at {rootHz} Hz must be smoother than the band below");
                Assert.LessOrEqual(Harmony.ChordFor(band).Length, Harmony.MaxChordVoices);
                previous = r;
            }
        }

        [Test]
        public void DetuneAddsRoughness()
        {
            var chord = Harmony.ChordFor(ResonanceBand.Settled);
            Assert.Greater(Harmony.Roughness(110f, chord, 25f), Harmony.Roughness(110f, chord, 0f));
        }

        [Test]
        public void FastSineIsAccurate()
        {
            double worst = 0;
            for (int i = 0; i < 10000; i++)
            {
                double phase = i * 0.000731 - 3.0;
                worst = Math.Max(worst, Math.Abs(FastSine.Cycles(phase) - Math.Sin(2 * Math.PI * phase)));
            }
            Assert.Less(worst, 2e-5); // about -94 dB: far below the layer's level

            double p = 0.0;
            for (int i = 0; i < 48000 * 60; i++) p = FastSine.Advance(p, 206.0, 48000.0);
            Assert.That(p, Is.InRange(0.0, 1.0));
        }

        [Test]
        public void CompassionCuesAreSmootherThanReactiveCues()
        {
            double Rough(SoundCue c)
            {
                var notes = CueLibrary.Notes(c);
                var ratios = new float[notes.Length];
                for (int i = 0; i < notes.Length; i++) ratios[i] = notes[i].ratio;
                return Harmony.Roughness(110f, ratios);
            }
            Assert.Less(Rough(SoundCue.Compassion), Rough(SoundCue.Reactive));
            Assert.Less(Rough(SoundCue.Release), Rough(SoundCue.Reactive));
            Assert.Less(CueLibrary.LevelFor(SoundCue.Reactive, T()), CueLibrary.LevelFor(SoundCue.Compassion, T()), "dissonance is softer, never punishing");
        }

        [Test]
        public void EveryCueIsShortAndEnds()
        {
            Assert.AreEqual(Enum.GetValues(typeof(SoundCue)).Length, CueLibrary.Count);
            var t = T();
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
            {
                var notes = CueLibrary.Notes(cue);
                Assert.LessOrEqual(notes.Length, t.maxConcurrentCueNotes);
                foreach (var n in notes)
                {
                    Assert.LessOrEqual(n.EndTime, 5f, cue.ToString());
                    Assert.AreEqual(0f, n.Envelope(n.EndTime + 0.01f), 1e-6);
                    Assert.LessOrEqual(n.Envelope(n.delay + n.attack), n.gain + 1e-6);
                    Assert.That(n.pan, Is.InRange(-1f, 1f));
                }
            }
        }

        [Test]
        public void ActsMapToCues()
        {
            Assert.IsTrue(CueLibrary.TryCueForAct(ResonanceAct.InformedCompassion, out var c1));
            Assert.AreEqual(SoundCue.Compassion, c1);
            Assert.IsTrue(CueLibrary.TryCueForAct(ResonanceAct.SelfCompassion, out var c2));
            Assert.AreEqual(SoundCue.Compassion, c2);
            Assert.IsTrue(CueLibrary.TryCueForAct(ResonanceAct.InformedSelfCompassion, out var c4));
            Assert.AreEqual(SoundCue.Compassion, c4);
            Assert.IsTrue(CueLibrary.TryCueForAct(ResonanceAct.Harm, out var c3));
            Assert.AreEqual(SoundCue.Reactive, c3);
            Assert.IsFalse(CueLibrary.TryCueForAct(ResonanceAct.Neutral, out _), "walking away is silent");
        }

        [Test]
        public void ModelRaisesEventsTheSoundscapeListensTo()
        {
            var m = new ResonanceModel(new ResonanceTuning());
            var acts = new List<ResonanceAct>();
            var knots = new List<string>();
            var breaths = new List<BreathQuality>();
            m.ActApplied += acts.Add;
            m.KnotReleased += knots.Add;
            m.BreathCompleted += breaths.Add;

            m.Apply(ResonanceAct.Patient, "teo/encounter-1");
            m.Apply(ResonanceAct.Patient, "teo/encounter-1"); // once-only key: no effect, no event
            m.Apply(ResonanceAct.Reactive);
            m.UntangleKnot("knot/teo");
            m.UntangleKnot("knot/teo");
            float cycle = m.Tuning.BreathCycleSeconds;
            m.BreathCycle(cycle * 0.41f, cycle * 0.59f);
            m.BreathCycle(0.5f, 0.5f); // far off pace: not scored

            CollectionAssert.AreEqual(new[] { ResonanceAct.Patient, ResonanceAct.Reactive }, acts);
            CollectionAssert.AreEqual(new[] { "knot/teo" }, knots);
            CollectionAssert.AreEqual(new[] { BreathQuality.Paced }, breaths);
        }

        [Test]
        public void EveryBuiltSceneHasAProfile()
        {
            var t = T();
            foreach (var scene in new[] { "Marketplace", "MirrorChamber", "HorizonSanctuary", "BinduSingularity", "AkashicRecord" })
                Assert.AreEqual(scene, t.ProfileFor(scene).scene);
            Assert.AreEqual(1f, t.ProfileFor("Marketplace").worldBed, 1e-4, "the crowd is heard in the Marketplace");
            Assert.AreEqual(0f, t.ProfileFor("Unknown").worldBed);
        }
    }
}
