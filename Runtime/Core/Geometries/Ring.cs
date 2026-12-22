using System;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct Ring
    {
        public float2 Center;
        public float InnerRadius;
        public float OuterRadius;
    }
}
