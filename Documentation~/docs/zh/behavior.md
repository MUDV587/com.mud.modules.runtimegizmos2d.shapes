# 行为说明

## Shapes 后端

RuntimeGizmos2D.Shapes 使用 Shapes immediate-mode API（`Draw.Command` + `Draw.*`），并暴露 Shapes 原生的线条样式能力。

## 样式能力

- **EndCap**：`None`、`Square`、`Round`
- **Join**：`Simple`、`Miter`、`Round`、`Bevel`
- **Dash**：`DashLength`、`DashGap`、`DashOffset`（单位跟随 `StrokeSpace`）
- **StrokeSpace**：`Screen` 或 `World`

## 线宽空间

- `GizmoStrokeSpace.Screen`：线宽使用屏幕像素。
- `GizmoStrokeSpace.World`：线宽使用世界单位。

## HitTest/Query

`HitTest` 和 `Query` 是 best-effort 便捷 API：按需线性扫描，不在渲染路径上。

## 仅运行时

RuntimeGizmos2D.Shapes 用于运行时状态展示，不会将形状持久化到资产或场景文件。

## 渲染管线

请按 Shapes 文档为你的项目配置渲染管线（BiRP/URP/HDRP）。
