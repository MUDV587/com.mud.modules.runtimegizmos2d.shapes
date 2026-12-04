# 安装

## 环境要求

- Unity **2022.3 LTS** 或更高版本。
- **Shapes**（`Shapes plugin (ShapesRuntime)`）。
- **Unity Mathematics**（`com.unity.mathematics`）。
- URP Game View 渲染需在当前 URP Renderer Asset 上添加 **Shapes render pipeline setup (see Shapes documentation)**。

## Package Manager（Git URL）

1. 打开 **Window > Package Manager**。
2. 点击 **+**。
3. 选择 **Add package from git URL...**。
4. 输入：

```text
https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes.git#v0.1.0
```

## manifest.json

在 `Packages/manifest.json` 中添加：

```json
"com.mud.modules.runtimegizmos2d.shapes": "https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes.git#v0.1.0"
```
