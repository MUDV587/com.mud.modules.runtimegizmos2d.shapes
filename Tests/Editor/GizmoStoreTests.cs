using NUnit.Framework;
using System.Collections.Generic;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes.Editor.Tests
{
    public class GizmoStoreTests
    {
        [Test]
        public void Create_AssignsStableId()
        {
            var store = new GizmoStore();
            var id1 = store.CreateCircle(new Circle { Center = float2.zero, Radius = 1f }, GizmoStyle.Stroke(new UnityEngine.Color32(255, 0, 0, 255)));
            var id2 = store.CreateCircle(new Circle { Center = new float2(1, 0), Radius = 1f }, GizmoStyle.Stroke(new UnityEngine.Color32(0, 255, 0, 255)));
            Assert.IsTrue(id1.IsValid);
            Assert.IsTrue(id2.IsValid);
            Assert.AreNotEqual(id1, id2);
            Assert.AreEqual(2, store.Count);
        }

        [Test]
        public void Remove_SwapBack_KeepsOtherIdsStable()
        {
            var store = new GizmoStore();
            var a = store.CreateCircle(new Circle { Center = new float2(0, 0), Radius = 1 }, GizmoStyle.Fill(new UnityEngine.Color32(255, 255, 255, 255)));
            var b = store.CreateCircle(new Circle { Center = new float2(1, 0), Radius = 2 }, GizmoStyle.Fill(new UnityEngine.Color32(255, 255, 255, 255)));
            var c = store.CreateCircle(new Circle { Center = new float2(2, 0), Radius = 3 }, GizmoStyle.Fill(new UnityEngine.Color32(255, 255, 255, 255)));

            Assert.IsTrue(store.Remove(b));
            Assert.IsFalse(store.Contains(b));
            Assert.IsTrue(store.Contains(a));
            Assert.IsTrue(store.Contains(c));
            Assert.AreEqual(2, store.Count);

            Assert.IsTrue(store.TryGetCircle(a, out var ga));
            Assert.IsTrue(store.TryGetCircle(c, out var gc));
            Assert.AreEqual(1f, ga.Radius);
            Assert.AreEqual(3f, gc.Radius);
        }

        [Test]
        public void Remove_MixedTypes_KeepsOtherShapesIntact()
        {
            var store = new GizmoStore();
            var style = GizmoStyle.Stroke(new UnityEngine.Color32(255, 255, 255, 255));
            var circle = store.CreateCircle(new Circle { Center = float2.zero, Radius = 2f }, style);
            var polygon = store.CreatePolygon(new[] { new float2(0, 0), new float2(1, 0), new float2(0, 1) }, style);
            var polygon2 = store.CreatePolygon(new[] { new float2(5, 5), new float2(6, 5), new float2(6, 6), new float2(5, 6) }, style);
            var line = store.CreateLine(new Line { Start = new float2(7, 7), End = new float2(8, 8) }, style);

            // polygon is neither last in the polygon list nor last in the record list.
            Assert.IsTrue(store.Remove(polygon));

            Assert.IsFalse(store.Contains(polygon));
            Assert.AreEqual(3, store.Count);

            Assert.IsTrue(store.TryGetCircle(circle, out var c));
            Assert.AreEqual(2f, c.Radius);
            Assert.IsTrue(store.TryGetPolygon(polygon2, out _, out var range));
            var pts = new List<float2>();
            store.CopyPathVertices(range, pts);
            CollectionAssert.AreEqual(new[] { new float2(5, 5), new float2(6, 5), new float2(6, 6), new float2(5, 6) }, pts);
            Assert.IsTrue(store.TryGetLine(line, out var l));
            Assert.AreEqual(new float2(7, 7), l.Start);
            Assert.AreEqual(new float2(8, 8), l.End);
        }

        [Test]
        public void SetPolygonVertices_UpdatesBounds()
        {
            var store = new GizmoStore();
            var id = store.CreatePolygon(new[] { new float2(0, 0), new float2(1, 0), new float2(0, 1) }, GizmoStyle.Stroke(new UnityEngine.Color32(255, 255, 255, 255)));
            Assert.IsTrue(store.TryGetRecord(id, out var rec1));
            Assert.IsTrue(store.SetPolygonVertices(id, new[] { new float2(0, 0), new float2(10, 0), new float2(0, 10) }));
            Assert.IsTrue(store.TryGetRecord(id, out var rec2));
            Assert.Greater(rec2.Bounds.Size.x, rec1.Bounds.Size.x);
        }

        [Test]
        public void SetPolygonVertices_ChangingCount_ReclaimsPool()
        {
            var store = new GizmoStore();
            var id = store.CreatePolygon(new[] { new float2(0, 0), new float2(1, 0), new float2(0, 1) }, GizmoStyle.Stroke(new UnityEngine.Color32(255, 255, 255, 255)));
            int afterCreate = store.PathVertexCount;
            Assert.AreEqual(3, afterCreate);

            Assert.IsTrue(store.SetPolygonVertices(id, new[] { new float2(0, 0), new float2(2, 0), new float2(2, 2), new float2(0, 2) }));
            Assert.AreEqual(4, store.PathVertexCount, "pool holds only live vertices after growth");

            Assert.IsTrue(store.SetPolygonVertices(id, new[] { new float2(0, 0), new float2(3, 0), new float2(0, 3) }));
            Assert.AreEqual(3, store.PathVertexCount, "pool shrinks back; orphans reclaimed");

            Assert.IsTrue(store.TryGetRecord(id, out var rec));
            Assert.Greater(rec.Bounds.Size.x, 0f);
        }

        [Test]
        public void Remove_Polygon_ReclaimsPool()
        {
            var store = new GizmoStore();
            var id = store.CreatePolygon(new[] { new float2(0, 0), new float2(1, 0), new float2(0, 1) }, GizmoStyle.Stroke(new UnityEngine.Color32(255, 255, 255, 255)));
            Assert.AreEqual(3, store.PathVertexCount);
            Assert.IsTrue(store.Remove(id));
            Assert.AreEqual(0, store.PathVertexCount);
        }

        [Test]
        public void RemoveWhere_ReclaimsPoolAfterBatch()
        {
            var store = new GizmoStore();
            store.CreatePolygon(new[] { new float2(0, 0), new float2(1, 0), new float2(0, 1) }, GizmoStyle.Stroke(new UnityEngine.Color32(255, 255, 255, 255)));
            store.CreatePolygon(new[] { new float2(2, 0), new float2(3, 0), new float2(2, 1) }, GizmoStyle.Stroke(new UnityEngine.Color32(255, 255, 255, 255)));
            Assert.AreEqual(6, store.PathVertexCount);

            int removed = store.RemoveWhere(rec => rec.Type == GizmoShapeType.Polygon);

            Assert.AreEqual(2, removed);
            Assert.AreEqual(0, store.PathVertexCount);
        }

        [Test]
        public void SetStyle_Unchanged_DoesNotBumpVersionOrFireChanged()
        {
            var store = new GizmoStore();
            var style = GizmoStyle.Stroke(new UnityEngine.Color32(255, 255, 255, 255));
            var id = store.CreateCircle(new Circle { Center = float2.zero, Radius = 1f }, style);
            int version = store.Version;
            int changed = 0;
            store.Changed += _ => changed++;

            Assert.IsTrue(store.SetStyle(id, style));
            Assert.AreEqual(version, store.Version);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void WithZOffset_SetsFields()
        {
            var style = GizmoStyle.Stroke(new UnityEngine.Color32(255, 255, 255, 255)).WithZOffset(1.5f, 2);
            Assert.AreEqual(1.5f, style.ZOffsetFactor);
            Assert.AreEqual(2, style.ZOffsetUnits);
        }

        [Test]
        public void HitTest_RegularPolygon_FillMatchesGeometry()
        {
            var store = new GizmoStore();
            var id = store.CreateRegularPolygon(
                new RegularPolygon { Center = float2.zero, Sides = 4, Radius = 1f, Rotation = 0f },
                GizmoStyle.Fill(new UnityEngine.Color32(255, 255, 255, 255)));

            Assert.AreEqual(id, store.HitTest(float2.zero), "center is inside");
            Assert.AreEqual(id, store.HitTest(new float2(0.4f, 0.4f)), "well inside the diamond edge");
            Assert.IsFalse(store.HitTest(new float2(0.8f, 0.8f)).IsValid, "beyond the edge midpoint at 45 degrees");
        }

        [Test]
        public void SelectionOverlaySync_DoesNotInvalidateOtherPathShapes()
        {
            var store = new GizmoStore();
            var style = GizmoStyle.FillAndStroke(new UnityEngine.Color32(1, 2, 3, 255), new UnityEngine.Color32(4, 5, 6, 255), 2f);
            store.CreateCircle(new Circle { Center = float2.zero, Radius = 1f }, style);
            store.CreateRectangle(new Rectangle { Center = new float2(0, 1), Size = new float2(1f, 1f) }, style);
            var polygon = store.CreatePolygon(new[] { new float2(0, 0), new float2(1, 0), new float2(1, 1) }, style);
            store.CreateLine(new Line { Start = float2.zero, End = new float2(1, 1) }, style);
            var polyline = store.CreatePolyline(new[] { new float2(2, 0), new float2(3, 1), new float2(4, 0) }, false, style);

            // Simulates the interaction demo: select the polygon, then sync its overlay every frame.
            var overlay = store.CreatePolygon(new[] { new float2(0, 0), new float2(1, 0), new float2(1, 1) }, GizmoStyle.Stroke(new UnityEngine.Color32(9, 9, 9, 255), 3f), 1000, 1000);
            var pts = new List<float2>();
            for (int frame = 0; frame < 4; frame++)
            {
                Assert.IsTrue(store.TryGetPolygon(polygon, out _, out var range));
                store.CopyPathVertices(range, pts);
                Assert.IsTrue(store.SetPolygonVertices(overlay, pts.ToArray()));
                Assert.IsTrue(store.TryGetPolyline(polyline, out _, out var plRange), $"polyline must survive overlay sync (frame {frame})");
                Assert.AreEqual(3, plRange.Count, $"polyline vertex count (frame {frame})");
            }

            var copied = new List<float2>();
            Assert.IsTrue(store.TryGetPolyline(polyline, out _, out var finalRange));
            store.CopyPathVertices(finalRange, copied);
            CollectionAssert.AreEqual(new[] { new float2(2, 0), new float2(3, 1), new float2(4, 0) }, copied, "polyline vertices must keep their values");
        }
    }
}
