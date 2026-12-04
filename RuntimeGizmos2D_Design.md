# RuntimeGizmos2D 设计文档

## 1. 定位与原则

**RuntimeGizmos2D** 是 2D 地图编辑器中的 **Sprite 基础形状提示/运行时状态展示** 系统。它借用 Gizmos 的“临时辅助显示”语义，但实现为运行时数据驱动绘制，而不是 Unity Editor `OnDrawGizmos`。

### 1.1 目标
- 运行时创建、修改、删除 2D 形状（Circle/Ellipse/Rectangle/Triangle/Sector/Line/Polygon/Polyline/Arc/Capsule/Bezier/RoundedRectangle）。
- 稳定 ID、按类型存储、显式修改 API、支持可见性/层级/排序。
- 以 **Shapes** 为渲染后端，做薄封装；Shapes 有原生能力时优先复用。
- 支持 Game View 运行时显示（URP 下需 `Shapes render pipeline setup (see Shapes documentation)`）。

### 1.2 非目标
- 不做持久化/序列化（当前版本）。
- 不做完整编辑器 Gizmo 交互框架（旋转/缩放手柄等）。
- 不自造 Shapes 已有的绘制轮子；Shapes 不支持的样式仅做薄封装或明确降级。

### 1.3 关键原则
- **薄封装 Shapes**：线宽、虚线、圆弧、贝塞尔、胶囊轮廓、箭头、文本等优先走 Shapes 原生 API。
- **显式修改**：禁止直接修改返回的内部数据后期望系统感知；必须通过 `GizmoStore` API。
- **稳定 ID**：`GizmoId` 单调递增，不复用；删除后旧 ID 失效。
- **运行时无分配热点**：渲染路径复用缓冲区，避免每帧 LINQ/临时容器。

## 2. 架构

```text
RuntimeGizmos2DManager (MonoBehaviour)
  ├─ GizmoStore          数据/ID/Bounds/命中测试(按需)
  └─ ShapesGizmoRenderer  Shapes 薄渲染适配
```

- `GizmoStore`：创建/删除/修改形状、样式、层级、顺序、可见性、Bounds、按需 HitTest/Query。
- `ShapesGizmoRenderer`：遍历可见记录，按 `Order` 排序，调用 Shapes 绘制；暴露 `LastDrawn/Culled/TotalCount`。
- `RuntimeGizmos2DManager`：Update 驱动渲染、相机裁剪、屏幕拾取辅助。

## 3. 坐标与单位

- 几何使用 `Unity.Mathematics.float2`，XY 平面，Z=0。
- 角度使用弧度，逆时针为正。
- 线宽单位由 `GizmoStrokeSpace` 定义：
  - `Screen`：像素。渲染时直接传给 Shapes `PushLineWidth`，缩放时保持屏幕像素宽度。
  - `World`：世界单位。渲染时乘以 `PixelsPerWorldUnit` 转为像素传给 Shapes。

## 4. 数据模型

### 4.1 形状类型
`Circle, Ellipse, Rectangle, Triangle, Sector, Line, Polygon, Polyline, Arc, Capsule, Bezier, RoundedRectangle`

### 4.2 样式

```csharp
public struct GizmoStyle
{
    public GizmoRenderMode RenderMode; // Fill | Stroke | FillAndStroke
    public Color32 FillColor;
    public Color32 StrokeColor;
    public float StrokeWidth;
    public GizmoStrokeSpace StrokeSpace; // Screen | World
    public bool DisableAutomaticJoins;  // 默认 false = 启用 Shapes 自动连接；true = 禁用
    public float DashLength;             // <=0 关闭虚线
    public float DashGap;             // 单位跟随 StrokeSpace
}
```

说明：
- **Join/Cap**：Shapes 仅暴露 `automaticJoins`，不提供 cap/join 样式枚举。v0.1.0 采用薄封装策略，不自绘端帽/拐角几何；旧 `GizmoLineJoin/GizmoLineCap` 已移除。
- **虚线**：使用 Shapes `DashedLine/DashedPolyline`。Dash/Gap 按 `StrokeSpace` 换算后传入。

### 4.3 几何结构
每个形状一个 struct，存放在 `GizmoStore` 按类型列表中；Polygon/Polyline 顶点存放在共享 `List<float2>` 顶点池，通过 `VertexRange` 引用。

## 5. GizmoStore

核心职责：
- 稳定 ID 分配与映射：`Dictionary<ulong, GizmoLocation>`。
- 记录列表：`List<GizmoRecord>`，记录包含 `Id/Type/DataIndex/Style/LayerId/Order/Flags/Bounds`。
- 按类型几何列表 + recordIndex 并行数组，删除使用 swap-back。
- 共享顶点池：Polygon/Polyline。

主要 API：
- Create：`CreateCircle/.../CreateRoundedRectangle`
- Update：`SetCircle/.../SetRoundedRectangle`, `SetPolygonVertices/SetPolylineVertices`
- Style/State：`SetStyle/SetVisible/SetLayer/SetOrder/SetStrokeWidth/SetStrokeColor/SetFillColor/SetDash/ClearDash`
- Query：`TryGetRecord/TryGet*`, `HitTest(point, pixelsPerWorldUnit, filter)`, `Query(bounds, results, filter)`
- Batch：`RemoveWhere`, `Clear`

HitTest/Query 为**按需 convenience API**，当前线性扫描记录；不在渲染路径上，不影响默认渲染性能。后续如有大量对象高频拾取需求，再引入空间索引。

## 6. 渲染

### 6.1 渲染流程
1. `RuntimeGizmos2DManager.Render()` 构造 `GizmoRenderContext`（相机裁剪、PixelsPerWorldUnit）。
2. `ShapesGizmoRenderer.Draw()` 过滤 Visible/Layer/ViewBounds，按 `Order` 稳定排序。
3. 对每条记录设置线宽（`PushLineWidth`），按形状调用 Shapes 或薄组合绘制。

### 6.2 Shapes 复用策略

| 形状/能力 | 策略 |
|---|---|
| Circle stroke/fill | `xy.Circle` / `xy.SolidCircle` |
| Arc stroke | `xy.Circle(center,r,start,end)`；虚线时采样点 + `DashedPolyline` |
| Line | `xy.Line` / `xy.DashedLine` |
| Polyline/Polygon stroke | `xy.Polyline` / `DashedPolyline` |
| Bezier | `ingame.Bezier`；虚线时采样点 + `DashedPolyline` |
| Capsule stroke | `xy.WirePill`；虚线时采样点 + `DashedPolyline` |
| Fill（Triangle/Rect/Sector/Capsule/RoundedRect/Polygon/Ellipse） | Shapes `SolidTriangle/SolidCircle` + 最小三角化/扇形组合 |

### 6.3 线宽与虚线
- 线宽：统一通过 `ResolveStrokeWidth` 转为 Shapes 像素线宽。
- 虚线：`ResolveDashValue` 按 `StrokeSpace` 换算；Shapes 原生虚线 API 负责绘制。

### 6.4 诊断
`ShapesGizmoRenderer` / `RuntimeGizmos2DManager` 暴露：
- `LastTotalCount`
- `LastDrawnCount`
- `LastCulledCount`

## 7. 已知限制

- **Join/Cap**：受 Shapes 限制，仅 `automaticJoins`（`DisableAutomaticJoins`，默认启用）；无 Round/Square cap、无 Miter/Bevel/Round join 枚举语义。
- **命中测试**：best-effort，按需线性扫描。
- **空间索引**：当前未实现；如后续出现大量对象高频 Query/HitTest，可加 Uniform Grid/Quadtree 等索引。
- **复杂填充**：Polygon 依赖 `PolygonTriangulator`；自交多边形需调用方保证或后续增强。

## 8. 验证建议

- `uloop compile` 编译通过。
- Samples 冒烟：ShapeGallery/DynamicEditing/SpriteHints/QuickStart。
- 缩放相机验证 Screen-space 线宽不随缩放变化；World-space 线宽随世界单位变化。
- URP 下确认 Renderer Asset 已添加 `Shapes render pipeline setup (see Shapes documentation)`。
