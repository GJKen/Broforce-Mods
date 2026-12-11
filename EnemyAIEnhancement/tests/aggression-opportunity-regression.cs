// #name Aggressive Attack Opportunities
// #description Offline initialized-prefab checks for immediate attacks, predictive lunges, native cooldowns, independent switches and the six real attack queue entry points.
// #args mode: fixture creates an in-memory empty Hell platform (auto-kill must be off); regression runs checks. section: all/ranged/melee/air/vehicles/explosives/queues.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public static class AggressionOpportunityRegression
{
    private static readonly BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly Type ctl = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.Controller");
    private static readonly Type vehicles = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.VehicleController");
    private static Mook actor;
    private static PolymorphicAI ai;
    private static Tank tank;
    private static TestVanDammeAnim hero;
    private static int passed;
    private const int Column = 36, Row = 12;

    public static void Main()
    {
        if (!Connect.IsOffline) throw new Exception("Offline fixture required.");
        if (ScriptContext.GetArg("mode", "regression") == "fixture")
        {
            if (TestMod.Plugin.IsAutoKillEnabled) throw new Exception("Disable TestMod auto-kill before creating the fixture.");
            MapData map = new MapData(100, 48); map.theme = LevelTheme.Hell;
            map.heroSpawnMode = HeroSpawnMode.Helicopter; map.forcedBro = HeroType.Rambro;
            map.onlyTriggersCanWinLevel = true; map.spawnAmmoCrates = false;
            map.regualrMookSpawnProbability = map.bigMookSpawnProbability = map.suicideMookSpawnProbability = map.riotShieldMookSpawnProbability = 0;
            for (int x = 0; x < 100; x++) for (int y = 0; y < Row; y++) map.foregroundBlocks[x, y] = TerrainType.Steel;
            map.DoodadList.Add(new DoodadInfo(new GridPoint(Column - 8, Row), DoodadType.SpawnPoint, 0));
            Campaign campaign = new Campaign(); campaign.name = "EAI_ImmediateAttackFixture"; campaign.levels = new[] { map };
            campaign.header.name = campaign.name; campaign.header.gameMode = GameMode.Campaign; campaign.header.length = 1;
            LevelSelectionController.currentCampaign = campaign; LevelSelectionController.campaignToLoad = campaign.name;
            LevelSelectionController.loadCustomCampaign = true; LevelSelectionController.loadPublishedCampaign = false;
            LevelSelectionController.isOnlineCampaign = false; GameState.Instance.loadMode = MapLoadMode.Campaign;
            GameState.Instance.gameMode = GameMode.Campaign; GameState.Instance.levelNumber = 0; GameState.Instance.sceneToLoad = "Test Evan2";
            GameModeController.LoadNextScene(GameState.Instance);
            ScriptContext.Logger("Loading in-memory Hell platform; no campaign file written."); return;
        }
        if (!HeroController.PlayerIsAlive(0) || Map.MapData.theme != LevelTheme.Hell) throw new Exception("Healthy offline Hell player required.");
        hero = HeroController.players[0].character;
        Vector3 original = hero.transform.position; bool invulnerable = hero.invulnerable, heroEnabled = hero.enabled;
        FieldInfo settingsField = typeof(EnemyAIEnhancement.Plugin).GetField("Settings", hidden);
        FieldInfo enabledField = typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", hidden);
        object settings = settingsField.GetValue(null); bool enabled = (bool)enabledField.GetValue(null);
        string section = ScriptContext.GetArg("section", "all");
        try
        {
            settingsField.SetValue(null, new EnemyAIEnhancement.Settings()); enabledField.SetValue(null, true);
            hero.invulnerable = true; hero.enabled = false; passed = 0;
            if (section == "all" || section == "queues") CheckAttackQueues();
            if (section == "all" || section == "ranged") foreach (string prefab in new[] { "ZMook", "ZMookBazooka", "ZMook Grenadier", "ZMookWarlock", "ZMookHellBoomer", "ZHellBigGuy", "ZMookJetpack", "ZMookJetpackBazooka" })
            {
                Make(prefab); bool jet = actor is MookJetpack;
                if (jet)
                {
                    actor.SetPosition(new Vector3(actor.X, actor.Y + 64f, 0));
                    Set(actor, "jetpacksOn", true); Set(actor, "jetpacksDelay", 0f); ((MookJetpack)actor).jetPackHeight = actor.Y;
                }
                Target(96f, 0f); ai.SetMentalState(MentalState.Idle); ai.FullyAlert(hero.X, hero.Y, 0);
                Check(ai.actionQueue.Count == 0, prefab + " discovery has no greeting delay");
                Tick(); Check(ImmediateFire(), prefab + " visible opportunity has no pre-shot wait");
                ActionObject recovery = ai.actionQueue.Last(); Target(-96f, 0f); Tick();
                Check(ai.actionQueue.Contains(recovery), prefab + " committed recovery survives a flank");
                if (jet || actor is MookGrenadier || actor is MookBazooka)
                {
                    Reset(); Target(actor is MookGrenadier ? 176f : 208f, 0f); Tick();
                    Check(ImmediateFire() && !ai.actionQueue.Any(a => a.type == EnemyActionType.Move), prefab + " clear ranged shot precedes pursuit");
                    if (actor is MookBazooka || actor is MookJetpackBazooka)
                    { Reset(); Target(24f, 0f); Tick(); Check(!ImmediateFire(), prefab + " close self-damage protection retained"); }
                }
                Reset(); Target(96f, 0f); Switch(EnemyAIEnhancement.Enhancement.Attack, false);
                Tick(); Check(!ImmediateFire(), prefab + " disabled immediate attack does not submit enhanced Fire");
                Switch(EnemyAIEnhancement.Enhancement.Attack, true);
                Reset(); ai.AddAction(EnemyActionType.Wait, 0.5f);
                Switch(EnemyAIEnhancement.Enhancement.Reaction, false); Call("ReactToPlayer", ai, actor, 0);
                Check(ai.actionQueue.Count == 1, prefab + " reaction Off preserves native discovery wait");
                Switch(EnemyAIEnhancement.Enhancement.Reaction, true); Call("ReactToPlayer", ai, actor, 0);
                Check(ai.actionQueue.Count == 0, prefab + " reaction On removes only discovery wait");
                Cleanup();
            }
            if (section == "all" || section == "melee") foreach (string prefab in new[] { "ZMookDog", "ZHellDog", "ZAlienXenomorph", "ZAlienXenomorphBrainBox", "ZAlienBrute" })
            {
                Make(prefab); DogAI dog = (DogAI)ai;
                float distance = actor is AlienBrute ? 80f : Mathf.Min(dog.attackRangeX, 40f);
                Target(distance, 0f); ai.SetMentalState(MentalState.Idle); ai.FullyAlert(hero.X, hero.Y, 0);
                Check(ai.actionQueue.Count == 0, prefab + " discovery immediately permits planning");
                object memory = Call("GetMemory", ai, actor);
                Set(memory, "Player", 0); Set(memory, "LastSeen", new Vector2(hero.X + 12f, hero.Y)); Set(memory, "SeenAt", Time.time - 0.2f);
                Tick(); Check(ImmediateFire(), prefab + " approaching target launches before point blank");
                Vector2 point = (Vector2)Get(memory, "PursuitPoint");
                Check(point.x < hero.X && hero.X - point.x <= 24.01f, prefab + " attack point leads visible movement");
                if (!(actor is AlienBrute))
                {
                    ai.actionQueue.RemoveAll(a => a.type == EnemyActionType.FacePoint);
                    object[] input = Enumerable.Repeat<object>(false, 11).ToArray(); Entry(ai, "GetInput", input);
                    Check((float)Get(ai, "holdFireTime") > 0f && (!dog.jumpWhileAttacking || (bool)input[4]), prefab + " native input starts real attack hold and jump");
                }
                ActionObject recovery = ai.actionQueue.Last(); Target(-distance, 0f); Tick();
                Check(ai.actionQueue.Contains(recovery), prefab + " attack and full recovery are preserved");
                Reset(); Target(160f, 0f); Tick(); Check(!ImmediateFire(), prefab + " unreachable lunge remains pursuit");
                Reset(); Target(distance, 0f);
                GameObject obstacle = new GameObject("ImmediateLungeWall");
                try
                {
                    obstacle.layer = LayerMask.NameToLayer("Ground"); obstacle.transform.position = new Vector3(actor.X + 12f, actor.Y + 16f, 0);
                    obstacle.AddComponent<BoxCollider>().size = new Vector3(4, 32, 8); Physics.SyncTransforms(); Tick();
                    Check(!ImmediateFire(), prefab + " real obstruction prevents predicted lunge");
                }
                finally { UnityEngine.Object.DestroyImmediate(obstacle); }
                Reset(); Target(distance, 0f);
                memory = Call("GetMemory", ai, actor); Set(memory, "LastSeen", new Vector2(hero.X, hero.Y)); Set(memory, "VisibleVelocity", new Vector2(-60f, 0f));
                Switch(EnemyAIEnhancement.Enhancement.AttackPrediction, false);
                Vector2 unpredicted = (Vector2)Call("MeleeAttackPoint", memory, actor, 0.1f, 100f);
                Check(unpredicted == new Vector2(hero.X, hero.Y), prefab + " prediction Off uses observed point");
                Switch(EnemyAIEnhancement.Enhancement.AttackPrediction, true);
                Vector2 predicted = (Vector2)Call("MeleeAttackPoint", memory, actor, 0.1f, 100f);
                Check(predicted.x < unpredicted.x, prefab + " attack prediction independently restores lead");
                Switch(EnemyAIEnhancement.Enhancement.PursuitPrediction, false);
                Target(160f, 0f); Set(memory, "LastSeen", new Vector2(hero.X, hero.Y));
                Call("InterceptPursue", ai, actor, memory, true);
                Check((Vector2)Get(memory, "PursuitPoint") == new Vector2(hero.X, hero.Y), prefab + " pursuit prediction Off keeps observed destination");
                Switch(EnemyAIEnhancement.Enhancement.PursuitPrediction, true);
                Reset(); Target(distance, 0f); Switch(EnemyAIEnhancement.Enhancement.Attack, false); Tick();
                Check(!ImmediateFire(), prefab + " attack Off leaves pursuit without enhanced lunge");
                Switch(EnemyAIEnhancement.Enhancement.Attack, true);
                Cleanup();
            }
            if (section == "all" || section == "air") foreach (string prefab in new[] { "ZAlienMosquito", "ZHellLostSoul" })
            {
                Make(prefab); actor.SetPosition(new Vector3(actor.X, actor.Y + 96f, 0));
                Target(64f, -64f); Set(ai, "seenEnemyNum", 0); Set(ai, "divePositionCounter", 0f);
                if (ai.GetType() == typeof(AlienMosquitoAI)) Set(ai, "takeOffDelay", 0.2f);
                bool[] input = new bool[11]; object[] args = input.Cast<object>().ToArray();
                if (ai.GetType() == typeof(AlienMosquitoAI))
                {
                    Entry(ai, "GetInput", args); Check(!((AlienMosquito)actor).IsDiving(), prefab + " native takeoff gate retained");
                    Set(ai, "takeOffDelay", 0f);
                }
                Set(ai, "divePositionCounter", 0f); Entry(ai, "GetInput", args);
                Check(((AlienMosquito)actor).IsDiving(), prefab + " real native input dives without decision wait"); Cleanup();
            }
            if (section == "all" || section == "vehicles") foreach (string kind in new[] { "CannonTank", "MookLauncherTank", "RocketTank", "ArtilleryTruck", "Turret" })
            {
                Type types = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("RocketLib.Utils.UnitTypes")).First(t => t != null);
                Unit prefab = (Unit)types.GetMethod("GetUnitPrefab").Invoke(null, new object[] { Enum.Parse(types.Assembly.GetType("RocketLib.Utils.UnitType"), kind), -1, false });
                Vector3 site = new Vector3(Column * 16f, Row * 16f + 120f, 0);
                tank = UnityEngine.Object.Instantiate(prefab.gameObject, site, Quaternion.identity).GetComponent<Tank>();
                tank.enabled = false; Entry(tank, "Start"); ai = tank.enemyAI; Entry(ai, "Start");
                if (tank.weapon != null) { Entry(tank.weapon, "Start"); tank.weapon.SetOwner(PID.MyID); }
                tank.SetOwner(PID.MyID); ai.SetOwner(PID.MyID); tank.enabled = true; ai.enabled = true; Set(ai, "firstFrame", false);
                tank.SetXY(site.x, site.y); tank.transform.position = site; tank.actionState = ActionState.Idle;
                hero.SetPosition(site + new Vector3(tank is MookGunplacement ? tank.facingDirection * 140f : -140f, 0, 0)); Physics.SyncTransforms();
                ai.ClearActionQueue(true); ai.SetMentalState(MentalState.Idle); ai.FullyAlert(hero.X, hero.Y, 0);
                Check(ai.actionQueue.Count == 0, kind + " discovery removes aim delay");
                Entry(ai, "DoAlertedThink"); Check(ImmediateFire(), kind + " native think fires before waiting");
                Check(ai.actionQueue.Last().type == EnemyActionType.Wait, kind + " real recovery follows shot");
                UnityEngine.Object.DestroyImmediate(tank.gameObject); tank = null; CallVehicle("Reset");
            }
            if (section == "all" || section == "explosives") foreach (string prefab in new[] { "ZMookSuicide", "ZMookSuicideUndead", "ZAlienMelter" })
            {
                Make(prefab); float inside = actor is AlienMelter ? ((AlienMelter)actor).explodeRange * ((AlienMelter)actor).broHarmRangeM * 0.8f : 24f;
                Target(inside, 0f);
                Check(InputFire(), prefab + " native GetInput fires inside damage radius");
                Target(actor is AlienMelter ? 40f : 56f, 0f); Check(!InputFire(), prefab + " outer effects radius does not trigger explosion");
                Target(-inside, 0f); Set(ai, "hasLitFuse", true); float timer = (float)Get(ai, "suicideTimer");
                Check(InputFire() && (float)Get(ai, "suicideTimer") == timer, prefab + " behind target detonates without resetting fuse");
                ai.SetOwner(new PID(200)); Check(!(bool)Call("DetonateNearPlayer", ai, actor), prefab + " mirror cannot detonate"); ai.SetOwner(PID.MyID);
                actor.beingControlledByTriggerAction = true; Check(!(bool)Call("DetonateNearPlayer", ai, actor), prefab + " story phase retained"); actor.beingControlledByTriggerAction = false;
                if (actor is AlienMelter)
                {
                    GameObject wall = new GameObject("ImmediateAttackWall");
                    try
                    {
                        wall.layer = LayerMask.NameToLayer("Ground"); wall.transform.position = new Vector3(actor.X - inside * 0.5f, actor.Y + 16, 0);
                        wall.AddComponent<BoxCollider>().size = new Vector3(4, 32, 8); Physics.SyncTransforms();
                        Check(!(bool)Call("DetonateNearPlayer", ai, actor), "Screecher occlusion blocks enhanced detonation");
                    }
                    finally { UnityEngine.Object.DestroyImmediate(wall); }
                    Switch(EnemyAIEnhancement.Enhancement.Detonation, false); Check(!(bool)Call("DetonateNearPlayer", ai, actor), "Screecher disabled detonation retains native behavior"); Switch(EnemyAIEnhancement.Enhancement.Detonation, true);
                }
                Switch(EnemyAIEnhancement.Enhancement.Pursuit, false);
                Check((bool)Call("DetonateNearPlayer", ai, actor), prefab + " detonation works with pursuit Off");
                Switch(EnemyAIEnhancement.Enhancement.Detonation, false);
                Check(!(bool)Call("DetonateNearPlayer", ai, actor), prefab + " independent detonation Off");
                Switch(EnemyAIEnhancement.Enhancement.Detonation, true); Switch(EnemyAIEnhancement.Enhancement.Pursuit, true);
                Entry(actor, "Update"); Check((bool)Get(actor, "exploded"), prefab + " actual unit Update performs native explosion"); Cleanup();
            }
            ScriptContext.Logger("PASS " + passed + " aggressive opportunity assertions; section=" + section + "; offline controlled real prefabs, not natural multiplayer.");
        }
        finally
        {
            Cleanup(); if (tank != null) UnityEngine.Object.DestroyImmediate(tank.gameObject); CallVehicle("Reset");
            hero.SetPosition(original); hero.invulnerable = invulnerable; hero.enabled = heroEnabled;
            settingsField.SetValue(null, settings); enabledField.SetValue(null, enabled);
        }
    }
    private static void CheckAttackQueues()
    {
        // Attack's conditional turn is tested through the real entry, not QueueAttackActions.
        Make("ZMook");
        try
        {
            for (int sample = 0; sample < 2; sample++)
            {
                Reset(); ai.ForceFacingDirection(1); Target(sample == 0 ? 96f : -96f, 0f);
                ai.attackTime = 0.37f; ai.delayBetweenFiring = sample == 0 ? 0.05f : 2.5f;
                object memory = Call("GetMemory", ai, actor); Set(memory, "LastSeen", new Vector2(hero.X, hero.Y));
                Call("Attack", ai, actor, memory, true);
                string label = "Controller.Attack " + (sample == 0 ? "aligned" : "turning");
                CheckAttackQueue(label, sample != 0, sample == 0 ? 1 : -1, 0.37f, sample == 0 ? 0.2f : 2.5f, null, memory);
                ActionObject[] committed = ai.actionQueue.ToArray();
                Call("Attack", ai, actor, memory, false);
                Check(ai.actionQueue.SequenceEqual(committed), label + " non-forced same plan preserves action objects");
            }
        }
        finally { Cleanup(); }

        // Literal expectations cover each distinct Fire/Wait policy with short and long native delays.
        CheckQueueEntry("ZMook", "GroundTick", 0.37f, 0.2f, "groundCooldowns");
        CheckQueueEntry("ZMookBazooka", "GroundTick", 0.1f, 1.4f, "groundCooldowns");
        CheckQueueEntry("ZMookWarlock", "GroundTick", 0.1f, 2f, "groundCooldowns");
        CheckQueueEntry("ZHellBigGuy", "GroundTick", 0.37f, 2f, "groundCooldowns");
        CheckQueueEntry("ZMookBazooka", "SpecialistCombat", 0.1f, 1.4f, "groundCooldowns");
        CheckQueueEntry("ZMook Grenadier", "SpecialistCombat", 0.1f, 1.6f, "groundCooldowns");
        CheckQueueEntry("ZMookJetpack", "JetpackCombat", 0.37f, 0.2f, "FlightCooldown");
        CheckQueueEntry("ZMookJetpackBazooka", "JetpackCombat", 0.37f, 1.4f, "FlightCooldown");
        CheckQueueEntry("ZMookDog", "DogTick", 0.37f, 0.6f, "dogCooldowns");
        CheckQueueEntry("ZAlienXenomorph", "XenomorphTick", 0.37f, 0.6f, "xenoCooldowns");
    }
    private static void CheckQueueEntry(string prefab, string entry, float fireTime, float shortWait, string cooldown)
    {
        Make(prefab);
        try
        {
            if (actor is MookJetpack)
            {
                actor.SetPosition(new Vector3(actor.X, actor.Y + 64f, 0));
                Set(actor, "jetpacksOn", true); Set(actor, "jetpacksDelay", 0f);
            }
            for (int sample = 0; sample < 2; sample++)
            {
                Reset(); ai.ForceFacingDirection(-1);
                if (actor is MookJetpack) ((MookJetpack)actor).jetPackHeight = actor.Y;
                ai.attackTime = 0.37f; ai.delayBetweenFiring = sample == 0 ? 0.05f : 2.5f;
                if (ai is DogAI) { ((DogAI)ai).attackHoldFireDuration = 0.45f; ((DogAI)ai).attackHoldFireDelay = 0.15f; }
                Target(entry == "DogTick" || entry == "XenomorphTick" ? Mathf.Min(((DogAI)ai).attackRangeX, 24f) : 96f, 0f);
                object memory = Call("GetMemory", ai, actor);
                Set(memory, "Player", 0); Set(memory, "LastSeen", new Vector2(hero.X, hero.Y)); Set(memory, "SeenAt", Time.time);
                if (entry == "GroundTick" || entry == "DogTick" || entry == "XenomorphTick")
                    Call(entry, new object[] { ai, actor, 0, true });
                else Call(entry, ai, actor, memory, true);
                CheckAttackQueue(entry + " " + prefab + " delay=" + ai.delayBetweenFiring, true, 1,
                    fireTime, sample == 0 ? shortWait : 2.5f, cooldown, memory);
                if (entry == "SpecialistCombat")
                {
                    ActionObject[] committed = ai.actionQueue.ToArray();
                    Call(entry, ai, actor, memory, false);
                    Check(ai.actionQueue.SequenceEqual(committed), entry + " " + prefab + " non-forced same plan preserves action objects");
                }
            }
        }
        finally { Cleanup(); }
    }
    private static void CheckAttackQueue(string label, bool face, int direction, float fireTime, float waitTime, string cooldown, object memory)
    {
        int fire = face ? 1 : 0;
        Check(ai.actionQueue.Count == fire + 2 && (!face || ai.actionQueue[0].type == EnemyActionType.FacePoint) &&
            ai.actionQueue[fire].type == EnemyActionType.Fire && ai.actionQueue[fire + 1].type == EnemyActionType.Wait,
            label + " exact FacePoint/Fire/Wait order, with FacePoint only when required");
        if (face) Check(ai.actionQueue[0].gridPoint == new GridPoint(actor.collumn + direction, actor.row) &&
            ai.actionQueue[0].duration == 0f, label + " face uses adjacent column, same row and zero duration");
        Check(Mathf.Abs(ai.actionQueue[fire].duration - fireTime) < 0.0001f, label + " Fire duration=" + fireTime);
        ActionObject wait = ai.actionQueue[fire + 1];
        Check(Mathf.Abs(wait.duration - waitTime) < 0.0001f, label + " Wait duration=" + waitTime);
        foreach (string field in new[] { "groundCooldowns", "dogCooldowns", "xenoCooldowns" })
        {
            IDictionary slots = (IDictionary)ctl.GetField(field, hidden).GetValue(null);
            Check(field == cooldown ? object.ReferenceEquals(slots[ai], wait) : !slots.Contains(ai), label + " " + field + " owns only its exact Wait object");
        }
        Check(object.ReferenceEquals(Get(memory, "FlightCooldown"), cooldown == "FlightCooldown" ? wait : null),
            label + " FlightCooldown owns only its exact Wait object");
    }
    private static void Make(string name)
    {
        GameObject prefab = InstantiationController.PrefabList.OfType<GameObject>().First(g => name == "ZMookSuicideUndead" ? g.GetComponent<MookSuicideUndead>() != null : g.name == name);
        actor = UnityEngine.Object.Instantiate(prefab, new Vector3(Column * 16f, Row * 16f - 8f, 0), Quaternion.identity).GetComponent<Mook>();
        actor.enabled = false; Entry(actor, "Start"); ai = actor.enemyAI;
        actor.SetOwner(PID.MyID); ai.SetOwner(PID.MyID); ai.enabled = true; Set(ai, "firstFrame", false);
        actor.collumn = Column; actor.row = Row; actor.groundHeight = actor.Y; actor.yI = 0; actor.actionState = ActionState.Idle;
        actor.StopSummoningAnimation(); ai.SetMentalState(MentalState.Alerted); ai.ClearActionQueue(true);
        if (ai is XenomorphAI)
            foreach (string field in new[] { "forcedClimbingTime", "forcedLeftClimbingTime", "forcedRightClimbingTime", "forcedUpClimbingTime", "forceGoOverLedgeTime" }) Set(ai, field, -1f);
        if (ai is AlienMelterAI) Set(ai, "tryInitialStickToRoofTime", 0f);
        AlienMosquito mosquito = actor as AlienMosquito;
        if (mosquito != null) { Entry(mosquito, "Update"); Set(mosquito, "forcedFlyingInDirectionTime", 0f); if (mosquito.spawnGoop != null) mosquito.spawnGoop.gameObject.SetActive(false); }
        Physics.SyncTransforms();
    }
    private static void Reset() { Call("Forget", ai); ai.StopAllActions(); ai.SetMentalState(MentalState.Alerted); }
    private static void Switch(EnemyAIEnhancement.Enhancement feature, bool on)
    {
        Assembly mod = typeof(EnemyAIEnhancement.Plugin).Assembly;
        object settings = mod.GetType("EnemyAIEnhancement.Plugin").GetField("Settings", hidden).GetValue(null);
        object id = mod.GetType("EnemyAIEnhancement.EnemyCatalogue").GetMethod("Identify", hidden).Invoke(null, new object[] { actor });
        settings.GetType().GetMethod("Set", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(settings, new object[] { id, feature, on });
    }
    private static void Target(float x, float y) { hero.SetPosition(new Vector3(actor.X + x, actor.Y + y, 0)); Physics.SyncTransforms(); }
    private static bool ImmediateFire() { return ai.actionQueue.Any(a => a.type == EnemyActionType.Fire) && !ai.actionQueue.TakeWhile(a => a.type != EnemyActionType.Fire).Any(a => a.type == EnemyActionType.Wait); }
    private static void Tick() { object[] args = { ai, actor, 0, true }; Call("Tick", args); }
    private static bool InputFire() { object[] args = Enumerable.Repeat<object>(false, 11).ToArray(); Entry(ai, "GetInput", args); return (bool)args[5]; }
    private static void Entry(object o, string name, params object[] args) { MethodInfo method = AccessTools.Method(o.GetType(), name, null, null); if (method != null) method.Invoke(o, args); }
    private static object Get(object o, string name) { return AccessTools.Field(o.GetType(), name).GetValue(o); }
    private static void Set(object o, string name, object value) { AccessTools.Field(o.GetType(), name).SetValue(o, value); }
    private static object Call(string name, params object[] args) { return ctl.GetMethod(name, hidden).Invoke(null, args); }
    private static object CallVehicle(string name, params object[] args) { return vehicles.GetMethod(name, hidden).Invoke(null, args); }
    private static void Cleanup() { if (actor != null) { Call("Forget", ai); UnityEngine.Object.DestroyImmediate(actor.gameObject); actor = null; } }
    private static void Check(bool condition, string name) { if (!condition) throw new Exception("FAIL " + name); passed++; ScriptContext.Logger("PASS " + name); }
}
