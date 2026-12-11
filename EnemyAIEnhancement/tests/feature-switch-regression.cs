// #name Individual Enemy Feature Switch Regression
// #description Check actual enemy-menu identity, live identity boundaries, feature isolation, legacy migration and XML persistence. Cleans its temporary clone; no disk settings changes.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;
using EnemyAIEnhancement;
using Settings = EnemyAIEnhancement.Settings;
using Plugin = EnemyAIEnhancement.Plugin;

public static class FeatureSwitchRegression
{
    private static readonly Assembly mod = typeof(Plugin).Assembly;
    private static readonly Type catalogue = mod.GetType("EnemyAIEnhancement.EnemyCatalogue");
    private static readonly BindingFlags flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static int passed;
    public static void Main()
    {
        if (!Connect.IsOffline || Map.Instance == null || !Map.Instance.HasBeenSetup) throw new Exception("Loaded offline level required.");
        passed = 0;
        object[] entries = ((IEnumerable)catalogue.GetField("All", flags).GetValue(null)).Cast<object>().ToArray();
        Check(entries.Length == 62, "59 AI enemies and three health-only enemies have separate definitions");
        if (ScriptContext.GetArg("mode", "all") == "descriptions")
        {
            CheckDescriptions(entries);
            ScriptContext.Logger("PASS " + passed + " catalogue and localized description assertions; no settings or objects changed.");
            return;
        }
        Settings defaults = new Settings(); Init(defaults);
        Type types = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("RocketLib.Utils.UnitTypes")).First(t => t != null);
        Type unitEnum = types.Assembly.GetType("RocketLib.Utils.UnitType");
        CheckIdentityBoundaries(types, unitEnum);
        foreach (object entry in entries)
        {
            EnemyId id = (EnemyId)Get(entry, "Id"); Enhancement features = (Enhancement)Get(entry, "Features");
            Unit prefab = (Unit)types.GetMethod("GetUnitPrefab").Invoke(null, new object[] { Enum.Parse(unitEnum, id.ToString()), -1, false });
            EnemyId actual = (EnemyId)catalogue.GetMethod("Identify", flags).Invoke(null, new object[] { prefab });
            Check(prefab != null && actual == id, id + " actual native prefab identity=" + actual);
            Check(Active(defaults, id) == features, id + " defaults enable its actual features");
            foreach (Enhancement feature in Enum.GetValues(typeof(Enhancement)))
            {
                if (feature == Enhancement.None || (features & feature) == 0) continue;
                Set(defaults, id, feature, false);
                Check(Active(defaults, id) == (features & ~feature), id + " independent disable " + feature);
                EnemyId neighbor = id == EnemyId.Mook ? EnemyId.StrongMook : EnemyId.Mook;
                Check(Active(defaults, neighbor) == Features(entries, neighbor), id + " leaves other enemy unchanged " + feature);
                Set(defaults, id, feature, true);
            }
            Set(defaults, id, features, false);
            Check(!(bool)typeof(Settings).GetMethod("Any", flags).Invoke(defaults, new object[] { prefab }), id + " all Off leaves native decisions");
            Set(defaults, id, features, true);
        }
        XmlSerializer serializer = new XmlSerializer(typeof(Settings));
        Settings legacy = (Settings)serializer.Deserialize(new StringReader("<Settings><RememberTargets>false</RememberTargets><PursueTargets>false</PursueTargets><AvoidGrenades>false</AvoidGrenades><ShareIntel>false</ShareIntel><MeleeTactics>false</MeleeTactics><ArmedVehicles>false</ArmedVehicles><SettingsLanguage>zh</SettingsLanguage></Settings>"));
        Init(legacy);
        foreach (object entry in entries)
        {
            EnemyId id = (EnemyId)Get(entry, "Id"); Enhancement active = Active(legacy, id);
            Check((active & (Enhancement.Memory | Enhancement.Pursuit | Enhancement.GrenadeAvoidance | Enhancement.Intel | Enhancement.Coordination | Enhancement.Hover)) == 0, id + " migrates disabled common settings");
        }
        foreach (EnemyId id in new[] { EnemyId.AttackDog, EnemyId.Hellhound, EnemyId.Snake, EnemyId.Facehugger, EnemyId.Xenomorph, EnemyId.XenomorphBrainbox, EnemyId.Brute, EnemyId.Screecher, EnemyId.Baneling, EnemyId.SkinnedMook, EnemyId.CannonTank, EnemyId.Turret, EnemyId.Blimp })
            Check(Active(legacy, id) == Enhancement.None, id + " migrates disabled legacy group");
        Check(legacy.SettingsLanguage == "zh", "migration keeps language");
        // Each legacy category must affect only its original enemies, including variants.
        foreach (string category in new[] { "InfantryTactics", "MeleeTactics", "HellTactics", "CommandTactics", "JetpackTactics", "ScoutEscape", "ArmedVehicles", "TransportTactics", "WormTactics", "BossTactics" })
        {
            Settings old = new Settings(); typeof(Settings).GetField(category).SetValue(old, false); Init(old);
            int off = entries.Count(e => (Enhancement)Get(e, "Features") != Enhancement.None && Active(old, (EnemyId)Get(e, "Id")) == Enhancement.None);
            int expected = category == "InfantryTactics" ? 15 : category == "MeleeTactics" ? 10 : category == "HellTactics" ? 4 : category == "CommandTactics" ? 3 : category == "JetpackTactics" ? 2 : category == "ScoutEscape" ? 2 : category == "ArmedVehicles" ? 6 : category == "TransportTactics" ? 5 : 6;
            Check(off == expected, category + " exact migrated category count " + off);
        }
        Settings saved = new Settings(); Init(saved);
        foreach (object entry in entries)
        {
            EnemyId id = (EnemyId)Get(entry, "Id");
            Set(saved, id, (Enhancement)Get(entry, "Features") & (Enhancement.Memory | Enhancement.Attack | Enhancement.Detonation | Enhancement.EscapeRoute | Enhancement.AimPrediction), false);
        }
        saved.MeleeTactics = false; saved.PursueTargets = false; // Legacy fields must never override versioned choices.
        StringWriter xml = new StringWriter(); serializer.Serialize(xml, saved);
        Settings loaded = (Settings)serializer.Deserialize(new StringReader(xml.ToString())); Init(loaded); Init(loaded);
        foreach (object entry in entries)
        {
            EnemyId id = (EnemyId)Get(entry, "Id");
            Check(Active(loaded, id) == Active(saved, id), id + " survives serialization and repeated initialization");
        }
        Check(loaded.Enemies.Count == 62, "reload adds no duplicate enemy entries");
        Check(Active(loaded, EnemyId.Unsupported) == Enhancement.None, "unsupported identity has no enhancements");
        CheckDescriptions(entries);
        ScriptContext.Logger("PASS " + passed + " individual enemy/feature assertions; 62 actual native prefabs and XML in memory; no settings file changed.");
    }
    private static void CheckIdentityBoundaries(Type types, Type unitEnum)
    {
        Check(Identify(null) == EnemyId.Unsupported, "null unit is unsupported");
        Unit prefab = (Unit)types.GetMethod("GetUnitPrefab").Invoke(null, new object[] { Enum.Parse(unitEnum, "Mook"), -1, false });
        UnityEngine.GameObject fixture = null;
        try
        {
            fixture = UnityEngine.Object.Instantiate(prefab.gameObject);
            fixture.SetActive(false);
            Mook mook = fixture.GetComponent<Mook>();
            fixture.name = "Strong Scientist";
            Check(Identify(mook) == EnemyId.ScientistMook, "scientist name takes precedence over strong");
            fixture.name = "Strong";
            Check(Identify(mook) == EnemyId.StrongMook, "renamed live variant is read again");
            fixture.name = "Mook";
            Check(Identify(mook) == EnemyId.Mook, "renamed live variant returns to ordinary mook");
            PolymorphicAI original = mook.enemyAI;
            Unit dog = (Unit)types.GetMethod("GetUnitPrefab").Invoke(null, new object[] { Enum.Parse(unitEnum, "AttackDog"), -1, false });
            mook.enemyAI = dog.GetComponent<PolymorphicAI>();
            Check(Identify(mook) == EnemyId.Unsupported, "mismatched exact unit and AI pair stays unsupported");
            mook.enemyAI = null;
            Check(Identify(mook) == EnemyId.Mook, "missing AI reference still uses the actual component");
            mook.enemyAI = original;
            UnityEngine.Object.DestroyImmediate(fixture); fixture = null;
            Check(!ReferenceEquals(mook, null) && Identify(mook) == EnemyId.Unsupported, "destroyed Unity unit is rejected before managed type or name access");
        }
        finally { if (fixture != null) UnityEngine.Object.DestroyImmediate(fixture); }
    }
    private static EnemyId Identify(Unit unit) { return (EnemyId)catalogue.GetMethod("Identify", flags).Invoke(null, new object[] { unit }); }
    private static void CheckDescriptions(object[] entries)
    {
        foreach (string language in new[] { "zh", "en" })
        {
            object text = mod.GetType("EnemyAIEnhancement.SettingsUiLocalization").GetMethod("Get", flags).Invoke(null, new object[] { language });
            foreach (object entry in entries) foreach (Enhancement feature in Enum.GetValues(typeof(Enhancement)))
            {
                if (feature == Enhancement.None || (((Enhancement)Get(entry, "Features")) & feature) == 0) continue;
                string title = (string)text.GetType().GetMethod("FeatureName", flags).Invoke(text, new object[] { Get(entry, "Id"), feature });
                string help = (string)text.GetType().GetMethod("FeatureHelp", flags).Invoke(text, new[] { entry, (object)feature });
                string name = (string)Get(entry, language == "zh" ? "Chinese" : "English");
                Check(title.Length > 0 && !string.IsNullOrEmpty(help) && !help.StartsWith(name + ":", StringComparison.Ordinal),
                    language + " localized description without repeated enemy name: " + Get(entry, "Id") + "/" + feature);
            }
        }
    }
    private static Enhancement Features(object[] entries, EnemyId id) { return (Enhancement)Get(entries.First(e => (EnemyId)Get(e, "Id") == id), "Features"); }
    private static object Get(object obj, string name) { return obj.GetType().GetField(name, flags).GetValue(obj); }
    private static void Init(Settings settings) { typeof(Settings).GetMethod("InitializeEnemies", flags).Invoke(settings, null); }
    private static Enhancement Active(Settings settings, EnemyId id) { return (Enhancement)typeof(Settings).GetMethod("Active", flags).Invoke(settings, new object[] { id }); }
    private static void Set(Settings settings, EnemyId id, Enhancement feature, bool enabled) { typeof(Settings).GetMethod("Set", flags).Invoke(settings, new object[] { id, feature, enabled }); }
    private static void Check(bool condition, string name) { if (!condition) throw new Exception("FAIL " + name); passed++; }
}
