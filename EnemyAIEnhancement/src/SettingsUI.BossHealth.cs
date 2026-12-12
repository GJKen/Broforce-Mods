using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal static partial class SettingsUI
    {
        private static int selectedBossColor;
        private static int bossStyleSection;
        private static string colorInput = "";
        private static Texture2D colorSquare, hueStrip;
        private static Vector3 pickerHsv;
        private static Color pickerColor;
        private static int pickerTarget = -1;
        private static float squareHue = -1f;

        private static void DrawBossHealthSettings(Settings settings, SettingsUiText text)
        {
            DrawHeading(text.Pick("Boss 血条设置", "Boss health bar settings"),
                text.Pick("上方始终预览样式。所有 Boss 共用显示规则和外观，名称和血量数字使用相同文字样式；仅影响本端显示，修改自动保存。",
                    "Style preview always stays visible above. All Bosses share these display rules and appearance, including the same text style for names and health. Local display only. Changes save automatically."));
            if (GUILayout.Button(text.Pick("恢复血条默认设置", "Reset Boss HUD settings"), toolbar))
            {
                settings.BossBar = new BossHealthStyle();
                valueInputs.Clear(); colorInput = ""; styleChanged = true;
            }
            BossHealthStyle style = settings.BossBar;
            bossStyleSection = GUILayout.SelectionGrid(bossStyleSection, text.Chinese
                ? new[] { "尺寸与文字", "自由选色", "显示与隐藏", "数量与位置" }
                : new[] { "Size & text", "Color picker", "Show & hide", "Count & position" }, 4, toolbar);
            GUILayout.BeginVertical(sectionPanel);
            if (bossStyleSection == 0)
            {
            DrawStyleValue(ref style.Height, "height", text.Pick("填充条高度（%）", "Fill height (%)"), 50f, 300f, 1f);
            DrawStyleValue(ref style.Border, "border", text.Pick("外框描边（像素）", "Frame border (px)"), 0f, 12f, 1f);
            DrawStyleValue(ref style.FontSize, "font", text.Pick("字体大小（像素）", "Font size (px)"), 8f, 36f, 1f);
            DrawStyleValue(ref style.TextOutline, "outline", text.Pick("文字描边（像素，0 关闭）", "Text outline (px, 0 disables)"), 0f, 3f, 1f);
            DrawStyleValue(ref style.ShadowAngle, "angle", text.Pick("阴影角度（度）", "Shadow angle (degrees)"), 0f, 360f, 1f);
            GUILayout.Label(text.Pick("0° 向右，90° 向下，180° 向左，270° 向上。", "0° right, 90° down, 180° left, 270° up."), help);
            DrawStyleValue(ref style.ShadowDistance, "shadow", text.Pick("阴影距离（像素，0 关闭）", "Shadow distance (px, 0 disables)"), 0f, 12f, 0.25f);
            }
            else if (bossStyleSection == 1)
            {
            GUILayout.Label(text.Pick("分别调整颜色", "Independent colors"), label);
            int next = GUILayout.SelectionGrid(selectedBossColor, text.Chinese
                ? new[] { "文字", "文字描边", "外框描边", "阴影", "当前血量", "掉血缓退条" }
                : new[] { "Text", "Text outline", "Frame border", "Shadow", "Health fill", "Damage trail" }, 3, toolbar);
            if (next != selectedBossColor) { selectedBossColor = next; colorInput = ColorHex(GetBossColor(style, next)); }
            Color current = GetBossColor(style, selectedBossColor);
            Color edited = DrawBossColor(current, text);
            if (edited != current) { SetBossColor(style, selectedBossColor, edited); pendingStyleChange = true; }
            }
            else if (bossStyleSection == 2) DrawBossVisibility(style, text);
            else DrawBossPlacement(style, text);
            GUILayout.EndVertical();
        }

        private static void DrawBossVisibility(BossHealthStyle style, SettingsUiText text)
        {
            GUILayout.Label(text.Pick("显示模式", "Display mode"), label);
            int mode = GUILayout.SelectionGrid((int)style.Visibility, text.Chinese
                ? new[] { "自动显示", "始终显示", "隐藏血条" } : new[] { "Automatic", "Always visible", "Hidden" }, 3, toolbar);
            if (mode != (int)style.Visibility) { style.Visibility = (BossHealthVisibility)mode; styleChanged = true; }
            GUILayout.Label(text.Pick("自动显示时，所选事件会显示血条并重新计时；各 Boss 独立计时。始终显示时不自动隐藏，隐藏模式关闭实际血条。",
                "In Automatic mode, selected events show the bar and restart its timer. Each Boss has its own timer. Always visible disables the timeout; Hidden hides the actual bars."), help);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && style.Visibility == BossHealthVisibility.Automatic;
            DrawBossVisibilityToggle(ref style.ShowOnSpawn, text.Pick("Boss 出生时显示", "Show when a Boss spawns"));
            DrawBossVisibilityToggle(ref style.ShowOnDamage, text.Pick("受到伤害时显示并重新计时", "Show and restart timer on damage"));
            DrawBossVisibilityToggle(ref style.ShowOnHealing, text.Pick("恢复血量时显示并重新计时", "Show and restart timer on healing"));
            DrawStyleValue(ref style.DisplayDuration, "duration", text.Pick("自动隐藏延迟（秒）", "Auto-hide delay (seconds)"), 1f, 60f, 0.5f);
            GUI.enabled = wasEnabled;
            GUILayout.Label(text.Pick("从最后一次触发开始计时；调整延迟会立即作用于当前计时。暂停游戏时隐藏，Boss 被移除或失活后不再显示。",
                "The delay starts at the last trigger and edits apply to the current timer. Bars hide while paused and stop displaying when a Boss is removed or inactive."), help);
        }

        private static void DrawBossVisibilityToggle(ref bool value, string caption)
        {
            bool next = GUILayout.Toggle(value, caption, toggle);
            if (next != value) { value = next; styleChanged = true; }
        }

        private static void DrawBossPlacement(BossHealthStyle style, SettingsUiText text)
        {
            DrawStyleValue(ref style.Width, "width", text.Pick("整组血条长度（%）", "Bar group length (%)"), 25f, 150f, 1f);
            GUILayout.Label(text.Pick("控制一整行的总长度；并排时每条按列数分配。100% 沿用原版血条长度。",
                "Sets the total length of each row; bars share that length when placed side by side. 100% uses the native bar length."), help);
            GUILayout.Label(text.Pick("最多同时显示的血条数（0 表示全部）", "Maximum visible bars (0 shows all)"), label);
            float limit = DrawValueSlider("boss-style:count", style.MaximumVisibleBars, 0f, 20f, 1f, 1f);
            int count = Mathf.RoundToInt(limit);
            if (count != style.MaximumVisibleBars) { style.MaximumVisibleBars = count; pendingStyleChange = true; }
            GUILayout.Label(text.Pick("超出上限的血条暂不显示；前面的 Boss 退出显示后，后面的血条补上。血量与显示计时照常更新。",
                "Extra bars stay hidden until an earlier bar disappears. Health and visibility timers keep updating for every Boss."), help);
            GUILayout.Label(text.Pick("每行条数（1～4）", "Bars per row (1–4)"), label);
            int columns = Mathf.RoundToInt(DrawValueSlider("boss-style:columns", style.BarsPerRow, 1f, 4f, 1f, 1f));
            if (columns != style.BarsPerRow) { style.BarsPerRow = columns; pendingStyleChange = true; }
            DrawBossVisibilityToggle(ref style.StretchLastRow, text.Pick("末行不足时自动铺满整行", "Stretch an incomplete last row to fill its width"));
            GUILayout.Label(text.Pick("每行 2 条时：4 个 Boss 排成两行各 2 条；3 个 Boss 排成上方 2 条、下方 1 条长血条。",
                "With 2 bars per row: 4 Bosses form a 2×2 grid; 3 Bosses show 2 bars above one full-width bar."), help);
            DrawStyleValue(ref style.OffsetX, "offset-x", text.Pick("水平位置偏移（像素）", "Horizontal offset (px)"), -2000f, 2000f, 1f);
            DrawStyleValue(ref style.OffsetY, "offset-y", text.Pick("垂直位置偏移（像素）", "Vertical offset (px)"), -2000f, 2000f, 1f);
            GUILayout.Label(text.Pick("所有血条一起移动。正值向右、向下，负值向左、向上；整组在屏幕边缘停止移动。",
                "Move the bar group together. Positive values move right/down; negative values move left/up. The group stops at the screen edges."), help);
            if (GUILayout.Button(text.Pick("恢复默认位置", "Reset position"), toolbar))
            {
                style.OffsetX = style.OffsetY = 0f;
                valueInputs.Remove("boss-style:offset-x"); valueInputs.Remove("boss-style:offset-y");
                styleChanged = true;
            }
        }

        private static void DrawBossPreview(SettingsUiText text)
        {
            BossHealthPreview preview = BossHealthDisplay.PreparePreview(Screen.width, Screen.height, bossStyleSection == 3);
            Rect area = GUILayoutUtility.GetRect(1f, preview.Height, GUILayout.ExpandWidth(true));
            float scale = BossHealthDisplay.DrawPreview(area, preview);
            GUILayout.Label((preview.Live ? text.Pick("当前 Boss：", "Current Bosses: ") : text.Pick("样式预览：", "Style preview: ")) + preview.Count +
                text.Pick(" 条 · 等比预览 ", " · Preview scale ") + Mathf.RoundToInt(scale * 100f) + "%" +
                (preview.Position ? text.Pick(" · 右侧：位置", " · Position on the right") : ""), help,
                GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
        }

        private static void DrawStyleValue(ref float amount, string control, string caption, float minimum, float maximum, float step)
        {
            GUILayout.Label(caption, label);
            float next = DrawValueSlider("boss-style:" + control, amount, minimum, maximum, step, 1f);
            if (next != amount) { amount = next; pendingStyleChange = true; }
        }

        private static Color DrawBossColor(Color color, SettingsUiText text)
        {
            GUILayout.BeginHorizontal();
            color = DrawColorPicker(color);
            GUILayout.Space(12f);
            GUILayout.BeginVertical(GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
            Rect swatch = GUILayoutUtility.GetRect(1f, 36f, GUILayout.ExpandWidth(true));
            GUI.DrawTexture(swatch, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
            GUILayout.Space(6f);
            string control = "boss-style:hex";
            if (GUI.GetNameOfFocusedControl() != control) colorInput = ColorHex(color);
            GUILayout.BeginHorizontal();
            GUILayout.Label(text.Pick("颜色代码", "Color code"), label, GUILayout.ExpandWidth(false));
            GUI.SetNextControlName(control);
            string typed = FilterColorInput(GUILayout.TextField(colorInput, 64, numberInput,
                GUILayout.MinWidth(100f), GUILayout.MaxWidth(300f), GUILayout.ExpandWidth(true)));
            Color parsed;
            if (typed != colorInput) { colorInput = typed; if (TryColorCode(typed, out parsed)) color = parsed; }
            GUILayout.EndHorizontal();
            GUILayout.Label(text.Pick("拖动二维色板和色相条自由调色；支持 #RGB、#RRGGBB、含透明度色码、rgb()/rgba()、hsl()/hsla()。",
                "Drag the color square and hue strip. Accepts #RGB, #RRGGBB, alpha hex, rgb()/rgba() and hsl()/hsla()."), help);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            float r = color.r * 255f, g = color.g * 255f, b = color.b * 255f, a = color.a * 255f;
            string prefix = "color:" + selectedBossColor + ":";
            DrawStyleValue(ref r, prefix + "r", text.Pick("红色（0～255）", "Red (0–255)"), 0f, 255f, 1f);
            DrawStyleValue(ref g, prefix + "g", text.Pick("绿色（0～255）", "Green (0–255)"), 0f, 255f, 1f);
            DrawStyleValue(ref b, prefix + "b", text.Pick("蓝色（0～255）", "Blue (0–255)"), 0f, 255f, 1f);
            DrawStyleValue(ref a, prefix + "a", text.Pick("透明度（0～255）", "Opacity (0–255)"), 0f, 255f, 1f);
            return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
        }

        private static Color GetBossColor(BossHealthStyle style, int index)
        {
            switch (index)
            {
                case 0: return style.TextColor;
                case 1: return style.TextOutlineColor;
                case 2: return style.BorderColor;
                case 3: return style.ShadowColor;
                case 4: return style.FillColor;
                default: return style.DamageColor;
            }
        }

        private static string FilterColorInput(string text)
        {
            StringBuilder filtered = new StringBuilder(text.Length);
            foreach (char character in text)
                if (character >= ' ' && character <= '~') filtered.Append(character);
            return filtered.ToString();
        }

        private static void SetBossColor(BossHealthStyle style, int index, Color color)
        {
            switch (index)
            {
                case 0: style.TextColor = color; break;
                case 1: style.TextOutlineColor = color; break;
                case 2: style.BorderColor = color; break;
                case 3: style.ShadowColor = color; break;
                case 4: style.FillColor = color; break;
                default: style.DamageColor = color; break;
            }
        }

        private static string ColorHex(Color color)
        {
            Color32 bytes = color;
            return "#" + bytes.r.ToString("X2") + bytes.g.ToString("X2") + bytes.b.ToString("X2") + bytes.a.ToString("X2");
        }

        private static bool TryColorCode(string text, out Color color)
        {
            color = Color.white;
            string code = text.Trim().ToLowerInvariant();
            if (code == "transparent") { color = Color.clear; return true; }
            if (ColorUtility.TryParseHtmlString(code, out color)) return true;
            if (code.Length == 6 || code.Length == 8)
                if (ColorUtility.TryParseHtmlString("#" + code, out color)) return true;
            int opening = code.IndexOf('(');
            if (opening < 0 || !code.EndsWith(")")) return false;
            string function = code.Substring(0, opening);
            bool hsl = function == "hsl" || function == "hsla";
            if (!hsl && function != "rgb" && function != "rgba") return false;
            string[] components = code.Substring(opening + 1, code.Length - opening - 2).Replace(',', ' ').Replace('/', ' ')
                .Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (components.Length != 3 && components.Length != 4) return false;
            float[] values = new float[4]; values[3] = 1f;
            for (int i = 0; i < components.Length; i++)
            {
                string token = components[i];
                bool percentage = token.EndsWith("%");
                if (percentage) token = token.Substring(0, token.Length - 1);
                if (hsl && i == 0 && token.EndsWith("deg")) token = token.Substring(0, token.Length - 3);
                float value;
                if (!float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                    float.IsNaN(value) || float.IsInfinity(value)) return false;
                if (hsl && i == 0) values[i] = Mathf.Repeat(value / 360f, 1f);
                else values[i] = Mathf.Clamp01(value / (percentage ? 100f : i < 3 ? hsl ? 1f : 255f : 1f));
            }
            if (hsl)
            {
                float brightness = values[2] + values[1] * Mathf.Min(values[2], 1f - values[2]);
                color = Color.HSVToRGB(values[0], brightness == 0f ? 0f : 2f * (1f - values[2] / brightness), brightness);
                color.a = values[3];
            }
            else color = new Color(values[0], values[1], values[2], values[3]);
            return true;
        }

        private static Color DrawColorPicker(Color color)
        {
            if (pickerTarget != selectedBossColor || color != pickerColor)
            {
                float hue, saturation, brightness;
                Color.RGBToHSV(color, out hue, out saturation, out brightness);
                if (saturation > 0f || pickerTarget != selectedBossColor) pickerHsv.x = hue;
                pickerHsv.y = saturation; pickerHsv.z = brightness;
                pickerTarget = selectedBossColor;
            }
            Rect area = GUILayoutUtility.GetRect(204f, 168f, GUILayout.Width(204f));
            float size = Mathf.Min(160f, area.width - 54f);
            Rect square = new Rect(area.x + 4f, area.y + 4f, size, size);
            Rect hueRect = new Rect(square.xMax + 12f, square.y, 20f, square.height);
            int control = GUIUtility.GetControlID("BossColorPicker".GetHashCode(), FocusType.Passive, area);
            Event input = Event.current;
            EventType eventType = input.GetTypeForControl(control);
            if (eventType == EventType.MouseDown && input.button == 0 && (square.Contains(input.mousePosition) || hueRect.Contains(input.mousePosition)))
            {
                GUI.FocusControl(null); GUIUtility.hotControl = control;
                draggingHue = hueRect.Contains(input.mousePosition);
                MovePicker(input.mousePosition, square, hueRect); input.Use();
            }
            else if (GUIUtility.hotControl == control)
            {
                if (eventType == EventType.MouseDrag) { MovePicker(input.mousePosition, square, hueRect); input.Use(); }
                else if (eventType == EventType.MouseUp) { GUIUtility.hotControl = 0; input.Use(); }
                // UMM's Unity 2017 window can omit drag/up events while a custom control owns the mouse.
                else if (eventType == EventType.Repaint)
                {
                    if (Input.GetMouseButton(0)) MovePicker(input.mousePosition, square, hueRect);
                    else GUIUtility.hotControl = 0;
                }
            }
            EnsureColorTextures();
            GUI.DrawTexture(square, colorSquare);
            GUI.DrawTexture(hueRect, hueStrip);
            Vector2 point = new Vector2(square.x + pickerHsv.y * square.width, square.y + (1f - pickerHsv.z) * square.height);
            GUI.Box(new Rect(point.x - 4f, point.y - 4f, 8f, 8f), "");
            GUI.Box(new Rect(hueRect.x - 3f, hueRect.y + (1f - pickerHsv.x) * hueRect.height - 2f, hueRect.width + 6f, 4f), "");
            Color chosen = Color.HSVToRGB(pickerHsv.x, pickerHsv.y, pickerHsv.z); chosen.a = color.a;
            pickerColor = chosen;
            return chosen;
        }

        private static bool draggingHue;
        private static void MovePicker(Vector2 mouse, Rect square, Rect hue)
        {
            if (draggingHue) pickerHsv.x = 1f - Mathf.Clamp01((mouse.y - hue.y) / hue.height);
            else
            {
                pickerHsv.y = Mathf.Clamp01((mouse.x - square.x) / square.width);
                pickerHsv.z = 1f - Mathf.Clamp01((mouse.y - square.y) / square.height);
            }
            pendingStyleChange = true;
        }

        private static void EnsureColorTextures()
        {
            if (colorSquare == null)
            {
                colorSquare = new Texture2D(64, 64, TextureFormat.RGB24, false);
                hueStrip = new Texture2D(1, 128, TextureFormat.RGB24, false);
                colorSquare.wrapMode = hueStrip.wrapMode = TextureWrapMode.Clamp;
                backgrounds.Add(colorSquare); backgrounds.Add(hueStrip);
                for (int y = 0; y < 128; y++) hueStrip.SetPixel(0, y, Color.HSVToRGB(y / 127f, 1f, 1f));
                hueStrip.Apply(); squareHue = -1f;
            }
            if (squareHue == pickerHsv.x) return;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++) colorSquare.SetPixel(x, y, Color.HSVToRGB(pickerHsv.x, x / 63f, y / 63f));
            colorSquare.Apply(); squareHue = pickerHsv.x;
        }
    }
}
