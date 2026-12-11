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
    private static Mook sensingActor;
    private static readonly List<string> sensingCalls=new List<string>();

    public static void Main()
    {
        if (!Connect.IsOffline || Map.Instance == null || !Map.Instance.HasBeenSetup)
            throw new Exception("An offline loaded map is required.");
        if (ScriptContext.GetArg("mode", "") == "memory") { CheckMemoryLifecycle(); return; }
        if (ScriptContext.GetArg("mode", "") == "sensing") { CheckSharedSensing(); return; }
        if (ScriptContext.GetArg("mode", "") == "cooldowns") { CheckSharedCooldowns(); return; }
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

    private static void CheckMemoryLifecycle()
    {
        FieldInfo settingsField = typeof(EnemyAIEnhancement.Plugin).GetField("Settings", hidden);
        object originalSettings = settingsField.GetValue(null);
        bool enabled = (bool)typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", hidden).GetValue(null);
        Player[] original = (Player[])HeroController.players.Clone();
        Vector3 cameraMin = (Vector3)AccessTools.Field(typeof(SortOfFollow), "minWorldPoint").GetValue(null);
        Vector3 cameraMax = (Vector3)AccessTools.Field(typeof(SortOfFollow), "maxWorldPoint").GetValue(null);
        EnemyAIEnhancement.Settings settings = new EnemyAIEnhancement.Settings();
        BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(EnemyAIEnhancement.Settings).GetMethod("InitializeEnemies", instance).Invoke(settings, null);
        Vector3 site = Vector3.zero;
        for (float y = Map.Height * 16f - 120f; y > 200f && site == Vector3.zero; y -= 80f)
            for (float x = 320f; x < Map.Width * 16f - 320f; x += 200f)
                if (!Physics.CheckBox(new Vector3(x, y, 0), new Vector3(260, 80, 3), Quaternion.identity, Map.groundLayer | Map.fragileLayer))
                { site = new Vector3(x, y, 0); break; }
        if (site == Vector3.zero) throw new Exception("No clear memory fixture space.");
        passed = 0;
        try
        {
            settingsField.SetValue(null, settings);
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", hidden).SetValue(null, true);
            for (int i = 0; i < 4; i++) HeroController.players[i] = null;
            GameObject slot = new GameObject("EnemyAI.MemoryPlayer"); fixtures.Add(slot); slot.SetActive(false);
            Player player = slot.AddComponent<Player>(); player.enabled = false; player.playerNum = 0;
            // Initialize the player slot before any active Player.Awake; use an actual native body as its character.
            Mook body = MakeMook("ZMook", site + Vector3.right * 96f); body.playerNum = 0;
            player.character = body; HeroController.players[0] = player;
            Box(site + Vector3.down * 8f, new Vector3(520, 16, 8));
            GameObject wall = Box(site + new Vector3(48, 32, 0), new Vector3(8, 96, 8)); wall.SetActive(false);
            AccessTools.Field(typeof(SortOfFollow), "minWorldPoint").SetValue(null, site - new Vector3(400, 200, 0));
            AccessTools.Field(typeof(SortOfFollow), "maxWorldPoint").SetValue(null, site + new Vector3(400, 200, 0));
            foreach (string name in new[] { "ZMook", "ZMookGeneral", "ZMookBigElite", "ZAlienBrute", "ZHellLostSoul", "ZAlienMosquito" })
            {
                Mook mook = MakeMook(name, site); PolymorphicAI ai = mook.enemyAI;
                // Mosquito's real grounded Update completes its spawn-goop phase before combat input is eligible.
                if (mook is AlienMosquito && !(mook is HellLostSoul)) Entry(mook, "Update");
                ai.enabled = true; Set(ai, "firstFrame", false);
                ai.SetMentalState(MentalState.Alerted);
                bool flying = mook is AlienMosquito;
                EnemyAIEnhancement.EnemyId id = (EnemyAIEnhancement.EnemyId)Call(assembly.GetType("EnemyAIEnhancement.EnemyCatalogue"), "Identify", mook);
                MethodInfo setFeature = typeof(EnemyAIEnhancement.Settings).GetMethod("Set", instance);
                foreach (EnemyAIEnhancement.Enhancement feature in new[] { EnemyAIEnhancement.Enhancement.Attack, EnemyAIEnhancement.Enhancement.Pursuit, EnemyAIEnhancement.Enhancement.GrenadeAvoidance })
                    setFeature.Invoke(settings, new object[] { id, feature, false });
                if (flying) Set(mook, "forcedFlyingInDirectionTime", 0f);
                float seconds = (float)Call(controller, "MemorySeconds", mook);
                Check(seconds == 12f && (bool)Call(targets, "Alive", 0), name + " uses live default duration and a healthy native character");
                wall.SetActive(false); Physics.SyncTransforms();
                object[] visible = MemoryEntry(mook, 0);
                InvokeMemoryEntry(mook, visible);
                object memory = Call(controller, "GetMemory", ai, mook);
                Check((int)Get(memory, "Player") == 0 && (Vector2)Get(memory, "LastSeen") == (Vector2)body.transform.position,
                    name + " actual consumer records visible target");
                wall.SetActive(true); Physics.SyncTransforms();
                Check(Sight(mook, 0) == -10, name + " actual wall removes sight while target remains alive");
                foreach (string sample in new[] { "young", "boundary", "expired", "disabled", "dead", "missing", "nan" })
                {
                    ai.StopAllActions(); ai.SetMentalState(MentalState.Alerted);
                    setFeature.Invoke(settings, new object[] { id, EnemyAIEnhancement.Enhancement.Memory, sample != "disabled" });
                    body.health = sample == "dead" ? 0 : 1;
                    float age = sample == "boundary" ? seconds : sample == "expired" ? seconds + 1f : 0.5f;
                    float seenAt = sample == "nan" ? float.NaN : Time.time - age;
                    Set(memory, "Player", sample == "missing" ? -1 : 0); Set(memory, "SeenAt", seenAt);
                    Set(memory, "LastSeen", (Vector2)body.transform.position); Set(memory, "NextSense", 0f);
                    Set(memory, "Plan", Enum.Parse(Get(memory, "Plan").GetType(), "Search"));
                    GridPoint goal = new GridPoint(mook.collumn + 3, mook.row);
                    Set(memory, "PathGoal", goal); Set(memory, "Destination", 7); Set(memory, "Direction", -1);
                    PathAgent agent = ai.GetComponent<PathAgent>(); NavPath path = new NavPath();
                    if (agent != null) Set(agent, "currentPath", path);
                    ai.AddAction(EnemyActionType.Wait, 0.9f);
                    if (sample == "boundary") Check(Time.time - seenAt == seconds, name + " fixture is exactly on the floating point boundary");
                    int plans = (int)controller.GetField("Plans", hidden).GetValue(null);
                    object[] args = MemoryEntry(mook, 0); bool handled = InvokeMemoryEntry(mook, args);
                    bool expired = sample == "expired" || sample == "disabled" || sample == "dead" || sample == "missing";
                    if (!expired)
                    {
                        Check(ai.IsAlerted() && (int)args[2] == 0 && (int)Get(memory, "Player") == 0 &&
                            (Vector2)Get(memory, "LastSeen") == (Vector2)body.transform.position &&
                            (sample == "nan" ? float.IsNaN((float)Get(memory, "SeenAt")) : (float)Get(memory, "SeenAt") == seenAt),
                            name + " retains hidden snapshot for " + sample);
                        continue;
                    }
                    Check(handled && ai.mentalState == MentalState.Suspicious && (int)args[2] == -10 &&
                        (int)Get(memory, "Player") == -1 && Get(memory, "Plan").ToString() == "None", name + " expires through consumer for " + sample);
                    Check(ai.actionQueue.Count == 1 && ai.actionQueue[0].type == EnemyActionType.Wait && ai.actionQueue[0].duration == 0.3f,
                        name + " replaces old queue with native wait for " + sample);
                    Check((int)controller.GetField("Plans", hidden).GetValue(null) == plans + (flying ? 0 : 1) &&
                        (flying ? ReferenceEquals(Get(memory, "PathGoal"), goal) : Get(memory, "PathGoal") == null) &&
                        (agent == null || (flying ? ReferenceEquals(agent.CurrentPath, path) : agent.CurrentPath == null)) &&
                        (int)Get(memory, "Destination") == (flying ? 7 : 0) && (int)Get(memory, "Direction") == (flying ? -1 : 0),
                        name + " preserves distinct plan/path cleanup responsibility for " + sample);
                }
                body.health = 1; Call(controller, "Forget", ai); UnityEngine.Object.DestroyImmediate(mook.gameObject);
            }
            ScriptContext.Logger("PASS " + passed + " memory lifecycle assertions; six actual native consumers, temporary settings only.");
        }
        finally
        {
            for (int i = 0; i < 4; i++) HeroController.players[i] = original[i];
            AccessTools.Field(typeof(SortOfFollow), "minWorldPoint").SetValue(null, cameraMin);
            AccessTools.Field(typeof(SortOfFollow), "maxWorldPoint").SetValue(null, cameraMax);
            foreach (GameObject go in fixtures) if (go != null) UnityEngine.Object.DestroyImmediate(go);
            fixtures.Clear(); Call(controller, "Reset", false);
            settingsField.SetValue(null, originalSettings);
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled", hidden).SetValue(null, enabled);
        }
    }
    private static void CheckSharedSensing()
    {
        Player[] original=(Player[])HeroController.players.Clone();
        bool enabled=(bool)typeof(EnemyAIEnhancement.Plugin).GetField("Enabled",hidden).GetValue(null);
        object originalSettings=typeof(EnemyAIEnhancement.Plugin).GetField("Settings",hidden).GetValue(null);
        Vector3 cameraMin=(Vector3)AccessTools.Field(typeof(SortOfFollow),"minWorldPoint").GetValue(null);
        Vector3 cameraMax=(Vector3)AccessTools.Field(typeof(SortOfFollow),"maxWorldPoint").GetValue(null);
        EnemyAIEnhancement.Settings settings=new EnemyAIEnhancement.Settings();
        typeof(EnemyAIEnhancement.Settings).GetMethod("InitializeEnemies",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(settings,null);
        Vector3 site=Vector3.zero;
        for(float y=Map.Height*16f-120f;y>200f&&site==Vector3.zero;y-=80f)
            for(float x=320f;x<Map.Width*16f-320f;x+=200f)
                if(!Physics.CheckBox(new Vector3(x,y,0),new Vector3(260,80,3),Quaternion.identity,Map.groundLayer|Map.fragileLayer)){site=new Vector3(x,y,0);break;}
        if(site==Vector3.zero)throw new Exception("No clear shared sensing fixture space.");
        try
        {
            typeof(EnemyAIEnhancement.Plugin).GetField("Settings",hidden).SetValue(null,settings);
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled",hidden).SetValue(null,true);
            ScriptContext.Harmony.Patch(AccessTools.Method(targets,"Sight",new[]{typeof(Unit),typeof(float),typeof(float),typeof(int),typeof(float),typeof(float),typeof(int).MakeByRefType()}),null,new HarmonyMethod(typeof(TargetLifecycleRegression),"SightQueried"));
            ScriptContext.Harmony.Patch(AccessTools.Method(typeof(HeroController),"GetPlayerPosition",new[]{typeof(int)}),new HarmonyMethod(typeof(TargetLifecycleRegression),"PositionQueried"));
            ScriptContext.Harmony.Patch(AccessTools.Method(typeof(Map),"CanSeeNPCEnemyUnit",new[]{typeof(float),typeof(float),typeof(int),typeof(int),typeof(int),typeof(int),typeof(int).MakeByRefType(),typeof(float).MakeByRefType(),typeof(float).MakeByRefType()}),new HarmonyMethod(typeof(TargetLifecycleRegression),"NPCQueried"));
            for(int i=0;i<4;i++)HeroController.players[i]=null;
            GameObject slot=new GameObject("EnemyAI.SensingPlayer");fixtures.Add(slot);slot.SetActive(false);
            Player player=slot.AddComponent<Player>();player.enabled=false;player.playerNum=0;
            Mook body=MakeMook("ZMook",site+Vector3.right*128f);body.playerNum=0;player.character=body;HeroController.players[0]=player;
            AccessTools.Field(typeof(SortOfFollow),"minWorldPoint").SetValue(null,site-new Vector3(400,200,0));
            AccessTools.Field(typeof(SortOfFollow),"maxWorldPoint").SetValue(null,site+new Vector3(500,200,0));
            passed=0;
            System.Collections.IDictionary cache=(System.Collections.IDictionary)controller.GetField("memories",hidden).GetValue(null);
            foreach(string name in new[]{"ZMookDog","ZAlienXenomorph","ZMookUndead","ZAlienBrute"})
            {
                Mook source=MakeMook(name,site);
                if(source is AlienXenomorph)
                    foreach(string field in new[]{"forcedClimbingTime","forcedLeftClimbingTime","forcedRightClimbingTime","forcedUpClimbingTime","forceGoOverLedgeTime"})
                        Set(source.enemyAI,field,field=="forceGoOverLedgeTime"?0f:-1f);
                EnemyAIEnhancement.EnemyId id=(EnemyAIEnhancement.EnemyId)Call(assembly.GetType("EnemyAIEnhancement.EnemyCatalogue"),"Identify",source);
                System.Reflection.MethodInfo setFeature=typeof(EnemyAIEnhancement.Settings).GetMethod("Set",BindingFlags.Instance|BindingFlags.NonPublic);
                foreach(EnemyAIEnhancement.Enhancement feature in new[]{EnemyAIEnhancement.Enhancement.Attack,EnemyAIEnhancement.Enhancement.Pursuit,EnemyAIEnhancement.Enhancement.GrenadeAvoidance})
                    setFeature.Invoke(settings,new object[]{id,feature,false});
                source.enemyAI.SetMentalState(MentalState.Alerted);
                SenseNoMemory(source,body,cache);
                CheckSenseExpiry(source,body,cache);
                Call(controller,"Forget",source.enemyAI);UnityEngine.Object.DestroyImmediate(source.gameObject);
            }
            Villager villager=UnityEngine.Object.Instantiate(Prefab("Denizen1"),site+new Vector3(32,36,0),Quaternion.identity).GetComponent<Villager>();
            fixtures.Add(villager.gameObject);villager.enabled=false;Entry(villager,"Start");
            foreach(string name in new[]{"ZMookDog","ZAlienXenomorph","ZMookUndead","ZAlienBrute"})
            {
                Mook source=MakeMook(name,site);if(source is AlienXenomorph)
                    foreach(string field in new[]{"forcedClimbingTime","forcedLeftClimbingTime","forcedRightClimbingTime","forcedUpClimbingTime","forceGoOverLedgeTime"})Set(source.enemyAI,field,field=="forceGoOverLedgeTime"?0f:-1f);
                source.enemyAI.SetMentalState(MentalState.Alerted);
                int seen=0;object[] args={source.enemyAI,source,seen,true};
                bool handled=(bool)controller.GetMethod(source is MookDog&&!(source is AlienXenomorph)&&!(source is AlienBrute)?"DogTick":source is AlienXenomorph?"XenomorphTick":source is UndeadTrooper?"UndeadTick":"NewMeleeTick",hidden).Invoke(null,args);
                if(source is AlienXenomorph)
                    Check(!handled&&cache.Contains(source.enemyAI)&&(int)Get(cache[source.enemyAI],"Player")==0,"Xenomorph keeps its native 16px NPC vertical range while the player remains visible");
                else
                    Check(!handled&&!cache.Contains(source.enemyAI),source.GetType().Name+" keeps sightRangeY NPC selection ahead of visible-player commit");
                // The same native NPC query must keep the player when both candidates are equally distant.
                villager.SetPosition(new Vector3(source.X+96,source.Y,0));body.SetPosition(new Vector3(source.X+96,source.Y,0));
                source.enemyAI.actionQueue.Clear();Call(controller,"Forget",source.enemyAI);
                TickSense(source.enemyAI,source,true);
                Check(cache.Contains(source.enemyAI)&&(int)Get(cache[source.enemyAI],"Player")==0,source.GetType().Name+" equal-distance NPC does not replace player sight");
                villager.SetPosition(site+new Vector3(32,36,0));body.SetPosition(site+Vector3.right*96);
                Call(controller,"Forget",source.enemyAI);UnityEngine.Object.DestroyImmediate(source.gameObject);
            }
            UnityEngine.Object.DestroyImmediate(villager.gameObject);
            CheckRetreatCommit(body,settings);
            ScriptContext.Logger("PASS "+passed+" shared sensing assertions across four real consumer prefabs; controlled offline NPC geometry.");
        }
        finally
        {
            sensingActor=null;ScriptContext.Harmony.UnpatchAll(ScriptContext.Harmony.Id);
            for(int i=0;i<4;i++)HeroController.players[i]=original[i];
            AccessTools.Field(typeof(SortOfFollow),"minWorldPoint").SetValue(null,cameraMin);
            AccessTools.Field(typeof(SortOfFollow),"maxWorldPoint").SetValue(null,cameraMax);
            foreach(GameObject go in fixtures)if(go!=null)UnityEngine.Object.DestroyImmediate(go);fixtures.Clear();
            Call(controller,"Reset",false);
            typeof(EnemyAIEnhancement.Plugin).GetField("Settings",hidden).SetValue(null,originalSettings);
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled",hidden).SetValue(null,enabled);
        }
    }
    private static void SenseNoMemory(Mook source,Mook body,System.Collections.IDictionary cache)
    {
        PolymorphicAI ai=source.enemyAI;
        body.health=0;
        Check(!TickSense(ai,source,true)&&!cache.Contains(ai),source.GetType().Name+" does not create memory without a visible target");
        string npc="NPC:"+(source is AlienXenomorph?16:ai.sightRangeY);
        Check(string.Join(",",sensingCalls.ToArray())=="Sight,"+npc,source.GetType().Name+" invisible sensing queries player before native NPC exactly once");
        body.health=1;body.SetPosition(new Vector3(source.X+128,source.Y,0));
        Check(!TickSense(ai,source,true)&&cache.Contains(ai),source.GetType().Name+" actual Tick acquires visible target and point");
        Check(string.Join(",",sensingCalls.ToArray())=="Sight,Position,"+npc,source.GetType().Name+" visible sensing queries sight, player point, then native NPC once");
        object memory=cache[ai];Check((int)Get(memory,"Player")==0&&(Vector2)Get(memory,"LastSeen")== (Vector2)body.transform.position,source.GetType().Name+" commits the acquired player observation");
        float next=(float)Get(memory,"NextSense");
        Set(memory,"SeenAt",Time.time-0.2f);Vector2 known=(Vector2)Get(memory,"LastSeen");body.SetPosition(new Vector3(source.X+96,source.Y,0));
        Check(!TickSense(ai,source,false)&&(Vector2)Get(memory,"LastSeen")==known&&(float)Get(memory,"NextSense")==next,source.GetType().Name+" actual Tick respects sensing throttle");
        Check(sensingCalls.Count==0,source.GetType().Name+" throttle avoids both player and NPC queries");
        Check(!TickSense(ai,source,true)&&(Vector2)Get(memory,"LastSeen")== (Vector2)body.transform.position,source.GetType().Name+" force bypasses sensing throttle and refreshes sight");
    }
    private static bool TickSense(PolymorphicAI ai,Mook source,bool force)
    {
        object[] args={ai,source,0,force};
        string method=source is MookDog&&!(source is AlienXenomorph)&&!(source is AlienBrute)?"DogTick":source is AlienXenomorph?"XenomorphTick":source is UndeadTrooper?"UndeadTick":"NewMeleeTick";
        sensingCalls.Clear();sensingActor=source;
        try{return (bool)controller.GetMethod(method,hidden).Invoke(null,args);}
        finally{sensingActor=null;}
    }
    public static void SightQueried(Unit __0){if(ReferenceEquals(__0,sensingActor))sensingCalls.Add("Sight");}
    public static void PositionQueried(){if(sensingActor!=null&&sensingCalls.Count>0&&sensingCalls.Last()=="Sight")sensingCalls.Add("Position");}
    public static void NPCQueried(int __4){if(sensingActor!=null)sensingCalls.Add("NPC:"+__4);}

    private static void CheckRetreatCommit(Mook body,EnemyAIEnhancement.Settings settings)
    {
        Vector3 site=Vector3.zero;
        for(int row=2;row<Map.Height-4&&site==Vector3.zero;row++)for(int col=12;col<Map.Width-12;col++)
        {
            bool flat=true;for(int x=col-8;x<=col+8;x++)for(int y=row-1;y<=row+3;y++)if(y==row-1?!Map.IsBlockSolid(x,y):Map.IsBlockSolid(x,y))flat=false;
            if(flat){site=new Vector3(col*16,row*16-8,0);break;}
        }
        if(site==Vector3.zero)throw new Exception("No native supported retreat fixture; stop sample.");
        Grenade grenade=null;
        try
        {
            grenade=UnityEngine.Object.Instantiate(Resources.FindObjectsOfTypeAll<Grenade>().First(g=>g.GetType()==typeof(Grenade)),site+new Vector3(16,4,0),Quaternion.identity);
            grenade.enabled=true;grenade.X=site.x+16;grenade.Y=site.y+4;grenade.xI=grenade.yI=0;grenade.damage=5;grenade.range=32;grenade.life=0.5f;grenade.playerNum=0;
            if(!Map.grenades.Contains(grenade))Map.RegisterGrenade(grenade);
            body.SetPosition(site+Vector3.right*96);
            foreach(string name in new[]{"ZMookDog","ZAlienXenomorph","ZMookUndead"})
            {
                Mook source=MakeMook(name,site);PolymorphicAI ai=source.enemyAI;
                if(source is AlienXenomorph)foreach(string field in new[]{"forcedClimbingTime","forcedLeftClimbingTime","forcedRightClimbingTime","forcedUpClimbingTime","forceGoOverLedgeTime"})Set(ai,field,field=="forceGoOverLedgeTime"?0f:-1f);
                EnemyAIEnhancement.EnemyId id=(EnemyAIEnhancement.EnemyId)Call(assembly.GetType("EnemyAIEnhancement.EnemyCatalogue"),"Identify",source);
                typeof(EnemyAIEnhancement.Settings).GetMethod("Set",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(settings,new object[]{id,EnemyAIEnhancement.Enhancement.GrenadeAvoidance,true});
                ai.enabled=true;ai.SetMentalState(MentalState.Alerted);Physics.SyncTransforms();
                object memory=Call(controller,"GetMemory",ai,source);Set(memory,"Player",2);Set(memory,"SeenAt",Time.time-1f);float previous=(float)Get(memory,"SeenAt");
                object[] args={ai,source,-10,true};string method=source is AlienXenomorph?"XenomorphTick":source is UndeadTrooper?"UndeadTick":"DogTick";
                bool handled=(bool)controller.GetMethod(method,hidden).Invoke(null,args);
                Check(handled&&Get(memory,"Plan").ToString()=="Retreat"&&ai.actionQueue.Any(a=>a.type==EnemyActionType.Move),name+" actual grenade produces supported retreat");
                Check((int)args[2]==-10&&(int)Get(memory,"Player")==2&&(float)Get(memory,"SeenAt")==previous,name+" retreat precedes seen-player and observation commit");
                Call(controller,"Forget",ai);UnityEngine.Object.DestroyImmediate(source.gameObject);
            }
        }
        finally{if(grenade!=null){Map.RemoveGrenade(grenade);UnityEngine.Object.DestroyImmediate(grenade.gameObject);}}
    }
    private static void CheckSenseExpiry(Mook source,Mook body,IDictionary cache)
    {
        PolymorphicAI ai=source.enemyAI;object memory=cache[ai];float seconds=(float)Call(controller,"MemorySeconds",source);
        GameObject wall=Box(new Vector3(source.X+48,source.Y+32,0),new Vector3(8,96,8));Physics.SyncTransforms();
        try
        {
            Check(Sight(source,0)==-10,source.GetType().Name+" expiry fixture has actual occlusion");
            foreach(string sample in new[]{"boundary","expired","dead","missing","nan","destroyed"})
            {
                ai.actionQueue.Clear();ai.SetMentalState(MentalState.Alerted);body.health=sample=="dead"?0:1;
                HeroController.players[0].character=sample=="missing"?null:body;
                if(sample=="destroyed")
                {
                    Mook removed=MakeMook("ZMook",body.transform.position);HeroController.players[0].character=removed;
                    UnityEngine.Object.DestroyImmediate(removed.gameObject);
                }
                float seen=sample=="nan"?float.NaN:Time.time-(sample=="boundary"?seconds:sample=="expired"?seconds+1:0.1f);
                Set(memory,"Player",0);Set(memory,"SeenAt",seen);Set(memory,"NextSense",0f);
                Set(memory,"Plan",Enum.Parse(Get(memory,"Plan").GetType(),"Search"));
                if(sample=="boundary")Check(Time.time-seen==seconds,source.GetType().Name+" exact expiry fixture");
                TickSense(ai,source,true);
                bool expires=sample!="boundary"&&(sample!="nan"||!(source is AlienBrute));
                Check(expires?(int)Get(memory,"Player")==-1&&ai.mentalState==MentalState.Suspicious:
                    (int)Get(memory,"Player")==0&&ai.IsAlerted(),source.GetType().Name+" preserves consumer expiry rule for "+sample);
            }
        }
        finally
        {
            body.health=1;HeroController.players[0].character=body;UnityEngine.Object.DestroyImmediate(wall);
            ai.actionQueue.Clear();ai.SetMentalState(MentalState.Alerted);
        }
    }

    private static void CheckSharedCooldowns()
    {
        bool enabled=(bool)typeof(EnemyAIEnhancement.Plugin).GetField("Enabled",hidden).GetValue(null);
        object savedSettings=typeof(EnemyAIEnhancement.Plugin).GetField("Settings",hidden).GetValue(null);
        EnemyAIEnhancement.Settings settings=new EnemyAIEnhancement.Settings();
        typeof(EnemyAIEnhancement.Settings).GetMethod("InitializeEnemies",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(settings,null);
        TestVanDammeAnim hero=HeroController.players[0].character;Vector3 heroPosition=hero.transform.position;
        Vector3 site=new Vector3(640,Map.Height*16f-180,0);passed=0;
        try
        {
            typeof(EnemyAIEnhancement.Plugin).GetField("Settings",hidden).SetValue(null,settings);
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled",hidden).SetValue(null,true);
            foreach(string name in new[]{"ZMookDog","ZAlienXenomorph"})
            {
                Mook source=MakeMook(name,site);PolymorphicAI ai=source.enemyAI;
                ai.SetMentalState(MentalState.Alerted);Set(ai,"holdFireTime",0f);
                if(source is AlienXenomorph)
                    foreach(string field in new[]{"forcedClimbingTime","forcedLeftClimbingTime","forcedRightClimbingTime","forcedUpClimbingTime","forceGoOverLedgeTime"})Set(ai,field,field=="forceGoOverLedgeTime"?0f:-1f);
                IDictionary family=(IDictionary)controller.GetField(source is AlienXenomorph?"xenoCooldowns":"dogCooldowns",hidden).GetValue(null);
                IDictionary ground=(IDictionary)controller.GetField("groundCooldowns",hidden).GetValue(null);
                object memory=Call(controller,"GetMemory",ai,source);Set(memory,"Plan",Enum.Parse(Get(memory,"Plan").GetType(),"Attack"));
                ai.AddAction(EnemyActionType.Wait,0.1f);ActionObject before=ai.actionQueue.Last();
                ai.AddAction(EnemyActionType.Fire,0.2f);ai.AddAction(EnemyActionType.Wait,0.3f);ActionObject first=ai.actionQueue.Last();
                ai.AddAction(EnemyActionType.Wait,0.4f);ActionObject last=ai.actionQueue.Last();
                Check(TickSense(ai,source,true)&&ReferenceEquals(family[ai],last),name+" Tick caches last Wait after first Fire");
                source.blindTime=1f;
                Check(!TickSense(ai,source,true)&&ai.actionQueue.Contains(last),name+" native blindness precedes commitment and preserves queue");source.blindTime=0f;
                ai.AddAction(EnemyActionType.Wait,0.5f);ActionObject groundWait=ai.actionQueue.Last();
                ai.enabled=true;Call(controller,"ReactToPlayer",ai,source,0);
                Check(ReferenceEquals(ground[ai],groundWait)&&ReferenceEquals(family[ai],last),name+" ReactToPlayer allows different ground and family slots to coexist");
                ai.actionQueue.RemoveAll(a=>!ReferenceEquals(a,last));
                Call(controller,"Reset",true);
                Check(ai.actionQueue.Count==1&&ReferenceEquals(ai.actionQueue[0],last),name+" Reset preserves committed recovery object");
                if(source is AlienXenomorph)
                { ai.Land();Check(ai.actionQueue.Count==1&&ReferenceEquals(ai.actionQueue[0],last),name+" actual Land preserves committed Wait"); }
                ai.actionQueue.Clear();ai.AddAction(EnemyActionType.Wait,0.7f);
                TickSense(ai,source,true);
                Check(!family.Contains(ai),name+" Tick deletes stale cached Wait");
                Call(controller,"Forget",ai);ai.actionQueue.Clear();ai.SetMentalState(MentalState.Alerted);
                ai.AddAction(EnemyActionType.Wait,0.1f);before=ai.actionQueue.Last();ai.AddAction(EnemyActionType.Fire,0.1f);
                Check(TickSense(ai,source,true)&&!family.Contains(ai),name+" Fire without following Wait remains committed without caching earlier Wait");
                ai.actionQueue.RemoveAll(a=>!ReferenceEquals(a,before));
                Check(!TickSense(ai,source,true),name+" earlier Wait alone does not commit attack");
                ai.actionQueue.Clear();Set(ai,"holdFireTime",0.1f);
                Check(TickSense(ai,source,true),name+" native hold-fire fallback remains committed");Set(ai,"holdFireTime",0f);
                ai.AddAction(EnemyActionType.UseSpecial,0.1f);ai.AddAction(EnemyActionType.Wait,0.2f);
                Check(!TickSense(ai,source,true)&&!family.Contains(ai),name+" special phase does not create Fire cooldown");
                ai.actionQueue.Clear();ai.AddAction(EnemyActionType.Fire,0.1f);ai.AddAction(EnemyActionType.Wait,0.2f);
                TickSense(ai,source,true);Call(controller,"Forget",ai);
                Check(!family.Contains(ai)&&!ground.Contains(ai)&&ai.actionQueue.Count==2,name+" Forget removes independent slots without altering native queue");
                Call(controller,"GetMemory",ai,source);TickSense(ai,source,true);
                controller.GetField("mapUnits",hidden).SetValue(null,new List<Unit>());Call(controller,"GetMemory",ai,source);
                Check(!family.Contains(ai)&&!ground.Contains(ai),name+" map identity change clears cooldown slots");
                Call(controller,"Forget",ai);UnityEngine.Object.DestroyImmediate(source.gameObject);
            }
            Mook face=MakeMook("ZAlienFaceHugger",site);PolymorphicAI faceAI=face.enemyAI;
            Set(faceAI,"lastForcedAttackTime",Time.time-4f);Set(faceAI,"holdFireTime",0f);
            faceAI.AddAction(EnemyActionType.UseSpecial,0.1f);faceAI.AddAction(EnemyActionType.Wait,0.2f);ActionObject recovery=faceAI.actionQueue.Last();
            faceAI.AddAction(EnemyActionType.Wait,0.3f);ActionObject later=faceAI.actionQueue.Last();
            Check((bool)Call(controller,"FacehuggerCommitted",faceAI,face),"Facehugger accepts UseSpecial commitment");
            faceAI.actionQueue.RemoveAll(a=>ReferenceEquals(a,recovery)||a.type==EnemyActionType.UseSpecial);
            Check(!(bool)Call(controller,"FacehuggerCommitted",faceAI,face),"Facehugger caches first following Wait and discards stale cache despite later Wait");
            Call(controller,"Forget",faceAI);UnityEngine.Object.DestroyImmediate(face.gameObject);
            Mook undead=MakeMook("ZMookUndead",site);PolymorphicAI undeadAI=undead.enemyAI;undeadAI.enabled=true;undeadAI.SetMentalState(MentalState.Alerted);
            hero.SetPosition(site+Vector3.right*64);Physics.SyncTransforms();
            IDictionary undeadCache=(IDictionary)controller.GetField("undeadCooldowns",hidden).GetValue(null);
            Check(TickSense(undeadAI,undead,true)&&undeadCache.Contains(undeadAI),"ordinary Undead Tick commits native Fire and recovery Wait");
            ActionObject undeadWait=(ActionObject)undeadCache[undeadAI];undeadAI.actionQueue.RemoveAll(a=>!ReferenceEquals(a,undeadWait));
            Check(TickSense(undeadAI,undead,true)&&undeadAI.actionQueue.Contains(undeadWait),"ordinary Undead retains its cached Wait without rescanning");
            undeadAI.actionQueue.Clear();undeadAI.AddAction(EnemyActionType.Fire,0.1f);
            Check(!TickSense(undeadAI,undead,true)&&!undeadCache.Contains(undeadAI),"ordinary Undead removes stale Wait while leaving native Fire untracked");
            Call(controller,"Forget",undeadAI);UnityEngine.Object.DestroyImmediate(undead.gameObject);
            Mook suicide=MakeMook("ZMookUndeadSuicide",site);PolymorphicAI suicideAI=suicide.enemyAI;suicideAI.enabled=true;Set(suicideAI,"hasLitFuse",true);
            undeadCache[suicideAI]=undeadWait;
            Check((bool)Call(controller,"UndeadCommitted",suicideAI)&&undeadCache.Contains(suicideAI),"UndeadSuicide lit fuse short-circuits cached-Wait invalidation");
            Call(controller,"Forget",suicideAI);UnityEngine.Object.DestroyImmediate(suicide.gameObject);
            Mook brute=MakeMook("ZAlienBrute",site);PolymorphicAI bruteAI=brute.enemyAI;
            IDictionary dogCache=(IDictionary)controller.GetField("dogCooldowns",hidden).GetValue(null);dogCache[bruteAI]=undeadWait;
            Check(!(bool)Call(controller,"BruteCommitted",bruteAI)&&dogCache.Contains(bruteAI),"Brute retains its separate stale-cache behavior");
            Call(controller,"Forget",bruteAI);UnityEngine.Object.DestroyImmediate(brute.gameObject);
            ScriptContext.Logger("PASS "+passed+" cooldown assertions; real Tick/ReactToPlayer/Reset/Land plus bounded cache lifecycle checks.");
        }
        finally
        {
            foreach(GameObject go in fixtures)if(go!=null)UnityEngine.Object.DestroyImmediate(go);fixtures.Clear();Call(controller,"Reset",false);
            hero.SetPosition(heroPosition);typeof(EnemyAIEnhancement.Plugin).GetField("Settings",hidden).SetValue(null,savedSettings);
            typeof(EnemyAIEnhancement.Plugin).GetField("Enabled",hidden).SetValue(null,enabled);
        }
    }
    private static object[] MemoryEntry(Mook mook, int player)
    {
        if (mook is HellLostSoul) return new object[] { mook.enemyAI, mook, player, 0f, false, false, false, false };
        if (mook is AlienMosquito) return new object[] { mook.enemyAI, mook, player, 0f, 100f, false, false, false, false };
        return new object[] { mook.enemyAI, mook, player, true };
    }
    private static bool InvokeMemoryEntry(Mook mook, object[] args)
    { return (bool)Call(controller, mook is HellLostSoul ? "LostSoulInput" : mook is AlienMosquito ? "MosquitoInput" : "Tick", args); }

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
        string type = kind == "CannonTank" || kind == "MookTruck" ? "VehicleController" : kind == "CR666" ? "BossController" : "WormController";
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
