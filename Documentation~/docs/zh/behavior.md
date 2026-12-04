# 行为说明

## Shapes 薄封装

RuntimeGizmos2D 优先复用 Shapes 原生能力。Shapes 不提供 line cap/join 样式枚举；本包仅暴露 `GizmoStyle.DisableAutomaticJoins`（默认 `false`，即启用自动连接）。

## 描边空间

- `GizmoStrokeSpace.Screen`：线宽以屏幕像素传给 Shapes，缩放时视觉宽度保持不变。
- `GizmoStrokeSpace.World`：线宽按相机 `PixelsPerWorldUnit` 换算为像素。

## HitTest/Query

`HitTest` 和 `Query` 是 best-effort 便捷 API。它们进行线性扫描，不在渲染路径上。Text 命中为 bounds 级别。

## 仅运行时

RuntimeGizmos2D 用于运行时状态展示，不会将形状持久化到资产或场景文件。

## URP

Game View 运行时绘制需要在当前 URP Renderer Asset 上添加 `Shapes render pipeline setup (see Shapes documentation)`。
