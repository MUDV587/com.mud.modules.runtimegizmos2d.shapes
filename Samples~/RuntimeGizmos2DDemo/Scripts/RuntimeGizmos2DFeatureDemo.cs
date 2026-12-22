using System;
using System.Collections.Generic;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MUD.Modules.RuntimeGizmos2D.Shapes.Samples
{
    /// <summary>
    /// Scene-first RuntimeGizmos2D (Shapes backend) feature demo. All UI is scene/prefab authored;
    /// this controller binds serialized references once and mutates them in place.
    /// No runtime UI creation, no GetComponent/Find/AddComponent, no TMP_Settings/Resources fallback.
    /// See sample-authoring-guide.md.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RuntimeGizmos2DFeatureDemo : MonoBehaviour
    {
        [Serializable]
        public struct DemoPage { public string id; public string title; [TextArea(3, 8)] public string description; }

        /// <summary>Scene-authored button group: selected state mutates existing Image/TMP colors in place.</summary>
        [Serializable]
        public struct ButtonGroup
        {
            public Button[] buttons;
            public Image[] backgrounds;
            public TMP_Text[] labels;

            public void Apply(int selected)
            {
                if (buttons == null) return;
                for (int i = 0; i < buttons.Length; i++)
                {
                    bool on = i == selected;
                    if (backgrounds != null && i < backgrounds.Length && backgrounds[i] != null) backgrounds[i].color = on ? Grass9 : Slate3;
                    if (labels != null && i < labels.Length && labels[i] != null) labels[i].color = on ? White : Slate12;
                }
            }
        }

        // Radix Slate + Grass
        public static readonly Color Slate1 = new Color(0.984f, 0.988f, 0.992f, 1f);
        public static readonly Color Slate2 = new Color(0.973f, 0.976f, 0.980f, 1f);
        public static readonly Color Slate3 = new Color(0.945f, 0.953f, 0.961f, 1f);
        public static readonly Color Slate4 = new Color(0.925f, 0.933f, 0.941f, 1f);
        public static readonly Color Slate6 = new Color(0.875f, 0.890f, 0.902f, 1f);
        public static readonly Color Slate11 = new Color(0.408f, 0.439f, 0.463f, 1f);
        public static readonly Color Slate12 = new Color(0.067f, 0.094f, 0.110f, 1f);
        public static readonly Color Grass9 = new Color(0.275f, 0.655f, 0.345f, 1f);
        public static readonly Color Grass11 = new Color(0.165f, 0.494f, 0.231f, 1f);
        public static readonly Color White = Color.white;

        /// <summary>Page definitions. Nav order must match this array; the demo builder generates both from it.</summary>
        public static readonly DemoPage[] Pages =
        {
            new DemoPage { id = "basic", title = "Basic Shapes", description = "All built-in shapes with default style.\n\nOne page, one purpose: recognize shape types." },
            new DemoPage { id = "fillstroke", title = "Fill & Stroke", description = "Same shapes, different render modes.\n\nCompare Fill / Stroke / FillAndStroke." },
            new DemoPage { id = "widthspace", title = "Width & Space", description = "Stroke width in Screen pixels or World units.\n\nZoom camera to see the difference." },
            new DemoPage { id = "dash", title = "Dash", description = "Shapes dash styles.\n\nType / Space / Snapping / Offset / Modifier.\n\nNative primitives only: Polyline/Polygon strokes ignore dashes in the Shapes backend." },
            new DemoPage { id = "capjoin", title = "Cap & Join", description = "Line endpoints and polyline corners.\n\nEndCap and Join only." },
            new DemoPage { id = "renderstate", title = "Render State", description = "ZTest, ZOffset and BlendMode.\n\nUse Always to draw through occluders; use Additive/Screen for highlight overlays." },
            new DemoPage { id = "interaction", title = "Interaction", description = "HitTest and drag.\n\nClick to select, drag to move." },
            new DemoPage { id = "layers", title = "Layers & Order", description = "Layer filtering, draw order and visibility.\n\nFilter shows only one layer; order decides which circle is on top." },
            new DemoPage { id = "storeapi", title = "Store API", description = "Events, Query and RemoveWhere.\n\nQuery highlights matching shapes; RemoveWhere deletes dashed ones." },
            new DemoPage { id = "sprites", title = "Sprite Hints", description = "AddSpriteBoundsHint on a scene SpriteRenderer.\n\nWidth changes rebuild the hint; visibility uses SetVisible." },
            new DemoPage { id = "culling", title = "Culling & Stats", description = "Camera culling and render diagnostics.\n\nToggle culling and padding." },
        };

        [Header("Scene")]
        [SerializeField] Camera _camera;
        [SerializeField] RuntimeGizmos2DManager _manager;
        [SerializeField] EventSystem _eventSystem;
        [SerializeField] SpriteRenderer _hintSprite;

        [Header("UI Skeleton (Prefab)")]
        [SerializeField] TMP_Text _titleText;
        [SerializeField] TMP_Text _descText;
        [SerializeField] TMP_Text _statsText;
        [SerializeField] ButtonGroup _navGroup;
        [SerializeField] GameObject[] _pageGroups;

        [Header("Controls (bound once)")]
        [SerializeField] ButtonGroup _modeGroup;
        [SerializeField] ButtonGroup _spaceGroup;
        [SerializeField] ButtonGroup _widthGroup;
        [SerializeField] ButtonGroup _dashTypeGroup;
        [SerializeField] ButtonGroup _dashSpaceGroup;
        [SerializeField] ButtonGroup _dashSnapGroup;
        [SerializeField] ButtonGroup _dashOffsetGroup;
        [SerializeField] ButtonGroup _dashModGroup;
        [SerializeField] GameObject _dashModifierRow;
        [SerializeField] ButtonGroup _endCapGroup;
        [SerializeField] ButtonGroup _joinGroup;
        [SerializeField] ButtonGroup _zTestGroup;
        [SerializeField] ButtonGroup _zOffsetGroup;
        [SerializeField] ButtonGroup _blendGroup;
        [SerializeField] ButtonGroup _layerFilterGroup;
        [SerializeField] ButtonGroup _orderGroup;
        [SerializeField] ButtonGroup _visibleGroup;
        [SerializeField] ButtonGroup _queryGroup;
        [SerializeField] Button _removeWhereButton;
        [SerializeField] Button _clearButton;
        [SerializeField] ButtonGroup _spriteWidthGroup;
        [SerializeField] ButtonGroup _spriteVisibleGroup;
        [SerializeField] ButtonGroup _cullingGroup;
        [SerializeField] ButtonGroup _paddingGroup;

        readonly List<ShapeEntry> _entries = new List<ShapeEntry>();
        struct ShapeEntry { public GizmoId Id; public GizmoShapeType Type; }

        int _currentPage = -1;
        float _nextStatsUpdate;
        Vector3 _cameraHome;
        float _cameraHomeSize;

        // Fill/Stroke page
        int _renderModeIndex = 2; // FillAndStroke
        // Width/Space page
        GizmoStrokeSpace _strokeSpace = GizmoStrokeSpace.Screen;
        int _widthIndex = 1;
        readonly float[] _screenWidths = { 1f, 2f, 4f };
        readonly float[] _worldWidths = { 0.02f, 0.05f, 0.1f };
        // Dash page
        int _dashTypeIndex = 0;
        int _dashSpaceIndex = 0;
        int _dashSnapIndex = 0;
        int _dashOffsetIndex = 0;
        int _dashModIndex = 2;
        readonly float[] _dashOffsets = { 0f, 0.25f, 0.5f };
        readonly float[] _dashMods = { -1f, 0f, 1f };
        // Cap/Join page
        int _endCapIndex = 0;
        int _joinIndex = 1;
        // Render state page
        int _zTestIndex = 0;
        int _zOffsetIndex = 0;
        int _blendModeIndex = 0;
        static readonly UnityEngine.Rendering.CompareFunction[] _zTests = { UnityEngine.Rendering.CompareFunction.LessEqual, UnityEngine.Rendering.CompareFunction.Always, UnityEngine.Rendering.CompareFunction.Greater, UnityEngine.Rendering.CompareFunction.Less };
        static readonly global::Shapes.ShapesBlendMode[] _blendModes = { global::Shapes.ShapesBlendMode.Transparent, global::Shapes.ShapesBlendMode.Additive, global::Shapes.ShapesBlendMode.Screen, global::Shapes.ShapesBlendMode.Multiplicative, global::Shapes.ShapesBlendMode.Opaque };
        // Interaction
        int _selected = -1;
        Vector3 _lastMouseWorld;
        // Layers page
        int _layerFilterIndex = 0;
        int _orderIndex = 0;
        bool _shapeVisible = true;
        GizmoId _layerA, _layerB, _layerC, _orderA, _orderB;
        // Store API page
        int _createdCount, _changedCount, _removedCount;
        int _queryIndex = 0;
        int _queryCount;
        GizmoId _queryBoxId = GizmoId.None;
        readonly List<GizmoId> _queryResults = new List<GizmoId>();
        GizmoStyle _storeApiBaseStyle;
        static readonly Bounds2D QueryBoxA = new Bounds2D(new float2(-4f, -0.5f), new float2(1f, 2.5f));
        static readonly Bounds2D QueryBoxB = new Bounds2D(new float2(-2.5f, -3f), new float2(3f, 0.2f));
        // Sprite hints page
        int _spriteWidthIndex = 1;
        bool _spriteHintVisible = true;
        readonly float[] _spriteWidths = { 1f, 2f, 4f };
        GizmoId _hintId = GizmoId.None;
        static readonly Color SpriteHintColor = new Color(0.196f, 0.706f, 1f, 1f);
        // Culling
        bool _culling;
        int _paddingIndex = 1;
        readonly float[] _paddings = { 0f, 1f, 3f };

        GizmoId _selectionOverlayId = GizmoId.None;
        GizmoId _selectionTargetId = GizmoId.None;

        void Awake()
        {
            if (_camera != null)
            {
                _cameraHome = _camera.transform.position;
                _cameraHomeSize = _camera.orthographicSize;
            }
            if (_navGroup.labels != null)
                for (int i = 0; i < _navGroup.labels.Length && i < Pages.Length; i++)
                    _navGroup.labels[i].text = Pages[i].title;
            _manager.Store.Created += _ => _createdCount++;
            _manager.Store.Changed += _ => _changedCount++;
            _manager.Store.Removed += _ => _removedCount++;
            BindNav();
            BindControls();
            SelectPage(0);
        }

        void BindNav()
        {
            if (_navGroup.buttons == null) return;
            for (int i = 0; i < _navGroup.buttons.Length; i++)
            {
                int idx = i;
                _navGroup.buttons[i].onClick.RemoveAllListeners();
                _navGroup.buttons[i].onClick.AddListener(() => SelectPage(idx));
            }
        }

        void BindControls()
        {
            BindGroup(_modeGroup, () => _renderModeIndex, v => _renderModeIndex = v);
            BindGroup(_spaceGroup, () => _strokeSpace == GizmoStrokeSpace.Screen ? 0 : 1, v => _strokeSpace = v == 0 ? GizmoStrokeSpace.Screen : GizmoStrokeSpace.World);
            BindGroup(_widthGroup, () => _widthIndex, v => _widthIndex = v);
            BindGroup(_dashTypeGroup, () => _dashTypeIndex, v => _dashTypeIndex = v);
            BindGroup(_dashSpaceGroup, () => _dashSpaceIndex, v => _dashSpaceIndex = v);
            BindGroup(_dashSnapGroup, () => _dashSnapIndex, v => _dashSnapIndex = v);
            BindGroup(_dashOffsetGroup, () => _dashOffsetIndex, v => _dashOffsetIndex = v);
            BindGroup(_dashModGroup, () => _dashModIndex, v => _dashModIndex = v);
            BindGroup(_endCapGroup, () => _endCapIndex, v => _endCapIndex = v);
            BindGroup(_joinGroup, () => _joinIndex, v => _joinIndex = v);
            BindGroup(_zTestGroup, () => _zTestIndex, v => _zTestIndex = v);
            BindGroup(_zOffsetGroup, () => _zOffsetIndex, v => _zOffsetIndex = v);
            BindGroup(_blendGroup, () => _blendModeIndex, v => _blendModeIndex = v);
            BindGroup(_layerFilterGroup, () => _layerFilterIndex, v => _layerFilterIndex = v);
            BindGroup(_orderGroup, () => _orderIndex, v => _orderIndex = v);
            BindGroup(_visibleGroup, () => _shapeVisible ? 0 : 1, v => _shapeVisible = v == 0);
            BindGroup(_queryGroup, () => _queryIndex, v => _queryIndex = v);
            BindGroup(_spriteWidthGroup, () => _spriteWidthIndex, v => _spriteWidthIndex = v);
            BindGroup(_spriteVisibleGroup, () => _spriteHintVisible ? 0 : 1, v => _spriteHintVisible = v == 0);
            BindGroup(_cullingGroup, () => _culling ? 1 : 0, v => _culling = v == 1);
            BindGroup(_paddingGroup, () => _paddingIndex, v => _paddingIndex = v);

            if (_removeWhereButton != null)
            {
                _removeWhereButton.onClick.RemoveAllListeners();
                _removeWhereButton.onClick.AddListener(() => _manager.Store.RemoveWhere(r => r.Style.HasDash));
            }
            if (_clearButton != null)
            {
                _clearButton.onClick.RemoveAllListeners();
                _clearButton.onClick.AddListener(() => _manager.Store.Clear());
            }
        }

        void BindGroup(ButtonGroup group, Func<int> get, Action<int> set)
        {
            if (group.buttons == null) return;
            for (int i = 0; i < group.buttons.Length; i++)
            {
                int idx = i;
                group.buttons[i].onClick.RemoveAllListeners();
                group.buttons[i].onClick.AddListener(() => { set(idx); RebuildPage(); RefreshControls(); });
            }
            group.Apply(get());
        }

        void Update()
        {
            if (_currentPage < 0) return;
            if (Pages[_currentPage].id == "interaction") UpdateInteraction();
            if (Time.unscaledTime >= _nextStatsUpdate)
            {
                _nextStatsUpdate = Time.unscaledTime + 0.1f; // 10 Hz: avoid per-frame string allocation
                UpdateStats();
            }
        }

        void SelectPage(int index)
        {
            if (index < 0 || index >= Pages.Length) return;
            _currentPage = index;
            _navGroup.Apply(index);
            if (_pageGroups != null)
                for (int i = 0; i < _pageGroups.Length; i++)
                    if (_pageGroups[i] != null) _pageGroups[i].SetActive(i == index);
            _titleText.text = Pages[index].title;
            _descText.text = Pages[index].description;
            if (_hintSprite != null) _hintSprite.gameObject.SetActive(Pages[index].id == "sprites");
            RebuildPage();
            RefreshControls();
        }

        void RefreshControls()
        {
            _modeGroup.Apply(_renderModeIndex);
            _spaceGroup.Apply(_strokeSpace == GizmoStrokeSpace.Screen ? 0 : 1);
            RefreshWidthLabels();
            _widthGroup.Apply(_widthIndex);
            _dashTypeGroup.Apply(_dashTypeIndex);
            _dashSpaceGroup.Apply(_dashSpaceIndex);
            _dashSnapGroup.Apply(_dashSnapIndex);
            _dashOffsetGroup.Apply(_dashOffsetIndex);
            _dashModGroup.Apply(_dashModIndex);
            _endCapGroup.Apply(_endCapIndex);
            _joinGroup.Apply(_joinIndex);
            _zTestGroup.Apply(_zTestIndex);
            _zOffsetGroup.Apply(_zOffsetIndex);
            _blendGroup.Apply(_blendModeIndex);
            _layerFilterGroup.Apply(_layerFilterIndex);
            _orderGroup.Apply(_orderIndex);
            _visibleGroup.Apply(_shapeVisible ? 0 : 1);
            _queryGroup.Apply(_queryIndex);
            _spriteWidthGroup.Apply(_spriteWidthIndex);
            _spriteVisibleGroup.Apply(_spriteHintVisible ? 0 : 1);
            _cullingGroup.Apply(_culling ? 1 : 0);
            _paddingGroup.Apply(_paddingIndex);
            if (_dashModifierRow != null) _dashModifierRow.SetActive(_dashTypeIndex == 1 || _dashTypeIndex == 3);
        }

        void RefreshWidthLabels()
        {
            if (_widthGroup.labels == null) return;
            bool screen = _strokeSpace == GizmoStrokeSpace.Screen;
            for (int i = 0; i < _widthGroup.labels.Length; i++)
            {
                if (_widthGroup.labels[i] == null) continue;
                if (screen) _widthGroup.labels[i].text = i == 0 ? "1px" : i == 1 ? "2px" : "4px";
                else _widthGroup.labels[i].text = i == 0 ? "0.02" : i == 1 ? "0.05" : "0.1";
            }
        }

        void OnValidate()
        {
            if (_navGroup.buttons != null && _navGroup.buttons.Length != Pages.Length)
                Debug.LogWarning($"[RuntimeGizmos2DFeatureDemo] {_navGroup.buttons.Length} nav buttons for {Pages.Length} pages.", this);
            if (_pageGroups != null && _pageGroups.Length != Pages.Length)
                Debug.LogWarning($"[RuntimeGizmos2DFeatureDemo] {_pageGroups.Length} page groups for {Pages.Length} pages.", this);
        }

        void ClearPage()
        {
            ClearSelectionOverlay();
            _manager.Clear();
            _entries.Clear();
            _selected = -1;
            _manager.UseCameraCulling = _culling;
            _manager.CullingPadding = _paddings[Mathf.Clamp(_paddingIndex, 0, _paddings.Length - 1)];
            _manager.CullingCamera = _camera;
            _manager.MinLayer = int.MinValue;
            _manager.MaxLayer = int.MaxValue;
            if (_camera != null) { _camera.orthographicSize = _cameraHomeSize; _camera.transform.position = _cameraHome; }
        }

        void RebuildPage()
        {
            string id = Pages[_currentPage].id;
            _culling = id == "culling" ? _culling : false;
            ClearPage();
            switch (id)
            {
                case "basic": BuildBasic(); break;
                case "fillstroke": BuildFillStroke(); break;
                case "widthspace": BuildWidthSpace(); break;
                case "dash": BuildDash(); break;
                case "capjoin": BuildCapJoin(); break;
                case "renderstate": BuildRenderState(); break;
                case "interaction": BuildInteraction(); break;
                case "layers": BuildLayers(); break;
                case "storeapi": BuildStoreApi(); break;
                case "sprites": BuildSprites(); break;
                case "culling": BuildCulling(); break;
            }
        }

        // ---- Pages ----
        void BuildBasic()
        {
            var s = _manager.Store;
            var fill = new Color32(168, 213, 186, 120); var stroke = new Color32(74, 132, 96, 255);
            var style = GizmoStyle.FillAndStroke(fill, stroke, 2f);
            var line = GizmoStyle.Stroke(new Color32(196, 128, 82, 255), 2f);

            // Uniform 5x3 grid so every shape lines up.
            const float x0 = -4.8f, dx = 2.4f, y0 = 2.4f, dy = 2.4f;
            s.CreateCircle(new Circle { Center = new float2(x0, y0), Radius = 0.8f }, style);
            s.CreateEllipse(new Ellipse { Center = new float2(x0 + dx, y0), Radii = new float2(1.0f, 0.6f), Rotation = 0.3f }, style);
            s.CreateRectangle(new Rectangle { Center = new float2(x0 + dx * 2, y0), Size = new float2(1.6f, 1.0f), Rotation = 0.2f }, style);
            s.CreateRoundedRectangle(new RoundedRectangle { Center = new float2(x0 + dx * 3, y0), Size = new float2(1.6f, 1.0f), CornerRadius = 0.25f }, style);
            s.CreateTriangle(new Triangle { A = new float2(x0 + dx * 4 - 0.8f, y0 - 0.5f), B = new float2(x0 + dx * 4 + 0.8f, y0 - 0.5f), C = new float2(x0 + dx * 4, y0 + 1.0f) }, style);

            s.CreateRing(new Ring { Center = new float2(x0, y0 - dy), InnerRadius = 0.45f, OuterRadius = 0.85f }, style);
            s.CreateSector(new Sector { Center = new float2(x0 + dx, y0 - dy), Radius = 0.95f, StartAngle = 0.2f, SweepAngle = math.radians(220f) }, style);
            s.CreateArc(new Arc { Center = new float2(x0 + dx * 2, y0 - dy), Radius = 0.95f, StartAngle = -0.2f, SweepAngle = math.radians(250f) }, line);
            s.CreateCapsule(new Capsule { Center = new float2(x0 + dx * 3, y0 - dy), Size = new float2(1.8f, 0.8f), Rotation = 0.35f }, style);
            s.CreateRegularPolygon(new RegularPolygon { Center = new float2(x0 + dx * 4, y0 - dy), Radius = 0.85f, Sides = 6, Rotation = 0.2f, CornerRadius = 0.08f }, style);

            s.CreateLine(new Line { Start = new float2(x0 - 0.8f, y0 - dy * 2 - 0.5f), End = new float2(x0 + 0.8f, y0 - dy * 2 + 0.5f) }, line);
            s.CreateBezier(new Bezier { P0 = new float2(x0 + dx - 1.0f, y0 - dy * 2 - 0.6f), P1 = new float2(x0 + dx - 0.3f, y0 - dy * 2 + 0.8f), P2 = new float2(x0 + dx + 0.3f, y0 - dy * 2 - 0.8f), P3 = new float2(x0 + dx + 1.0f, y0 - dy * 2 + 0.6f) }, line);
            s.CreatePolyline(new float2[] { new float2(x0 + dx * 2 - 1.0f, y0 - dy * 2 - 0.5f), new float2(x0 + dx * 2 - 0.3f, y0 - dy * 2 + 0.6f), new float2(x0 + dx * 2 + 0.4f, y0 - dy * 2 - 0.5f), new float2(x0 + dx * 2 + 1.1f, y0 - dy * 2 + 0.5f) }, false, line);
            s.CreatePolygon(new float2[] { new float2(x0 + dx * 3 - 0.8f, y0 - dy * 2 - 0.7f), new float2(x0 + dx * 3 + 0.8f, y0 - dy * 2 - 0.7f), new float2(x0 + dx * 3 + 0.8f, y0 - dy * 2), new float2(x0 + dx * 3, y0 - dy * 2), new float2(x0 + dx * 3, y0 - dy * 2 + 0.6f), new float2(x0 + dx * 3 - 0.8f, y0 - dy * 2 + 0.6f) }, style);
        }

        GizmoStyle ModeStyle(Color32 fill, Color32 stroke)
        {
            if (_renderModeIndex == 0) return GizmoStyle.Fill(fill);
            if (_renderModeIndex == 1) return GizmoStyle.Stroke(stroke, 2f);
            return GizmoStyle.FillAndStroke(fill, stroke, 2f);
        }

        void BuildFillStroke()
        {
            var s = _manager.Store;
            var fill = new Color32(154, 196, 235, 120); var stroke = new Color32(88, 132, 180, 255);
            var style = ModeStyle(fill, stroke);
            s.CreateCircle(new Circle { Center = new float2(-4f, 1f), Radius = 1.1f }, style);
            s.CreateRectangle(new Rectangle { Center = new float2(0f, 1f), Size = new float2(2.4f, 1.6f) }, style);
            s.CreatePolygon(new float2[] { new float2(3f, 0f), new float2(5.5f, 0f), new float2(5.5f, 2.2f), new float2(4f, 2.2f), new float2(4f, 1.2f), new float2(3f, 1.2f) }, style);
        }

        void BuildWidthSpace()
        {
            var s = _manager.Store;
            float w = _strokeSpace == GizmoStrokeSpace.Screen ? _screenWidths[_widthIndex] : _worldWidths[_widthIndex];
            var style = GizmoStyle.Stroke(new Color32(74, 132, 96, 255), w, _strokeSpace);
            s.CreateRectangle(new Rectangle { Center = new float2(-4f, 1f), Size = new float2(2.6f, 1.8f) }, style);
            s.CreateCircle(new Circle { Center = new float2(0f, 1f), Radius = 1.1f }, style);
            s.CreatePolyline(new float2[] { new float2(2.5f, 0f), new float2(3.5f, 2f), new float2(4.5f, 0.5f), new float2(5.5f, 2f) }, false, style);
        }

        void BuildDash()
        {
            var s = _manager.Store;
            GizmoDashSpace space = _dashSpaceIndex == 0 ? GizmoDashSpace.Relative : _dashSpaceIndex == 1 ? GizmoDashSpace.FixedCount : GizmoDashSpace.Meters;
            float size = space == GizmoDashSpace.FixedCount ? 12f : (space == GizmoDashSpace.Meters ? 0.25f : 4f);
            float spacing = space == GizmoDashSpace.FixedCount ? 0.5f : (space == GizmoDashSpace.Meters ? 0.15f : 2f);
            var style = GizmoStyle.Stroke(new Color32(196, 128, 82, 255), 2f, GizmoStrokeSpace.Screen)
                .WithDash((GizmoDashType)_dashTypeIndex, space, (GizmoDashSnapping)_dashSnapIndex, size, spacing, _dashOffsets[_dashOffsetIndex], _dashMods[_dashModIndex]);
            s.CreateLine(new Line { Start = new float2(-6f, 2f), End = new float2(-1f, 2f) }, style);
            s.CreateRectangle(new Rectangle { Center = new float2(2f, 2f), Size = new float2(2.8f, 1.6f) }, style);
            s.CreateCircle(new Circle { Center = new float2(-4.5f, -1f), Radius = 1.1f }, style);
            s.CreateTriangle(new Triangle { A = new float2(-2.4f, -1.8f), B = new float2(0f, -1.8f), C = new float2(-1.2f, 0f) }, style);
            s.CreateRegularPolygon(new RegularPolygon { Center = new float2(2.8f, -1.2f), Radius = 0.95f, Sides = 6, Rotation = 0.2f }, style);
            s.CreateArc(new Arc { Center = new float2(6f, -0.8f), Radius = 1.2f, StartAngle = 0.1f, SweepAngle = math.radians(260f) }, style);
        }

        void BuildCapJoin()
        {
            var s = _manager.Store;
            var style = GizmoStyle.Stroke(new Color32(88, 132, 180, 255), 4f, GizmoStrokeSpace.Screen)
                .WithEndCap((GizmoLineEndCap)_endCapIndex).WithJoin((GizmoLineJoin)_joinIndex);
            s.CreateLine(new Line { Start = new float2(-6f, 1.5f), End = new float2(-2f, 1.5f) }, style);
            s.CreatePolyline(new float2[] { new float2(-6f, -1.5f), new float2(-4f, 0.5f), new float2(-2f, -1.5f), new float2(0f, 0.5f) }, false, style);
            s.CreateRectangle(new Rectangle { Center = new float2(3.5f, 0f), Size = new float2(3f, 2.2f) }, style);
        }

        GizmoStyle ApplyRenderState(GizmoStyle style)
        {
            return style.WithZTest(_zTests[_zTestIndex]).WithZOffset(_zOffsetIndex, _zOffsetIndex).WithBlendMode(_blendModes[_blendModeIndex]);
        }

        void BuildRenderState()
        {
            var s = _manager.Store;
            // Occluder box to demonstrate ZTest.
            s.CreateRectangle(new Rectangle { Center = new float2(0f, 0.5f), Size = new float2(2.6f, 2.6f) }, GizmoStyle.FillAndStroke(new Color32(70, 70, 80, 220), new Color32(220, 220, 220, 255), 2f));

            var fill = new Color32(154, 196, 235, 140);
            var stroke = new Color32(88, 132, 180, 255);
            var style = ApplyRenderState(GizmoStyle.FillAndStroke(fill, stroke, 2f));
            s.CreateCircle(new Circle { Center = new float2(-1.2f, 0.5f), Radius = 1.1f }, style);
            s.CreateRectangle(new Rectangle { Center = new float2(1.2f, 0.5f), Size = new float2(2f, 1.4f), Rotation = 0.2f }, style);
            s.CreateLine(new Line { Start = new float2(-3f, -1.8f), End = new float2(3f, 2.2f) }, ApplyRenderState(GizmoStyle.Stroke(new Color32(255, 180, 90, 255), 3f)));
        }

        void BuildInteraction()
        {
            var s = _manager.Store;
            var style = GizmoStyle.FillAndStroke(new Color32(168, 213, 186, 120), new Color32(74, 132, 96, 255), 2f);
            AddEntry(s.CreateCircle(new Circle { Center = new float2(-4f, 1.5f), Radius = 1f }, style), GizmoShapeType.Circle);
            AddEntry(s.CreateRectangle(new Rectangle { Center = new float2(0f, 1.5f), Size = new float2(2.2f, 1.4f), Rotation = 0.2f }, style), GizmoShapeType.Rectangle);
            AddEntry(s.CreatePolygon(new float2[] { new float2(3f, 0.5f), new float2(5.5f, 0.5f), new float2(5.5f, 2.5f), new float2(4f, 2.5f), new float2(4f, 1.5f), new float2(3f, 1.5f) }, style), GizmoShapeType.Polygon);
            AddEntry(s.CreateLine(new Line { Start = new float2(-5f, -2f), End = new float2(-1f, -1f) }, GizmoStyle.Stroke(new Color32(196, 128, 82, 255), 2.5f)), GizmoShapeType.Line);
            AddEntry(s.CreatePolyline(new float2[] { new float2(1f, -2.5f), new float2(2.5f, -1f), new float2(4f, -2.2f), new float2(5.5f, -1.2f) }, false, GizmoStyle.Stroke(new Color32(116, 164, 206, 255), 2.5f)), GizmoShapeType.Polyline);
        }

        void BuildLayers()
        {
            var s = _manager.Store;
            var a = GizmoStyle.FillAndStroke(new Color32(168, 213, 186, 140), new Color32(74, 132, 96, 255), 2f);
            var b = GizmoStyle.FillAndStroke(new Color32(154, 196, 235, 140), new Color32(88, 132, 180, 255), 2f);
            var c = GizmoStyle.FillAndStroke(new Color32(247, 210, 170, 140), new Color32(196, 128, 82, 255), 2f);
            _layerA = s.CreateRectangle(new Rectangle { Center = new float2(-3f, 1f), Size = new float2(1.8f, 1.8f) }, a, 0);
            _layerB = s.CreateRectangle(new Rectangle { Center = new float2(0f, 1f), Size = new float2(1.8f, 1.8f) }, b, 1);
            _layerC = s.CreateRectangle(new Rectangle { Center = new float2(3f, 1f), Size = new float2(1.8f, 1.8f) }, c, 2);
            _orderA = s.CreateCircle(new Circle { Center = new float2(-0.9f, -2f), Radius = 1.2f }, a);
            _orderB = s.CreateCircle(new Circle { Center = new float2(0.9f, -2f), Radius = 1.2f }, b);
            ApplyLayerFilter();
            ApplyOrder();
            s.SetVisible(_layerA, _shapeVisible);
        }

        void ApplyLayerFilter()
        {
            if (_layerFilterIndex == 0) { _manager.MinLayer = int.MinValue; _manager.MaxLayer = int.MaxValue; }
            else { _manager.MinLayer = _layerFilterIndex - 1; _manager.MaxLayer = _layerFilterIndex - 1; }
        }

        void ApplyOrder()
        {
            var s = _manager.Store;
            if (!s.Contains(_orderA) || !s.Contains(_orderB)) return;
            s.SetOrder(_orderA, _orderIndex == 0 ? 1 : 0);
            s.SetOrder(_orderB, _orderIndex == 0 ? 0 : 1);
        }

        void BuildStoreApi()
        {
            var s = _manager.Store;
            _storeApiBaseStyle = GizmoStyle.FillAndStroke(new Color32(168, 213, 186, 120), new Color32(74, 132, 96, 255), 2f);
            var dashed = GizmoStyle.Stroke(new Color32(196, 128, 82, 255), 2f).WithDash(0.25f, 0.15f);
            s.CreateCircle(new Circle { Center = new float2(-3f, 1f), Radius = 0.9f }, _storeApiBaseStyle);
            s.CreateCircle(new Circle { Center = new float2(0f, 1f), Radius = 0.9f }, _storeApiBaseStyle);
            s.CreateCircle(new Circle { Center = new float2(3f, 1f), Radius = 0.9f }, _storeApiBaseStyle);
            s.CreateRectangle(new Rectangle { Center = new float2(-1f, -2f), Size = new float2(2f, 1.2f) }, dashed);
            s.CreateRectangle(new Rectangle { Center = new float2(2f, -2f), Size = new float2(2f, 1.2f) }, dashed);

            _queryBoxId = GizmoId.None;
            _queryResults.Clear();
            ApplyQuery(_queryIndex);
        }

        void ApplyQuery(int boxIndex)
        {
            var store = _manager.Store;
            for (int i = 0; i < _queryResults.Count; i++)
            {
                var id = _queryResults[i];
                if (store.Contains(id)) store.SetStyle(id, _storeApiBaseStyle);
            }
            _queryResults.Clear();

            var bounds = boxIndex == 0 ? QueryBoxA : QueryBoxB;
            var boxStyle = GizmoStyle.Stroke(new Color32(116, 164, 206, 255), 1.5f, GizmoStrokeSpace.Screen).WithDash(0.2f, 0.12f);
            if (!_queryBoxId.IsValid || !store.Contains(_queryBoxId))
                _queryBoxId = store.CreateRectangle(new Rectangle { Center = bounds.Center, Size = bounds.Size }, boxStyle, 0, 500);
            else
                store.SetRectangle(_queryBoxId, new Rectangle { Center = bounds.Center, Size = bounds.Size });

            store.Query(bounds, _queryResults, r => r.Id != _queryBoxId);
            var highlight = GizmoStyle.Stroke(new Color32(255, 200, 80, 255), 3f);
            for (int i = 0; i < _queryResults.Count; i++) store.SetStyle(_queryResults[i], highlight);
            _queryCount = _queryResults.Count;
        }

        void BuildSprites()
        {
            _hintId = _manager.AddSpriteBoundsHint(_hintSprite, SpriteHintColor, _spriteWidths[_spriteWidthIndex], 0);
            if (_hintId.IsValid) _manager.Store.SetVisible(_hintId, _spriteHintVisible);
        }

        void BuildCulling()
        {
            var s = _manager.Store;
            _manager.UseCameraCulling = _culling;
            _manager.CullingPadding = _paddings[Mathf.Clamp(_paddingIndex, 0, _paddings.Length - 1)];
            var style = GizmoStyle.Stroke(new Color32(74, 132, 96, 255), 2f);
            for (int y = -2; y <= 2; y++)
                for (int x = -4; x <= 4; x++)
                    s.CreateCircle(new Circle { Center = new float2(x * 2.2f, y * 2.2f), Radius = 0.7f }, style);
        }

        void AddEntry(GizmoId id, GizmoShapeType type) => _entries.Add(new ShapeEntry { Id = id, Type = type });

        // ---- Interaction ----
        void UpdateInteraction()
        {
            var mouseWorld = _camera.ScreenToWorldPoint(Input.mousePosition);
            bool overUI = IsPointerOverUI();
            if (Input.GetMouseButtonDown(0) && !overUI)
            {
                _selected = FindHit(new float2(mouseWorld.x, mouseWorld.y));
                _lastMouseWorld = mouseWorld;
                if (_selected < 0) ClearSelectionOverlay();
            }
            if (Input.GetMouseButton(0) && _selected >= 0 && _selected < _entries.Count && !overUI)
            {
                var delta = mouseWorld - _lastMouseWorld;
                if (delta.sqrMagnitude > 0.000001f)
                {
                    MoveShape(_entries[_selected], new float2(delta.x, delta.y));
                    _lastMouseWorld = mouseWorld;
                }
            }
            if (_selected >= 0 && _selected < _entries.Count) UpdateSelectionOverlay(_entries[_selected].Id);
            else ClearSelectionOverlay();
        }

        int FindHit(float2 p)
        {
            float ppwu = _camera != null && _camera.orthographic ? Screen.height / (_camera.orthographicSize * 2f) : 0f;
            var id = _manager.Store.HitTest(p, ppwu, r => r.Id != _selectionOverlayId);
            if (!id.IsValid) return -1;
            for (int i = 0; i < _entries.Count; i++) if (_entries[i].Id == id) return i;
            return -1;
        }

        void MoveShape(ShapeEntry entry, float2 delta)
        {
            var store = _manager.Store;
            switch (entry.Type)
            {
                case GizmoShapeType.Circle:
                    if (store.TryGetCircle(entry.Id, out var c)) { c.Center += delta; store.SetCircle(entry.Id, in c); } break;
                case GizmoShapeType.Rectangle:
                    if (store.TryGetRectangle(entry.Id, out var r)) { r.Center += delta; store.SetRectangle(entry.Id, in r); } break;
                case GizmoShapeType.Line:
                    if (store.TryGetLine(entry.Id, out var l)) { l.Start += delta; l.End += delta; store.SetLine(entry.Id, in l); } break;
                case GizmoShapeType.Polygon:
                    if (store.TryGetPolygon(entry.Id, out _, out var pr)) { var pts = new List<float2>(pr.Count); store.CopyPathVertices(pr, pts); for (int i = 0; i < pts.Count; i++) pts[i] += delta; store.SetPolygonVertices(entry.Id, pts.ToArray()); } break;
                case GizmoShapeType.Polyline:
                    if (store.TryGetPolyline(entry.Id, out var pl, out var lr)) { var pts = new List<float2>(lr.Count); store.CopyPathVertices(lr, pts); for (int i = 0; i < pts.Count; i++) pts[i] += delta; store.SetPolylineVertices(entry.Id, pts.ToArray(), pl.Closed); } break;
            }
        }

        // ---- Selection overlay ----
        void ClearSelectionOverlay()
        {
            if (_selectionOverlayId.IsValid && _manager != null) _manager.Store.Remove(_selectionOverlayId);
            _selectionOverlayId = GizmoId.None;
            _selectionTargetId = GizmoId.None;
        }

        GizmoStyle SelectionStyle() => GizmoStyle.Stroke(new Color32(255, 200, 80, 255), 3f, GizmoStrokeSpace.Screen).WithDash(8f, 5f);

        void UpdateSelectionOverlay(GizmoId target)
        {
            var store = _manager.Store;
            if (!target.IsValid || !store.Contains(target)) { ClearSelectionOverlay(); return; }
            if (_selectionTargetId != target) { ClearSelectionOverlay(); _selectionTargetId = target; }
            if (!_selectionOverlayId.IsValid || !store.Contains(_selectionOverlayId)) { _selectionOverlayId = CreateOverlay(target); return; }
            SyncOverlay(target, _selectionOverlayId);
        }

        GizmoId CreateOverlay(GizmoId target)
        {
            var store = _manager.Store;
            if (!store.TryGetRecord(target, out var rec)) return GizmoId.None;
            var style = SelectionStyle(); const int layer = 1000; int order = rec.Order + 1000;
            switch (rec.Type)
            {
                case GizmoShapeType.Circle: if (store.TryGetCircle(target, out var c)) return store.CreateCircle(c, style, layer, order); break;
                case GizmoShapeType.Ellipse: if (store.TryGetEllipse(target, out var e)) return store.CreateEllipse(e, style, layer, order); break;
                case GizmoShapeType.Rectangle: if (store.TryGetRectangle(target, out var r)) return store.CreateRectangle(r, style, layer, order); break;
                case GizmoShapeType.Triangle: if (store.TryGetTriangle(target, out var t)) return store.CreateTriangle(t, style, layer, order); break;
                case GizmoShapeType.Sector: if (store.TryGetSector(target, out var sec)) return store.CreateSector(sec, style, layer, order); break;
                case GizmoShapeType.Line: if (store.TryGetLine(target, out var l)) return store.CreateLine(l, style, layer, order); break;
                case GizmoShapeType.Arc: if (store.TryGetArc(target, out var a)) return store.CreateArc(a, style, layer, order); break;
                case GizmoShapeType.Capsule: if (store.TryGetCapsule(target, out var cap)) return store.CreateCapsule(cap, style, layer, order); break;
                case GizmoShapeType.Bezier: if (store.TryGetBezier(target, out var bz)) return store.CreateBezier(bz, style, layer, order); break;
                case GizmoShapeType.RoundedRectangle: if (store.TryGetRoundedRectangle(target, out var rr)) return store.CreateRoundedRectangle(rr, style, layer, order); break;
                case GizmoShapeType.Ring: if (store.TryGetRing(target, out var ring)) return store.CreateRing(ring, style, layer, order); break;
                case GizmoShapeType.RegularPolygon: if (store.TryGetRegularPolygon(target, out var rp)) return store.CreateRegularPolygon(rp, style, layer, order); break;
                case GizmoShapeType.Polygon:
                    if (store.TryGetPolygon(target, out _, out var pr)) { var pts = new List<float2>(pr.Count); store.CopyPathVertices(pr, pts); return store.CreatePolygon(pts.ToArray(), style, layer, order); }
                    break;
                case GizmoShapeType.Polyline:
                    if (store.TryGetPolyline(target, out var pl, out var lr)) { var pts = new List<float2>(lr.Count); store.CopyPathVertices(lr, pts); return store.CreatePolyline(pts.ToArray(), pl.Closed, style, layer, order); }
                    break;
            }
            return GizmoId.None;
        }

        void SyncOverlay(GizmoId target, GizmoId overlay)
        {
            var store = _manager.Store;
            if (!store.TryGetRecord(target, out var rec)) { ClearSelectionOverlay(); return; }
            store.SetStyle(overlay, SelectionStyle());
            store.SetOrder(overlay, rec.Order + 1000);
            switch (rec.Type)
            {
                case GizmoShapeType.Circle: if (store.TryGetCircle(target, out var c)) store.SetCircle(overlay, c); break;
                case GizmoShapeType.Ellipse: if (store.TryGetEllipse(target, out var e)) store.SetEllipse(overlay, e); break;
                case GizmoShapeType.Rectangle: if (store.TryGetRectangle(target, out var r)) store.SetRectangle(overlay, r); break;
                case GizmoShapeType.Triangle: if (store.TryGetTriangle(target, out var t)) store.SetTriangle(overlay, t); break;
                case GizmoShapeType.Sector: if (store.TryGetSector(target, out var sec)) store.SetSector(overlay, sec); break;
                case GizmoShapeType.Line: if (store.TryGetLine(target, out var l)) store.SetLine(overlay, l); break;
                case GizmoShapeType.Arc: if (store.TryGetArc(target, out var a)) store.SetArc(overlay, a); break;
                case GizmoShapeType.Capsule: if (store.TryGetCapsule(target, out var cap)) store.SetCapsule(overlay, cap); break;
                case GizmoShapeType.Bezier: if (store.TryGetBezier(target, out var bz)) store.SetBezier(overlay, bz); break;
                case GizmoShapeType.RoundedRectangle: if (store.TryGetRoundedRectangle(target, out var rr)) store.SetRoundedRectangle(overlay, rr); break;
                case GizmoShapeType.Ring: if (store.TryGetRing(target, out var ring)) store.SetRing(overlay, ring); break;
                case GizmoShapeType.RegularPolygon: if (store.TryGetRegularPolygon(target, out var rp)) store.SetRegularPolygon(overlay, rp); break;
                case GizmoShapeType.Polygon:
                    if (store.TryGetPolygon(target, out _, out var pr)) { var pts = new List<float2>(pr.Count); store.CopyPathVertices(pr, pts); store.SetPolygonVertices(overlay, pts.ToArray()); } break;
                case GizmoShapeType.Polyline:
                    if (store.TryGetPolyline(target, out var pl, out var lr)) { var pts = new List<float2>(lr.Count); store.CopyPathVertices(lr, pts); store.SetPolylineVertices(overlay, pts.ToArray(), pl.Closed); } break;
            }
        }

        void UpdateStats()
        {
            if (_statsText == null) return;
            string id = _currentPage >= 0 ? Pages[_currentPage].id : "";
            string extra = id == "interaction" ? $"Selected: {(_selected >= 0 && _selected < _entries.Count ? _entries[_selected].Type.ToString() : "none")}\n" : "";
            if (id == "storeapi") extra += $"Events C/U/R: {_createdCount}/{_changedCount}/{_removedCount}  Query: {_queryCount}\n";
            extra += $"Drawn: {_manager.LastDrawnCount}  Culled: {_manager.LastCulledCount}  Total: {_manager.LastTotalCount}\n";
            _statsText.text = extra + $"Store: {_manager.Store.Count}  Ver: {_manager.Store.Version}\nMMB/Wheel/R: camera";
        }

        bool IsPointerOverUI() => _eventSystem != null && _eventSystem.IsPointerOverGameObject();
    }
}
