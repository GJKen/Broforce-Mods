using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityModManagerNet;

namespace TestMod
{
    internal static partial class EditorClipboard
    {
        private static EditorClipboardData _temporary;
        private static string[] _historyFiles;
        private static bool _showHistory, _textEditing, _clearTextFocus;
        private static Vector2 _libraryScroll;
        private static string _hoverPath;
        private static EditorClipboardData _hoverData;
        private static string _confirmClear;
        private static string _selectedSavedPath;
        private static EditorClipboardStore HistoryStore
        {
            get { return new EditorClipboardStore(Path.Combine(Store.DirectoryPath, "History")); }
        }
        private static string CurrentPath
        {
            get { return Path.Combine(HistoryStore.DirectoryPath, "current.txt"); }
        }

        private static void EnsureLibrary()
        {
            if (_files != null) return;
            _files = _historyFiles = new string[0];
            Run(delegate {
                RefreshLibrary();
                if (File.Exists(CurrentPath))
                {
                    var path = File.ReadAllText(CurrentPath, Encoding.UTF8);
                    if (File.Exists(path)) UseTemporary(path, false);
                }
            });
        }

        private static void RefreshLibrary()
        {
            _hoverPath = null;
            _hoverData = null;
            LevelEditorPreview.ClearClipboardCache();
            _files = Store.ListFiles();
            if (_selectedSavedPath != null && !File.Exists(_selectedSavedPath)) _selectedSavedPath = null;
            _historyFiles = HistoryStore.ListFiles();
            Array.Reverse(_historyFiles);
        }

        private static void UseTemporary(string path, bool place)
        {
            var data = Store.Load(path);
            if (place) ValidateForMap(data);
            _temporary = data;
            PersistTemporary(path);
            if (place) BeginPaste(data);
            _clearTextFocus = true;
        }

        private static void PersistTemporary(string path)
        {
            var directory = Path.Combine(Store.DirectoryPath, "Temporary");
            Directory.CreateDirectory(directory);
            Directory.CreateDirectory(HistoryStore.DirectoryPath);
            var destination = Path.Combine(directory, "current.xml");
            if (!string.Equals(Path.GetFullPath(path), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(path, destination, true);
            }
            File.WriteAllText(CurrentPath, destination, new UTF8Encoding(false));
        }

        private static void SaveNamedSelection()
        {
            var data = CaptureAreas(Map.MapData);
            Store.Save(_name, data);
            _selectedSavedPath = Path.Combine(Store.DirectoryPath, _name.Trim() + ".xml");
            RefreshLibrary();
            _showHistory = false;
            SetStatus(Text("已保存：", "Saved: ") + _name.Trim(), MessageKind.Success);
        }

        private static void SelectSaved(string path)
        {
            _selectedSavedPath = path;
            _name = Path.GetFileNameWithoutExtension(path);
            _clearTextFocus = true;
            UseTemporary(path, true);
        }

        private static void RenameSelected()
        {
            _selectedSavedPath = Store.Rename(_selectedSavedPath, _name);
            _name = Path.GetFileNameWithoutExtension(_selectedSavedPath);
            RefreshLibrary();
            SetStatus(Text("已重命名：", "Renamed: ") + _name, MessageKind.Success);
        }

        private static string RecordHistory(EditorClipboardData data, string operation)
        {
            var name = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + operation + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            var store = HistoryStore;
            store.Save(name, data);
            var path = Path.Combine(store.DirectoryPath, name + ".xml");
            _historyFiles = store.ListFiles();
            Array.Reverse(_historyFiles);
            return path;
        }

        private static bool HandleShortcuts(LevelEditorGUI editor, int column, int row, bool overMap)
        {
            if ((CurrentMode == Mode ? _textEditing : GUIUtility.keyboardControl != 0) || Plugin.CapturingHotkey || _dragOrigin != null ||
                !(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) return false;
            var copy = Input.GetKeyDown(KeyCode.C);
            var cut = Input.GetKeyDown(KeyCode.X);
            var paste = Input.GetKeyDown(KeyCode.V);
            var undo = Input.GetKeyDown(KeyCode.Z);
            var deselect = Input.GetKeyDown(KeyCode.D);
            if (!copy && !cut && !paste && !undo && !deselect) return false;
            EnsureLibrary();
            Run(delegate {
                if (deselect) { ClearSelection(editor); return; }
                if (undo) { Undo(editor); return; }
                if (paste)
                {
                    if (_temporary == null) throw new InvalidOperationException(Text("临时剪贴板为空，请先复制或剪切。", "Copy or cut an area first."));
                    BeginPaste(_temporary);
                    if (CurrentMode != Mode) SetMode.Invoke(editor, new object[] { Mode });
                    _clearTextFocus = true;
                    return;
                }
                if (CurrentMode == EditorMode.Terrain) SyncSelection(editor);
                GridPoint point;
                int width, height;
                if (!GetAreaBounds(out point, out width, out height))
                    throw new InvalidOperationException(Text("请先用 Alt 拖选区域。", "Select an area with Alt-drag first."));
                var data = CaptureAreas(Map.MapData);
                if (cut)
                    foreach (var doodad in Map.MapData.DoodadList)
                        if (Contains(data, point.collumn, point.row, doodad.position.collumn, doodad.position.row) &&
                            doodad.triggerInfo != null && doodad.triggerInfo.actions.Count > 0)
                            throw new InvalidOperationException(Text("选区含带触发动作的物件，暂不支持剪切，请使用复制。", "This selection has objects with trigger actions. Use copy instead of cut."));
                var path = RecordHistory(data, cut ? "cut" : "copy");
                PersistTemporary(path);
                _temporary = data;
                if (cut) { CutSelection(editor, data, point.collumn, point.row); ClearSelection(editor); }
                SetStatus(Text(cut ? "已剪切并记入历史。" : "已复制并记入历史。", cut ? "Cut and added to history." : "Copied and added to history."), MessageKind.Success);
            });
            return true;
        }

        private static bool Contains(EditorClipboardData data, int left, int bottom, int column, int row)
        {
            var x = column - left;
            var y = row - bottom;
            return x >= 0 && y >= 0 && x < data.Width && y < data.Height &&
                (data.SelectedCells == null || data.SelectedCells[y * data.Width + x]);
        }

        private static void CutSelection(LevelEditorGUI editor, EditorClipboardData data, int left, int bottom)
        {
            var undo = CaptureUndo(data, left, bottom);
            UndoSteps.Add(undo);
            foreach (var doodad in Map.MapData.DoodadList.ToArray())
                if (Contains(data, left, bottom, doodad.position.collumn, doodad.position.row))
                {
                    undo.Removed.Add(doodad);
                    if (doodad.entity != null) UnityEngine.Object.Destroy(doodad.entity);
                    Map.MapData.DoodadList.Remove(doodad);
                }
            for (var y = 0; y < data.Height; y++)
                for (var x = 0; x < data.Width; x++)
                    if (Contains(data, left, bottom, left + x, bottom + y))
                    {
                        Map.ClearForegroundBlock(left + x, bottom + y);
                        Map.ClearBackgroundBlock(left + x, bottom + y);
                        Map.MapData.foregroundBlocks[left + x, bottom + y] = TerrainType.Empty;
                        Map.MapData.backgroundBlocks[left + x, bottom + y] = TerrainType.Empty;
                    }
            for (var y = -1; y <= data.Height; y += 3)
                for (var x = -1; x <= data.Width; x += 3)
                    RefreshBlock.Invoke(editor, new object[] { left + x + 1, bottom + y + 1 });
            Map.Instance.ResetZiplines();
        }

        private static void PasteWithHistory(LevelEditorGUI editor, EditorClipboardData data, int column, int row)
        {
            if (column < 0 || row < 0 || column > Map.Width - data.Width || row > Map.Height - data.Height)
                throw new InvalidOperationException(Text("超出地图边界，请调整鼠标位置。", "Choose a position inside the map boundaries."));
            ValidateForMap(data);
            RecordHistory(data, "paste");
            var undo = CaptureUndo(data, column, row);
            var count = Map.MapData.DoodadList.Count;
            UndoSteps.Add(undo);
            Paste(editor, data, column, row);
            for (var i = count; i < Map.MapData.DoodadList.Count; i++) undo.Added.Add(Map.MapData.DoodadList[i]);
            Cancel(editor);
            SetStatus(Text("已粘贴并记入历史。记得保存战役，地图修改才会留下。", "Pasted and added to history. Save the campaign to keep map changes."), MessageKind.Success);
        }

        private static void DrawLibrary(LevelEditorGUI editor)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Text("收藏", "Saved"))) { _showHistory = false; _confirmClear = null; _libraryScroll = Vector2.zero; }
            if (GUILayout.Button(Text("历史记录", "History") + " (" + (_historyFiles == null ? 0 : _historyFiles.Length) + ")"))
            { _showHistory = true; _selectedSavedPath = null; _confirmClear = null; _libraryScroll = Vector2.zero; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawClearButton(_showHistory ? "history" : "saved", _showHistory ? Text("清空历史", "Clear history") : Text("清空收藏", "Clear saved"));
            DrawClearButton("temporary", Text("清空临时剪贴板", "Clear temporary"));
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
            if (!_showHistory)
            {
                var toggleArea = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(32f), GUILayout.ExpandWidth(true));
                var single = GUI.Toggle(new Rect(toggleArea.x, toggleArea.y, 32f, 32f), Plugin.Settings.ClipboardSingleColumn, GUIContent.none);
                var caption = new GUIContent(Text("每行一项（默认每行两项）", "One item per row (default: two)"));
                var captionHeight = GUI.skin.label.CalcSize(caption).y;
                var captionArea = new Rect(toggleArea.x + 36f, toggleArea.y + (toggleArea.height - captionHeight) / 2f,
                    toggleArea.width - 36f, captionHeight);
                if (GUI.Button(captionArea, caption, GUI.skin.label)) single = !single;
                if (single != Plugin.Settings.ClipboardSingleColumn)
                {
                    Plugin.Settings.ClipboardSingleColumn = single;
                    UnityModManager.ModSettings.Save(Plugin.Settings, Plugin.ModEntry);
                }
                GUILayout.Space(8f);
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(Text("搜索", "Search"), GUILayout.ExpandWidth(false));
            GUI.SetNextControlName("ClipboardSearch");
            _search = GUILayout.TextField(_search, ClipboardTextFieldStyle, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true), GUILayout.MinHeight(28f));
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
            _libraryScroll = GUILayout.BeginScrollView(_libraryScroll, GUILayout.ExpandWidth(true));
            var files = Array.FindAll(_showHistory ? _historyFiles : _files, delegate(string path) {
                return Path.GetFileNameWithoutExtension(path).IndexOf(_search, StringComparison.CurrentCultureIgnoreCase) >= 0;
            });
            var columns = _showHistory || Plugin.Settings.ClipboardSingleColumn ? 1 : 2;
            var buttonStyle = GUI.skin.button;
            var deleteWidth = Mathf.Max(buttonStyle.CalcSize(new GUIContent(Text("删除", "Delete"))).x,
                Mathf.Max(buttonStyle.CalcSize(new GUIContent(Text("确认", "Confirm"))).x,
                    buttonStyle.CalcSize(new GUIContent(Text("取消", "Cancel"))).x) * 2f + 4f);
            var rowHeight = Mathf.Max(28f, Mathf.Max(buttonStyle.CalcSize(new GUIContent(Text("删除", "Delete"))).y,
                editor.skin.customStyles[0].CalcSize(new GUIContent("A")).y));
            for (var i = 0; i < files.Length; i += columns)
            {
                var count = System.Math.Min(columns, files.Length - i);
                var row = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(rowHeight), GUILayout.ExpandWidth(true));
                var width = (row.width - (count - 1) * 4f) / count;
                for (var column = 0; column < count; column++)
                    DrawLibraryEntry(editor, files[i + column], new Rect(row.x + column * (width + 4f), row.y, width, row.height), deleteWidth);
                GUILayout.Space(4f);
            }
            if (files.Length == 0) GUILayout.Label(Text("暂无数据。", "No entries yet."));
            GUILayout.EndScrollView();
        }

        private static void DrawLibraryEntry(LevelEditorGUI editor, string path, Rect area, float deleteWidth)
        {
            if (!_showHistory && _deletePath == path) { DrawDeleteButtons(path, area); return; }
            var label = Path.GetFileNameWithoutExtension(path);
            if (_showHistory)
            {
                var parts = label.Split('-');
                var operation = parts.Length > 3 ? parts[3] : "copy";
                label = Text(operation == "cut" ? "剪切" : operation == "paste" ? "粘贴" : "复制",
                    operation == "cut" ? "Cut" : operation == "paste" ? "Paste" : "Copy") + " " + (label.Length >= 15 ? label.Substring(0, 15) : label);
            }
            var actionWidth = _showHistory ? deleteWidth : 24f;
            var nameArea = new Rect(area.x, area.y, Mathf.Max(0f, area.width - actionWidth - 4f), area.height);
            if (GUI.Button(nameArea, new GUIContent(label, "TestMod.Clipboard:" + path), editor.skin.customStyles[_selectedSavedPath == path ? 1 : 0]))
                Run(delegate { if (_showHistory) UseTemporary(path, true); else SelectSaved(path); });
            var actionArea = new Rect(nameArea.xMax + 4f, area.y, actionWidth, area.height);
            if (_showHistory) DrawDeleteButtons(path, actionArea);
            else if (GUI.Button(actionArea, "×")) _deletePath = path;
        }

        private static void DrawDeleteButtons(string path, Rect area)
        {
            if (_deletePath != path)
            {
                if (GUI.Button(area, Text("删除", "Delete"))) _deletePath = path;
                return;
            }
            var width = (area.width - 4f) / 2f;
            if (GUI.Button(new Rect(area.x, area.y, width, area.height), Text("确认", "Confirm"))) Run(delegate { DeleteEntry(path); });
            if (GUI.Button(new Rect(area.x + width + 4f, area.y, width, area.height), Text("取消", "Cancel"))) _deletePath = null;
        }

        private static void DrawClearButton(string target, string label)
        {
            GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true));
            if (_confirmClear != target)
            {
                if (GUILayout.Button(label, GUILayout.ExpandWidth(true))) _confirmClear = target;
            }
            else
            {
                if (GUILayout.Button(Text("确认", "Confirm"), GUILayout.ExpandWidth(true))) Run(delegate { ClearLibrary(target); });
                if (GUILayout.Button(Text("取消", "Cancel"), GUILayout.ExpandWidth(true))) _confirmClear = null;
            }
            GUILayout.EndHorizontal();
        }

        private static void ClearLibrary(string target)
        {
            if (target == "temporary")
            {
                _temporary = null;
                if (File.Exists(CurrentPath)) File.Delete(CurrentPath);
                var current = Path.Combine(Path.Combine(Store.DirectoryPath, "Temporary"), "current.xml");
                if (File.Exists(current)) File.Delete(current);
            }
            else
            {
                var files = target == "history" ? HistoryStore.ListFiles() : Store.ListFiles();
                foreach (var path in files) DeleteFiles(path);
                RefreshLibrary();
            }
            var editor = UnityEngine.Object.FindObjectOfType<LevelEditorGUI>();
            if (editor != null) Cancel(editor);
            _confirmClear = null;
            _deletePath = null;
            SetStatus(Text("已清空。", "Cleared."), MessageKind.Success);
        }

        private static void DeleteEntry(string path)
        {
            DeleteFiles(path);
            _deletePath = null;
            RefreshLibrary();
        }

        private static void DeleteFiles(string path)
        {
            File.Delete(path);
        }

        private static void ReleaseLibrary()
        {
            UndoSteps.Clear();
            _hoverPath = null;
            _hoverData = null;
            _confirmClear = null;
            _selectedSavedPath = null;
            _temporary = null;
            _status = "";
            _historyFiles = null;
            _textEditing = _clearTextFocus = false;
        }
    }
}
