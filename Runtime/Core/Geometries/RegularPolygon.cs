using System;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct RegularPolygon
    {
        public float2 Center;
        public float Radius;
        public int Sides;
        public float Rotation;
        public float CornerRadius;
    }
}
