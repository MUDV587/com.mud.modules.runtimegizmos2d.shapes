namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    /// <summary>
    /// Fill applies only to closed shapes. For open shapes (Line, Polyline, Arc, Bezier):
    /// - ALINE backend (this package): drawn whenever stroke OR fill is requested; uses FillColor when not stroked.
    /// - Shapes backend (com.mud.modules.runtimegizmos2d.shapes): not drawn unless Stroke or FillAndStroke.
    /// GizmoBoundsUtility.StrokeExpand returns 0 for Fill; see package docs.
    /// </summary>
    public enum GizmoRenderMode : byte
    {
        Fill = 0,
        Stroke = 1,
        FillAndStroke = 2,
    }
}
