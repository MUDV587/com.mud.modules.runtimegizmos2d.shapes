using System;
using Unity.Mathematics;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct Bounds2D : IEquatable<Bounds2D>
    {
        public float2 Min;
        public float2 Max;

        public Bounds2D(float2 min, float2 max)
        {
            Min = min;
            Max = max;
        }

        public float2 Center => (Min + Max) * 0.5f;
        public float2 Size => Max - Min;
        public bool IsValid => math.all(Min <= Max);

        public static Bounds2D Empty => new Bounds2D(new float2(float.PositiveInfinity), new float2(float.NegativeInfinity));

        public void Encapsulate(float2 p)
        {
            Min = math.min(Min, p);
            Max = math.max(Max, p);
        }

        public void Encapsulate(Bounds2D other)
        {
            Min = math.min(Min, other.Min);
            Max = math.max(Max, other.Max);
        }

        public Bounds2D Expanded(float amount)
        {
            var d = new float2(amount);
            return new Bounds2D(Min - d, Max + d);
        }

        public bool Intersects(Bounds2D other)
        {
            return Min.x <= other.Max.x && Max.x >= other.Min.x && Min.y <= other.Max.y && Max.y >= other.Min.y;
        }

        public bool Contains(float2 p)
        {
            return p.x >= Min.x && p.x <= Max.x && p.y >= Min.y && p.y <= Max.y;
        }

        public static Bounds2D FromCenterSize(float2 center, float2 size)
        {
            var ext = size * 0.5f;
            return new Bounds2D(center - ext, center + ext);
        }

        public bool Equals(Bounds2D other) => math.all(Min == other.Min) && math.all(Max == other.Max);
        public override bool Equals(object obj) => obj is Bounds2D other && Equals(other);
        public override int GetHashCode() => unchecked((Min.GetHashCode() * 397) ^ Max.GetHashCode());
    }
}
