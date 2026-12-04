using System;
using System.Collections.Generic;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MUD.Modules.RuntimeGizmos2D.Shapes.Samples
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class RuntimeGizmos2DFeatureDemo : MonoBehaviour
    {
        [Serializable]
        class DemoPage
        {
            public string id;
            public string title;
            [TextArea(3, 8)] public string description;
        }

        struct ShapeEntry
        {
            public GizmoId Id;
            public GizmoShapeType Type;
            public int Layer;
        }

        sealed class HintEntry
        {
            public SpriteRenderer Renderer;
            public GizmoId Id;
        }

        // Radix Slate + Grass (light technical doc)
        static readonly Color Slate1 = new Color(0.984f, 0.988f, 0.992f, 1f);
        static readonly Color Slate2 = new Color(0.973f, 0.976f, 0.980f, 1f);
        static readonly Color Slate3 = new Color(0.945f, 0.953f, 0.961f, 1f);
        static readonly Color Slate4 = new Color(0.925f, 0.933f, 0.941f, 1f);
        static readonly Color Slate6 = new Color(0.875f, 0.890f, 0.902f, 1f);
        static readonly Color Slate11 = new Color(0.408f, 0.439f, 0.463f, 1f);
        static readonly Color Slate12 = new Color(0.067f, 0.094f, 0.110f, 1f);
        static readonly Color Grass3 = new Color(0.914f, 0.965f, 0.914f, 1f);
        static readonly Color Grass9 = new Color(0.275f, 0.655f, 0.345f, 1f);
        static readonly Color Grass11 = new Color(0.165f, 0.494f, 0.231f, 1f);
        static readonly Color White = Color.white;

        readonly DemoPage[] _pages =
        {
            new DemoPage { id = "quickstart", title = "Quick Start", description = "Minimal setup example.\n\n• Add RuntimeGizmos2DManager\n• Create shapes via GizmoStore\n• Shapes renders every frame\n\nUse this as the basic integration reference." },
            new DemoPage { id = "gallery", title = "Shape Gallery", description = "Built-in 2D shape showcase.\n\n• Fill / Stroke / FillAndStroke\n• Screen/World stroke space\n• Dash length/gap and automatic joins\n• Rotation / Rounded / Bezier\n\nUse this to verify shape coverage and style semantics." },
            new DemoPage { id = "sprites", title = "Sprite Hints", description = "Runtime sprite bounds hints (primary use case).\n\n• Runtime-only state, no persistence\n• HitTestScreen selection\n• Show/Hide/Rebuild\n\nUseful for map editor object hints." },
            new DemoPage { id = "editing", title = "Dynamic Editing", description = "Runtime editing and queries.\n\n• Drag shapes to move (HitTest)\n• Layer/Order/SetDash/ClearDash\n• Camera culling + padding\n• Bounds Query and render diagnostics\n• Created/Removed/Changed events\n• Delete / Reset\n\nValidates store updates and rendering sync." },
        };

        readonly List<Button> _navButtons = new List<Button>();
        readonly List<ShapeEntry> _entries = new List<ShapeEntry>();
        readonly List<HintEntry> _hintEntries = new List<HintEntry>();
        readonly List<SpriteRenderer> _sprites = new List<SpriteRenderer>();

        RuntimeGizmos2DManager _manager;
        int _currentPage = -1;

        [SerializeField] GameObject uiRoot;
        [SerializeField] RectTransform navContent;
        [SerializeField] RectTransform controlsContent;
        [SerializeField] TextMeshProUGUI titleText;
        [SerializeField] TextMeshProUGUI descText;
        [SerializeField] TextMeshProUGUI statsText;

        bool _showFill = true;
        bool _showStroke = true;
        int _widthIndex = 1;
        readonly float[] _screenWidths = { 1f, 2f, 4f };
        readonly float[] _worldWidths = { 0.02f, 0.05f, 0.1f };
        GizmoStrokeSpace _strokeSpace = GizmoStrokeSpace.Screen;
        bool _dashEnabled;
        int _joinIndex = 1; // Miter
        int _endCapIndex = 0; // None
        int _dashLenIndex = 1;
        int _dashGapIndex = 1;
        int _dashOffsetIndex = 0;
        readonly float[] _screenDashLens = { 4f, 8f, 12f };
        readonly float[] _screenDashGaps = { 3f, 5f, 8f };
        readonly float[] _screenDashOffsets = { 0f, 2f, 4f };
        readonly float[] _worldDashLens = { 0.1f, 0.25f, 0.4f };
        readonly float[] _worldDashGaps = { 0.08f, 0.15f, 0.25f };
        readonly float[] _worldDashOffsets = { 0f, 0.05f, 0.1f };

        bool _showHints = true;
        int _selectedSprite = -1;

        int _selectedEdit = -1;
        bool _layer1Visible = true;
        Vector3 _lastMouseWorld;
        bool _showQuery;
        readonly List<GizmoId> _queryResults = new List<GizmoId>();
        GizmoId _queryBoxId = GizmoId.None;
        int _createdCount;
        int _removedCount;
        int _changedCount;
        int _editColorIndex;
        readonly Color32[] _editColors = { new Color32(74, 132, 96, 255), new Color32(196, 128, 82, 255), new Color32(116, 164, 206, 255), new Color32(184, 152, 206, 255) };
        bool _useAltCullingCamera;

        GizmoId _selectionOverlayId = GizmoId.None;
        GizmoId _selectionTargetId = GizmoId.None;
        bool _selDash = true;
        GizmoStrokeSpace _selSpace = GizmoStrokeSpace.Screen;
        int _selDashLenIndex = 1;
        int _selDashGapIndex = 1;
        readonly float[] _selScreenDashLens = { 4f, 8f, 12f };
        readonly float[] _selScreenDashGaps = { 3f, 6f, 10f };
        readonly float[] _selWorldDashLens = { 0.1f, 0.25f, 0.4f };
        readonly float[] _selWorldDashGaps = { 0.05f, 0.12f, 0.2f };

        static TMP_FontAsset _font;

        void Awake()
        {
            EnsureCamera();
            EnsureManager();
            _manager.Store.Created += OnGizmoCreated;
            _manager.Store.Removed += OnGizmoRemoved;
            _manager.Store.Changed += OnGizmoChanged;
            EnsureUI();
            SelectPage(0);
        }

        void OnDestroy()
        {
            if (_manager != null)
            {
                _manager.Store.Created -= OnGizmoCreated;
                _manager.Store.Removed -= OnGizmoRemoved;
                _manager.Store.Changed -= OnGizmoChanged;
            }
        }

        void OnGizmoCreated(GizmoId id) { if (id != _selectionOverlayId) _createdCount++; }
        void OnGizmoRemoved(GizmoId id) { if (id != _selectionOverlayId) _removedCount++; }
        void OnGizmoChanged(GizmoId id) { if (id != _selectionOverlayId) _changedCount++; }

        void EnsureCamera()
        {
            var cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Slate1;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            if (GetComponent<Simple2DCameraController>() == null) gameObject.AddComponent<Simple2DCameraController>();
        }

        void EnsureManager()
        {
            _manager = GetComponent<RuntimeGizmos2DManager>();
            if (_manager == null) _manager = gameObject.AddComponent<RuntimeGizmos2DManager>();
        }

        void Update()
        {
            if (_currentPage < 0) return;
            string id = _pages[_currentPage].id;
            if (id == "sprites") UpdateSprites();
            else if (id == "editing") UpdateEditing();
            if (id == "editing") SyncEditingSelectionOverlay();
            UpdateStats();
        }

        void OnGUI() { }

        void SelectPage(int index)
        {
            if (index < 0 || index >= _pages.Length) return;
            _currentPage = index;
            for (int i = 0; i < _navButtons.Count; i++)
            {
                bool selected = i == index;
                var img = _navButtons[i].GetComponent<Image>();
                if (img != null) img.color = selected ? Grass9 : Slate3;
                var txt = _navButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.color = selected ? White : Slate12;
            }

            var page = _pages[index];
            if (titleText != null) titleText.text = page.title;
            if (descText != null) descText.text = page.description;
            RebuildPage();
            BuildControls();
        }

        void RebuildPage()
        {
            ClearPageState();
            string id = _pages[_currentPage].id;
            switch (id)
            {
                case "quickstart": BuildQuickStart(); break;
                case "gallery": BuildGallery(); break;
                case "sprites": BuildSprites(); break;
                case "editing": BuildEditing(); break;
            }
        }

        void ClearPageState()
        {
            _manager.Clear();
            _entries.Clear();
            _hintEntries.Clear();
            _selectedSprite = -1;
            _selectedEdit = -1;
            _layer1Visible = true;
            _showQuery = false;
            _queryResults.Clear();
            _queryBoxId = GizmoId.None;
            _selectionOverlayId = GizmoId.None;
            _selectionTargetId = GizmoId.None;
            _createdCount = 0;
            _removedCount = 0;
            _changedCount = 0;
            _editColorIndex = 0;
            _useAltCullingCamera = false;
            _manager.UseCameraCulling = false;
            _manager.DrawOnUpdate = true;
            _manager.CullingPadding = 1f;
            _manager.CullingCamera = GetComponent<Camera>();
            for (int i = _sprites.Count - 1; i >= 0; i--)
            {
                if (_sprites[i] != null) DestroyObj(_sprites[i].gameObject);
            }
            _sprites.Clear();

            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 7f;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.backgroundColor = Slate1;
            }
        }

        void BuildQuickStart()
        {
            var store = _manager.Store;
            store.CreateRectangle(new Rectangle { Center = new float2(0f, 0f), Size = new float2(6f, 4f), Rotation = 0f },
                GizmoStyle.Stroke(new Color32(86, 140, 114, 255), 2.5f));
            store.CreateCircle(new Circle { Center = new float2(-1.5f, 0.5f), Radius = 0.8f },
                GizmoStyle.Fill(new Color32(246, 196, 142, 170)));
            store.CreateLine(new Line { Start = new float2(-3f, -2f), End = new float2(3f, -2f) },
                GizmoStyle.Stroke(new Color32(120, 170, 200, 255), 2.5f));
            store.CreatePolyline(new float2[] { new float2(-2.5f, -1.5f), new float2(-1.5f, -0.5f), new float2(-0.5f, -1.2f), new float2(0.5f, -0.4f) }, false,
                GizmoStyle.Stroke(new Color32(232, 140, 120, 255), 2.5f));
            store.CreateTriangle(new Triangle { A = new float2(1.2f, -0.2f), B = new float2(2.6f, -0.2f), C = new float2(1.9f, 1.2f) },
                GizmoStyle.FillAndStroke(new Color32(154, 196, 235, 120), new Color32(88, 132, 180, 255), 2f));
        }

        float CurrentWidth() => _strokeSpace == GizmoStrokeSpace.Screen ? _screenWidths[_widthIndex] : _worldWidths[_widthIndex];
        float CurrentDashLen() => _strokeSpace == GizmoStrokeSpace.Screen ? _screenDashLens[_dashLenIndex] : _worldDashLens[_dashLenIndex];
        float CurrentDashGap() => _strokeSpace == GizmoStrokeSpace.Screen ? _screenDashGaps[_dashGapIndex] : _worldDashGaps[_dashGapIndex];
        float CurrentDashOffset() => _strokeSpace == GizmoStrokeSpace.Screen ? _screenDashOffsets[_dashOffsetIndex] : _worldDashOffsets[_dashOffsetIndex];
        GizmoLineJoin CurrentJoin() => (GizmoLineJoin)_joinIndex;
        GizmoLineEndCap CurrentEndCap() => (GizmoLineEndCap)_endCapIndex;

        GizmoStyle GalleryStyle(Color32 fill, Color32 stroke)
        {
            float w = CurrentWidth();
            GizmoStyle style;
            if (_showFill && _showStroke) style = GizmoStyle.FillAndStroke(fill, stroke, w, _strokeSpace);
            else if (_showFill) style = GizmoStyle.Fill(fill);
            else style = GizmoStyle.Stroke(stroke, w, _strokeSpace);
            style = style.WithJoin(CurrentJoin()).WithEndCap(CurrentEndCap());
            if (_dashEnabled && style.RenderMode != GizmoRenderMode.Fill)
                style = style.WithDash(CurrentDashLen(), CurrentDashGap(), CurrentDashOffset());
            return style;
        }

        void BuildGallery()
        {
            var store = _manager.Store;
            Color32 fillA = new Color32(168, 213, 186, 120);
            Color32 strokeA = new Color32(74, 132, 96, 255);
            Color32 fillB = new Color32(247, 210, 170, 130);
            Color32 strokeB = new Color32(196, 128, 82, 255);
            float w = CurrentWidth();

            store.CreateCircle(new Circle { Center = new float2(-7f, 3.2f), Radius = 0.9f }, GalleryStyle(fillA, strokeA));
            store.CreateEllipse(new Ellipse { Center = new float2(-4.2f, 3.2f), Radii = new float2(1.2f, 0.7f), Rotation = 0.35f }, GalleryStyle(fillB, strokeB));
            store.CreateRectangle(new Rectangle { Center = new float2(-1.2f, 3.2f), Size = new float2(1.8f, 1.1f), Rotation = 0.25f }, GalleryStyle(fillA, strokeA));
            store.CreateRoundedRectangle(new RoundedRectangle { Center = new float2(1.8f, 3.2f), Size = new float2(2.0f, 1.2f), Rotation = 0f, CornerRadius = 0.25f }, GalleryStyle(fillB, strokeB));
            store.CreateTriangle(new Triangle { A = new float2(4.2f, 2.5f), B = new float2(5.8f, 2.5f), C = new float2(5.0f, 4.0f) }, GalleryStyle(fillA, strokeA));

            GizmoStyle StrokeOnlyRaw(Color32 color)
            {
                var s = GizmoStyle.Stroke(color, w, _strokeSpace).WithJoin(CurrentJoin()).WithEndCap(CurrentEndCap());
                if (_dashEnabled) s = s.WithDash(CurrentDashLen(), CurrentDashGap());
                return s;
            }

            store.CreateSector(new Sector { Center = new float2(-7f, 0.2f), Radius = 1.0f, StartAngle = 0.2f, SweepAngle = math.radians(220f) }, GalleryStyle(fillA, strokeA));
            store.CreateArc(new Arc { Center = new float2(-4.2f, 0.2f), Radius = 1.0f, StartAngle = -0.2f, SweepAngle = math.radians(250f) }, StrokeOnlyRaw(strokeB));
            store.CreateCapsule(new Capsule { Center = new float2(-1.2f, 0.2f), Size = new float2(2.2f, 1.0f), Rotation = 0.4f }, GalleryStyle(fillB, strokeB));
            store.CreateBezier(new Bezier { P0 = new float2(0.8f, -0.6f), P1 = new float2(1.4f, 1.2f), P2 = new float2(2.8f, -1.0f), P3 = new float2(3.6f, 0.8f) }, StrokeOnlyRaw(new Color32(130, 170, 210, 255)));

            store.CreateLine(new Line { Start = new float2(-8f, -2.0f), End = new float2(-5.5f, -1.0f) }, StrokeOnlyRaw(strokeA));
            store.CreatePolygon(new float2[]
            {
                new float2(-4.8f, -2.8f), new float2(-2.8f, -2.8f), new float2(-2.8f, -1.2f), new float2(-3.8f, -1.2f),
                new float2(-3.8f, -2.0f), new float2(-4.8f, -2.0f)
            }, GalleryStyle(fillB, strokeB));
            store.CreatePolyline(new float2[]
            {
                new float2(-1.8f, -2.8f), new float2(-1.0f, -1.4f), new float2(-0.2f, -2.3f), new float2(0.6f, -1.2f), new float2(1.4f, -2.6f)
            }, false, StrokeOnlyRaw(new Color32(130, 170, 210, 255)));

            var dashedStyle = GizmoStyle.Stroke(new Color32(214, 120, 120, 255), w, _strokeSpace).WithJoin(CurrentJoin()).WithEndCap(CurrentEndCap());
            if (_dashEnabled) dashedStyle = dashedStyle.WithDash(CurrentDashLen(), CurrentDashGap());
            store.CreateRectangle(new Rectangle { Center = new float2(4.6f, -2.0f), Size = new float2(1.8f, 1.2f), Rotation = 0f }, dashedStyle);
        }

        void BuildSprites()
        {
            GetComponent<Camera>().orthographicSize = 6f;
            var tex = Texture2D.whiteTexture;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            SpawnSprite(sprite, new Vector3(-3.5f, 1.5f, 0f), new Vector3(2.5f, 1.5f, 1f), new Color(0.72f, 0.85f, 0.76f));
            SpawnSprite(sprite, new Vector3(0f, 1.5f, 0f), new Vector3(1.5f, 2.5f, 1f), new Color(0.98f, 0.86f, 0.72f));
            SpawnSprite(sprite, new Vector3(3.5f, 1.5f, 0f), new Vector3(2f, 2f, 1f), new Color(0.75f, 0.87f, 0.95f));
            SpawnSprite(sprite, new Vector3(-2f, -2f, 0f), new Vector3(3f, 1.2f, 1f), new Color(0.96f, 0.78f, 0.76f));
            SpawnSprite(sprite, new Vector3(2.5f, -2f, 0f), new Vector3(1.8f, 2.2f, 1f), new Color(0.86f, 0.82f, 0.93f));
            RebuildHints();
        }

        void SpawnSprite(Sprite sprite, Vector3 pos, Vector3 scale, Color color)
        {
            var go = new GameObject("HintSprite_" + _sprites.Count);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            _sprites.Add(sr);
        }

        void RebuildHints()
        {
            _manager.Clear();
            _hintEntries.Clear();
            _selectedSprite = -1;
            for (int i = 0; i < _sprites.Count; i++)
            {
                var sr = _sprites[i];
                if (sr == null) continue;
                var id = _manager.AddSpriteBoundsHint(sr, new Color(0.45f, 0.62f, 0.52f, 0.95f), 2f);
                _hintEntries.Add(new HintEntry { Renderer = sr, Id = id });
            }
            RefreshHintBaseVisibility();
        }

        void UpdateSprites()
        {
            if (Input.GetMouseButtonDown(0) && !IsPointerOverUI())
            {
                var cam = Camera.main;
                var wp = cam.ScreenToWorldPoint(Input.mousePosition);
                float ppwu = cam != null && cam.orthographic ? Screen.height / (cam.orthographicSize * 2f) : 0f;
                var id = _manager.Store.HitTest(new float2(wp.x, wp.y), ppwu, r => r.Id != _selectionOverlayId);
                int hit = -1;
                if (id.IsValid)
                {
                    for (int i = 0; i < _hintEntries.Count; i++)
                        if (_hintEntries[i].Id == id) { hit = i; break; }
                }
                _selectedSprite = hit;
                if (hit >= 0) UpdateSelectionOverlay(_hintEntries[hit].Id);
                else ClearSelectionOverlay();
                RefreshHintBaseVisibility();
            }
        }

        void RefreshHintBaseVisibility()
        {
            for (int i = 0; i < _hintEntries.Count; i++)
            {
                var hid = _hintEntries[i].Id;
                bool selected = i == _selectedSprite;
                bool visible = _showHints && !selected;
                _manager.Store.SetVisible(hid, visible);
                if (visible)
                    _manager.Store.SetStyle(hid, GizmoStyle.Stroke(new Color32(102, 148, 118, 220), 2f));
            }
        }

        void BuildEditing()
        {
            var store = _manager.Store;
            AddEntry(store.CreateCircle(new Circle { Center = new float2(-4f, 2f), Radius = 1f }, GizmoStyle.FillAndStroke(new Color32(164, 210, 190, 120), new Color32(74, 132, 96, 255), 2f), 0), GizmoShapeType.Circle, 0);
            AddEntry(store.CreateRectangle(new Rectangle { Center = new float2(0f, 2f), Size = new float2(2.2f, 1.4f), Rotation = 0.3f }, GizmoStyle.Stroke(new Color32(196, 128, 82, 255), 2.5f), 0), GizmoShapeType.Rectangle, 0);
            AddEntry(store.CreatePolygon(new float2[] { new float2(3f, 1f), new float2(5.5f, 1f), new float2(5.5f, 3.2f), new float2(4.2f, 3.2f), new float2(4.2f, 2.2f), new float2(3f, 2.2f) }, GizmoStyle.FillAndStroke(new Color32(248, 206, 170, 120), new Color32(196, 128, 82, 255), 2f), 0), GizmoShapeType.Polygon, 0);
            AddEntry(store.CreatePolyline(new float2[] { new float2(-5f, -2.5f), new float2(-3f, -1f), new float2(-1f, -2.2f), new float2(1f, -0.8f) }, false, GizmoStyle.Stroke(new Color32(116, 164, 206, 255), 2.5f), 1), GizmoShapeType.Polyline, 1);
            AddEntry(store.CreateLine(new Line { Start = new float2(2.5f, -2.8f), End = new float2(6f, -1f) }, GizmoStyle.Stroke(new Color32(184, 152, 206, 255), 2.5f), 1), GizmoShapeType.Line, 1);
        }

        void AddEntry(GizmoId id, GizmoShapeType type, int layer) => _entries.Add(new ShapeEntry { Id = id, Type = type, Layer = layer });

        void UpdateEditing()
        {
            if (Input.GetKeyDown(KeyCode.Delete) && _selectedEdit >= 0 && _selectedEdit < _entries.Count)
            {
                var delId = _entries[_selectedEdit].Id;
                if (delId == _selectionTargetId) ClearSelectionOverlay();
                _manager.Store.Remove(delId);
                _entries.RemoveAt(_selectedEdit);
                _selectedEdit = -1;
            }

            var mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            if (Input.GetMouseButtonDown(0) && !IsPointerOverUI())
            {
                _selectedEdit = FindEditHit(new float2(mouseWorld.x, mouseWorld.y));
                _lastMouseWorld = mouseWorld;
                if (_selectedEdit < 0) ClearSelectionOverlay();
            }
            if (Input.GetMouseButton(0) && _selectedEdit >= 0 && _selectedEdit < _entries.Count && !IsPointerOverUI())
            {
                var delta = mouseWorld - _lastMouseWorld;
                if (delta.sqrMagnitude > 0.000001f)
                {
                    MoveShape(_entries[_selectedEdit], new float2(delta.x, delta.y));
                    _lastMouseWorld = mouseWorld;
                }
            }

            UpdateQuery();
        }

        void SyncEditingSelectionOverlay()
        {
            if (_selectedEdit < 0 || _selectedEdit >= _entries.Count)
            {
                if (_selectionTargetId.IsValid && (_currentPage >= 0 && _pages[_currentPage].id == "editing"))
                    ClearSelectionOverlay();
                return;
            }
            UpdateSelectionOverlay(_entries[_selectedEdit].Id);
        }

        void UpdateQuery()
        {
            var store = _manager.Store;
            if (!_showQuery)
            {
                if (_queryBoxId.IsValid) { store.Remove(_queryBoxId); _queryBoxId = GizmoId.None; }
                _queryResults.Clear();
                return;
            }

            var bounds = new Bounds2D(new float2(-2.5f, -1.5f), new float2(2.5f, 1.5f));
            var rect = new Rectangle { Center = bounds.Center, Size = bounds.Size, Rotation = 0f };
            var style = GizmoStyle.Stroke(new Color32(70, 120, 200, 220), 2f, GizmoStrokeSpace.Screen).WithDash(8f, 5f);
            if (!_queryBoxId.IsValid || !store.Contains(_queryBoxId))
                _queryBoxId = store.CreateRectangle(rect, style, 99, 1000);
            else
            {
                store.SetRectangle(_queryBoxId, rect);
                store.SetStyle(_queryBoxId, style);
            }

            _queryResults.Clear();
            store.Query(bounds, _queryResults, r => r.Id != _queryBoxId && r.Id != _selectionOverlayId);
        }

        void BumpSelectedOrder(int delta)
        {
            if (_selectedEdit < 0 || _selectedEdit >= _entries.Count) return;
            var id = _entries[_selectedEdit].Id;
            if (!_manager.Store.TryGetRecord(id, out var rec)) return;
            _manager.Store.SetOrder(id, rec.Order + delta);
        }

        void RemoveLayer1()
        {
            var store = _manager.Store;
            store.RemoveWhere(r => r.LayerId == 1 && r.Id != _queryBoxId);
            for (int i = _entries.Count - 1; i >= 0; i--)
                if (_entries[i].Layer == 1) _entries.RemoveAt(i);
            if (_selectedEdit >= _entries.Count) _selectedEdit = -1;
        }

        bool TryGetSelected(out GizmoId id, out GizmoRecord rec)
        {
            id = GizmoId.None; rec = default;
            if (_selectedEdit < 0 || _selectedEdit >= _entries.Count) return false;
            id = _entries[_selectedEdit].Id;
            return _manager.Store.TryGetRecord(id, out rec);
        }

        bool GetSelectedFlag(GizmoFlags flag)
        {
            return TryGetSelected(out _, out var rec) && (rec.Flags & flag) != 0;
        }

        void SetSelectedFlag(GizmoFlags flag, bool on)
        {
            if (!TryGetSelected(out var id, out _)) return;
            if (flag == GizmoFlags.Locked) _manager.Store.SetLocked(id, on);
            else if (flag == GizmoFlags.Static) _manager.Store.SetStatic(id, on);
            else if (flag == GizmoFlags.Visible) _manager.Store.SetVisible(id, on);
        }

        void CycleSelectedStrokeColor()
        {
            if (!TryGetSelected(out var id, out _)) return;
            _editColorIndex = (_editColorIndex + 1) % _editColors.Length;
            _manager.Store.SetStrokeColor(id, _editColors[_editColorIndex]);
        }

        void CycleSelectedFillColor()
        {
            if (!TryGetSelected(out var id, out _)) return;
            _editColorIndex = (_editColorIndex + 1) % _editColors.Length;
            var c = _editColors[_editColorIndex];
            _manager.Store.SetFillColor(id, new Color32(c.r, c.g, c.b, 120));
        }

        void BumpSelectedStrokeWidth(float delta)
        {
            if (!TryGetSelected(out var id, out var rec)) return;
            _manager.Store.SetStrokeWidth(id, math.max(0.5f, rec.Style.StrokeWidth + delta));
        }

        void SetSelectedDash()
        {
            if (!TryGetSelected(out var id, out var rec)) return;
            float dash = rec.Style.StrokeSpace == GizmoStrokeSpace.Screen ? 8f : 0.25f;
            float gap = rec.Style.StrokeSpace == GizmoStrokeSpace.Screen ? 5f : 0.15f;
            _manager.Store.SetDash(id, dash, gap);
        }

        void ClearSelectedDash()
        {
            if (!TryGetSelected(out var id, out _)) return;
            _manager.Store.ClearDash(id);
        }

        void SetSelectedLayer(int layer)
        {
            if (!TryGetSelected(out var id, out _)) return;
            _manager.Store.SetLayer(id, layer);
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Id == id)
                {
                    var e = _entries[i];
                    e.Layer = layer;
                    _entries[i] = e;
                    break;
                }
            }
        }

        void ClearSelectionOverlay()
        {
            if (_selectionOverlayId.IsValid && _manager != null)
                _manager.Store.Remove(_selectionOverlayId);
            _selectionOverlayId = GizmoId.None;
            _selectionTargetId = GizmoId.None;
        }

        float SelDashLen() => _selSpace == GizmoStrokeSpace.Screen ? _selScreenDashLens[_selDashLenIndex] : _selWorldDashLens[_selDashLenIndex];
        float SelDashGap() => _selSpace == GizmoStrokeSpace.Screen ? _selScreenDashGaps[_selDashGapIndex] : _selWorldDashGaps[_selDashGapIndex];

        GizmoStyle SelectionStyle()
        {
            float width = _selSpace == GizmoStrokeSpace.Screen ? 3f : 0.06f;
            var s = GizmoStyle.Stroke(new Color32(255, 200, 80, 255), width, _selSpace).WithJoin(GizmoLineJoin.Miter);
            if (_selDash)
                s = s.WithDash(SelDashLen(), SelDashGap());
            return s;
        }

        void UpdateSelectionOverlay(GizmoId target)
        {
            var store = _manager.Store;
            if (!target.IsValid || !store.Contains(target))
            {
                ClearSelectionOverlay();
                return;
            }

            if (_selectionTargetId != target)
            {
                ClearSelectionOverlay();
                _selectionTargetId = target;
            }

            if (!_selectionOverlayId.IsValid || !store.Contains(_selectionOverlayId))
            {
                _selectionOverlayId = CreateOverlayForTarget(target);
                return;
            }

            SyncOverlayToTarget(target, _selectionOverlayId);
        }

        GizmoId CreateOverlayForTarget(GizmoId target)
        {
            var store = _manager.Store;
            if (!store.TryGetRecord(target, out var rec)) return GizmoId.None;
            var style = SelectionStyle();
            const int layer = 1000;
            int order = rec.Order + 1000;

            switch (rec.Type)
            {
                case GizmoShapeType.Circle:
                    if (store.TryGetCircle(target, out var circle)) return store.CreateCircle(circle, style, layer, order);
                    break;
                case GizmoShapeType.Ellipse:
                    if (store.TryGetEllipse(target, out var ellipse)) return store.CreateEllipse(ellipse, style, layer, order);
                    break;
                case GizmoShapeType.Rectangle:
                    if (store.TryGetRectangle(target, out var rect)) return store.CreateRectangle(rect, style, layer, order);
                    break;
                case GizmoShapeType.Triangle:
                    if (store.TryGetTriangle(target, out var tri)) return store.CreateTriangle(tri, style, layer, order);
                    break;
                case GizmoShapeType.Sector:
                    if (store.TryGetSector(target, out var sector)) return store.CreateSector(sector, style, layer, order);
                    break;
                case GizmoShapeType.Line:
                    if (store.TryGetLine(target, out var line)) return store.CreateLine(line, style, layer, order);
                    break;
                case GizmoShapeType.Arc:
                    if (store.TryGetArc(target, out var arc)) return store.CreateArc(arc, style, layer, order);
                    break;
                case GizmoShapeType.Capsule:
                    if (store.TryGetCapsule(target, out var cap)) return store.CreateCapsule(cap, style, layer, order);
                    break;
                case GizmoShapeType.Bezier:
                    if (store.TryGetBezier(target, out var bez)) return store.CreateBezier(bez, style, layer, order);
                    break;
                case GizmoShapeType.RoundedRectangle:
                    if (store.TryGetRoundedRectangle(target, out var rr)) return store.CreateRoundedRectangle(rr, style, layer, order);
                    break;
                case GizmoShapeType.Polygon:
                    if (store.TryGetPolygon(target, out _, out var pr))
                    {
                        var pts = new List<float2>(pr.Count);
                        store.CopyPathVertices(pr, pts);
                        return store.CreatePolygon(pts.ToArray(), style, layer, order);
                    }
                    break;
                case GizmoShapeType.Polyline:
                    if (store.TryGetPolyline(target, out var pl, out var lr))
                    {
                        var pts = new List<float2>(lr.Count);
                        store.CopyPathVertices(lr, pts);
                        return store.CreatePolyline(pts.ToArray(), pl.Closed, style, layer, order);
                    }
                    break;
            }
            return GizmoId.None;
        }

        void SyncOverlayToTarget(GizmoId target, GizmoId overlay)
        {
            var store = _manager.Store;
            if (!store.TryGetRecord(target, out var rec)) { ClearSelectionOverlay(); return; }
            store.SetStyle(overlay, SelectionStyle());
            store.SetOrder(overlay, rec.Order + 1000);
            store.SetLayer(overlay, 1000);

            switch (rec.Type)
            {
                case GizmoShapeType.Circle:
                    if (store.TryGetCircle(target, out var circle)) store.SetCircle(overlay, circle);
                    break;
                case GizmoShapeType.Ellipse:
                    if (store.TryGetEllipse(target, out var ellipse)) store.SetEllipse(overlay, ellipse);
                    break;
                case GizmoShapeType.Rectangle:
                    if (store.TryGetRectangle(target, out var rect)) store.SetRectangle(overlay, rect);
                    break;
                case GizmoShapeType.Triangle:
                    if (store.TryGetTriangle(target, out var tri)) store.SetTriangle(overlay, tri);
                    break;
                case GizmoShapeType.Sector:
                    if (store.TryGetSector(target, out var sector)) store.SetSector(overlay, sector);
                    break;
                case GizmoShapeType.Line:
                    if (store.TryGetLine(target, out var line)) store.SetLine(overlay, line);
                    break;
                case GizmoShapeType.Arc:
                    if (store.TryGetArc(target, out var arc)) store.SetArc(overlay, arc);
                    break;
                case GizmoShapeType.Capsule:
                    if (store.TryGetCapsule(target, out var cap)) store.SetCapsule(overlay, cap);
                    break;
                case GizmoShapeType.Bezier:
                    if (store.TryGetBezier(target, out var bez)) store.SetBezier(overlay, bez);
                    break;
                case GizmoShapeType.RoundedRectangle:
                    if (store.TryGetRoundedRectangle(target, out var rr)) store.SetRoundedRectangle(overlay, rr);
                    break;
                case GizmoShapeType.Polygon:
                    if (store.TryGetPolygon(target, out _, out var pr))
                    {
                        var pts = new List<float2>(pr.Count);
                        store.CopyPathVertices(pr, pts);
                        store.SetPolygonVertices(overlay, pts.ToArray());
                    }
                    break;
                case GizmoShapeType.Polyline:
                    if (store.TryGetPolyline(target, out var pl, out var lr))
                    {
                        var pts = new List<float2>(lr.Count);
                        store.CopyPathVertices(lr, pts);
                        store.SetPolylineVertices(overlay, pts.ToArray(), pl.Closed);
                    }
                    break;
            }
        }

        void RefreshSelectionOverlayStyle()
        {
            if (!_selectionOverlayId.IsValid) return;
            if (_manager.Store.Contains(_selectionOverlayId))
                _manager.Store.SetStyle(_selectionOverlayId, SelectionStyle());
        }

        int FindEditHit(float2 p)
        {
            var cam = Camera.main;
            float ppwu = cam != null && cam.orthographic ? Screen.height / (cam.orthographicSize * 2f) : 0f;
            var id = _manager.Store.HitTest(p, ppwu, r => r.Id != _selectionOverlayId);
            if (!id.IsValid) return -1;
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].Id == id) return i;
            return -1;
        }

        void MoveShape(ShapeEntry entry, float2 delta)
        {
            var store = _manager.Store;
            switch (entry.Type)
            {
                case GizmoShapeType.Circle:
                    if (store.TryGetCircle(entry.Id, out var c)) { c.Center += delta; store.SetCircle(entry.Id, in c); }
                    break;
                case GizmoShapeType.Rectangle:
                    if (store.TryGetRectangle(entry.Id, out var r)) { r.Center += delta; store.SetRectangle(entry.Id, in r); }
                    break;
                case GizmoShapeType.Line:
                    if (store.TryGetLine(entry.Id, out var l)) { l.Start += delta; l.End += delta; store.SetLine(entry.Id, in l); }
                    break;
                case GizmoShapeType.Polygon:
                    if (store.TryGetPolygon(entry.Id, out _, out var pr))
                    {
                        var pts = new List<float2>(pr.Count);
                        store.CopyPathVertices(pr, pts);
                        for (int i = 0; i < pts.Count; i++) pts[i] += delta;
                        store.SetPolygonVertices(entry.Id, pts.ToArray());
                    }
                    break;
                case GizmoShapeType.Polyline:
                    if (store.TryGetPolyline(entry.Id, out var pl, out var lr))
                    {
                        var pts = new List<float2>(lr.Count);
                        store.CopyPathVertices(lr, pts);
                        for (int i = 0; i < pts.Count; i++) pts[i] += delta;
                        store.SetPolylineVertices(entry.Id, pts.ToArray(), pl.Closed);
                    }
                    break;
            }
        }

        void BuildControls()
        {
            if (controlsContent == null) return;
            foreach (Transform c in controlsContent) DestroyObj(c.gameObject);
            if (_currentPage < 0) return;
            string id = _pages[_currentPage].id;
            switch (id)
            {
                case "quickstart":
                    CreateHint("Minimal example with no parameters.\nUse MMB drag, mouse wheel, and R to control camera.");
                    break;
                case "gallery":
                    CreateEnumControl("Fill", new[] { "Off", "On" }, () => _showFill ? 1 : 0, v => { _showFill = v == 1; if (!_showFill && !_showStroke) _showStroke = true; RebuildPage(); BuildControls(); });
                    CreateEnumControl("Stroke", new[] { "Off", "On" }, () => _showStroke ? 1 : 0, v => { _showStroke = v == 1; if (!_showFill && !_showStroke) _showFill = true; RebuildPage(); BuildControls(); });
                    CreateEnumControl("Space", new[] { "Screen", "World" }, () => _strokeSpace == GizmoStrokeSpace.Screen ? 0 : 1, v => { _strokeSpace = v == 0 ? GizmoStrokeSpace.Screen : GizmoStrokeSpace.World; _widthIndex = 1; _dashLenIndex = 1; _dashGapIndex = 1; _dashOffsetIndex = 0; RebuildPage(); BuildControls(); });
                    string[] widthLabels = _strokeSpace == GizmoStrokeSpace.Screen ? new[] { "1px", "2px", "4px" } : new[] { "0.02", "0.05", "0.1" };
                    CreateEnumControl("Width", widthLabels, () => _widthIndex, v => { _widthIndex = v; RebuildPage(); BuildControls(); });
                    CreateEnumControl("Dash", new[] { "Off", "On" }, () => _dashEnabled ? 1 : 0, v => { _dashEnabled = v == 1; RebuildPage(); BuildControls(); });
                    if (_dashEnabled)
                    {
                        string[] lenLabels = _strokeSpace == GizmoStrokeSpace.Screen ? new[] { "4px", "8px", "12px" } : new[] { "0.1", "0.25", "0.4" };
                        string[] gapLabels = _strokeSpace == GizmoStrokeSpace.Screen ? new[] { "3px", "5px", "8px" } : new[] { "0.08", "0.15", "0.25" };
                        string[] offLabels = _strokeSpace == GizmoStrokeSpace.Screen ? new[] { "0", "2px", "4px" } : new[] { "0", "0.05", "0.1" };
                        CreateEnumControl("DashLen", lenLabels, () => _dashLenIndex, v => { _dashLenIndex = v; RebuildPage(); BuildControls(); });
                        CreateEnumControl("DashGap", gapLabels, () => _dashGapIndex, v => { _dashGapIndex = v; RebuildPage(); BuildControls(); });
                        CreateEnumControl("DashOff", offLabels, () => _dashOffsetIndex, v => { _dashOffsetIndex = v; RebuildPage(); BuildControls(); });
                    }
                    CreateEnumControl("Join", new[] { "Simple", "Miter", "Round", "Bevel" }, () => _joinIndex, v => { _joinIndex = v; RebuildPage(); BuildControls(); });
                    CreateEnumControl("EndCap", new[] { "None", "Square", "Round" }, () => _endCapIndex, v => { _endCapIndex = v; RebuildPage(); BuildControls(); });
                    string unit = _strokeSpace == GizmoStrokeSpace.Screen ? "px" : "world units";
                    CreateHint($"All built-in shapes. Stroke/dash in {unit}. Shapes-native: DashOffset, EndCap, Join.");
                    break;
                case "sprites":
                    CreateEnumControl("Hints", new[] { "Off", "On" }, () => _showHints ? 1 : 0, v => { _showHints = v == 1; RefreshHintBaseVisibility(); BuildControls(); });
                    CreateActionButton("Rebuild Hints", () => { RebuildHints(); BuildControls(); });
                    CreateSelectionControls();
                    CreateHint("Left click a sprite to select it. Selected base border is hidden; selection overlay is shown.");
                    break;
                case "editing":
                    CreateEnumControl("Culling", new[] { "Off", "On" }, () => _manager.UseCameraCulling ? 1 : 0, v => { _manager.UseCameraCulling = v == 1; BuildControls(); });
                    CreateEnumControl("Padding", new[] { "0", "1", "3" }, () => _manager.CullingPadding <= 0f ? 0 : (_manager.CullingPadding <= 1f ? 1 : 2), v => { _manager.CullingPadding = v == 0 ? 0f : (v == 1 ? 1f : 3f); BuildControls(); });
                    CreateEnumControl("Cull Cam", new[] { "Self", "Main" }, () => _useAltCullingCamera ? 1 : 0, v => { _useAltCullingCamera = v == 1; _manager.CullingCamera = _useAltCullingCamera ? Camera.main : GetComponent<Camera>(); BuildControls(); });
                    CreateEnumControl("Layer 1", new[] { "Hidden", "Visible" }, () => _layer1Visible ? 1 : 0, v => {
                        _layer1Visible = v == 1;
                        for (int i = 0; i < _entries.Count; i++)
                            if (_entries[i].Layer == 1) _manager.Store.SetVisible(_entries[i].Id, _layer1Visible);
                        BuildControls();
                    });
                    CreateEnumControl("Query", new[] { "Off", "On" }, () => _showQuery ? 1 : 0, v => { _showQuery = v == 1; UpdateQuery(); BuildControls(); });
                    CreateEnumControl("Draw", new[] { "Off", "On" }, () => _manager.DrawOnUpdate ? 1 : 0, v => { _manager.DrawOnUpdate = v == 1; BuildControls(); });
                    CreateActionButton("Stroke Color (Sel)", () => { CycleSelectedStrokeColor(); BuildControls(); });
                    CreateActionButton("Fill Color (Sel)", () => { CycleSelectedFillColor(); BuildControls(); });
                    CreateActionButton("Stroke Width +1 (Sel)", () => { BumpSelectedStrokeWidth(1f); BuildControls(); });
                    CreateActionButton("Stroke Width -1 (Sel)", () => { BumpSelectedStrokeWidth(-1f); BuildControls(); });
                    CreateEnumControl("Locked", new[] { "Off", "On" }, () => GetSelectedFlag(GizmoFlags.Locked) ? 1 : 0, v => { SetSelectedFlag(GizmoFlags.Locked, v == 1); BuildControls(); });
                    CreateEnumControl("Static", new[] { "Off", "On" }, () => GetSelectedFlag(GizmoFlags.Static) ? 1 : 0, v => { SetSelectedFlag(GizmoFlags.Static, v == 1); BuildControls(); });
                    CreateActionButton("Order +1 (Selected)", () => { BumpSelectedOrder(1); BuildControls(); });
                    CreateActionButton("Order -1 (Selected)", () => { BumpSelectedOrder(-1); BuildControls(); });
                    CreateActionButton("SetDash (Selected)", () => { SetSelectedDash(); BuildControls(); });
                    CreateActionButton("ClearDash (Selected)", () => { ClearSelectedDash(); BuildControls(); });
                    CreateActionButton("Layer 0 (Selected)", () => { SetSelectedLayer(0); BuildControls(); });
                    CreateActionButton("Layer 1 (Selected)", () => { SetSelectedLayer(1); BuildControls(); });
                    CreateActionButton("Remove Layer 1", () => { RemoveLayer1(); BuildControls(); });
                    CreateActionButton("Reset Scene", () => { RebuildPage(); BuildControls(); });
                    CreateSelectionControls();
                    CreateHint("Drag to move. Delete removes selected. Selection outline is dashed/animated. Locked/Static are data flags.");
                    break;
            }
        }

        void UpdateStats()
        {
            if (statsText == null) return;
            string id = _currentPage >= 0 ? _pages[_currentPage].id : "";
            string extra = "";
            if (id == "sprites") extra = $"Sprites: {_sprites.Count}  Selected: {(_selectedSprite >= 0 ? _selectedSprite.ToString() : "none")}  Visible: {_showHints}\n";
            else if (id == "editing")
            {
                string sel = _selectedEdit >= 0 && _selectedEdit < _entries.Count ? _entries[_selectedEdit].Type.ToString() : "none";
                string flags = "";
                if (TryGetSelected(out _, out var rec))
                    flags = $"  L:{(((rec.Flags & GizmoFlags.Locked) != 0) ? "Y" : "N")} S:{(((rec.Flags & GizmoFlags.Static) != 0) ? "Y" : "N")} O:{rec.Order}";
                extra = $"Selected: {sel}{flags}\n";
                extra += $"Culling: {_manager.UseCameraCulling}  Pad: {_manager.CullingPadding:0.#}  Layer1: {_layer1Visible}\n";
                extra += $"Query: {(_showQuery ? "On" : "Off")} Hits: {_queryResults.Count}  Draw: {_manager.DrawOnUpdate}  Events C/R/U: {_createdCount}/{_removedCount}/{_changedCount}\n";
            }
            extra += $"Drawn: {_manager.LastDrawnCount}  Culled: {_manager.LastCulledCount}  Total: {_manager.LastTotalCount}\n";
            statsText.text =
                extra +
                $"Store count: {_manager.Store.Count}  Version: {_manager.Store.Version}\n" +
                $"Camera: orthoSize={GetComponent<Camera>().orthographicSize:F2}\n" +
                "MMB/Wheel/R: camera";
        }

        bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        void EnsureUI()
        {
            EnsureEventSystem();
            BindSceneUI();
            if (uiRoot != null && navContent != null && controlsContent != null && titleText != null && descText != null && statsText != null)
            {
                BuildNavButtons();
                BuildControls();
                return;
            }
            BuildFallbackUI();
            BuildNavButtons();
            BuildControls();
        }

        void BindSceneUI()
        {
            if (uiRoot == null)
            {
                var found = GameObject.Find("DemoUI");
                if (found != null) uiRoot = found;
            }
            if (uiRoot == null) return;

            if (navContent == null) navContent = FindChildRect(uiRoot.transform, "NavContent");
            if (controlsContent == null) controlsContent = FindChildRect(uiRoot.transform, "ControlsContent");
            if (titleText == null) titleText = FindChildTmp(uiRoot.transform, "TitleText");
            if (descText == null) descText = FindChildTmp(uiRoot.transform, "DescText");
            if (statsText == null) statsText = FindChildTmp(uiRoot.transform, "StatsText");
        }

        static RectTransform FindChildRect(Transform root, string name)
        {
            var t = FindChild(root, name);
            return t != null ? t.GetComponent<RectTransform>() : null;
        }

        static TextMeshProUGUI FindChildTmp(Transform root, string name)
        {
            var t = FindChild(root, name);
            return t != null ? t.GetComponent<TextMeshProUGUI>() : null;
        }

        static Transform FindChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void BuildFallbackUI()
        {
            var canvasGO = new GameObject("DemoUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            uiRoot = canvasGO;
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var root = canvasGO.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = Vector2.zero; root.offsetMax = Vector2.zero;

            var hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 12, 12, 12);
            hlg.spacing = 12;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = true;

            // Left nav
            var left = CreatePanel(root, "LeftNav", Slate2, true);
            var leftLE = left.gameObject.AddComponent<LayoutElement>();
            leftLE.preferredWidth = 260; leftLE.flexibleWidth = 0; leftLE.flexibleHeight = 1;
            var leftVLG = left.gameObject.AddComponent<VerticalLayoutGroup>();
            leftVLG.padding = new RectOffset(12, 12, 12, 12); leftVLG.spacing = 8;
            leftVLG.childControlWidth = true; leftVLG.childControlHeight = true;
            leftVLG.childForceExpandWidth = true; leftVLG.childForceExpandHeight = false;

            var navTitle = CreateText(left, "NavTitle", "RuntimeGizmos2D", 20, FontStyles.Bold, Slate12, TextAlignmentOptions.Left);
            AddLE(navTitle.gameObject, -1, -1, 1, -1, 32, 0);

            var navScroll = CreateScroll(left, "NavScroll");
            AddLE(navScroll.scroll.gameObject, -1, -1, 1, -1, -1, 1);
            navContent = navScroll.content;
            navContent.name = "NavContent";

            // Middle spacer
            var middle = new GameObject("Middle", typeof(RectTransform), typeof(LayoutElement));
            middle.transform.SetParent(root, false);
            var midLE = middle.GetComponent<LayoutElement>();
            midLE.flexibleWidth = 1; midLE.flexibleHeight = 1;

            // Right panel
            var right = CreatePanel(root, "RightInfo", Slate2, true);
            var rightLE = right.gameObject.AddComponent<LayoutElement>();
            rightLE.preferredWidth = 360; rightLE.flexibleWidth = 0; rightLE.flexibleHeight = 1;
            var rightVLG = right.gameObject.AddComponent<VerticalLayoutGroup>();
            rightVLG.padding = new RectOffset(16, 16, 16, 16); rightVLG.spacing = 8;
            rightVLG.childControlWidth = true; rightVLG.childControlHeight = true;
            rightVLG.childForceExpandWidth = true; rightVLG.childForceExpandHeight = false;

            titleText = CreateText(right, "TitleText", "", 22, FontStyles.Bold, Slate12, TextAlignmentOptions.TopLeft);
            AddLE(titleText.gameObject, -1, -1, 1, -1, 34, 0);

            descText = CreateText(right, "DescText", "", 14, FontStyles.Normal, Slate11, TextAlignmentOptions.TopLeft);
            descText.enableWordWrapping = true;
            descText.overflowMode = TextOverflowModes.Overflow;
            AddLE(descText.gameObject, -1, -1, 1, 80, 160, 0);

            var ctrlTitle = CreateText(right, "CtrlTitle", "Parameters", 15, FontStyles.Bold, Slate12, TextAlignmentOptions.Left);
            AddLE(ctrlTitle.gameObject, -1, -1, 1, -1, 26, 0);

            var ctrlScroll = CreateScroll(right, "CtrlScroll", withScrollbar: true);
            AddLE(ctrlScroll.scroll.gameObject, -1, -1, 1, 120, -1, 1);
            ctrlScroll.scroll.gameObject.AddComponent<RectMask2D>();
            controlsContent = ctrlScroll.content;
            controlsContent.name = "ControlsContent";

            statsText = CreateText(right, "StatsText", "", 12, FontStyles.Normal, Grass11, TextAlignmentOptions.TopLeft);
            statsText.enableWordWrapping = true;
            statsText.overflowMode = TextOverflowModes.Overflow;
            AddLE(statsText.gameObject, -1, -1, 1, 72, 96, 0);
        }

        void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            if (!Application.isPlaying) es.hideFlags = HideFlags.DontSaveInEditor;
        }

        void BuildNavButtons()
        {
            if (navContent == null) return;
            foreach (Transform c in navContent) DestroyObj(c.gameObject);
            _navButtons.Clear();
            for (int i = 0; i < _pages.Length; i++)
            {
                int idx = i;
                var btnGO = new GameObject(_pages[i].id, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                btnGO.transform.SetParent(navContent, false);
                btnGO.GetComponent<LayoutElement>().preferredHeight = 40;
                var img = btnGO.GetComponent<Image>(); img.color = Slate3;
                AddBorder(btnGO, Slate6);
                var btn = btnGO.GetComponent<Button>();
                btn.targetGraphic = img;
                var colors = btn.colors;
                colors.normalColor = Slate3; colors.highlightedColor = Slate4; colors.selectedColor = Grass9; colors.pressedColor = Grass9;
                colors.colorMultiplier = 1f; colors.fadeDuration = 0.05f;
                btn.colors = colors;
                btn.onClick.AddListener(() => SelectPage(idx));

                var txt = CreateText(btnGO.GetComponent<RectTransform>(), "Label", _pages[i].title, 15, FontStyles.Normal, Slate12, TextAlignmentOptions.MidlineLeft);
                txt.enableWordWrapping = false;
                var tr = txt.GetComponent<RectTransform>();
                tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(12, 0); tr.offsetMax = new Vector2(-12, 0);
                _navButtons.Add(btn);
            }
        }

        void CreateSelectionControls()
        {
            CreateEnumControl("Sel Space", new[] { "Screen", "World" }, () => _selSpace == GizmoStrokeSpace.Screen ? 0 : 1, v =>
            {
                _selSpace = v == 0 ? GizmoStrokeSpace.Screen : GizmoStrokeSpace.World;
                _selDashLenIndex = 1; _selDashGapIndex = 1;
                RefreshSelectionOverlayStyle();
                BuildControls();
            });
            CreateEnumControl("Sel Dash", new[] { "Off", "On" }, () => _selDash ? 1 : 0, v => { _selDash = v == 1; RefreshSelectionOverlayStyle(); BuildControls(); });
            if (_selDash)
            {
                string[] lenLabels = _selSpace == GizmoStrokeSpace.Screen ? new[] { "4px", "8px", "12px" } : new[] { "0.1", "0.25", "0.4" };
                string[] gapLabels = _selSpace == GizmoStrokeSpace.Screen ? new[] { "3px", "6px", "10px" } : new[] { "0.05", "0.12", "0.2" };
                CreateEnumControl("DashLen", lenLabels, () => _selDashLenIndex, v => { _selDashLenIndex = v; RefreshSelectionOverlayStyle(); BuildControls(); });
                CreateEnumControl("DashGap", gapLabels, () => _selDashGapIndex, v => { _selDashGapIndex = v; RefreshSelectionOverlayStyle(); BuildControls(); });
            }
        }

        void CreateHint(string text)
        {
            var go = new GameObject("Hint", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(controlsContent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = 40; le.preferredHeight = -1; le.flexibleWidth = 1;
            var t = go.GetComponent<TextMeshProUGUI>();
            ApplyTmp(t);
            t.fontSize = 13; t.color = Slate11; t.alignment = TextAlignmentOptions.TopLeft;
            t.enableWordWrapping = true; t.overflowMode = TextOverflowModes.Overflow;
            t.text = text;
        }

        void CreateActionButton(string label, Action onClick)
        {
            var row = CreateRow(label);
            CreateSmallButton(row, label, onClick, 160f);
        }

        void CreateEnumControl(string label, string[] options, Func<int> get, Action<int> set)
        {
            var row = CreateRow(label);
            for (int i = 0; i < options.Length; i++)
            {
                int idx = i;
                bool selected = get() == idx;
                var btn = CreateSmallButton(row, options[i], () => set(idx), Mathf.Max(52, options[i].Length * 10 + 16));
                var img = btn.GetComponent<Image>();
                if (img != null) img.color = selected ? Grass9 : Slate3;
                var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.color = selected ? White : Slate12;
            }
        }

        RectTransform CreateRow(string label)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(controlsContent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = 32; le.preferredHeight = 32; le.flexibleWidth = 1;
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6; hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = true;
            hlg.padding = new RectOffset(0, 0, 0, 0);

            var lbl = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            lbl.transform.SetParent(go.transform, false);
            lbl.GetComponent<LayoutElement>().preferredWidth = 72;
            var t = lbl.GetComponent<TextMeshProUGUI>();
            ApplyTmp(t);
            t.text = label; t.fontSize = 13; t.color = Slate11; t.alignment = TextAlignmentOptions.MidlineLeft;
            t.enableWordWrapping = false;
            return go.GetComponent<RectTransform>();
        }

        Button CreateSmallButton(RectTransform parent, string text, Action onClick, float width = 56f)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width; le.preferredHeight = 28;
            var img = go.GetComponent<Image>(); img.color = Slate3;
            AddBorder(go, Slate6);
            var btn = go.GetComponent<Button>(); btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Slate3; colors.highlightedColor = Slate4; colors.selectedColor = Grass9; colors.pressedColor = Grass9;
            colors.fadeDuration = 0.05f; colors.colorMultiplier = 1f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick());
            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(go.transform, false);
            var rt = txtGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var txt = txtGO.GetComponent<TextMeshProUGUI>();
            ApplyTmp(txt);
            txt.text = text; txt.fontSize = 12; txt.color = Slate12; txt.alignment = TextAlignmentOptions.Center;
            txt.enableWordWrapping = false;
            return btn;
        }

        static LayoutElement AddLE(GameObject go, float minW = -1, float prefW = -1, float flexW = -1, float minH = -1, float prefH = -1, float flexH = -1)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (minW >= 0) le.minWidth = minW;
            if (prefW >= 0) le.preferredWidth = prefW;
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (minH >= 0) le.minHeight = minH;
            if (prefH >= 0) le.preferredHeight = prefH;
            if (flexH >= 0) le.flexibleHeight = flexH;
            return le;
        }

        static RectTransform CreatePanel(RectTransform parent, string name, Color color, bool border)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            if (border) AddBorder(go, Slate6);
            return go.GetComponent<RectTransform>();
        }

        static void AddBorder(GameObject go, Color c)
        {
            var o = go.GetComponent<Outline>();
            if (o == null) o = go.AddComponent<Outline>();
            o.effectColor = c; o.effectDistance = new Vector2(1, -1); o.useGraphicAlpha = false;
        }

        static TextMeshProUGUI CreateText(RectTransform parent, string name, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            ApplyTmp(t);
            t.text = text; t.fontSize = size; t.fontStyle = style; t.color = color; t.alignment = align;
            t.enableWordWrapping = true; t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        static void ApplyTmp(TextMeshProUGUI t)
        {
            if (_font == null) _font = TMP_Settings.defaultFontAsset;
            if (_font == null) _font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (_font != null) t.font = _font;
        }

        static (ScrollRect scroll, RectTransform content) CreateScroll(RectTransform parent, string name, bool withScrollbar = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0, 0, 0, 0);

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewport.transform.SetParent(go.transform, false);
            var vrt = viewport.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one; vrt.offsetMin = Vector2.zero; vrt.offsetMax = withScrollbar ? new Vector2(-8, 0) : Vector2.zero;
            viewport.GetComponent<Image>().color = Color.white;

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 1);
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6; vlg.childControlHeight = true; vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            var csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = go.GetComponent<ScrollRect>();
            sr.viewport = vrt; sr.content = crt; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped;

            if (withScrollbar)
            {
                var sbGo = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
                sbGo.transform.SetParent(go.transform, false);
                var sbRt = sbGo.GetComponent<RectTransform>();
                sbRt.anchorMin = new Vector2(1, 0); sbRt.anchorMax = new Vector2(1, 1);
                sbRt.pivot = new Vector2(1, 1); sbRt.sizeDelta = new Vector2(8, 0); sbRt.anchoredPosition = Vector2.zero;
                sbGo.GetComponent<Image>().color = new Color32(63, 63, 70, 255);

                var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
                handle.transform.SetParent(sbGo.transform, false);
                var hrt = handle.GetComponent<RectTransform>();
                hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one; hrt.offsetMin = new Vector2(1, 1); hrt.offsetMax = new Vector2(-1, -1);
                handle.GetComponent<Image>().color = new Color32(190, 190, 200, 255);

                var sb = sbGo.GetComponent<Scrollbar>();
                sb.direction = Scrollbar.Direction.BottomToTop;
                sb.targetGraphic = handle.GetComponent<Image>();
                sb.handleRect = hrt;
                sb.value = 1f;
                sr.verticalScrollbar = sb;
                sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            }
            return (sr, crt);
        }

        void DestroyObj(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
        }
    }
}
