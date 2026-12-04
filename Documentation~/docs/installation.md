# Installation

## Requirements

- Unity **2022.3 LTS** or newer.
- **Shapes** plugin installed in the project (provides `ShapesRuntime` asmdef).
- **Unity Mathematics** (`com.unity.mathematics`).
- Follow the Shapes documentation for render pipeline setup in your project.

## Package Manager (Git URL)

1. Open **Window > Package Manager**.
2. Click **+**.
3. Choose **Add package from git URL...**.
4. Enter:

```text
https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes.git#v0.1.0
```

## manifest.json

Add this entry to `Packages/manifest.json`:

```json
"com.mud.modules.runtimegizmos2d.shapes": "https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes.git#v0.1.0"
```
