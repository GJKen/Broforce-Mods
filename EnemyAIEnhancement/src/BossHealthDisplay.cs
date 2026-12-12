using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace EnemyAIEnhancement
{
    internal sealed class BossHealthState
    {
        internal Unit Body;
        internal int CurrentHealth, MaximumHealth, CombinedHealth, CombinedMaximum;
        internal float LastTriggeredAt, Fill, BarFill, WhiteFill, WhiteDecayDelay;
        internal string Name, Value;
        internal bool Chinese;
    }

    internal struct BossHealthLayout
    {
        internal Rect Frame, Name, Value, Bar;
        internal float Scale;
    }

    internal sealed class BossHealthPreview
    {
        internal int Count;
        internal bool Live, Position;
        internal float Height;
        internal Rect Bounds;
        internal readonly List<BossHealthState> States = new List<BossHealthState>();
        internal readonly List<BossHealthLayout> Layouts = new List<BossHealthLayout>();
    }

    internal sealed class BossHealthDisplay : MonoBehaviour
    {
        private static readonly Dictionary<Unit, BossHealthState> byBody = new Dictionary<Unit, BossHealthState>();
        private static readonly List<BossHealthState> states = new List<BossHealthState>();
        private static readonly List<BossHealthState> visibleStates = new List<BossHealthState>();
        private static readonly List<BossHealthLayout> visibleLayouts = new List<BossHealthLayout>();
        private static readonly FieldInfo nativeUnit = AccessTools.Field(typeof(HealthBar), "unit");
        private static readonly FieldInfo nativeWidth = AccessTools.Field(typeof(HealthBar), "fullHealthbarWidth");
        private static GameObject host;
        private static Unit nativeFallback;
        private static Map currentMap;
        private static GUIStyle nameStyle, valueStyle;
        private static Camera nativeCamera;
        // Native HUD reference proportions, refreshed from the scene whenever it is available.
        private static float nativeWidthRatio = 255f / 256f, nativeFillRatio = 4f / 256f;
        private static Vector2 nativeAnchor = new Vector2(0.5f, 1f / 32f);

        private struct BossHealthGroupLayout
        {
            internal Rect Frame;
            internal Vector2 Position;
            internal float BarHeight, Scale;
        }

        internal static int Count { get { return states.Count; } }

        internal static void Initialize()
        {
            EnsureHost();
            currentMap = Map.Instance;
            SuppressNativeUpdate(HealthBar.Instance);
        }

        internal static void Track(Unit body)
        {
            if (!Plugin.Enabled || body == null || byBody.ContainsKey(body) || !BossController.Exact(body)) return;
            if (currentMap != Map.Instance) Reset();
            BossHealthState state = new BossHealthState
            { Body = body, LastTriggeredAt = Plugin.Settings.BossBar.ShowOnSpawn ? Time.time : float.NegativeInfinity };
            RefreshValue(state, HealthPercentage(body));
            state.BarFill = state.WhiteFill = state.Fill;
            byBody.Add(body, state);
            states.Add(state);
        }

        internal static void ObserveHealth(Unit body, float now)
        {
            if (body == null) return;
            Track(body);
            BossHealthState state;
            if (!byBody.TryGetValue(body, out state)) return;
            float percentage = HealthPercentage(body);
            float previousFill = state.Fill;
            int previousHealth = state.CurrentHealth, previousCombinedHealth = state.CombinedHealth;
            RefreshValue(state, percentage);
            BossHealthStyle settings = Plugin.Settings.BossBar;
            bool damage = percentage < previousFill || state.CurrentHealth < previousHealth || state.CombinedHealth < previousCombinedHealth;
            bool healing = percentage > previousFill || state.CurrentHealth > previousHealth || state.CombinedHealth > previousCombinedHealth;
            if ((settings.ShowOnDamage && damage) || (settings.ShowOnHealing && healing)) state.LastTriggeredAt = now;
        }

        internal static bool IsVisible(Unit body, float now)
        {
            BossHealthState state;
            if (body == null || !byBody.TryGetValue(body, out state) || !body.gameObject.activeInHierarchy) return false;
            BossHealthStyle settings = Plugin.Settings.BossBar;
            return settings.Visibility == BossHealthVisibility.Always ||
                (settings.Visibility == BossHealthVisibility.Automatic && now < state.LastTriggeredAt + settings.DisplayDuration);
        }

        internal static bool IsTracked(Unit body) { return body != null && byBody.ContainsKey(body); }

        internal static string ValueText(Unit body)
        {
            BossHealthState state;
            return body != null && byBody.TryGetValue(body, out state) ? state.Value : string.Empty;
        }

        private static void ReadNativeMetrics()
        {
            HealthBar native = HealthBar.Instance;
            if (native == null) return;
            SpriteSM background = native.backgroundSprite;
            if (nativeCamera == null)
                foreach (Camera camera in Camera.allCameras)
                    if ((camera.cullingMask & (1 << background.gameObject.layer)) != 0) { nativeCamera = camera; break; }
            if (nativeCamera == null) return;
            Vector3 center = nativeCamera.WorldToScreenPoint(background.transform.position);
            float unitsPerHeight = background.transform.lossyScale.y / (nativeCamera.orthographicSize * 2f);
            nativeWidthRatio = background.width * unitsPerHeight;
            nativeFillRatio = native.healthbarSprite.height * unitsPerHeight;
            nativeAnchor = new Vector2(center.x / Screen.width, 1f - center.y / Screen.height);
        }

        internal static BossHealthLayout LayoutForScreen(Unit body, int screenWidth, int screenHeight, int count, int index)
        {
            ReadNativeMetrics();
            return LayoutAt(body, LayoutGroup(screenWidth, screenHeight, count), count, index);
        }

        private static BossHealthGroupLayout LayoutGroup(int screenWidth, int screenHeight, int count)
        {
            BossHealthStyle style = Plugin.Settings.BossBar;
            float barHeight = Mathf.Max(nativeFillRatio * screenHeight, 18f) * style.Height / 100f;
            float height = barHeight + style.Border * 2f;
            Vector2 shadow = style.ShadowOffset;
            float radius = Mathf.Round(style.TextOutline), inset = style.Border + Mathf.Max(4f, barHeight * 0.5f);
            float left = Mathf.Max(0f, Mathf.Max(radius, -shadow.x) - inset);
            float right = Mathf.Max(0f, Mathf.Max(radius, shadow.x) - inset);
            float top = Mathf.Max(0f, 2f - style.Border + Mathf.Max(radius, -shadow.y));
            float bottom = Mathf.Max(0f, Mathf.Max(radius, shadow.y) - style.Border - 2f);
            float width = Mathf.Min((nativeWidthRatio * screenHeight - 4f) * style.Width / 100f,
                screenWidth - 16f - left - right);
            float groupHeight = GroupHeight(height, count);
            float scale = Mathf.Min(1f, (screenHeight - 16f) / (groupHeight + top + bottom));
            width *= scale; height *= scale; groupHeight *= scale;
            left *= scale; right *= scale; top *= scale; bottom *= scale;
            Rect frame = new Rect(0f, 0f, width / scale, groupHeight / scale);
            float x = Mathf.Clamp(nativeAnchor.x * screenWidth - width * 0.5f + style.OffsetX,
                8f + left, screenWidth - width - 8f - right);
            float y = Mathf.Clamp(nativeAnchor.y * screenHeight - height * 0.5f + style.OffsetY,
                8f + top, Mathf.Max(8f + top, screenHeight - groupHeight - 8f - bottom));
            return new BossHealthGroupLayout
            {
                Frame = frame, Position = new Vector2(x, y), BarHeight = height / scale, Scale = scale
            };
        }

        private static BossHealthLayout LayoutAt(Unit body, BossHealthGroupLayout group, int count, int index)
        {
            // FrameForIndex uses unscaled gaps; scale its complete row/column geometry together.
            Rect unscaled = FrameForIndex(group.Frame, group.BarHeight, count, index);
            Rect frame = new Rect(group.Position.x + unscaled.x * group.Scale, group.Position.y + unscaled.y * group.Scale,
                unscaled.width * group.Scale, unscaled.height * group.Scale);
            return LayoutInScaledFrame(body, frame, group.Scale);
        }

        private static void PrepareLayouts(IList<BossHealthState> visible, int count, int screenWidth, int screenHeight,
            List<BossHealthLayout> layouts)
        {
            layouts.Clear();
            if (count == 0) return;
            ReadNativeMetrics();
            BossHealthGroupLayout group = LayoutGroup(screenWidth, screenHeight, count);
            for (int i = 0; i < count; i++)
                layouts.Add(LayoutAt(i < visible.Count ? visible[i].Body : null, group, count, i));
        }

        internal static float GroupHeight(float height, int count)
        {
            int columns = Mathf.Min(Plugin.Settings.BossBar.BarsPerRow, count);
            int rows = (count + columns - 1) / columns;
            return rows * (height + 3f) - 3f;
        }

        internal static Rect FrameForIndex(Rect group, float height, int count, int index)
        {
            BossHealthStyle style = Plugin.Settings.BossBar;
            int columns = Mathf.Min(style.BarsPerRow, count), row = index / columns;
            int rowCount = Mathf.Min(columns, count - row * columns);
            int slots = style.StretchLastRow ? rowCount : columns;
            float width = (group.width - (slots - 1) * 8f) / slots;
            return new Rect(group.x + index % columns * (width + 8f), group.y + row * (height + 3f), width, height);
        }

        private static BossHealthLayout LayoutInScaledFrame(Unit body, Rect frame, float scale)
        {
            float border = Plugin.Settings.BossBar.Border * scale;
            Rect bar = new Rect(frame.x + border, frame.y + border, frame.width - border * 2f, frame.height - border * 2f);
            float padding = Mathf.Max(4f * scale, bar.height * 0.5f);
            Rect text = new Rect(bar.x + padding, bar.y, bar.width - padding * 2f, bar.height);
            float nameWidth = Mathf.Min(text.width * (body is GoliathMech ? 0.25f : 0.43f),
                150f * FontSize() / 12f * scale);
            return new BossHealthLayout
            {
                Frame = frame,
                Name = new Rect(text.x, text.y, nameWidth, text.height),
                Value = new Rect(text.x + nameWidth + 4f * scale, text.y, text.width - nameWidth - 4f * scale, text.height),
                Bar = bar, Scale = scale
            };
        }

        internal static int FontSize() { return Mathf.RoundToInt(Plugin.Settings.BossBar.FontSize); }

        internal static void Forget(Unit body)
        {
            if (body == null) return;
            BossHealthState state;
            if (byBody.TryGetValue(body, out state))
            {
                byBody.Remove(body);
                states.Remove(state);
            }
            if (nativeFallback == body) nativeFallback = null;
        }

        internal static void Reset()
        {
            byBody.Clear();
            states.Clear();
            visibleStates.Clear();
            visibleLayouts.Clear();
            nativeFallback = null;
            nativeCamera = null;
            currentMap = Map.Instance;
        }

        internal static void Release()
        {
            Reset();
            if (host != null)
            {
                BossHealthDisplay display = host.GetComponent<BossHealthDisplay>();
                if (display != null) display.enabled = false;
                Destroy(host);
            }
            host = null;
        }

        internal static void RestoreNativeBar()
        {
            HealthBar bar = HealthBar.Instance;
            Unit target = nativeFallback;
            if (target == null && bar != null) target = nativeUnit.GetValue(bar) as Unit;
            nativeFallback = null;
            if (bar != null && target != null && nativeUnit.GetValue(bar) == null) bar.SetUnit(target);
        }

        internal static bool InterceptNativeSet(HealthBar bar, BroforceObject target)
        {
            Unit body = target as Unit;
            if (!Plugin.Enabled || body == null || !BossController.Exact(body)) return false;
            Track(body);
            nativeFallback = body;
            if (bar != null && (nativeUnit.GetValue(bar) as Unit) == body) bar.SetUnit(null);
            return true;
        }

        internal static bool SuppressNativeUpdate(HealthBar bar)
        {
            return bar != null && InterceptNativeSet(bar, nativeUnit.GetValue(bar) as Unit);
        }

        private static void EnsureHost()
        {
            if (host != null) return;
            host = new GameObject("EnemyAIEnhancement.BossHealthDisplay");
            // Native menu pause disables untagged objects; scene changes can discard its restore list.
            host.tag = "Unpausable";
            DontDestroyOnLoad(host);
            host.AddComponent<BossHealthDisplay>();
        }

        private void Update()
        {
            if (currentMap != Map.Instance) Reset();
            if (!Plugin.Enabled) return;
            for (int i = states.Count - 1; i >= 0; i--)
            {
                Unit body = states[i].Body;
                if (body == null)
                {
                    byBody.Remove(body);
                    states.RemoveAt(i);
                }
                else
                {
                    BossHealthState state = states[i];
                    ObserveHealth(body, Time.time);
                    if (state.Fill > state.BarFill)
                        state.BarFill = state.WhiteFill = Mathf.Lerp(state.BarFill, state.Fill, Time.deltaTime * 5f);
                    else if (state.Fill < state.BarFill)
                    {
                        if (state.WhiteFill <= state.BarFill) state.WhiteDecayDelay = 0.3f;
                        state.BarFill = state.Fill;
                    }
                    if ((state.WhiteDecayDelay -= Time.deltaTime) <= 0f && HealthBar.Instance != null)
                    {
                        float decay = Time.deltaTime * 40f / (float)nativeWidth.GetValue(HealthBar.Instance);
                        state.WhiteFill = Mathf.Lerp(Mathf.Clamp(state.WhiteFill - decay, state.Fill, 1f), state.Fill, Time.deltaTime);
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (!Plugin.Enabled || PauseController.Paused || states.Count == 0 || HealthBar.Instance == null) return;
            EnsureStyles();
            int count = CollectVisible(visibleStates, Time.time);
            PrepareLayouts(visibleStates, count, Screen.width, Screen.height, visibleLayouts);
            for (int i = 0; i < count; i++) Draw(visibleStates[i], visibleLayouts[i]);
        }

        private void OnDestroy()
        {
            if (host == gameObject) host = null;
        }

        private static void RefreshValue(BossHealthState state, float percentage)
        {
            Unit body = state.Body;
            state.Fill = percentage;
            bool propaneHealth = body is MammothKopter;
            bool combinedHealth = body is GoliathMech;
            SettingsUiText text = SettingsUiLocalization.Get(Plugin.Settings.SettingsLanguage);
            int current = propaneHealth ? Mathf.RoundToInt(state.Fill * 5f) : body.health;
            int maximum = propaneHealth ? 5 : body.maxHealth;
            int combinedCurrent = 0, combinedMaximum = 0;
            if (combinedHealth)
            {
                Mech mech = (Mech)body;
                combinedCurrent = body.health + Mathf.Clamp(mech.chainGun1.health, 0, mech.chainGun1.maxHealth) +
                    Mathf.Clamp(mech.chainGun2.health, 0, mech.chainGun2.maxHealth);
                combinedMaximum = body.maxHealth + mech.chainGun1.maxHealth + mech.chainGun2.maxHealth;
            }
            if (state.CurrentHealth != current || state.MaximumHealth != maximum ||
                state.CombinedHealth != combinedCurrent || state.CombinedMaximum != combinedMaximum ||
                state.Chinese != text.Chinese || state.Value == null)
            {
                state.CurrentHealth = current;
                state.MaximumHealth = maximum;
                state.CombinedHealth = combinedCurrent;
                state.CombinedMaximum = combinedMaximum;
                state.Chinese = text.Chinese;
                state.Value = combinedHealth
                    ? text.Pick("机体 ", "Hull ") + current.ToString(CultureInfo.InvariantCulture) + "/" + maximum.ToString(CultureInfo.InvariantCulture) +
                        text.Pick(" 总 ", " Total ") + combinedCurrent.ToString(CultureInfo.InvariantCulture) + "/" + combinedMaximum.ToString(CultureInfo.InvariantCulture)
                    : current.ToString(CultureInfo.InvariantCulture) + " / " + maximum.ToString(CultureInfo.InvariantCulture);
            }
            if (state.Name == null) state.Name = BossName(body);
        }

        private static float HealthPercentage(Unit body)
        {
            float percentage = body.GetHealthPercentage();
            return float.IsNaN(percentage) || float.IsInfinity(percentage) ? 0f : Mathf.Clamp01(percentage);
        }

        private static string BossName(Unit body)
        {
            Type type = body.GetType();
            if (type == typeof(SatanMiniboss)) return "Satan";
            if (type == typeof(DolphLundrenSoldier)) return "CR666";
            if (type == typeof(TankBig)) return "Stealth Tank";
            if (type == typeof(Mookopter)) return "Terrorkopter";
            if (type == typeof(GoliathMech)) return "Terrorbot";
            if (type == typeof(MammothKopter)) return "Megacockter";
            return type.Name;
        }

        private static void EnsureStyles()
        {
            if (nameStyle != null) return;
            nameStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, 0),
                fontStyle = FontStyle.Bold
            };
            valueStyle = new GUIStyle(nameStyle) { alignment = TextAnchor.MiddleRight };
        }

        private static void Draw(BossHealthState state, BossHealthLayout layout)
        {
            DrawContent(layout, state.Name, state.Value, state.BarFill, state.WhiteFill);
        }

        private static int CollectVisible(List<BossHealthState> visible, float now)
        {
            visible.Clear();
            int limit = Plugin.Settings.BossBar.MaximumVisibleBars;
            foreach (BossHealthState state in states)
            {
                if (!IsVisible(state.Body, now)) continue;
                visible.Add(state);
                if (limit > 0 && visible.Count == limit) break;
            }
            return visible.Count;
        }

        internal static BossHealthPreview PreparePreview(int screenWidth, int screenHeight, bool position)
        {
            BossHealthPreview preview = new BossHealthPreview();
            int count = CollectVisible(preview.States, Time.time);
            preview.Live = count > 0;
            preview.Count = Mathf.Max(1, count);
            preview.Position = position;
            PrepareLayouts(preview.States, preview.Count, screenWidth, screenHeight, preview.Layouts);
            preview.Bounds = PreviewBounds(preview.Layouts);
            preview.Height = Mathf.Max(position ? 100f : 0f, Mathf.Min(140f, preview.Bounds.height) + 12f);
            return preview;
        }

        internal static Rect VisualBounds(BossHealthLayout layout)
        {
            BossHealthStyle style = Plugin.Settings.BossBar;
            Vector2 shadow = style.ShadowOffset * layout.Scale;
            float radius = Mathf.Round(style.TextOutline) * layout.Scale;
            return Rect.MinMaxRect(Mathf.Min(layout.Frame.xMin, layout.Name.xMin - Mathf.Max(radius, -shadow.x)),
                Mathf.Min(layout.Frame.yMin, layout.Name.yMin - 2f * layout.Scale - Mathf.Max(radius, -shadow.y)),
                Mathf.Max(layout.Frame.xMax, layout.Value.xMax + Mathf.Max(radius, shadow.x)),
                Mathf.Max(layout.Frame.yMax, layout.Value.yMax - 2f * layout.Scale + Mathf.Max(radius, shadow.y)));
        }

        private static Rect PreviewBounds(IList<BossHealthLayout> layouts)
        {
            Rect bounds = VisualBounds(layouts[0]);
            for (int i = 1; i < layouts.Count; i++)
            {
                Rect next = VisualBounds(layouts[i]);
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, next.xMin), Mathf.Min(bounds.yMin, next.yMin),
                    Mathf.Max(bounds.xMax, next.xMax), Mathf.Max(bounds.yMax, next.yMax));
            }
            return bounds;
        }

        internal static float DrawPreview(Rect area, BossHealthPreview preview)
        {
            EnsureStyles();
            Rect sample = area;
            if (preview.Position) sample.width -= 190f;
            float scale = Mathf.Min(1f, Mathf.Min((sample.width - 12f) / preview.Bounds.width, (sample.height - 12f) / preview.Bounds.height));
            DrawPreviewBars(preview, sample.center - preview.Bounds.center * scale, scale, true);
            if (preview.Position)
            {
                float screenScale = Mathf.Min(180f / Screen.width, (area.height - 8f) / Screen.height);
                Rect screen = new Rect(area.xMax - 180f, area.center.y - Screen.height * screenScale * 0.5f,
                    Screen.width * screenScale, Screen.height * screenScale);
                GUI.Box(screen, "");
                DrawPreviewBars(preview, screen.position, screenScale, false);
            }
            return scale;
        }

        private static void DrawPreviewBars(BossHealthPreview preview, Vector2 origin, float scale, bool numberPlaceholder)
        {
            for (int i = 0; i < preview.Count; i++)
            {
                BossHealthLayout layout = ScaleLayout(preview.Layouts[i], origin, scale);
                if (i < preview.States.Count) Draw(preview.States[i], layout);
                else DrawContent(layout, numberPlaceholder && preview.Count > 1 ? "Boss " + (i + 1) : "Boss",
                    "75 / 100", 0.75f, 0.9f);
            }
        }

        private static BossHealthLayout ScaleLayout(BossHealthLayout layout, Vector2 origin, float scale)
        {
            layout.Frame = ScaleRect(layout.Frame, origin, scale);
            layout.Bar = ScaleRect(layout.Bar, origin, scale);
            layout.Name = ScaleRect(layout.Name, origin, scale);
            layout.Value = ScaleRect(layout.Value, origin, scale);
            layout.Scale *= scale;
            return layout;
        }

        private static Rect ScaleRect(Rect rect, Vector2 origin, float scale)
        {
            return new Rect(origin.x + rect.x * scale, origin.y + rect.y * scale, rect.width * scale, rect.height * scale);
        }

        private static void DrawContent(BossHealthLayout layout, string name, string value, float fill, float damageFill)
        {
            BossHealthStyle style = Plugin.Settings.BossBar;
            nameStyle.fontSize = valueStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(FontSize() * layout.Scale));
            DrawBar(layout.Frame, style.BorderColor, 1f);
            DrawBar(layout.Bar, style.DamageColor, damageFill);
            DrawBar(layout.Bar, style.FillColor, fill);
            Label(layout.Name, name, nameStyle, style.TextColor, layout.Scale);
            Label(layout.Value, value, valueStyle, style.TextColor, layout.Scale);
        }

        private static void Label(Rect rect, string value, GUIStyle style, Color color, float scale)
        {
            // Center the visible glyphs rather than the font's line box, which includes descent space.
            rect.y -= 2f * scale;
            BossHealthStyle appearance = Plugin.Settings.BossBar;
            style.normal.textColor = appearance.ShadowColor;
            Vector2 direction = appearance.ShadowOffset * scale;
            Rect shadow = rect;
            for (int offset = 1; offset <= 3; offset++)
            {
                shadow.x = rect.x + direction.x * offset / 3f;
                shadow.y = rect.y + direction.y * offset / 3f;
                GUI.Label(shadow, value, style);
            }
            style.normal.textColor = appearance.TextOutlineColor;
            int radius = Mathf.RoundToInt(appearance.TextOutline);
            for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if ((dx == 0 && dy == 0) || dx * dx + dy * dy > radius * radius) continue;
                    GUI.Label(new Rect(rect.x + dx * scale, rect.y + dy * scale, rect.width, rect.height), value, style);
                }
            style.normal.textColor = color;
            GUI.Label(rect, value, style);
        }

        private static void DrawBar(Rect rect, Color color, float fill)
        {
            if (fill <= 0f) return;
            rect.width *= fill;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0f, color, 0f, rect.height * 0.5f);
        }
    }

    [HarmonyPatch]
    internal static class InitializeBossHealth
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            HashSet<MethodBase> methods = new HashSet<MethodBase>();
            foreach (Type type in new[] { typeof(SatanMiniboss), typeof(DolphLundrenSoldier), typeof(TankBig),
                typeof(Mookopter), typeof(GoliathMech), typeof(MammothKopter) })
            {
                MethodBase start = AccessTools.Method(type, "Start", Type.EmptyTypes, null);
                if (start != null && methods.Add(start)) yield return start;
            }
        }

        private static void Postfix(Unit __instance) { BossHealthDisplay.Track(__instance); }
    }

    [HarmonyPatch]
    internal static class InterceptNativeBossHealthBar
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(HealthBar), "SetUnit", new[] { typeof(BroforceObject) }, null);
        }

        private static bool Prefix(HealthBar __instance, BroforceObject unit)
        {
            return !BossHealthDisplay.InterceptNativeSet(__instance, unit);
        }
    }

    [HarmonyPatch(typeof(HealthBar), "Update")]
    internal static class SuppressNativeBossHealthBarUpdate
    {
        private static bool Prefix(HealthBar __instance) { return !BossHealthDisplay.SuppressNativeUpdate(__instance); }
    }
}
