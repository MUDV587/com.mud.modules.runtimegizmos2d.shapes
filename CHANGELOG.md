# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-12-04

### Added

- Initial release of `MUD.Modules.RuntimeGizmos2D.Shapes`.
- Independent Shapes-backed implementation mirroring `MUD.Modules.RuntimeGizmos2D.Aline` structure and core API.
- `GizmoStore` runtime-only shape store with stable `GizmoId`, typed geometry storage, bounds, visibility/layer/order, and best-effort `HitTest/Query`.
- Shape types: Circle, Ellipse, Rectangle, Triangle, Sector, Line, Polygon, Polyline, Arc, Capsule, Bezier, RoundedRectangle.
- `GizmoStyle` with Fill/Stroke/FillAndStroke, Screen/World stroke space, EndCap/Join, and dash support including `DashOffset`.
- `ShapesGizmoRenderer` immediate-mode Shapes renderer with screen/world stroke handling, view culling, draw-order sorting, and render diagnostics.
- `RuntimeGizmos2DManager` MonoBehaviour for runtime integration, camera culling, and screen hit testing.
- `RuntimeGizmos2D Shapes Demos` sample scaffold.
