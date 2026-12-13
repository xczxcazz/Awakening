using System.Collections.Generic;
using System.Linq;
using Awakening.Core;
using NUnit.Framework;

namespace Awakening.Tests.EditMode
{
    /// <summary>The generative music layer and the scene sound hub (Mike, Dec 13: music under the binaural beat).</summary>
    public class MusicTests
    {
        static List<MusicNote> Run(int seed, MusicMood mood, ResonanceBand band, float seconds, out int chordChanges)
        {
            var c = new MusicComposer(seed);
            var notes = new List<MusicNote>();
            chordChanges = 0;
            for (float t = 0f; t < seconds; t += 0.05f)
                if (c.Tick(0.05f, mood, band, false, notes)) chordChanges++;
            return notes;
        }

        [Test]
        public void SameSeedSameMusic()
        {
            var a = Run(7, MusicMood.Day, ResonanceBand.Clear, 120f, out _);
            var b = Run(7, MusicMood.Day, ResonanceBand.Clear, 120f, out _);
            CollectionAssert.AreEqual(a.Select(n => n.ratio), b.Select(n => n.ratio));
            Assert.Greater(a.Count, 10, "a couple of minutes always has a melody");
        }

        [Test]
        public void MelodyStaysInTheMoodsScale()
        {
            foreach (MusicMood mood in System.Enum.GetValues(typeof(MusicMood)))
            {
                var allowed = new HashSet<float>();
                for (int d = 0; d < MusicComposer.ScaleDegrees; d++) allowed.Add(MusicComposer.RatioFor(mood, d));
                var notes = Run(3, mood, ResonanceBand.Luminous, 300f, out _);
                foreach (var n in notes.Where(n => n.decay < 5f)) // chord bells are the long ones
                    Assert.IsTrue(allowed.Contains(n.ratio), $"{mood}: {n.ratio}");
                foreach (var n in notes)
                {
                    Assert.That(n.gain, Is.InRange(0f, 1f));
                    Assert.That(n.pan, Is.InRange(-1f, 1f));
                }
            }
        }

        [Test]
        public void ChordsChangeAtAnUnhurriedPace()
        {
            Run(1, MusicMood.Day, ResonanceBand.Clear, MusicComposer.BeatSeconds * MusicComposer.BeatsPerChord * 10f + 0.5f, out int changes);
            Assert.That(changes, Is.InRange(9, 11));
        }

        [Test]
        public void PausedMusicStandsStill()
        {
            var c = new MusicComposer(5);
            var notes = new List<MusicNote>();
            for (int i = 0; i < 2000; i++) c.Tick(0.05f, MusicMood.Day, ResonanceBand.Clear, true, notes);
            Assert.IsEmpty(notes);
            Assert.AreEqual(0, c.ChordIndex);
        }

        [Test]
        public void SettledPlayersHearAFullerMelody()
        {
            var low = Run(11, MusicMood.Day, ResonanceBand.Fractured, 900f, out _).Count;
            var high = Run(11, MusicMood.Day, ResonanceBand.Clear, 900f, out _).Count;
            Assert.Greater(high, low);
            Assert.Greater(low, 0, "even a fractured mind hears some music: dissonance is information, never punishment");
        }

        [Test]
        public void SceneSoundBelongsToItsScene()
        {
            SoundHub.Reset();
            SoundHub.SetScene("Stage", MusicMood.Night, 0.2f);
            Assert.IsTrue(SoundHub.TryGet("Stage", out var s));
            Assert.AreEqual(MusicMood.Night, s.mood);
            Assert.IsFalse(SoundHub.TryGet("Marketplace", out _), "a scene that set nothing gets its defaults");
            Assert.AreEqual(MusicMood.Night, SoundHub.DefaultMood("MirrorChamber"));
            Assert.AreEqual(MusicMood.Open, SoundHub.DefaultMood("BinduSingularity"));
            SoundHub.Reset();
        }

        [Test]
        public void BreathTonesAreSoftAndCueCountMatches()
        {
            var t = new AudioTuning();
            Assert.Less(CueLibrary.LevelFor(SoundCue.BreathIn, t), CueLibrary.LevelFor(SoundCue.Compassion, t));
            Assert.Greater(CueLibrary.LevelFor(SoundCue.BreathIn, t), CueLibrary.LevelFor(SoundCue.BreathPaced, t), "clearly heard, unlike the paced chime");
            Assert.Greater(t.musicMelodyLevel, t.binauralLevel * 0.5f, "the music is not buried under the beat");
            Assert.AreEqual(MusicMood.Day, SoundHub.DefaultMood("Marketplace"));
            Assert.AreEqual(103.83f, t.ProfileFor("Stage").rootHz, 0.01f, "later scenes have a key even with an older tuning asset");
        }

        [Test]
        public void BreathRingTurnsDingOncePerTurn()
        {
            // Mike, Dec 13: an audible ding when the ring turns from in to out and back.
            var turns = new List<SoundCue>();
            float prev = 0f;
            for (float t = 0.05f; t < 12.01f; t += 0.05f)
            {
                float phase = (t % 6f) / 6f;
                if (CueLibrary.TryBreathTurn(prev, phase, out var cue)) turns.Add(cue);
                prev = phase;
            }
            CollectionAssert.AreEqual(new[] { SoundCue.BreathTurnOut, SoundCue.BreathTurnIn, SoundCue.BreathTurnOut, SoundCue.BreathTurnIn }, turns);
            Assert.IsFalse(CueLibrary.TryBreathTurn(0.2f, 0.25f, out _));
            var tune = new AudioTuning();
            Assert.Greater(CueLibrary.LevelFor(SoundCue.BreathTurnOut, tune), CueLibrary.LevelFor(SoundCue.BreathPaced, tune), "clearly heard");
        }
    }
}
