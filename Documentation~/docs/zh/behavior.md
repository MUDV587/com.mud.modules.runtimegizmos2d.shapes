# 行为说明

## Shapes 后端

RuntimeGizmos2D.Shapes 使用 Shapes immediate-mode API（`Draw.Command` + `Draw.*`），并暴露 Shapes 原生的线条样式能力。

## 样式能力

- **EndCap**：`None`、`Square`、`Round`
- **Join**：`Simple`、`Miter`、`Round`、`Bevel`
- **Dash**：`DashType` (Basic/Angled/Rounded/Chevron)、`DashSpace` (FixedCount/Relative/Meters)、`DashSnapping` (Off/Tiling/EndToEnd)、`DashLength`/`DashGap`/`DashOffset`、`DashShapeModifier`。
- **Dash 支持范围**：Shapes 只对原生图元应用虚线：`Line`、`Rectangle`、`Triangle`、`Disc`/`Ring`/`Arc`/`Pie`（Circle、Arc、Sector、Ring）和 `RegularPolygon`。Path 型描边（`Polyline`、`Polygon`、`Ellipse`、`Capsule`、`RoundedRectangle`）始终为实线 —— Shapes 的 shader 拿不到虚线参数。
- **Render state**：`ZTest` (`CompareFunction`)、`ZOffsetFactor`/`ZOffsetUnits`、`BlendMode` (`ShapesBlendMode`)。默认值与 Shapes 一致：`LessEqual`、`0/0`、`Transparent`。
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
