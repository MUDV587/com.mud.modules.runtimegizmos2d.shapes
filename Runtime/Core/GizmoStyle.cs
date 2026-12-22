using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    [Serializable]
    public struct GizmoStyle : IEquatable<GizmoStyle>
    {
        public GizmoRenderMode RenderMode;
        public Color32 FillColor;
        public Color32 StrokeColor;
        public float StrokeWidth;
        public GizmoStrokeSpace StrokeSpace;
        public GizmoLineEndCap EndCap;
        public GizmoLineJoin Join;
        // Dash
        public float DashLength;
        public float DashGap;
        public float DashOffset;
        public GizmoDashType DashType;
        public GizmoDashSpace DashSpace;
        public GizmoDashSnapping DashSnapping;
        public float DashShapeModifier; // -1..1, used by Angled/Chevron
        // Render state
        public CompareFunction ZTest;
        public float ZOffsetFactor;
        public int ZOffsetUnits;
        public global::Shapes.ShapesBlendMode BlendMode;

        /// <summary>
        /// Dashing requested. The Shapes backend applies dashes only to native primitives
        /// (Line, Rectangle, Triangle, Disc/Ring/Arc/Pie, RegularPolygon); path-based strokes
        /// (Polyline, Polygon, Ellipse, Capsule, RoundedRectangle) are drawn solid.
        /// </summary>
        public bool HasDash => DashLength > 0f && DashGap > 0f;

        /// <summary>Recommended starting style; equivalent to Stroke(white, 1, Screen). Do not use default(GizmoStyle)/new GizmoStyle() — those are RenderMode.Fill + StrokeWidth=0 + transparent + ZTest=Disabled + BlendMode=Opaque + Join=Simple + DashShapeModifier=0.</summary>
        public static GizmoStyle Default => Stroke(new UnityEngine.Color32(255, 255, 255, 255), 1f, GizmoStrokeSpace.Screen);
        public static GizmoStyle Stroke(Color32 color, float width = 1f, GizmoStrokeSpace space = GizmoStrokeSpace.Screen)
        {
            return new GizmoStyle
            {
                RenderMode = GizmoRenderMode.Stroke,
                FillColor = default,
                StrokeColor = color,
                StrokeWidth = width,
                StrokeSpace = space,
                EndCap = GizmoLineEndCap.None,
                Join = GizmoLineJoin.Miter,
                DashType = GizmoDashType.Basic,
                DashSpace = space == GizmoStrokeSpace.Screen ? GizmoDashSpace.Relative : GizmoDashSpace.Meters,
                DashSnapping = GizmoDashSnapping.Off,
                DashShapeModifier = 1f,
                ZTest = CompareFunction.LessEqual,
                ZOffsetFactor = 0f,
                ZOffsetUnits = 0,
                BlendMode = global::Shapes.ShapesBlendMode.Transparent,
            };
        }

        public static GizmoStyle Fill(Color32 color)
        {
            return new GizmoStyle
            {
                RenderMode = GizmoRenderMode.Fill,
                FillColor = color,
                StrokeColor = default,
                StrokeWidth = 0f,
                StrokeSpace = GizmoStrokeSpace.Screen,
                EndCap = GizmoLineEndCap.None,
                Join = GizmoLineJoin.Miter,
                DashType = GizmoDashType.Basic,
                DashSpace = GizmoDashSpace.Relative,
                DashSnapping = GizmoDashSnapping.Off,
                DashShapeModifier = 1f,
                ZTest = CompareFunction.LessEqual,
                ZOffsetFactor = 0f,
                ZOffsetUnits = 0,
                BlendMode = global::Shapes.ShapesBlendMode.Transparent,
            };
        }

        public static GizmoStyle FillAndStroke(Color32 fill, Color32 stroke, float width = 1f, GizmoStrokeSpace space = GizmoStrokeSpace.Screen)
        {
            return new GizmoStyle
            {
                RenderMode = GizmoRenderMode.FillAndStroke,
                FillColor = fill,
                StrokeColor = stroke,
                StrokeWidth = width,
                StrokeSpace = space,
                EndCap = GizmoLineEndCap.None,
                Join = GizmoLineJoin.Miter,
                DashType = GizmoDashType.Basic,
                DashSpace = space == GizmoStrokeSpace.Screen ? GizmoDashSpace.Relative : GizmoDashSpace.Meters,
                DashSnapping = GizmoDashSnapping.Off,
                DashShapeModifier = 1f,
                ZTest = CompareFunction.LessEqual,
                ZOffsetFactor = 0f,
                ZOffsetUnits = 0,
                BlendMode = global::Shapes.ShapesBlendMode.Transparent,
            };
        }

        public GizmoStyle WithDash(float dashLength, float gap, float offset = 0f)
        {
            var s = this;
            s.DashLength = dashLength;
            s.DashGap = gap;
            s.DashOffset = offset;
            return s;
        }

        public GizmoStyle WithDash(GizmoDashType type, GizmoDashSpace space, GizmoDashSnapping snapping, float size, float spacing, float offset = 0f, float shapeModifier = 1f)
        {
            var s = this;
            s.DashType = type;
            s.DashSpace = space;
            s.DashSnapping = snapping;
            s.DashLength = size;
            s.DashGap = spacing;
            s.DashOffset = offset;
            s.DashShapeModifier = shapeModifier;
            return s;
        }

        public GizmoStyle WithEndCap(GizmoLineEndCap cap)
        {
            var s = this;
            s.EndCap = cap;
            return s;
        }

        public GizmoStyle WithJoin(GizmoLineJoin join)
        {
            var s = this;
            s.Join = join;
            return s;
        }

        public GizmoStyle WithZTest(CompareFunction zTest)
        {
            var s = this;
            s.ZTest = zTest;
            return s;
        }

        public GizmoStyle WithZOffset(float factor, int units)
        {
            var s = this;
            s.ZOffsetFactor = factor;
            s.ZOffsetUnits = units;
            return s;
        }

        public GizmoStyle WithBlendMode(global::Shapes.ShapesBlendMode blendMode)
        {
            var s = this;
            s.BlendMode = blendMode;
            return s;
        }

        public bool Equals(GizmoStyle other)
        {
            return RenderMode == other.RenderMode
                && FillColor.Equals(other.FillColor)
                && StrokeColor.Equals(other.StrokeColor)
                && StrokeWidth.Equals(other.StrokeWidth)
                && StrokeSpace == other.StrokeSpace
                && EndCap == other.EndCap
                && Join == other.Join
                && DashLength.Equals(other.DashLength)
                && DashGap.Equals(other.DashGap)
                && DashOffset.Equals(other.DashOffset)
                && DashType == other.DashType
                && DashSpace == other.DashSpace
                && DashSnapping == other.DashSnapping
                && DashShapeModifier.Equals(other.DashShapeModifier)
                && ZTest == other.ZTest
                && ZOffsetFactor.Equals(other.ZOffsetFactor)
                && ZOffsetUnits == other.ZOffsetUnits
                && BlendMode == other.BlendMode;
        }

        public override bool Equals(object obj) => obj is GizmoStyle other && Equals(other);
        public static bool operator ==(GizmoStyle left, GizmoStyle right) => left.Equals(right);
        public static bool operator !=(GizmoStyle left, GizmoStyle right) => !left.Equals(right);
        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)RenderMode;
                hash = (hash * 397) ^ FillColor.GetHashCode();
                hash = (hash * 397) ^ StrokeColor.GetHashCode();
                hash = (hash * 397) ^ StrokeWidth.GetHashCode();
                hash = (hash * 397) ^ (int)StrokeSpace;
                hash = (hash * 397) ^ (int)EndCap;
                hash = (hash * 397) ^ (int)Join;
                hash = (hash * 397) ^ DashLength.GetHashCode();
                hash = (hash * 397) ^ DashGap.GetHashCode();
                hash = (hash * 397) ^ DashOffset.GetHashCode();
                hash = (hash * 397) ^ (int)DashType;
                hash = (hash * 397) ^ (int)DashSpace;
                hash = (hash * 397) ^ (int)DashSnapping;
                hash = (hash * 397) ^ DashShapeModifier.GetHashCode();
                hash = (hash * 397) ^ (int)ZTest;
                hash = (hash * 397) ^ ZOffsetFactor.GetHashCode();
                hash = (hash * 397) ^ ZOffsetUnits;
                hash = (hash * 397) ^ (int)BlendMode;
                return hash;
            }
        }
    }
}
