using System.Collections.Generic;
using Shapes;
using Unity.Mathematics;
using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    public sealed class ShapesGizmoRenderer : IGizmoRenderer
    {
        public int LastTotalCount { get; private set; }
        public int LastDrawnCount { get; private set; }
        public int LastCulledCount { get; private set; }

        readonly List<float2> _vertexBuffer = new List<float2>(256);
        readonly List<int> _drawOrder = new List<int>(256);
        readonly RecordOrderComparer _orderComparer = new RecordOrderComparer();

        public void Draw(GizmoStore store, in GizmoRenderContext context)
        {
            LastTotalCount = store.Count;
            LastDrawnCount = 0;
            LastCulledCount = 0;
            _drawOrder.Clear();
            var records = store.Records;
            for (int i = 0; i < records.Count; i++)
            {
                var rec = records[i];
                if ((rec.Flags & GizmoFlags.Visible) == 0) continue;
                _drawOrder.Add(i);
            }
            if (_drawOrder.Count == 0) return;

            _orderComparer.Records = records;
            _drawOrder.Sort(_orderComparer);

            for (int i = 0; i < _drawOrder.Count; i++)
            {
                int idx = _drawOrder[i];
                var rec = records[idx];
                if (!context.LayerVisible(rec.LayerId)) { LastCulledCount++; continue; }
                if (context.UseViewCulling && !IntersectsView(in rec, in context)) { LastCulledCount++; continue; }
                DrawRecord(store, in rec, in context);
                LastDrawnCount++;
            }
        }

        void DrawRecord(GizmoStore store, in GizmoRecord rec, in GizmoRenderContext context)
        {
            var style = rec.Style;
            bool fill = style.RenderMode == GizmoRenderMode.Fill || style.RenderMode == GizmoRenderMode.FillAndStroke;
            bool stroke = style.RenderMode == GizmoRenderMode.Stroke || style.RenderMode == GizmoRenderMode.FillAndStroke;

            ApplyStyle(in style, in context);
            Color fillColor = style.FillColor;
            Color strokeColor = style.StrokeColor;

            switch (rec.Type)
            {
                case GizmoShapeType.Circle:
                    if (store.TryGetCircle(rec.Id, out var circle)) DrawCircle(circle, fill, stroke, fillColor, strokeColor);
                    break;
                case GizmoShapeType.Ellipse:
                    if (store.TryGetEllipse(rec.Id, out var ellipse)) DrawEllipse(ellipse, fill, stroke, fillColor, strokeColor);
                    break;
                case GizmoShapeType.Rectangle:
                    if (store.TryGetRectangle(rec.Id, out var rect)) DrawRectangle(rect, fill, stroke, fillColor, strokeColor);
                    break;
                case GizmoShapeType.Triangle:
                    if (store.TryGetTriangle(rec.Id, out var tri)) DrawTriangle(tri, fill, stroke, fillColor, strokeColor);
                    break;
                case GizmoShapeType.Sector:
                    if (store.TryGetSector(rec.Id, out var sector)) DrawSector(sector, fill, stroke, fillColor, strokeColor);
                    break;
                case GizmoShapeType.Line:
                    if (store.TryGetLine(rec.Id, out var line)) DrawLine(line.Start, line.End, stroke, strokeColor);
                    break;
                case GizmoShapeType.Polygon:
                    if (store.TryGetPolygon(rec.Id, out _, out var pRange))
                    {
                        store.CopyPathVertices(pRange, _vertexBuffer);
                        DrawPolygon(_vertexBuffer, fill, stroke, fillColor, strokeColor);
                    }
                    break;
                case GizmoShapeType.Polyline:
                    if (store.TryGetPolyline(rec.Id, out var polyline, out var plRange))
                    {
                        store.CopyPathVertices(plRange, _vertexBuffer);
                        DrawPolyline(_vertexBuffer, polyline.Closed, stroke, strokeColor);
                    }
                    break;
                case GizmoShapeType.Arc:
                    if (store.TryGetArc(rec.Id, out var arc)) DrawArc(arc, stroke, strokeColor);
                    break;
                case GizmoShapeType.Capsule:
                    if (store.TryGetCapsule(rec.Id, out var capsule)) DrawCapsule(capsule, fill, stroke, fillColor, strokeColor);
                    break;
                case GizmoShapeType.Bezier:
                    if (store.TryGetBezier(rec.Id, out var bezier)) DrawBezier(bezier, stroke, strokeColor);
                    break;
                case GizmoShapeType.RoundedRectangle:
                    if (store.TryGetRoundedRectangle(rec.Id, out var rr)) DrawRoundedRectangle(rr, fill, stroke, fillColor, strokeColor);
                    break;
            }
        }

        static bool IntersectsView(in GizmoRecord rec, in GizmoRenderContext ctx)
        {
            if (!rec.Bounds.IsValid) return false;
            var b = rec.Bounds;
            float expand = GizmoBoundsUtility.StrokeExpand(rec.Style, ctx.PixelsPerWorldUnit);
            b = b.Expanded(expand);
            return b.Intersects(ctx.ViewBounds);
        }

        static float ResolveThickness(in GizmoStyle style, in GizmoRenderContext ctx)
        {
            float w = math.max(0f, style.StrokeWidth);
            if (style.StrokeSpace == GizmoStrokeSpace.World && ctx.PixelsPerWorldUnit > 0f)
                return w;
            return w;
        }

        static void ApplyStyle(in GizmoStyle style, in GizmoRenderContext ctx)
        {
            global::Shapes.Draw.ThicknessSpace = style.StrokeSpace == GizmoStrokeSpace.World ? ThicknessSpace.Meters : ThicknessSpace.Pixels;
            global::Shapes.Draw.Thickness = math.max(0f, style.StrokeWidth);
            if (style.StrokeSpace == GizmoStrokeSpace.World && ctx.PixelsPerWorldUnit > 0f)
            {
                // Shapes meters thickness is world units; keep as-is.
            }
            global::Shapes.Draw.LineEndCaps = ToEndCap(style.EndCap);
            global::Shapes.Draw.PolylineJoins = ToJoin(style.Join);
            if (style.HasDash)
            {
                global::Shapes.Draw.UseDashes = true;
                DashSpace space = style.StrokeSpace == GizmoStrokeSpace.World ? DashSpace.Meters : DashSpace.Meters;
                // Use relative or meter dashes based on stroke space. For pixels, use ThicknessSpace pixels but DashStyle expects dash space.
                if (style.StrokeSpace == GizmoStrokeSpace.Screen)
                {
                    // Screen pixels: approximate by converting to meters via PixelsPerWorldUnit when available, else relative.
                    if (ctx.PixelsPerWorldUnit > 0f)
                    {
                        float pxToWorld = 1f / ctx.PixelsPerWorldUnit;
                        global::Shapes.Draw.DashStyle = DashStyle.MeterDashes(DashType.Basic, style.DashLength * pxToWorld, style.DashGap * pxToWorld, DashSnapping.Off, style.DashOffset);
                    }
                    else
                    {
                        global::Shapes.Draw.DashStyle = DashStyle.RelativeDashes(DashType.Basic, math.max(0.01f, style.DashLength), math.max(0.01f, style.DashGap), DashSnapping.Off, style.DashOffset);
                    }
                }
                else
                {
                    global::Shapes.Draw.DashStyle = DashStyle.MeterDashes(DashType.Basic, math.max(0.0001f, style.DashLength), math.max(0.0001f, style.DashGap), DashSnapping.Off, style.DashOffset);
                }
            }
            else
            {
                global::Shapes.Draw.UseDashes = false;
            }
        }

        static LineEndCap ToEndCap(GizmoLineEndCap cap)
        {
            switch (cap)
            {
                case GizmoLineEndCap.Square: return LineEndCap.Square;
                case GizmoLineEndCap.Round: return LineEndCap.Round;
                default: return LineEndCap.None;
            }
        }

        static PolylineJoins ToJoin(GizmoLineJoin join)
        {
            switch (join)
            {
                case GizmoLineJoin.Simple: return PolylineJoins.Simple;
                case GizmoLineJoin.Round: return PolylineJoins.Round;
                case GizmoLineJoin.Bevel: return PolylineJoins.Bevel;
                default: return PolylineJoins.Miter;
            }
        }

        static void DrawCircle(in Circle circle, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            float r = math.max(0f, circle.Radius);
            Vector3 c = new Vector3(circle.Center.x, circle.Center.y, 0f);
            if (fill) global::Shapes.Draw.Disc(c, r, fillColor);
            if (stroke) global::Shapes.Draw.Ring(c, r, strokeColor);
        }

        static void DrawEllipse(in Ellipse ellipse, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            // Shapes has no native ellipse primitive; approximate with polyline/polygon.
            int segments = math.clamp((int)math.ceil(math.max(ellipse.Radii.x, ellipse.Radii.y) * 2f * math.PI / 0.2f), 24, 128);
            var pts = new List<Vector3>(segments);
            float rx = math.max(0f, ellipse.Radii.x);
            float ry = math.max(0f, ellipse.Radii.y);
            float rot = ellipse.Rotation;
            float rc = math.cos(rot), rs = math.sin(rot);
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * math.PI * 2f;
                float x = math.cos(a) * rx;
                float y = math.sin(a) * ry;
                pts.Add(new Vector3(ellipse.Center.x + x * rc - y * rs, ellipse.Center.y + x * rs + y * rc, 0f));
            }
            if (fill) DrawPolygonFill(pts, fillColor);
            if (stroke) DrawPolylinePath(pts, true, strokeColor);
        }

        static void DrawRectangle(in Rectangle rect, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            Vector3 c = new Vector3(rect.Center.x, rect.Center.y, 0f);
            Quaternion q = Quaternion.Euler(0f, 0f, rect.Rotation * Mathf.Rad2Deg);
            Vector2 size = new Vector2(math.max(0f, rect.Size.x), math.max(0f, rect.Size.y));
            if (fill) global::Shapes.Draw.Rectangle(c, q, size, fillColor);
            if (stroke) global::Shapes.Draw.RectangleBorder(c, q, size, global::Shapes.Draw.Thickness, strokeColor);
        }

        static void DrawTriangle(in Triangle tri, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            Vector3 a = V(tri.A), b = V(tri.B), c = V(tri.C);
            if (fill) global::Shapes.Draw.Triangle(a, b, c, fillColor);
            if (stroke)
            {
                var path = new PolylinePath();
                path.AddPoint(a);
                path.AddPoint(b);
                path.AddPoint(c);
                global::Shapes.Draw.Polyline(path, true, strokeColor);
                path.Dispose();
            }
        }

        static void DrawSector(in Sector sector, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            float r = math.max(0f, sector.Radius);
            Vector3 c = new Vector3(sector.Center.x, sector.Center.y, 0f);
            float start = sector.StartAngle;
            float end = sector.StartAngle + sector.SweepAngle;
            if (fill) global::Shapes.Draw.Pie(c, r, start, end, fillColor);
            if (stroke) global::Shapes.Draw.Arc(c, r, start, end, strokeColor);
        }

        static void DrawArc(in Arc arc, bool stroke, Color strokeColor)
        {
            if (!stroke) return;
            float r = math.max(0f, arc.Radius);
            Vector3 c = new Vector3(arc.Center.x, arc.Center.y, 0f);
            float start = arc.StartAngle;
            float end = arc.StartAngle + arc.SweepAngle;
            global::Shapes.Draw.Arc(c, r, start, end, strokeColor);
        }

        static void DrawLine(float2 a, float2 b, bool stroke, Color strokeColor)
        {
            if (!stroke) return;
            global::Shapes.Draw.Line(V(a), V(b), strokeColor);
        }

        static void DrawPolygon(IReadOnlyList<float2> verts, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            if (verts.Count < 3) return;
            var pts = ToV3(verts);
            if (fill) DrawPolygonFill(pts, fillColor);
            if (stroke) DrawPolylinePath(pts, true, strokeColor);
        }

        static void DrawPolyline(IReadOnlyList<float2> verts, bool closed, bool stroke, Color strokeColor)
        {
            if (!stroke || verts.Count < 2) return;
            var pts = ToV3(verts);
            DrawPolylinePath(pts, closed, strokeColor);
        }

        static void DrawCapsule(in Capsule capsule, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            float2 size = math.max(0f, capsule.Size);
            float radius = math.min(size.x, size.y) * 0.5f;
            float2 inner = math.max(0f, size - new float2(radius * 2f));
            float2 halfInner = inner * 0.5f;
            float rot = capsule.Rotation;
            float rc = math.cos(rot), rs = math.sin(rot);
            float2 ax = new float2(rc, rs);
            float2 a = capsule.Center - ax * halfInner.x;
            float2 b = capsule.Center + ax * halfInner.x;
            Vector3 va = V(a), vb = V(b);
            if (fill)
            {
                // Shapes doesn't have filled capsule in 2D immediate API; approximate with poly.
                DrawCapsuleFallback(capsule, true, false, fillColor, strokeColor);
            }
            if (stroke)
            {
                // Use polyline for stroke to support dash/cap/join consistently.
                DrawCapsuleFallback(capsule, false, true, fillColor, strokeColor);
            }
        }

        static void DrawCapsuleFallback(in Capsule capsule, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            int seg = 24;
            var pts = new List<Vector3>(seg * 4);
            BuildCapsulePoints(capsule, pts, seg);
            if (fill) DrawPolygonFill(pts, fillColor);
            if (stroke) DrawPolylinePath(pts, true, strokeColor);
        }

        static void DrawRoundedRectangle(in RoundedRectangle rr, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            int seg = 8;
            var pts = new List<Vector3>(seg * 4);
            BuildRoundedRectPoints(rr, pts, seg);
            if (fill) DrawPolygonFill(pts, fillColor);
            if (stroke) DrawPolylinePath(pts, true, strokeColor);
        }

        static void DrawBezier(in Bezier bezier, bool stroke, Color strokeColor)
        {
            if (!stroke) return;
            int segments = 48;
            var pts = new List<Vector3>(segments + 1);
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float u = 1f - t;
                float2 p = u * u * u * bezier.P0 + 3f * u * u * t * bezier.P1 + 3f * u * t * t * bezier.P2 + t * t * t * bezier.P3;
                pts.Add(V(p));
            }
            DrawPolylinePath(pts, false, strokeColor);
        }

        static void DrawPolygonFill(List<Vector3> pts, Color color)
        {
            if (pts.Count < 3) return;
            var path = new PolygonPath();
            foreach (var p in pts) path.AddPoint(p);
            global::Shapes.Draw.Polygon(path, color);
            path.Dispose();
        }

        static void DrawPolylinePath(List<Vector3> pts, bool closed, Color color)
        {
            if (pts.Count < 2) return;
            var path = new PolylinePath();
            for (int i = 0; i < pts.Count; i++) path.AddPoint(pts[i], color);
            global::Shapes.Draw.Polyline(path, closed, color);
            path.Dispose();
        }

        static List<Vector3> ToV3(IReadOnlyList<float2> verts)
        {
            var pts = new List<Vector3>(verts.Count);
            for (int i = 0; i < verts.Count; i++) pts.Add(V(verts[i]));
            return pts;
        }

        static Vector3 V(float2 p) => new Vector3(p.x, p.y, 0f);

        static void BuildCapsulePoints(in Capsule capsule, List<Vector3> pts, int arcSegments)
        {
            pts.Clear();
            var cap = capsule;
            float2 size = math.max(0f, cap.Size);
            float radius = math.min(size.x, size.y) * 0.5f;
            float2 inner = math.max(0f, size - new float2(radius * 2f));
            float2 halfInner = inner * 0.5f;
            float rot = cap.Rotation;
            float rc = math.cos(rot), rs = math.sin(rot);
            Vector3 C(float2 local)
            {
                float2 r2 = new float2(local.x * rc - local.y * rs, local.x * rs + local.y * rc);
                float2 w = cap.Center + r2;
                return new Vector3(w.x, w.y, 0f);
            }
            void AddArc(float2 center, float a0, float a1)
            {
                for (int i = 0; i <= arcSegments; i++)
                {
                    float t = i / (float)arcSegments;
                    float a = math.lerp(a0, a1, t);
                    pts.Add(C(center + new float2(math.cos(a), math.sin(a)) * radius));
                }
            }
            AddArc(new float2(halfInner.x, halfInner.y), 0f, math.PI * 0.5f);
            AddArc(new float2(-halfInner.x, halfInner.y), math.PI * 0.5f, math.PI);
            AddArc(new float2(-halfInner.x, -halfInner.y), math.PI, math.PI * 1.5f);
            AddArc(new float2(halfInner.x, -halfInner.y), math.PI * 1.5f, math.PI * 2f);
        }

        static void BuildRoundedRectPoints(in RoundedRectangle rr, List<Vector3> pts, int arcSegments)
        {
            pts.Clear();
            var rrect = rr;
            float2 half = math.max(0f, rrect.Size) * 0.5f;
            float radius = math.clamp(rrect.CornerRadius, 0f, math.cmin(half));
            float2 inner = math.max(0f, half - new float2(radius, radius));
            float rot = rrect.Rotation;
            float rc = math.cos(rot), rs = math.sin(rot);
            Vector3 C(float2 local)
            {
                float2 r2 = new float2(local.x * rc - local.y * rs, local.x * rs + local.y * rc);
                float2 w = rrect.Center + r2;
                return new Vector3(w.x, w.y, 0f);
            }
            void AddArc(float2 center, float a0, float a1)
            {
                for (int i = 0; i <= arcSegments; i++)
                {
                    float t = i / (float)arcSegments;
                    float a = math.lerp(a0, a1, t);
                    pts.Add(C(center + new float2(math.cos(a), math.sin(a)) * radius));
                }
            }
            AddArc(new float2(inner.x, inner.y), 0f, math.PI * 0.5f);
            AddArc(new float2(-inner.x, inner.y), math.PI * 0.5f, math.PI);
            AddArc(new float2(-inner.x, -inner.y), math.PI, math.PI * 1.5f);
            AddArc(new float2(inner.x, -inner.y), math.PI * 1.5f, math.PI * 2f);
        }

        public void Dispose() { }

        sealed class RecordOrderComparer : IComparer<int>
        {
            public IReadOnlyList<GizmoRecord> Records;
            public int Compare(int a, int b)
            {
                var records = Records;
                int cmp = records[a].Order.CompareTo(records[b].Order);
                return cmp != 0 ? cmp : a.CompareTo(b);
            }
        }
    }
}
