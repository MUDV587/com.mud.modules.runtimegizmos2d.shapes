# Quick Start

## Add the Manager

1. Add `RuntimeGizmos2DManager` to an orthographic camera.
2. Create shapes through `GizmoStore`.
3. Enter Play Mode - the manager renders automatically in `Update`.

## Example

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

## Screen Pick

```csharp
GizmoId id = gizmos.HitTestScreen(Input.mousePosition);
if (id.IsValid)
{
    gizmos.Store.SetStrokeColor(id, new Color32(255, 200, 80, 255));
}
```
