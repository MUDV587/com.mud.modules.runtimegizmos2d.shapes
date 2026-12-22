# MUD RuntimeGizmos2D

`MUD.Modules.RuntimeGizmos2D.Shapes` is a runtime 2D gizmo/shape hint system for Unity sprite/map editors. It is runtime-only (no persistence) and uses a thin Shapes-backed renderer.

![Shape Gallery](images/demo-shape-gallery.png)

## Highlights

- Runtime 2D shape hints: Circle, Ellipse, Rectangle, Triangle, Sector, Line, Polygon, Polyline, Arc, Capsule, Bezier, RoundedRectangle, Ring, RegularPolygon
- Stable `GizmoId` store with explicit update APIs
- Screen-pixel or world-unit stroke width, full Shapes dash support (`Type/Space/Snapping/Offset/Modifier`)
- Line cap/join styles (`EndCap`, `Join`)
- Camera culling and render diagnostics
- Playable demo scenes

## Package

- **Name**: `com.mud.modules.runtimegizmos2d.shapes`
- **Unity**: 2022.3 LTS+
- **Dependencies**: Shapes plugin (`ShapesRuntime`), `com.unity.mathematics`
