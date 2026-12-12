using System;
using System.Collections.Generic;

namespace Awakening.Core.Yantra
{
    /// <summary>A 2D point in yantra space: the triangles' circle has radius 1, +y is up, the bindu is near the origin.</summary>
    public readonly struct YPoint
    {
        public readonly float x, y;
        public YPoint(float x, float y) { this.x = x; this.y = y; }
        public float Length => (float)Math.Sqrt(x * x + y * y);
        public static YPoint Lerp(YPoint a, YPoint b, float t) => new YPoint(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
        public override string ToString() => $"({x:0.000}, {y:0.000})";
    }

    /// <summary>One straight stroke of the drawing, tagged with the circuit (avarana) it belongs to.</summary>
    public readonly struct YantraStroke
    {
        public readonly YPoint a, b;
        /// <summary>0 = outer square (bhupura) .. 7 = central triangle. The bindu (8) is a point, not a stroke.</summary>
        public readonly int circuit;
        public YantraStroke(YPoint a, YPoint b, int circuit) { this.a = a; this.b = b; this.circuit = circuit; }
    }

    /// <summary>One of the nine interlocking triangles: a horizontal base and an apex on the vertical axis.</summary>
    public readonly struct YantraTriangle
    {
        public readonly bool pointsUp;
        public readonly float baseY, halfWidth, apexY;
        public YantraTriangle(bool pointsUp, float baseY, float halfWidth, float apexY)
        {
            this.pointsUp = pointsUp; this.baseY = baseY; this.halfWidth = halfWidth; this.apexY = apexY;
        }
        public YPoint Left => new YPoint(-halfWidth, baseY);
        public YPoint Right => new YPoint(halfWidth, baseY);
        public YPoint Apex => new YPoint(0f, apexY);
    }

    /// <summary>
    /// The Sri Yantra as pure geometry, engine-free so it can be tested and reused by any scene (finale, background
    /// motifs, the HUD lotus). The figure is traditional and public domain. Triangle data is the published
    /// "concurrent" solution (texample.net/sri-yantra, circle radius 100 centred at 150,150) converted to a unit
    /// circle with +y up. Apexes land exactly on other triangles' bases, which is what makes the figure interlock.
    ///
    /// Nine circuits (avaranas), outside in, the order a pilgrim walks it and the order it lights in the game:
    ///   0 square with four gates (bhupura)   1 sixteen-petal lotus   2 eight-petal lotus
    ///   3 fourteen outer triangles            4 outer ten             5 inner ten
    ///   6 inner eight                         7 central triangle      8 the bindu
    /// The rings outside the triangles are exact; for circuits 3..7 each stroke piece is assigned by its distance
    /// from the bindu (<see cref="YantraLayout.triangleCircuitRadii"/>), a close visual match without solving every
    /// sub-triangle.
    /// </summary>
    public static class SriYantra
    {
        public const int CircuitCount = 9;
        public const int BinduCircuit = 8;

        // (x - 150) / 100, -(y - 150) / 100 of the published figure.
        public static readonly YantraTriangle[] Triangles =
        {
            Down(123.20508075688774, 246.34330440022853, 250.0),               // D1, largest down
            Up(174.24660560764943, 247.01598897350425, 50.0),                  // U1, largest up
            Down(103.12199145016105, 219.0161516104787, 220.03828947357886),   // D2
            Up(197.92315674002487, 221.73532002085986, 78.10499177949904),     // U2
            Down(78.10499177949904, 209.51430770485734, 160.66014976539617),   // D3
            Up(220.03828947357886, 201.281766872662, 123.20508075688774),      // U3
            Down(134.30757626706648, 183.64857394989576, 197.92315674002487),  // D4
            Up(160.66014976539617, 185.0511499399964, 103.12199145016105),     // U4
            Down(144.79777263138968, 175.38809196927207, 174.24660560764943),  // D5, innermost down
        };

        static YantraTriangle Down(double baseY, double rightX, double apexY) => Make(false, baseY, rightX, apexY);
        static YantraTriangle Up(double baseY, double rightX, double apexY) => Make(true, baseY, rightX, apexY);
        static YantraTriangle Make(bool up, double baseY, double rightX, double apexY) =>
            new YantraTriangle(up, (float)(-(baseY - 150.0) / 100.0), (float)((rightX - 150.0) / 100.0), (float)(-(apexY - 150.0) / 100.0));

        /// <summary>
        /// Where the bindu sits: the middle of the innermost triangle, between the smallest down triangle's base and
        /// the smallest up triangle's base, on the axis.
        /// </summary>
        public static YPoint Bindu
        {
            get
            {
                var d5 = Triangles[8];
                float top = d5.baseY, bottom = Math.Max(d5.apexY, Triangles[7].baseY);
                return new YPoint(0f, (top + bottom) * 0.5f);
            }
        }

        /// <summary>Every stroke of the figure, for meshes, previews and tests.</summary>
        public static List<YantraStroke> Strokes(YantraLayout layout)
        {
            var list = new List<YantraStroke>(2048);
            AddTriangles(list, layout);
            AddPetals(list, layout.innerLotusInner, layout.innerLotusOuter, 8, 2, layout.curveSteps);
            AddPetals(list, layout.outerLotusInner, layout.outerLotusOuter, 16, 1, layout.curveSteps);
            AddCircles(list, layout);
            AddBhupura(list, layout);
            return list;
        }

        static void AddTriangles(List<YantraStroke> list, YantraLayout layout)
        {
            YPoint bindu = Bindu;
            foreach (var t in Triangles)
            {
                AddSplit(list, t.Left, t.Right, layout, bindu);
                AddSplit(list, t.Left, t.Apex, layout, bindu);
                AddSplit(list, t.Right, t.Apex, layout, bindu);
            }
            // The circle the triangles are inscribed in belongs with the outer triangles.
            AddCircle(list, 1f, 3, layout.circleSteps);
        }

        static void AddSplit(List<YantraStroke> list, YPoint a, YPoint b, YantraLayout layout, YPoint bindu)
        {
            int n = Math.Max(1, layout.triangleEdgeSteps);
            for (int i = 0; i < n; i++)
            {
                var p = YPoint.Lerp(a, b, (float)i / n);
                var q = YPoint.Lerp(a, b, (float)(i + 1) / n);
                var mid = YPoint.Lerp(p, q, 0.5f);
                float r = new YPoint(mid.x - bindu.x, mid.y - bindu.y).Length;
                list.Add(new YantraStroke(p, q, layout.TriangleCircuitAt(r)));
            }
        }

        static void AddPetals(List<YantraStroke> list, float rIn, float rOut, int count, int circuit, int steps)
        {
            AddCircle(list, rIn, circuit, steps * count / 2);
            float half = (float)Math.PI / count;
            for (int i = 0; i < count; i++)
            {
                float a = (float)(Math.PI / 2 + i * 2 * Math.PI / count); // a petal points straight up
                // Each side: from the base ring at a +/- half, bulging out, to the tip at rOut. Quadratic Bezier.
                for (int side = -1; side <= 1; side += 2)
                {
                    var p0 = Polar(rIn, a + side * half);
                    var p1 = Polar(rIn + (rOut - rIn) * 0.72f, a + side * half * 1.05f);
                    var p2 = Polar(rOut, a);
                    YPoint prev = p0;
                    for (int s = 1; s <= steps; s++)
                    {
                        float t = (float)s / steps, u = 1f - t;
                        var pt = new YPoint(u * u * p0.x + 2 * u * t * p1.x + t * t * p2.x, u * u * p0.y + 2 * u * t * p1.y + t * t * p2.y);
                        list.Add(new YantraStroke(prev, pt, circuit));
                        prev = pt;
                    }
                }
            }
        }

        static void AddCircles(List<YantraStroke> list, YantraLayout layout)
        {
            // Three girdles between the lotus and the square; they belong with the sixteen petals.
            foreach (float r in layout.girdleRadii) AddCircle(list, r, 1, layout.circleSteps);
        }

        static void AddCircle(List<YantraStroke> list, float r, int circuit, int steps)
        {
            steps = Math.Max(8, steps);
            for (int i = 0; i < steps; i++)
                list.Add(new YantraStroke(Polar(r, i * 2 * Math.PI / steps), Polar(r, (i + 1) * 2 * Math.PI / steps), circuit));
        }

        /// <summary>Three nested squares, each with a T-shaped gate in the middle of every side.</summary>
        static void AddBhupura(List<YantraStroke> list, YantraLayout layout)
        {
            float h0 = layout.squareHalfSizes[0];
            foreach (float h in layout.squareHalfSizes)
            {
                // Outer squares trace the same T-gate outline, offset outward by d, so the lines nest cleanly.
                float d = h - h0;
                float gateHalf = layout.gateHalfWidth + d, gateCap = layout.gateCapHalfWidth + d;
                float step = h0 + layout.gateDepth * 0.6f - d, top = h0 + layout.gateDepth + d;
                // One side, drawn along +x at height h, then rotated to all four sides.
                var side = new[]
                {
                    new YPoint(-h, h), new YPoint(-gateHalf, h), new YPoint(-gateHalf, step),
                    new YPoint(-gateCap, step), new YPoint(-gateCap, top),
                    new YPoint(gateCap, top), new YPoint(gateCap, step),
                    new YPoint(gateHalf, step), new YPoint(gateHalf, h), new YPoint(h, h),
                };
                for (int quarter = 0; quarter < 4; quarter++)
                    for (int i = 0; i < side.Length - 1; i++)
                        list.Add(new YantraStroke(Rotate(side[i], quarter), Rotate(side[i + 1], quarter), 0));
            }
        }

        static YPoint Rotate(YPoint p, int quarterTurns)
        {
            switch (quarterTurns & 3)
            {
                case 1: return new YPoint(-p.y, p.x);
                case 2: return new YPoint(-p.x, -p.y);
                case 3: return new YPoint(p.y, -p.x);
                default: return p;
            }
        }

        static YPoint Polar(float r, double a) => new YPoint((float)(r * Math.Cos(a)), (float)(r * Math.Sin(a)));
    }

    /// <summary>Proportions of the rings around the triangles and how finely curves are cut. Cosmetic only.</summary>
    [Serializable]
    public sealed class YantraLayout
    {
        public float innerLotusInner = 1.06f, innerLotusOuter = 1.34f;   // eight petals
        public float outerLotusInner = 1.38f, outerLotusOuter = 1.64f;   // sixteen petals
        public float[] girdleRadii = { 1.70f, 1.75f, 1.80f };
        public float[] squareHalfSizes = { 1.90f, 1.94f, 1.98f };
        /// <summary>Gate of the innermost square; outer squares offset it outward. Keep 0.6 x depth above twice the square spacing.</summary>
        public float gateHalfWidth = 0.28f, gateCapHalfWidth = 0.42f, gateDepth = 0.30f;

        /// <summary>Distance from the bindu where circuits 7, 6, 5, 4 end; beyond the last is circuit 3.</summary>
        public float[] triangleCircuitRadii = { 0.16f, 0.30f, 0.46f, 0.66f };

        public int triangleEdgeSteps = 24;
        public int curveSteps = 6;
        public int circleSteps = 96;

        public int TriangleCircuitAt(float distanceFromBindu)
        {
            for (int i = 0; i < triangleCircuitRadii.Length; i++)
                if (distanceFromBindu < triangleCircuitRadii[i]) return 7 - i;
            return 3;
        }

        /// <summary>Outer edge of the whole figure (top of the gates).</summary>
        public float Extent => 2f * squareHalfSizes[squareHalfSizes.Length - 1] - squareHalfSizes[0] + gateDepth;
    }
}
