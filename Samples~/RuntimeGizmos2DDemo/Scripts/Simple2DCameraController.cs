using UnityEngine;

namespace MUD.Modules.RuntimeGizmos2D.Shapes.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class Simple2DCameraController : MonoBehaviour
    {
        [SerializeField] float panSpeed = 1f;
        [SerializeField] float zoomSpeed = 5f;
        [SerializeField] float minSize = 1f;
        [SerializeField] float maxSize = 100f;

        Camera _cam;
        Vector3 _lastMouse;
        Vector3 _initialPos;
        float _initialSize;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _initialPos = transform.position;
            _initialSize = _cam.orthographicSize;
        }

        void Update()
        {
            if (_cam == null) return;

            if (Input.GetMouseButtonDown(2))
                _lastMouse = Input.mousePosition;

            if (Input.GetMouseButton(2))
            {
                var delta = Input.mousePosition - _lastMouse;
                float worldPerPixel = (_cam.orthographicSize * 2f) / Mathf.Max(1f, Screen.height);
                var move = new Vector3(-delta.x * worldPerPixel * panSpeed, -delta.y * worldPerPixel * panSpeed, 0f);
                transform.position += move;
                _lastMouse = Input.mousePosition;
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.001f)
            {
                float size = _cam.orthographicSize * (1f - scroll * zoomSpeed * 0.02f);
                _cam.orthographicSize = Mathf.Clamp(size, minSize, maxSize);
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                transform.position = _initialPos;
                _cam.orthographicSize = _initialSize;
            }
        }
    }
}
