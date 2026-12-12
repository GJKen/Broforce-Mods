// #name Individual Enemy Settings UI Layout
// #description Observe the real UMM settings panel in Chinese/English at two widths. Use mode=status to read results without execute_code; restores state and has a 20-second deadline.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public static class EnemySettingsUiRegression
{
    public static EnemySettingsUiProbe Probe;
    public static void Main()
    {
        if (ScriptContext.Args.ContainsKey("mode") && ScriptContext.Args["mode"] == "status")
        { ScriptContext.Logger(Probe == null ? "No UI probe" : Probe.Result); return; }
        if (Probe != null) UnityEngine.Object.DestroyImmediate(Probe.gameObject);
        Probe = new GameObject("EnemySettingsUiProbe").AddComponent<EnemySettingsUiProbe>();
        Probe.KopterOnly = ScriptContext.GetArg("mode", "all") == "kopter";
        Probe.HudOnly = ScriptContext.GetArg("mode", "all") == "hud";
        try { Probe.Initialize(); }
        catch { UnityEngine.Object.DestroyImmediate(Probe.gameObject); Probe = null; throw; }
        ScriptContext.Logger(Probe.KopterOnly ? "Observing Chinese/English helicopter settings controls; use mode=status for the result." : "Observing 28 real UMM settings views; use mode=status for the result.");
    }
    public static void Unload()
    {
        if (Probe != null) UnityEngine.Object.DestroyImmediate(Probe.gameObject);
    }
}

public sealed class EnemySettingsUiProbe : MonoBehaviour
{
    public bool KopterOnly;
    public bool HudOnly;
    private const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;
    private Type ui;
    private FieldInfo settingsField, panelField, enemyField;
    private object originalSettings, originalEnemy;
    private Vector2 originalEnemyScroll, originalFeatureScroll;
    private Type ummUi;
    private object ummInstance;
    private Rect originalWindow;
    private Vector2 originalSize;
    private Vector2[] originalScroll;
    private int originalMod;
    private bool originalOpened;
    private int originalPanel;
    private Harmony harmony;
    private static EnemySettingsUiProbe active;
    private readonly List<string> captions = new List<string>();
    private readonly List<Rect> rectangles = new List<Rect>();
    private readonly List<string> labels = new List<string>(), toggles = new List<string>();
    private readonly List<string> sliderLabels = new List<string>(), inputLabels = new List<string>();
    private readonly List<Rect> labelRects = new List<Rect>(), inputRects = new List<Rect>(), sliderRects = new List<Rect>();
    private readonly List<GUIStyle> labelStyles = new List<GUIStyle>();
    private readonly List<Color> controlColors = new List<Color>();
    private readonly List<Rect> toggleRects = new List<Rect>();
    private readonly List<bool> sliderEnabled = new List<bool>(), inputEnabled = new List<bool>();
    private bool inputChecked;
    private readonly List<Rect> previewFrames = new List<Rect>();
    private Rect previewArea;
    private int previewCount;
    private bool drawingPreview, previewPosition;
    private string inputOverride;
    private string lastLabel;
    private int sliderCount;
    private string[] languageChoices;
    private int view, settle;
    private float deadline;
    private bool capturing, ready, restored, stateCaptured;
    private bool outerDisabledProbe, originalGuiEnabled, outerGuiRestored;
    public string Result = "running";

    public void Initialize()
    {
        Assembly assembly = typeof(EnemyAIEnhancement.Plugin).Assembly;
        ui = assembly.GetType("EnemyAIEnhancement.SettingsUI");
        settingsField = typeof(EnemyAIEnhancement.Plugin).GetField("Settings", Hidden);
        panelField = ui.GetField("selectedPanel", Hidden); enemyField = ui.GetField("selectedEnemy", Hidden);
        originalSettings = settingsField.GetValue(null); originalPanel = (int)panelField.GetValue(null); originalEnemy = enemyField.GetValue(null);
        originalEnemyScroll = (Vector2)ui.GetField("enemyScroll", Hidden).GetValue(null);
        originalFeatureScroll = (Vector2)ui.GetField("scrollPosition", Hidden).GetValue(null);
        EnemyAIEnhancement.Settings isolated = new EnemyAIEnhancement.Settings();
        typeof(EnemyAIEnhancement.Settings).GetMethod("InitializeEnemies", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(isolated, null);
        Type settingsType = typeof(EnemyAIEnhancement.Settings);
        System.Reflection.MethodInfo batch = settingsType.GetMethod("SetGroupValue", BindingFlags.Instance | BindingFlags.NonPublic);
        System.Reflection.MethodInfo setSwitch = settingsType.GetMethod("Set", BindingFlags.Instance | BindingFlags.NonPublic);
        System.Reflection.MethodInfo getValue = settingsType.GetMethod("Value", BindingFlags.Instance | BindingFlags.NonPublic,
            null, new[] { typeof(EnemyAIEnhancement.EnemyId), typeof(EnemyAIEnhancement.Enhancement) }, null);
        System.Reflection.MethodInfo has = settingsType.GetMethod("Has", BindingFlags.Instance | BindingFlags.NonPublic,
            null, new[] { typeof(EnemyAIEnhancement.EnemyId), typeof(EnemyAIEnhancement.Enhancement) }, null);
        Type catalogue = assembly.GetType("EnemyAIEnhancement.EnemyCatalogue");
        Type tuning = assembly.GetType("EnemyAIEnhancement.EnemyTuning");
        foreach (object enemy in (System.Collections.IEnumerable)catalogue.GetField("All", Hidden).GetValue(null))
        {
            EnemyAIEnhancement.EnemyId id = (EnemyAIEnhancement.EnemyId)enemy.GetType().GetField("Id", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(enemy);
            if ((bool)tuning.GetMethod("Supports", Hidden).Invoke(null, new object[] { id, EnemyAIEnhancement.Enhancement.Memory }) &&
                (float)getValue.Invoke(isolated, new object[] { id, EnemyAIEnhancement.Enhancement.Memory }) != 12f)
                throw new Exception("Target memory must default to 12 seconds for every supported enemy.");
        }
        setSwitch.Invoke(isolated, new object[] { EnemyAIEnhancement.EnemyId.StrongMook, EnemyAIEnhancement.Enhancement.Memory, false });
        setSwitch.Invoke(isolated, new object[] { EnemyAIEnhancement.EnemyId.Terrorkopter, EnemyAIEnhancement.Enhancement.Pursuit, false });
        batch.Invoke(isolated, new object[] { 0, EnemyAIEnhancement.Enhancement.Memory, 8f });
        if ((float)getValue.Invoke(isolated, new object[] { EnemyAIEnhancement.EnemyId.Mook, EnemyAIEnhancement.Enhancement.Memory }) != 8f ||
            (float)getValue.Invoke(isolated, new object[] { EnemyAIEnhancement.EnemyId.StrongMook, EnemyAIEnhancement.Enhancement.Memory }) != 8f ||
            (bool)has.Invoke(isolated, new object[] { EnemyAIEnhancement.EnemyId.StrongMook, EnemyAIEnhancement.Enhancement.Memory } ) ||
            !(bool)has.Invoke(isolated, new object[] { EnemyAIEnhancement.EnemyId.Mook, EnemyAIEnhancement.Enhancement.Memory }) ||
            (float)getValue.Invoke(isolated, new object[] { EnemyAIEnhancement.EnemyId.Facehugger, EnemyAIEnhancement.Enhancement.Memory }) != 12f)
            throw new Exception("Batch tuning did not preserve enemy switches or category values.");
        batch.Invoke(isolated, new object[] { 3, EnemyAIEnhancement.Enhancement.AimPrediction, 128f });
        if ((float)getValue.Invoke(isolated, new object[] { EnemyAIEnhancement.EnemyId.Boneworm, EnemyAIEnhancement.Enhancement.AimPrediction }) != 128f ||
            (float)getValue.Invoke(isolated, new object[] { EnemyAIEnhancement.EnemyId.AlienFacehuggerWorm, EnemyAIEnhancement.Enhancement.AimPrediction }) != 64f)
            throw new Exception("Batch tuning did not preserve per-enemy value limits.");
        ummUi = typeof(EnemyAIEnhancement.Settings).BaseType.DeclaringType.GetNestedType("UI", BindingFlags.Public | BindingFlags.NonPublic);
        BindingFlags members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        ummInstance = ummUi.GetProperty("Instance", members).GetValue(null, null);
        if (ummInstance == null) throw new Exception("Wait for the main menu and UMM UI before starting this test.");
        originalWindow = (Rect)ummUi.GetField("mWindowRect", members).GetValue(ummInstance);
        originalSize = (Vector2)ummUi.GetField("mWindowSize", members).GetValue(ummInstance);
        originalScroll = (Vector2[])((Vector2[])ummUi.GetField("mScrollPosition", members).GetValue(ummInstance)).Clone();
        originalMod = (int)ummUi.GetProperty("ShowModSettings", members).GetValue(ummInstance, null);
        originalOpened = (bool)ummUi.GetProperty("Opened", members).GetValue(ummInstance, null);
        stateCaptured = true;
        settingsField.SetValue(null, isolated);
        System.Collections.IList mods = (System.Collections.IList)ummUi.DeclaringType.GetField("modEntries", members).GetValue(null);
        // UI.Load can precede the manager's first layout after a scripted fixture load.
        if (originalScroll.Length < mods.Count)
            ummUi.GetField("mScrollPosition", members).SetValue(ummInstance, new Vector2[mods.Count]);
        for (int i = 0; i < mods.Count; i++)
            if (mods[i].GetType().GetProperty("Assembly", members).GetValue(mods[i], null) == assembly)
                ummUi.GetProperty("ShowModSettings", members).SetValue(ummInstance, i, null);
        ummUi.GetMethod("ToggleWindow", members, null, new[] { typeof(bool) }, null).Invoke(ummInstance, new object[] { true });
        harmony = new Harmony("EnemyAIEnhancement.SettingsUiRegression");
        harmony.Patch(ui.GetMethod("Draw", Hidden),
            new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("BeginDraw", Hidden)),
            new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("EndDraw", Hidden)));
        harmony.Patch(typeof(GUILayout).GetMethod("Button", new[] { typeof(string), typeof(GUIStyle), typeof(GUILayoutOption[]) }),
            null, new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("Record", Hidden)));
        harmony.Patch(typeof(GUILayout).GetMethod("Label", new[] { typeof(string), typeof(GUIStyle), typeof(GUILayoutOption[]) }),
            null, new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("RecordLabel", Hidden)));
        harmony.Patch(typeof(GUILayout).GetMethod("Toggle", new[] { typeof(bool), typeof(string), typeof(GUIStyle), typeof(GUILayoutOption[]) }),
            null, new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("RecordToggle", Hidden)));
        harmony.Patch(typeof(GUILayout).GetMethod("SelectionGrid", new[] { typeof(int), typeof(string[]), typeof(int), typeof(GUIStyle), typeof(GUILayoutOption[]) }),
            null, new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("RecordChoices", Hidden)));
        harmony.Patch(typeof(GUILayout).GetMethod("HorizontalSlider", new[] { typeof(float), typeof(float), typeof(float), typeof(GUILayoutOption[]) }),
            null, new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("RecordSlider", Hidden)));
        harmony.Patch(typeof(GUILayout).GetMethod("TextField", new[] { typeof(string), typeof(int), typeof(GUIStyle), typeof(GUILayoutOption[]) }),
            null, new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("RecordInput", Hidden)));
        if (HudOnly)
        {
            Type display = assembly.GetType("EnemyAIEnhancement.BossHealthDisplay");
            harmony.Patch(display.GetMethod("DrawPreview", Hidden),
                new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("BeginPreview", Hidden)),
                new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("EndPreview", Hidden)));
            harmony.Patch(display.GetMethod("DrawContent", Hidden),
                new HarmonyMethod(typeof(EnemySettingsUiProbe).GetMethod("RecordPreviewFrame", Hidden)));
        }
        active = this;
        Application.logMessageReceived += OnLog;
        deadline = Time.realtimeSinceStartup + 20f;
        if (KopterOnly) view = 10;
        SelectView();
    }

    private void SelectView()
    {
        var settings = (EnemyAIEnhancement.Settings)settingsField.GetValue(null);
        int stage = HudOnly ? view / 4 : view < 24 ? view / 6 : view - 24;
        settings.SettingsLanguage = stage < 2 ? "zh" : "en";
        panelField.SetValue(null, HudOnly ? 7 : view < 24 ? view % 6 : 6);
        if (HudOnly) ui.GetField("bossStyleSection", Hidden).SetValue(null, view % 4);
        EnemyAIEnhancement.EnemyId[] first = { EnemyAIEnhancement.EnemyId.Mook, EnemyAIEnhancement.EnemyId.Facehugger,
            EnemyAIEnhancement.EnemyId.Hellhound, EnemyAIEnhancement.EnemyId.Boneworm, EnemyAIEnhancement.EnemyId.Terrorkopter,
            EnemyAIEnhancement.EnemyId.MookLauncherTank };
        if (view < 24) enemyField.SetValue(null, stage % 2 == 0 ? EnemyAIEnhancement.EnemyId.Unsupported : first[view % 6]);
        BindingFlags members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        Rect window = originalWindow;
        window.width = stage % 2 == 0 ? 970 : 810;
        window.x = (Screen.width - window.width) / 2f;
        ummUi.GetField("mWindowRect", members).SetValue(ummInstance, window);
        ummUi.GetField("mWindowSize", members).SetValue(ummInstance, new Vector2(window.width, window.height));
        Vector2[] positions = (Vector2[])ummUi.GetField("mScrollPosition", members).GetValue(ummInstance);
        positions[0] = new Vector2(0f, 400f);
        captions.Clear(); rectangles.Clear(); ready = false; settle = 2;
    }

    private static void Record(string __0, GUIStyle __1)
    {
        if (active == null || !active.capturing || Event.current.type != EventType.Repaint) return;
        active.captions.Add(__0); active.rectangles.Add(ScreenRect());
        active.controlColors.Add(__1.normal.textColor * GUI.color);
    }

    private static Rect ToScreen(Rect rect)
    {
        Vector2 a = GUIUtility.GUIToScreenPoint(rect.min), b = GUIUtility.GUIToScreenPoint(rect.max);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    private static void BeginPreview(Rect __0)
    {
        if (active == null || !active.capturing) return;
        active.drawingPreview = true; active.previewFrames.Clear();
        active.previewArea = ToScreen(__0);
        Type display = active.ui.Assembly.GetType("EnemyAIEnhancement.BossHealthDisplay");
        active.previewPosition = (int)active.ui.GetField("bossStyleSection", Hidden).GetValue(null) == 3;
        object preview = AccessTools.Method(display, "PreparePreview").Invoke(null,
            new object[] { Screen.width, Screen.height, active.previewPosition });
        active.previewCount = (int)AccessTools.Field(preview.GetType(), "Count").GetValue(preview);
    }

    private static void EndPreview() { if (active != null) active.drawingPreview = false; }

    private static void RecordPreviewFrame(object __0)
    {
        if (active == null || !active.capturing || !active.drawingPreview) return;
        active.previewFrames.Add(ToScreen((Rect)AccessTools.Field(__0.GetType(), "Frame").GetValue(__0)));
    }

    private static Rect ScreenRect()
    {
        Rect rect = GUILayoutUtility.GetLastRect();
        Vector2 point = GUIUtility.GUIToScreenPoint(new Vector2(rect.x, rect.y));
        return new Rect(point.x, point.y, rect.width, rect.height);
    }
    private static void RecordLabel(string __0, GUIStyle __1)
    {
        if (active == null || !active.capturing) return;
        active.labels.Add(__0);active.labelRects.Add(ScreenRect());active.labelStyles.Add(__1);active.lastLabel=__0;
    }
    private static void RecordToggle(string __1, GUIStyle __2)
    { if (active != null && active.capturing) { active.toggles.Add(__1); active.toggleRects.Add(ScreenRect()); active.controlColors.Add(__2.normal.textColor * GUI.color); } }
    private static void RecordChoices(string[] __1) { if (active != null && active.capturing) active.languageChoices = __1; }
    private static void RecordSlider()
    { if (active != null && active.capturing) { active.sliderCount++;active.sliderRects.Add(ScreenRect());active.sliderLabels.Add(active.lastLabel);active.sliderEnabled.Add(GUI.enabled); } }
    private static void RecordInput(ref string __result, GUIStyle __2)
    {
        if (active == null) return;
        if (active.capturing) { active.inputRects.Add(ScreenRect());active.controlColors.Add(__2.normal.textColor * GUI.color);active.inputLabels.Add(active.lastLabel);active.inputEnabled.Add(GUI.enabled); }
        if (active.inputOverride != null) __result = active.inputOverride;
    }

    private void OnGUI()
    {
        if (inputChecked || Result != "running" || ui == null) return;
        ui.GetMethod("EnsureStyles",Hidden).Invoke(null,null);
        GUILayout.BeginArea(new Rect(-2000f,-2000f,400f,260f));
        try
        {
            float precise=InputValue("precise",0.8f,10f,0.05f,1f,"7.125");
            float retained=InputValue("retained",7.125f,10f,0.05f,1f,null);
            float percent=InputValue("percent",0.15f,1f,0.05f,100f,"75");
            float partial=InputValue("partial",0.8f,10f,0.05f,1f,".");
            float capped=InputValue("capped",0.8f,10f,0.05f,1f,"999");
            float invalid=InputValue("invalid",0.8f,10f,0.05f,1f,"NaN");
            float empty=InputValue("empty",0.8f,10f,0.05f,1f,"");
            string[] rejected={"12abc","1.2.3","-1","1e2"," 2 ","汉字"};
            bool unchanged=true;
            for(int index=0;index<rejected.Length;index++)
                unchanged&=InputValue("rejected"+index,0.8f,10f,0.05f,1f,rejected[index])==0.8f;
            if (HudOnly)
            {
                inputOverride = "-125.5";
                float offset = (float)ui.GetMethod("DrawValueSlider", Hidden).Invoke(null,
                    new object[] { "probe:offset", 0f, -2000f, 2000f, 1f, 1f });
                if (offset != -125.5f) throw new Exception("position inputs must allow a leading minus sign");
                Color css = InputColor("rgba(12, 34, 56, 0.5)");
                Color pasted = InputColor("rgba(中12, 文34, 56, 0.5)");
                string filtered = (string)ui.GetField("colorInput", Hidden).GetValue(null);
                Color partialColor = InputColor("abcd");
                string partialCode = (string)ui.GetField("colorInput", Hidden).GetValue(null);
                Color expected = new Color(12f / 255f, 34f / 255f, 56f / 255f, 0.5f);
                if (Vector4.Distance((Vector4)css, (Vector4)expected) > 0.001f || pasted != css ||
                    filtered != "rgba(12, 34, 56, 0.5)" || partialCode != "abcd" || partialColor != Color.white)
                    throw new Exception("CSS letters, Chinese paste filtering or incomplete color editing mismatch");
            }
            if(Event.current.type==EventType.Repaint)
            {
                if(!Mathf.Approximately(precise,7.125f) || !Mathf.Approximately(retained,7.125f) ||
                    !Mathf.Approximately(percent,0.75f) || partial!=0.8f || capped!=10f || invalid!=0.8f || empty!=0.8f || !unchanged)
                    throw new Exception("numeric input precision, percentage, incomplete edit or bounds mismatch");
                var buffers=(System.Collections.IDictionary)ui.GetField("valueInputs",Hidden).GetValue(null);
                if((string)buffers["probe:invalid"]!="0.8")throw new Exception("non-numeric text remains visible in the input buffer");
                for(int index=0;index<rejected.Length;index++)
                    if((string)buffers["probe:rejected"+index]!="0.8")throw new Exception("invalid input was retained: "+rejected[index]);
                if((string)buffers["probe:partial"]!="." || (string)buffers["probe:empty"]!="")throw new Exception("decimal editing or deletion was blocked");
                inputChecked=true;
            }
        }
        catch(Exception error){Result="FAIL numeric input: "+error.Message;}
        finally{inputOverride=null;GUILayout.EndArea();}
    }
    private float InputValue(string name,float current,float maximum,float step,float scale,string typed)
    {
        inputOverride=typed;
        return (float)ui.GetMethod("DrawValueSlider",Hidden).Invoke(null,new object[]{"probe:"+name,current,0f,maximum,step,scale});
    }
    private Color InputColor(string typed)
    {
        inputOverride = typed;
        object text = ui.Assembly.GetType("EnemyAIEnhancement.SettingsUiLocalization").GetMethod("Get", Hidden)
            .Invoke(null, new object[] { "zh" });
        return (Color)ui.GetMethod("DrawBossColor", Hidden).Invoke(null, new object[] { Color.white, text });
    }

    private static void BeginDraw()
    {
        if (active == null || active.Result != "running" || active.ready || active.settle > 0) return;
        active.capturing = Event.current.type == EventType.Repaint;
        if (active.capturing)
        {
            active.captions.Clear(); active.rectangles.Clear(); active.labels.Clear(); active.labelRects.Clear();active.labelStyles.Clear();active.inputRects.Clear();active.sliderRects.Clear();active.controlColors.Clear();active.toggles.Clear(); active.toggleRects.Clear(); active.sliderLabels.Clear();active.inputLabels.Clear();active.sliderEnabled.Clear();active.inputEnabled.Clear();active.languageChoices = null; active.sliderCount = 0;active.lastLabel=null;
            active.outerDisabledProbe=active.view==9;
            if(active.outerDisabledProbe){active.originalGuiEnabled=GUI.enabled;GUI.enabled=false;}
        }
    }

    private static void EndDraw()
    {
        if (active == null || !active.capturing) return;
        active.capturing = false; active.ready = true;
        if(active.outerDisabledProbe){active.outerGuiRestored=!GUI.enabled;GUI.enabled=active.originalGuiEnabled;active.outerDisabledProbe=false;}
    }

    private void Update()
    {
        if (Result != "running") { Restore(); return; }
        if (Time.realtimeSinceStartup > deadline) { Result = "FAIL UI did not complete within 20 seconds"; Restore(); return; }
        if (settle > 0) { settle--; return; }
        if (!ready) return;
        try
        {
            int stage = HudOnly ? view / 4 : view < 24 ? view / 6 : view - 24;
            bool zh = stage < 2;
            string[] expected = zh ? new[] { "普通敌人", "异形", "地狱敌人", "蠕虫", "首领", "载具", "血条设置", "语言与说明" }
                : new[] { "Normal", "Aliens", "Hell", "Worms", "Bosses", "Vehicles", "Boss HUD", "Language & help" };
            if (captions.Count < 8) throw new Exception("missing top buttons");
            for (int i = 0; i < 8; i++)
            {
                if (captions[i] != expected[i] || Mathf.Abs(rectangles[i].y - rectangles[0].y) > 1f ||
                    i > 0 && rectangles[i].x <= rectangles[i - 1].xMax) throw new Exception("top navigation is not one horizontal row");
            }
            if (HudOnly)
            {
                if (previewFrames.Count != previewCount * (previewPosition ? 2 : 1)) throw new Exception("preview bars were not drawn");
                for (int i = 0; i < previewFrames.Count; i++)
                {
                    Rect frame = previewFrames[i];
                    float minX = previewPosition && i >= previewCount ? previewArea.xMax - 180f : previewArea.xMin;
                    float maxX = previewPosition && i < previewCount ? previewArea.xMax - 190f : previewArea.xMax;
                    if (frame.xMin < minX - 0.1f || frame.xMax > maxX + 0.1f ||
                        frame.yMin < previewArea.yMin - 0.1f || frame.yMax > previewArea.yMax + 0.1f)
                        throw new Exception("scaled style or screen-position preview escaped its viewport: index=" + i +
                            " frame=" + frame + " area=" + previewArea + " expectedX=" + minX + ".." + maxX);
                }
                if (!labels.Contains(zh ? "Boss 血条设置" : "Boss health bar settings")) throw new Exception("Boss HUD settings page missing");
                bool colors = view % 4 == 1, visibility = view % 4 == 2, placement = view % 4 == 3;
                if (sliderCount != (colors ? 4 : visibility ? 1 : placement ? 5 : 6) || inputRects.Count != sliderCount + (colors ? 1 : 0))
                    throw new Exception("Boss style numeric or CSS controls missing");
                if (labels.Contains(zh ? "预览内容" : "Preview source") || labels.Contains(zh ? "示例数量" : "Example count"))
                    throw new Exception("manual preview source and count controls must be removed");
                if (colors && (languageChoices == null || languageChoices.Length != 6 || !labels.Exists(s => s.Contains("rgba()"))))
                    throw new Exception("six independently editable colors or free color input missing");
                if (visibility && (languageChoices == null || string.Join("|", languageChoices) !=
                    (zh ? "自动显示|始终显示|隐藏血条" : "Automatic|Always visible|Hidden") || toggles.Count != 3 ||
                    !labels.Contains(zh ? "自动隐藏延迟（秒）" : "Auto-hide delay (seconds)")))
                    throw new Exception("display modes, spawn/damage/healing switches or hide timer missing");
                if (placement && (toggles.Count != 1 || !labels.Contains(zh ? "整组血条长度（%）" : "Bar group length (%)") ||
                    !labels.Contains(zh ? "每行条数（1～4）" : "Bars per row (1–4)") ||
                    !labels.Contains(zh ? "水平位置偏移（像素）" : "Horizontal offset (px)")))
                    throw new Exception("bar count, length, columns, last-row stretch or position controls missing");
                view++;
                if (view == 16) { Result = "PASS 16 real Boss HUD views: appearance, colors, visibility and grid placement, Chinese/English, 970/810 widths, signed position and CSS inputs; no GUI errors"; Restore(); }
                else SelectView();
                return;
            }
            if (view < 24)
            {
                int group = view % 6;
                Assembly assembly = typeof(EnemyAIEnhancement.Plugin).Assembly;
                System.Collections.IEnumerable all = (System.Collections.IEnumerable)assembly.GetType("EnemyAIEnhancement.EnemyCatalogue").GetField("All", Hidden).GetValue(null);
                if (captions[8] != (zh ? "批量调整" : "Batch adjustments") || rectangles[8].y < rectangles[0].yMax)
                    throw new Exception("pinned batch entry missing or not below navigation");
                int button = 9;
                foreach (object enemy in all)
                {
                    Type type = enemy.GetType();
                    if ((int)type.GetField("Group", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(enemy) != group) continue;
                    string name = (string)type.GetField(zh ? "Chinese" : "English", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(enemy);
                    if (captions[button] != name || captions[button].Contains(" / ")) throw new Exception("enemy caption language mismatch");
                    if (rectangles[button].width > 175f) throw new Exception("enemy column did not shrink");
                    if (name == "Alien Facehugger Worm Behind" && rectangles[button].height <= 38f) throw new Exception("long enemy caption did not wrap");
                    button++;
                }
                object text = assembly.GetType("EnemyAIEnhancement.SettingsUiLocalization").GetMethod("Get", Hidden).Invoke(null, new object[] { zh ? "zh" : "en" });
                if (stage % 2 == 0)
                {
                    string[] groupNames = zh ? new[] { "普通敌人", "异形", "地狱敌人", "蠕虫", "首领", "载具" }
                        : new[] { "Normal", "Aliens", "Hell", "Worms", "Bosses", "Vehicles" };
                    if ((EnemyAIEnhancement.EnemyId)enemyField.GetValue(null) != EnemyAIEnhancement.EnemyId.Unsupported ||
                        labels[0] != groupNames[group] + (zh ? " · 批量调整" : " · Batch adjustments"))
                        throw new Exception("batch heading or selection mismatch");
                    int members = 0, expectedSliders = 1;
                    foreach (object enemy in all)
                    {
                        Type type = enemy.GetType();
                        if ((int)type.GetField("Group", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(enemy) == group) members++;
                    }
                    if (!labels.Contains((zh ? "血量倍数 · 适用敌人：" : "Health multiplier · Applicable enemies: ") + members))
                        throw new Exception("batch health adjustment missing");
                    foreach (EnemyAIEnhancement.Enhancement feature in Enum.GetValues(typeof(EnemyAIEnhancement.Enhancement)))
                    {
                        if (feature == EnemyAIEnhancement.Enhancement.None) continue;
                        bool supported = false;
                        foreach (object enemy in all)
                        {
                            Type type = enemy.GetType();
                            object id = type.GetField("Id", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(enemy);
                            if ((int)type.GetField("Group", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(enemy) == group &&
                                (bool)assembly.GetType("EnemyAIEnhancement.EnemyTuning").GetMethod("Supports", Hidden).Invoke(null, new[] { id, (object)feature })) supported = true;
                        }
                        if (!supported) continue;
                        string featureName = (string)text.GetType().GetMethod("FeatureName", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(text, new object[] { EnemyAIEnhancement.EnemyId.Unsupported, feature });
                        if (!labels.Exists(label => label.StartsWith(featureName + (zh ? " · 适用敌人：" : " · Applicable enemies: "), StringComparison.Ordinal)))
                            throw new Exception("batch feature missing: " + feature);
                        expectedSliders++;
                    }
                    int resetButtons = 0;
                    for (int i = 8; i < captions.Count; i++)
                        if (captions[i] == (zh ? "恢复本项默认值" : "Reset this value to defaults")) resetButtons++;
                    if (sliderCount != expectedSliders || resetButtons != expectedSliders)
                        throw new Exception("batch sliders or reset buttons mismatch");
                }
                else
                {
                object selected = ((System.Collections.IDictionary)assembly.GetType("EnemyAIEnhancement.EnemyCatalogue").GetField("ById", Hidden).GetValue(null))[enemyField.GetValue(null)];
                string enemyName = (string)selected.GetType().GetField(zh ? "Chinese" : "English", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(selected);
                if (labels[0] != enemyName || captions[button] != (zh ? "本敌人全部开启" : "Enable all for this enemy") || captions[button + 1] != (zh ? "本敌人全部关闭" : "Disable all for this enemy"))
                    throw new Exception("heading or bulk button language mismatch");
                int featureIndex = 0, expectedSliders = 1;
                if (!labels.Contains((zh ? "血量倍数：" : "Health multiplier: ") + "1×")) throw new Exception("missing individual health slider");
                EnemyAIEnhancement.Enhancement features = (EnemyAIEnhancement.Enhancement)selected.GetType().GetField("Features", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(selected);
                foreach (EnemyAIEnhancement.Enhancement feature in Enum.GetValues(typeof(EnemyAIEnhancement.Enhancement)))
                {
                    if (feature == EnemyAIEnhancement.Enhancement.None || (features & feature) == 0) continue;
                    string name = (string)text.GetType().GetMethod("FeatureName", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(text, new[] { enemyField.GetValue(null), (object)feature });
                    bool enabled = (EnemyAIEnhancement.EnemyId)enemyField.GetValue(null) != EnemyAIEnhancement.EnemyId.Terrorkopter || feature != EnemyAIEnhancement.Enhancement.Pursuit;
                    if (toggles[featureIndex] != name + (enabled ? (zh ? " · 已开启" : " · On") : (zh ? " · 已关闭" : " · Off")) || toggleRects[featureIndex].x < rectangles[8].xMax)
                        throw new Exception("feature language or right column mismatch: " + feature);
                    string description = (string)text.GetType().GetMethod("FeatureHelp", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(text, new[] { selected, (object)feature });
                    if (!labels.Contains(description)) throw new Exception("missing localized feature help: " + feature);
                    string helpEnemyName=(string)selected.GetType().GetField(zh?"Chinese":"English",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(selected);
                    if(description.StartsWith(helpEnemyName+":",StringComparison.Ordinal))throw new Exception("redundant enemy prefix in feature help");
                    if(labelRects[labels.IndexOf(description)].width<toggleRects[featureIndex].width-2f)throw new Exception("feature help does not use the available card width");
                    if ((bool)assembly.GetType("EnemyAIEnhancement.EnemyTuning").GetMethod("Supports", Hidden).Invoke(null, new[] { enemyField.GetValue(null), (object)feature })) expectedSliders++;
                    featureIndex++;
                }
                if (toggles.Count != featureIndex) throw new Exception("feature control count mismatch");
                if ((bool)assembly.GetType("EnemyAIEnhancement.EnemyTuning").GetMethod("Supports", Hidden).Invoke(null,
                    new[] { enemyField.GetValue(null), (object)EnemyAIEnhancement.Enhancement.ResponseTime })) expectedSliders++;
                if ((EnemyAIEnhancement.EnemyId)enemyField.GetValue(null) == EnemyAIEnhancement.EnemyId.Terrorkopter)
                {
                    expectedSliders += 4;
                    if (!labels.Contains(zh ? "机枪首发预热：0.8 秒" : "Chaingun warmup before first shot: 0.8 s"))
                        throw new Exception("localized helicopter warmup slider missing");
                    string[] headings=zh?new[]{"机枪首发预热：","机枪每轮冷却：","机枪扫射站位距离：","近距回撤触发范围："}
                        :new[]{"Chaingun warmup before first shot:","Chaingun burst cooldown:","Chaingun firing distance:","Close-range retreat trigger:"};
                    foreach(string heading in headings)
                    {
                        int index=labels.FindIndex(value=>value.StartsWith(heading,StringComparison.Ordinal));
                        if(index<1 || labelStyles[index].normal.textColor!=Color.white)throw new Exception("subheading is missing or not white: "+heading);
                        if(labelRects[index].y-labelRects[index-1].yMax<18f)throw new Exception("subheading needs one blank line after the preceding help: "+heading);
                    }
                    if(!labels.Exists(value=>value.Contains(zh?"原版没有统一的固定反应秒数":"Native reaction has no single fixed duration")))throw new Exception("native response explanation missing");
                }
                if (sliderCount != expectedSliders) throw new Exception("feature slider count mismatch: actual=" + sliderCount + " expected=" + expectedSliders);
                }
            }
            else if (languageChoices == null || string.Join("|", languageChoices) != (zh ? "跟随系统|英文|中文" : "Follow system|English|Chinese"))
                throw new Exception("language choices mismatch");
            if(inputRects.Count!=sliderCount)throw new Exception("every slider needs a numeric input");
            for(int index=0;index<inputRects.Count;index++)
                if(inputRects[index].width<72f || inputRects[index].x<sliderRects[index].xMax || sliderRects[index].width<100f)
                    throw new Exception("slider and numeric input overlap or have insufficient width");
            for(int index=0;index<labels.Count;index++)
            {
                Color expectedTextColor=labelStyles[index].fontSize==13?new Color(1f,0.65f,0.25f,1f):Color.white;
                if(labelStyles[index].normal.textColor!=expectedTextColor)throw new Exception("label text color mismatch: "+labels[index]);
                if(labels[index].StartsWith(zh?"上限：":"Maximum:",StringComparison.Ordinal) && labelStyles[index].wordWrap)
                    throw new Exception("compact range captions should remain on one line");
            }
            if(controlColors.Exists(color=>color!=Color.white))throw new Exception("button, toggle or numeric text is tinted instead of white");
            if(view==9)
            {
                if(!outerGuiRestored || sliderEnabled.Exists(enabled=>enabled) || inputEnabled.Exists(enabled=>enabled))
                    throw new Exception("outer disabled GUI state leaked into controls or was not restored");
            }
            if(view==22)
            {
                ExpectControlEnabled("Chaingun firing distance:",false);
                ExpectControlEnabled("Close-range retreat trigger:",false);
                ExpectControlEnabled("Chaingun warmup before first shot:",true);
                ExpectControlEnabled("Chaingun burst cooldown:",true);
            }
            view++;
            if (KopterOnly)
            {
                if (view == 11) { view = 22; SelectView(); return; }
                Result = inputChecked?"PASS Chinese/English helicopter controls, white headings and controls, orange help and 13 numeric input checks: invalid characters rejected, decimal editing and deletion retained; no GUI errors.":"FAIL numeric input checks did not run";
                Restore(); return;
            }
            if (view == 28) { Result = inputChecked?"PASS 28 real UMM views: Chinese/English, 970/810 widths, white buttons, toggles, headings and inputs, orange help and limits, blank lines, full-width help, compact limits and 13 numeric input checks; no GUI errors.":"FAIL numeric input checks did not run"; Restore(); }
            else SelectView();
        }
        catch (Exception error) { Result = "FAIL view=" + view + " " + error.Message; Restore(); }
    }
    private void ExpectControlEnabled(string heading,bool expected)
    {
        int slider=sliderLabels.FindIndex(value=>value!=null&&value.StartsWith(heading,StringComparison.Ordinal));
        int input=inputLabels.FindIndex(value=>value!=null&&value.StartsWith(heading,StringComparison.Ordinal));
        if(slider<0||input<0||sliderEnabled[slider]!=expected||inputEnabled[input]!=expected)
            throw new Exception("control enabled state mismatch: "+heading+" slider="+(slider<0?"missing":sliderEnabled[slider].ToString())+
                " input="+(input<0?"missing":inputEnabled[input].ToString()));
    }
    private void OnLog(string message, string stack, LogType type)
    {
        if (capturing && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
            Result = "FAIL GUI log at view=" + view + ": " + message;
    }
    private void Restore()
    {
        if (restored) return;
        restored = true; capturing = false;
        if (!stateCaptured) return;
        Application.logMessageReceived -= OnLog;
        if (harmony != null) harmony.UnpatchAll(harmony.Id);
        settingsField.SetValue(null, originalSettings); panelField.SetValue(null, originalPanel); enemyField.SetValue(null, originalEnemy);
        ui.GetField("enemyScroll", Hidden).SetValue(null, originalEnemyScroll);
        ui.GetField("scrollPosition", Hidden).SetValue(null, originalFeatureScroll);
        BindingFlags members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        ummUi.GetField("mWindowRect", members).SetValue(ummInstance, originalWindow);
        ummUi.GetField("mWindowSize", members).SetValue(ummInstance, originalSize);
        ummUi.GetField("mScrollPosition", members).SetValue(ummInstance, originalScroll);
        ummUi.GetProperty("ShowModSettings", members).SetValue(ummInstance, originalMod, null);
        ummUi.GetMethod("ToggleWindow", members, null, new[] { typeof(bool) }, null).Invoke(ummInstance, new object[] { originalOpened });
        active = null;
    }
    private void OnDestroy() { Restore(); }
}
