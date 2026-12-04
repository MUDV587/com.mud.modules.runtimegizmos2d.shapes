# MUD RuntimeGizmos2D

**English** | [简体中文](./README.zh-CN.md)

Runtime 2D gizmo/shape hint system for Unity sprite/map editors. Runtime-only, no persistence, thin Shapes-backed rendering.

## Features

- **Shape Hints** - Circle, Ellipse, Rectangle, Triangle, Sector, Line, Polygon, Polyline, Arc, Capsule, Bezier, RoundedRectangle.
- **Runtime Store** - Stable `GizmoId`, typed geometry storage, explicit update APIs, visibility/layer/order, bounds, and best-effort `HitTest/Query`.
- **Thin Shapes Wrapper** - Reuses Shapes primitives where available (`Line`, `Polyline`, `DashedLine/DashedPolyline`, `Circle`, `Bezier`, `WirePill`).
- **Stroke Semantics** - Screen-pixel or world-unit stroke width, dash support, and Shapes `automaticJoins` (`DisableAutomaticJoins`).
- **Game View Rendering** - Renders through Shapes runtime drawing; URP requires `Shapes render pipeline setup (see Shapes documentation)`.

## Preview

### Shape Gallery

![Shape Gallery](Documentation~/docs/images/demo-shape-gallery.png)

### Sprite Hints

![Sprite Hints](Documentation~/docs/images/demo-sprite-hints.png)

### Dynamic Editing

![Dynamic Editing](Documentation~/docs/images/demo-dynamic-editing.png)

## Requirements

- Unity **2022.3 LTS** or newer.
- **Shapes** (`com.arongranberg.shapes`).
- **Unity Mathematics** (`com.unity.mathematics`).
- For URP Game View rendering, add **Shapes render pipeline setup (see Shapes documentation)** to the active URP Renderer Asset.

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
using MUD.Modules.RuntimeGizmos2D;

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

- **Thin wrapper**: Shapes native capabilities are reused first. Shapes has no line cap/join style enums; this package exposes `GizmoStyle.DisableAutomaticJoins` only.
- **Stroke space**: `GizmoStrokeSpace.Screen` keeps constant screen-pixel width when zooming. `GizmoStrokeSpace.World` is converted using camera `PixelsPerWorldUnit`.
- **HitTest/Query**: Best-effort convenience APIs; linear scan, not on the render path.
- **No persistence**: RuntimeGizmos2D is runtime-only state display.
- **URP**: Game View runtime drawing requires `Shapes render pipeline setup (see Shapes documentation)` on the active Renderer Asset.

## Samples

Import **RuntimeGizmos2D Shapes Demos** from Package Manager. It contains a single consolidated scene (`RuntimeGizmos2DFeatureDemo`) with left feature navigation, center content, and right description/parameter panel.

Feature pages:

- **Quick Start** - Minimal manager/store/style setup.
- **Shape Gallery** - Built-in shape types, fill/stroke, dashed stroke, rotation.
- **Sprite Hints** - Sprite bounds hints, selection, show/hide/rebuild.
- **Dynamic Editing** - Drag/edit, layer visibility, camera culling, delete/reset, `HitTest`.

## Documentation

- **Design doc**: [RuntimeGizmos2D_Design.md](./RuntimeGizmos2D_Design.md)
- **Changelog**: [CHANGELOG.md](./CHANGELOG.md)

## License

MIT. See [LICENSE](./LICENSE).
