namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    internal struct GizmoLocation
    {
        public GizmoShapeType Type;
        public int DataIndex;
        public int RecordIndex; // index in _records for O(1) removal bookkeeping

        public GizmoLocation(GizmoShapeType type, int dataIndex, int recordIndex)
        {
            Type = type;
            DataIndex = dataIndex;
            RecordIndex = recordIndex;
        }
    }
}
