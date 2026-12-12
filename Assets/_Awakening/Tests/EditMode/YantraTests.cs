using System;
using Awakening.Core.Yantra;
using NUnit.Framework;

namespace Awakening.Tests
{
    /// <summary>Sri Yantra geometry, lighting and harmonics. Engine-free, so they also run with dotnet test.</summary>
    public class YantraTests
    {
        static readonly YantraTuning T = new YantraTuning();
        static readonly YantraLayout L = new YantraLayout();

        [Test]
        public void NineTriangles_FourUpFiveDown()
        {
            Assert.AreEqual(9, SriYantra.Triangles.Length);
            int up = 0;
            foreach (var t in SriYantra.Triangles) if (t.pointsUp) up++;
            Assert.AreEqual(4, up);
        }

        [Test]
        public void LargestTriangles_AreInscribedInTheCircle()
        {
            for (int i = 0; i < 2; i++)
            {
                var t = SriYantra.Triangles[i];
                Assert.AreEqual(1f, t.Left.Length, 1e-4f, "base corner on the circle");
                Assert.AreEqual(1f, Math.Abs(t.apexY), 1e-4f, "apex on the circle");
            }
        }

        [Test]
        public void EveryInnerApex_LandsOnAnotherTrianglesBase()
        {
            // This is what makes the figure interlock: apexes touch bases exactly.
            for (int i = 2; i < SriYantra.Triangles.Length; i++)
            {
                float apex = SriYantra.Triangles[i].apexY;
                bool onBase = false;
                foreach (var other in SriYantra.Triangles)
                    if (Math.Abs(other.baseY - apex) < 1e-5f) onBase = true;
                Assert.IsTrue(onBase, $"triangle {i} apex {apex}");
            }
        }

        [Test]
        public void BinduSitsInsideTheInnermostTriangle()
        {
            var b = SriYantra.Bindu;
            var d5 = SriYantra.Triangles[8];
            Assert.Less(b.y, d5.baseY);
            Assert.Greater(b.y, d5.apexY);
            Assert.Greater(b.y, SriYantra.Triangles[7].baseY);
            Assert.AreEqual(0f, b.x);
        }

        [Test]
        public void Strokes_CoverCircuitsZeroToSeven_AndStayInsideTheFrame()
        {
            var strokes = SriYantra.Strokes(L);
            var seen = new bool[SriYantra.CircuitCount];
            foreach (var s in strokes)
            {
                seen[s.circuit] = true;
                Assert.LessOrEqual(Math.Max(Math.Abs(s.a.x), Math.Abs(s.a.y)), L.Extent + 1e-4f);
            }
            for (int c = 0; c < SriYantra.BinduCircuit; c++) Assert.IsTrue(seen[c], $"circuit {c} has strokes");
            Assert.IsFalse(seen[SriYantra.BinduCircuit], "the bindu is a point of light, not a line");
        }

        [Test]
        public void TriangleCircuits_DeepenTowardTheCentre()
        {
            Assert.AreEqual(7, L.TriangleCircuitAt(0.05f));
            Assert.AreEqual(3, L.TriangleCircuitAt(0.95f));
            int prev = 8;
            for (float r = 0f; r < 1f; r += 0.01f)
            {
                int c = L.TriangleCircuitAt(r);
                Assert.LessOrEqual(c, prev);
                prev = c;
            }
        }

        [Test]
        public void LightsFromOutsideIn_AsResonanceRises()
        {
            var low = YantraLight.Glow(T, 0f, 0f);
            Assert.AreEqual(1f, low[0], 1e-4f, "the ground (square) is always lit");
            Assert.AreEqual(T.unlitLevel, low[SriYantra.BinduCircuit], 1e-4f, "the bindu waits");

            var full = YantraLight.Glow(T, 1f, 0f);
            for (int i = 0; i < SriYantra.CircuitCount; i++) Assert.AreEqual(1f, full[i], 1e-4f);

            for (float r = 0f; r <= 1f; r += 0.05f)
            {
                var g = YantraLight.Glow(T, r, 0f);
                for (int i = 1; i < SriYantra.CircuitCount; i++)
                    Assert.LessOrEqual(g[i], g[i - 1] + 1e-5f, "an inner circuit is never brighter than the one outside it");
            }
        }

        [Test]
        public void UnlitCircuits_StayFaintlyVisible_NeverGone()
        {
            var g = YantraLight.Glow(T, 0f, 1f);
            for (int i = 0; i < SriYantra.CircuitCount; i++) Assert.GreaterOrEqual(g[i], T.unlitLevel - 1e-5f);
            Assert.Greater(g.dim, 0f);
        }

        [Test]
        public void ApproachInTheFinale_LightsTheBindu_WithoutDimmingAnything()
        {
            var noApproach = YantraLight.Glow(T, 0.3f, 0f);
            var arrived = YantraLight.Glow(T, 0.3f, 0f, 1f);
            Assert.AreEqual(1f, arrived[SriYantra.BinduCircuit], 1e-4f);
            for (int i = 0; i < SriYantra.CircuitCount; i++) Assert.GreaterOrEqual(arrived[i], noApproach[i]);
        }

        [Test]
        public void Harmonics_AreExactWhenClear_AndSpreadWithDistortion()
        {
            for (int c = 0; c < SriYantra.CircuitCount; c++)
                Assert.AreEqual(c + 1, YantraLight.PartialRatio(T, c, 0f), 1e-4f, "clear: true harmonics fuse into one note");

            Assert.AreEqual(1f, YantraLight.PartialRatio(T, 0, 1f), 1e-6f, "the ground never moves");
            float spread = Math.Abs(YantraLight.PartialRatio(T, 8, 1f) / 9f - 1f);
            Assert.Greater(spread, 0.005f, "distortion pulls the top partial audibly off");
            Assert.Less(spread, 0.02f, "but never into a new chord");
        }

        [Test]
        public void UnlitCircuits_AreSilent_AndHigherPartialsAreQuieter()
        {
            var low = YantraLight.Glow(T, 0f, 0f);
            Assert.AreEqual(0f, YantraLight.PartialGain(T, low, SriYantra.BinduCircuit), 1e-6f);
            var full = YantraLight.Glow(T, 1f, 0f);
            for (int c = 1; c < SriYantra.CircuitCount; c++)
                Assert.Less(YantraLight.PartialGain(T, full, c), YantraLight.PartialGain(T, full, c - 1));
        }
    }
}
