// #name Boss Health Display Regression
// #description Spawn visibility, independent ten-second damage/healing timers, cleanup and responsive bar layout.
using System;
using System.Linq;
using System.Reflection;
using System.IO;
using System.Xml.Serialization;
using EnemyAIEnhancement;
using HarmonyLib;
using Networking;
using Unity_Inspector_Mod;
using UnityEngine;

public static class BossHealthDisplayRegression
{
    private static readonly BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly Type display = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.BossHealthDisplay");
    private static int passed;

    public static void Main()
    {
        if (ScriptContext.GetArg("mode", "") == "localization") { CheckLocalization(); return; }
        if (ScriptContext.GetArg("mode", "") == "style") { CheckStyle(); return; }
        if (!Connect.IsOffline || !HeroController.PlayerIsAlive(0) || PauseController.Paused) throw new Exception("Offline unpaused healthy hero required");
        Unit first = null, second = null, third = null;
        FieldInfo settingsField = typeof(EnemyAIEnhancement.Plugin).GetField("Settings", flags);
        object originalSettings = settingsField.GetValue(null);
        bool enabled = (bool)typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", flags).GetValue(null);
        Vector3 site = new Vector3(480f, Map.Height * 16f - 200f, 0f);
        passed = 0;
        try
        {
            EnemyAIEnhancement.Settings isolated = new EnemyAIEnhancement.Settings { SettingsLanguage = "zh" };
            AccessTools.Method(isolated.GetType(), "InitializeEnemies").Invoke(isolated, null);
            settingsField.SetValue(null, isolated);
            Toggle(true);
            GameObject hud = (GameObject)display.GetField("host", flags).GetValue(null);
            try
            {
                PauseController.SetIntermissionPause(true);
                Check(hud.activeInHierarchy, "native pause keeps the persistent HUD host active");
            }
            finally { PauseController.SetIntermissionPause(false); }
            Check(hud.activeInHierarchy && !PauseController.Paused, "HUD host survives native pause and resume");
            Call(display, "Reset");
            first = Make("CR666", site + Vector3.left * 80f);
            second = Make("Terrorbot", site + Vector3.right * 80f);
            third = Make("Megacockter", site + Vector3.up * 80f);
            Call(typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.BossController"), "Observe", first);
            Check((int)Call(display, "Count") == 3 && (bool)Call(display, "IsTracked", first) &&
                (bool)Call(display, "IsTracked", second) && (bool)Call(display, "IsTracked", third),
                "Start-registered Bosses survive first AI map initialization");

            float now = Time.time;
            Call(display, "ObserveHealth", first, now);
            Call(display, "ObserveHealth", second, now);
            Call(display, "ObserveHealth", third, now);
            Check((bool)Call(display, "IsVisible", first, now) && (bool)Call(display, "IsVisible", second, now) &&
                (bool)Call(display, "IsVisible", third, now),
                "registered Bosses start visible without taking damage");
            Call(display, "Track", first);
            Call(display, "ObserveHealth", first, now + 9.9f);
            Check((bool)Call(display, "IsVisible", first, now + 9.9f), "spawn visibility lasts ten seconds");
            Check(!(bool)Call(display, "IsVisible", first, now + 10.1f) && !(bool)Call(display, "IsVisible", second, now + 10.1f) &&
                !(bool)Call(display, "IsVisible", third, now + 10.1f),
                "unchanged health and repeated tracking do not extend spawn visibility");

            first.health -= 50;
            Call(display, "ObserveHealth", first, now + 10.2f);
            Check((bool)Call(display, "IsVisible", first, now + 10.3f) && !(bool)Call(display, "IsVisible", second, now + 10.3f),
                "damage to A shows only A");
            Check((string)Call(display, "ValueText", first) == (first.health + " / " + first.maxHealth),
                "current and maximum health text updates inside the frame");

            second.health -= 75;
            Call(display, "ObserveHealth", second, now + 11.2f);
            Check((bool)Call(display, "IsVisible", first, now + 20.1f) && (bool)Call(display, "IsVisible", second, now + 20.1f),
                "damage to B starts an independent display timer");
            Check(!(bool)Call(display, "IsVisible", first, now + 20.3f) && (bool)Call(display, "IsVisible", second, now + 20.3f),
                "A hides on its own timer while B remains visible");
            Check(!(bool)Call(display, "IsVisible", second, now + 21.3f), "B hides on its own ten-second timer");

            first.health -= 1;
            Call(display, "ObserveHealth", first, now + 22f);
            first.health -= 1;
            Call(display, "ObserveHealth", first, now + 30f);
            Check((bool)Call(display, "IsVisible", first, now + 32.1f) && (bool)Call(display, "IsVisible", first, now + 39.9f) &&
                !(bool)Call(display, "IsVisible", first, now + 40.1f) && !(bool)Call(display, "IsVisible", second, now + 32.1f),
                "repeated damage restarts only the affected Boss's full ten-second timer");
            first.health += 1;
            Call(display, "ObserveHealth", first, now + 40.2f);
            Check((bool)Call(display, "IsVisible", first, now + 40.3f) && !(bool)Call(display, "IsVisible", second, now + 40.3f) &&
                (string)Call(display, "ValueText", first) == (first.health + " / " + first.maxHealth),
                "partial healing reveals a hidden Boss and updates its health text independently");
            first.health = first.maxHealth;
            Call(display, "ObserveHealth", first, now + 49f);
            Check((bool)Call(display, "IsVisible", first, now + 50.3f) && (bool)Call(display, "IsVisible", first, now + 58.9f) &&
                !(bool)Call(display, "IsVisible", first, now + 59.1f),
                "healing to full restarts ten seconds of visibility and then hides normally");

            Mech goliath = (Mech)second;
            int bodyHealth = second.health;
            int armHealth = goliath.chainGun1.health;
            float woundedFill = second.GetHealthPercentage();
            goliath.chainGun1.health -= 1;
            Call(display, "ObserveHealth", second, now + 60f);
            Check(second.health == bodyHealth && second.GetHealthPercentage() == woundedFill &&
                (bool)Call(display, "IsVisible", second, now + 60.1f),
                "gun-only damage shows wounded Goliath even when native minimum fill stays unchanged");
            Check(!(bool)Call(display, "IsVisible", second, now + 70.1f), "wounded Goliath gun damage expires after ten seconds");
            goliath.chainGun1.health = armHealth;
            Call(display, "ObserveHealth", second, now + 70.2f);
            Check(second.GetHealthPercentage() == woundedFill && (bool)Call(display, "IsVisible", second, now + 70.3f) &&
                !(bool)Call(display, "IsVisible", first, now + 70.3f),
                "gun-only healing reveals wounded Goliath even when native minimum fill stays unchanged");
            second.health = second.maxHealth;
            Call(display, "ObserveHealth", second, now + 80.4f);
            Check((bool)Call(display, "IsVisible", second, now + 80.5f), "body healing reveals a hidden Goliath");
            int healedBodyHealth = second.health;
            float priorGoliathFill = second.GetHealthPercentage();
            goliath.chainGun1.health -= 1;
            Call(display, "ObserveHealth", second, now + 90.6f);
            int combinedHealth = second.health + Mathf.Clamp(goliath.chainGun1.health, 0, goliath.chainGun1.maxHealth) +
                Mathf.Clamp(goliath.chainGun2.health, 0, goliath.chainGun2.maxHealth);
            int combinedMaximum = second.maxHealth + goliath.chainGun1.maxHealth + goliath.chainGun2.maxHealth;
            string expectedGoliathValue = "机体 " + second.health + "/" + second.maxHealth + " 总 " + combinedHealth + "/" + combinedMaximum;
            Check(bodyHealth < healedBodyHealth && second.health == healedBodyHealth && goliath.chainGun1.health == armHealth - 1 &&
                second.GetHealthPercentage() < priorGoliathFill && (bool)Call(display, "IsVisible", second, now + 90.7f) &&
                !(bool)Call(display, "IsVisible", first, now + 90.7f) && !(bool)Call(display, "IsVisible", third, now + 90.7f),
                "only Goliath gun damage shows its HUD while the body and other Bosses stay undamaged and hidden");
            Check((string)Call(display, "ValueText", second) == expectedGoliathValue,
                "Goliath value reports both native body and combined body plus guns health sources");
            object goliathLayout = LayoutAt(1, 320, 240);
            Rect goliathFrame = (Rect)Get(goliathLayout, "Frame"), goliathValue = (Rect)Get(goliathLayout, "Value");
            Check(goliathValue.width >= 150f && goliathValue.xMin >= goliathFrame.xMin && goliathValue.xMax <= goliathFrame.xMax,
                "composite Goliath value gets enough narrow-screen frame width");
            Check(!(bool)Call(display, "IsVisible", second, now + 100.7f), "Goliath gun damage timer hides independently");

            AccessTools.Field(typeof(MammothKopter), "propaneHitsLeft").SetValue(third, 4);
            Call(display, "ObserveHealth", third, now + 101f);
            Check((string)Call(display, "ValueText", third) == "4 / 5" && (bool)Call(display, "IsVisible", third, now + 101.1f),
                "Megacockter uses its native propane health source and damage trigger");
            Check(!(bool)Call(display, "IsVisible", third, now + 111.1f), "Megacockter damage visibility expires after ten seconds");
            AccessTools.Field(typeof(MammothKopter), "propaneHitsLeft").SetValue(third, 5);
            Call(display, "ObserveHealth", third, now + 111.2f);
            Check((string)Call(display, "ValueText", third) == "5 / 5" && (bool)Call(display, "IsVisible", third, now + 111.3f) &&
                !(bool)Call(display, "IsVisible", third, now + 121.3f),
                "Megacockter propane recovery reveals its HUD for ten seconds");

            object narrow = LayoutAt(0, 320, 240);
            Rect frame = (Rect)Get(narrow, "Frame"), name = (Rect)Get(narrow, "Name"),
                value = (Rect)Get(narrow, "Value"), bar = (Rect)Get(narrow, "Bar");
            Check(frame.xMin >= 0f && frame.xMax <= 320f && value.xMin >= frame.xMin && value.xMax <= frame.xMax &&
                value.yMin >= bar.yMin && value.yMax <= bar.yMax && bar.xMin >= frame.xMin && bar.xMax <= frame.xMax &&
                name.xMin >= bar.xMin && name.xMax < value.xMin &&
                Mathf.Abs(name.center.y - bar.center.y) < 0.01f && Mathf.Abs(value.center.y - bar.center.y) < 0.01f &&
                bar.height >= (int)Call(display, "FontSize") + 4f,
                "narrow-screen name and health stay left and right, vertically aligned inside the fill without overlap");
            Check((int)Call(display, "FontSize") >= 10, "default health text keeps a readable size");
            CheckPlacement(first, second, third, isolated.BossBar);

            UnityEngine.Object.DestroyImmediate(first.gameObject);
            first = null;
            display.GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(UnityEngine.Object.FindObjectOfType(display), null);
            Check((int)Call(display, "Count") == 2, "destroyed Boss is removed by the next HUD Update");
            CheckVisibility(second, third, isolated.BossBar);
            ScriptContext.Logger("PASS " + passed + " Boss health display checks");
        }
        finally
        {
            if (first != null) UnityEngine.Object.DestroyImmediate(first.gameObject);
            if (second != null) UnityEngine.Object.DestroyImmediate(second.gameObject);
            if (third != null) UnityEngine.Object.DestroyImmediate(third.gameObject);
            Call(display, "Reset");
            settingsField.SetValue(null, originalSettings);
            Toggle(enabled);
        }
    }

    private static void CheckVisibility(Unit body, Unit other, BossHealthStyle settings)
    {
        float now = Time.time + 200f;
        settings.ShowOnSpawn = false; settings.ShowOnDamage = false; settings.DisplayDuration = 2f;
        Call(display, "Forget", body); Call(display, "Track", body);
        Check(!(bool)Call(display, "IsVisible", body, Time.time), "spawn display can be disabled");
        body.health--; Call(display, "ObserveHealth", body, now);
        Check(!(bool)Call(display, "IsVisible", body, now), "disabled damage trigger does not show the bar");
        body.health++; Call(display, "ObserveHealth", body, now + 1f);
        Check((bool)Call(display, "IsVisible", body, now + 2.9f) && !(bool)Call(display, "IsVisible", body, now + 3f),
            "enabled healing uses the configured two-second timeout and strict expiry");
        settings.DisplayDuration = 5f;
        Check((bool)Call(display, "IsVisible", body, now + 4f), "editing the timeout immediately applies to the current timer");
        settings.Visibility = BossHealthVisibility.Hidden;
        Check(!(bool)Call(display, "IsVisible", body, now + 1.1f) &&
            (bool)Call(display, "InterceptNativeSet", HealthBar.Instance, body), "Hidden suppresses both custom and native Boss bars");
        settings.Visibility = BossHealthVisibility.Always;
        Check((bool)Call(display, "IsVisible", body, now + 1000f) && (bool)Call(display, "IsVisible", other, now + 1000f),
            "Always visible bypasses expired timers for both Bosses");
        body.gameObject.SetActive(false);
        Check(!(bool)Call(display, "IsVisible", body, now + 1000f), "Always visible still hides inactive Bosses");
        body.gameObject.SetActive(true);
        settings.Visibility = BossHealthVisibility.Automatic;
        settings.ShowOnHealing = false;
        body.health++; Call(display, "ObserveHealth", body, now + 7f);
        Check(!(bool)Call(display, "IsVisible", body, now + 7f), "disabled healing trigger does not restart the timer");
        settings.ShowOnDamage = true;
        body.health--; Call(display, "ObserveHealth", body, now + 8f);
        Check((bool)Call(display, "IsVisible", body, now + 8.1f) && !(bool)Call(display, "IsVisible", other, now + 8.1f) &&
            !(bool)Call(display, "IsVisible", body, now + 13.1f), "damage restarts only its own Boss timer after mode changes");
        settings.ShowOnSpawn = true;
        Call(display, "Forget", body); Call(display, "Track", body);
        float born = Time.time;
        Check((bool)Call(display, "IsVisible", body, born), "spawn trigger can be re-enabled");
        Call(display, "Track", body);
        Check(!(bool)Call(display, "IsVisible", body, born + 5.1f), "repeated tracking does not extend a configured spawn timer");
    }

    private static void CheckPlacement(Unit first, Unit second, Unit third, BossHealthStyle settings)
    {
        settings.Visibility = BossHealthVisibility.Always;
        Check(PreviewCount() == 3, "unlimited mode includes all three Boss bars");
        settings.MaximumVisibleBars = 2;
        Check(PreviewCount() == 2, "display count respects the configured cap");
        settings.MaximumVisibleBars = 1; first.gameObject.SetActive(false);
        Check(PreviewCount() == 1 && (bool)Call(display, "IsVisible", second, Time.time),
            "a later Boss fills the slot after an earlier Boss becomes inactive");
        first.gameObject.SetActive(true); settings.MaximumVisibleBars = 0; settings.BarsPerRow = 2;
        Rect a = (Rect)Get(LayoutAt(0, 1366, 768), "Frame");
        Rect b = (Rect)Get(LayoutAt(1, 1366, 768), "Frame");
        Rect c = (Rect)Get(LayoutAt(2, 1366, 768), "Frame");
        Check(a.y == b.y && a.xMax < b.xMin && c.y > a.y && Mathf.Abs(c.width - (b.xMax - a.xMin)) < 0.01f,
            "three real Bosses use two bars above a full-width final bar");
        settings.OffsetX = -30f; settings.OffsetY = 50f;
        Rect moved = (Rect)Get(LayoutAt(0, 1366, 768), "Frame");
        Check(Mathf.Abs(moved.x - a.x + 30f) < 0.01f && Mathf.Abs(moved.y - a.y - 50f) < 0.01f,
            "horizontal and vertical signed offsets move the group by the requested pixels");
        settings.OffsetX = 2000f; settings.OffsetY = 2000f;
        Rect edge = (Rect)Get(LayoutAt(2, 1366, 768), "Frame");
        Check(edge.xMax <= 1358.01f && edge.yMax <= 760.01f, "group placement stops at the right and bottom screen edges");
        settings.OffsetX = -2000f; settings.OffsetY = -2000f;
        edge = (Rect)Get(LayoutAt(0, 1366, 768), "Frame");
        Check(edge.xMin >= 8f && edge.yMin >= 8f, "group placement stops at the left and top screen edges");
        CheckPreviewAndEdges(first, second, third, settings);
        settings.OffsetX = settings.OffsetY = 0f; settings.BarsPerRow = 1; settings.Visibility = BossHealthVisibility.Automatic;
    }

    private static void CheckPreviewAndEdges(Unit first, Unit second, Unit third, BossHealthStyle settings)
    {
        Unit[] bodies = { first, second, third };
        settings.Width = 36f; settings.BarsPerRow = 2; settings.OffsetX = -100f; settings.OffsetY = -89f;
        object preview = Call(display, "PreparePreview", 1366, 768, false);
        System.Collections.IList layouts = (System.Collections.IList)Get(preview, "Layouts");
        for (int i = 0; i < bodies.Length; i++)
        {
            object actual = Call(display, "LayoutForScreen", bodies[i], 1366, 768, 3, i);
            object layout = layouts[i];
            Check(new[] { "Frame", "Bar", "Name", "Value" }.All(field => (Rect)Get(actual, field) == (Rect)Get(layout, field)),
                "preview matches actual rectangles, including body-specific text allocation, for Boss " + i);
        }
        try
        {
            settings.MaximumVisibleBars = 2;
            preview = Call(display, "PreparePreview", 1366, 768, false);
            Check((bool)Get(preview, "Live") && (int)Get(preview, "Count") == 2,
                "default preview follows the actual Boss count and cap");
            settings.Visibility = BossHealthVisibility.Hidden;
            preview = Call(display, "PreparePreview", 1366, 768, false);
            Check(!(bool)Get(preview, "Live") && (int)Get(preview, "Count") == 1,
                "one style preview remains when no Boss bars are visible");
        }
        finally { settings.Visibility = BossHealthVisibility.Always; settings.MaximumVisibleBars = 0; }
        settings.OffsetX = 0f; settings.OffsetY = 0f;
        Rect start = (Rect)Get(LayoutAt(0, 1366, 768), "Frame");
        settings.OffsetY = -1f;
        Rect up = (Rect)Get(LayoutAt(0, 1366, 768), "Frame");
        Check(Mathf.Abs(start.y - up.y - 1f) < 0.01f, "small negative vertical offsets still move by one pixel");
        settings.Border = 0f; settings.Height = 50f; settings.FontSize = 36f;
        settings.ShadowDistance = 12f; settings.TextOutline = 3f;
        foreach (float angle in new[] { 0f, 90f, 180f, 270f })
        {
            settings.ShadowAngle = angle; settings.OffsetX = settings.OffsetY = -2000f;
            object layout = LayoutAt(0, 1366, 768);
            Rect bounds = (Rect)Call(display, "VisualBounds", layout);
            Check(bounds.xMin >= 7.99f && bounds.yMin >= 7.99f, "negative offsets keep text, outline and shadow inside at angle " + angle);
        }
        Rect stopped = (Rect)Get(LayoutAt(0, 1366, 768), "Frame");
        settings.OffsetY = -100f;
        Check((Rect)Get(LayoutAt(0, 1366, 768), "Frame") == stopped,
            "larger negative offsets stop moving after reaching the top edge");
        settings.Height = 300f; settings.Border = 12f; settings.BarsPerRow = 1;
        foreach (int sign in new[] { -1, 1 })
        {
            settings.OffsetX = settings.OffsetY = 2000f * sign;
            object top = Call(display, "LayoutForScreen", null, 1366, 768, 20, 0);
            object bottom = Call(display, "LayoutForScreen", null, 1366, 768, 20, 19);
            Rect a = (Rect)Call(display, "VisualBounds", top), b = (Rect)Call(display, "VisualBounds", bottom);
            Check((float)Get(top, "Scale") < 1f && a.xMin >= 7.99f && a.yMin >= 7.99f &&
                b.xMax <= 1358.01f && b.yMax <= 760.01f,
                "an oversized twenty-row group fits the screen with all effects, offset sign " + sign);
        }
        BossHealthStyle defaults = new BossHealthStyle();
        settings.Width = defaults.Width; settings.Height = defaults.Height; settings.Border = defaults.Border;
        settings.FontSize = defaults.FontSize; settings.TextOutline = defaults.TextOutline;
        settings.ShadowAngle = defaults.ShadowAngle; settings.ShadowDistance = defaults.ShadowDistance;
    }

    private static void CheckStyle()
    {
        passed = 0;
        EnemyAIEnhancement.Settings settings = new EnemyAIEnhancement.Settings();
        BossHealthStyle style = settings.BossBar;
        Check(style.Visibility == BossHealthVisibility.Automatic && style.DisplayDuration == 10f &&
            style.ShowOnSpawn && style.ShowOnDamage && style.ShowOnHealing, "visibility defaults preserve all existing ten-second triggers");
        Check(style.Width == 100f && style.Height == 100f && style.Border == 2f && style.FontSize == 14f,
            "missing settings use the accepted frame and font defaults");
        Check(style.TextColor == new Color(1f, 0.72f, 0.15f, 1f), "both labels default to the same orange-yellow color");
        Vector2 direction = (Vector2)AccessTools.Property(typeof(BossHealthStyle), "ShadowOffset").GetValue(style, null);
        Check(Mathf.Abs(direction.x + 1.5f) < 0.01f && Mathf.Abs(direction.y - 3f) < 0.01f, "default shadow points slightly left and down");
        style.Width = 75f; style.Height = 150f; style.Border = 5f; style.FontSize = 22f; style.TextOutline = 2f;
        style.ShadowAngle = 180f; style.ShadowDistance = 7f;
        style.TextColor = Color.cyan; style.TextOutlineColor = Color.red; style.BorderColor = Color.green;
        style.ShadowColor = new Color(0.3f, 0.2f, 0.7f, 0.5f); style.FillColor = Color.blue; style.DamageColor = Color.yellow;
        style.Visibility = BossHealthVisibility.Hidden; style.DisplayDuration = 4.5f;
        style.MaximumVisibleBars = 4; style.BarsPerRow = 2; style.StretchLastRow = false; style.OffsetX = -120f; style.OffsetY = 45f;
        style.ShowOnSpawn = style.ShowOnDamage = style.ShowOnHealing = false;
        XmlSerializer serializer = new XmlSerializer(typeof(EnemyAIEnhancement.Settings));
        StringWriter output = new StringWriter(); serializer.Serialize(output, settings);
        EnemyAIEnhancement.Settings loaded = (EnemyAIEnhancement.Settings)serializer.Deserialize(new StringReader(output.ToString()));
        AccessTools.Method(typeof(EnemyAIEnhancement.Settings), "InitializeEnemies").Invoke(loaded, null);
        Check(loaded.BossBar.MaximumVisibleBars == 4 && loaded.BossBar.BarsPerRow == 2 && !loaded.BossBar.StretchLastRow &&
            loaded.BossBar.OffsetX == -120f && loaded.BossBar.OffsetY == 45f, "bar limits, grid layout and signed position persist through XML");
        Check(loaded.BossBar.Visibility == BossHealthVisibility.Hidden && loaded.BossBar.DisplayDuration == 4.5f &&
            !loaded.BossBar.ShowOnSpawn && !loaded.BossBar.ShowOnDamage && !loaded.BossBar.ShowOnHealing,
            "visibility mode, independent triggers and timeout persist through XML");
        Check(loaded.BossBar.Width == 75f && loaded.BossBar.Height == 150f && loaded.BossBar.Border == 5f &&
            loaded.BossBar.FontSize == 22f && loaded.BossBar.TextOutline == 2f && loaded.BossBar.ShadowAngle == 180f &&
            loaded.BossBar.ShadowDistance == 7f, "geometry and shadow settings persist through XML initialization");
        Check(loaded.BossBar.TextColor == style.TextColor && loaded.BossBar.TextOutlineColor == style.TextOutlineColor &&
            loaded.BossBar.BorderColor == style.BorderColor && loaded.BossBar.ShadowColor == style.ShadowColor &&
            loaded.BossBar.FillColor == style.FillColor && loaded.BossBar.DamageColor == style.DamageColor,
            "all six independent RGBA colors persist through XML");
        EnemyAIEnhancement.Settings legacy = (EnemyAIEnhancement.Settings)serializer.Deserialize(new StringReader("<Settings><EnemySettingsVersion>2</EnemySettingsVersion></Settings>"));
        AccessTools.Method(typeof(EnemyAIEnhancement.Settings), "InitializeEnemies").Invoke(legacy, null);
        Check(legacy.BossBar.Border == 2f && legacy.BossBar.FillColor == new BossHealthStyle().FillColor, "old settings retain default style");
        Check(legacy.BossBar.Visibility == BossHealthVisibility.Automatic && legacy.BossBar.DisplayDuration == 10f &&
            legacy.BossBar.ShowOnSpawn && legacy.BossBar.ShowOnDamage && legacy.BossBar.ShowOnHealing,
            "old settings retain the original visibility behavior");
        Check(legacy.BossBar.MaximumVisibleBars == 0 && legacy.BossBar.BarsPerRow == 1 && legacy.BossBar.StretchLastRow &&
            legacy.BossBar.OffsetX == 0f && legacy.BossBar.OffsetY == 0f, "legacy settings retain unlimited single-column bars in the native position");
        loaded.BossBar.MaximumVisibleBars = -1; loaded.BossBar.BarsPerRow = 99;
        loaded.BossBar.OffsetX = float.NaN; loaded.BossBar.OffsetY = 9000f;
        loaded.BossBar.Visibility = (BossHealthVisibility)99; loaded.BossBar.DisplayDuration = float.NaN;
        loaded.BossBar.Width = float.NaN; loaded.BossBar.Height = 9999f; loaded.BossBar.TextOutline = -5f;
        loaded.BossBar.ShadowColor = new Color(float.NaN, 2f, -1f, float.PositiveInfinity);
        AccessTools.Method(typeof(EnemyAIEnhancement.Settings), "InitializeEnemies").Invoke(loaded, null);
        Check(loaded.BossBar.MaximumVisibleBars == 0 && loaded.BossBar.BarsPerRow == 4 && loaded.BossBar.OffsetX == 0f &&
            loaded.BossBar.OffsetY == 2000f, "count, columns and offsets are bounded when loading settings");
        Check(loaded.BossBar.Visibility == BossHealthVisibility.Automatic && loaded.BossBar.DisplayDuration == 10f,
            "invalid visibility mode and timeout fall back at load");
        Check(loaded.BossBar.Width == 100f && loaded.BossBar.Height == 300f && loaded.BossBar.TextOutline == 0f &&
            loaded.BossBar.ShadowColor == new Color(0f, 1f, 0f, 1f), "invalid configuration values are normalized at load");
        Type ui = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.SettingsUI");
        object[] hex = { "#12AB34", Color.clear };
        Check((bool)Call(ui, "TryColorCode", hex) && (Color)hex[1] == (Color)new Color32(18, 171, 52, 255), "RGB hex input uses opaque alpha");
        hex = new object[] { "#12AB3480", Color.clear };
        Check((bool)Call(ui, "TryColorCode", hex) && (string)Call(ui, "ColorHex", (Color)hex[1]) == "#12AB3480", "RGBA hex input roundtrips alpha");
        hex = new object[] { "#12ZZ34", Color.clear };
        Check(!(bool)Call(ui, "TryColorCode", hex), "invalid color code is rejected without replacing the color");
        foreach (string code in new[] { "#0f08", "rgba(0, 255, 0, 0.5333333)", "rgb(0 100% 0 / 53.33333%)", "hsla(120, 100%, 50%, 0.5333333)" })
        {
            object[] sample = { code, Color.clear };
            Check((bool)Call(ui, "TryColorCode", sample) && Vector4.Distance((Vector4)(Color)sample[1], new Vector4(0f, 1f, 0f, 136f / 255f)) < 0.001f,
                "CSS hex, RGB and HSL interpret the same free color: " + code);
        }
        object[] transparent = { "transparent", Color.white };
        Check((bool)Call(ui, "TryColorCode", transparent) && ((Color)transparent[1]).a == 0f, "CSS transparent supports invisible elements");
        FieldInfo settingsField = typeof(EnemyAIEnhancement.Plugin).GetField("Settings", flags);
        object saved = settingsField.GetValue(null);
        try
        {
            settingsField.SetValue(null, settings);
            Rect group = new Rect(20f, 30f, 400f, 100f);
            style.StretchLastRow = true;
            Rect topLeft = (Rect)Call(display, "FrameForIndex", group, 40f, 4, 0);
            Rect topRight = (Rect)Call(display, "FrameForIndex", group, 40f, 4, 1);
            Rect lowerLeft = (Rect)Call(display, "FrameForIndex", group, 40f, 4, 2);
            Rect lowerRight = (Rect)Call(display, "FrameForIndex", group, 40f, 4, 3);
            Check(topLeft.y == topRight.y && lowerLeft.y == lowerRight.y && lowerLeft.y > topLeft.y &&
                topLeft.x == lowerLeft.x && topRight.x == lowerRight.x && topLeft.width == lowerRight.width,
                "four bars form two equal rows of two without overlap");
            Rect single = (Rect)Call(display, "FrameForIndex", group, 40f, 3, 2);
            Check(single.x == group.x && single.width == group.width, "an incomplete row expands to the full group length");
            style.StretchLastRow = false;
            single = (Rect)Call(display, "FrameForIndex", group, 40f, 3, 2);
            Check(single.width == topLeft.width, "last-row stretching can be disabled");
            style.StretchLastRow = true;
            object geometry = display.GetMethod("LayoutInScaledFrame", flags).Invoke(null, new object[] { null, new Rect(20f, 30f, 400f, 40f), 1f });
            Rect frame = (Rect)Get(geometry, "Frame"), fill = (Rect)Get(geometry, "Bar");
            Check(fill.xMin - frame.xMin == 5f && frame.xMax - fill.xMax == 5f && fill.yMin - frame.yMin == 5f &&
                frame.yMax - fill.yMax == 5f, "border thickness applies independently on all four sides");
            Check((int)Call(display, "FontSize") == 22, "live font size reads saved style");
            direction = (Vector2)AccessTools.Property(typeof(BossHealthStyle), "ShadowOffset").GetValue(style, null);
            Check(Mathf.Abs(direction.x + 7f) < 0.001f && Mathf.Abs(direction.y) < 0.001f, "180 degree shadow points left");
        }
        finally { settingsField.SetValue(null, saved); }
        ScriptContext.Logger("PASS " + passed + " Boss HUD style checks; no user settings written");
    }

    private static void CheckLocalization()
    {
        FieldInfo settingsField = typeof(EnemyAIEnhancement.Plugin).GetField("Settings", flags);
        object saved = settingsField.GetValue(null);
        passed = 0;
        try
        {
            EnemyAIEnhancement.Settings settings = new EnemyAIEnhancement.Settings { SettingsLanguage = "zh" };
            settingsField.SetValue(null, settings);
            // RefreshValue only needs managed health fields; no scene objects or native lifecycle are involved.
            GoliathMech body = (GoliathMech)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(GoliathMech));
            body.health = 400; body.maxHealth = 500;
            body.chainGun1 = (MechWeapon)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(MechWeapon));
            body.chainGun2 = (MechWeapon)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(MechWeapon));
            body.chainGun1.health = 100; body.chainGun1.maxHealth = 200;
            body.chainGun2.health = 150; body.chainGun2.maxHealth = 200;
            object state = Activator.CreateInstance(typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.BossHealthState"), true);
            AccessTools.Field(state.GetType(), "Body").SetValue(state, body);
            Call(display, "RefreshValue", state, 0.5f);
            Check((string)Get(state, "Value") == "机体 400/500 总 650/900", "Chinese hull and total health labels");
            settings.SettingsLanguage = "en";
            Call(display, "RefreshValue", state, 0.5f);
            Check((string)Get(state, "Value") == "Hull 400/500 Total 650/900", "English labels refresh with unchanged health");
            settings.SettingsLanguage = "zh";
            Call(display, "RefreshValue", state, 0.5f);
            Check((string)Get(state, "Value") == "机体 400/500 总 650/900", "switching back restores Chinese labels without damage");
        }
        finally { settingsField.SetValue(null, saved); }
        ScriptContext.Logger("PASS " + passed + " Boss HUD localization checks; no user settings written");
    }

    private static int PreviewCount()
    {
        object preview = Call(display, "PreparePreview", 1366, 768, false);
        return (int)Get(preview, "Count");
    }

    private static object LayoutAt(int index, int screenWidth, int screenHeight)
    {
        object preview = Call(display, "PreparePreview", screenWidth, screenHeight, false);
        return ((System.Collections.IList)Get(preview, "Layouts"))[index];
    }

    private static Unit Make(string unitType, Vector3 position)
    {
        Type unitTypes = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("RocketLib.Utils.UnitTypes")).First(t => t != null);
        Type enumType = unitTypes.Assembly.GetType("RocketLib.Utils.UnitType");
        Unit prefab = (Unit)unitTypes.GetMethod("GetUnitPrefab").Invoke(null, new object[] { Enum.Parse(enumType, unitType), -1, false });
        Unit body = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
        foreach (MonoBehaviour component in body.GetComponentsInChildren<MonoBehaviour>(true)) component.enabled = false;
        foreach (NetworkObject networkObject in body.GetComponentsInChildren<NetworkObject>(true)) networkObject.SetOwner(PID.MyID);
        body.health = body.maxHealth = 500;
        MethodInfo start = AccessTools.Method(body.GetType(), "Start", Type.EmptyTypes, null);
        if (start == null) throw new Exception("Missing Start for " + unitType);
        start.Invoke(body, null);
        body.health = body.maxHealth = 500;
        return body;
    }

    private static object Call(Type type, string method, params object[] args)
    {
        MethodInfo target = type.GetMethod(method, flags);
        if (target == null) target = type.GetProperty(method, flags).GetGetMethod(true);
        return target.Invoke(null, args);
    }

    private static object Get(object value, string field)
    {
        return AccessTools.Field(value.GetType(), field).GetValue(value);
    }

    private static void Toggle(bool enabled)
    {
        typeof(EnemyAIEnhancement.Plugin).GetMethod("Toggle", flags).Invoke(null, new object[] { null, enabled });
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception("FAIL " + message);
        passed++;
        ScriptContext.Logger("PASS " + message);
    }
}
