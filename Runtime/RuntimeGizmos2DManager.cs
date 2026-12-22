using System;
using Shapes;
using Unity.Mathematics;
using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D.Shapes
{
    /// <summary>
    /// Runtime component that owns a GizmoStore and renders it with Shapes every frame.
    /// Intended for runtime map-editor sprite shape hints (no persistence).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("MUD/RuntimeGizmos2D/RuntimeGizmos2D Manager (Shapes)")]
    public sealed class RuntimeGizmos2DManager : MonoBehaviour
    {
        [SerializeField] bool _drawOnUpdate = true;
        [SerializeField] bool _useCameraCulling = false;
        [SerializeField] Camera _cullingCamera;
        [SerializeField] float _cullingPadding = 1f;

        readonly GizmoStore _store = new GizmoStore();
        readonly ShapesGizmoRenderer _renderer = new ShapesGizmoRenderer();

        public GizmoStore Store => _store;
        public IGizmoRenderer Renderer => _renderer;
        public int LastDrawnCount => _renderer.LastDrawnCount;
        public int LastCulledCount => _renderer.LastCulledCount;
        public int LastTotalCount => _renderer.LastTotalCount;
        public bool DrawOnUpdate { get => _drawOnUpdate; set => _drawOnUpdate = value; }
        public bool UseCameraCulling { get => _useCameraCulling; set => _useCameraCulling = value; }
        public Camera CullingCamera { get => _cullingCamera; set => _cullingCamera = value; }
        public float CullingPadding { get => _cullingPadding; set => _cullingPadding = value; }
        /// <summary>Inclusive layer filter passed to the renderer. Defaults show every layer.</summary>
        public int MinLayer { get; set; } = int.MinValue;
        public int MaxLayer { get; set; } = int.MaxValue;

        void Reset()
        {
            _cullingCamera = Camera.main;
        }

        void OnDestroy()
        {
            _renderer.Dispose();
        }

        void Update()
        {
            if (_drawOnUpdate)
                Render();
        }

        public void Render()
        {
            var ctx = GizmoRenderContext.All;
            ctx.MinLayer = MinLayer;
            ctx.MaxLayer = MaxLayer;
            var cam = _cullingCamera != null ? _cullingCamera : Camera.main;
            if (cam != null)
            {
                ctx.PixelsPerWorldUnit = GetPixelsPerWorldUnit(cam);
                if (_useCameraCulling && TryGetCameraBounds(cam, _cullingPadding, out var bounds))
                {
                    ctx.UseViewCulling = true;
                    ctx.ViewBounds = bounds;
                }
            }

            // Shapes immediate-mode drawing must run inside Draw.Command(camera); fall back to Camera.main, else no-op.
            var commandCam = cam != null ? cam : Camera.main;
            if (commandCam == null) return;
            using (Draw.Command(commandCam))
                _renderer.Draw(_store, in ctx);
        }

        static float GetPixelsPerWorldUnit(Camera cam)
        {
            if (cam == null) return 0f;
            if (cam.orthographic)
                return Screen.height / (cam.orthographicSize * 2f);
            // Perspective approximation at camera distance to Z=0 plane along camera forward.
            var plane = new Plane(Vector3.forward, Vector3.zero);
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            float distance = 10f;
            if (plane.Raycast(ray, out float enter)) distance = math.max(0.01f, enter);
            float frustumHeight = 2f * distance * math.tan(cam.fieldOfView * 0.5f * math.PI / 180f);
            return frustumHeight > 0.0001f ? Screen.height / frustumHeight : 0f;
        }

        public void Clear() => _store.Clear();

        /// <summary>
        /// Creates a simple sprite-bounds hint rectangle.
        /// </summary>
        public GizmoId AddSpriteBoundsHint(Bounds bounds, Color color, float strokeWidth = 1f, int layerId = 0)
        {
            var center = new float2(bounds.center.x, bounds.center.y);
            var size = new float2(bounds.size.x, bounds.size.y);
            return _store.CreateRectangle(new Rectangle { Center = center, Size = size, Rotation = 0f },
                GizmoStyle.Stroke((Color32)color, strokeWidth), layerId);
        }

        public GizmoId AddSpriteBoundsHint(SpriteRenderer spriteRenderer, Color color, float strokeWidth = 1f, int layerId = 0)
        {
            if (spriteRenderer == null) return GizmoId.None;
            return AddSpriteBoundsHint(spriteRenderer.bounds, color, strokeWidth, layerId);
        }

        public GizmoId HitTestScreen(Vector2 screenPos, Camera cam = null)
        {
            cam = cam != null ? cam : (_cullingCamera != null ? _cullingCamera : Camera.main);
            if (cam == null) return GizmoId.None;
            var ray = cam.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
            var plane = new Plane(Vector3.forward, Vector3.zero);
            if (!plane.Raycast(ray, out float enter)) return GizmoId.None;
            var world = ray.GetPoint(enter);
            float ppwu = GetPixelsPerWorldUnit(cam);
            return _store.HitTest(new float2(world.x, world.y), ppwu);
        }

        static bool TryGetCameraBounds(Camera cam, float padding, out Bounds2D bounds)
        {
            // Intersect the camera frustum with the Z=0 plane. Works for orthographic and perspective
            // cameras, including a rotated camera (the old ortho shortcut assumed axis-aligned view).
            var plane = new Plane(Vector3.forward, Vector3.zero);
            Span<float2> pts = stackalloc float2[4];
            int count = 0;
            TryAddRay(plane, cam.ViewportPointToRay(new Vector3(0, 0, 0)), pts, ref count);
            TryAddRay(plane, cam.ViewportPointToRay(new Vector3(1, 0, 0)), pts, ref count);
            TryAddRay(plane, cam.ViewportPointToRay(new Vector3(0, 1, 0)), pts, ref count);
            TryAddRay(plane, cam.ViewportPointToRay(new Vector3(1, 1, 0)), pts, ref count);
            if (count == 0)
            {
                bounds = default;
                return false;
            }
            var b = Bounds2D.Empty;
            for (int i = 0; i < count; i++) b.Encapsulate(pts[i]);
            bounds = b.Expanded(padding);
            return true;
        }

        static void TryAddRay(Plane plane, Ray ray, Span<float2> pts, ref int count)
        {
            if (plane.Raycast(ray, out float enter))
            {
                var p = ray.GetPoint(enter);
                pts[count++] = new float2(p.x, p.y);
            }
        }
    }
}
