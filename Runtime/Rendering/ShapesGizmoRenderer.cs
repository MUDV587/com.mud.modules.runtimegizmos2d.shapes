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
        readonly List<Vector3> _vector3Buffer = new List<Vector3>(256);
        readonly List<int> _drawOrder = new List<int>(256);
        int _cachedVersion = -1;
        int _cachedMinLayer;
        int _cachedMaxLayer;
        int _cachedLayerCulled;
        readonly RecordOrderComparer _orderComparer = new RecordOrderComparer();
        // Shapes path meshes render at the end of the frame, so one path instance per draw call is required;
        // reusing a single instance makes every earlier draw render the last mesh.
        readonly List<PolylinePath> _polylinePathPool = new List<PolylinePath>();
        readonly List<PolygonPath> _polygonPathPool = new List<PolygonPath>();
        int _polylinePathIndex;
        int _polygonPathIndex;

        PolylinePath NextPolylinePath()
        {
            if (_polylinePathIndex == _polylinePathPool.Count) _polylinePathPool.Add(new PolylinePath());
            return _polylinePathPool[_polylinePathIndex++];
        }

        PolygonPath NextPolygonPath()
        {
            if (_polygonPathIndex == _polygonPathPool.Count) _polygonPathPool.Add(new PolygonPath());
            return _polygonPathPool[_polygonPathIndex++];
        }

        public void Draw(GizmoStore store, in GizmoRenderContext context)
        {
            LastTotalCount = store != null ? store.Count : 0;
            LastDrawnCount = 0;
            LastCulledCount = 0;
            _polylinePathIndex = 0;
            _polygonPathIndex = 0;
            if (store == null || store.Count == 0) return;
            // filter -> sort -> cull; cache filtered+sorted order, rebuilt only when version/layer changes
            var records = store.Records;
            if (_cachedVersion != store.Version || _cachedMinLayer != context.MinLayer || _cachedMaxLayer != context.MaxLayer)
                RebuildOrder(store, records, in context);
            LastCulledCount = _cachedLayerCulled;
            if (_drawOrder.Count == 0) return;

            global::Shapes.Draw.PushStyle();
            try
            {
                for (int i = 0; i < _drawOrder.Count; i++)
                {
                    var rec = records[_drawOrder[i]];
                    if (context.UseViewCulling && !IntersectsView(in rec, in context)) { LastCulledCount++; continue; }
                    DrawRecord(store, in rec);
                    LastDrawnCount++;
                }
            }
            finally
            {
                global::Shapes.Draw.PopStyle();
            }
        }

        void RebuildOrder(GizmoStore store, IReadOnlyList<GizmoRecord> records, in GizmoRenderContext context)
        {
            _drawOrder.Clear();
            _cachedLayerCulled = 0;
            for (int i = 0; i < records.Count; i++)
            {
                var rec = records[i];
                if ((rec.Flags & GizmoFlags.Visible) == 0) continue;
                if (!context.LayerVisible(rec.LayerId)) { _cachedLayerCulled++; continue; }
                _drawOrder.Add(i);
            }
            _orderComparer.Records = records;
            _drawOrder.Sort(_orderComparer);
            _cachedVersion = store.Version;
            _cachedMinLayer = context.MinLayer;
            _cachedMaxLayer = context.MaxLayer;
        }

        void DrawRecord(GizmoStore store, in GizmoRecord rec)
        {
            var style = rec.Style;
            bool fill = style.RenderMode == GizmoRenderMode.Fill || style.RenderMode == GizmoRenderMode.FillAndStroke;
            bool stroke = style.RenderMode == GizmoRenderMode.Stroke || style.RenderMode == GizmoRenderMode.FillAndStroke;

            ApplyStyle(in style);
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
                    if (store.TryGetSector(rec.Id, out var sector)) DrawSector(sector, fill, stroke, fillColor, strokeColor, style.EndCap);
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
                    if (store.TryGetArc(rec.Id, out var arc)) DrawArc(arc, stroke, strokeColor, style.EndCap);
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
                case GizmoShapeType.Ring:
                    if (store.TryGetRing(rec.Id, out var ring)) DrawRing(ring, fill, stroke, fillColor, strokeColor);
                    break;
                case GizmoShapeType.RegularPolygon:
                    if (store.TryGetRegularPolygon(rec.Id, out var rp)) DrawRegularPolygon(rp, fill, stroke, fillColor, strokeColor);
                    break;
            }
        }

        static bool IntersectsView(in GizmoRecord rec, in GizmoRenderContext ctx)
        {
            // Stored bounds already include StrokeExpand(style); top up for screen-space stroke width
            // whose world extent grows when the camera is zoomed out (ppwu < 1).
            if (!rec.Bounds.IsValid) return false;
            var bounds = rec.Bounds;
            float extra = ExtraScreenStrokeExpand(in rec.Style, ctx.PixelsPerWorldUnit);
            if (extra > 0f) bounds = bounds.Expanded(extra);
            return bounds.Intersects(ctx.ViewBounds);
        }

        static float ExtraScreenStrokeExpand(in GizmoStyle style, float pixelsPerWorldUnit)
        {
            float needed = GizmoBoundsUtility.StrokeExpand(in style, pixelsPerWorldUnit);
            float stored = GizmoBoundsUtility.StrokeExpand(in style);
            return needed > stored ? needed - stored : 0f;
        }

        static void ApplyStyle(in GizmoStyle style)
        {
            global::Shapes.Draw.ThicknessSpace = style.StrokeSpace == GizmoStrokeSpace.World ? ThicknessSpace.Meters : ThicknessSpace.Pixels;
            global::Shapes.Draw.Thickness = math.max(0f, style.StrokeWidth);
            global::Shapes.Draw.LineEndCaps = ToEndCap(style.EndCap);
            global::Shapes.Draw.PolylineJoins = ToJoin(style.Join);
            global::Shapes.Draw.ZTest = style.ZTest;
            global::Shapes.Draw.ZOffsetFactor = style.ZOffsetFactor;
            global::Shapes.Draw.ZOffsetUnits = style.ZOffsetUnits;
            global::Shapes.Draw.BlendMode = style.BlendMode;
            if (style.HasDash)
            {
                global::Shapes.Draw.UseDashes = true;
                global::Shapes.Draw.DashStyle = ToShapesDashStyle(style);
            }
            else
            {
                global::Shapes.Draw.UseDashes = false;
            }
        }

        static DashStyle ToShapesDashStyle(in GizmoStyle style)
        {
            var type = (DashType)(int)style.DashType;
            var snap = (DashSnapping)(int)style.DashSnapping;
            float mod = math.clamp(style.DashShapeModifier, -1f, 1f);

            switch (style.DashSpace)
            {
                case GizmoDashSpace.FixedCount:
                    return DashStyle.FixedDashCount(type, math.max(1f, style.DashLength), math.clamp(style.DashGap, 0.01f, 0.99f), snap, style.DashOffset, mod);
                case GizmoDashSpace.Relative:
                    return DashStyle.RelativeDashes(type, math.max(0.0001f, style.DashLength), math.max(0.0001f, style.DashGap), snap, style.DashOffset, mod);
                case GizmoDashSpace.Meters:
                default:
                    return DashStyle.MeterDashes(type, math.max(0.0001f, style.DashLength), math.max(0.0001f, style.DashGap), snap, style.DashOffset, mod);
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

        void DrawCircle(in Circle circle, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            float r = math.max(0f, circle.Radius);
            Vector3 c = new Vector3(circle.Center.x, circle.Center.y, 0f);
            if (fill) global::Shapes.Draw.Disc(c, r, fillColor);
            if (stroke) global::Shapes.Draw.Ring(c, r, strokeColor);
        }

        void DrawEllipse(in Ellipse ellipse, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            // Shapes has no native ellipse primitive; approximate with polyline/polygon.
            int segments = math.clamp((int)math.ceil(math.max(ellipse.Radii.x, ellipse.Radii.y) * 2f * math.PI / 0.2f), 24, 128);
            _vector3Buffer.Clear();
            float rx = math.max(0f, ellipse.Radii.x);
            float ry = math.max(0f, ellipse.Radii.y);
            float rot = ellipse.Rotation;
            float rc = math.cos(rot), rs = math.sin(rot);
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * math.PI * 2f;
                float x = math.cos(a) * rx;
                float y = math.sin(a) * ry;
                _vector3Buffer.Add(new Vector3(ellipse.Center.x + x * rc - y * rs, ellipse.Center.y + x * rs + y * rc, 0f));
            }
            if (fill) DrawPolygonFill(_vector3Buffer, fillColor);
            if (stroke) DrawPolylinePath(_vector3Buffer, true, strokeColor);
        }

        void DrawRectangle(in Rectangle rect, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            Vector3 c = new Vector3(rect.Center.x, rect.Center.y, 0f);
            Quaternion q = Quaternion.Euler(0f, 0f, rect.Rotation * Mathf.Rad2Deg);
            Vector2 size = new Vector2(math.max(0f, rect.Size.x), math.max(0f, rect.Size.y));
            if (fill) global::Shapes.Draw.Rectangle(c, q, size, fillColor);
            if (stroke) global::Shapes.Draw.RectangleBorder(c, q, size, global::Shapes.Draw.Thickness, strokeColor);
        }

        void DrawTriangle(in Triangle tri, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            Vector3 a = V(tri.A), b = V(tri.B), c = V(tri.C);
            if (fill) global::Shapes.Draw.Triangle(a, b, c, fillColor);
            if (stroke) global::Shapes.Draw.TriangleBorder(a, b, c, global::Shapes.Draw.Thickness, strokeColor);
        }

        void DrawSector(in Sector sector, bool fill, bool stroke, Color fillColor, Color strokeColor, GizmoLineEndCap endCap)
        {
            float r = math.max(0f, sector.Radius);
            Vector3 c = new Vector3(sector.Center.x, sector.Center.y, 0f);
            float start = sector.StartAngle;
            float end = sector.StartAngle + sector.SweepAngle;
            if (fill) global::Shapes.Draw.Pie(c, r, start, end, fillColor);
            if (stroke)
            {
                global::Shapes.Draw.Arc(c, r, start, end, ToArcEndCap(endCap), strokeColor);
                Vector3 a = c + new Vector3(math.cos(start) * r, math.sin(start) * r, 0f);
                Vector3 b = c + new Vector3(math.cos(end) * r, math.sin(end) * r, 0f);
                global::Shapes.Draw.Line(c, a, strokeColor);
                global::Shapes.Draw.Line(c, b, strokeColor);
            }
        }

        void DrawArc(in Arc arc, bool stroke, Color strokeColor, GizmoLineEndCap endCap)
        {
            if (!stroke) return;
            float r = math.max(0f, arc.Radius);
            Vector3 c = new Vector3(arc.Center.x, arc.Center.y, 0f);
            float start = arc.StartAngle;
            float end = arc.StartAngle + arc.SweepAngle;
            global::Shapes.Draw.Arc(c, r, start, end, ToArcEndCap(endCap), strokeColor);
        }

        // Shapes ArcEndCap has only None/Round; GizmoLineEndCap.Square has no square arc cap and degrades to Round.
        static ArcEndCap ToArcEndCap(GizmoLineEndCap cap)
        {
            switch (cap)
            {
                case GizmoLineEndCap.Square: return ArcEndCap.Round; // no square arc cap in Shapes; documented degrade
                case GizmoLineEndCap.Round: return ArcEndCap.Round;
                default: return ArcEndCap.None;
            }
        }

        void DrawLine(float2 a, float2 b, bool stroke, Color strokeColor)
        {
            if (!stroke) return;
            global::Shapes.Draw.Line(V(a), V(b), strokeColor);
        }

        void DrawPolygon(IReadOnlyList<float2> verts, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            if (verts.Count < 2) return;
            ToV3(verts, _vector3Buffer);
            if (fill) DrawPolygonFill(_vector3Buffer, fillColor);
            if (stroke) DrawPolylinePath(_vector3Buffer, true, strokeColor);
        }

        void DrawPolyline(IReadOnlyList<float2> verts, bool closed, bool stroke, Color strokeColor)
        {
            if (!stroke || verts.Count < 2) return;
            ToV3(verts, _vector3Buffer);
            DrawPolylinePath(_vector3Buffer, closed, strokeColor);
        }

        void DrawCapsule(in Capsule capsule, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            DrawCapsuleFallback(capsule, fill, stroke, fillColor, strokeColor);
        }

        void DrawCapsuleFallback(in Capsule capsule, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            int seg = 24;
            _vector3Buffer.Clear();
            BuildCapsulePoints(capsule, _vector3Buffer, seg);
            if (fill) DrawPolygonFill(_vector3Buffer, fillColor);
            if (stroke) DrawPolylinePath(_vector3Buffer, true, strokeColor);
        }

        void DrawRoundedRectangle(in RoundedRectangle rr, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            int seg = 8;
            _vector3Buffer.Clear();
            BuildRoundedRectPoints(rr, _vector3Buffer, seg);
            if (fill) DrawPolygonFill(_vector3Buffer, fillColor);
            if (stroke) DrawPolylinePath(_vector3Buffer, true, strokeColor);
        }

        void DrawBezier(in Bezier bezier, bool stroke, Color strokeColor)
        {
            if (!stroke) return;
            int segments = 48;
            _vector3Buffer.Clear();
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float u = 1f - t;
                float2 p = u * u * u * bezier.P0 + 3f * u * u * t * bezier.P1 + 3f * u * t * t * bezier.P2 + t * t * t * bezier.P3;
                _vector3Buffer.Add(V(p));
            }
            DrawPolylinePath(_vector3Buffer, false, strokeColor);
        }

        void DrawPolygonFill(List<Vector3> pts, Color color)
        {
            if (pts.Count < 3) return;
            var path = NextPolygonPath();
            path.ClearAllPoints();
            for (int i = 0; i < pts.Count; i++) path.AddPoint(pts[i]);
            global::Shapes.Draw.Polygon(path, color);
        }

        void DrawPolylinePath(List<Vector3> pts, bool closed, Color color)
        {
            if (pts.Count < 2) return;
            var path = NextPolylinePath();
            path.ClearAllPoints();
            for (int i = 0; i < pts.Count; i++) path.AddPoint(pts[i], color);
            global::Shapes.Draw.Polyline(path, closed, color);
        }

        static void ToV3(IReadOnlyList<float2> verts, List<Vector3> output)
        {
            output.Clear();
            for (int i = 0; i < verts.Count; i++) output.Add(V(verts[i]));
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
                for (int i = 0; i < arcSegments; i++)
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
                for (int i = 0; i < arcSegments; i++)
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

        void DrawRing(in Ring ring, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            float inner = math.max(0f, math.min(ring.InnerRadius, ring.OuterRadius));
            float outer = math.max(0f, math.max(ring.InnerRadius, ring.OuterRadius));
            float thickness = outer - inner;
            float centerR = inner + thickness * 0.5f;
            Vector3 c = new Vector3(ring.Center.x, ring.Center.y, 0f);
            if (fill)
            {
                if (thickness <= 0.0001f)
                    global::Shapes.Draw.Disc(c, outer, fillColor);
                else
                {
                    // Ring thickness is in world units; ApplyStyle may have set ThicknessSpace to Pixels for a Screen-space stroke.
                    var thicknessSpace = global::Shapes.Draw.ThicknessSpace;
                    global::Shapes.Draw.ThicknessSpace = ThicknessSpace.Meters;
                    global::Shapes.Draw.Ring(c, centerR, thickness, fillColor);
                    global::Shapes.Draw.ThicknessSpace = thicknessSpace;
                }
            }
            if (stroke)
            {
                // Stroke outlines at inner and outer edges
                float sw = math.max(0.0001f, global::Shapes.Draw.Thickness);
                if (inner > 0.0001f)
                    global::Shapes.Draw.Ring(c, inner, sw, strokeColor);
                global::Shapes.Draw.Ring(c, outer, sw, strokeColor);
            }
        }

        void DrawRegularPolygon(in RegularPolygon rp, bool fill, bool stroke, Color fillColor, Color strokeColor)
        {
            int sides = math.max(3, rp.Sides);
            float radius = math.max(0f, rp.Radius);
            float angle = rp.Rotation;
            float roundness = radius > 0.0001f ? math.clamp(rp.CornerRadius / radius, 0f, 1f) : 0f;
            Vector3 c = new Vector3(rp.Center.x, rp.Center.y, 0f);
            if (fill)
                global::Shapes.Draw.RegularPolygon(c, sides, radius, angle, roundness, fillColor);
            if (stroke)
                global::Shapes.Draw.RegularPolygonBorder(c, sides, radius, global::Shapes.Draw.Thickness, angle, roundness, strokeColor);
        }

        public void Dispose()
        {
            for (int i = 0; i < _polylinePathPool.Count; i++) _polylinePathPool[i].Dispose();
            for (int i = 0; i < _polygonPathPool.Count; i++) _polygonPathPool[i].Dispose();
            _polylinePathPool.Clear();
            _polygonPathPool.Clear();
        }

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
