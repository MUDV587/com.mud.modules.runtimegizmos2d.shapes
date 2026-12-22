using System;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct Bezier
    {
        public float2 P0;
        public float2 P1;
        public float2 P2;
        public float2 P3;
    }
}
