# Installation

## Requirements

- Unity **2022.3 LTS** or newer.
- **Shapes** (`com.arongranberg.shapes`).
- **Unity Mathematics** (`com.unity.mathematics`).
- For URP Game View rendering, add **Shapes render pipeline setup (see Shapes documentation)** to the active URP Renderer Asset.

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
