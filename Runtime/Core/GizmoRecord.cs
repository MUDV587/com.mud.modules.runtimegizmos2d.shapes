using System;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct GizmoRecord
    {
        public GizmoId Id;
        public GizmoShapeType Type;
        public int DataIndex;
        public GizmoStyle Style;
        public int LayerId;
        public int Order;
        public GizmoFlags Flags;
        public Bounds2D Bounds;

        public bool IsVisible => (Flags & GizmoFlags.Visible) != 0;
        public bool IsStatic => (Flags & GizmoFlags.Static) != 0;
        public bool IsLocked => (Flags & GizmoFlags.Locked) != 0;
    }
}
