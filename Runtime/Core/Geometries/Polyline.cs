using System;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct Polyline
    {
        public VertexRange Vertices;
        public bool Closed;
    }
}
