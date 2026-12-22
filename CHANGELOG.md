# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.0] - 2026-12-22

### Added

- `RuntimeGizmos2DManager.MinLayer` / `MaxLayer` layer filtering.
- Demo pages: Layers & Order, Store API (events/`Query`/`RemoveWhere`), Sprite Hints; `ZOffset` control on Render State.
- Regression tests for mixed-type removal, RegularPolygon hit testing, vertex-pool reclaim and selection-overlay sync.

### Fixed

- `ShapesGizmoRenderer` reused one `PolylinePath`/`PolygonPath` per frame. Shapes renders path meshes at the end of the frame, so every earlier draw rendered the last mesh (a selected polygon overlay made other polyline strokes vanish). Paths are now pooled per draw call.
- `Ring` fill thickness was interpreted in `ThicknessSpace` (pixels for Screen-space strokes) instead of world units.
- `Triangle` stroke now uses native `TriangleBorder`.
- `DashSpace.Meters` is no longer rescaled by pixels-per-world-unit.
- Orthographic camera culling bounds now respect camera rotation.
- Vertex-pool rebuild is deferred during `RemoveWhere` (was O(n^2) for bulk removal).

### Changed

- Demo UI is scene-first: the hierarchy is authored in a prefab and the controller binds serialized references once, updating them in place.
- Removed unused `GizmoFlags.Locked`/`Static`, `GizmoStore.SetLocked`/`SetStatic`, `GizmoRecord.IsLocked`/`IsStatic`, `GizmoStore.PathVertices` and `GetPathVertex`.

## [0.1.0] - 2026-12-04

### Added

- Initial release of `MUD.Modules.RuntimeGizmos2D.Shapes`.
- Independent Shapes-backed implementation mirroring `MUD.Modules.RuntimeGizmos2D.Aline` structure and core API.
- `GizmoStore` runtime-only shape store with stable `GizmoId`, typed geometry storage, bounds, visibility/layer/order, and best-effort `HitTest/Query`.
- Shape types: Circle, Ellipse, Rectangle, Triangle, Sector, Line, Polygon, Polyline, Arc, Capsule, Bezier, RoundedRectangle, Ring, RegularPolygon.
- `GizmoStyle` with Fill/Stroke/FillAndStroke, Screen/World stroke space, EndCap/Join, full dash support (`DashType/Space/Snapping/Offset/ShapeModifier`), `ZTest`, `ZOffsetFactor/Units`, and `BlendMode`.
- `ShapesGizmoRenderer` immediate-mode Shapes renderer with screen/world stroke handling, view culling, draw-order sorting, and render diagnostics.
- `RuntimeGizmos2DManager` MonoBehaviour for runtime integration, camera culling, and screen hit testing.
- `RuntimeGizmos2D Shapes Demos` sample scaffold.
