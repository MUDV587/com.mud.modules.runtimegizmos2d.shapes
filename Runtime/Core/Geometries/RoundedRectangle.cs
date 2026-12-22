using System;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct RoundedRectangle
    {
        public float2 Center;
        public float2 Size;
        public float Rotation; // radians
        public float CornerRadius;
    }
}
