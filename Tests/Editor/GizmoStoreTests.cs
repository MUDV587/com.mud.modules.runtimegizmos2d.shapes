using NUnit.Framework;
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
        public void SetPolygonVertices_UpdatesBounds()
        {
            var store = new GizmoStore();
            var id = store.CreatePolygon(new[] { new float2(0, 0), new float2(1, 0), new float2(0, 1) }, GizmoStyle.Stroke(new UnityEngine.Color32(255, 255, 255, 255)));
            Assert.IsTrue(store.TryGetRecord(id, out var rec1));
            Assert.IsTrue(store.SetPolygonVertices(id, new[] { new float2(0, 0), new float2(10, 0), new float2(0, 10) }));
            Assert.IsTrue(store.TryGetRecord(id, out var rec2));
            Assert.Greater(rec2.Bounds.Size.x, rec1.Bounds.Size.x);
        }
    }
}
