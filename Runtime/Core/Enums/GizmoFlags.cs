using System;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Flags]
    public enum GizmoFlags : byte
    {
        None = 0,
        Visible = 1 << 0,
        Locked = 1 << 1,
        Static = 1 << 2,
    }
}
