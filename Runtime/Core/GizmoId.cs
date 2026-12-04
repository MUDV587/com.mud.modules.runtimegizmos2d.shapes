using System;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    /// <summary>
    /// Stable runtime identifier for a gizmo shape. Not an array index.
    /// </summary>
    [Serializable]
    public readonly struct GizmoId : IEquatable<GizmoId>, IComparable<GizmoId>
    {
        public static readonly GizmoId None = new GizmoId(0);

        public readonly ulong Value;

        public GizmoId(ulong value)
        {
            Value = value;
        }

        public bool IsValid => Value != 0;

        public bool Equals(GizmoId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is GizmoId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public int CompareTo(GizmoId other) => Value.CompareTo(other.Value);
        public override string ToString() => IsValid ? $"GizmoId({Value})" : "GizmoId(None)";

        public static bool operator ==(GizmoId left, GizmoId right) => left.Equals(right);
        public static bool operator !=(GizmoId left, GizmoId right) => !left.Equals(right);
    }
}
