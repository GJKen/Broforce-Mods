using System.Collections.Generic;
using UnityEngine;

namespace TestMod
{
    internal static partial class EditorClipboard
    {
        private sealed class UndoStep
        {
            internal MapData Map;
            internal EditorClipboardData Before;
            internal int Column, Row;
            internal readonly List<DoodadInfo> Added = new List<DoodadInfo>();
            internal readonly List<DoodadInfo> Removed = new List<DoodadInfo>();
        }

        private static readonly List<UndoStep> UndoSteps = new List<UndoStep>();

        private static UndoStep CaptureUndo(EditorClipboardData data, int column, int row)
        {
            var before = Capture(Map.MapData, column, row, data.Width, data.Height);
            before.SelectedCells = data.SelectedCells;
            return new UndoStep { Map = Map.MapData, Before = before, Column = column, Row = row };
        }

        private static void Undo(LevelEditorGUI editor)
        {
            if (UndoSteps.Count == 0)
            {
                SetStatus(Text("还没有可以撤销的剪切或粘贴。", "No clipboard cut or paste to undo."), MessageKind.Info);
                return;
            }
            var step = UndoSteps[UndoSteps.Count - 1];
            if (step.Map != Map.MapData) { UndoSteps.Clear(); return; }
            Cancel(editor);
            foreach (var doodad in step.Added)
            {
                if (doodad.entity != null) UnityEngine.Object.Destroy(doodad.entity);
                Map.MapData.DoodadList.Remove(doodad);
            }
            var data = step.Before;
            for (var y = 0; y < data.Height; y++)
                for (var x = 0; x < data.Width; x++)
                {
                    var index = y * data.Width + x;
                    if (data.SelectedCells != null && !data.SelectedCells[index]) continue;
                    Map.ClearForegroundBlock(step.Column + x, step.Row + y);
                    Map.ClearBackgroundBlock(step.Column + x, step.Row + y);
                    Map.MapData.foregroundBlocks[step.Column + x, step.Row + y] = (TerrainType)data.Foreground[index];
                    Map.MapData.backgroundBlocks[step.Column + x, step.Row + y] = (TerrainType)data.Background[index];
                }
            for (var y = -1; y <= data.Height; y += 3)
                for (var x = -1; x <= data.Width; x += 3)
                    RefreshBlock.Invoke(editor, new object[] { step.Column + x + 1, step.Row + y + 1 });
            foreach (var doodad in step.Removed)
            {
                doodad.entity = null;
                Map.MapData.DoodadList.Add(doodad);
                Map.Instance.PlaceDoodad(doodad);
            }
            Map.Instance.ResetZiplines();
            UndoSteps.RemoveAt(UndoSteps.Count - 1);
            SetStatus(Text("已撤销上一次剪切／粘贴。", "Undid the last cut or paste."), MessageKind.Success);
        }

        internal static void DrawOverlays()
        {
            if (!Map.isEditing || Map.Instance == null || Event.current.type != EventType.Repaint) return;
            if (_pending != null && CurrentMode == Mode && Camera.main != null &&
                Input.mousePosition.x < Screen.width * (1f - (float)ControlWidth.GetValue(null)))
            {
                var world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                var column = Map.GetCollumn(world.x);
                var row = Map.GetRow(world.y);
                var fits = column >= 0 && row >= 0 && column <= Map.Width - _pending.Width && row <= Map.Height - _pending.Height;
                var color = GUI.color;
                GUI.color = fits ? new Color(1f, 1f, 1f, 0.75f) : new Color(1f, 0.35f, 0.35f, 0.65f);
                LevelEditorPreview.DrawClipboardAtMouse(_pending, column, row);
                GUI.color = color;
            }
            var tooltip = GUI.tooltip;
            const string prefix = "TestMod.Clipboard:";
            if (string.IsNullOrEmpty(tooltip) || !tooltip.StartsWith(prefix, System.StringComparison.Ordinal)) return;
            var path = tooltip.Substring(prefix.Length);
            if (_hoverPath != path)
            {
                _hoverPath = path;
                _hoverData = null;
                Run(delegate { _hoverData = Store.Load(path); });
            }
            if (_hoverData == null) return;
            var panel = new Rect(12, 12, Mathf.Min(270, Screen.width * 0.32f), 240);
            GUI.Box(panel, GUIContent.none);
            GUI.Label(new Rect(panel.x + 10, panel.y + 8, panel.width - 20, 25), System.IO.Path.GetFileNameWithoutExtension(path));
            GUI.Label(new Rect(panel.x + 10, panel.y + 33, panel.width - 20, 22), _hoverData.Width + " × " + _hoverData.Height);
            LevelEditorPreview.DrawClipboard(_hoverData, new Rect(panel.x + 12, panel.y + 62, panel.width - 24, panel.height - 76));
        }
    }
}
