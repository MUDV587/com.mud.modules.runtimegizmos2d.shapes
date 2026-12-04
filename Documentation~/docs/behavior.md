# Behavior

## Shapes Backend

RuntimeGizmos2D.Shapes uses Shapes immediate-mode APIs (`Draw.Command` + `Draw.*`) and exposes Shapes-native stroke features.

## Style Capabilities

- **EndCap**: `None`, `Square`, `Round`.
- **Join**: `Simple`, `Miter`, `Round`, `Bevel`.
- **Dash**: `DashLength`, `DashGap`, `DashOffset` (units follow `StrokeSpace`).
- **StrokeSpace**: `Screen` or `World`.

## Stroke Space

- `GizmoStrokeSpace.Screen`: stroke width uses screen pixels.
- `GizmoStrokeSpace.World`: stroke width uses world units.

## HitTest/Query

`HitTest` and `Query` are best-effort convenience APIs. They perform a linear scan and are not on the render path.

## Runtime Only

RuntimeGizmos2D.Shapes is for runtime state display. It does not persist shapes to assets or scene files.
