# RuntimeGizmos2D Shapes Demos

## Import & Play

1. Open **Package Manager** > `MUD.Modules.RuntimeGizmos2D` > **Samples** > import **RuntimeGizmos2D Shapes Demos**.
2. Open `RuntimeGizmos2DFeatureDemo.unity`.
3. Enter Play Mode.

## Scene

| Scene | Description |
|-------|-------------|
| `RuntimeGizmos2DFeatureDemo` | Single consolidated demo with left feature navigation, center content, and right description/parameter panel. |

## Feature Pages

### Quick Start
- Minimal manager/store/style setup.
- Shows basic shapes and runtime rendering.

### Shape Gallery
- All built-in shape types.
- Fill/Stroke/FillAndStroke, Screen/World stroke space, width presets.
- Dash length/gap controls and Shapes automatic joins toggle.
- Rotation, rounded/bezier examples.

### Sprite Hints
- Primary use case: runtime sprite bounds hints.
- Select via `HitTestScreen`, highlight selected hint.
- Toggle visibility, rebuild hints.

### Dynamic Editing
- Drag shapes with `HitTest`; Delete selected, Reset scene.
- Layer visibility, SetLayer, Order, RemoveWhere.
- Camera culling/padding/camera, DrawOnUpdate.
- Bounds Query, render diagnostics, Created/Removed/Changed event counts.
- Runtime style edits: stroke/fill color, stroke width, SetDash/ClearDash.
- Locked/Static flags (data flags, not enforced by renderer).

## Controls

- **MMB drag**: pan camera
- **Mouse wheel**: zoom
- **R**: reset camera
- Use the right panel for page-specific parameters.

## Notes

- Demos use old Input Manager APIs (`Input.mousePosition`, `Input.GetMouseButtonDown`, `Input.GetKeyDown`). If the project uses only New Input System, replace input calls.
- Scripts auto-configure required components at runtime for easy "import and play".
- RuntimeGizmos2D is runtime-only state display; nothing is persisted.
- In URP, ensure the active Renderer Asset includes `Shapes render pipeline setup (see Shapes documentation)`.
- Thin Shapes wrapper: stroke join/cap styles are limited to Shapes `automaticJoins` (`GizmoStyle.DisableAutomaticJoins`); HitTest/Query are best-effort convenience APIs.
