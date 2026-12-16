// #name Individual Enemy Tuning Regression
// #description Check per-enemy slider isolation, native endpoints, movement multipliers, helicopter distance persistence and real prefab waits/prediction. No settings file writes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Xml.Serialization;
using EnemyAIEnhancement;
using HarmonyLib;
using UnityEngine;
using Settings = EnemyAIEnhancement.Settings;

public static class EnemySettingsTuningRegression
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    private static readonly Assembly Mod = typeof(Plugin).Assembly;
    private static readonly Type Tuning = Mod.GetType("EnemyAIEnhancement.EnemyTuning");
    private static readonly Type Controller = Mod.GetType("EnemyAIEnhancement.Controller");
    private static int passed;
    public static void Main()
    {
        if (ScriptContext.GetArg("mode", "") == "defaults") { CheckDefaults(); return; }
        if (!Connect.IsOffline || Map.Instance == null || !Map.Instance.HasBeenSetup) throw new Exception("Loaded offline map required.");
        if (ScriptContext.GetArg("mode", "") == "movement") { CheckMovement(); return; }
        passed = 0; int sliders = 0;
        Settings settings = new Settings(); Init(settings);
        Check(settings.CR666RocketWarmup == 0.2f, "GR666 default first-shot wait is 0.2 seconds");
        settings.CR666RocketWarmup = float.NaN; Init(settings);
        Check(settings.CR666RocketWarmup == 0.2f, "invalid GR666 warmup restores default");
        settings.CR666RocketWarmup = -1f; Init(settings);
        Check(settings.CR666RocketWarmup == 0f, "GR666 warmup lower bound skips the delay");
        settings.CR666RocketWarmup = 99f; Init(settings);
        Check(settings.CR666RocketWarmup == 2f, "GR666 warmup upper bound is two seconds");
        settings.CR666RocketWarmup = 0.75f;
        foreach (object entry in (IEnumerable)Mod.GetType("EnemyAIEnhancement.EnemyCatalogue").GetField("All", Flags).GetValue(null))
        {
            EnemyId id = (EnemyId)entry.GetType().GetField("Id", Flags).GetValue(entry);
            foreach (Enhancement feature in Enum.GetValues(typeof(Enhancement)))
            {
                if (!(bool)CallTuning("Supports", id, feature)) continue;
                sliders++;
                float initial = (float)CallTuning("Default", id, feature), min = (float)CallTuning("Minimum", id, feature), max = (float)CallTuning("Maximum", id, feature);
                Check(Value(settings, id, feature) == initial && initial >= min && initial <= max, id + " default " + feature);
                float midpoint = (min + max) * 0.5f;
                Set(settings, id, feature, midpoint);
                Check(Value(settings, id, feature) == midpoint && (feature == Enhancement.ResponseTime || Has(settings, id, feature)), id + " midpoint " + feature);
                EnemyId neighbor = id == EnemyId.Mook ? EnemyId.StrongMook : EnemyId.Mook;
                Check(Value(settings, neighbor, feature) == (float)CallTuning("Default", neighbor, feature), "neighbor isolation");
                Set(settings, id, feature, 0f);
                if (min == 0f)
                    Check((feature == Enhancement.ResponseTime || !Has(settings, id, feature)) && (bool)typeof(Settings).GetMethod("SwitchedOn", Flags).Invoke(settings, new object[] { id, feature }), "zero/native is separate from saved switch");
                else Check(Value(settings, id, feature) == min && Has(settings, id, feature), "minimum multiplier remains active");
                Set(settings, id, feature, max + 100f);
                Check(Value(settings, id, feature) == max, "upper bound");
                Set(settings, id, feature, initial);
            }
        }
        Set(settings, EnemyId.Mook, Enhancement.Memory, 45.5f);
        Set(settings, EnemyId.AttackDog, Enhancement.AttackPrediction, 96f);
        Set(settings, EnemyId.CannonTank, Enhancement.Reaction, 0.5f);
        Set(settings, EnemyId.Mook, Enhancement.Intel, 0f);
        Set(settings, EnemyId.Mook, Enhancement.MovementSpeed, 4.25f);
        Set(settings, EnemyId.Mook, Enhancement.ResponseTime, 1.25f);
        Set(settings, EnemyId.Terrorkopter, Enhancement.ResponseTime, 2.35f);
        settings.KopterAttackDistance = 216f;
        settings.KopterWarmupTime = 0f;
        settings.KopterAttackCooldown = 15.125f;settings.KopterCloseRetreatDistance=384f;
        Settings masks = new Settings(); Init(masks);
        Check(!Has(masks, EnemyId.Mook, Enhancement.None) && !Has(masks, EnemyId.Unsupported, ~Enhancement.None), "empty and unsupported feature queries stay inactive");
        Set(masks, EnemyId.Mook, Enhancement.Memory, 0f); Set(masks, EnemyId.Mook, Enhancement.Pursuit, 0f);
        Check(!Has(masks, EnemyId.Mook, Enhancement.Memory | Enhancement.Pursuit), "combined query excludes both zero-valued features");
        Check(Has(masks, EnemyId.Mook, Enhancement.Memory | Enhancement.Attack), "combined query accepts any remaining active feature");
        typeof(Settings).GetMethod("Set", Flags).Invoke(masks, new object[] { EnemyId.Mook, Enhancement.Attack, false });
        Check(!Has(masks, EnemyId.Mook, Enhancement.Memory | Enhancement.Attack), "combined query respects zero values and disabled switches together");
        masks.Enemies.First(e => e.Enemy == EnemyId.Mook).Values.Add(new EnhancementValue { Feature = Enhancement.Memory, Value = 12f });
        Check(!Has(masks, EnemyId.Mook, Enhancement.Memory), "duplicate serialized values retain zero-value suppression");
        Check(Has(masks, EnemyId.Mook, Enhancement.Reaction) && Has(masks, EnemyId.Mook, Enhancement.Memory | Enhancement.Reaction), "unrelated zero values leave single and combined reaction queries active");
        XmlSerializer xml = new XmlSerializer(typeof(Settings)); StringWriter buffer = new StringWriter(); xml.Serialize(buffer, settings);
        Settings loaded = (Settings)xml.Deserialize(new StringReader(buffer.ToString())); Init(loaded); Init(loaded);
        Check(loaded.CR666RocketWarmup == 0.75f, "GR666 first-shot wait persists through XML");
        Check(Value(loaded, EnemyId.Mook, Enhancement.Memory) == 45.5f, "expanded duration XML persistence");
        Check(Value(loaded, EnemyId.AttackDog, Enhancement.AttackPrediction) == 96f, "expanded prediction XML persistence");
        Check(Value(loaded, EnemyId.CannonTank, Enhancement.Reaction) == 0.5f, "reaction XML persistence");
        Check(!Has(loaded, EnemyId.Mook, Enhancement.Intel), "native endpoint survives XML");
        Check(Value(loaded, EnemyId.Mook, Enhancement.MovementSpeed) == 4.25f, "expanded movement speed XML persistence");
        Check(Value(loaded, EnemyId.Mook, Enhancement.ResponseTime) == 1.25f && Value(loaded, EnemyId.Terrorkopter, Enhancement.ResponseTime) == 2.35f, "expanded per-enemy response time XML persistence");
        Check(loaded.KopterAttackDistance == 216f, "kopter distance XML persistence");
        Check(loaded.KopterWarmupTime == 0f && Has(loaded, EnemyId.Terrorkopter, Enhancement.Attack), "zero warmup persists without disabling attacks");
        Check(loaded.KopterAttackCooldown==15.125f && loaded.KopterCloseRetreatDistance==384f,"expanded cooldown precision and retreat radius survive XML initialization");
        Check(loaded.Enemies.Count == 62, "repeated initialization keeps 62 entries");
        Settings legacy = (Settings)xml.Deserialize(new StringReader("<Settings><MeleeTactics>false</MeleeTactics></Settings>")); Init(legacy);
        Check(!Has(legacy, EnemyId.AttackDog, Enhancement.AttackPrediction) && Value(legacy, EnemyId.AttackDog, Enhancement.AttackPrediction) == 24f, "legacy Off stays Off with default value");
        Settings prior = (Settings)xml.Deserialize(new StringReader("<Settings><EnemySettingsVersion>1</EnemySettingsVersion><Enemies><EnemyOptions><Enemy>Mook</Enemy><Disabled>Reaction</Disabled></EnemyOptions></Enemies></Settings>")); Init(prior);
        Check(!Has(prior, EnemyId.Mook, Enhancement.Reaction) && Value(prior, EnemyId.Mook, Enhancement.Memory) == 12f, "0.20 settings without Values preserve switches");
        Check(Value(prior, EnemyId.Mook, Enhancement.MovementSpeed) == 1f && Value(prior, EnemyId.Terrorkopter, Enhancement.ResponseTime) == 0.15f && prior.KopterAttackDistance == 56f, "older settings keep native infantry speed and use new defaults for missing kopter settings");
        Settings batch = new Settings(); Init(batch);
        typeof(Settings).GetMethod("Set", Flags).Invoke(batch, new object[] { EnemyId.StrongMook, Enhancement.Memory, false });
        typeof(Settings).GetMethod("SetGroupValue", Flags).Invoke(batch, new object[] { 0, Enhancement.Memory, 8f });
        Check(Value(batch, EnemyId.Mook, Enhancement.Memory) == 8f && Value(batch, EnemyId.StrongMook, Enhancement.Memory) == 8f, "group batch value");
        Check(!Has(batch, EnemyId.StrongMook, Enhancement.Memory) && Has(batch, EnemyId.Mook, Enhancement.Memory), "group batch preserves independent switches");
        Check(Value(batch, EnemyId.Facehugger, Enhancement.Memory) == 12f, "group batch preserves other categories");
        typeof(Settings).GetMethod("SetGroupValue", Flags).Invoke(batch, new object[] { 0, Enhancement.MovementSpeed, 1.5f });
        Check(Value(batch, EnemyId.Mook, Enhancement.MovementSpeed) == 1.5f && Value(batch, EnemyId.StrongMook, Enhancement.MovementSpeed) == 1.5f, "group movement speed batch");
        Check(Value(batch, EnemyId.Facehugger, Enhancement.MovementSpeed) == 1f, "movement speed batch preserves other categories");
        typeof(Settings).GetMethod("SetGroupValue", Flags).Invoke(batch, new object[] { 3, Enhancement.AimPrediction, 128f });
        Check(Value(batch, EnemyId.Boneworm, Enhancement.AimPrediction) == 128f && Value(batch, EnemyId.AlienFacehuggerWorm, Enhancement.AimPrediction) == 64f,
            "group batch preserves per-enemy slider maxima");
        loaded.Enemies.First(e => e.Enemy == EnemyId.Mook).Values.Add(new EnhancementValue { Feature = Enhancement.Hover, Value = float.NaN }); Init(loaded);
        Check(Value(loaded, EnemyId.Mook, Enhancement.Hover) == 48f, "nonfinite XML value normalized");
        Check(!(bool)CallTuning("Supports", EnemyId.ScoutMook, Enhancement.EscapeRoute), "route validity remains a switch");
        Check(!(bool)CallTuning("Supports", EnemyId.CR666, Enhancement.Reaction), "boss discovery phase remains a switch");
        Check((bool)CallTuning("Supports", EnemyId.Mook, Enhancement.ResponseTime) &&
            (bool)CallTuning("Supports", EnemyId.Brute, Enhancement.ResponseTime) &&
            (bool)CallTuning("Supports", EnemyId.Terrorkopter, Enhancement.ResponseTime) &&
            (bool)CallTuning("Supports", EnemyId.CannonTank, Enhancement.ResponseTime) &&
            (bool)CallTuning("Supports", EnemyId.MookTruck, Enhancement.ResponseTime) &&
            !(bool)CallTuning("Supports", EnemyId.ScoutMook, Enhancement.ResponseTime) &&
            !(bool)CallTuning("Supports", EnemyId.DrillCarrier, Enhancement.ResponseTime), "response delay appears for implemented infantry, melee, boss, vehicle and transport decision paths only");
        Check((bool)CallTuning("Supports", EnemyId.Terrorkopter, Enhancement.MovementSpeed) &&
            !(bool)CallTuning("Supports", EnemyId.Turret, Enhancement.MovementSpeed) &&
            !(bool)CallTuning("Supports", EnemyId.DrillCarrier, Enhancement.MovementSpeed) &&
            !(bool)CallTuning("Supports", EnemyId.Boneworm, Enhancement.MovementSpeed), "speed applies only to independently moving enemies");
        Settings distance = new Settings(); Init(distance);
        Check(distance.KopterWarmupTime == 0.5f, "missing warmup setting defaults to 0.5 seconds");
        distance.KopterWarmupTime = float.NaN; Init(distance);
        Check(distance.KopterWarmupTime == 0.5f, "invalid warmup restores default");
        distance.KopterWarmupTime = -1f; Init(distance);
        Check(distance.KopterWarmupTime == 0f, "warmup lower bound skips spin-up");
        distance.KopterWarmupTime = 99f; Init(distance);
        Check(distance.KopterWarmupTime == 10f, "warmup upper bound is ten seconds");
        distance.KopterAttackDistance = float.NaN; Init(distance);
        Check(distance.KopterAttackDistance == 56f, "invalid kopter distance defaults safely");
        distance.KopterAttackDistance = 1f; Init(distance);
        Check(distance.KopterAttackDistance == 32f, "kopter distance lower bound");
        distance.KopterAttackDistance = 999f; Init(distance);
        Check(distance.KopterAttackDistance == 280f, "kopter distance upper bound");
        distance.KopterCloseRetreatDistance = float.NaN; Init(distance);
        Check(distance.KopterCloseRetreatDistance == 0f, "invalid close retreat distance defaults to disabled");
        distance.KopterCloseRetreatDistance = 999f; Init(distance);
        Check(distance.KopterCloseRetreatDistance == 512f, "close retreat trigger upper bound");
        FieldInfo field = typeof(Plugin).GetField("Settings", Flags); object original = field.GetValue(null);
        Mook actor = null; PolymorphicAI ai = null;
        try
        {
            field.SetValue(null, settings);
            foreach (string prefabName in new[] { "ZMook", "ZMookDog" })
            {
                GameObject prefab = InstantiationController.PrefabList.OfType<GameObject>().First(g => g.name == prefabName);
                actor = UnityEngine.Object.Instantiate(prefab, new Vector3(576f, 184f, 0f), Quaternion.identity).GetComponent<Mook>();
                actor.enabled = false; AccessTools.Method(actor.GetType(), "Start").Invoke(actor, null);
                ai = actor.enemyAI; ai.enabled = false;
                EnemyId id = prefabName == "ZMook" ? EnemyId.Mook : EnemyId.AttackDog;
                Set(settings, id, Enhancement.MovementSpeed, 1.5f);
                float movementMultiplier = (float)Mod.GetType("EnemyAIEnhancement.MovementSpeedController").GetMethod("Multiplier", Flags).Invoke(null, new object[] { actor });
                Check(movementMultiplier == 1.5f, "actual prefab uses its movement multiplier");
                typeof(Settings).GetMethod("Set", Flags).Invoke(settings, new object[] { id, Enhancement.MovementSpeed, false });
                movementMultiplier = (float)Mod.GetType("EnemyAIEnhancement.MovementSpeedController").GetMethod("Multiplier", Flags).Invoke(null, new object[] { actor });
                Check(movementMultiplier == 1f, "disabled movement slider preserves native speed");
                typeof(Settings).GetMethod("Set", Flags).Invoke(settings, new object[] { id, Enhancement.MovementSpeed, true });
                foreach (float strength in new[] { 0f, 0.5f, 1f })
                {
                    ai.ClearActionQueue(true); Set(settings, id, Enhancement.Reaction, strength);
                    ai.AddAction(EnemyActionType.Wait, 0.2f); ai.AddAction(EnemyActionType.GreetPlayer); ai.AddAction(EnemyActionType.Wait, ai.sightDelay);
                    ActionObject first = ai.actionQueue[0];
                    Controller.GetMethod("ClearDiscoveryQueue", Flags).Invoke(null, new object[] { ai });
                    if (strength == 0f) Check(ai.actionQueue.Count == 3 && ai.actionQueue[0] == first, "native queue unchanged");
                    else if (strength == 1f) Check(ai.actionQueue.Count == 0, "maximum reaction is immediate");
                    else
                    {
                        float expected = (0.2f + ai.sightDelay) * 0.5f;
                        Check(ai.actionQueue.Count == 1 && Mathf.Approximately(ai.actionQueue[0].duration, expected), "actual prefab wait reduced by half");
                        Controller.GetMethod("ClearDiscoveryQueue", Flags).Invoke(null, new object[] { ai });
                        Check(Mathf.Approximately(ai.actionQueue[0].duration, expected), "repeated hook does not shorten again");
                        Check((bool)Controller.GetMethod("DiscoveryPending", Flags).Invoke(null, new object[] { ai }), "pending discovery blocks enhanced replanning");
                    }
                }
                ai.ClearActionQueue(true);
                ai.AddAction(EnemyActionType.Wait, -0.2f); ai.AddAction(EnemyActionType.Wait, 0.6f);
                Set(settings, id, Enhancement.Reaction, 0.5f);
                Controller.GetMethod("ClearDiscoveryQueue", Flags).Invoke(null, new object[] { ai });
                Check(ai.actionQueue.Count == 1 && Mathf.Approximately(ai.actionQueue[0].duration, 0.3f), "negative discovery waits contribute zero duration");
                ai.ClearActionQueue(true); ai.AddAction(EnemyActionType.Wait, 0.4f); ai.AddAction(EnemyActionType.Fire, 0.2f);
                ActionObject committed = ai.actionQueue[1];
                Controller.GetMethod("ClearDiscoveryQueue", Flags).Invoke(null, new object[] { ai });
                Check(ai.actionQueue.Count == 2 && ai.actionQueue[1] == committed && ai.actionQueue[0].duration == 0.4f, "discovery hook leaves queues containing committed attacks unchanged");
                if (id == EnemyId.AttackDog)
                {
                    object memory = Activator.CreateInstance(Mod.GetType("EnemyAIEnhancement.Memory"), true);
                    memory.GetType().GetField("LastSeen", Flags).SetValue(memory, new Vector2(actor.X + 100f, actor.Y));
                    memory.GetType().GetField("VisibleVelocity", Flags).SetValue(memory, new Vector2(120f, 0f));
                    foreach (float cap in new[] { 0f, 7f, 24f })
                    {
                        Set(settings, id, Enhancement.AttackPrediction, cap);
                        Vector2 aim = (Vector2)Controller.GetMethod("MeleeAttackPoint", Flags).Invoke(null, new[] { memory, actor, (object)0f, 100f });
                        Check(Mathf.Approximately(aim.x - actor.X - 100f, cap), "actual attack prediction cap " + cap);
                    }
                }
                Controller.GetMethod("Forget", Flags).Invoke(null, new object[] { ai });
                UnityEngine.Object.DestroyImmediate(actor.gameObject); actor = null;
            }
        }
        finally
        {
            if (actor != null) { Controller.GetMethod("Forget", Flags).Invoke(null, new object[] { ai }); UnityEngine.Object.DestroyImmediate(actor.gameObject); }
            field.SetValue(null, original);
        }
        ScriptContext.Logger("PASS " + passed + " tuning assertions; " + sliders + " independent enemy/feature sliders, actual native prefab waits and prediction caps; no settings file changed.");
    }
    private static void CheckDefaults()
    {
        passed = 0;
        Settings fresh = new Settings(); Init(fresh);
        Check(Value(fresh, EnemyId.CR666, Enhancement.Memory) == 20f &&
            Value(fresh, EnemyId.CR666, Enhancement.Pursuit) == 39f &&
            Value(fresh, EnemyId.CR666, Enhancement.AimPrediction) == 12f &&
            Value(fresh, EnemyId.CR666, Enhancement.MovementSpeed) == 2.2f, "GR666 uses the configured default values");
        EnemyOptions gr666 = fresh.Enemies.First(e => e.Enemy == EnemyId.CR666);
        Check(gr666.Disabled == Enhancement.None && gr666.HealthMultiplier == 1f &&
            fresh.CR666RocketWarmup == 0.2f && Value(fresh, EnemyId.CR666, Enhancement.Targeting) == 0.15f &&
            Value(fresh, EnemyId.CR666, Enhancement.ResponseTime) == 0f, "GR666 defaults keep its switches, health, warmup, targeting and response delay");
        XmlSerializer grXml = new XmlSerializer(typeof(Settings));
        Set(fresh, EnemyId.CR666, Enhancement.Memory, 17f);
        Set(fresh, EnemyId.CR666, Enhancement.Pursuit, 27f);
        Set(fresh, EnemyId.CR666, Enhancement.AimPrediction, 9f);
        Set(fresh, EnemyId.CR666, Enhancement.MovementSpeed, 1.7f);
        fresh.CR666RocketWarmup = 0.65f;
        gr666.Disabled = Enhancement.Attack;
        StringWriter grBuffer = new StringWriter(); grXml.Serialize(grBuffer, fresh);
        Settings grSaved = (Settings)grXml.Deserialize(new StringReader(grBuffer.ToString())); Init(grSaved); Init(grSaved);
        Check(Value(grSaved, EnemyId.CR666, Enhancement.Memory) == 17f &&
            Value(grSaved, EnemyId.CR666, Enhancement.Pursuit) == 27f &&
            Value(grSaved, EnemyId.CR666, Enhancement.AimPrediction) == 9f &&
            Value(grSaved, EnemyId.CR666, Enhancement.MovementSpeed) == 1.7f && grSaved.CR666RocketWarmup == 0.65f &&
            grSaved.Enemies.First(e => e.Enemy == EnemyId.CR666).Disabled == Enhancement.Attack, "saved GR666 values and switches survive XML and repeated initialization");
        foreach (Enhancement feature in new[] { Enhancement.Memory, Enhancement.Pursuit, Enhancement.AimPrediction, Enhancement.MovementSpeed })
            Set(grSaved, EnemyId.CR666, feature, (float)CallTuning("Default", EnemyId.CR666, feature));
        Check(Value(grSaved, EnemyId.CR666, Enhancement.Memory) == 20f &&
            Value(grSaved, EnemyId.CR666, Enhancement.Pursuit) == 39f &&
            Value(grSaved, EnemyId.CR666, Enhancement.AimPrediction) == 12f &&
            Value(grSaved, EnemyId.CR666, Enhancement.MovementSpeed) == 2.2f, "GR666 reset uses its own defaults");
        Type uiText = Mod.GetType("EnemyAIEnhancement.SettingsUiText");
        object chinese = Activator.CreateInstance(uiText, true);
        uiText.GetField("Chinese", Flags).SetValue(chinese, true);
        string pursuitText = (string)uiText.GetMethod("TuningLabel", Flags, null,
            new[] { typeof(EnemyId), typeof(Enhancement), typeof(float) }, null).Invoke(chinese, new object[] { EnemyId.CR666, Enhancement.Pursuit, 39f });
        Check(pursuitText.Contains("39") && !pursuitText.Contains("出生"), "GR666 pursuit label describes a step rather than a spawn boundary");
        Check(Value(fresh, EnemyId.Terrorkopter, Enhancement.Memory) == 19f &&
            Value(fresh, EnemyId.Terrorkopter, Enhancement.MovementSpeed) == 1.5f &&
            Value(fresh, EnemyId.Terrorkopter, Enhancement.ResponseTime) == 0.15f &&
            Value(fresh, EnemyId.Terrorkopter, Enhancement.AimPrediction) == 28f, "fresh install uses the selected helicopter tuning");
        EnemyOptions kopter = fresh.Enemies.First(e => e.Enemy == EnemyId.Terrorkopter);
        Check(kopter.Disabled == Enhancement.None && kopter.HealthMultiplier == 1f &&
            Value(fresh, EnemyId.Terrorkopter, Enhancement.Targeting) == 0.15f, "fresh install keeps all helicopter switches on and default health/targeting");
        Check(fresh.KopterAttackCooldown == 0.35f && fresh.KopterWarmupTime == 0.5f &&
            fresh.KopterAttackDistance == 56f && fresh.KopterCloseRetreatDistance == 0f, "fresh install uses the selected helicopter weapon and distance settings");
        Check(Value(fresh, EnemyId.Mook, Enhancement.Memory) == 12f &&
            Value(fresh, EnemyId.Mook, Enhancement.MovementSpeed) == 1f &&
            Value(fresh, EnemyId.Megacockter, Enhancement.ResponseTime) == 0f &&
            Value(fresh, EnemyId.Megacockter, Enhancement.AimPrediction) == 24f, "other enemies keep their defaults");
        XmlSerializer xml = new XmlSerializer(typeof(Settings));
        Settings saved = (Settings)xml.Deserialize(new StringReader(
            "<Settings><EnemySettingsVersion>2</EnemySettingsVersion><KopterWarmupTime>0.8</KopterWarmupTime>" +
            "<KopterAttackDistance>152</KopterAttackDistance><Enemies><EnemyOptions><Enemy>Terrorkopter</Enemy>" +
            "<Disabled>Attack</Disabled><HealthMultiplier>2</HealthMultiplier><Values>" +
            "<EnhancementValue><Feature>Memory</Feature><Value>12</Value></EnhancementValue>" +
            "<EnhancementValue><Feature>MovementSpeed</Feature><Value>1</Value></EnhancementValue>" +
            "<EnhancementValue><Feature>ResponseTime</Feature><Value>0.1</Value></EnhancementValue>" +
            "<EnhancementValue><Feature>AimPrediction</Feature><Value>24</Value></EnhancementValue>" +
            "</Values></EnemyOptions></Enemies></Settings>"));
        Init(saved); Init(saved);
        Check(saved.KopterWarmupTime == 0.8f && saved.KopterAttackDistance == 152f &&
            Value(saved, EnemyId.Terrorkopter, Enhancement.Memory) == 12f &&
            Value(saved, EnemyId.Terrorkopter, Enhancement.MovementSpeed) == 1f &&
            Value(saved, EnemyId.Terrorkopter, Enhancement.ResponseTime) == 0.1f &&
            Value(saved, EnemyId.Terrorkopter, Enhancement.AimPrediction) == 24f, "explicit saved values survive repeated initialization");
        kopter = saved.Enemies.First(e => e.Enemy == EnemyId.Terrorkopter);
        Check(kopter.Disabled == Enhancement.Attack && kopter.HealthMultiplier == 2f, "saved switches and health are preserved");
        fresh.KopterWarmupTime = 99f; fresh.KopterAttackDistance = 999f; Init(fresh);
        Check(fresh.KopterWarmupTime == 10f && fresh.KopterAttackDistance == 280f &&
            (float)CallTuning("Maximum", EnemyId.Terrorkopter, Enhancement.Memory) == 60f &&
            (float)CallTuning("Maximum", EnemyId.Terrorkopter, Enhancement.MovementSpeed) == 5f &&
            (float)CallTuning("Maximum", EnemyId.Terrorkopter, Enhancement.ResponseTime) == 3f &&
            (float)CallTuning("Maximum", EnemyId.Terrorkopter, Enhancement.AimPrediction) == 128f, "upper limits are unchanged");
        fresh.KopterWarmupTime = -1f; fresh.KopterAttackDistance = -1f; Init(fresh);
        Check(fresh.KopterWarmupTime == 0f && fresh.KopterAttackDistance == 32f &&
            (float)CallTuning("Minimum", EnemyId.Terrorkopter, Enhancement.MovementSpeed) == 0.5f, "lower limits are unchanged");
        ScriptContext.Logger("PASS " + passed + " default profile checks; no user settings written");
    }

    private static readonly List<string> movementTrace = new List<string>();
    private static readonly List<float> movementValues = new List<float>();
    private static Unit movementActor;
    private static void CheckMovement()
    {
        passed = 0;
        FieldInfo settingsField = typeof(Plugin).GetField("Settings", Flags), enabledField = typeof(Plugin).GetField("Enabled", Flags);
        object original = settingsField.GetValue(null), enabled = enabledField.GetValue(null);
        Settings settings = new Settings(); Init(settings);
        List<GameObject> fixtures = new List<GameObject>();
        Harmony probe = new Harmony("EnemyAI.MovementRegression");
        MethodInfo[] entries = {
            AccessTools.Method(typeof(TestVanDammeAnim), "CalculateMovement"), AccessTools.Method(typeof(TestVanDammeAnim), "RunMovement"),
            AccessTools.Method(typeof(AlienClimber), "RunMovement"), AccessTools.Method(typeof(Tank), "Update"),
            AccessTools.Method(typeof(Mookopter), "RunMovement"), AccessTools.Method(typeof(MookBlimp), "RunMovement") };
        try
        {
            settingsField.SetValue(null, settings); enabledField.SetValue(null, true);
            foreach (MethodInfo entry in entries)
            {
                Patches patches = Harmony.GetPatchInfo(entry);
                Check(patches != null && patches.Prefixes.Count(p => p.owner == "GJKen.EnemyAIEnhancement" && p.PatchMethod.DeclaringType.Name.StartsWith("Scale")) == 1 &&
                    patches.Postfixes.Count(p => p.owner == "GJKen.EnemyAIEnhancement" && p.PatchMethod.DeclaringType.Name.StartsWith("Scale")) == 1,
                    entry.DeclaringType.Name + "." + entry.Name + " has one movement prefix/postfix");
                probe.Patch(entry, null, null, new HarmonyMethod(typeof(EnemySettingsTuningRegression).GetMethod("MovementBodyProbe")));
            }
            foreach (MethodBase extra in Harmony.GetAllPatchedMethods())
            {
                Patches patches = Harmony.GetPatchInfo(extra);
                if (patches.Prefixes.Any(p => p.owner == "GJKen.EnemyAIEnhancement" && p.PatchMethod.DeclaringType.Name.StartsWith("Scale")))
                    Check(entries.Contains(extra), "movement target belongs to original six-method set");
            }
            foreach (string kind in new[] { "Mook", "Facehugger", "CannonTank", "Terrorkopter", "Blimp" })
            {
                Type utilities = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("RocketLib.Utils.UnitTypes")).First(t => t != null);
                Unit prefab = (Unit)utilities.GetMethod("GetUnitPrefab").Invoke(null,
                    new object[] { Enum.Parse(utilities.Assembly.GetType("RocketLib.Utils.UnitType"), kind), -1, false });
                movementActor = UnityEngine.Object.Instantiate(prefab.gameObject, new Vector3(700f, 400f, 0f), Quaternion.identity).GetComponent<Unit>();
                fixtures.Add(movementActor.gameObject);
                AccessTools.Method(movementActor.GetType(), "Start").Invoke(movementActor, null);
                foreach (MonoBehaviour component in movementActor.GetComponentsInChildren<MonoBehaviour>()) component.enabled = false;
                movementActor.SetOwner(PID.MyID);
                EnemyId id = (EnemyId)Mod.GetType("EnemyAIEnhancement.EnemyCatalogue").GetMethod("Identify", Flags).Invoke(null, new object[] { movementActor });
                MethodInfo entry = kind == "Mook" ? entries[0] : kind == "Facehugger" ? entries[2] : kind == "CannonTank" ? entries[3] : kind == "Terrorkopter" ? entries[4] : entries[5];
                foreach (string gate in new[] { "scaled", "one", "feature-off", "plugin-off", "settings-null", "remote", "local-unsynced" })
                {
                    settingsField.SetValue(null, gate == "settings-null" ? null : settings);
                    enabledField.SetValue(null, gate != "plugin-off");
                    Set(settings, id, Enhancement.MovementSpeed, gate == "one" ? 1f : 1.5f);
                    typeof(Settings).GetMethod("Set", Flags).Invoke(settings, new object[] { id, Enhancement.MovementSpeed, gate != "feature-off" });
                    movementActor.SetOwner(gate == "remote" || gate == "local-unsynced" ? new PID(99) : PID.MyID);
                    AccessTools.Field(typeof(NetworkObject), "syncronize").SetValue(movementActor, gate != "local-unsynced");
                    if (gate == "remote") Check(!movementActor.IsMine, kind + " remote ownership fixture");
                    float multiplier = gate == "scaled" || gate == "local-unsynced" ? 1.5f : 1f;
                    PrepareMovement(kind);
                    movementTrace.Clear(); movementValues.Clear();
                    InvokeMovement(entry, movementActor);
                    Check(movementTrace.Count > 0 && movementTrace[0] == entry.DeclaringType.Name + "." + entry.Name &&
                        Mathf.Approximately(movementValues[0], kind == "Terrorkopter" || kind == "Blimp" ? 0.01f * multiplier : 80f * (kind == "Facehugger" ? 1f : multiplier)),
                        kind + " " + gate + " multiplier inside original body");
                    Check(Mathf.Approximately(MovementValue(movementActor, entry.Name), kind == "Terrorkopter" || kind == "Blimp" ? 0.01f : 80f),
                        kind + " " + gate + " restored on native return");
                    if (kind == "Mook")
                    {
                        Check(Mathf.Approximately(movementActor.xI, 80f * multiplier), "native CalculateMovement consumes gated speed");
                        movementTrace.Clear(); movementValues.Clear(); InvokeMovement(entries[1], movementActor);
                        Check(movementTrace.Contains("TestVanDammeAnim.RunMovement") && Mathf.Approximately(movementValues[0], 80f * multiplier) &&
                            ((TestVanDammeAnim)movementActor).speed == 80f && movementActor.X > 700f, "native RunMovement scales, moves and restores");
                    }
                    if (kind == "Facehugger") Check(movementTrace.Count == 3 && Mathf.Approximately(movementValues[1], 80f * multiplier) &&
                        movementValues[2] == 80f, "unattached climber only scales the native base movement: " + string.Join(",", movementTrace.ToArray()) + " / " + string.Join(",", movementValues.Select(v => v.ToString()).ToArray()));
                    if (kind == "Terrorkopter" || kind == "Blimp")
                    {
                        if (gate == "scaled")
                        {
                            Check(movementActor.X > 700f, kind + " native movement consumes scaled time");
                            movementTrace.Clear(); movementValues.Clear(); InvokeMovement(entries[3], movementActor);
                            Check(movementTrace[0] == "Tank.Update" && movementValues[0] == 80f && ((Tank)movementActor).tankSpeed == 80f,
                                kind + " Tank.Update exclusion preserves tankSpeed");
                        }
                    }
                }
                if (kind == "Facehugger")
                {
                    movementActor.SetOwner(PID.MyID); AccessTools.Field(typeof(NetworkObject), "syncronize").SetValue(movementActor, false);
                    settingsField.SetValue(null, settings); enabledField.SetValue(null, true);
                    Set(settings, id, Enhancement.MovementSpeed, 1.5f);
                    PrepareMovement(kind);
                    AccessTools.Field(typeof(AlienClimber), "wallAttachDirection").SetValue(movementActor, DirectionEnum.Left);
                    AccessTools.Field(typeof(TestVanDammeAnim), "frozenTime").SetValue(movementActor, 1f);
                    movementTrace.Clear(); movementValues.Clear();
                    InvokeMovement(entries[2], movementActor);
                    Check(movementTrace.Count == 3 && movementTrace[0] == "AlienClimber.RunMovement" && movementValues[0] == 120f &&
                        movementTrace[1] == "TestVanDammeAnim.RunMovement" && movementValues[1] == 180f,
                        "climber attached native base call retains both multiplier layers");
                    Check(movementTrace[2] == "resume" && movementValues[2] == 120f && ((TestVanDammeAnim)movementActor).speed == 80f,
                        "nested base restores outer scaled state before outer restores original");
                }
                if (movementActor is Mook) Controller.GetMethod("Forget", Flags).Invoke(null, new object[] { ((Mook)movementActor).enemyAI });
                UnityEngine.Object.DestroyImmediate(movementActor.gameObject); movementActor = null;
            }
            Check((float)Mod.GetType("EnemyAIEnhancement.MovementSpeedController").GetMethod("Multiplier", Flags).Invoke(null, new object[] { null }) == 1f,
                "missing unit returns native multiplier");
            ScriptContext.Logger("PASS " + passed + " movement assertions; six installed targets, native bodies, gates and nested restore; no settings file changed.");
        }
        finally
        {
            movementActor = null;
            probe.UnpatchAll(probe.Id);
            foreach (GameObject fixture in fixtures) if (fixture != null) UnityEngine.Object.DestroyImmediate(fixture);
            settingsField.SetValue(null, original); enabledField.SetValue(null, enabled);
        }
    }
    private static void PrepareMovement(string kind)
    {
        movementActor.SetXY(700f, 400f); movementActor.transform.position = new Vector3(700f, 400f, 0f);
        movementActor.health = 100; movementActor.xI = kind == "Mook" ? 200f : 20f; movementActor.yI = 0f; movementActor.actionState = ActionState.Running;
        AccessTools.Field(movementActor.GetType(), "t").SetValue(movementActor, 0.01f);
        TestVanDammeAnim character = movementActor as TestVanDammeAnim;
        if (character != null)
        {
            character.speed = 80f; character.right = character.wasRight = true; character.left = character.fire = character.wasFire = false;
            AccessTools.Field(typeof(TestVanDammeAnim), "frozenTime").SetValue(character, 0f);
            AccessTools.Field(typeof(TestVanDammeAnim), "dashing").SetValue(character, false);
            if (character is AlienClimber) AccessTools.Field(typeof(AlienClimber), "wallAttachDirection").SetValue(character, DirectionEnum.None);
        }
        Tank tank = movementActor as Tank;
        if (tank != null)
        {
            tank.tankSpeed = 80f; tank.left = tank.right = tank.fire = false;
            AccessTools.Field(tank.GetType(), "groundHeight").SetValue(tank, 0f);
            if (kind == "Terrorkopter")
            {
                AccessTools.Field(typeof(Mookopter), "kopterTargetX").SetValue(tank, 750f);
                AccessTools.Field(typeof(Mookopter), "kopterTargetY").SetValue(tank, 400f);
            }
            if (kind == "Blimp") AccessTools.Field(typeof(MookBlimp), "targetY").SetValue(tank, 400f);
        }
    }
    private static void InvokeMovement(MethodInfo method, Unit actor)
    {
        DynamicMethod call = new DynamicMethod("NativeMovement", typeof(void), new[] { typeof(Unit) }, typeof(EnemySettingsTuningRegression), true);
        ILGenerator il = call.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Castclass, method.DeclaringType); il.Emit(OpCodes.Call, method); il.Emit(OpCodes.Ret);
        ((Action<Unit>)call.CreateDelegate(typeof(Action<Unit>)))(actor);
    }
    private static float MovementValue(Unit actor, string method)
    { return actor is TestVanDammeAnim ? ((TestVanDammeAnim)actor).speed : method == "Update" ? ((Tank)actor).tankSpeed : (float)AccessTools.Field(actor.GetType(), "t").GetValue(actor); }
    public static void MovementSample(Unit actor, string entry)
    {
        if (actor != movementActor) return;
        movementTrace.Add(entry); movementValues.Add(MovementValue(actor, entry == "Tank.Update" ? "Update" : "RunMovement"));
    }
    public static IEnumerable<CodeInstruction> MovementBodyProbe(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        MethodInfo sample = typeof(EnemySettingsTuningRegression).GetMethod("MovementSample");
        List<CodeInstruction> result = new List<CodeInstruction>();
        result.Add(new CodeInstruction(OpCodes.Ldarg_0)); result.Add(new CodeInstruction(OpCodes.Ldstr, __originalMethod.DeclaringType.Name + "." + __originalMethod.Name));
        result.Add(new CodeInstruction(OpCodes.Call, sample));
        foreach (CodeInstruction instruction in instructions)
        {
            result.Add(instruction);
            if (__originalMethod.DeclaringType == typeof(AlienClimber) && instruction.opcode == OpCodes.Call &&
                instruction.operand is MethodInfo && ((MethodInfo)instruction.operand).Name == "RunMovement")
            {
                result.Add(new CodeInstruction(OpCodes.Ldarg_0)); result.Add(new CodeInstruction(OpCodes.Ldstr, "resume")); result.Add(new CodeInstruction(OpCodes.Call, sample));
            }
        }
        return result;
    }
    private static object CallTuning(string name, EnemyId id, Enhancement feature)
    { return Tuning.GetMethod(name, Flags, null, new[] { typeof(EnemyId), typeof(Enhancement) }, null).Invoke(null, new object[] { id, feature }); }
    private static void Init(Settings s) { typeof(Settings).GetMethod("InitializeEnemies", Flags).Invoke(s, null); }
    private static float Value(Settings s, EnemyId id, Enhancement f)
    { return (float)typeof(Settings).GetMethod("Value", Flags, null, new[] { typeof(EnemyId), typeof(Enhancement) }, null).Invoke(s, new object[] { id, f }); }
    private static bool Has(Settings s, EnemyId id, Enhancement f)
    { return (bool)typeof(Settings).GetMethod("Has", Flags, null, new[] { typeof(EnemyId), typeof(Enhancement) }, null).Invoke(s, new object[] { id, f }); }
    private static void Set(Settings s, EnemyId id, Enhancement f, float v) { typeof(Settings).GetMethod("SetValue", Flags).Invoke(s, new object[] { id, f, v }); }
    private static void Check(bool result, string name) { if (!result) throw new Exception("FAIL " + name); passed++; }
}
