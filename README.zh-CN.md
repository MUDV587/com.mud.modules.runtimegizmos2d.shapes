# MUD RuntimeGizmos2D

[English](./README.md) | **简体中文**

用于 Unity 精灵/地图编辑器的运行时 2D Gizmo/形状提示系统。仅运行时状态展示，无持久化，基于 Shapes 的薄封装渲染。

## 功能

- **形状提示** - Circle、Ellipse、Rectangle、Triangle、Sector、Line、Polygon、Polyline、Arc、Capsule、Bezier、RoundedRectangle。
- **运行时 Store** - 稳定 `GizmoId`、按类型几何存储、显式更新 API、可见性/层级/排序、Bounds，以及 best-effort `HitTest/Query`。
- **Shapes 薄封装** - 优先复用 Shapes 原生能力（`Line`、`Polyline`、`DashedLine/DashedPolyline`、`Circle`、`Bezier`、`WirePill`、）。
- **描边语义** - 屏幕像素或世界单位线宽、虚线参数（仅原生图元，见行为说明）、线帽/连接（`EndCap`、`Join`）、渲染状态（`ZTest`/`ZOffset`/`BlendMode`）。
- **Game View 渲染** - 通过 Shapes runtime drawing 渲染；URP 下需要在当前 Renderer Asset 上添加 `Shapes render pipeline setup (see Shapes documentation)`。

## 预览

### Shape Gallery

![Shape Gallery](Documentation~/docs/images/demo-shape-gallery.png)

### Sprite Hints

![Sprite Hints](Documentation~/docs/images/demo-sprite-hints.png)

### Dynamic Editing

![Dynamic Editing](Documentation~/docs/images/demo-dynamic-editing.png)

## 环境要求

- Unity **2022.3 LTS** 或更高版本。
- **Shapes**（`Shapes plugin (ShapesRuntime)`）。
- **Unity Mathematics**（`com.unity.mathematics`）。
- URP Game View 渲染需在当前 URP Renderer Asset 上添加 **Shapes render pipeline setup (see Shapes documentation)**。

## 安装

### Package Manager（Git URL）

1. 打开 **Window > Package Manager**。
2. 点击 **+**。
3. 选择 **Add package from git URL...**。
4. 输入：

```text
https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes.git#v0.1.0
```

### manifest.json

在 `Packages/manifest.json` 中添加：

```json
"com.mud.modules.runtimegizmos2d.shapes": "https://github.com/MUDV587/com.mud.modules.runtimegizmos2d.shapes.git#v0.1.0"
```

## 快速开始

在正交相机上添加 `RuntimeGizmos2DManager`：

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

## 行为说明

- **Shapes 后端**：使用 Shapes immediate-mode API。与 ALINE 版不同，本包暴露 Shapes 线条样式（`EndCap`、`Join`）、完整虚线参数、`ZTest`/`ZOffset` 与 `BlendMode`。
- **虚线支持范围**：Shapes 只对原生图元应用虚线（`Line`、`Rectangle`、`Triangle`、`Disc`/`Ring`/`Arc`/`Pie`、`RegularPolygon`）。Path 型描边（`Polyline`、`Polygon`、`Ellipse`、`Capsule`、`RoundedRectangle`）始终为实线。
- **描边空间**：`GizmoStrokeSpace.Screen` 在缩放时保持屏幕像素宽度；`GizmoStrokeSpace.World` 按相机 `PixelsPerWorldUnit` 换算。
- **HitTest/Query**：best-effort 便捷 API；线性扫描，不在渲染路径上。Text 命中为 bounds 级别。
- **无持久化**：RuntimeGizmos2D 仅用于运行时状态展示。
- **URP**：Game View 运行时绘制需要在当前 Renderer Asset 上添加 `Shapes render pipeline setup (see Shapes documentation)`。

## 示例

在 Package Manager 中导入 **RuntimeGizmos2D Shapes Demos**。示例为单个整合场景（`RuntimeGizmos2DFeatureDemo`），采用左侧功能导航、中间内容展示、右侧说明/参数面板的布局。

功能页：

- **Basic Shapes** - 内置形状类型。
- **Fill & Stroke** - 渲染模式对比。
- **Width & Space** - 屏幕/世界描边宽度。
- **Dash** - 虚线类型/空间/吸附/偏移/修饰（仅原生形状）。
- **Cap & Join** - 线端点与折线连接。
- **Render State** - ZTest、ZOffset 与 BlendMode。
- **Interaction** - HitTest、选择、拖拽。
- **Layers & Order** - MinLayer/MaxLayer 过滤、绘制顺序、可见性。
- **Store API** - 事件、Query、RemoveWhere。
- **Sprite Hints** - AddSpriteBoundsHint 与 SetVisible。
- **Culling & Stats** - 相机裁剪与诊断。

## 文档

- **设计文档**: [RuntimeGizmos2D_Design.md](./RuntimeGizmos2D_Design.md)
- **变更日志**: [CHANGELOG.md](./CHANGELOG.md)

## 许可证

MIT。见 [LICENSE](./LICENSE)。
