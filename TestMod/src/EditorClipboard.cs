using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace TestMod
{
    internal static partial class EditorClipboard
    {
        internal const EditorMode Mode = (EditorMode)10420;
        private static readonly FieldInfo Selected = AccessTools.Field(typeof(LevelEditorGUI), "hasSelectedSquare");
        private static readonly FieldInfo Origin = AccessTools.Field(typeof(LevelEditorGUI), "squareOrigin");
        private static readonly FieldInfo End = AccessTools.Field(typeof(LevelEditorGUI), "squareEnd");
        private static readonly FieldInfo Indicator = AccessTools.Field(typeof(LevelEditorGUI), "activeSelectionIndicator");
        private static readonly FieldInfo ModeField = AccessTools.Field(typeof(LevelEditorGUI), "mode");
        private static readonly FieldInfo ControlWidth = AccessTools.Field(typeof(LevelEditorGUI), "controlWidth");
        private static readonly MethodInfo SetMode = AccessTools.Method(typeof(LevelEditorGUI), "SetMode", null, null);
        private static readonly MethodInfo RefreshBlock = AccessTools.Method(typeof(LevelEditorGUI), "RefreshBlock", null, null);
        private static EditorClipboardStore _store;
        private static string[] _files;
        private static string _name = "", _search = "", _status = "", _deletePath;
        private enum MessageKind { Info, Success, Error }
        private static MessageKind _statusKind;
        private static EditorClipboardData _pending;
        private static MapData _pendingMap;
        private sealed class SelectionArea
        {
            internal int Left, Bottom, Width, Height;
            internal SelectionIndicator Indicator;
        }
        private static readonly List<SelectionArea> Areas = new List<SelectionArea>();
        private static MapData _selectionMap;
        private static GridPoint _dragOrigin, _dragEnd;
        private static bool _subtractDrag, _dragReleased, _selectionAlt, _selectionControl;
        private enum ClipboardCursor { Arrow, Select, Add, Remove }
        private static ClipboardCursor _clipboardCursor;
        private static readonly Dictionary<GUIStyle, GUIStyle> TabStyles = new Dictionary<GUIStyle, GUIStyle>();
        private static GUIStyle _textFieldSource, _textFieldStyle;

        private static GUIStyle ClipboardTextFieldStyle
        {
            get
            {
                if (_textFieldSource != GUI.skin.textField)
                {
                    _textFieldSource = GUI.skin.textField;
                    _textFieldStyle = new GUIStyle(_textFieldSource) { fixedWidth = 0f, stretchWidth = true };
                }
                return _textFieldStyle;
            }
        }

        private static EditorMode CurrentMode
        {
            get { return (EditorMode)ModeField.GetValue(null); }
        }

        private static EditorClipboardStore Store
        {
            get { return _store ?? (_store = new EditorClipboardStore(Path.Combine(Plugin.ModEntry.Path, "EditorClipboard"))); }
        }

        private static string Text(string chinese, string english)
        {
            return Plugin.IsChinese() ? chinese : english;
        }

        // Inserted after FILE, inside the native navigation row.
        internal static void DrawTab(LevelEditorGUI editor)
        {
            if (!Map.isEditing || Map.MapData == null) return;
            if (TabButton(Text("剪贴板", "CLIPBOARD"),
                CurrentMode == Mode ? editor.skin.customStyles[3] : editor.skin.button, new GUILayoutOption[0]))
            {
                if (CurrentMode != Mode) SyncSelection(editor);
                AccessTools.Field(typeof(LevelEditorGUI), "placingSquare").SetValue(editor, false);
                AccessTools.Field(typeof(LevelEditorGUI), "draggingSelection").SetValue(editor, false);
                var hover = (DoodadInfo)AccessTools.Field(typeof(LevelEditorGUI), "hoverDoodadInfo").GetValue(editor);
                if (hover != null && hover.entity != null) UnityEngine.Object.Destroy(hover.entity);
                SetMode.Invoke(editor, new object[] { Mode });
                GUI.FocusControl(null);
            }
        }

        internal static bool TabButton(string label, GUIStyle source, GUILayoutOption[] options)
        {
            GUIStyle style;
            if (!TabStyles.TryGetValue(source, out style))
            {
                style = new GUIStyle(source) { margin = new RectOffset(2, 2, 2, 2),
                    padding = new RectOffset(6, 6, 4, 4), fixedHeight = 30f, stretchWidth = true };
                TabStyles.Add(source, style);
            }
            return GUILayout.Button(label, style, options);
        }

        internal static void DrawMenu(LevelEditorGUI editor)
        {
            if (CurrentMode != Mode) return;
            EnsureLibrary();
            if (_clearTextFocus) { GUI.FocusControl(null); _clearTextFocus = false; }
            GUILayout.Label(Text("Alt＋左键拖动来框选。Ctrl＋左键拖动，取消框内的部分；单击取消一格。Ctrl+D 清空全部；Ctrl+Z 撤销剪切／粘贴。", "Alt + left-drag selects. Ctrl + left-drag deselects that part; Ctrl-click deselects one cell. Ctrl+D clears all; Ctrl+Z undoes cut/paste."));
            GUILayout.Label(Text("Ctrl+C 复制、Ctrl+X 剪切、Ctrl+V 跟随鼠标预览，左键放置；完成操作后自动记入带预览的历史。",
                "Ctrl+C copies, Ctrl+X cuts, Ctrl+V previews at the mouse; left-click to place. Completed operations are kept in history with previews."));
            GUILayout.Space(5f);
            GridPoint bottomLeft;
            int width, height;
            var hasSelection = GetAreaBounds(out bottomLeft, out width, out height);
            GUILayout.Label(hasSelection ? Text("当前选区：", "Selection: ") + Areas.Count + Text(" 个区域，", " areas, ") + width + " × " + height :
                Text("按住 Alt，在地图内用左键拖动选择区域。", "Hold Alt and left-drag on the map to select an area."));
            DrawStatus();
            GUI.SetNextControlName("ClipboardName");
            var name = GUILayout.TextField(_name, 80, ClipboardTextFieldStyle, GUILayout.ExpandWidth(true));
            if (name != _name) _status = "";
            _name = name;
            var enabled = GUI.enabled;
            GUILayout.BeginHorizontal();
            GUI.enabled = enabled && (_selectedSavedPath != null || (hasSelection && _pending == null && _dragOrigin == null));
            if (GUILayout.Button(_selectedSavedPath == null ? Text("新增收藏", "Add selection to saved") : Text("重命名", "Rename")))
                Run(delegate { if (_selectedSavedPath == null) SaveNamedSelection(); else RenameSelected(); });
            GUI.enabled = enabled;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Text("刷新", "Refresh"))) Run(delegate { RefreshLibrary(); });
            if (GUILayout.Button(Text("打开保存目录", "Open folder")))
                Run(delegate { Directory.CreateDirectory(Store.DirectoryPath); Application.OpenURL(new Uri(Store.DirectoryPath + Path.DirectorySeparatorChar).AbsoluteUri); });
            GUILayout.EndHorizontal();
            GUILayout.Label(_temporary == null ? Text("临时剪贴板：空", "Temporary clipboard: empty") :
                Text("临时剪贴板：", "Temporary clipboard: ") + _temporary.Width + " × " + _temporary.Height);
            if (_pending != null)
            {
                GUILayout.Label(_pending.Width + " × " + _pending.Height +
                    Text("\n左键放下，右键或 Esc 取消。\n框里的空白也会贴过去，擦掉落点原来的地面和背景。多次框选之间没选中的地方不会改动。落点原有的物件不会删除。", "\nLeft-click to place; right-click or Esc to cancel.\nEmpty spaces inside your selection erase the ground and background where you paste. Places between separate selections stay unchanged. Objects already there stay in place."));
                if (GUILayout.Button(Text("取消放置", "Cancel paste"))) Cancel(editor);
            }
            DrawLibrary(editor);
            var focus = GUI.GetNameOfFocusedControl();
            _textEditing = focus == "ClipboardName" || focus == "ClipboardSearch";
        }

        internal static void HandleSelectionInput(LevelEditorGUI editor)
        {
            if (CurrentMode != Mode || !Map.isEditing || Map.MapData == null || !Application.isFocused || UnityModManager.UI.Instance.Opened) return;
            var input = Event.current;
            if (input.type == EventType.KeyDown || input.type == EventType.KeyUp || input.isMouse)
            {
                _selectionAlt = input.alt;
                _selectionControl = input.control;
                if (input.type == EventType.KeyUp)
                {
                    if (input.keyCode == KeyCode.LeftAlt || input.keyCode == KeyCode.RightAlt) _selectionAlt = false;
                    if (input.keyCode == KeyCode.LeftControl || input.keyCode == KeyCode.RightControl) _selectionControl = false;
                }
            }
            var mouse = input.mousePosition;
            var overMap = mouse.x >= 0 && mouse.x < Screen.width * (1f - (float)ControlWidth.GetValue(null)) && mouse.y >= 0 && mouse.y < Screen.height;
            if (_dragOrigin != null && input.type == EventType.MouseUp && input.button == 0)
            {
                if (overMap) _dragEnd = SelectionPoint(mouse);
                _dragReleased = true;
                input.Use();
                return;
            }
            if (!overMap || input.type != EventType.MouseDown || input.button != 0 || (!input.alt && !input.control)) return;
            Cancel(editor);
            _selectedSavedPath = null;
            _dragOrigin = SelectionPoint(mouse);
            _dragEnd = new GridPoint(_dragOrigin.collumn, _dragOrigin.row);
            _subtractDrag = input.control;
            _dragReleased = false;
            // Capture the gesture before releasing text focus, which can reset Unity's held keys.
            GUI.FocusControl(null);
            _textEditing = _clearTextFocus = false;
            input.Use();
        }

        private static GridPoint SelectionPoint(Vector2 mouse)
        {
            var world = Camera.main.ScreenToWorldPoint(new Vector3(mouse.x, Screen.height - mouse.y, 0f));
            return new GridPoint(Mathf.Clamp(Map.GetCollumn(world.x), 0, Map.Width - 1), Mathf.Clamp(Map.GetRow(world.y), 0, Map.Height - 1));
        }

        private static bool GetSelection(LevelEditorGUI editor, out GridPoint bottomLeft, out int width, out int height)
        {
            bottomLeft = null;
            width = height = 0;
            if (Map.MapData == null || !(bool)Selected.GetValue(editor)) return false;
            var origin = (GridPoint)Origin.GetValue(editor);
            var end = (GridPoint)End.GetValue(editor);
            if (origin == null || end == null) return false;
            var left = Mathf.Clamp(System.Math.Min(origin.collumn, end.collumn), 0, Map.Width - 1);
            var bottom = Mathf.Clamp(System.Math.Min(origin.row, end.row), 0, Map.Height - 1);
            bottomLeft = new GridPoint(left, bottom);
            width = Mathf.Clamp(System.Math.Max(origin.collumn, end.collumn), 0, Map.Width - 1) - left + 1;
            height = Mathf.Clamp(System.Math.Max(origin.row, end.row), 0, Map.Height - 1) - bottom + 1;
            return true;
        }

        private static void SyncSelection(LevelEditorGUI editor)
        {
            GridPoint point;
            int width, height;
            var selected = GetSelection(editor, out point, out width, out height);
            var last = Areas.Count == 0 ? null : Areas[Areas.Count - 1];
            if (_selectionMap == Map.MapData && selected && last != null && last.Left == point.collumn &&
                last.Bottom == point.row && last.Width == width && last.Height == height) return;
            ClearAreas();
            _selectionMap = Map.MapData;
            if (selected) AddArea(editor, point.collumn, point.row, width, height);
        }

        private static void AddArea(LevelEditorGUI editor, int left, int bottom, int width, int height)
        {
            _selectedSavedPath = null;
            var prefab = (SelectionIndicator)AccessTools.Field(typeof(LevelEditorGUI), "SelectionIndicatorPrefab").GetValue(editor);
            var indicator = UnityEngine.Object.Instantiate(prefab);
            indicator.name = "TestMod Clipboard Selection";
            Areas.Add(new SelectionArea { Left = left, Bottom = bottom, Width = width, Height = height, Indicator = indicator });
        }

        private static bool GetAreaBounds(out GridPoint point, out int width, out int height)
        {
            point = null;
            width = height = 0;
            if (Areas.Count == 0) return false;
            var left = Map.Width;
            var bottom = Map.Height;
            var right = 0;
            var top = 0;
            foreach (var area in Areas)
            {
                left = System.Math.Min(left, area.Left);
                bottom = System.Math.Min(bottom, area.Bottom);
                right = System.Math.Max(right, area.Left + area.Width);
                top = System.Math.Max(top, area.Bottom + area.Height);
            }
            point = new GridPoint(left, bottom);
            width = right - left;
            height = top - bottom;
            return true;
        }

        private static EditorClipboardData CaptureAreas(MapData map)
        {
            GridPoint point;
            int width, height;
            GetAreaBounds(out point, out width, out height);
            var data = Capture(map, point.collumn, point.row, width, height);
            if (Areas.Count == 1) return data;
            data.Version = 2;
            data.SelectedCells = new bool[width * height];
            foreach (var area in Areas)
                for (var y = area.Bottom; y < area.Bottom + area.Height; y++)
                    for (var x = area.Left; x < area.Left + area.Width; x++)
                        data.SelectedCells[(y - point.row) * width + x - point.collumn] = true;
            for (var i = 0; i < data.SelectedCells.Length; i++)
                if (!data.SelectedCells[i]) data.Foreground[i] = data.Background[i] = 0;
            data.Objects.RemoveAll(delegate(EditorClipboardObject item) { return !data.SelectedCells[item.Row * width + item.Column]; });
            foreach (var item in data.Objects)
                if (item.HasZiplineTarget && !data.SelectedCells[item.TargetRow * width + item.TargetColumn]) item.HasZiplineTarget = false;
            return data;
        }

        internal static EditorClipboardData Capture(MapData map, int left, int bottom, int width, int height)
        {
            var data = new EditorClipboardData { Width = width, Height = height, Theme = map.theme.ToString(),
                Foreground = new int[width * height], Background = new int[width * height] };
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    data.Foreground[y * width + x] = (int)map.foregroundBlocks[left + x, bottom + y];
                    data.Background[y * width + x] = (int)map.backgroundBlocks[left + x, bottom + y];
                }
            foreach (var doodad in map.DoodadList)
            {
                var x = doodad.position.collumn - left;
                var y = doodad.position.row - bottom;
                if (x < 0 || x >= width || y < 0 || y >= height) continue;
                var item = new EditorClipboardObject { Column = x, Row = y, Type = (int)doodad.type,
                    Variation = doodad.variation, Tag = doodad.tag, OnlyInHardMode = doodad.onlyInHardMode };
                if (doodad.type == DoodadType.Zipline)
                {
                    var target = doodad.TagAsGridPoint;
                    item.Tag = null;
                    if (target != null && target.collumn >= left && target.collumn < left + width &&
                        target.row >= bottom && target.row < bottom + height)
                    {
                        item.HasZiplineTarget = true;
                        item.TargetColumn = target.collumn - left;
                        item.TargetRow = target.row - bottom;
                    }
                }
                data.Objects.Add(item);
            }
            return data;
        }

        private static void ValidateForMap(EditorClipboardData data)
        {
            foreach (var value in data.Foreground)
                if (!Enum.IsDefined(typeof(TerrainType), value)) throw new InvalidDataException("Unknown foreground terrain: " + value);
            foreach (var value in data.Background)
                if (!Enum.IsDefined(typeof(TerrainType), value)) throw new InvalidDataException("Unknown background terrain: " + value);
            foreach (var item in data.Objects)
            {
                if (!Enum.IsDefined(typeof(DoodadType), item.Type)) throw new InvalidDataException("Unknown object type: " + item.Type);
                var variations = Map.Instance.GetDoodadVariationAmount((DoodadType)item.Type);
                if (variations == 0 || item.Variation < -1 || item.Variation >= variations)
                    throw new InvalidDataException(Text("当前地图主题不支持选区中的物件或变体：", "Object or variant unavailable in this theme: ") + (DoodadType)item.Type);
            }
        }

        internal static void BeginPaste(EditorClipboardData data)
        {
            ValidateForMap(data);
            _pending = data;
            _pendingMap = Map.MapData;
            SetStatus(Text("移动鼠标看预览，左键放下；右键或 Esc 取消。", "Move the mouse to preview; left-click to place, right-click or Esc to cancel."), MessageKind.Info);
        }

        internal static void Update(LevelEditorGUI editor)
        {
            if (_selectionMap != Map.MapData) { ClearAreas(); UndoSteps.Clear(); _selectionMap = Map.MapData; }
            if (_pending != null && (!Map.isEditing || Map.MapData != _pendingMap || CurrentMode != Mode)) Cancel(editor);
            if (!Map.isEditing || Map.MapData == null || (CurrentMode != Mode && CurrentMode != EditorMode.Terrain)) { _dragOrigin = null; _selectionAlt = _selectionControl = false; SetClipboardCursor(ClipboardCursor.Arrow); return; }
            var indicator = (SelectionIndicator)Indicator.GetValue(editor);
            if (!Application.isFocused || UnityModManager.UI.Instance.Opened) { _dragOrigin = null; _selectionAlt = _selectionControl = false; SetClipboardCursor(ClipboardCursor.Arrow); return; }
            if (Camera.main == null) return;
            var world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            var column = Map.GetCollumn(world.x);
            var row = Map.GetRow(world.y);
            var overMap = Input.mousePosition.x >= 0 && Input.mousePosition.x < Screen.width * (1f - (float)ControlWidth.GetValue(null)) &&
                Input.mousePosition.y >= 0 && Input.mousePosition.y < Screen.height;
            if (HandleShortcuts(editor)) return;
            if (CurrentMode != Mode) { _dragOrigin = null; SetClipboardCursor(ClipboardCursor.Arrow); return; }
            var alt = _selectionAlt || Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            var control = _selectionControl || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            SetClipboardCursor(!overMap ? ClipboardCursor.Arrow : _dragOrigin != null ? (_subtractDrag ? ClipboardCursor.Remove : ClipboardCursor.Add) :
                control ? ClipboardCursor.Remove : alt ? ClipboardCursor.Select : _pending != null ? ClipboardCursor.Add : ClipboardCursor.Arrow);
            if (_pending == null)
                foreach (var area in Areas)
                    area.Indicator.HighlightSquare(area.Bottom + area.Height - 1, area.Bottom, area.Left, area.Left + area.Width - 1, Color.white, true);
            if (_dragOrigin != null)
            {
                if (overMap && !_dragReleased) _dragEnd = new GridPoint(Mathf.Clamp(column, 0, Map.Width - 1), Mathf.Clamp(row, 0, Map.Height - 1));
                indicator.HighlightSquare(System.Math.Max(_dragOrigin.row, _dragEnd.row), System.Math.Min(_dragOrigin.row, _dragEnd.row),
                    System.Math.Min(_dragOrigin.collumn, _dragEnd.collumn), System.Math.Max(_dragOrigin.collumn, _dragEnd.collumn), _subtractDrag ? Color.red : Color.white, true);
                // HighlightSquare resets depth; keep the removal preview in front of saved selections.
                if (_subtractDrag) indicator.transform.position += Vector3.back * 0.1f;
                if (_dragReleased)
                {
                    var left = System.Math.Min(_dragOrigin.collumn, _dragEnd.collumn);
                    var bottom = System.Math.Min(_dragOrigin.row, _dragEnd.row);
                    var width = System.Math.Abs(_dragOrigin.collumn - _dragEnd.collumn) + 1;
                    var height = System.Math.Abs(_dragOrigin.row - _dragEnd.row) + 1;
                    if (_subtractDrag) SubtractSelection(editor, left, bottom, width, height);
                    else
                    {
                        AddArea(editor, left, bottom, width, height);
                        SyncNativeSelection(editor);
                        SetStatus(Text("已选好。Alt＋左键继续框选，Ctrl＋左键拖动可取消一部分。", "Selected. Alt-drag adds more; Ctrl-drag deselects part of it."), MessageKind.Info);
                    }
                    _dragOrigin = null;
                    _subtractDrag = _dragReleased = false;
                    indicator.UnHighlightSquare();
                }
                return;
            }
            if (_pending == null)
            {
                if (overMap && Input.GetMouseButtonDown(1)) ClearSelection(editor);
                return;
            }
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) { Cancel(editor); return; }
            if (!overMap) return;
            var fits = column >= 0 && row >= 0 && column <= Map.Width - _pending.Width && row <= Map.Height - _pending.Height;
            indicator.GetComponent<SpriteSM>().SetColor(Color.clear);
            if (Input.GetMouseButtonDown(0) && !alt && !control)
            {
                if (!fits) { SetStatus(Text("有一部分超出地图了，请把鼠标往地图内移。", "Part of the clipboard is outside the map. Move the mouse further inside."), MessageKind.Error); return; }
                Run(delegate { PasteWithHistory(editor, _pending, column, row); });
            }
        }

        private static void PasteTerrain(LevelEditorGUI editor, EditorClipboardData data, int column, int row)
        {
            for (var y = 0; y < data.Height; y++)
                for (var x = 0; x < data.Width; x++)
                {
                    if (data.SelectedCells != null && !data.SelectedCells[y * data.Width + x]) continue;
                    Map.ClearForegroundBlock(column + x, row + y);
                    Map.ClearBackgroundBlock(column + x, row + y);
                    Map.MapData.foregroundBlocks[column + x, row + y] = (TerrainType)data.Foreground[y * data.Width + x];
                    Map.MapData.backgroundBlocks[column + x, row + y] = (TerrainType)data.Background[y * data.Width + x];
                }
            // RefreshBlock also refreshes adjacent cells. Cover the area in 3x3 batches.
            for (var y = -1; y <= data.Height; y += 3)
                for (var x = -1; x <= data.Width; x += 3)
                    RefreshBlock.Invoke(editor, new object[] { column + x + 1, row + y + 1 });
        }

        internal static void Paste(LevelEditorGUI editor, EditorClipboardData data, int column, int row)
        {
            PasteTerrain(editor, data, column, row);
            foreach (var item in data.Objects)
            {
                var doodad = new DoodadInfo(new GridPoint(column + item.Column, row + item.Row), (DoodadType)item.Type, item.Variation) {
                    tag = item.Tag, onlyInHardMode = item.OnlyInHardMode };
                if (item.HasZiplineTarget) doodad.TagAsGridPoint = new GridPoint(column + item.TargetColumn, row + item.TargetRow);
                Map.MapData.DoodadList.Add(doodad);
                Map.Instance.PlaceDoodad(doodad);
            }
            Map.Instance.ResetZiplines();
        }

        private static void Cancel(LevelEditorGUI editor)
        {
            _pending = null;
            _pendingMap = null;
            ((SelectionIndicator)Indicator.GetValue(editor)).UnHighlightSquare();
        }

        private static void ClearAreas()
        {
            foreach (var area in Areas)
                if (area.Indicator != null) UnityEngine.Object.Destroy(area.Indicator.gameObject);
            Areas.Clear();
            _dragOrigin = null;
            _subtractDrag = _dragReleased = false;
        }

        private static void ClearSelection(LevelEditorGUI editor)
        {
            ClearAreas();
            Cancel(editor);
            _selectedSavedPath = null;
            Selected.SetValue(editor, false);
            _status = "";
        }

        private static void SubtractSelection(LevelEditorGUI editor, int left, int bottom, int width, int height)
        {
            var changed = false;
            for (var i = Areas.Count - 1; i >= 0; i--)
            {
                var area = Areas[i];
                var x1 = System.Math.Max(left, area.Left);
                var y1 = System.Math.Max(bottom, area.Bottom);
                var x2 = System.Math.Min(left + width, area.Left + area.Width);
                var y2 = System.Math.Min(bottom + height, area.Bottom + area.Height);
                if (x1 >= x2 || y1 >= y2) continue;
                changed = true;
                UnityEngine.Object.Destroy(area.Indicator.gameObject);
                Areas.RemoveAt(i);
                AddRemainingArea(editor, area.Left, area.Bottom, x1 - area.Left, area.Height);
                AddRemainingArea(editor, x2, area.Bottom, area.Left + area.Width - x2, area.Height);
                AddRemainingArea(editor, x1, area.Bottom, x2 - x1, y1 - area.Bottom);
                AddRemainingArea(editor, x1, y2, x2 - x1, area.Bottom + area.Height - y2);
            }
            SyncNativeSelection(editor);
            SetStatus(changed ? Text("已取消框内的部分，其它地方保留。", "Deselected the outlined part; the rest is kept.") :
                Text("框内没有选中的地方。", "No selected cells inside this box."), MessageKind.Info);
        }

        private static void AddRemainingArea(LevelEditorGUI editor, int left, int bottom, int width, int height)
        {
            if (width > 0 && height > 0) AddArea(editor, left, bottom, width, height);
        }

        private static void SyncNativeSelection(LevelEditorGUI editor)
        {
            Selected.SetValue(editor, Areas.Count > 0);
            if (Areas.Count == 0) return;
            var last = Areas[Areas.Count - 1];
            Origin.SetValue(editor, new GridPoint(last.Left, last.Bottom));
            End.SetValue(editor, new GridPoint(last.Left + last.Width - 1, last.Bottom + last.Height - 1));
        }

        private static void SetClipboardCursor(ClipboardCursor cursor)
        {
            if (_clipboardCursor != cursor) ShowMouseController.CancelHighlight();
            _clipboardCursor = cursor;
            if (cursor == ClipboardCursor.Select) ShowMouseController.HilightCursorEyedropper();
            else if (cursor == ClipboardCursor.Add) ShowMouseController.HilightCursor();
            else if (cursor == ClipboardCursor.Remove) ShowMouseController.HilightCursorSpade();
        }

        internal static void Release()
        {
            SetClipboardCursor(ClipboardCursor.Arrow);
            ClearAreas();
            TabStyles.Clear();
            _textFieldSource = _textFieldStyle = null;
            ReleaseLibrary();
            _selectionMap = null;
            _selectionAlt = _selectionControl = false;
            _pending = null;
            _pendingMap = null;
            _files = null;
            _store = null;
            _deletePath = null;
            if (CurrentMode == Mode) ModeField.SetValue(null, EditorMode.Terrain);
        }

        private static void SetStatus(string message, MessageKind kind)
        {
            _status = message;
            _statusKind = kind;
        }

        private static void DrawStatus()
        {
            if (string.IsNullOrEmpty(_status)) return;
            var color = GUI.contentColor;
            GUI.contentColor = _statusKind == MessageKind.Success ? new Color(0.45f, 1f, 0.5f) :
                _statusKind == MessageKind.Error ? new Color(1f, 0.4f, 0.4f) : new Color(0.55f, 0.85f, 1f);
            GUILayout.Label(_status);
            GUI.contentColor = color;
        }

        private static void Run(Action action)
        {
            try { action(); }
            catch (IOException error) { Report(error); }
            catch (UnauthorizedAccessException error) { Report(error); }
            catch (ArgumentException error) { Report(error); }
            catch (InvalidOperationException error) { Report(error); }
        }

        private static void Report(Exception error)
        {
            var message = error.Message;
            var separator = message.IndexOf(" / ", StringComparison.Ordinal);
            if (separator >= 0)
                message = Plugin.IsChinese() ? message.Substring(0, separator) : message.Substring(separator + 3);
            SetStatus(Text("操作失败：", "Failed: ") + message, MessageKind.Error);
            Plugin.Log("Editor clipboard: " + error);
        }
    }

    [HarmonyPatch(typeof(LevelEditorGUI), "OnGUI")]
    internal static class EditorClipboardMenuPatch
    {
        private static void Prefix(LevelEditorGUI __instance) { EditorClipboard.HandleSelectionInput(__instance); }
        private static void Postfix() { EditorClipboard.DrawOverlays(); }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var found = false;
            var foundTab = false;
            var space = AccessTools.Method(typeof(GUILayout), "Space", new[] { typeof(float) }, null);
            var endRow = AccessTools.Method(typeof(GUILayout), "EndHorizontal", Type.EmptyTypes, null);
            var button = AccessTools.Method(typeof(GUILayout), "Button", new[] { typeof(string), typeof(GUIStyle), typeof(GUILayoutOption[]) }, null);
            var previousWasMenuSpace = false;
            var tabRow = false;
            var fileRow = false;
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldstr && (string)instruction.operand == "TERRAIN") tabRow = true;
                if (instruction.opcode == OpCodes.Ldstr && (string)instruction.operand == "FILE") fileRow = true;
                if (tabRow && instruction.Calls(button))
                    instruction.operand = AccessTools.Method(typeof(EditorClipboard), "TabButton", null, null);
                if (fileRow && instruction.Calls(endRow))
                {
                    var loadEditor = new CodeInstruction(OpCodes.Ldarg_0, null);
                    loadEditor.labels.AddRange(instruction.labels);
                    instruction.labels.Clear();
                    yield return loadEditor;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EditorClipboard), "DrawTab", null, null));
                    foundTab = true;
                    fileRow = false;
                }
                yield return instruction;
                if (previousWasMenuSpace && instruction.Calls(space))
                {
                    found = true;
                    tabRow = false;
                    yield return new CodeInstruction(OpCodes.Ldarg_0, null);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EditorClipboard), "DrawMenu", null, null));
                }
                previousWasMenuSpace = instruction.opcode == OpCodes.Ldc_R4 && (float)instruction.operand == 15f;
            }
            if (!found || !foundTab) throw new InvalidOperationException("Native editor tab insertion point was not found.");
        }
    }

    [HarmonyPatch(typeof(LevelEditorGUI), "Update")]
    internal static class EditorClipboardUpdatePatch
    {
        private static void Postfix(LevelEditorGUI __instance) { EditorClipboard.Update(__instance); }
    }
}
