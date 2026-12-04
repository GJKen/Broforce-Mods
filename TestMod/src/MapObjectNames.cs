using System.Collections.Generic;
using UnityEngine;

namespace TestMod
{
    internal sealed class MapObjectNames : MonoBehaviour
    {
        private struct Label
        {
            internal GameObject Entity;
            internal GUIContent Content;
        }

        private readonly List<Label> _labels = new List<Label>();
        private MapData _mapData;
        private bool _chinese;
        private float _refreshAt;
        private GUIStyle _style;

        private void Update()
        {
            var key = Plugin.Settings.MapObjectNamesKey;
            if (!Plugin.CapturingHotkey && Application.isFocused &&
                key != KeyCode.None && Input.GetKeyDown(key))
                Plugin.SetMapObjectNamesVisible(!Plugin.Settings.ShowMapObjectNames);

            if (!Plugin.Settings.ShowMapObjectNames || Map.isEditing || Map.Instance == null || Map.MapData == null)
            {
                _labels.Clear();
                _mapData = null;
                return;
            }
            if (_mapData != Map.MapData || _chinese != Plugin.IsChinese() || Time.realtimeSinceStartup >= _refreshAt)
                Refresh();
        }

        private void Refresh()
        {
            _mapData = Map.MapData;
            _chinese = Plugin.IsChinese();
            _refreshAt = Time.realtimeSinceStartup + 0.25f;
            _labels.Clear();
            foreach (var doodad in _mapData.DoodadList)
            {
                if (doodad.entity == null || !doodad.entity.activeInHierarchy) continue;
                var name = doodad.type.ToString();
                if (_chinese) name = LevelEditorChinese.Text(name);
                var variation = doodad.variation < 0 ? (_chinese ? "随机" : "Random") : doodad.variation.ToString();
                var text = name + " (" + variation + ")";
                if (!string.IsNullOrEmpty(doodad.tag)) text += "\n" + doodad.tag;
                _labels.Add(new Label { Entity = doodad.entity, Content = new GUIContent(text) });
            }
        }

        private void OnGUI()
        {
            if (!Plugin.Settings.ShowMapObjectNames || Map.isEditing || Map.Instance == null ||
                _mapData != Map.MapData || Event.current.type != EventType.Repaint) return;
            var camera = SortOfFollow.instance == null ? Camera.main : SortOfFollow.instance.GetComponent<Camera>();
            if (camera == null) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label);
                _style.font = LevelEditorLocalization.GetFont();
                _style.fontSize = 14;
                _style.alignment = TextAnchor.MiddleCenter;
                _style.wordWrap = true;
                _style.normal.textColor = Color.white;
            }
            var color = GUI.color;
            var depth = GUI.depth;
            GUI.depth = 50;
            foreach (var label in _labels)
            {
                if (label.Entity == null || !label.Entity.activeInHierarchy) continue;
                var point = camera.WorldToScreenPoint(label.Entity.transform.position);
                if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height) continue;
                var width = Mathf.Min(_style.CalcSize(label.Content).x + 8, 260f, Screen.width);
                var height = _style.CalcHeight(label.Content, width) + 4;
                var rect = new Rect(Mathf.Clamp(point.x - width * 0.5f, 0, Screen.width - width),
                    Mathf.Clamp(Screen.height - point.y - height - 8, 0, Mathf.Max(0, Screen.height - height)), width, height);
                GUI.color = new Color(0, 0, 0, 0.7f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(rect, label.Content, _style);
            }
            GUI.color = color;
            GUI.depth = depth;
        }
    }
}
