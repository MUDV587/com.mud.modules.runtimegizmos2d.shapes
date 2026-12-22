# MUD RuntimeGizmos2D

**English** | [简体中文](./README.zh-CN.md)

Runtime 2D gizmo/shape hint system for Unity sprite/map editors. Runtime-only, no persistence, thin Shapes-backed rendering.

## Features

- **Shape Hints** - Circle, Ellipse, Rectangle, Triangle, Sector, Line, Polygon, Polyline, Arc, Capsule, Bezier, RoundedRectangle, Ring, RegularPolygon.
- **Runtime Store** - Stable `GizmoId`, typed geometry storage, explicit update APIs, visibility/layer/order, bounds, and best-effort `HitTest/Query`.
- **Thin Shapes Wrapper** - Uses Shapes immediate-mode drawing primitives where available (`Line`, `Polyline`, `Disc/Ring`, `Arc/Pie`, `Rectangle`, `Triangle`, `Polygon`).
- **Stroke Semantics** - Screen-pixel or world-unit stroke width, Shapes dash support on native primitives (see Behavior Notes), and line cap/join styles (`EndCap`, `Join`).
- **Game View Rendering** - Renders through Shapes immediate-mode commands; follow Shapes' render pipeline setup for your project.

## Preview

### Shape Gallery

![Shape Gallery](Documentation~/docs/images/demo-shape-gallery.png)

### Sprite Hints

![Sprite Hints](Documentation~/docs/images/demo-sprite-hints.png)

### Dynamic Editing

![Dynamic Editing](Documentation~/docs/images/demo-dynamic-editing.png)

## Requirements

- Unity **2022.3 LTS** or newer.
- **Shapes** plugin installed in the project (provides `ShapesRuntime` asmdef).
- **Unity Mathematics** (`com.unity.mathematics`).
- Follow the Shapes documentation for render pipeline setup in your project.

## Installation

### Package Manager (Git URL)

1. Open **Window > Package Manager**.
2. Click **+**.
3. Choose **Add package from git URL...**.
4. Enter:

```text
https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes.git#v0.1.0
```

### manifest.json

Add this entry to `Packages/manifest.json`:

```json
"com.mud.modules.runtimegizmos2d.shapes": "https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes.git#v0.1.0"
```

## Quick Start

Add `RuntimeGizmos2DManager` to an orthographic camera:

```csharp
using Unity.Mathematics;
using UnityEngine;
using MUD.Modules.RuntimeGizmos2D.Shapes;

public sealed class RuntimeGizmos2DExample : MonoBehaviour
{
    [SerializeField] RuntimeGizmos2DManager gizmos;

    void Awake()
    {
        if (gizmos == null) gizmos = GetComponent<RuntimeGizmos2DManager>();

        var store = gizmos.Store;
        store.CreateRectangle(
            new Rectangle { Center = new float2(0f, 0f), Size = new float2(2f, 1f), Rotation = 0f },
            GizmoStyle.Stroke(new Color32(74, 132, 96, 255), 2f, GizmoStrokeSpace.Screen));

        store.CreateCircle(
            new Circle { Center = new float2(3f, 0f), Radius = 0.75f },
            GizmoStyle.FillAndStroke(new Color32(168, 213, 186, 120), new Color32(74, 132, 96, 255), 2f));
    }
}
```

## Behavior Notes

- **Shapes-backed**: Uses Shapes immediate-mode APIs. Unlike the ALINE variant, this package exposes Shapes line styles (`EndCap`, `Join`), full dash parameters, `ZTest`/`ZOffset`, and `BlendMode`.
- **Dash support**: Shapes applies dashes only to native primitives (`Line`, `Rectangle`, `Triangle`, `Disc`/`Ring`/`Arc`/`Pie`, `RegularPolygon`). Path-based strokes (`Polyline`, `Polygon`, `Ellipse`, `Capsule`, `RoundedRectangle`) are drawn solid.
- **Stroke space**: `GizmoStrokeSpace.Screen` keeps constant screen-pixel width when zooming. `GizmoStrokeSpace.World` uses world-unit thickness.
- **HitTest/Query**: Best-effort convenience APIs; linear scan, not on the render path.
- **No persistence**: RuntimeGizmos2D.Shapes is runtime-only state display.

## Samples

Import **RuntimeGizmos2D Shapes Demos** from Package Manager. It contains a single consolidated scene (`RuntimeGizmos2DFeatureDemo`) with left feature navigation, center content, and right description/parameter panel.

Feature pages:

- **Basic Shapes** - Built-in shape types.
- **Fill & Stroke** - Render mode comparison.
- **Width & Space** - Screen/world stroke width.
- **Dash** - Dash type/space/snapping/offset/modifier (native shapes only).
- **Cap & Join** - Line end caps and polyline joins.
- **Render State** - ZTest, ZOffset and BlendMode.
- **Interaction** - HitTest, selection, drag.
- **Layers & Order** - MinLayer/MaxLayer filter, draw order, visibility.
- **Store API** - Events, Query, RemoveWhere.
- **Sprite Hints** - AddSpriteBoundsHint and SetVisible.
- **Culling & Stats** - Camera culling and diagnostics.

## Documentation

- **Design doc**: [RuntimeGizmos2D_Design.md](./RuntimeGizmos2D_Design.md)
- **Changelog**: [CHANGELOG.md](./CHANGELOG.md)

## License

MIT. See [LICENSE](./LICENSE).
