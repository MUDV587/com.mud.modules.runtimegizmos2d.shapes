# Behavior

## Shapes Backend

RuntimeGizmos2D.Shapes uses Shapes immediate-mode APIs (`Draw.Command` + `Draw.*`) and exposes Shapes-native stroke features.

## Style Capabilities

- **EndCap**: `None`, `Square`, `Round`.
- **Join**: `Simple`, `Miter`, `Round`, `Bevel`.
- **Dash**: `DashType` (Basic/Angled/Rounded/Chevron), `DashSpace` (FixedCount/Relative/Meters), `DashSnapping` (Off/Tiling/EndToEnd), `DashLength`/`DashGap`/`DashOffset`, `DashShapeModifier`.
- **Dash support**: Shapes applies dashes only to native primitives: `Line`, `Rectangle`, `Triangle`, `Disc`/`Ring`/`Arc`/`Pie` (Circle, Arc, Sector, Ring) and `RegularPolygon`. Path-based strokes (`Polyline`, `Polygon`, `Ellipse`, `Capsule`, `RoundedRectangle`) are drawn solid - the Shapes shader receives no dash settings for them.
- **StrokeSpace**: `Screen` or `World`.
- **Render state**: `ZTest` (`CompareFunction`), `ZOffsetFactor`/`ZOffsetUnits`, `BlendMode` (`ShapesBlendMode`). Defaults match Shapes: `LessEqual`, `0/0`, `Transparent`.

## Stroke Space

- `GizmoStrokeSpace.Screen`: stroke width uses screen pixels.
- `GizmoStrokeSpace.World`: stroke width uses world units.

## HitTest/Query

`HitTest` and `Query` are best-effort convenience APIs. They perform a linear scan and are not on the render path.

## Runtime Only

RuntimeGizmos2D.Shapes is for runtime state display. It does not persist shapes to assets or scene files.
