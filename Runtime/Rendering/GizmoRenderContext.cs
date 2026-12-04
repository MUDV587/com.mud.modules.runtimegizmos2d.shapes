namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    public struct GizmoRenderContext
    {
        public bool UseViewCulling;
        public Bounds2D ViewBounds;
        public int MinLayer;
        public int MaxLayer;
        // For GizmoStrokeSpace.World conversion. When > 0, world stroke width is converted to pixels.
        public float PixelsPerWorldUnit;

        public static GizmoRenderContext All => new GizmoRenderContext
        {
            UseViewCulling = false,
            ViewBounds = default,
            MinLayer = int.MinValue,
            MaxLayer = int.MaxValue,
            PixelsPerWorldUnit = 0f,
        };

        public bool LayerVisible(int layer) => layer >= MinLayer && layer <= MaxLayer;
    }
}
