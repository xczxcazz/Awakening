using Awakening.Core.Beings;
using NUnit.Framework;

namespace Awakening.Tests
{
    /// <summary>Toy figures and astral light forms (cosmetic rules). Engine-free, so they also run with dotnet test.</summary>
    public class BeingLookTests
    {
        static readonly BeingLookTuning T = new BeingLookTuning();
        static readonly Rgb Warm = new Rgb(1f, 0.92f, 0.78f);
        static readonly Rgb Knotted = new Rgb(0.42f, 0.29f, 0.48f);
        static readonly Rgb Red = new Rgb(0.8f, 0.2f, 0.15f);

        [Test]
        public void EmbodiedShowsOnlyTheToy_AstralShowsOnlyTheLight()
        {
            Assert.AreEqual(1f, BeingLook.BodyScale(0f, T), 1e-5f);
            Assert.AreEqual(0f, BeingLook.LightAmount(0f, T), 1e-5f);
            Assert.AreEqual(0f, BeingLook.BodyScale(1f, T), 1e-5f);
            Assert.AreEqual(1f, BeingLook.LightAmount(1f, T), 1e-5f);
        }

        [Test]
        public void TransitionIsSmoothAndOverlaps()
        {
            float prevBody = 1f, prevLight = 0f;
            bool overlap = false;
            for (int i = 0; i <= 100; i++)
            {
                float b = i / 100f;
                float body = BeingLook.BodyScale(b, T), light = BeingLook.LightAmount(b, T);
                Assert.LessOrEqual(body, prevBody + 1e-6f);
                Assert.GreaterOrEqual(light, prevLight - 1e-6f);
                Assert.Less(System.Math.Abs(body - prevBody), 0.06f, "no pops in the body fold");
                if (body > 0.1f && light > 0.1f) overlap = true;
                prevBody = body;
                prevLight = light;
            }
            Assert.IsTrue(overlap, "the body should still be visible while its light comes up, so one becomes the other");
        }

        [Test]
        public void BloomOnlyDuringTheChange()
        {
            Assert.AreEqual(0f, BeingLook.Bloom(0f, T), 1e-4f);
            Assert.AreEqual(0f, BeingLook.Bloom(1f, T), 1e-4f);
            Assert.Greater(BeingLook.Bloom((T.lightStart + T.bodyFoldEnd) / 2f, T), 0.5f * T.bloomStrength);
        }

        [Test]
        public void LightIsMostlyWarmWhiteWithAHintOfOwnColour()
        {
            var c = BeingLook.LightColour(Red, Warm, Knotted, 0f, T);
            Assert.Greater(c.R, c.B);
            Assert.Greater(c.G, Red.G, "warm white dominates the toy colour");
            Assert.Less(c.G, Warm.G, "some of the toy colour survives");
        }

        [Test]
        public void TensionDarkensTowardTheKnot()
        {
            var free = BeingLook.LightColour(Warm, Warm, Knotted, 0f, T);
            var tense = BeingLook.LightColour(Warm, Warm, Knotted, 1f, T);
            Assert.Less(tense.Luma, free.Luma);
            Assert.Greater(tense.Luma, Knotted.Luma, "a knotted being is still light, never fully dark");
        }

        [Test]
        public void ResonanceBrightensSubtly_NeverDark()
        {
            float low = 0f, high = 0f;
            for (int i = 0; i < 200; i++)
            {
                float time = i * 0.05f;
                low += BeingLook.Brightness(0f, 0f, time, 0f, T);
                high += BeingLook.Brightness(100f, 0f, time, 0f, T);
            }
            Assert.Greater(high, low);
            Assert.Greater(low / high, 0.6f, "the meter shows only as a gentle change in light");
            for (float time = 0f; time < 10f; time += 0.1f)
                Assert.GreaterOrEqual(BeingLook.Brightness(0f, 1f, time, 1f, T), 0.15f);
        }

        [Test]
        public void TenseLightIsDimmerOnAverage()
        {
            float calm = 0f, tense = 0f;
            for (int i = 0; i < 400; i++)
            {
                calm += BeingLook.Brightness(50f, 0f, i * 0.03f, 0.3f, T);
                tense += BeingLook.Brightness(50f, 1f, i * 0.03f, 0.3f, T);
            }
            Assert.Less(tense, calm);
        }

        [Test]
        public void StandingStillOnlyBreathes()
        {
            var p = BeingLook.Pose(3.3f, 1f, 1.2f, 0f, T);
            Assert.AreEqual(0f, p.ArmSwing, 1e-5f);
            Assert.AreEqual(0f, p.LegSwing, 1e-5f);
            Assert.AreEqual(0f, p.Bob, 1e-5f);
            Assert.AreEqual(1f, p.Breath, T.breatheAmount + 1e-5f);
        }

        [Test]
        public void WalkingSwingsLimbsWithinLimits()
        {
            float maxArm = 0f;
            float stride = 0f;
            for (int i = 0; i < 100; i++)
            {
                stride = BeingLook.AdvanceStride(stride, 0.05f, T);
                var p = BeingLook.Pose(i * 0.03f, 0f, stride, T.fullWalkSpeed * 2f, T);
                maxArm = System.Math.Max(maxArm, System.Math.Abs(p.ArmSwing));
                Assert.LessOrEqual(System.Math.Abs(p.LegSwing), T.legSwing + 1e-4f);
                Assert.GreaterOrEqual(p.Bob, 0f);
            }
            Assert.Greater(maxArm, T.armSwing * 0.8f);
        }

        [Test]
        public void ColourPicksAreStableAndInRange()
        {
            for (int seed = -50; seed < 200; seed++)
            {
                int a = BeingLook.Pick(seed, 0, 7);
                Assert.AreEqual(a, BeingLook.Pick(seed, 0, 7));
                Assert.That(a, Is.InRange(0, 6));
            }
            Assert.AreEqual(0, BeingLook.Pick(5, 0, 0));
        }

        [Test]
        public void ColourPicksVaryAcrossACrowd()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int seed = 0; seed < 12; seed++) seen.Add(BeingLook.Pick(seed, 0, 8));
            Assert.GreaterOrEqual(seen.Count, 5);
        }
            [Test]
        public void EveryoneHasAPhone_MostlyInTheRightHand()
        {
            int left = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                Assert.IsTrue(BeingLook.HasPhone(seed, T));
                if (BeingLook.PhoneInLeftHand(seed, T)) left++;
            }
            Assert.Greater(left, 20);
            Assert.Less(left, 120);
        }

        [Test]
        public void PhoneChanceZeroMeansNoPhones()
        {
            var t = new BeingLookTuning { phoneChance = 0f };
            for (int seed = 0; seed < 100; seed++) Assert.IsFalse(BeingLook.HasPhone(seed, t));
        }

        [Test]
        public void LooksDownMoreOftenThanNot_WithGlancesUp()
        {
            float down = 0f, minGaze = 1f;
            int n = 0;
            for (float time = 0f; time < 60f; time += 0.05f, n++)
            {
                float g = BeingLook.PhoneGaze(time, 1.3f, T);
                Assert.That(g, Is.InRange(0f, 1f));
                down += g;
                minGaze = System.Math.Min(minGaze, g);
            }
            Assert.Greater(down / n, 0.75f, "eyes on the phone most of the time");
            Assert.Less(minGaze, 0.1f, "but they do look up now and then");
        }

        [Test]
        public void GlancesAreSmoothAndOutOfStep()
        {
            float prev = BeingLook.PhoneGaze(0f, 0.5f, T);
            for (float time = 0.01f; time < 30f; time += 0.01f)
            {
                float g = BeingLook.PhoneGaze(time, 0.5f, T);
                Assert.Less(System.Math.Abs(g - prev), 0.08f);
                prev = g;
            }
            int differ = 0;
            for (float time = 0f; time < 20f; time += 0.25f)
                if (System.Math.Abs(BeingLook.PhoneGaze(time, 0.4f, T) - BeingLook.PhoneGaze(time, 4.1f, T)) > 0.3f) differ++;
            Assert.Greater(differ, 0, "a crowd should not glance up in unison");
        }
    }
}
