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
    /// motifs, the HUD lotus). The figure is traditional and public domain.
    ///
    /// Triangle data: the published solution at texample.net/sri-yantra (circle radius 100 at 150,150), refined by
    /// least squares (largest move 0.0025 of the radius) so that every classical condition holds to double
    /// precision: the two large triangles inscribed in the circle, seven apexes on other triangles' bases, the
    /// base corners of the three innermost triangles on the sides around them, and all 18 points where three lines
    /// meet (<see cref="Concurrencies"/>, checked by YantraTests). The published data missed one of these by 0.0013.
    /// The figure is plain coordinates, so it is exact at any resolution or aspect ratio, like vector art.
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

        // Unit circle, +y up: (pointsUp, base y, base half-width, apex y). Apex heights repeat other triangles'
        // base heights exactly; that is what makes the figure interlock.
        public static readonly YantraTriangle[] Triangles =
        {
            new YantraTriangle(false, 0.2676466397f, 0.9635171385f, -1.0f), // D1, largest down
            new YantraTriangle(true, -0.2423841201f, 0.9701803637f, 1.0f), // U1, largest up
            new YantraTriangle(false, 0.4678704530f, 0.6902579025f, -0.6997889596f), // D2
            new YantraTriangle(true, -0.4791301879f, 0.7176717516f, 0.7189049811f), // U2
            new YantraTriangle(false, 0.7189049811f, 0.5976122372f, -0.1050657518f), // D3
            new YantraTriangle(true, -0.6997889596f, 0.5128869551f, 0.2676466397f), // U3
            new YantraTriangle(false, 0.1575125827f, 0.3362968603f, -0.4791301879f), // D4
            new YantraTriangle(true, -0.1050657518f, 0.3515686077f, 0.4678704530f), // U4
            new YantraTriangle(false, 0.0523250757f, 0.2549894884f, -0.2423841201f), // D5, innermost down
        };

        public enum Side { Base, Right, Left }

        /// <summary>Endpoints of one side of triangle <paramref name="tri"/>.</summary>
        public static (YPoint a, YPoint b) Line(int tri, Side side)
        {
            var t = Triangles[tri];
            switch (side)
            {
                case Side.Base: return (t.Left, t.Right);
                case Side.Right: return (t.Right, t.Apex);
                default: return (t.Apex, t.Left);
            }
        }

        /// <summary>The 18 points where three lines meet (triangle index, side). Mirror pairs listed separately.</summary>
        public static readonly (int tri, Side side)[][] Concurrencies =
        {
            new[] { (0, Side.Base), (1, Side.Right), (2, Side.Right) }, // D1b U1r D2r
            new[] { (0, Side.Base), (1, Side.Left), (2, Side.Left) }, // D1b U1l D2l
            new[] { (0, Side.Base), (3, Side.Right), (4, Side.Right) }, // D1b U2r D3r
            new[] { (0, Side.Base), (3, Side.Left), (4, Side.Left) }, // D1b U2l D3l
            new[] { (0, Side.Right), (1, Side.Base), (3, Side.Right) }, // D1r U1b U2r
            new[] { (0, Side.Right), (3, Side.Base), (5, Side.Right) }, // D1r U2b U3r
            new[] { (0, Side.Left), (1, Side.Base), (3, Side.Left) }, // D1l U1b U2l
            new[] { (0, Side.Left), (3, Side.Base), (5, Side.Left) }, // D1l U2b U3l
            new[] { (1, Side.Base), (2, Side.Right), (5, Side.Right) }, // U1b D2r U3r
            new[] { (1, Side.Base), (2, Side.Left), (5, Side.Left) }, // U1b D2l U3l
            new[] { (1, Side.Right), (2, Side.Base), (4, Side.Right) }, // U1r D2b D3r
            new[] { (1, Side.Left), (2, Side.Base), (4, Side.Left) }, // U1l D2b D3l
            new[] { (4, Side.Right), (5, Side.Right), (8, Side.Base) }, // D3r U3r D5b
            new[] { (4, Side.Right), (6, Side.Base), (7, Side.Right) }, // D3r D4b U4r
            new[] { (4, Side.Left), (5, Side.Left), (8, Side.Base) }, // D3l U3l D5b
            new[] { (4, Side.Left), (6, Side.Base), (7, Side.Left) }, // D3l D4b U4l
            new[] { (5, Side.Right), (6, Side.Right), (7, Side.Base) }, // U3r D4r U4b
            new[] { (5, Side.Left), (6, Side.Left), (7, Side.Base) }, // U3l D4l U4b
        };

        /// <summary>Base corners of the innermost triangles that sit on another triangle's side: (tri, right corner?, on tri, side).</summary>
        public static readonly (int tri, bool right, int onTri, Side onSide)[] CornerContacts =
        {
            (6, false, 3, Side.Left), (6, true, 3, Side.Right),  // D4 base on U2's sides
            (7, false, 2, Side.Left), (7, true, 2, Side.Right),  // U4 base on D2's sides
            (8, false, 7, Side.Left), (8, true, 7, Side.Right),  // D5 base on U4's sides
        };

        /// <summary>
        /// Where the bindu sits: the centroid of the central triangle (trikona), which is bounded by the innermost
        /// down triangle's base and the sides of D3, whose apex rests on U4's base. It lands at the circle's centre
        /// to within 0.001 of the radius, as in the traditional figure.
        /// </summary>
        public static YPoint Bindu => new YPoint(0f, (2f * Triangles[8].baseY + Triangles[4].apexY) / 3f);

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
                // Each side: from the base ring at a +/- half, swelling outward, then tapering to a pointed tip
                // at rOut (cubic Bezier), so the petals read as lotus petals rather than arches.
                for (int side = -1; side <= 1; side += 2)
                {
                    float h = rOut - rIn;
                    var p0 = Polar(rIn, a + side * half);
                    var p1 = Polar(rIn + h * 0.45f, a + side * half * 1.12f);
                    var p2 = Polar(rIn + h * 0.85f, a + side * half * 0.45f);
                    var p3 = Polar(rOut, a);
                    YPoint prev = p0;
                    for (int s = 1; s <= steps; s++)
                    {
                        float t = (float)s / steps, u = 1f - t;
                        float b0 = u * u * u, b1 = 3f * u * u * t, b2 = 3f * u * t * t, b3 = t * t * t;
                        var pt = new YPoint(b0 * p0.x + b1 * p1.x + b2 * p2.x + b3 * p3.x, b0 * p0.y + b1 * p1.y + b2 * p2.y + b3 * p3.y);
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
        public int curveSteps = 14;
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
