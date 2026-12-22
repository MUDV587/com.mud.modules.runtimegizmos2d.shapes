using System;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct Capsule
    {
        public float2 Center;
        public float2 Size; // total size including caps, along local axes before rotation
        public float Rotation; // radians
    }
}
