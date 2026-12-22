using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    /// <summary>
    /// Runtime-only gizmo shape store. Stable GizmoId, typed geometry storage, no persistence.
    /// </summary>
    public sealed class GizmoStore
    {
        readonly Dictionary<ulong, GizmoLocation> _idToLocation = new Dictionary<ulong, GizmoLocation>(1024);
        readonly List<GizmoRecord> _records = new List<GizmoRecord>(1024);

        readonly List<Circle> _circles = new List<Circle>();
        readonly List<Ellipse> _ellipses = new List<Ellipse>();
        readonly List<Rectangle> _rectangles = new List<Rectangle>();
        readonly List<Triangle> _triangles = new List<Triangle>();
        readonly List<Sector> _sectors = new List<Sector>();
        readonly List<Line> _lines = new List<Line>();
        readonly List<Polygon> _polygons = new List<Polygon>();
        readonly List<Polyline> _polylines = new List<Polyline>();
        readonly List<Arc> _arcs = new List<Arc>();
        readonly List<Capsule> _capsules = new List<Capsule>();
        readonly List<Bezier> _beziers = new List<Bezier>();
        readonly List<RoundedRectangle> _roundedRectangles = new List<RoundedRectangle>();
        readonly List<Ring> _rings = new List<Ring>();
        readonly List<RegularPolygon> _regularPolygons = new List<RegularPolygon>();

        // Parallel to geometry lists: record index for swap-back updates.
        readonly List<int> _circleRecordIndices = new List<int>();
        readonly List<int> _ellipseRecordIndices = new List<int>();
        readonly List<int> _rectangleRecordIndices = new List<int>();
        readonly List<int> _triangleRecordIndices = new List<int>();
        readonly List<int> _sectorRecordIndices = new List<int>();
        readonly List<int> _lineRecordIndices = new List<int>();
        readonly List<int> _polygonRecordIndices = new List<int>();
        readonly List<int> _polylineRecordIndices = new List<int>();
        readonly List<int> _arcRecordIndices = new List<int>();
        readonly List<int> _capsuleRecordIndices = new List<int>();
        readonly List<int> _bezierRecordIndices = new List<int>();
        readonly List<int> _roundedRectangleRecordIndices = new List<int>();
        readonly List<int> _ringRecordIndices = new List<int>();
        readonly List<int> _regularPolygonRecordIndices = new List<int>();

        readonly List<float2> _pathVertices = new List<float2>(4096);
        readonly List<float2> _pathRebuildScratch = new List<float2>();
        readonly List<ulong> _removedIdsScratch = new List<ulong>();

        ulong _nextId = 1;
        int _version;
        int _pathRebuildDefer;
        bool _pathRebuildPending;

        public int Count => _records.Count;
        public int Version => _version;
        public IReadOnlyList<GizmoRecord> Records => _records;

        public event Action<GizmoId> Changed;
        public event Action<GizmoId> Removed;
        public event Action<GizmoId> Created;

        public void Clear()
        {
            if (_records.Count == 0 && _idToLocation.Count == 0) return;
            _removedIdsScratch.Clear();
            foreach (var key in _idToLocation.Keys) _removedIdsScratch.Add(key);
            _idToLocation.Clear();
            _records.Clear();
            _circles.Clear(); _circleRecordIndices.Clear();
            _ellipses.Clear(); _ellipseRecordIndices.Clear();
            _rectangles.Clear(); _rectangleRecordIndices.Clear();
            _triangles.Clear(); _triangleRecordIndices.Clear();
            _sectors.Clear(); _sectorRecordIndices.Clear();
            _lines.Clear(); _lineRecordIndices.Clear();
            _polygons.Clear(); _polygonRecordIndices.Clear();
            _polylines.Clear(); _polylineRecordIndices.Clear();
            _arcs.Clear(); _arcRecordIndices.Clear();
            _capsules.Clear(); _capsuleRecordIndices.Clear();
            _beziers.Clear(); _bezierRecordIndices.Clear();
            _roundedRectangles.Clear(); _roundedRectangleRecordIndices.Clear();
            _rings.Clear(); _ringRecordIndices.Clear();
            _regularPolygons.Clear(); _regularPolygonRecordIndices.Clear();
            _pathVertices.Clear();
            _version++;
            for (int i = 0; i < _removedIdsScratch.Count; i++) Removed?.Invoke(new GizmoId(_removedIdsScratch[i]));
        }

        public bool Contains(GizmoId id) => id.IsValid && _idToLocation.ContainsKey(id.Value);

        public bool TryGetRecord(GizmoId id, out GizmoRecord record)
        {
            if (id.IsValid && _idToLocation.TryGetValue(id.Value, out var loc))
            {
                record = _records[loc.RecordIndex];
                return true;
            }
            record = default;
            return false;
        }

        public GizmoId CreateCircle(in Circle geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _circles.Count;
            _circles.Add(geometry);
            _circleRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Circle, gi, style, layerId, order, flags, GizmoBoundsUtility.ForCircle(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateEllipse(in Ellipse geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _ellipses.Count;
            _ellipses.Add(geometry);
            _ellipseRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Ellipse, gi, style, layerId, order, flags, GizmoBoundsUtility.ForEllipse(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateRectangle(in Rectangle geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _rectangles.Count;
            _rectangles.Add(geometry);
            _rectangleRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Rectangle, gi, style, layerId, order, flags, GizmoBoundsUtility.ForRectangle(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateTriangle(in Triangle geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _triangles.Count;
            _triangles.Add(geometry);
            _triangleRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Triangle, gi, style, layerId, order, flags, GizmoBoundsUtility.ForTriangle(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateSector(in Sector geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _sectors.Count;
            _sectors.Add(geometry);
            _sectorRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Sector, gi, style, layerId, order, flags, GizmoBoundsUtility.ForSector(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateLine(in Line geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _lines.Count;
            _lines.Add(geometry);
            _lineRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Line, gi, style, layerId, order, flags, GizmoBoundsUtility.ForLine(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreatePolygon(ReadOnlySpan<float2> vertices, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            var range = AppendVertices(vertices);
            int gi = _polygons.Count;
            _polygons.Add(new Polygon { Vertices = range });
            _polygonRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Polygon, gi, style, layerId, order, flags, GizmoBoundsUtility.ForVertices(_pathVertices, range, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreatePolyline(ReadOnlySpan<float2> vertices, bool closed, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            var range = AppendVertices(vertices);
            int gi = _polylines.Count;
            _polylines.Add(new Polyline { Vertices = range, Closed = closed });
            _polylineRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Polyline, gi, style, layerId, order, flags, GizmoBoundsUtility.ForVertices(_pathVertices, range, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateArc(in Arc geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _arcs.Count;
            _arcs.Add(geometry);
            _arcRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Arc, gi, style, layerId, order, flags, GizmoBoundsUtility.ForArc(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateCapsule(in Capsule geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _capsules.Count;
            _capsules.Add(geometry);
            _capsuleRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Capsule, gi, style, layerId, order, flags, GizmoBoundsUtility.ForCapsule(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateBezier(in Bezier geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _beziers.Count;
            _beziers.Add(geometry);
            _bezierRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Bezier, gi, style, layerId, order, flags, GizmoBoundsUtility.ForBezier(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateRoundedRectangle(in RoundedRectangle geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _roundedRectangles.Count;
            _roundedRectangles.Add(geometry);
            _roundedRectangleRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.RoundedRectangle, gi, style, layerId, order, flags, GizmoBoundsUtility.ForRoundedRectangle(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateRing(in Ring geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _rings.Count;
            _rings.Add(geometry);
            _ringRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.Ring, gi, style, layerId, order, flags, GizmoBoundsUtility.ForRing(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public GizmoId CreateRegularPolygon(in RegularPolygon geometry, in GizmoStyle style, int layerId = 0, int order = 0, GizmoFlags flags = GizmoFlags.Visible)
        {
            var id = AllocId();
            int gi = _regularPolygons.Count;
            _regularPolygons.Add(geometry);
            _regularPolygonRecordIndices.Add(-1);
            AddRecord(id, GizmoShapeType.RegularPolygon, gi, style, layerId, order, flags, GizmoBoundsUtility.ForRegularPolygon(geometry, GizmoBoundsUtility.StrokeExpand(style)));
            return id;
        }

        public bool Remove(GizmoId id)
        {
            if (!id.IsValid || !_idToLocation.TryGetValue(id.Value, out var loc)) return false;
            RemoveShapeData(loc.Type, loc.DataIndex);
            RemoveRecord(loc.RecordIndex);
            _idToLocation.Remove(id.Value);
            _version++;
            if (loc.Type == GizmoShapeType.Polygon || loc.Type == GizmoShapeType.Polyline)
            {
                if (_pathRebuildDefer == 0) RebuildPathVertices();
                else _pathRebuildPending = true;
            }
            Removed?.Invoke(id);
            return true;
        }

        public bool SetStyle(GizmoId id, in GizmoStyle style)
        {
            if (!TryGetLocation(id, out var loc)) return false;
            var rec = _records[loc.RecordIndex];
            if (rec.Style.Equals(style)) return true;
            rec.Style = style;
            rec.Bounds = ComputeBounds(rec.Type, rec.DataIndex, style);
            _records[loc.RecordIndex] = rec;
            _version++;
            Changed?.Invoke(id);
            return true;
        }

        public bool SetVisible(GizmoId id, bool visible) => SetFlag(id, GizmoFlags.Visible, visible);

        bool SetFlag(GizmoId id, GizmoFlags flag, bool on)
        {
            if (!TryGetLocation(id, out var loc)) return false;
            var rec = _records[loc.RecordIndex];
            var flags = rec.Flags;
            rec.Flags = on ? (flags | flag) : (flags & ~flag);
            if (rec.Flags == flags) return true;
            _records[loc.RecordIndex] = rec;
            _version++;
            Changed?.Invoke(id);
            return true;
        }

        public bool SetLayer(GizmoId id, int layerId)
        {
            if (!TryGetLocation(id, out var loc)) return false;
            var rec = _records[loc.RecordIndex];
            if (rec.LayerId == layerId) return true;
            rec.LayerId = layerId;
            _records[loc.RecordIndex] = rec;
            _version++;
            Changed?.Invoke(id);
            return true;
        }

        public bool SetOrder(GizmoId id, int order)
        {
            if (!TryGetLocation(id, out var loc)) return false;
            var rec = _records[loc.RecordIndex];
            if (rec.Order == order) return true;
            rec.Order = order;
            _records[loc.RecordIndex] = rec;
            _version++;
            Changed?.Invoke(id);
            return true;
        }

        public bool SetStrokeWidth(GizmoId id, float width)
        {
            if (!TryGetRecord(id, out var rec)) return false;
            var style = rec.Style;
            style.StrokeWidth = width;
            return SetStyle(id, in style);
        }

        public bool SetStrokeColor(GizmoId id, Color32 color)
        {
            if (!TryGetRecord(id, out var rec)) return false;
            var style = rec.Style;
            style.StrokeColor = color;
            return SetStyle(id, in style);
        }

        public bool SetFillColor(GizmoId id, Color32 color)
        {
            if (!TryGetRecord(id, out var rec)) return false;
            var style = rec.Style;
            style.FillColor = color;
            return SetStyle(id, in style);
        }

        public bool SetDash(GizmoId id, float dashLength, float gap, float offset = 0f)
        {
            if (!TryGetRecord(id, out var rec)) return false;
            var style = rec.Style;
            style.DashLength = dashLength;
            style.DashGap = gap;
            style.DashOffset = offset;
            return SetStyle(id, in style);
        }

        public bool ClearDash(GizmoId id) => SetDash(id, 0f, 0f, 0f);

        public int RemoveWhere(Func<GizmoRecord, bool> predicate)
        {
            if (predicate == null) return 0;
            var toRemove = UnityEngine.Pool.ListPool<GizmoId>.Get();
            _pathRebuildDefer++;
            try
            {
                for (int i = 0; i < _records.Count; i++)
                    if (predicate(_records[i])) toRemove.Add(_records[i].Id);
                for (int i = 0; i < toRemove.Count; i++) Remove(toRemove[i]);
                return toRemove.Count;
            }
            finally
            {
                _pathRebuildDefer--;
                if (_pathRebuildDefer == 0 && _pathRebuildPending)
                {
                    _pathRebuildPending = false;
                    RebuildPathVertices();
                }
                UnityEngine.Pool.ListPool<GizmoId>.Release(toRemove);
            }
        }

        public bool SetCircle(GizmoId id, in Circle g) => SetShapeData(id, GizmoShapeType.Circle, _circles, g);
        public bool SetEllipse(GizmoId id, in Ellipse g) => SetShapeData(id, GizmoShapeType.Ellipse, _ellipses, g);
        public bool SetRectangle(GizmoId id, in Rectangle g) => SetShapeData(id, GizmoShapeType.Rectangle, _rectangles, g);
        public bool SetTriangle(GizmoId id, in Triangle g) => SetShapeData(id, GizmoShapeType.Triangle, _triangles, g);
        public bool SetSector(GizmoId id, in Sector g) => SetShapeData(id, GizmoShapeType.Sector, _sectors, g);
        public bool SetLine(GizmoId id, in Line g) => SetShapeData(id, GizmoShapeType.Line, _lines, g);
        public bool SetArc(GizmoId id, in Arc g) => SetShapeData(id, GizmoShapeType.Arc, _arcs, g);
        public bool SetCapsule(GizmoId id, in Capsule g) => SetShapeData(id, GizmoShapeType.Capsule, _capsules, g);
        public bool SetBezier(GizmoId id, in Bezier g) => SetShapeData(id, GizmoShapeType.Bezier, _beziers, g);
        public bool SetRoundedRectangle(GizmoId id, in RoundedRectangle g) => SetShapeData(id, GizmoShapeType.RoundedRectangle, _roundedRectangles, g);
        public bool SetRing(GizmoId id, in Ring g) => SetShapeData(id, GizmoShapeType.Ring, _rings, g);
        public bool SetRegularPolygon(GizmoId id, in RegularPolygon g) => SetShapeData(id, GizmoShapeType.RegularPolygon, _regularPolygons, g);

        public bool SetPolygonVertices(GizmoId id, ReadOnlySpan<float2> vertices)
        {
            if (!TryGetLocation(id, out var loc) || loc.Type != GizmoShapeType.Polygon) return false;
            var (range, appended) = ReplaceVertices(_polygons[loc.DataIndex].Vertices, vertices);
            _polygons[loc.DataIndex] = new Polygon { Vertices = range };
            UpdateBoundsAfterGeometryChange(loc);
            if (appended) RebuildPathVertices();
            return true;
        }

        public bool SetPolylineVertices(GizmoId id, ReadOnlySpan<float2> vertices, bool? closed = null)
        {
            if (!TryGetLocation(id, out var loc) || loc.Type != GizmoShapeType.Polyline) return false;
            var old = _polylines[loc.DataIndex];
            var (range, appended) = ReplaceVertices(old.Vertices, vertices);
            _polylines[loc.DataIndex] = new Polyline { Vertices = range, Closed = closed ?? old.Closed };
            UpdateBoundsAfterGeometryChange(loc);
            if (appended) RebuildPathVertices();
            return true;
        }

        public bool TryGetCircle(GizmoId id, out Circle g) => TryGetShapeData(id, GizmoShapeType.Circle, _circles, out g);
        public bool TryGetEllipse(GizmoId id, out Ellipse g) => TryGetShapeData(id, GizmoShapeType.Ellipse, _ellipses, out g);
        public bool TryGetRectangle(GizmoId id, out Rectangle g) => TryGetShapeData(id, GizmoShapeType.Rectangle, _rectangles, out g);
        public bool TryGetTriangle(GizmoId id, out Triangle g) => TryGetShapeData(id, GizmoShapeType.Triangle, _triangles, out g);
        public bool TryGetSector(GizmoId id, out Sector g) => TryGetShapeData(id, GizmoShapeType.Sector, _sectors, out g);
        public bool TryGetLine(GizmoId id, out Line g) => TryGetShapeData(id, GizmoShapeType.Line, _lines, out g);

        public bool TryGetPolygon(GizmoId id, out Polygon g, out VertexRange range)
        {
            if (TryGetShapeData(id, GizmoShapeType.Polygon, _polygons, out g)) { range = g.Vertices; return true; }
            range = default;
            return false;
        }

        public bool TryGetPolyline(GizmoId id, out Polyline g, out VertexRange range)
        {
            if (TryGetShapeData(id, GizmoShapeType.Polyline, _polylines, out g)) { range = g.Vertices; return true; }
            range = default;
            return false;
        }

        public bool TryGetArc(GizmoId id, out Arc g) => TryGetShapeData(id, GizmoShapeType.Arc, _arcs, out g);
        public bool TryGetCapsule(GizmoId id, out Capsule g) => TryGetShapeData(id, GizmoShapeType.Capsule, _capsules, out g);
        public bool TryGetBezier(GizmoId id, out Bezier g) => TryGetShapeData(id, GizmoShapeType.Bezier, _beziers, out g);
        public bool TryGetRoundedRectangle(GizmoId id, out RoundedRectangle g) => TryGetShapeData(id, GizmoShapeType.RoundedRectangle, _roundedRectangles, out g);
        public bool TryGetRing(GizmoId id, out Ring g) => TryGetShapeData(id, GizmoShapeType.Ring, _rings, out g);
        public bool TryGetRegularPolygon(GizmoId id, out RegularPolygon g) => TryGetShapeData(id, GizmoShapeType.RegularPolygon, _regularPolygons, out g);

        /// <summary>Span output overload. Returns number of float2 written; truncates to output.Length.</summary>
        public int CopyPathVertices(VertexRange range, Span<float2> output)
        {
            if (range.Count <= 0 || output.Length == 0) return 0;
            int start = math.max(0, range.Start);
            int end = math.min(_pathVertices.Count, range.Start + range.Count);
            int n = 0;
            for (int i = start; i < end && n < output.Length; i++) output[n++] = _pathVertices[i];
            return n;
        }

        public int PathVertexCount => _pathVertices.Count;

        public void CopyPathVertices(VertexRange range, List<float2> buffer)
        {
            buffer.Clear();
            if (range.Count <= 0) return;
            int start = math.max(0, range.Start);
            int end = math.min(_pathVertices.Count, range.Start + range.Count);
            for (int i = start; i < end; i++) buffer.Add(_pathVertices[i]);
        }

        bool TryGetLocation(GizmoId id, out GizmoLocation loc)
        {
            if (id.IsValid && _idToLocation.TryGetValue(id.Value, out loc)) return true;
            loc = default;
            return false;
        }

        bool TryGetShapeData<T>(GizmoId id, GizmoShapeType type, List<T> list, out T value)
        {
            if (TryGetLocation(id, out var loc) && loc.Type == type)
            {
                value = list[loc.DataIndex];
                return true;
            }
            value = default;
            return false;
        }

        bool SetShapeData<T>(GizmoId id, GizmoShapeType type, List<T> list, in T value)
        {
            if (!TryGetLocation(id, out var loc) || loc.Type != type) return false;
            list[loc.DataIndex] = value;
            UpdateBoundsAfterGeometryChange(loc);
            return true;
        }

        void UpdateBoundsAfterGeometryChange(GizmoLocation loc)
        {
            var rec = _records[loc.RecordIndex];
            rec.Bounds = ComputeBounds(rec.Type, rec.DataIndex, rec.Style);
            _records[loc.RecordIndex] = rec;
            _version++;
            Changed?.Invoke(rec.Id);
        }

        GizmoId AllocId() => new GizmoId(_nextId++);

        VertexRange AppendVertices(ReadOnlySpan<float2> vertices)
        {
            var range = new VertexRange { Start = _pathVertices.Count, Count = vertices.Length };
            for (int i = 0; i < vertices.Length; i++) _pathVertices.Add(vertices[i]);
            return range;
        }

        (VertexRange range, bool appended) ReplaceVertices(VertexRange oldRange, ReadOnlySpan<float2> vertices)
        {
            if (vertices.Length == oldRange.Count && oldRange.Start >= 0 && oldRange.Start + oldRange.Count <= _pathVertices.Count)
            {
                for (int i = 0; i < vertices.Length; i++) _pathVertices[oldRange.Start + i] = vertices[i];
                return (oldRange, false);
            }
            return (AppendVertices(vertices), true);
        }

        // Reclaims vertex-pool space: removes orphaned ranges and reindexes live polygon/polyline ranges.
        void RebuildPathVertices()
        {
            if (_pathVertices.Count == 0) return;

            var rebuilt = _pathRebuildScratch;
            rebuilt.Clear();

            for (int i = 0; i < _polygons.Count; i++)
            {
                var p = _polygons[i];
                p.Vertices = CopyLiveRange(rebuilt, p.Vertices);
                _polygons[i] = p;
            }

            for (int i = 0; i < _polylines.Count; i++)
            {
                var p = _polylines[i];
                p.Vertices = CopyLiveRange(rebuilt, p.Vertices);
                _polylines[i] = p;
            }

            _pathVertices.Clear();
            _pathVertices.AddRange(rebuilt);

            RecomputePathBounds();
        }

        VertexRange CopyLiveRange(List<float2> dst, VertexRange src)
        {
            int start = math.max(0, src.Start);
            int end = math.min(_pathVertices.Count, src.Start + src.Count);
            int outStart = dst.Count;
            for (int i = start; i < end; i++) dst.Add(_pathVertices[i]);
            return new VertexRange { Start = outStart, Count = dst.Count - outStart };
        }

        void RecomputePathBounds()
        {
            for (int r = 0; r < _records.Count; r++)
            {
                var rec = _records[r];
                if (rec.Type != GizmoShapeType.Polygon && rec.Type != GizmoShapeType.Polyline) continue;
                float expand = GizmoBoundsUtility.StrokeExpand(rec.Style);
                rec.Bounds = rec.Type == GizmoShapeType.Polygon
                    ? GizmoBoundsUtility.ForVertices(_pathVertices, _polygons[rec.DataIndex].Vertices, expand)
                    : GizmoBoundsUtility.ForVertices(_pathVertices, _polylines[rec.DataIndex].Vertices, expand);
                _records[r] = rec;
            }
        }

        void AddRecord(GizmoId id, GizmoShapeType type, int dataIndex, in GizmoStyle style, int layerId, int order, GizmoFlags flags, Bounds2D bounds)
        {
            int recordIndex = _records.Count;
            var rec = new GizmoRecord
            {
                Id = id,
                Type = type,
                DataIndex = dataIndex,
                Style = style,
                LayerId = layerId,
                Order = order,
                Flags = flags,
                Bounds = bounds,
            };
            _records.Add(rec);
            _idToLocation.Add(id.Value, new GizmoLocation(type, dataIndex, recordIndex));
            SetShapeDataRecordIndex(type, dataIndex, recordIndex);
            _version++;
            Created?.Invoke(id);
        }

        void SetShapeDataRecordIndex(GizmoShapeType type, int dataIndex, int recordIndex)
        {
            switch (type)
            {
                case GizmoShapeType.Circle: _circleRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Ellipse: _ellipseRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Rectangle: _rectangleRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Triangle: _triangleRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Sector: _sectorRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Line: _lineRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Polygon: _polygonRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Polyline: _polylineRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Arc: _arcRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Capsule: _capsuleRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Bezier: _bezierRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.RoundedRectangle: _roundedRectangleRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.Ring: _ringRecordIndices[dataIndex] = recordIndex; break;
                case GizmoShapeType.RegularPolygon: _regularPolygonRecordIndices[dataIndex] = recordIndex; break;
            }
        }



        void RemoveRecord(int recordIndex)
        {
            int last = _records.Count - 1;
            if (recordIndex != last)
            {
                var moved = _records[last];
                _records[recordIndex] = moved;
                if (_idToLocation.TryGetValue(moved.Id.Value, out var movedLoc))
                {
                    movedLoc.RecordIndex = recordIndex;
                    _idToLocation[moved.Id.Value] = movedLoc;
                }
                SetShapeDataRecordIndex(moved.Type, moved.DataIndex, recordIndex);
            }
            _records.RemoveAt(last);
        }

        void RemoveShapeData(GizmoShapeType type, int dataIndex)
        {
            switch (type)
            {
                case GizmoShapeType.Circle: SwapBack(_circles, _circleRecordIndices, dataIndex); break;
                case GizmoShapeType.Ellipse: SwapBack(_ellipses, _ellipseRecordIndices, dataIndex); break;
                case GizmoShapeType.Rectangle: SwapBack(_rectangles, _rectangleRecordIndices, dataIndex); break;
                case GizmoShapeType.Triangle: SwapBack(_triangles, _triangleRecordIndices, dataIndex); break;
                case GizmoShapeType.Sector: SwapBack(_sectors, _sectorRecordIndices, dataIndex); break;
                case GizmoShapeType.Line: SwapBack(_lines, _lineRecordIndices, dataIndex); break;
                case GizmoShapeType.Polygon: SwapBack(_polygons, _polygonRecordIndices, dataIndex); break;
                case GizmoShapeType.Polyline: SwapBack(_polylines, _polylineRecordIndices, dataIndex); break;
                case GizmoShapeType.Arc: SwapBack(_arcs, _arcRecordIndices, dataIndex); break;
                case GizmoShapeType.Capsule: SwapBack(_capsules, _capsuleRecordIndices, dataIndex); break;
                case GizmoShapeType.Bezier: SwapBack(_beziers, _bezierRecordIndices, dataIndex); break;
                case GizmoShapeType.RoundedRectangle: SwapBack(_roundedRectangles, _roundedRectangleRecordIndices, dataIndex); break;
                case GizmoShapeType.Ring: SwapBack(_rings, _ringRecordIndices, dataIndex); break;
                case GizmoShapeType.RegularPolygon: SwapBack(_regularPolygons, _regularPolygonRecordIndices, dataIndex); break;
            }
        }

        void SwapBack<T>(List<T> list, List<int> recordIndices, int index)
        {
            int last = list.Count - 1;
            if (index != last)
            {
                list[index] = list[last];
                recordIndices[index] = recordIndices[last];
                int movedRecordIndex = recordIndices[index];
                if (movedRecordIndex >= 0 && movedRecordIndex < _records.Count)
                {
                    var movedRec = _records[movedRecordIndex];
                    movedRec.DataIndex = index;
                    _records[movedRecordIndex] = movedRec;
                    if (_idToLocation.TryGetValue(movedRec.Id.Value, out var movedLoc))
                    {
                        movedLoc.DataIndex = index;
                        _idToLocation[movedRec.Id.Value] = movedLoc;
                    }
                }
            }
            list.RemoveAt(last);
            recordIndices.RemoveAt(last);
        }

        /// <summary>Best-effort convenience picking. Not on the render path; linear scan over records.</summary>
        public GizmoId HitTest(float2 point, Func<GizmoRecord, bool> filter = null) => HitTest(point, 0f, filter);

        /// <summary>Best-effort convenience picking. Not on the render path; linear scan over records.</summary>
        public GizmoId HitTest(float2 point, float pixelsPerWorldUnit, Func<GizmoRecord, bool> filter = null)
        {
            GizmoId best = GizmoId.None;
            int bestOrder = int.MinValue;
            int bestIndex = -1;
            for (int i = 0; i < _records.Count; i++)
            {
                var rec = _records[i];
                if (!rec.IsVisible) continue;
                if (filter != null && !filter(rec)) continue;
                float hitTol = HitTolerance(rec.Style, pixelsPerWorldUnit);
                float stored = GizmoBoundsUtility.StrokeExpand(rec.Style);
                float extra = hitTol > stored ? hitTol - stored : 0f;
                if (!rec.Bounds.Expanded(extra).Contains(point)) continue;
                if (!HitTestGeometry(rec, point, pixelsPerWorldUnit)) continue;
                if (bestIndex < 0 || rec.Order > bestOrder || (rec.Order == bestOrder && i > bestIndex))
                {
                    best = rec.Id;
                    bestOrder = rec.Order;
                    bestIndex = i;
                }
            }
            return best;
        }

        /// <summary>Best-effort convenience query. Not on the render path; linear scan over records.</summary>
        public void Query(Bounds2D bounds, List<GizmoId> results, Func<GizmoRecord, bool> filter = null)
        {
            results.Clear();
            for (int i = 0; i < _records.Count; i++)
            {
                var rec = _records[i];
                if (!rec.IsVisible) continue;
                if (filter != null && !filter(rec)) continue;
                if (!rec.Bounds.Intersects(bounds)) continue;
                results.Add(rec.Id);
            }
        }

        bool HitTestGeometry(in GizmoRecord rec, float2 point, float pixelsPerWorldUnit)
        {
            float tol = HitTolerance(rec.Style, pixelsPerWorldUnit);
            float tolSq = tol * tol;
            bool strokeOnly = rec.Style.RenderMode == GizmoRenderMode.Stroke;
            switch (rec.Type)
            {
                case GizmoShapeType.Circle:
                    var c = _circles[rec.DataIndex];
                    float cd = math.distance(point, c.Center);
                    if (strokeOnly) return math.abs(cd - c.Radius) <= tol;
                    return cd <= c.Radius;
                case GizmoShapeType.Ellipse:
                    var e = _ellipses[rec.DataIndex];
                    return strokeOnly ? PointNearEllipse(point, e, tol) : PointInEllipse(point, e);
                case GizmoShapeType.Rectangle:
                    var r = _rectangles[rec.DataIndex];
                    return strokeOnly ? PointNearRectangle(point, r, tol) : PointInRectangle(point, r);
                case GizmoShapeType.Triangle:
                    var t = _triangles[rec.DataIndex];
                    return strokeOnly ? PointNearTriangle(point, t, tol) : PointInTriangle(point, t.A, t.B, t.C);
                case GizmoShapeType.Sector:
                    var s = _sectors[rec.DataIndex];
                    return strokeOnly ? PointNearSector(point, s, tol) : PointInSector(point, s);
                case GizmoShapeType.Line:
                    var l = _lines[rec.DataIndex];
                    return DistanceSqPointSegment(point, l.Start, l.End) <= tolSq;
                case GizmoShapeType.Arc:
                    var a = _arcs[rec.DataIndex];
                    return PointNearArc(point, a, tol);
                case GizmoShapeType.Capsule:
                    var cap = _capsules[rec.DataIndex];
                    return strokeOnly ? PointNearCapsule(point, cap, tol) : PointInCapsule(point, cap);
                case GizmoShapeType.Polygon:
                    var poly = _polygons[rec.DataIndex];
                    return strokeOnly
                        ? DistanceSqPointPolyline(point, _pathVertices, poly.Vertices, true) <= tolSq
                        : PointInPolygon(point, _pathVertices, poly.Vertices);
                case GizmoShapeType.Bezier:
                    var bz = _beziers[rec.DataIndex];
                    return DistanceSqPointBezier(point, bz) <= tolSq;
                case GizmoShapeType.RoundedRectangle:
                    var rr = _roundedRectangles[rec.DataIndex];
                    return strokeOnly ? PointNearRoundedRectangle(point, rr, tol) : PointInRoundedRectangle(point, rr);
                case GizmoShapeType.Ring:
                    var ring = _rings[rec.DataIndex];
                    return strokeOnly ? PointNearRing(point, ring, tol) : PointInRing(point, ring);
                case GizmoShapeType.RegularPolygon:
                    var rp = _regularPolygons[rec.DataIndex];
                    return strokeOnly ? PointNearRegularPolygon(point, rp, tol) : PointInRegularPolygon(point, rp);
                case GizmoShapeType.Polyline:
                    var pl = _polylines[rec.DataIndex];
                    return DistanceSqPointPolyline(point, _pathVertices, pl.Vertices, pl.Closed) <= tolSq;
                default:
                    return true;
            }
        }

        static float HitTolerance(in GizmoStyle style, float pixelsPerWorldUnit)
        {
            float w = math.max(0f, style.StrokeWidth);
            if (style.StrokeSpace == GizmoStrokeSpace.Screen && pixelsPerWorldUnit > 0.0001f)
                w /= pixelsPerWorldUnit;
            return math.max(0.25f, w * 0.5f);
        }

        static bool PointInEllipse(float2 p, in Ellipse e)
        {
            float2 d = p - e.Center;
            float c = math.cos(-e.Rotation);
            float s = math.sin(-e.Rotation);
            float2 local = new float2(c * d.x - s * d.y, s * d.x + c * d.y);
            float2 r = math.max(0.0001f, e.Radii);
            float2 q = local / r;
            return math.dot(q, q) <= 1f;
        }

        static bool PointNearEllipse(float2 p, in Ellipse e, float tol)
        {
            float2 d = p - e.Center;
            float c = math.cos(-e.Rotation);
            float s = math.sin(-e.Rotation);
            float2 local = new float2(c * d.x - s * d.y, s * d.x + c * d.y);
            float2 r = math.max(0.0001f, e.Radii);
            float2 q = local / r;
            float len = math.length(q);
            if (len < 0.00001f) return math.cmin(r) <= tol;
            // Approximate world distance to boundary: |len-1| scaled by radius in that direction.
            float2 dir = q / len;
            float boundaryR = math.length(dir * r);
            return math.abs(len - 1f) * boundaryR <= tol;
        }

        static bool PointInRectangle(float2 p, in Rectangle r)
        {
            float2 d = p - r.Center;
            float c = math.cos(-r.Rotation);
            float s = math.sin(-r.Rotation);
            float2 local = new float2(c * d.x - s * d.y, s * d.x + c * d.y);
            float2 half = math.max(0f, r.Size) * 0.5f;
            return math.abs(local.x) <= half.x && math.abs(local.y) <= half.y;
        }

        static bool PointNearRectangle(float2 p, in Rectangle r, float tol)
        {
            float2 d = p - r.Center;
            float c = math.cos(-r.Rotation);
            float s = math.sin(-r.Rotation);
            float2 local = new float2(c * d.x - s * d.y, s * d.x + c * d.y);
            float2 half = math.max(0f, r.Size) * 0.5f;
            // Also check outside/inside proximity to the rectangle outline
            bool insideOuter = math.abs(local.x) <= half.x + tol && math.abs(local.y) <= half.y + tol;
            bool outsideInner = math.abs(local.x) >= half.x - tol || math.abs(local.y) >= half.y - tol;
            return insideOuter && outsideInner;
        }

        static bool PointInTriangle(float2 p, float2 a, float2 b, float2 c)
        {
            float c1 = Cross(a, b, p);
            float c2 = Cross(b, c, p);
            float c3 = Cross(c, a, p);
            bool hasNeg = (c1 < 0f) || (c2 < 0f) || (c3 < 0f);
            bool hasPos = (c1 > 0f) || (c2 > 0f) || (c3 > 0f);
            return !(hasNeg && hasPos);
        }

        static bool PointNearTriangle(float2 p, in Triangle t, float tol)
        {
            float tolSq = tol * tol;
            return DistanceSqPointSegment(p, t.A, t.B) <= tolSq
                || DistanceSqPointSegment(p, t.B, t.C) <= tolSq
                || DistanceSqPointSegment(p, t.C, t.A) <= tolSq;
        }

        static float Cross(float2 a, float2 b, float2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        static bool PointInSector(float2 p, in Sector s)
        {
            float2 d = p - s.Center;
            float distSq = math.lengthsq(d);
            if (distSq > s.Radius * s.Radius) return false;
            float ang = math.atan2(d.y, d.x);
            return AngleInSweep(ang, s.StartAngle, s.SweepAngle);
        }

        static bool PointNearSector(float2 p, in Sector s, float tol)
        {
            float2 a0 = s.Center + new float2(math.cos(s.StartAngle), math.sin(s.StartAngle)) * s.Radius;
            float2 a1 = s.Center + new float2(math.cos(s.StartAngle + s.SweepAngle), math.sin(s.StartAngle + s.SweepAngle)) * s.Radius;
            float tolSq = tol * tol;
            if (PointNearArc(p, new Arc { Center = s.Center, Radius = s.Radius, StartAngle = s.StartAngle, SweepAngle = s.SweepAngle }, tol)) return true;
            if (DistanceSqPointSegment(p, s.Center, a0) <= tolSq) return true;
            if (DistanceSqPointSegment(p, s.Center, a1) <= tolSq) return true;
            return false;
        }

        static bool AngleInSweep(float angle, float start, float sweep)
        {
            if (sweep == 0f) return false;
            float s0 = start;
            float e0 = start + sweep;
            if (sweep < 0f) { (s0, e0) = (e0, s0); }
            float twoPi = math.PI * 2f;
            float a = angle;
            while (a < s0) a += twoPi;
            while (a > s0 + twoPi) a -= twoPi;
            if (a <= e0) return true;
            a -= twoPi;
            return a >= s0 && a <= e0;
        }

        static float DistanceSqPointSegment(float2 p, float2 a, float2 b)
        {
            float2 ab = b - a;
            float denom = math.dot(ab, ab);
            float t = denom > 0f ? math.clamp(math.dot(p - a, ab) / denom, 0f, 1f) : 0f;
            float2 c = a + ab * t;
            return math.distancesq(p, c);
        }

        static bool PointNearArc(float2 p, in Arc a, float tol)
        {
            float2 d = p - a.Center;
            float dist = math.length(d);
            if (math.abs(dist - a.Radius) > tol) return false;
            float ang = math.atan2(d.y, d.x);
            return AngleInSweep(ang, a.StartAngle, a.SweepAngle);
        }

        static bool PointInCapsule(float2 p, in Capsule cap)
        {
            float2 d = p - cap.Center;
            float c0 = math.cos(-cap.Rotation);
            float s0 = math.sin(-cap.Rotation);
            float2 local = new float2(c0 * d.x - s0 * d.y, s0 * d.x + c0 * d.y);
            float2 size = math.max(0f, cap.Size);
            float radius = math.min(size.x, size.y) * 0.5f;
            float2 inner = math.max(0f, size - new float2(radius * 2f));
            float2 q = new float2(math.abs(local.x) - inner.x * 0.5f, math.abs(local.y) - inner.y * 0.5f);
            float2 qPos = math.max(q, 0f);
            return math.length(qPos) + math.min(math.max(q.x, q.y), 0f) <= radius;
        }

        static bool PointNearCapsule(float2 p, in Capsule cap, float tol)
        {
            float2 d = p - cap.Center;
            float c0 = math.cos(-cap.Rotation);
            float s0 = math.sin(-cap.Rotation);
            float2 local = new float2(c0 * d.x - s0 * d.y, s0 * d.x + c0 * d.y);
            float2 size = math.max(0f, cap.Size);
            float radius = math.min(size.x, size.y) * 0.5f;
            float2 inner = math.max(0f, size - new float2(radius * 2f));
            float2 q = new float2(math.abs(local.x) - inner.x * 0.5f, math.abs(local.y) - inner.y * 0.5f);
            float2 qPos = math.max(q, 0f);
            float sd = math.length(qPos) + math.min(math.max(q.x, q.y), 0f) - radius;
            return math.abs(sd) <= tol;
        }

        static bool PointInRoundedRectangle(float2 p, in RoundedRectangle rr)
        {
            float2 d = p - rr.Center;
            float c0 = math.cos(-rr.Rotation);
            float s0 = math.sin(-rr.Rotation);
            float2 local = new float2(c0 * d.x - s0 * d.y, s0 * d.x + c0 * d.y);
            float2 half = math.max(0f, rr.Size) * 0.5f;
            float radius = math.clamp(rr.CornerRadius, 0f, math.cmin(half));
            float2 q = math.abs(local) - (half - new float2(radius));
            float2 qPos = math.max(q, 0f);
            return math.length(qPos) + math.min(math.max(q.x, q.y), 0f) <= radius;
        }

        static bool PointNearRoundedRectangle(float2 p, in RoundedRectangle rr, float tol)
        {
            float2 d = p - rr.Center;
            float c0 = math.cos(-rr.Rotation);
            float s0 = math.sin(-rr.Rotation);
            float2 local = new float2(c0 * d.x - s0 * d.y, s0 * d.x + c0 * d.y);
            float2 half = math.max(0f, rr.Size) * 0.5f;
            float radius = math.clamp(rr.CornerRadius, 0f, math.cmin(half));
            float2 q = math.abs(local) - (half - new float2(radius));
            float2 qPos = math.max(q, 0f);
            float sd = math.length(qPos) + math.min(math.max(q.x, q.y), 0f) - radius;
            return math.abs(sd) <= tol;
        }

        static bool PointInRing(float2 p, in Ring ring)
        {
            float d = math.distance(p, ring.Center);
            float inner = math.max(0f, math.min(ring.InnerRadius, ring.OuterRadius));
            float outer = math.max(0f, math.max(ring.InnerRadius, ring.OuterRadius));
            return d >= inner && d <= outer;
        }

        static bool PointNearRing(float2 p, in Ring ring, float tol)
        {
            float d = math.distance(p, ring.Center);
            float inner = math.max(0f, math.min(ring.InnerRadius, ring.OuterRadius));
            float outer = math.max(0f, math.max(ring.InnerRadius, ring.OuterRadius));
            return math.abs(d - inner) <= tol || math.abs(d - outer) <= tol;
        }



        // Rounded regular-polygon hit test matching Shapes Regular Polygon Core.cginc:
        // sdf = SdfNgon(angSegment, apothem*(1-roundness), halfSideLength*(1-roundness), p); inside sdf <= roundness*apothem.
        static bool PointInRegularPolygon(float2 p, in RegularPolygon rp)
            => RegularPolygonSdf(p, rp, out _) <= 0f;

        static bool PointNearRegularPolygon(float2 p, in RegularPolygon rp, float tol)
            => math.abs(RegularPolygonSdf(p, rp, out _)) <= tol;

        static float RegularPolygonSdf(float2 p, in RegularPolygon rp, out float boundary)
        {
            int n = math.max(3, rp.Sides);
            float radius = math.max(0f, rp.Radius);
            float roundness = radius > 0.0001f ? math.clamp(rp.CornerRadius / radius, 0f, 1f) : 0f;
            float apothem = radius * math.cos(math.PI / n);
            float halfSideLength = radius * math.sin(math.PI / n);
            float angSegment = math.PI * 2f / n;

            float2 d = p - rp.Center;
            float c = math.cos(-rp.Rotation);
            float s = math.sin(-rp.Rotation);
            float2 local = new float2(c * d.x - s * d.y, s * d.x + c * d.y);

            float sdf = SdfNgon(angSegment, apothem * (1f - roundness), halfSideLength * (1f - roundness), local);
            boundary = roundness * apothem;
            return sdf - boundary; // <=0 inside
        }

        static float SdfNgon(float tauOverN, float apothem, float halfSideLength, float2 p)
        {
            float halfAng = tauOverN * 0.5f;
            float pAng = math.atan2(p.y, p.x) - halfAng;
            float bn = tauOverN * math.floor((pAng + halfAng) / tauOverN);
            float csAng = bn + halfAng;
            float csx = math.cos(csAng);
            float csy = math.sin(csAng);
            // HLSL mul(p, half2x2(cs.x,-cs.y, cs.y,cs.x))
            float2 r = new float2(p.x * csx + p.y * csy, -p.x * csy + p.y * csx);
            float clampedY = math.clamp(r.y, -halfSideLength, halfSideLength);
            // length(p - half2(apothem, clampedY)) * sign(p.x - apothem)
            float dist = math.sqrt((r.x - apothem) * (r.x - apothem) + (r.y - clampedY) * (r.y - clampedY));
            return dist * math.sign(r.x - apothem);
        }

        static bool PointInPolygon(float2 p, List<float2> vertices, VertexRange range)
        {
            int n = range.Count;
            if (n < 3) return false;
            bool inside = false;
            int start = range.Start;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float2 vi = vertices[start + i];
                float2 vj = vertices[start + j];
                bool intersect = ((vi.y > p.y) != (vj.y > p.y)) &&
                                 (p.x < (vj.x - vi.x) * (p.y - vi.y) / ((vj.y - vi.y) + 1e-12f) + vi.x);
                if (intersect) inside = !inside;
            }
            return inside;
        }

        static float DistanceSqPointBezier(float2 p, in Bezier b)
        {
            // Sample-based distance; sufficient for hit testing.
            float min = float.MaxValue;
            float2 prev = b.P0;
            const int steps = 24;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                float2 cur = GizmoBoundsUtility.EvalBezier(b, t);
                float d = DistanceSqPointSegment(p, prev, cur);
                if (d < min) min = d;
                prev = cur;
            }
            return min;
        }

        static float DistanceSqPointPolyline(float2 p, List<float2> vertices, VertexRange range, bool closed)
        {
            int count = range.Count;
            if (count < 2) return float.MaxValue;
            int start = range.Start;
            float min = float.MaxValue;
            int segCount = closed ? count : count - 1;
            for (int i = 0; i < segCount; i++)
            {
                float2 a = vertices[start + i];
                float2 b = vertices[start + ((i + 1) % count)];
                float d = DistanceSqPointSegment(p, a, b);
                if (d < min) min = d;
            }
            return min;
        }

        Bounds2D ComputeBounds(GizmoShapeType type, int dataIndex, in GizmoStyle style)
        {
            float expand = GizmoBoundsUtility.StrokeExpand(style);
            switch (type)
            {
                case GizmoShapeType.Circle: return GizmoBoundsUtility.ForCircle(_circles[dataIndex], expand);
                case GizmoShapeType.Ellipse: return GizmoBoundsUtility.ForEllipse(_ellipses[dataIndex], expand);
                case GizmoShapeType.Rectangle: return GizmoBoundsUtility.ForRectangle(_rectangles[dataIndex], expand);
                case GizmoShapeType.Triangle: return GizmoBoundsUtility.ForTriangle(_triangles[dataIndex], expand);
                case GizmoShapeType.Sector: return GizmoBoundsUtility.ForSector(_sectors[dataIndex], expand);
                case GizmoShapeType.Line: return GizmoBoundsUtility.ForLine(_lines[dataIndex], expand);
                case GizmoShapeType.Polygon: return GizmoBoundsUtility.ForVertices(_pathVertices, _polygons[dataIndex].Vertices, expand);
                case GizmoShapeType.Polyline: return GizmoBoundsUtility.ForVertices(_pathVertices, _polylines[dataIndex].Vertices, expand);
                case GizmoShapeType.Arc: return GizmoBoundsUtility.ForArc(_arcs[dataIndex], expand);
                case GizmoShapeType.Capsule: return GizmoBoundsUtility.ForCapsule(_capsules[dataIndex], expand);
                case GizmoShapeType.Bezier: return GizmoBoundsUtility.ForBezier(_beziers[dataIndex], expand);
                case GizmoShapeType.RoundedRectangle: return GizmoBoundsUtility.ForRoundedRectangle(_roundedRectangles[dataIndex], expand);
                case GizmoShapeType.Ring: return GizmoBoundsUtility.ForRing(_rings[dataIndex], expand);
                case GizmoShapeType.RegularPolygon: return GizmoBoundsUtility.ForRegularPolygon(_regularPolygons[dataIndex], expand);
                default: return Bounds2D.Empty;
            }
        }
    }
}
