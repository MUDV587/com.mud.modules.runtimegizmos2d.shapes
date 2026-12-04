# MUD RuntimeGizmos2D

`MUD.Modules.RuntimeGizmos2D` 是用于 Unity 精灵/地图编辑器的运行时 2D Gizmo/形状提示系统。仅运行时状态展示，无持久化，基于 Shapes 的薄封装渲染。

![Shape Gallery](../images/demo-shape-gallery.png)

## 特性

- 运行时 2D 形状提示：Circle、Ellipse、Rectangle、Triangle、Sector、Line、Polygon、Polyline、Arc、Capsule、Bezier、RoundedRectangle
- 稳定 `GizmoId` 的 Store，显式更新 API
- 屏幕像素/世界单位描边宽度、虚线支持、Shapes `automaticJoins`
- 相机裁剪与渲染诊断
- 可直接运行的示例场景

## 包信息

- **名称**: `com.mud.modules.runtimegizmos2d.shapes`
- **Unity**: 2022.3 LTS+
- **依赖**: `Shapes plugin (ShapesRuntime)`, `com.unity.mathematics`
