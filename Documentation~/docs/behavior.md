# Behavior

## Thin Shapes Wrapper

RuntimeGizmos2D reuses Shapes primitives where available. Shapes does not expose line cap/join style enums; this package exposes `GizmoStyle.DisableAutomaticJoins` (default `false`, meaning automatic joins enabled).

## Stroke Space

- `GizmoStrokeSpace.Screen`: stroke width is passed to Shapes as screen pixels and stays visually constant while zooming.
- `GizmoStrokeSpace.World`: stroke width is converted to pixels using camera `PixelsPerWorldUnit`.

## HitTest/Query

`HitTest` and `Query` are best-effort convenience APIs. They perform a linear scan and are not on the render path. Text hit testing is bounds-based.

## Runtime Only

RuntimeGizmos2D is for runtime state display. It does not persist shapes to assets or scene files.

## URP

Game View runtime drawing requires `Shapes render pipeline setup (see Shapes documentation)` on the active URP Renderer Asset.
