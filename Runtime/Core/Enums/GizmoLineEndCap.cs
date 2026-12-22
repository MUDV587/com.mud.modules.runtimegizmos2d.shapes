namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    public enum GizmoLineEndCap
    {
        None = 0,
        /// <summary>Square end cap. Lines honor this; arcs have no square cap in Shapes and degrade to Round.</summary>
        Square = 1,
        Round = 2,
    }
}
