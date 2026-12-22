using System.Collections.Generic;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    public static class GizmoBoundsUtility
    {
        static readonly float[] CardinalAngles = { 0f, math.PI * 0.5f, math.PI, math.PI * 1.5f };
        public static Bounds2D ForCircle(in Circle g, float strokeExpand = 0f)
        {
            var r = math.max(0f, g.Radius) + strokeExpand;
            var rr = new float2(r, r);
            return new Bounds2D(g.Center - rr, g.Center + rr);
        }

        public static Bounds2D ForEllipse(in Ellipse g, float strokeExpand = 0f)
        {
            float c = math.cos(g.Rotation);
            float s = math.sin(g.Rotation);
            float rx = math.max(0f, g.Radii.x);
            float ry = math.max(0f, g.Radii.y);
            // Axis-aligned extents of rotated ellipse
            float ex = math.sqrt(c * c * rx * rx + s * s * ry * ry) + strokeExpand;
            float ey = math.sqrt(s * s * rx * rx + c * c * ry * ry) + strokeExpand;
            return new Bounds2D(g.Center - new float2(ex, ey), g.Center + new float2(ex, ey));
        }

        public static Bounds2D ForRectangle(in Rectangle g, float strokeExpand = 0f)
        {
            float c = math.abs(math.cos(g.Rotation));
            float s = math.abs(math.sin(g.Rotation));
            float hx = math.max(0f, g.Size.x) * 0.5f;
            float hy = math.max(0f, g.Size.y) * 0.5f;
            float ex = c * hx + s * hy + strokeExpand;
            float ey = s * hx + c * hy + strokeExpand;
            return new Bounds2D(g.Center - new float2(ex, ey), g.Center + new float2(ex, ey));
        }

        public static Bounds2D ForTriangle(in Triangle g, float strokeExpand = 0f)
        {
            var b = Bounds2D.Empty;
            b.Encapsulate(g.A);
            b.Encapsulate(g.B);
            b.Encapsulate(g.C);
            return strokeExpand > 0f ? b.Expanded(strokeExpand) : b;
        }

        public static Bounds2D ForLine(in Line g, float strokeExpand = 0f)
        {
            var b = Bounds2D.Empty;
            b.Encapsulate(g.Start);
            b.Encapsulate(g.End);
            return strokeExpand > 0f ? b.Expanded(strokeExpand) : b;
        }

        public static Bounds2D ForSector(in Sector g, float strokeExpand = 0f)
        {
            // Conservative: include center and arc sample points; for v1 this is sufficient.
            float r = math.max(0f, g.Radius) + strokeExpand;
            var b = Bounds2D.Empty;
            b.Encapsulate(g.Center);
            int steps = math.max(8, (int)math.ceil(math.abs(g.SweepAngle) / (math.PI / 8f)));
            for (int i = 0; i <= steps; i++)
            {
                float t = g.StartAngle + g.SweepAngle * (i / (float)steps);
                float2 p = g.Center + new float2(math.cos(t), math.sin(t)) * r;
                b.Encapsulate(p);
            }
            // Also include cardinal directions if within sweep
            IncludeCardinals(ref b, g.Center, r, g.StartAngle, g.SweepAngle);
            return b;
        }

        public static Bounds2D ForVertices(IReadOnlyList<float2> vertices, VertexRange range, float strokeExpand = 0f)
        {
            var b = Bounds2D.Empty;
            int end = math.min(vertices.Count, range.Start + range.Count);
            for (int i = math.max(0, range.Start); i < end; i++)
                b.Encapsulate(vertices[i]);
            return strokeExpand > 0f && b.IsValid ? b.Expanded(strokeExpand) : b;
        }

        public static Bounds2D ForArc(in Arc g, float strokeExpand = 0f)
        {
            // Conservative: same as sector arc but no center requirement except bounds already include arc points.
            float r = math.max(0f, g.Radius) + strokeExpand;
            var b = Bounds2D.Empty;
            int steps = math.max(8, (int)math.ceil(math.abs(g.SweepAngle) / (math.PI / 16f)));
            for (int i = 0; i <= steps; i++)
            {
                float t = g.StartAngle + g.SweepAngle * (i / (float)steps);
                b.Encapsulate(g.Center + new float2(math.cos(t), math.sin(t)) * r);
            }
            IncludeCardinals(ref b, g.Center, r, g.StartAngle, g.SweepAngle);
            return b.IsValid ? b : Bounds2D.FromCenterSize(g.Center, float2.zero);
        }

        public static Bounds2D ForCapsule(in Capsule g, float strokeExpand = 0f)
        {
            float2 size = math.max(0f, g.Size);
            float radius = math.min(size.x, size.y) * 0.5f;
            float2 inner = math.max(0f, size - new float2(radius * 2f));
            float c = math.abs(math.cos(g.Rotation));
            float s = math.abs(math.sin(g.Rotation));
            float hx = inner.x * 0.5f + radius + strokeExpand;
            float hy = inner.y * 0.5f + radius + strokeExpand;
            float ex = c * hx + s * hy;
            float ey = s * hx + c * hy;
            return new Bounds2D(g.Center - new float2(ex, ey), g.Center + new float2(ex, ey));
        }

        public static Bounds2D ForBezier(in Bezier g, float strokeExpand = 0f)
        {
            var b = Bounds2D.Empty;
            b.Encapsulate(g.P0); b.Encapsulate(g.P1); b.Encapsulate(g.P2); b.Encapsulate(g.P3);
            // Sample curve for tighter bounds.
            const int steps = 24;
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                b.Encapsulate(EvalBezier(g, t));
            }
            return strokeExpand > 0f ? b.Expanded(strokeExpand) : b;
        }

        public static Bounds2D ForRoundedRectangle(in RoundedRectangle g, float strokeExpand = 0f)
        {
            // Rounded rect is inside its bounding rectangle; use rectangle bounds.
            return ForRectangle(new Rectangle { Center = g.Center, Size = g.Size, Rotation = g.Rotation }, strokeExpand);
        }

        public static Bounds2D ForRing(in Ring g, float strokeExpand = 0f)
        {
            float r = math.max(0f, math.max(g.InnerRadius, g.OuterRadius)) + strokeExpand;
            var rr = new float2(r, r);
            return new Bounds2D(g.Center - rr, g.Center + rr);
        }

        public static Bounds2D ForRegularPolygon(in RegularPolygon g, float strokeExpand = 0f)
        {
            float r = math.max(0f, g.Radius) + math.max(0f, g.CornerRadius) + strokeExpand;
            var rr = new float2(r, r);
            return new Bounds2D(g.Center - rr, g.Center + rr);
        }

        public static float2 EvalBezier(in Bezier g, float t)
        {
            float u = 1f - t;
            float uu = u * u;
            float tt = t * t;
            return uu * u * g.P0 + 3f * uu * t * g.P1 + 3f * u * tt * g.P2 + tt * t * g.P3;
        }

        static void IncludeCardinals(ref Bounds2D b, float2 center, float r, float start, float sweep)
        {
            // Check 0,90,180,270 degrees
            for (int i = 0; i < CardinalAngles.Length; i++)
            {
                if (AngleInSweep(CardinalAngles[i], start, sweep))
                {
                    float a = CardinalAngles[i];
                    b.Encapsulate(center + new float2(math.cos(a), math.sin(a)) * r);
                }
            }
        }

        static bool AngleInSweep(float angle, float start, float sweep)
        {
            if (sweep == 0f) return false;
            float s = start;
            float e = start + sweep;
            if (sweep < 0f) { (s, e) = (e, s); }
            // Normalize angle into [s, s+2pi)
            float twoPi = math.PI * 2f;
            float a = angle;
            while (a < s) a += twoPi;
            while (a > s + twoPi) a -= twoPi;
            if (a <= e) return true;
            a -= twoPi;
            return a >= s && a <= e;
        }

        /// <summary>
        /// Conservative stroke expand in world units when camera pixels-per-world-unit is unknown.
        /// Prefer <see cref="StrokeExpand(in GizmoStyle, float)"/> when ppwu is available.
        /// </summary>
        public static float StrokeExpand(in GizmoStyle style)
        {
            if (style.RenderMode == GizmoRenderMode.Fill) return 0f;
            float w = math.max(0f, style.StrokeWidth);
            // Screen-space stroke width is in pixels; without ppwu, fall back to treating it as world units.
            return w * 0.5f;
        }

        /// <summary>
        /// Stroke expand in world units. For Screen-space strokes, converts using pixelsPerWorldUnit.
        /// When pixelsPerWorldUnit is unknown (&lt;=0), falls back to the conservative no-ppwu value.
        /// </summary>
        public static float StrokeExpand(in GizmoStyle style, float pixelsPerWorldUnit)
        {
            if (style.RenderMode == GizmoRenderMode.Fill) return 0f;
            float w = math.max(0f, style.StrokeWidth);
            if (style.StrokeSpace == GizmoStrokeSpace.Screen)
                return pixelsPerWorldUnit > 0.0001f ? (w * 0.5f / pixelsPerWorldUnit) : w * 0.5f;
            return w * 0.5f;
        }
    }
}
