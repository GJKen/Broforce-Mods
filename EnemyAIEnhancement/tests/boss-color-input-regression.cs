// #name Boss Color Input Regression
// #description Observe real mouse events. Modes: start, status, square-start/check, hue-start/check. Unload to restore settings.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public static class BossColorInputRegression
{
    public static BossColorInputProbe Probe;
    public static void Main()
    {
        string mode = ScriptContext.GetArg("mode", "start");
        if (mode == "start")
        {
            if (!Connect.IsOffline || !LevelSelectionController.IsMainMenuScene) throw new Exception("Offline main menu required");
            if (Probe != null) UnityEngine.Object.DestroyImmediate(Probe.gameObject);
            Probe = new GameObject("BossColorInputProbe").AddComponent<BossColorInputProbe>();
            try { Probe.Initialize(); }
            catch { UnityEngine.Object.DestroyImmediate(Probe.gameObject); Probe = null; throw; }
        }
        else if (mode.EndsWith("-start")) Probe.BeginDrag();
        else if (mode.EndsWith("-check")) Probe.CheckDrag(mode);
        ScriptContext.Logger(Probe.Status());
    }
    public static void Unload() { if (Probe != null) UnityEngine.Object.DestroyImmediate(Probe.gameObject); }
}

public class BossColorInputProbe : MonoBehaviour
{
    private const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    private Type ui;
    private FieldInfo settings;
    private Harmony harmony;
    private object original, isolated;
    private static BossColorInputProbe active;
    private readonly List<string> trace = new List<string>();
    private Rect area;
    private Color clicked;
    private int moves, startMoves;
    private bool captured;

    public void Initialize()
    {
        ui = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.SettingsUI");
        settings = typeof(EnemyAIEnhancement.Plugin).GetField("Settings", F);
        original = settings.GetValue(null);
        isolated = new EnemyAIEnhancement.Settings();
        ui.Assembly.GetType("EnemyAIEnhancement.Settings").GetMethod("InitializeEnemies", F).Invoke(isolated, null);
        settings.SetValue(null, isolated);
        active = this;
        harmony = new Harmony("EnemyAIEnhancement.BossColorInputRegression");
        harmony.Patch(ui.GetMethod("DrawColorPicker", F), new HarmonyMethod(typeof(BossColorInputProbe), "BeforePicker"),
            new HarmonyMethod(typeof(BossColorInputProbe), "AfterPicker"));
        harmony.Patch(ui.GetMethod("MovePicker", F), null, new HarmonyMethod(typeof(BossColorInputProbe), "Moved"));
        harmony.Patch(isolated.GetType().GetMethod("Save", F | BindingFlags.DeclaredOnly), new HarmonyMethod(typeof(BossColorInputProbe), "Save"));
        ui.GetField("selectedPanel", F).SetValue(null, 7);
        ui.GetField("bossStyleSection", F).SetValue(null, 1);
        ui.GetField("selectedBossColor", F).SetValue(null, 0);
        ui.GetField("scrollPosition", F).SetValue(null, Vector2.zero);
        Type manager = typeof(EnemyAIEnhancement.Settings).BaseType.DeclaringType;
        Type umm = manager.GetNestedType("UI", F);
        harmony.Patch(umm.GetMethod("OnGUI", F), new HarmonyMethod(typeof(BossColorInputProbe), "BeforeRoot"));
        object instance = umm.GetProperty("Instance", F).GetValue(null, null);
        IList entries = (IList)manager.GetField("modEntries", F).GetValue(null);
        for (int i = 0; i < entries.Count; i++)
            if ((Assembly)entries[i].GetType().GetProperty("Assembly", F).GetValue(entries[i], null) == ui.Assembly)
                umm.GetProperty("ShowModSettings", F).SetValue(instance, i, null);
        ((Vector2[])umm.GetField("mScrollPosition", F).GetValue(instance))[0] = new Vector2(0f, 400f);
        umm.GetMethod("ToggleWindow", F, null, new[] { typeof(bool) }, null).Invoke(instance, new object[] { true });
    }
    private Color Current() { return ((EnemyAIEnhancement.Settings)isolated).BossBar.TextColor; }
    public void BeginDrag() { clicked = Current(); startMoves = moves; }
    public void CheckDrag(string mode)
    {
        if (moves <= startMoves || Current() == clicked) throw new Exception("FAIL " + mode + ": no update during held mouse movement");
        trace.Add("PASS " + mode + " changed color while held");
    }
    public string Status()
    {
        return "area=" + area + " captured=" + captured + " moves=" + moves + " color=" + Current() + " held=" + Input.GetMouseButton(0) + " hot=" + GUIUtility.hotControl + "\n" + string.Join("\n", trace.ToArray());
    }
    private static bool Save(object __instance) { return active == null || !object.ReferenceEquals(__instance, active.isolated); }
    private static void BeforePicker()
    {
        Event input = Event.current;
        if (active.trace.Count < 50 && (input.rawType == EventType.MouseDown || input.rawType == EventType.MouseDrag || input.rawType == EventType.MouseUp))
            active.trace.Add("event=" + input.type + " raw=" + input.rawType + " hot=" + GUIUtility.hotControl);
    }
    private static void BeforeRoot()
    {
        if (active.trace.Count < 50 && Event.current.type != EventType.Layout && Event.current.type != EventType.Repaint)
            active.trace.Add("root=" + Event.current.type + " raw=" + Event.current.rawType + " hot=" + GUIUtility.hotControl);
    }
    private static void Moved() { active.moves++; }
    private static void AfterPicker()
    {
        if (Event.current.type != EventType.Repaint) return;
        Rect local = GUILayoutUtility.GetLastRect();
        Vector2 top = GUIUtility.GUIToScreenPoint(new Vector2(local.x, local.y));
        active.area = new Rect(top.x, top.y, local.width, local.height); active.captured = true;
    }
    private void OnDestroy()
    {
        if (original != null) settings.SetValue(null, original);
        if (harmony != null) harmony.UnpatchAll(harmony.Id);
        if (active == this) active = null;
    }
}
