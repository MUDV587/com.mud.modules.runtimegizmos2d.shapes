using System;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct Ellipse
    {
        public float2 Center;
        public float2 Radii;
        public float Rotation; // radians, CCW from +X
    }
}
