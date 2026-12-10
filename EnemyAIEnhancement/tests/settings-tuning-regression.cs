// #name Individual Enemy Tuning Regression
// #description Check per-enemy slider isolation, native endpoints, movement multipliers, helicopter distance persistence and real prefab waits/prediction. No settings file writes.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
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
        if (!Connect.IsOffline || Map.Instance == null || !Map.Instance.HasBeenSetup) throw new Exception("Loaded offline map required.");
        passed = 0; int sliders = 0;
        Settings settings = new Settings(); Init(settings);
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
        XmlSerializer xml = new XmlSerializer(typeof(Settings)); StringWriter buffer = new StringWriter(); xml.Serialize(buffer, settings);
        Settings loaded = (Settings)xml.Deserialize(new StringReader(buffer.ToString())); Init(loaded); Init(loaded);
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
        Check(Value(prior, EnemyId.Mook, Enhancement.MovementSpeed) == 1f && Value(prior, EnemyId.Terrorkopter, Enhancement.ResponseTime) == 0.1f && prior.KopterAttackDistance == 152f, "older settings keep native speed and default kopter response/distance");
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
        Check(distance.KopterWarmupTime == 0.8f, "missing warmup setting defaults to 0.8 seconds");
        distance.KopterWarmupTime = float.NaN; Init(distance);
        Check(distance.KopterWarmupTime == 0.8f, "invalid warmup restores default");
        distance.KopterWarmupTime = -1f; Init(distance);
        Check(distance.KopterWarmupTime == 0f, "warmup lower bound skips spin-up");
        distance.KopterWarmupTime = 99f; Init(distance);
        Check(distance.KopterWarmupTime == 10f, "warmup upper bound is ten seconds");
        distance.KopterAttackDistance = float.NaN; Init(distance);
        Check(distance.KopterAttackDistance == 152f, "invalid kopter distance defaults safely");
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
