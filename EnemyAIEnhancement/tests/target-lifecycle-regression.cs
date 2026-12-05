// #name Target Lifecycle Regression
// #description Actual native prefabs and queries: corpse selection, pending spawn, NPC handoff and original sight fallbacks. Offline only.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public static class TargetLifecycleRegression
{
    private static readonly Assembly assembly = typeof(EnemyAIEnhancement.Plugin).Assembly;
    private static readonly Type controller = assembly.GetType("EnemyAIEnhancement.Controller");
    private static readonly Type targets = assembly.GetType("EnemyAIEnhancement.Targets");
    private static readonly BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly List<GameObject> fixtures = new List<GameObject>();
    private static int passed;

    public static void Main()
    {
        if (!Connect.IsOffline || Map.Instance == null || !Map.Instance.HasBeenSetup)
            throw new Exception("An offline loaded map is required.");
        Player[] original = (Player[])HeroController.players.Clone();
        bool enabled = (bool)typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", hidden).GetValue(null);
        Vector3 cameraMin = (Vector3)AccessTools.Field(typeof(SortOfFollow), "minWorldPoint").GetValue(null);
        Vector3 cameraMax = (Vector3)AccessTools.Field(typeof(SortOfFollow), "maxWorldPoint").GetValue(null);
        passed = 0;
        Vector3 site = Vector3.zero;
        for (float y = Map.Height * 16f - 120f; y > 200f && site == Vector3.zero; y -= 80f)
            for (float x = 320f; x < Map.Width * 16f - 320f; x += 200f)
                if (!Physics.CheckBox(new Vector3(x, y, 0), new Vector3(260, 80, 3), Quaternion.identity, Map.groundLayer | Map.fragileLayer))
                { site = new Vector3(x, y, 0); break; }
        if (site == Vector3.zero) throw new Exception("No clear fixture space.");
        try
        {
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", hidden).SetValue(null, true);
            for (int i = 0; i < 4; i++) HeroController.players[i] = null;
            Player dead = PlayerAt(0, site + Vector3.right * 24f);
            Player live = PlayerAt(1, site + Vector3.right * 96f);
            dead.character.health = 0; dead.character.actionState = ActionState.Dead;
            Box(site + Vector3.down * 8f, new Vector3(520, 16, 8));
            AccessTools.Field(typeof(SortOfFollow), "minWorldPoint").SetValue(null, site - new Vector3(400, 200, 0));
            AccessTools.Field(typeof(SortOfFollow), "maxWorldPoint").SetValue(null, site + new Vector3(400, 200, 0));
            Mook bruiser = MakeMook("ZMookBigGuy", site);
            Physics.SyncTransforms();
            int raw = -10;
            Check(HeroController.CanSeePlayer(site.x, site.y, 0, 240, 120, ref raw) && raw == 0,
                "native query really selects active corpse before healthy player");
            Check(Sight(bruiser, 0) == 1, "enhanced query skips corpse and finds second player");
            Check(Sight(bruiser, -1) == -10, "facing check retains direction");
            GameObject wall = Box(site + new Vector3(48, 32, 0), new Vector3(8, 96, 8));
            Physics.SyncTransforms(); Check(Sight(bruiser, 0) == -10, "real wall blocks living player");
            UnityEngine.Object.DestroyImmediate(wall); Physics.SyncTransforms();
            bruiser.enemyAI.mentalState = MentalState.Suspicious; bruiser.enemyAI.actionQueue.Clear();
            Entry(bruiser.enemyAI, "LookForEnemy");
            Check(bruiser.enemyAI.GetSeenPlayerNum() == 1 && bruiser.enemyAI.IsAlerted(), "installed native search skips corpse");
            live.character.gameObject.SetActive(false);
            for (int i = 0; i < 5; i++)
            {
                bruiser.enemyAI.mentalState = MentalState.Suspicious; bruiser.enemyAI.actionQueue.Clear(); Set(bruiser.enemyAI, "seenEnemyNum", -10);
                Entry(bruiser.enemyAI, "LookForEnemy");
                Check(!bruiser.enemyAI.IsAlerted() && !bruiser.enemyAI.actionQueue.Any(a => a.type == EnemyActionType.GreetPlayer), "corpse-only native search does not greet " + i);
            }
            // Disabling the plugin must return to the unmodified native sight behavior.
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", hidden).SetValue(null, false);
            Entry(bruiser.enemyAI, "LookForEnemy");
            Check(bruiser.enemyAI.IsAlerted() && bruiser.enemyAI.GetSeenPlayerNum() == 0, "disabled plugin preserves original corpse search");
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", hidden).SetValue(null, true);
            live.character.gameObject.SetActive(true);
            TestVanDammeAnim corpse = dead.character;
            foreach (string wait in new[] { "awaitingHeroTypeFromServer", "RescueInProgress" })
            {
                dead.character = null;
                if (wait == "awaitingHeroTypeFromServer") dead.awaitingHeroTypeFromServer = true; else dead.RescueInProgress = true;
                Check(HeroController.PlayerIsAlive(0) && !(bool)Call(targets, "Alive", 0), wait + " is native alive without a character");
                Check(Sight(bruiser, 0) == 1, wait + " does not hide healthy second player");
                foreach (string kind in new[] { "CannonTank", "MookTruck", "CR666", "AlienWorm" })
                    CheckObserver(kind, site, wait);
                dead.awaitingHeroTypeFromServer = false; dead.RescueInProgress = false; dead.character = corpse;
            }
            // Actual villagers have faction 5; armed villagers can inherit a player's faction.
            Villager villager = UnityEngine.Object.Instantiate(Prefab("Denizen1"), site + Vector3.right * 32f, Quaternion.identity).GetComponent<Villager>();
            fixtures.Add(villager.gameObject); villager.enabled = false; Entry(villager, "Start");
            foreach (bool armed in new[] { false, true })
            {
                if (armed) Entry(villager, "ArmVillagerRPC", 1);
                foreach (string name in new[] { "ZMookBigGuy", "ZMookRiotShield", "ZMook Grenadier", "ZMookSuicide", "ZMookJetpack" })
                {
                    Mook mook = MakeMook(name, site); mook.enemyAI.mentalState = MentalState.Alerted;
                    Set(mook.enemyAI, "seenEnemyNum", villager.playerNum); mook.enemyAI.AddAction(EnemyActionType.Wait, 0.4f);
                    ActionObject[] queue = mook.enemyAI.actionQueue.ToArray();
                    object[] args = { mook.enemyAI, mook, villager.playerNum, true };
                    controller.GetMethod("Tick", hidden).Invoke(null, args);
                    Check((int)args[2] == villager.playerNum && mook.enemyAI.IsAlerted() && mook.enemyAI.actionQueue.SequenceEqual(queue),
                        name + " retains committed NPC queue armed=" + armed);
                    mook.enemyAI.actionQueue.Clear();
                    args = new object[] { mook.enemyAI, mook, villager.playerNum, true };
                    bool handled = (bool)controller.GetMethod("Tick", hidden).Invoke(null, args);
                    Check(!handled && (int)args[2] == villager.playerNum && mook.enemyAI.IsAlerted() && mook.enemyAI.actionQueue.Count == 0,
                        name + " returns actual NPC target to native armed=" + armed);
                    if (name == "ZMookBigGuy" || name == "ZMookRiotShield")
                    {
                        Set(mook.enemyAI, "walkDirection", 1); Set(mook.enemyAI, "thoughtsSincePlayerSeen", 0);
                        Entry(mook.enemyAI, "DoAlertedThink");
                        Check((int)Get(mook.enemyAI, "thoughtsSincePlayerSeen") == 0 && mook.enemyAI.GetSeenPlayerNum() == villager.playerNum,
                            name + " native combat keeps actual NPC in sight armed=" + armed);
                    }
                    UnityEngine.Object.DestroyImmediate(mook.gameObject);
                }
            }
            UnityEngine.Object.DestroyImmediate(villager.gameObject);
            // Native sound alerts have no enhanced hero memory, including after a previous memory expired.
            live.character.gameObject.SetActive(false);
            foreach (string name in new[] { "ZMookBigGuy", "ZMookRiotShield", "ZMook Grenadier", "ZMookSuicide", "ZMookJetpack" })
            {
                Mook mook = MakeMook(name, site);
                mook.enemyAI.FullyAlert(site.x - 32, site.y, -1); mook.enemyAI.actionQueue.Clear();
                object[] args = { mook.enemyAI, mook, -1, true };
                bool handled = (bool)controller.GetMethod("Tick", hidden).Invoke(null, args);
                Check(!handled && mook.enemyAI.IsAlerted() && (int)args[2] == -1,
                    name + " preserves native sound alert without hero memory");
                object memory = Call(controller, "GetMemory", mook.enemyAI, mook);
                Set(memory, "Player", 1); Set(memory, "SeenAt", Time.time - 10f);
                args = new object[] { mook.enemyAI, mook, 1, true };
                handled = (bool)controller.GetMethod("Tick", hidden).Invoke(null, args);
                Check(handled && mook.enemyAI.mentalState == MentalState.Suspicious && (int)args[2] == -10,
                    name + " still expires actual enhanced hero memory");
                mook.enemyAI.FullyAlert(site.x - 32, site.y, -1); mook.enemyAI.actionQueue.Clear();
                args = new object[] { mook.enemyAI, mook, -1, true };
                handled = (bool)controller.GetMethod("Tick", hidden).Invoke(null, args);
                Check(!handled && mook.enemyAI.IsAlerted() && (int)args[2] == -1,
                    name + " preserves native alert after hero memory expired");
                UnityEngine.Object.DestroyImmediate(mook.gameObject);
            }
            live.character.gameObject.SetActive(true);
            // Shared intel must still reach a receiver whose only direct sight is a corpse.
            Mook sender = MakeMook("ZMook", site + Vector3.right * 64f), receiver = MakeMook("ZMook", site);
            receiver.enemyAI.sightRangeX = 40; receiver.enemyAI.sightRangeY = 120;
            object report = Call(controller, "GetMemory", sender.enemyAI, sender);
            Set(report, "Player", 1); Set(report, "LastSeen", (Vector2)live.character.transform.position); Set(report, "SeenAt", Time.time);
            Call(controller, "ShareObservation", sender.enemyAI, sender, report);
            object received = Call(controller, "GetMemory", receiver.enemyAI, receiver);
            Check((int)Get(received, "Player") == 1 && (bool)Get(received, "SharedPending"), "corpse sight does not reject valid allied report");
            ScriptContext.Logger("PASS " + passed + " target lifecycle assertions version=" + assembly.GetName().Version);
        }
        finally
        {
            for (int i = 0; i < 4; i++) HeroController.players[i] = original[i];
            AccessTools.Field(typeof(SortOfFollow), "minWorldPoint").SetValue(null, cameraMin);
            AccessTools.Field(typeof(SortOfFollow), "maxWorldPoint").SetValue(null, cameraMax);
            foreach (GameObject go in fixtures) if (go != null) UnityEngine.Object.DestroyImmediate(go);
            fixtures.Clear(); Call(controller, "Reset", false);
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", hidden).SetValue(null, enabled);
        }
    }

    private static void CheckObserver(string kind, Vector3 site, string wait)
    {
        Type catalog = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("RocketLib.Utils.UnitTypes")).First(t => t != null);
        Unit prefab = (Unit)catalog.GetMethod("GetUnitPrefab").Invoke(null, new object[] { Enum.Parse(catalog.Assembly.GetType("RocketLib.Utils.UnitType"), kind), -1, false });
        Unit unit = UnityEngine.Object.Instantiate(prefab, site, Quaternion.identity); fixtures.Add(unit.gameObject);
        foreach (NetworkObject value in unit.GetComponentsInChildren<NetworkObject>(true)) value.SetOwner(PID.MyID);
        Entry(unit, "Start"); unit.SetXY(site.x, site.y); unit.transform.position = site; unit.health = 500; unit.actionState = ActionState.Idle;
        AlienMinibossSandWorm worm = unit as AlienMinibossSandWorm;
        if (worm != null) foreach (Transform node in worm.wormBalls) if (node != null) fixtures.Add(node.gameObject);
        PolymorphicAI ai = unit.GetComponent<PolymorphicAI>();
        if (ai != null) { Entry(ai, "Start"); ai.enabled = true; Set(ai, "firstFrame", false); ai.sightRangeX = 240; ai.sightRangeY = 120; ai.actionQueue.Clear(); }
        Tank tank = unit as Tank; if (tank != null && tank.weapon != null) Entry(tank.weapon, "Start");
        string type = kind == "CannonTank" ? "VehicleController" : kind == "MookTruck" ? "TransportController" : kind == "CR666" ? "BossController" : "WormController";
        Type prod = assembly.GetType("EnemyAIEnhancement." + type);
        if (kind == "AlienWorm") { Set(unit, "activated", true); Set(unit, "highestPoint", site.y); Call(prod, "Target", site.x, site.y, unit); }
        else Call(prod, "Observe", unit);
        object memory = ((IDictionary)prod.GetField("Observations", hidden).GetValue(null))[unit];
        Check(memory != null && (bool)Get(memory, "Visible") && (int)Get(memory, "Player") == 1, type + " scans past " + wait);
        UnityEngine.Object.DestroyImmediate(unit.gameObject);
    }

    private static Player PlayerAt(int player, Vector3 position)
    {
        GameObject go = new GameObject("EnemyAI.TargetPlayer" + player); fixtures.Add(go);
        Player value = go.AddComponent<Player>(); value.enabled = false; value.playerNum = player;
        GameObject hero = new GameObject("EnemyAI.TargetHero" + player); fixtures.Add(hero);
        Rambro body = hero.AddComponent<Rambro>(); body.enabled = false; body.playerNum = player; body.health = 1; body.actionState = ActionState.Idle;
        body.SetPosition(position); value.character = body; HeroController.players[player] = value;
        return value;
    }
    private static GameObject Prefab(string name) { return InstantiationController.PrefabList.OfType<GameObject>().First(g => g.name == name); }
    private static Mook MakeMook(string name, Vector3 position)
    {
        Mook mook = UnityEngine.Object.Instantiate(Prefab(name), position, Quaternion.identity).GetComponent<Mook>(); fixtures.Add(mook.gameObject);
        mook.enabled = false; Entry(mook, "Start"); mook.SetOwner(PID.MyID); mook.enemyAI.SetOwner(PID.MyID);
        mook.SetXY(position.x, position.y); mook.transform.position = position; mook.collumn = Map.GetCollumn(position.x); mook.row = Map.GetRow(position.y + 8);
        Set(mook, "groundHeight", position.y); mook.yI = 0; mook.actionState = ActionState.Idle; Set(mook.enemyAI, "firstFrame", false);
        mook.enemyAI.actionQueue.Clear(); mook.enemyAI.ForceFacingDirection(1); mook.enemyAI.sightRangeX = 240; mook.enemyAI.sightRangeY = 120;
        if (mook is MookJetpack) { Set(mook, "jetpacksOn", true); Set(mook, "jetpacksDelay", 0f); }
        return mook;
    }
    private static int Sight(Mook source, int direction)
    {
        object[] args = { source, source.X, source.Y, direction, 240f, 120f, -10 };
        return (bool)targets.GetMethod("Sight", hidden, null, new[] { typeof(Unit), typeof(float), typeof(float), typeof(int), typeof(float), typeof(float), typeof(int).MakeByRefType() }, null).Invoke(null, args) ? (int)args[6] : -10;
    }
    private static GameObject Box(Vector3 p, Vector3 size) { GameObject go = new GameObject("EnemyAI.TargetGeometry"); fixtures.Add(go); go.layer = LayerMask.NameToLayer("Ground"); go.transform.position = p; go.AddComponent<BoxCollider>().size = size; return go; }
    private static object Entry(object value, string name, params object[] args) { MethodInfo method = AccessTools.Method(value.GetType(), name); return method == null ? null : method.Invoke(value, args); }
    private static object Call(Type type, string name, params object[] args) { return type.GetMethod(name, hidden).Invoke(null, args); }
    private static object Get(object value, string name) { return AccessTools.Field(value.GetType(), name).GetValue(value); }
    private static void Set(object value, string name, object data) { AccessTools.Field(value.GetType(), name).SetValue(value, data); }
    private static void Check(bool condition, string name) { if (!condition) throw new Exception("FAIL " + name); passed++; ScriptContext.Logger("PASS " + name); }
}
