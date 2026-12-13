// #name Kopter Regression
// #description Focused offline native-prefab checks. Restores settings, hero and fixtures.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Networking;
using UnityEngine;
using EnemyAIEnhancement;
using Settings = EnemyAIEnhancement.Settings;
using Plugin = EnemyAIEnhancement.Plugin;

public static class KopterTacticsRegression
{
    private static Type boss = typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.BossController");
    private static Type control = typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.KopterController");
    private static readonly List<GameObject> fixtures = new List<GameObject>();
    private static int passed;
    private static Mookopter body;
    private static MookopterPolyAI ai;
    private static TestVanDammeAnim hero;
    private static Settings settings;
    private static Vector3 site;
    private static string naturalResult = "not started";
    private static Vector3 savedPosition;
    private static Vector3 savedScale;
    private static int savedHealth;
    private static int savedSpecialAmmo;
    private static bool savedEnabled;
    private static bool naturalActive;
    private static bool naturalPlatform;
    private static bool naturalChase;
    private static bool naturalAttack;
    private static bool naturalLoop;
    private static bool naturalEvasion, naturalRider, naturalBurt;
    private static bool naturalHeroRider, savedInvulnerable;
    private static float savedInvulnerableTime;
    private static bool naturalStuck;
    private static HashSet<Grenade> naturalGrenades;
    private static Harmony shotProbe;
    private static int nativeShots, nativeEvasiveShots;
    private static bool naturalBurst;
    private static Settings naturalSavedSettings;
    private static readonly List<float> nativeShotTimes=new List<float>();
    private static TestVanDammeAnim priorHero;
    private static bool riderCrushed;
    private static string riderDamage;
    private static HashSet<Projectile> naturalProjectiles;
    public static void Main()
    {
        string mode=ScriptContext.GetArg("mode","regression");
        if(mode=="join") { HeroController.RequestJoinGame(0,PID.MyID,"Local"); ScriptContext.Logger("Requested local player through native join"); return; }
        if(mode=="status")
        {
            ScriptContext.Logger(naturalResult);
            BroGummer activeBurt=hero as BroGummer;
            if(activeBurt!=null)
            {
                RobrocopTargetingSystem targetSystem=(RobrocopTargetingSystem)AccessTools.Field(typeof(BroGummer),"targetSystem").GetValue(activeBurt);
                Unit candidate=targetSystem==null?null:Map.GetNextClosestUnit(0,targetSystem.TravelDirection,10f,10f,targetSystem.X,targetSystem.Y,new List<Unit>());
                ScriptContext.Logger("Burt input targeting="+activeBurt.usingTargetingSystem+" targetCount="+(activeBurt.targettedUnits==null?-1:activeBurt.targettedUnits.Count)+" ammo="+activeBurt.SpecialAmmo+" x="+activeBurt.X+" y="+activeBurt.Y+" timer="+activeBurt.targetingTime+" targetSystem="+(targetSystem==null?"null":targetSystem.transform.position+" "+targetSystem.TravelDirection+" enabled="+targetSystem.enabled+" mine="+targetSystem.IsMine+" owner="+targetSystem.ownerRef+" start="+targetSystem.startPos)+" scan="+(candidate==null?"null":candidate.GetType().Name+" "+candidate.transform.position)+" aircraft="+(body==null?"null":body.playerNum+"/"+body.health+" map="+(Map.units!=null&&Map.units.Contains(body))+" at="+body.transform.position)+" units="+(Map.units==null?-1:Map.units.Count));
            }
            return;
        }
        if(mode=="cleanup"){CleanupNatural();ScriptContext.Logger("Cleaned Kopter test fixtures and restored player state");return;}
        if((mode=="stuck" || mode=="stuck-natural") && (!Connect.IsOffline || !HeroController.PlayerIsAlive(0) ||
            !HeroController.players[0].character.enabled || HeroController.players[0].character.isOnHelicopter))
            throw new Exception("Offline fixture with a released, enabled living hero required");
        if(mode=="burst-natural"){naturalBurst=true;Natural();return;}
        if(mode=="natural" || mode=="platform-natural" || mode=="chase-natural" || mode=="attack-natural" || mode=="loop-natural" || mode=="evasion-natural" || mode=="rider-natural" || mode=="rider-hero" || mode=="stuck-natural" || mode=="burt-natural") { naturalStuck=mode=="stuck-natural"; naturalHeroRider=mode=="rider-hero"; naturalRider=mode=="rider-natural" || naturalHeroRider; naturalEvasion=mode=="evasion-natural"; naturalBurt=mode=="burt-natural"; naturalLoop=mode=="loop-natural"; naturalPlatform=mode=="platform-natural"; naturalChase=mode=="chase-natural"; naturalAttack=mode=="attack-natural" || naturalEvasion; Natural(); return; }
        if(mode=="fixture")
        {
            if(!Connect.IsOffline)throw new Exception("Offline fixture required");
            MapData map=new MapData(120,60); map.theme=LevelTheme.City; map.heroSpawnMode=HeroSpawnMode.Helicopter; map.forcedBro=HeroType.Rambro;
            map.onlyTriggersCanWinLevel=true; map.spawnAmmoCrates=false;
            map.regualrMookSpawnProbability=map.bigMookSpawnProbability=map.suicideMookSpawnProbability=map.riotShieldMookSpawnProbability=0;
            for(int x=0;x<120;x++)for(int y=0;y<8;y++)map.foregroundBlocks[x,y]=TerrainType.Steel;
            map.DoodadList.Add(new DoodadInfo(new GridPoint(24,8),DoodadType.SpawnPoint,0));
            Campaign campaign=new Campaign(); campaign.name="EAI_KopterFixture"; campaign.levels=new[]{map};
            campaign.header.name=campaign.name; campaign.header.gameMode=GameMode.Campaign; campaign.header.length=1;
            LevelSelectionController.currentCampaign=campaign; LevelSelectionController.campaignToLoad=campaign.name;
            LevelSelectionController.loadCustomCampaign=true; LevelSelectionController.loadPublishedCampaign=false; LevelSelectionController.isOnlineCampaign=false;
            GameState.Instance.loadMode=MapLoadMode.Campaign; GameState.Instance.gameMode=GameMode.Campaign; GameState.Instance.levelNumber=0; GameState.Instance.sceneToLoad="Test Evan2";
            GameModeController.LoadNextScene(GameState.Instance); ScriptContext.Logger("Loading empty in-memory Kopter fixture; no map file written"); return;
        }
        if (!Connect.IsOffline || !HeroController.PlayerIsAlive(0)) throw new Exception("Offline living hero required");
        passed = 0; hero = HeroController.players[0].character;
        settings = (Settings)GetStatic(typeof(Plugin), "Settings");
        Settings saved = settings;
        Vector3 original = hero.transform.position; int health = hero.health; bool enabled = hero.enabled, firing = hero.fire, special = hero.special, invulnerable = hero.invulnerable;
        Vector3 scale = hero.transform.localScale;
        Projectile remoteProjectile=hero.remoteProjectile;
        Vector3 cameraPosition=Camera.main.transform.position;
        float speed = Time.timeScale;
        HashSet<Projectile> prior = new HashSet<Projectile>(UnityEngine.Object.FindObjectsOfType<Projectile>());
        try
        {
            settings = new Settings(); SetStatic(typeof(Plugin), "Settings", settings); Entry(settings, "InitializeEnemies");
            Time.timeScale = 0f; hero.enabled = false; hero.health = 500; hero.fire = hero.special = false;
            site = new Vector3(640, Map.Height * 16f - 256f, 0f);
            Type units = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("RocketLib.Utils.UnitTypes")).First(t => t != null);
            Unit prefab = (Unit)units.GetMethod("GetUnitPrefab").Invoke(null, new object[] { Enum.Parse(units.Assembly.GetType("RocketLib.Utils.UnitType"), "Terrorkopter"), -1, false });
            body = (Mookopter)UnityEngine.Object.Instantiate(prefab, site, Quaternion.identity); fixtures.Add(body.gameObject);
            foreach (MonoBehaviour component in body.GetComponentsInChildren<MonoBehaviour>(true)) component.enabled = false;
            Owners(PID.MyID); Entry(body, "Start"); Entry(body.weapon, "Start");
            foreach (Rotors rotor in body.GetComponentsInChildren<Rotors>(true))
            { rotor.gameObject.SetActive(true); rotor.GetComponent<BoxCollider>().enabled=true; }
            body.enabled = true; body.health = body.maxHealth = 500; body.actionState = ActionState.Idle;
            ai = body.GetComponent<MookopterPolyAI>(); ai.enabled = true; ai.mentalState = MentalState.Alerted; Set(ai, "firstFrame", false);
            Place(site); Set(body, "groundHeight", -200f); body.facingDirection = 1; body.transform.localScale = new Vector3(-1, 1, 1); Set(body, "turnFrame", 0);
            hero.SetPosition(site + new Vector3(152, -12, 0)); Physics.SyncTransforms();
            Call(boss,"Reset"); object memory = Sense();
            if(mode=="cooldown") { CooldownChecks(memory); return; }
            if(mode=="corner") { CornerChecks(); return; }
            if(mode=="platform") { PlatformChecks(); return; }
            if(mode=="chase") { ChaseChecks(); return; }
            if(mode=="attack") { AttackChecks(memory); return; }
            if(mode=="tactics") { TacticsChecks(); return; }
            if(mode=="followups") { FollowupChecks(); return; }
            if(mode=="focus") { FocusChecks(); return; }
            if(mode=="rotor") { RotorChecks(); return; }
            if(mode=="remote-rocket") { RemoteRocketChecks(); return; }
            if(mode=="robocop") { RobocopChecks(); return; }
            if(mode=="warmup") { WarmupChecks(); return; }
            if(mode=="stuck") { StuckChecks(); return; }
            if(mode=="narrow") { NarrowChecks(); return; }
            Check(memory != null && (bool)Get(memory, "Visible"), "actual prefab sees player");
            Call(control, "Update", body, memory);
            Check(Plan() != null, "owner creates adaptive plan");
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
            body.facingDirection=-1; body.transform.localScale=Vector3.one; Set(body,"turnFrame",0); body.actionState=ActionState.Idle;
            Replan(memory); bool[] input=Input();
            Check(input[1] && !input[9], "turn toward player is not accidentally marked as retreat strafing");
            Entry(body,"RunAI"); Entry(body,"RunInput");
            Check(body.facingDirection==1, "native RunInput actually turns toward player on the other side");
            body.transform.localScale=new Vector3(-1,1,1); Set(body,"turnFrame",0); body.actionState=ActionState.Idle;
            object move=Plan(); Set(move,"Goal",site+Vector3.left*32f); Set(move,"Facing",1); Set(move,"NextPlan",Time.time+10f);
            input=Input(); Check(input[0] && input[9], "retreat keeps gun facing the player");
            Set(body,"kopterTargetX",site.x+100f); Entry(body,"RunAI"); Entry(body,"RunInput");
            Check((float)Get(body,"kopterTargetX")<site.x, "native movement drops an obsolete opposite spring target");
            Place(site); body.xI=body.yI=0f; hero.SetPosition(site+new Vector3(600,-12,0));
            Set(memory,"NextSense",0f); Replan(Sense()); Set(Plan(),"NextFlank",Time.time+100f);
            for(int tick=0;tick<300;tick++) Tick();
            ScriptContext.Logger("pursuit actual="+body.transform.position+" target="+hero.transform.position+" goal="+Get(Plan(),"Goal")+" velocity="+body.xI+","+body.yI+" facing="+body.facingDirection+" state="+body.actionState+" spring="+Get(body,"kopterTargetX")+","+Get(body,"kopterTargetY"));
            Check(body.X>site.x+320f && Mathf.Abs(hero.X-body.X)<260f, "native movement follows over twenty tiles beyond spawn");
            Place(site); body.xI=body.yI=0f; hero.SetPosition(site+new Vector3(152,-12,0));
            Call(control,"Forget",body); memory=Sense(); Replan(memory); Set(Plan(),"NextFlank",0f); Replan(memory);
            Check((bool)Get(Plan(),"Flanking") && (int)Get(Plan(),"Side")==1, "selects a clear pass to the opposite side");
            for(int tick=0;tick<360;tick++) Tick();
            ScriptContext.Logger("flank actual="+body.transform.position+" target="+hero.transform.position+" goal="+Get(Plan(),"Goal")+" stage="+Get(Plan(),"FlankStage"));
            Check(body.X>hero.X+80f, "native movement completes a side change instead of staying beside spawn");
            Place(site); body.xI=body.yI=0f; Call(control,"Forget",body); hero.SetPosition(site+new Vector3(500,-12,0));
            memory=Sense(); Replan(memory);
            GameObject wall=new GameObject("KopterRegression.RouteWall"); fixtures.Add(wall); wall.layer=LayerMask.NameToLayer("Ground");
            wall.transform.position=site+new Vector3(96,-200,0); wall.AddComponent<BoxCollider>().size=new Vector3(20,640,6); Physics.SyncTransforms();
            float peak=body.Y;
            for(int tick=0;tick<480;tick++){ Tick(); peak=Mathf.Max(peak,body.Y); }
            ScriptContext.Logger("wall actual="+body.transform.position+" peak="+peak+" goal="+Get(Plan(),"Goal"));
            Check(peak>site.y+120f && body.X>site.x+220f, "native movement climbs and crosses a wall that defeats local short steps");
            Check(Mathf.Abs(body.Y-site.y)<48f, "wall detour returns to attack height instead of remaining above player");
            wall.SetActive(false); Physics.SyncTransforms(); Place(site); body.xI=body.yI=0f;
            hero.SetPosition(site+new Vector3(100,-12,0)); memory=Sense();
            GameObject roof=new GameObject("KopterRegression.Roof"); fixtures.Add(roof); roof.layer=LayerMask.NameToLayer("Ground");
            roof.transform.position=site+new Vector3(96,-96,0); roof.AddComponent<BoxCollider>().size=new Vector3(256,20,6);
            hero.SetPosition(site+new Vector3(100,-200,0)); Physics.SyncTransforms();
            Set(memory,"SeenAt",Time.time-100f); memory=Sense();
            Check(!(bool)Get(memory,"Visible") && (int)Get(memory,"Player")==0 && (Vector3)Get(memory,"Position")==new Vector3(hero.X,hero.Y,0),
                "discovered hidden moving player stays tracked beyond memory expiry");
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Memory,false); memory=Sense();
            Check((int)Get(memory,"Player")==0, "persistent pursuit does not depend on finite memory switch");
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Memory,true);
            Call(control,"Forget",body); Replan(memory);
            for(int tick=0;tick<480;tick++)Tick();
            ScriptContext.Logger("roof descent actual="+body.transform.position+" hero="+hero.transform.position);
            Check(body.Y<site.y-140f && Mathf.Abs(body.X-hero.X)<260f, "native movement routes sideways around roof and descends back into attack range");
            roof.SetActive(false); Physics.SyncTransforms(); Place(site); body.xI=body.yI=0f; hero.SetPosition(site+new Vector3(152,-12,0)); memory=Sense();
            DisableWhenOffCamera culling=body.GetComponent<DisableWhenOffCamera>();
            culling.Disable(); Check(!body.enabled && !ai.enabled, "native camera culling reproduces stalled aircraft");
            Entry(culling,"Update"); Check(body.enabled && ai.enabled && !culling.DidDisable, "locked pursuit wakes camera-disabled movement and AI");
            Place(site+new Vector3(0,180,0)); Entry(culling,"Update");
            Check(body.enabled && ai.enabled, "locked aircraft remains active outside player camera");
            Place(site); Call(boss,"Reset"); memory=Sense();
            Call(control,"Forget",body); Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,true);
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,true); memory=Sense(); Replan(memory);

            hero.SetPosition(site + new Vector3(500, -12, 0)); Set(memory, "NextSense", 0f); memory = Call(boss, "Observe", body);
            Check((bool)Get(memory, "Visible") && ((Vector3)Get(memory, "Position")).x == hero.X, "tracked visible player beyond initial sight is refreshed");
            Set(memory, "HasCommit", false); Replan(memory);
            Check(((Vector3)Get(Plan(), "Goal")).x > body.X, "forced pursuit leaves native patrol toward distant player");
            Entry(settings, "Set", EnemyId.Terrorkopter, Enhancement.Pursuit, false); Set(memory, "NextSense", 0f);
            memory = Call(boss, "Observe", body);
            Check(!(bool)Get(memory, "Visible"), "pursuit off restores initial detection distance");
            Entry(settings, "Set", EnemyId.Terrorkopter, Enhancement.Pursuit, true);

            hero.SetPosition(site + new Vector3(0, -80, 0)); memory = Sense();
            Check((bool)Call(control, "Bomb", body, memory), "bomb allowed over useful visible landing point");
            Replan(memory); Set(Plan(),"Burst",false); Set(body.weapon,"fire",false); Replan(memory);
            Check(Input()[6], "player underneath produces native bomb input while closing range");
            hero.SetPosition(site + new Vector3(140, -80, 0)); memory = Sense();
            Check(!(bool)Call(control, "Bomb", body, memory), "bomb blocked when player is outside underneath corridor");
            hero.SetPosition(site + new Vector3(0, 60, 0)); memory = Sense();
            Check(!(bool)Call(control, "Bomb", body, memory), "bomb blocked for player above aircraft");
            Set(memory, "Visible", false);
            Check(!(bool)Call(control, "Bomb", body, memory), "bomb blocked for hidden player");

            hero.SetPosition(site + new Vector3(152, -12, 0)); memory = Sense();
            object plan = Plan();
            if(plan == null) { Call(control,"Update",body,memory); plan=Plan(); }
            Set(plan, "NextPlan", 0f); Set(plan, "Burst", true); Set(plan, "BurstAt", Time.time); Set(plan, "SweepY", body.Y);
            TankChaingun gun = (TankChaingun)body.weapon;
            Set(gun, "fire", true); gun.frame = gun.chaingunFiringFrameCount * gun.chaingunFiringWindupSpins;
            gun.frame+=gun.chaingunFiringFrameCount*(gun.chainGunFireLimit-1);
            Set(plan,"Sweep",1); Replan(memory);
            Check(((Vector3)Get(plan,"Goal")).y < body.Y, "native gun firing while descending");
            Set(plan,"Sweep",-1); Replan(memory);
            Check(((Vector3)Get(plan,"Goal")).y > body.Y, "native gun firing while ascending");
            gun.frame=0; Set(plan,"SweepY",body.Y); Replan(memory);
            float oldHeight=(float)Get(plan,"SweepY"); hero.SetPosition(hero.transform.position+Vector3.up*32f); memory=Sense(); Replan(memory);
            Check((float)Get(plan,"SweepY")>oldHeight+20f && ((Vector3)Get(plan,"Goal")).y>body.Y, "windup refreshes height from the moving target");
            Set(gun,"fire",false); Set(plan,"Burst",false); Set(plan,"NextBurst",Time.time+10f);

            hero.SetPosition(site + new Vector3(-100, 10, 0)); hero.transform.localScale = Vector3.one; hero.fire = true;
            memory = Sense(); Set(plan,"NextBurst",Time.time+10f); Replan(memory);
            Check((bool)Get(plan,"Evading"), "anticipates player firing before projectile exists");
            float fireHeight=body.Y; for(int tick=0;tick<50;tick++)Tick();
            Check(Mathf.Abs(body.Y-fireHeight)>24f, "native movement leaves the predicted firing lane before a projectile is present");
            Place(site); body.xI=body.yI=0f;
            hero.fire = false; hero.SetPosition(site + new Vector3(-45, 0, 0)); Set(hero,"doingMelee",true); hero.xI = 80f;
            memory = Sense(); Replan(memory);
            Check((bool)Get(plan,"Evading") || ((Vector3)Get(plan,"Goal") - site).sqrMagnitude > 64f, "reacts to visible melee/dash approach without projectile");
            Set(hero,"doingMelee",false); hero.xI=0f; hero.SetPosition(site + new Vector3(-120,-70,0)); hero.special=true;
            memory=Sense(); Replan(memory);
            Check(((Vector3)Get(plan,"Goal")-site).sqrMagnitude>0f, "special action participates in threat planning");
            hero.special=false;

            GameObject obstacle = new GameObject("KopterRegression.Obstacle"); fixtures.Add(obstacle);
            obstacle.layer = LayerMask.NameToLayer("Ground"); obstacle.transform.position = site + new Vector3(55,25,0);
            obstacle.AddComponent<BoxCollider>().size = new Vector3(16,90,6); Physics.SyncTransforms();
            hero.SetPosition(site + new Vector3(152,-12,0)); memory=Sense(); Replan(memory);
            Vector3 goal=(Vector3)Get(plan,"Goal");
            Check((bool)Call(boss,"Segment",body,site,goal,Call(boss,"BodyBounds",body)), "planned motion keeps full hull and attachments clear");
            Call(boss,"Reset"); hero.SetPosition(site + new Vector3(220,40,0)); memory=Sense();
            Check((int)Get(memory,"Player")==-1, "terrain still blocks first discovery of an unknown player");
            obstacle.SetActive(false); Physics.SyncTransforms();

            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Pursuit,false);
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
            Check(!(bool)Call(control,"Active",body), "three tactical switches disabled return native movement/attack");
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Pursuit,true);
            Set(body,"beingControlledByTriggerAction",true);
            Check(!(bool)Call(boss,"Applicable",body), "script-controlled boss remains protected"); Set(body,"beingControlledByTriggerAction",false);
            Owners(new PID(98));
            Check(!(bool)Call(control,"Accept",body,new PID(99),site,site,0), "rejects movement from wrong sender");
            Check((bool)Call(control,"Accept",body,new PID(98),site,site,4), "mirror accepts owner movement snapshot");
            Check(!(bool)Call(control,"Accept",body,new PID(98),new Vector3(float.NaN,0,0),site,0), "rejects invalid network destination");
            Owners(PID.MyID);
            Settings migration = new Settings(); migration.EnemySettingsVersion=1;
            migration.Enemies.Add(new EnemyOptions { Enemy=EnemyId.Terrorkopter, Disabled=(Enhancement)~0 });
            Entry(migration,"InitializeEnemies");
            Check((Enhancement)Entry(migration,"Active",EnemyId.Terrorkopter)==Enhancement.None, "migration preserves fully disabled enemy");
            ScriptContext.Logger("PASS " + passed + " targeted Kopter checks; loaded=" + typeof(Plugin).Assembly.GetName().Version);
        }
        finally
        {
            SetStatic(typeof(Plugin),"Settings",saved); Set(hero,"groundTransform",null); Camera.main.transform.position=cameraPosition; hero.remoteProjectile=remoteProjectile;
            Set(hero,"doingMelee",false); hero.xI=0f; hero.fire=firing; hero.special=special; hero.health=health; hero.invulnerable=invulnerable; hero.enabled=enabled; hero.transform.localScale=scale; hero.SetPosition(original);
            foreach(GameObject fixture in fixtures) if(fixture!=null) UnityEngine.Object.DestroyImmediate(fixture); fixtures.Clear();
            foreach(Projectile p in UnityEngine.Object.FindObjectsOfType<Projectile>()) if(!prior.Contains(p)) UnityEngine.Object.DestroyImmediate(p.gameObject);
            Call(boss,"Reset"); Time.timeScale=speed;
        }
    }
    private static Unit MakeEnemy(string kind, Vector3 point)
    {
        Type types=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("RocketLib.Utils.UnitTypes")).First(t=>t!=null);
        Unit prefab=(Unit)types.GetMethod("GetUnitPrefab").Invoke(null,new object[]{Enum.Parse(types.Assembly.GetType("RocketLib.Utils.UnitType"),kind),-1,false});
        Unit unit=(Unit)UnityEngine.Object.Instantiate(prefab,point,Quaternion.identity); fixtures.Add(unit.gameObject);
        foreach(MonoBehaviour component in unit.GetComponentsInChildren<MonoBehaviour>(true))component.enabled=false;
        foreach(NetworkObject component in unit.GetComponentsInChildren<NetworkObject>(true))component.SetOwner(PID.MyID);
        Entry(unit,"Start"); unit.health=100; unit.enabled=true;
        PolymorphicAI brain=unit.GetComponent<PolymorphicAI>(); brain.enabled=true; Set(brain,"firstFrame",false);
        unit.SetPosition(point); return unit;
    }
    private static Desperabro MakeDesperabro(Vector3 point)
    {
        TestVanDammeAnim prefab=HeroController.GetHeroPrefab(HeroType.Desperabro);
        Desperabro bro=(Desperabro)UnityEngine.Object.Instantiate(prefab,point,Quaternion.identity); fixtures.Add(bro.gameObject);
        foreach(MonoBehaviour component in bro.GetComponentsInChildren<MonoBehaviour>(true))component.enabled=false;
        foreach(NetworkObject component in bro.GetComponentsInChildren<NetworkObject>(true))component.SetOwner(PID.MyID);
        bro.playerNum=0; bro.player=HeroController.players[0];
        Entry(bro,"Start"); bro.enabled=true; bro.health=100; bro.SetPosition(point); return bro;
    }
    private static void Board()
    {
        hero.xI=body.xI; hero.yI=body.yI; hero.actionState=ActionState.Idle;
        BoxCollider roof=body.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled && !c.isTrigger && c.GetComponent<Rotors>()==null).OrderByDescending(c=>c.bounds.max.y).First();
        hero.SetPosition(new Vector3(roof.bounds.center.x,roof.bounds.max.y+0.1f,0));
        Set(hero,"groundTransform",roof.transform); Physics.SyncTransforms();
    }
    private static void WarmupChecks()
    {
        TankChaingun gun=(TankChaingun)body.weapon;
        hero.SetPosition(new Vector3(body.X+152f,((Vector3)Call(control,"Muzzle",body)).y-8f,0));
        hero.xI=hero.yI=0f;
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.AimPrediction,false);
        object memory=Sense(); Replan(memory);
        int spins=gun.chaingunFiringWindupSpins, limit=gun.chainGunFireLimit;
        foreach(float duration in new[]{0f,0.25f,0.8f,2f})
        {
            settings.KopterWarmupTime=duration;
            gun.frame=0; Set(gun,"fire",false); Set(gun,"wasFire",false); Set(gun,"fireCounter",0f); Set(gun,"fireIndex",0); Set(gun,"fireDelay",0f);
            Check(Mathf.Abs((float)Call(control,"ShotDelay",gun)-duration)<0.002f,"planner predicts configured warmup "+duration);
            int shots=Map.projectiles.Count(p=>p!=null && p.firedBy==gun);
            Entry(gun,"Fire");
            float elapsed=0f;
            while(elapsed<3.2f && Map.projectiles.Count(p=>p!=null && p.firedBy==gun)==shots)
            { Set(gun,"t",0.001f); Entry(gun,"RunFiring"); elapsed+=0.001f; }
            Check(Map.projectiles.Count(p=>p!=null && p.firedBy==gun)>shots && Mathf.Abs(elapsed-duration)<0.035f,"native first bullet at "+elapsed.ToString("F3")+"s for setting "+duration);
            int firstIndex=(int)Get(gun,"fireIndex"); float between=0f;
            while(between<0.15f && (int)Get(gun,"fireIndex")==firstIndex)
            { Set(gun,"t",0.001f); Entry(gun,"RunFiring"); between+=0.001f; }
            Check(Mathf.Abs(between-0.07f)<0.003f,"native bullet interval stays 0.07s after warmup "+duration);
            Check(gun.chaingunFiringWindupSpins==spins && gun.chainGunFireLimit==limit,"native burst and spin-down parameters remain intact");
        }
        settings.KopterWarmupTime=0f;
        gun.frame=2; Set(gun,"fire",true); Set(gun,"fireIndex",0); Set(gun,"fireCounter",0f);
        Entry(gun,"ChangeChaingunFrame");
        Check((float)Get(gun,"chaingunFrameRate")>0f && gun.frame>=spins*gun.chaingunFiringFrameCount-1,"changing to zero during warmup advances safely to firing");
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
        gun.frame=0; Set(gun,"fire",false); Set(gun,"wasFire",false); Set(gun,"chaingunFrameRate",0.0625f);
        Entry(gun,"Fire");
        Check(gun.frame==0 && (float)Get(gun,"chaingunFrameRate")==0.0625f,"disabled attack enhancement keeps native warmup");
        ScriptContext.Logger("PASS "+passed+" native warmup checks");
    }
    private static void RotorChecks()
    {
        hero.enabled=true; hero.invulnerable=true;
        Bounds hull=(Bounds)Call(boss,"BodyBounds",body);
        BoxCollider blades=body.GetComponentInChildren<Rotors>().GetComponent<BoxCollider>();
        Check(blades.isTrigger,"native rotor prefab retains its trigger blade volume");
        Check(Call(control,"RotorBlades",body)==blades,"enabled native trigger is accepted as the blade damage volume");
        Board();
        Check(Call(control,"RoofPlayer",body,hull)==hero,"actual enabled roof supports initial rotor contact");
        float startY=hero.Y;
        Call(control,"ApplyRotorTrap",body,hero);
        Check(hero.health>0 && hero.yI>0f && hero.yI<250f && hero.Y==startY,"roof contact pulls toward blades without a launch impulse or premature damage");
        Set(hero,"groundTransform",null); hero.actionState=ActionState.Idle;
        float exteriorX=body.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled && !c.isTrigger).Max(c=>c.bounds.max.x)+4.3f;
        hero.SetPosition(new Vector3(exteriorX,blades.bounds.max.y,0)); hero.yI=0f;
        Check(Call(control,"RoofPlayer",body,hull)==null,"empty space beside the real roof does not trigger suction");
        Check(!(bool)Call(control,"RotorTrapZone",body,hero),"suction stops outside the actual support footprint");
        hero.SetPosition(new Vector3(blades.bounds.center.x,blades.bounds.max.y+8f,0));
        Check((bool)Call(control,"RotorTrapZone",body,hero),"captured rider above blades remains in the short suction zone");
        Call(control,"ApplyRotorTrap",body,hero);
        Check(hero.yI<0f,"suction above blades pulls downward toward the rotor");
        hero.SetPosition(new Vector3(blades.bounds.center.x,blades.bounds.max.y+0.1f,0));
        int protectedHealth=hero.health;
        Call(control,"ApplyRotorTrap",body,hero);
        Check(hero.health==protectedHealth,"native invulnerability protects a rider at blade contact");
        blades.enabled=false;
        Check(!(bool)Call(control,"RotorTrapZone",body,hero),"disabled blades do not pull or damage riders");
        blades.enabled=true;
        TestVanDammeAnim victim=(TestVanDammeAnim)MakeEnemy("Mook",new Vector3(blades.bounds.center.x,blades.bounds.max.y+0.1f,0));
        victim.playerNum=0; Set(victim,"isEnemy",(bool?)false); victim.invulnerable=false; victim.health=5;
        Call(control,"ApplyRotorTrap",body,victim);
        Check(victim.health<=0 && (DamageType)Get(victim,"lastDamageType")==DamageType.Crush,"physical blade contact delivers lethal native crushing damage");
        Board(); object memory=Sense(); Replan(memory); object plan=Plan();
        Set(plan,"Rider",hero); Set(plan,"RotorTrapUntil",Time.time-0.1f); Set(plan,"NextRotorPull",Time.time-0.1f);
        Board(); Replan(memory);
        Check(Get(plan,"Rider")==hero && (float)Get(plan,"RotorTrapUntil")>Time.time && hero.yI>0f,
            "the same rider standing on the hull restarts suction after an expired window");
        ScriptContext.Logger("PASS "+passed+" rotor suction and lethal contact checks");
    }
    private static void TacticsChecks()
    {
        TankChaingun gun=(TankChaingun)body.weapon;
        Set(gun,"fireDelay",0f); hero.xI=hero.yI=0f; hero.fire=true;
        hero.SetPosition(site+new Vector3(152,-12,0)); hero.transform.localScale=new Vector3(-1,1,1);
        Projectile incoming=(Projectile)UnityEngine.Object.Instantiate(gun.projectile,site+new Vector3(60,10,0),Quaternion.identity);fixtures.Add(incoming.gameObject);
        incoming.enabled=true;incoming.playerNum=hero.playerNum;incoming.xI=-200f;incoming.yI=0f;incoming.life=1f;incoming.SetXY(incoming.transform);Map.RegisterProjectile(incoming);
        Replan(Sense()); object plan=Plan(); Set(plan,"Flanking",true); Set(plan,"NextBurst",0f); Set(plan,"Burst",false);
        object threatMemory=Sense(); Replan(threatMemory);
        Check((bool)Get(plan,"Evading") && (bool)Get(plan,"PendingFire"),"incoming fire does not prevent native preheat during evasive movement");
        Entry(body,"RunAI"); Check(gun.IsFiring(),"evasive preheat actually starts native weapon");
        int shots=Map.projectiles.Count(p=>p!=null && p.firedBy==gun);
        hero.fire=false; hero.SetPosition(new Vector3(body.X+152,((Vector3)Call(control,"Muzzle",body)).y-8f,0));
        Replan(Sense());
        for(int i=0;i<180;i++){Set(gun,"t",0.02f);Entry(gun,"RunFiring");}
        Check(Map.projectiles.Count(p=>p!=null && p.firedBy==gun)>shots,"evasive burst produces native bullets through the useful shot window");
        Set(gun,"fire",false); gun.frame=0; Set(gun,"fireIndex",0); Set(gun,"fireDelay",0f); Set(plan,"Burst",false);
        hero.SetPosition(site+new Vector3(0,-80,0)); hero.special=true;
        Replan(Sense()); Check(((int)Get(plan,"Flags")&2)!=0,"valid native bomb remains available while reacting to danger"); hero.special=false;
        settings.KopterCloseRetreatDistance=128f;
        hero.SetPosition(site+new Vector3(24,70,0)); Set(hero,"groundTransform",null); Replan(Sense());
        Check(((Vector3)Get(plan,"Goal")).x<body.X,"descending player near roof causes a clear retreat");
        Check(Get(plan,"Rider")==null,"player well above roof is not treated as a rider");

        Unit nearby=MakeEnemy("Mook",site+new Vector3(320,64,0));
        hero.enabled=true; hero.invulnerable=true;
        Board(); Replan(Sense());
        Check(hero.actionState==ActionState.Jumping && hero.yI>0f && hero.yI<250f,"a roof rider is pulled toward the rotor without being thrown upward");
        hero.yI=0f; Call(control,"ApplyRotorTrap",body,hero);
        Check(hero.yI>0f,"the rotor keeps drawing a rider toward its blades");
        Check(nearby.GetComponent<PolymorphicAI>().mentalState!=MentalState.Alerted,"rider no longer redirects the helicopter to alert a helper");
        Check(Get(plan,"Rider")==hero,"the helicopter recognizes a rider before suction");
        Set(hero,"groundTransform",null); hero.SetPosition(new Vector3(body.X+320,body.Y+80,0)); hero.xI=hero.yI=0f;
        Replan(Sense());
        Check(Get(plan,"Rider")==null && ((Vector3)Get(plan,"Goal")).x!=body.X,"the helicopter resumes its pursuit after the rider leaves the roof");
        nearby.health=0; nearby.gameObject.SetActive(false);

        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,true);
        settings.KopterCloseRetreatDistance=0f; hero.SetPosition(site+new Vector3(24,70,0));
        Vector3 target=site+Vector3.up*16f; Bounds bounds=(Bounds)Call(boss,"BodyBounds",body);
        Vector3 noRetreat=(Vector3)Call(control,"KeepDistanceForPlan",body,target,bounds,null);
        Check(noRetreat==target,"zero retreat distance disables the former fixed overhead evasion retreat");
        settings.KopterCloseRetreatDistance=128f;
        Vector3 retreat=(Vector3)Call(control,"KeepDistanceForPlan",body,target,bounds,null);
        Check(retreat!=target,"close-range retreat can be enabled by distance");
        settings.KopterCloseRetreatDistance=0f;
        Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0.5f);
        float scheduled=Time.time+0.4f; Set(plan,"NextPlan",scheduled); Set(plan,"NextThreatCheck",0f);
        Call(control,"Update",body,Sense());
        Check((float)Get(plan,"NextPlan")>scheduled,"incoming projectile bypasses configured delay for urgent evasion replanning");
        Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0f);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,true);
        ScriptContext.Logger("PASS "+passed+" tactical checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
    }
    private static void FollowupChecks()
    {
        TestVanDammeAnim originalHero=hero; TestVanDammeAnim originalCharacter=HeroController.players[0].character;
        Vector3 heroPosition=hero.transform.position; Unit priorPilot=hero.GetPilottedUnit();
        int bodyPlayer=body.playerNum; Unit vehicle=null; GameObject roof=null; GameObject wall=null;
        Desperabro performer=null; Desperabro bandmate=null; Unit nativeNpc=null; Projectile returned=null;
        try
        {
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Pursuit,true);
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,true);
            Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,true);
            hero.SetPosition(heroPosition);
            vehicle=MakeEnemy("Motorbike",site+new Vector3(160f,-48f,0f)); Set(vehicle,"playerNum",0);
            Set(hero,"pilottedUnit",vehicle);
            Check((Unit)Call(control,"PilotedVehicle",hero)==vehicle,"pilot targeting reads the game's pilottedUnit relationship");
            object memory=Sense(); object plan=Plan();
            Check(memory!=null && Get(memory,"Vehicle")==vehicle && Vector3.Distance((Vector3)Get(memory,"Position"),(Vector3)Call(control,"VehiclePoint",vehicle))<0.1f,
                "a driving player resolves to the vehicle attack point");
            Replan(memory); plan=Plan();
            Check(Get(plan,"VehicleTarget")==vehicle,"the aircraft retains the actual driven vehicle");

            object[] bombArgs=new object[]{body,memory,plan,Call(boss,"BodyBounds",body),Vector3.zero};
            bool bombReachable=(bool)AccessTools.Method(control,"TryVehicleBombStation",null,null).Invoke(null,bombArgs);
            Vector3 bombStation=(Vector3)bombArgs[4]; Vector3 vehiclePoint=(Vector3)Call(control,"VehiclePoint",vehicle);
            Check(bombReachable && bombStation.y>vehiclePoint.y,"clear terrain selects a position above the vehicle for native bombing");
            float drop=bombStation.y+3f-vehiclePoint.y;
            float flight=Mathf.Sqrt(2f*drop/600f);
            body.facingDirection=1; body.transform.localScale=new Vector3(-1f,1f,1f);
            Place(new Vector3(vehiclePoint.x-60f*flight,bombStation.y,0f));
            memory=Sense(); Replan(memory); plan=Plan();
            Check((bool)Call(control,"Bomb",body,memory) && (((int)Get(plan,"Flags")&2)!=0) && !(bool)Get(plan,"Burst"),
                "a reachable vehicle bombing position requests the native bomb without substituting a gun burst");

            roof=new GameObject("KopterRegression.VehicleCeiling"); fixtures.Add(roof); roof.layer=LayerMask.NameToLayer("Ground");
            roof.transform.position=bombStation; roof.AddComponent<BoxCollider>().size=new Vector3(800f,24f,8f); Physics.SyncTransforms();
            Place(site); ((IList)Get(plan,"Route")).Clear(); Set(plan,"NextRoute",0f);
            bombArgs=new object[]{body,memory,plan,Call(boss,"BodyBounds",body),Vector3.zero};
            bombReachable=(bool)AccessTools.Method(control,"TryVehicleBombStation",null,null).Invoke(null,bombArgs);
            Check(!bombReachable,"a solid low ceiling makes the vehicle bomb station unreachable");
            object[] gunArgs=new object[]{body,memory,plan,Call(boss,"BodyBounds",body),Vector3.zero};
            bool gunReachable=(bool)AccessTools.Method(control,"TryVehicleGunStation",null,null).Invoke(null,gunArgs);
            Vector3 gunStation=(Vector3)gunArgs[4];
            float standOff=Mathf.Abs(gunStation.x-((Vector3)Get(memory,"Position")).x);
            Check(gunReachable && standOff>=192f && standOff<((TankChaingun)body.weapon).projectile.life*450f,
                "the ceiling fallback selects a clear machinegun lane within native projectile range");
            Place(gunStation); body.facingDirection=gunStation.x<vehiclePoint.x?1:-1;
            body.transform.localScale=new Vector3(-body.facingDirection,1f,1f); body.actionState=ActionState.Idle; Set(body,"turnFrame",0);
            TankChaingun gun=(TankChaingun)body.weapon; Set(gun,"fireDelay",0f); Set(gun,"fireIndex",0); Set(gun,"fire",false); gun.frame=0;
            Set(plan,"Burst",false); Set(plan,"PendingFire",false); Set(plan,"NextBurst",0f);
            memory=Sense(); Replan(memory); plan=Plan();
            Check((bool)Get(plan,"Burst") && (bool)Get(plan,"PendingFire"),"safe fallback starts the native full burst only after reaching its station");
            Entry(body,"RunAI"); Check(gun.IsFiring(),"native RunAI accepts the fallback burst request");

            Set(hero,"pilottedUnit",null); Bounds vehicleBounds=(Bounds)Call(boss,"BodyBounds",vehicle);
            Vector3 heroCenter=new Vector3(vehicleBounds.max.x+47f,vehicleBounds.center.y,0f);
            hero.SetPosition(heroCenter-Vector3.up*(hero.height*0.5f));
            Check((bool)Call(control,"ShouldKeepVehicleTarget",vehicle,hero),"exiting the vehicle within 47 pixels keeps its target lock");
            heroCenter.x=vehicleBounds.max.x+48f; hero.SetPosition(heroCenter-Vector3.up*(hero.height*0.5f));
            Check((bool)Call(control,"ShouldKeepVehicleTarget",vehicle,hero),"exiting the vehicle at 48 pixels keeps its target lock");
            memory=Sense(); Replan(memory); plan=Plan();
            Check((Unit)Get(plan,"VehicleTarget")==vehicle,"the attack plan retains its vehicle target at 48 pixels");
            heroCenter.x=vehicleBounds.max.x+48.1f; hero.SetPosition(heroCenter-Vector3.up*(hero.height*0.5f));
            Check(!(bool)Call(control,"ShouldKeepVehicleTarget",vehicle,hero),"the vehicle target lock releases just beyond 48 pixels");
            memory=Sense(); Replan(memory); plan=Plan();
            Check((Unit)Get(plan,"VehicleTarget")==null,"leaving the vehicle beyond 48 pixels clears its retained attack target");

            if(roof!=null)roof.SetActive(false); Physics.SyncTransforms(); Place(site);
            TankChaingun sourceGun=(TankChaingun)body.weapon; Set(body,"playerNum",-1);
            returned=(Projectile)UnityEngine.Object.Instantiate(sourceGun.projectile,site+new Vector3(-80f,body.height*0.5f,0f),Quaternion.identity); fixtures.Add(returned.gameObject);
            returned.enabled=true; returned.playerNum=-1; returned.xI=300f; returned.yI=0f; returned.life=1f;
            Set(returned,"firedBy",sourceGun); returned.SetXY(returned.transform);
            Call(control,"TrackMachinegunProjectile",returned);
            returned.playerNum=5; Set(returned,"firedBy",null); Call(control,"CompleteMachinegunProjectile",returned);
            Map.RegisterProjectile(returned);
            Check((bool)Call(control,"ReturnedMachinegunThreat",body,returned),"an enemy TankChaingun rebound remains identifiable after native reflection clears firedBy");
            returned.xI=-300f;
            Check(!(bool)Call(control,"ReturnedMachinegunThreat",body,returned),"a reflected machinegun bullet moving away is not treated as incoming");
            returned.xI=300f; memory=Sense(); Replan(memory); plan=Plan();
            Check((bool)Call(control,"IncomingProjectile",body) && (bool)Get(plan,"Evading"),"the returning machinegun bullet enters the aircraft evasion plan");

            performer=MakeDesperabro(site+new Vector3(152f,-12f,0f));
            bandmate=MakeDesperabro(site+new Vector3(360f,20f,0f));
            HeroController.players[0].character=performer; hero=performer;
            Set(performer,"campaBro",bandmate); Set(performer,"isSerenading",false);
            Vector3 musician=new Vector3(body.X+200f+body.width-1f,body.Y+body.height*0.5f+3f,0f);
            Check((bool)Call(control,"ActiveSerenadeWithinRange",body,true,musician) && !(bool)Call(control,"ActiveSerenadeWithinRange",body,false,musician),
                "the active serenade hold follows the native 200-by-64-pixel control area");
            Check((bool)Call(control,"HasRecoveryBand",0,false,bandmate,null) && !(bool)Call(control,"HasRecoveryBand",0,true,bandmate,null) &&
                !(bool)Call(control,"HasRecoveryBand",1,false,bandmate,null),
                "only living same-player band members after serenading enable player reacquisition");

            memory=Sense(); Replan(memory); Set(performer,"isSerenading",true);
            Call(control,"Update",body,memory);
            Check(!((IDictionary)GetStatic(control,"Plans")).Contains(body) && (bool)Call(control,"SerenadeAffects",body),
                "an active native serenade yields the aircraft to the dance control state");
            Map.MakeMooksDance(performer.X,performer.Y,200f,64f,0.2f);
            Set(performer,"isSerenading",false);
            Map.BlindUnits(performer.playerNum,performer.X,performer.Y,200f,9f);
            float blind=(float)Get(body,"stunTime");
            object blindedMemory=Call(boss,"Observe",body); Call(control,"Update",body,blindedMemory);
            Check(blind>=9f && !gun.enabled && blindedMemory==null && !((IDictionary)GetStatic(control,"Plans")).Contains(body) &&
                Mathf.Approximately((float)Get(body,"stunTime"),blind),
                "native serenade completion blinds and disarms the aircraft for the full nine seconds");
            Set(body,"stunTime",0f); body.weapon.enabled=true; ai.enabled=true; body.actionState=ActionState.Idle;
            nativeNpc=MakeEnemy("Mook",site+new Vector3(64f,0f,0f)); Set(nativeNpc,"playerNum",-1);
            Call(boss,"Reset"); memory=Sense();
            Check((bool)Call(control,"HasBandmateRecovery",body) && !(bool)Get(memory,"Npc") && (int)Get(memory,"Player")==0,
                "after serenading, a living CAMPA/QUINO keeps the real player ahead of a nearby native NPC target");
            hero.SetPosition(site+new Vector3(360f,-12f,0f));
            wall=new GameObject("KopterRegression.BandmateRecoveryWall"); fixtures.Add(wall); wall.layer=LayerMask.NameToLayer("Ground");
            wall.transform.position=site+new Vector3(180f,64f,0f); wall.AddComponent<BoxCollider>().size=new Vector3(24f,160f,8f); Physics.SyncTransforms();
            memory=Sense(); Replan(memory); plan=Plan();
            Check((int)Get(memory,"Player")==0 && !(bool)Get(memory,"Visible") && (bool)Get(plan,"Detouring") && ((IList)Get(plan,"Route")).Count>0,
                "the aircraft resumes an enhanced detour to the player while the bandmate remains alive");
            ScriptContext.Logger("PASS "+passed+" vehicle and Desperabro follow-up checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
        }
        finally
        {
            HeroController.players[0].character=originalCharacter; hero=originalHero;
            Set(hero,"pilottedUnit",priorPilot); hero.SetPosition(heroPosition); Set(body,"playerNum",bodyPlayer);
            if(returned!=null && Map.projectiles!=null)Map.projectiles.Remove(returned);
            if(roof!=null)roof.SetActive(false);
            if(wall!=null)wall.SetActive(false);
            if(body!=null && body.weapon!=null)body.weapon.enabled=true;
            if(ai!=null)ai.enabled=true;
            Call(boss,"Reset"); Physics.SyncTransforms();
        }
    }
    private static void FocusChecks()
    {
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Pursuit,true);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,true);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
        Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0.5f);
        hero.fire=false; hero.special=false; hero.xI=hero.yI=0f;
        hero.SetPosition(site+new Vector3(24f,70f,0f));
        Vector3 target=site+Vector3.up*16f;
        Bounds bounds=(Bounds)Call(boss,"BodyBounds",body);
        settings.KopterCloseRetreatDistance=0f;
        Check((Vector3)Call(control,"KeepDistanceForPlan",body,target,bounds,null)==target,
            "zero close-range distance allows the player to approach without retreat");
        settings.KopterCloseRetreatDistance=128f;
        Vector3 retreat=(Vector3)Call(control,"KeepDistanceForPlan",body,target,bounds,null);
        Check(retreat!=target && retreat.x<body.X,
            "configured close-range distance triggers a clear side retreat");

        Place(site); body.xI=body.yI=0f;
        hero.enabled=true; hero.invulnerable=true; Board();
        Call(control,"Forget",body);
        Replan(Sense());
        object plan=Plan();
        Check(Get(plan,"Rider")==hero && hero.actionState==ActionState.Jumping && hero.yI>0f && hero.yI<250f,
            "standing on the helicopter starts suction toward the top rotor");
        hero.yI=0f;
        Set(plan,"RotorTrapUntil",Time.time+0.5f);
        Set(plan,"NextRotorPull",Time.time-0.1f);
        Call(control,"ContinueRotorTrap",body,plan);
        Check(hero.yI>0f,"the active suction window keeps pulling toward the blades");

        Set(hero,"groundTransform",null);
        hero.SetPosition(new Vector3(body.X+320f,body.Y+80f,0f)); hero.xI=hero.yI=0f;
        Call(control,"Forget",body); Replan(Sense());
        Place(site); body.xI=body.yI=0f;
        hero.SetPosition(site+new Vector3(152f,-12f,0f));
        Call(control,"Forget",body); Replan(Sense()); plan=Plan();
        Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0.5f);
        Set(plan,"NextPlan",Time.time+0.4f); Set(plan,"NextThreatCheck",0f);
        GameObject prefab=InstantiationController.PrefabList.OfType<GameObject>()
            .First(g=>g.name=="BroGummerBigSniperBulletRemote");
        BulletGuidedRobrocop missile=(BulletGuidedRobrocop)UnityEngine.Object.Instantiate(
            prefab.GetComponent<BulletGuidedRobrocop>(),site+new Vector3(60f,10f,0f),Quaternion.identity);
        fixtures.Add(missile.gameObject); missile.enabled=false;
        missile.targetUnits=new List<BroforceObject>{body}; missile.isBroGummerBullet=true;
        missile.playerNum=hero.playerNum; missile.damage=Mathf.Max(1,missile.damage);
        missile.xI=-200f; missile.yI=0f; missile.life=1f; missile.SetXY(missile.transform);
        missile.enabled=true; Map.RegisterProjectile(missile);
        Check((bool)Call(control,"IncomingProjectile",body),
            "Burt's guided missile targeting the helicopter is recognized as an urgent threat");
        float scheduled=(float)Get(plan,"NextPlan");
        Replan(Sense());
        Check((float)Get(plan,"NextPlan")>scheduled,
            "Burt's guided missile bypasses the configured response delay for replanning");
        Check((bool)Get(plan,"Evading"),"the helicopter selects movement that reduces missile risk");
        ScriptContext.Logger("PASS "+passed+" focused Kopter checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
    }
    private static void RobocopChecks()
    {
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Pursuit,false);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,true);
        Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0.5f);
        BulletGuidedRobrocop prefab=InstantiationController.PrefabList.OfType<GameObject>()
            .Select(g=>g.GetComponent<BulletGuidedRobrocop>()).First(p=>p!=null && !p.isBroGummerBullet);
        BulletGuidedRobrocop missile=(BulletGuidedRobrocop)UnityEngine.Object.Instantiate(prefab,site+new Vector3(-96f,-48f,0f),Quaternion.identity);
        fixtures.Add(missile.gameObject); missile.SetOwner(PID.MyID);
        missile.targetUnits=new List<BroforceObject>{body}; missile.targetIcons=new List<AnimatedIcon>();
        missile.Fire(site.x-96f,site.y-48f,0f,-250f,0f,0,hero); missile.life=2f;missile.damage=6;missile.enabled=true;
        Check(!missile.isBroGummerBullet && Map.projectiles.Contains(missile),"native Brobocop guided bullet is registered without the Burt flag");
        Check((bool)Call(control,"IncomingProjectile",body),"Brobocop lock triggers urgent detection before the bullet turns toward the aircraft");
        Check((float)Call(control,"ProjectileRadius",missile)>=8f,"guided threat covers the native eight-pixel HitUnits reach");
        Call(control,"Gather",body,Call(boss,"BodyBounds",body));
        IList gathered=(IList)GetStatic(control,"threats"); object guided=gathered[0];
        Check(((Vector3)Get(guided,"End")).y>missile.Y,"guided prediction includes the turn toward its actual lock");
        hero.SetPosition(site+new Vector3(500f,-12f,0f)); Call(boss,"Reset"); object memory=Sense();
        Call(control,"Update",body,memory); object plan=Plan();
        Check(plan!=null && (bool)Get(plan,"Evading"),"Brobocop tracking selects an evasive movement before the straight trajectory intersects");
        Vector3 goal=(Vector3)Get(plan,"Goal");
        Check((float)Call(control,"Risk",Call(boss,"BodyBounds",body),goal-site)<(float)Call(control,"Risk",Call(boss,"BodyBounds",body),Vector3.zero),"selected movement reduces the predicted homing risk");
        Set(plan,"NextPlan",Time.time+0.4f);Set(plan,"NextThreatCheck",0f); Call(control,"Update",body,memory);
        Check((float)Get(plan,"NextPlan")>Time.time+0.4f,"Brobocop lock bypasses the configured response wait");
        missile.targetUnits.Clear();
        Check(!(bool)Call(control,"IncomingProjectile",body),"an unassigned guided bullet moving away does not claim a lock");
        missile.targetUnits.Add(body);missile.SetPosition(site+new Vector3(-400f,-48f,0f));
        Check(!(bool)Call(control,"IncomingProjectile",body),"a distant guided lock does not trigger urgent avoidance");
        missile.SetPosition(site+new Vector3(-96f,-48f,0f));missile.playerNum=body.playerNum;
        Check(!(bool)Call(control,"IncomingProjectile",body),"friendly Brobocop guided bullet is ignored");
        missile.playerNum=0;missile.damage=0;
        Check(!(bool)Call(control,"IncomingProjectile",body),"non-damaging guided bullet is ignored");
        missile.damage=6;Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
        Check(!(bool)Call(control,"IncomingProjectile",body),"disabling evasion disables the Brobocop response");
        ScriptContext.Logger("PASS "+passed+" Brobocop guided bullet checks");
    }
    private static void RemoteRocketChecks()
    {
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,true);
        Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0.5f);
        RemoteRocket prefab=InstantiationController.PrefabList.OfType<GameObject>()
            .Select(g=>g.GetComponent<RemoteRocket>()).First(p=>p!=null);
        RemoteRocket missile=(RemoteRocket)UnityEngine.Object.Instantiate(prefab,site+new Vector3(-70f,-5f,0f),Quaternion.identity);
        fixtures.Add(missile.gameObject); missile.SetOwner(PID.MyID);
        missile.Fire(site.x-70f,site.y-5f,120f,0f,0f,0,hero); missile.enabled=true;
        hero.remoteProjectile=missile;
        Check(!Map.projectiles.Contains(missile),"native RemoteRocket.Fire leaves the controlled rocket outside Map.projectiles");
        Check((bool)Call(control,"IncomingProjectile",body),"Bro Dredd's unregistered controlled rocket is an urgent incoming threat");
        hero.SetPosition(site+new Vector3(-500f,-5f,0f)); hero.fire=hero.special=false;
        Call(boss,"Reset"); object memory=Sense(); ai.mentalState=MentalState.Idle;
        Check((int)Get(memory,"Player")==-1 && !(bool)Get(memory,"Visible"),"remote operator is outside first discovery range");
        Call(control,"Update",body,memory); object plan=Plan();
        Check(plan!=null && (bool)Get(plan,"Evading"),"idle helicopter evades a nearby controlled rocket before discovering its operator");
        Check(ai.mentalState==MentalState.Idle && (int)Get(memory,"Player")==-1,"missile evasion does not reveal or alert to the distant operator");
        DisableWhenOffCamera culling=body.GetComponent<DisableWhenOffCamera>();
        culling.Disable(); Check(!body.enabled && !ai.enabled,"camera sleep reproduces disabled idle helicopter movement");
        Entry(culling,"Update");
        Check(body.enabled && ai.enabled && !culling.DidDisable,"incoming remote rocket wakes camera-disabled helicopter without a player lock");
        Vector3 goal=(Vector3)Get(plan,"Goal");
        float initial=(float)Call(control,"Risk",Call(boss,"BodyBounds",body),Vector3.zero);
        float reduced=(float)Call(control,"Risk",Call(boss,"BodyBounds",body),goal-site);
        Check(goal!=site && reduced<initial,"planned motion reduces the controlled rocket and blast risk");
        Set(plan,"NextPlan",Time.time+0.4f); Set(plan,"NextThreatCheck",0f);
        Call(control,"Update",body,memory);
        Check((float)Get(plan,"NextPlan")>Time.time+0.4f,"controlled rocket bypasses ordinary response delay");
        missile.playerNum=body.playerNum;
        Check(!(bool)Call(control,"IncomingProjectile",body),"friendly controlled rocket is ignored");
        missile.playerNum=0; missile.damage=0;
        Check(!(bool)Call(control,"IncomingProjectile",body),"non-damaging remote target is ignored");
        missile.damage=30; missile.enabled=false;
        Check(!(bool)Call(control,"IncomingProjectile",body),"disabled controlled rocket is ignored");
        missile.enabled=true; Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
        Check(!(bool)Call(control,"IncomingProjectile",body),"evasion switch disables the controlled rocket response");
        ScriptContext.Logger("PASS "+passed+" controlled rocket checks");
    }
    private static void AttackChecks(object memory)
    {
        Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0f);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
        TankChaingun gun=(TankChaingun)body.weapon; int spins=gun.chaingunFiringWindupSpins, limit=gun.chainGunFireLimit, spread=gun.bulletSpreadYI;
        Set(gun,"fire",false); Set(gun,"fireIndex",0); Set(gun,"fireDelay",0f); Set(gun,"fireCounter",0f); Set(gun,"chaingunFrameRate",0.02f); gun.frame=0;
        float delay=(float)Call(control,"ShotDelay",gun);
        Check(delay>0.75f && delay<0.81f,"first shot estimate includes all twenty native warmup frames");
        gun.frame=16; Set(gun,"chaingunFrameRate",0.025f);
        Check((float)Call(control,"ShotDelay",gun)<0.1f,"remaining warmup shrinks as native animation advances"); gun.frame=0; Set(gun,"chaingunFrameRate",0.02f);
        hero.SetPosition(site+new Vector3(200,-12,0)); hero.xI=100f; hero.yI=0f; memory=Sense(); Set(memory,"Velocity",Vector3.right*100f);
        Vector3 near=(Vector3)Call(control,"Intercept",body,memory,0f), future=(Vector3)Call(control,"Intercept",body,memory,delay);
        Check(future.x>near.x+60f,"warmup movement is included beyond projectile-only lead");
        hero.xI=-100f; Vector3 reverse=(Vector3)Call(control,"Intercept",body,memory,delay);
        Check(reverse.x<hero.X-60f,"new reversal replaces stale measured direction immediately");
        hero.xI=0f; Set(memory,"Velocity",Vector3.zero); hero.yI=180f;
        Check(((Vector3)Call(control,"Intercept",body,memory,0f)).y>hero.Y+10f,"latest jump velocity participates in interception");
        hero.yI=0f; Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.AimPrediction,false);
        Check((Vector3)Call(control,"Intercept",body,memory,delay)==new Vector3(hero.X,hero.Y,0),"prediction switch off uses current player position");
        Vector3 observed=(Vector3)Get(memory,"Position");
        Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0.2f);
        hero.SetPosition(hero.transform.position+Vector3.right*40f);
        Check((Vector3)Call(control,"Intercept",body,memory,delay)==observed,"configured response uses the aged position sample instead of current coordinates");
        hero.SetPosition(observed);
        Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0f);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.AimPrediction,true);
        GameObject wall=new GameObject("KopterRegression.PredictionWall"); fixtures.Add(wall); wall.layer=LayerMask.NameToLayer("Ground");
        wall.transform.position=hero.transform.position+new Vector3(40,0,0); wall.AddComponent<BoxCollider>().size=new Vector3(12,100,6); Physics.SyncTransforms();
        hero.xI=100f; Set(memory,"Velocity",Vector3.right*100f);
        Check(((Vector3)Call(control,"Intercept",body,memory,delay)).x<wall.transform.position.x,"prediction stops at terrain instead of leading through a wall"); wall.SetActive(false); Physics.SyncTransforms();
        Vector3 muzzle=(Vector3)Call(control,"Muzzle",body); hero.xI=0f; hero.SetPosition(new Vector3(body.X+270f,muzzle.y+18f,0)); memory=Sense();
        Set(memory,"Velocity",Vector3.zero); Call(control,"Forget",body); Call(control,"Update",body,memory); object plan=Plan();
        Check((bool)Get(plan,"PendingFire"),"preheat overlaps vertical approach without waiting for the exact lateral station");
        Entry(body,"RunAI"); Check(gun.IsFiring(),"overlapping opportunity starts the native gun");
        Set(plan,"Sweep",0); Replan(memory); float old=(float)Get(plan,"SweepY");
        hero.SetPosition(hero.transform.position+Vector3.up*28f); memory=Sense(); Replan(memory);
        Check((float)Get(plan,"SweepY")>old+20f,"preheat changes its interception height after a new jump");
        int beforeShots=Map.projectiles.Count(p=>p!=null && p.firedBy==gun);object[] shot=new object[]{0};Entry(gun,"FireWeapon",shot);
        Check((int)shot[0]==1 && Map.projectiles.Count(p=>p!=null && p.firedBy==gun)==beforeShots+1,"vertical misalignment still creates the native projectile");
        hero.SetPosition(new Vector3(body.X-120f,hero.Y,0)); memory=Sense(); Replan(memory); Input();
        Check((int)Get(gun,"fireIndex")<limit && gun.IsFiring(),"overtaken pass keeps the native burst running");
        FinishBurst(gun); Check(Mathf.Approximately((float)Get(gun,"fireDelay"),settings.KopterAttackCooldown),"completed pass preserves the configured post-burst cooldown");
        Check(gun.chaingunFiringWindupSpins==spins && gun.chainGunFireLimit==limit && gun.bulletSpreadYI==spread,"native windup, shot count and projectile spread parameters remain intact");
        ScriptContext.Logger("PASS "+passed+" attack checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
    }
    private static void ChaseChecks()
    {
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
        hero.xI=hero.yI=0f; Replan(Sense()); Set(Plan(),"NextFlank",Time.time+100f);
        int changes=0, facing=body.facingDirection;
        for(int tick=0;tick<200;tick++)
        {
            hero.SetPosition(new Vector3(body.X+(tick%20<10?40f:-40f),site.y-12f,0)); Tick(0f);
            if(body.facingDirection!=facing){changes++;facing=body.facingDirection;}
        }
        Check(changes==0,"repeated crossings beneath the hull do not flip the gun");
        Place(site); body.xI=body.yI=0f; body.facingDirection=1; body.transform.localScale=new Vector3(-1,1,1); Set(body,"turnFrame",0); body.actionState=ActionState.Idle;
        hero.SetPosition(site+new Vector3(-152,-12,0)); Call(control,"Forget",body); Replan(Sense());
        changes=0; facing=body.facingDirection; bool completed=false; float distance=0f;
        for(int tick=0;tick<60;tick++)
        {
            hero.SetPosition(new Vector3(body.X+(tick%10<5?-120f:120f),site.y-12f,0)); float before=body.X; Tick(0f); distance+=Mathf.Abs(body.X-before);
            if(body.facingDirection!=facing){changes++;facing=body.facingDirection;}
            if(changes>0 && body.actionState!=ActionState.Turning && body.CanFire()){completed=true;break;}
        }
        Check(changes==1 && completed,"native turn finishes despite target crossing back during its animation");
        ScriptContext.Logger("turn flight distance="+distance);
        Check(distance>3f,"native flight continues while the gun turns");
        Place(site); body.xI=body.yI=0f; body.facingDirection=1; body.transform.localScale=new Vector3(-1,1,1); Set(body,"turnFrame",0); body.actionState=ActionState.Idle;
        hero.SetPosition(site+new Vector3(100,-12,0)); Call(control,"Forget",body); Replan(Sense());
        changes=0; facing=body.facingDirection; float fastest=0f;
        for(int tick=0;tick<400;tick++)
        {
            hero.SetPosition(hero.transform.position+Vector3.right*2.4f); Tick(120f); fastest=Mathf.Max(fastest,body.xI);
            if(body.facingDirection!=facing){changes++;facing=body.facingDirection;}
        }
        float gap=hero.X-body.X; ScriptContext.Logger("right chase gap="+gap+" speed="+body.xI+" fastest="+fastest+" turns="+changes);
        Check(gap>80f && gap<180f,"120 px/s target remains within the trailing attack station");
        Check(fastest>120f && changes==0,"catch-up can exceed target speed without racing across and reversing");
        for(int tick=0;tick<300;tick++)
        {
            hero.SetPosition(hero.transform.position+Vector3.left*2.4f); Tick(-120f);
            if(body.facingDirection!=facing){changes++;facing=body.facingDirection;}
        }
        gap=body.X-hero.X; ScriptContext.Logger("left chase gap="+gap+" speed="+body.xI+" turns="+changes);
        Check(gap< -80f && gap> -180f && changes==0,"reversing target can be followed backwards without an unnecessary turn");
        hero.SetPosition(new Vector3(body.X-100f,hero.Y,0));
        for(int tick=0;tick<200;tick++)
        {
            hero.SetPosition(hero.transform.position+Vector3.left*2.4f); Tick(-120f);
            if(body.facingDirection!=facing){changes++;facing=body.facingDirection;}
        }
        gap=body.X-hero.X; ScriptContext.Logger("overtaken chase gap="+gap+" turns="+changes);
        Check(gap>80f && gap<180f && changes==1,"overtaken aircraft turns once and follows from its new side");
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,true);
        Vector3 muzzle=(Vector3)Call(control,"Muzzle",body); hero.SetPosition(new Vector3(hero.X,muzzle.y-22f,0));
        bool attacked=false;
        for(int tick=0;tick<250;tick++){Tick(0f);attacked|=body.weapon.IsFiring();}
        Check(attacked,"after pursuit the native gun can acquire a station and attack again");
        ScriptContext.Logger("PASS "+passed+" chase checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
    }
    private static void PlatformChecks()
    {
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
        body.facingDirection=-1; body.transform.localScale=Vector3.one; Set(body,"turnFrame",0); Place(site);
        hero.SetPosition(site+new Vector3(-153,-189,0));
        GameObject roof=new GameObject("KopterRegression.Platform"); fixtures.Add(roof); roof.layer=LayerMask.NameToLayer("Ground");
        roof.transform.position=site+new Vector3(51,-29,0); roof.AddComponent<BoxCollider>().size=new Vector3(96,32,64); Physics.SyncTransforms();
        Entry(body,"RunStanding"); float originalFloor=(float)Get(body,"groundHeight");
        Check(originalFloor>site.y-14f && originalFloor<site.y-12f,"native standing detects the same close roof as the live aircraft");
        object bounds=Call(boss,"BodyBounds",body);
        Vector3 edge=site+Vector3.left*64f, below=edge+Vector3.down*180f;
        Check(below.y<originalFloor+9f,"descent endpoint is below the current platform height");
        Check((bool)Call(control,"Clear",body,edge,below,bounds),"planning checks ground at future positions and can descend beyond platform edge");
        Check(!(bool)Call(control,"Clear",body,site,site+Vector3.down*32f,bounds),"platform still blocks descent before clearing its edge");
        object memory=Sense(); Replan(memory); Set(Plan(),"Side",1); Set(Plan(),"NextFlank",Time.time+100f);
        float leftmost=body.X;
        for(int tick=0;tick<450;tick++){ Tick(); leftmost=Mathf.Min(leftmost,body.X); }
        ScriptContext.Logger("platform actual="+(body.transform.position-site)+" leftmost="+(leftmost-site.x)+" ground="+Get(body,"groundHeight")+" goal="+Get(Plan(),"Goal"));
        Check(leftmost<site.x-40f && body.Y<site.y-120f,"native movement with live ground refresh leaves platform then descends into attack range");
        Check((float)Get(body,"groundHeight")<originalFloor-32f,"native ground height falls after clearing the platform");
        ScriptContext.Logger("PASS "+passed+" platform checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
    }
    private static void CornerChecks()
    {
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
        body.facingDirection=-1; body.transform.localScale=Vector3.one; Set(body,"turnFrame",0); Place(site);
        hero.SetPosition(site+new Vector3(-104,-66,0));
        GameObject brick=new GameObject("KopterRegression.WallCorner"); fixtures.Add(brick); brick.layer=LayerMask.NameToLayer("Ground");
        brick.transform.position=site+new Vector3(-31,38,0); brick.AddComponent<BoxCollider>().size=new Vector3(16,16,64); Physics.SyncTransforms();
        object bounds=Call(boss,"BodyBounds",body);
        Check(!(bool)Call(boss,"SegmentBounds",body,site,site,bounds),"live wall corner reproduces combined rectangle obstruction");
        Check((bool)Call(boss,"Segment",body,site,site,bounds),"separate hull shapes keep the empty corner navigable");
        Check((bool)Call(boss,"Segment",body,site,site+Vector3.down*16f,bounds),"aircraft can descend away from the wall corner");
        object memory=Sense(); Replan(memory); Set(Plan(),"Side",-1); Set(Plan(),"NextFlank",Time.time+100f);
        for(int tick=0;tick<300;tick++)Tick();
        ScriptContext.Logger("corner movement="+(body.transform.position-site)+" target="+hero.transform.position);
        Check(body.Y<site.y-24f && Mathf.Abs(body.X-hero.X)>80f && Mathf.Abs(body.X-hero.X)<260f,"native movement leaves corner and resumes pursuing the player");
        Place(site); body.xI=body.yI=0f; brick.transform.position=site+new Vector3(0,23,0); Physics.SyncTransforms();
        Check(!(bool)Call(boss,"Segment",body,site,site,Call(boss,"BodyBounds",body)),"disabled upper hull still blocks real wall penetration");
        brick.transform.position=site+new Vector3(45,23,0); Physics.SyncTransforms();
        Check(!(bool)Call(boss,"Segment",body,site,site+Vector3.right*32f,Call(boss,"BodyBounds",body)),"swept movement still rejects a wall in the actual hull path");
        ScriptContext.Logger("PASS "+passed+" wall corner checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
    }
    private static void StuckChecks()
    {
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
        body.facingDirection=1; body.transform.localScale=new Vector3(-1,1,1); Place(site);
        hero.SetPosition(site+new Vector3(152,-100,0));
        GameObject brick=new GameObject("KopterRegression.EmbeddedCorner"); fixtures.Add(brick); brick.layer=LayerMask.NameToLayer("Ground");
        brick.transform.position=site+new Vector3(0,22,0); brick.AddComponent<BoxCollider>().size=new Vector3(16,16,64); Physics.SyncTransforms();
        object bounds=Call(boss,"BodyBounds",body);
        ScriptContext.Logger("embedded current="+Call(control,"Clear",body,site,site,bounds)+" down="+Call(control,"Clear",body,site,site+Vector3.down*32f,bounds)+" right="+Call(control,"Clear",body,site,site+Vector3.right*32f,bounds));
        Check(!(bool)Call(control,"Clear",body,site,site,bounds),"an actual initial hull overlap remains blocked while stationary");
        object embeddedMemory=Sense(); Replan(embeddedMemory);
        Vector3 escapeGoal=(Vector3)Get(Plan(),"Goal");
        Check((escapeGoal-site).sqrMagnitude>0.01f,"planning selects a fine-grained escape from an embedded solid collider");
        Check((bool)Call(control,"Clear",body,site,escapeGoal,bounds),"fine-grained escape only reduces existing overlap along a clear swept path");
        brick.transform.position=site+new Vector3(0,27,0); Physics.SyncTransforms(); Call(control,"Forget",body);
        Check((bool)Call(control,"Clear",body,site,site+Vector3.down*32f,bounds),"a hull already touching a corner can move out of its existing overlap");
        Check((bool)Call(control,"Clear",body,site,site+Vector3.down*6f,bounds),"small native input steps can also leave the same overlap");
        Check(!(bool)Call(control,"Clear",body,site,site+Vector3.up*8f,bounds),"escape cannot first deepen penetration and cross the original wall");
        Replan(Sense()); Set(Plan(),"Goal",site+Vector3.up*8f); Set(body,"t",0.02f); body.xI=0f; body.yI=20f;
        Entry(body,"RunInput"); Entry(body,"RunMovement"); Physics.SyncTransforms();
        Check(Mathf.Abs(body.X-site.x)<0.01f && Mathf.Abs(body.Y-site.y)<0.01f && Mathf.Abs(body.yI)<0.001f,"native movement stops residual drift when the held target becomes obstructed");
        Place(site); body.xI=body.yI=0f;
        object memory=Sense(); Replan(memory); Set(Plan(),"NextFlank",Time.time+100f);
        bool attacked=false;
        for(int tick=0;tick<400;tick++){Tick();attacked|=body.weapon.IsFiring();}
        ScriptContext.Logger("escape movement="+(body.transform.position-site)+" attacked="+attacked);
        Check(body.Y<site.y-48f,"native movement leaves the embedded corner");
        Check(attacked,"native attacks resume after leaving the embedded corner");
        Place(site); body.xI=body.yI=0f; brick.transform.position=site+new Vector3(45,23,0); Physics.SyncTransforms();
        Check(!(bool)Call(control,"Clear",body,site,site+Vector3.right*32f,Call(boss,"BodyBounds",body)),"escape permission never allows entering a new wall");
        ScriptContext.Logger("PASS "+passed+" stuck checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
    }
    private static void NarrowChecks()
    {
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
        Bounds bounds=(Bounds)Call(boss,"BodyBounds",body);
        GameObject floor=new GameObject("KopterRegression.NarrowFloor");fixtures.Add(floor);floor.layer=LayerMask.NameToLayer("Ground");
        floor.transform.position=site+Vector3.down*26f;floor.AddComponent<BoxCollider>().size=new Vector3(256,16,64);Physics.SyncTransforms();
        Check((bool)Call(control,"Clear",body,site,site+Vector3.down*8f,bounds),"narrow floor leaves an 8px descent clear");
        Check(!(bool)Call(control,"Clear",body,site,site+Vector3.down*16f,bounds),"same floor blocks the former 16px descent candidate");
        object memory=Sense();Replan(memory);object plan=Plan();
        Vector3 goal=(Vector3)Call(control,"Steer",body,site,site+Vector3.down*16f,bounds,plan,32f);
        Check(goal.y<site.y-3f && goal.y>=site.y-8.1f,"steering chooses the feasible small descent instead of staying still");
        Set(plan,"Goal",goal);Set(plan,"NextPlan",Time.time+100f);
        for(int tick=0;tick<80;tick++)
        {
            Set(body,"t",0.02f);Set(ai,"t",0.02f);Entry(body,"RunAI");Entry(body,"RunInput");Entry(body,"RunAnimations");Entry(body,"RunMovement");Physics.SyncTransforms();Entry(body,"RunStanding");
        }
        ScriptContext.Logger("narrow descent="+(body.transform.position-site));
        Check(body.Y<site.y-3f && body.Y>site.y-12f,"native movement uses the small clearance without crossing the floor");
        UnityEngine.Object.DestroyImmediate(floor);Physics.SyncTransforms();Place(site);body.xI=body.yI=0f;
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,true);
        GameObject crateObj=new GameObject("KopterRegression.DestroyedCrate");fixtures.Add(crateObj);
        Block crate=crateObj.AddComponent<Block>();crate.enabled=true;crate.flamable=true;crate.destroyed=true;crate.burnTime=8f;
        crate.SetXY(site.x-64f,site.y);crateObj.transform.position=site+Vector3.left*64f;
        Call(typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.SkillThreats"),"Register",crate);
        hero.SetPosition(site+new Vector3(-400,-12,0));Call(control,"Forget",body);Replan(Sense());Set(Plan(),"NextFlank",Time.time+100f);
        for(int tick=0;tick<220;tick++)Tick();
        Check(body.X<site.x-160f,"destroyed burning crate no longer freezes a clear pursuit lane");
        ScriptContext.Logger("PASS "+passed+" narrow clearance checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
    }
    private static void CooldownChecks(object memory)
    {
        Check(new Settings().KopterAttackCooldown==0.35f, "missing cooldown setting defaults to 0.35 seconds");
        Check(new Settings().KopterAttackDistance==56f, "missing attack distance uses the 56-pixel default");
        Check(new Settings().KopterCloseRetreatDistance==0f, "close-range retreat is disabled by default");
        settings.KopterAttackDistance=216f;
        Check(Mathf.Approximately((float)Call(control,"AttackDistance"),216f), "custom attack distance reaches the flight planner");
        settings.KopterAttackDistance=32f;
        Check(Mathf.Approximately((float)Call(control,"AttackDistance"),32f), "minimum station distance can let melee players close in");
        settings.KopterAttackDistance=152f;
        var xml=new System.Xml.Serialization.XmlSerializer(typeof(Settings));
        settings.KopterAttackCooldown=0f; settings.KopterCloseRetreatDistance=80f; var buffer=new System.IO.StringWriter(); xml.Serialize(buffer,settings);
        var loaded=(Settings)xml.Deserialize(new System.IO.StringReader(buffer.ToString())); Entry(loaded,"InitializeEnemies");
        Check(loaded.KopterAttackCooldown==0f && ((Enhancement)Entry(loaded,"Active",EnemyId.Terrorkopter)&Enhancement.Attack)!=0, "zero cooldown survives XML without disabling attacks");
        Check(loaded.KopterCloseRetreatDistance==80f, "close retreat trigger survives XML");
        loaded.KopterAttackCooldown=99f; Entry(loaded,"InitializeEnemies"); Check(loaded.KopterAttackCooldown==30f,"cooldown upper bound is thirty seconds");
        loaded.KopterAttackCooldown=float.NaN; Entry(loaded,"InitializeEnemies"); Check(loaded.KopterAttackCooldown==0.35f,"invalid XML cooldown restores default");
        TankChaingun gun=(TankChaingun)body.weapon;
        int limit=gun.chainGunFireLimit, spins=gun.chaingunFiringWindupSpins, spread=gun.bulletSpreadYI;
        Vector3 muzzle=(Vector3)Call(control,"Muzzle",body);
        Vector3 point=new Vector3(body.X+152f,muzzle.y-22f,0); hero.SetPosition(point);
        Set(memory,"Aim",point); Set(memory,"Position",point); Set(memory,"Visible",true); Set(memory,"NextSense",Time.time+100f);
        foreach(float cooldown in new[]{0f,0.35f,3f})
        {
            settings.KopterAttackCooldown=cooldown; FinishBurst(gun);
            Check(Mathf.Approximately((float)Get(gun,"fireDelay"),cooldown), "native burst completion applies cooldown "+cooldown);
            Replan(memory); object plan=Plan();
            Set(plan,"Burst",true); Set(plan,"BurstAt",Time.time-2f); Set(plan,"Side",-1); Set(plan,"Sweep",0);
            Set(plan,"Cycles",0); Set(plan,"Flanking",false); Set(plan,"NextFlank",Time.time+100f); Replan(memory);
            if(cooldown>0f)
            {
                Check(!(bool)Get(plan,"PendingFire"),"planner respects cooldown "+cooldown);
                for(int tick=0;tick<Mathf.CeilToInt(cooldown/0.02f)+1;tick++){Set(gun,"t",0.02f);Entry(gun,"RunFiring");}
                Replan(memory);
            }
            Check((bool)Get(plan,"PendingFire"),"ready station fires without extra 1.3 second wait after cooldown "+cooldown);
            Entry(body,"RunAI"); Check(gun.IsFiring(),"native RunAI starts next burst at cooldown "+cooldown);
        }
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false); FinishBurst(gun);
        Check(Mathf.Approximately((float)Get(gun,"fireDelay"),1.1f),"attack switch off preserves native cooldown");
        Entry(settings,"Set",EnemyId.Terrorkopter,Enhancement.Attack,true); Set(body,"beingControlledByTriggerAction",true); FinishBurst(gun);
        Check(Mathf.Approximately((float)Get(gun,"fireDelay"),1.1f),"script controlled helicopter preserves native cooldown");
        Set(body,"beingControlledByTriggerAction",false);
        Check(gun.chainGunFireLimit==limit && gun.chaingunFiringWindupSpins==spins && gun.bulletSpreadYI==spread,"burst size, windup spins and bullet spread unchanged");
        ScriptContext.Logger("PASS "+passed+" focused cooldown checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
    }
    private static void FinishBurst(TankChaingun gun)
    {
        Set(gun,"fire",true); Set(gun,"fireIndex",gun.chainGunFireLimit);
        Set(gun,"windDownCount",gun.chaingunFiringWindupSpins*gun.chaingunFiringFrameCount);
        gun.frame=gun.chaingunFiringWindupSpins*gun.chaingunFiringFrameCount; Entry(gun,"ChangeChaingunFrame");
    }
    private static void Natural()
    {
        if(!Connect.IsOffline || !HeroController.PlayerIsAlive(0) || naturalActive) throw new Exception("Offline fixture with living hero required");
        hero=HeroController.players[0].character; savedPosition=hero.transform.position; savedScale=hero.transform.localScale; savedHealth=hero.health; savedEnabled=hero.enabled;
        savedInvulnerable=hero.invulnerable; savedInvulnerableTime=(float)Get(hero,"_invulnerableTime");
        if(naturalRider && !naturalHeroRider)
        {
            priorHero=hero; priorHero.enabled=false;
            hero=(TestVanDammeAnim)MakeEnemy("Mook",savedPosition);
            hero.playerNum=0; Set(hero,"isEnemy",(bool?)false); hero.GetComponent<PolymorphicAI>().enabled=false;
            HeroController.players[0].character=hero;
        }
        if(naturalBurt && !(hero is BroGummer)) throw new Exception("Player 0 must be the original Burt Brommer (BroGummer)");
        if(naturalBurt){savedSpecialAmmo=((BroGummer)hero).SpecialAmmo;hero.transform.localScale=new Vector3(1f,1f,1f);}
        naturalProjectiles=new HashSet<Projectile>(UnityEngine.Object.FindObjectsOfType<Projectile>());
        naturalGrenades=new HashSet<Grenade>(UnityEngine.Object.FindObjectsOfType<Grenade>());
        nativeShots=nativeEvasiveShots=0;
        nativeShotTimes.Clear();
        if(naturalBurst)
        {
            naturalSavedSettings=(Settings)GetStatic(typeof(Plugin),"Settings");settings=new Settings();Entry(settings,"InitializeEnemies");
            settings.KopterWarmupTime=0.15f;settings.KopterAttackCooldown=0.35f;settings.KopterAttackDistance=72f;
            Entry(settings,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,0f);SetStatic(typeof(Plugin),"Settings",settings);
        }
        shotProbe=new Harmony("EnemyAIEnhancement.KopterRegression.Shots");
        shotProbe.Patch(AccessTools.Method(typeof(Projectile),"Fire",null,null),null,new HarmonyMethod(AccessTools.Method(typeof(KopterTacticsRegression),"CountShot",null,null)),null,null);
        if(naturalRider)
        {
            riderCrushed=false; riderDamage="none";
            shotProbe.Patch(AccessTools.Method(typeof(Mook),"Damage",null,null),null,new HarmonyMethod(AccessTools.Method(typeof(KopterTacticsRegression),"RiderDamage",null,null)),null,null);
        }
        if(!naturalBurt) hero.enabled=false;
        hero.health=500; hero.fire=hero.special=false; hero.xI=hero.yI=0f;
        site=new Vector3(640,704,0); hero.SetPosition(naturalBurt?new Vector3(640,128,0):site+new Vector3(152,naturalAttack?-60f:-12f,0));
        if(naturalLoop) { site=new Vector3(2494,470,0); hero.SetPosition(new Vector3(2384,332.7143f,0)); }
        Type units=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("RocketLib.Utils.UnitTypes")).First(t=>t!=null);
        Unit prefab=(Unit)units.GetMethod("GetUnitPrefab").Invoke(null,new object[]{Enum.Parse(units.Assembly.GetType("RocketLib.Utils.UnitType"),"Terrorkopter"),-1,false});
        Vector3 spawn=naturalBurt?new Vector3(hero.X+48f,hero.Y+6.5f,0f):site;
        body=(Mookopter)UnityEngine.Object.Instantiate(prefab,spawn,Quaternion.identity); fixtures.Add(body.gameObject);
        if(naturalBurt && Map.units!=null && !Map.units.Contains(body))Map.RegisterUnit(body,false);
        Owners(PID.MyID); body.health=body.maxHealth=naturalBurt?5000:500; ai=body.GetComponent<MookopterPolyAI>();
        if(naturalRider)
        {
            Place(new Vector3(640,260,0));
            hero.SetPosition(new Vector3(body.X+20,body.Y+14,0));
        }
        naturalActive=true; naturalResult=naturalBurt?"running player Burt skill sample":"running natural Update sample";
        GameObject runner=new GameObject("KopterRegression.Natural"); fixtures.Add(runner); runner.AddComponent<NaturalWindow>();
        ScriptContext.Logger(naturalResult+" sampleHero="+hero.GetType()+" loaded="+typeof(Plugin).Assembly.GetName().Version+" aircraft="+body.transform.position+" player="+hero.transform.position);
    }
    public sealed class NaturalWindow : MonoBehaviour
    {
        private float began, next; private bool moved, outside, reached, attacked, sampledPlatform; private int samples;
        private bool crossed, movingObserved, bounded=true; private int facing, turns; private float maxGap;
        private readonly Dictionary<Projectile,float> shots=new Dictionary<Projectile,float>();
        private float seen=-1f, requested=-1f, firstShot=-1f, explosionAt=-1f, nextThreat; private int shotCount, crossings, useful, evasiveSamples, evasiveShots;
        private bool displaced;
        private bool initialOverlap;
        private bool burtTargeted, burtMissile, burtNear, burtEvading;
        private int burtMissiles, burtEvadeFrames;
        private float burtFirstMissile=-1f, burtFirstNear=-1f, burtFirstEvade=-1f;
        private Vector3 burtFirstEvadePosition;
        private float riderStartY, riderPeak, riderSpeed;
        private bool riderPulled;
        private int burstRound, burstShots, burstLimit;
        private bool burstWatching;
        private float burstBegan, burstEnded=-100f;
        private Vector3 burstPosition;
        private GameObject burstCover;
        private void Start(){began=Time.time;}
        private void Update()
        {
            float elapsed=Time.time-began;
            if(naturalBurst){Burst(elapsed);return;}
            if(naturalBurt){BurtSkill(elapsed);return;}
            if(naturalStuck){Stuck(elapsed);return;}
            if(naturalRider){Rider(elapsed);return;}
            if(naturalAttack){Attack(elapsed);return;}
            if(naturalChase){Chase(elapsed);return;}
            if(naturalLoop)
            {
                if(Time.time<next)return;next=Time.time+0.1f;samples++;
                reached|=Mathf.Abs(body.Y-hero.Y)<64f && Mathf.Abs(body.X-hero.X)<280f;
                attacked|=body.weapon.IsFiring();
                naturalResult="live-map loop elapsed="+elapsed.ToString("F1")+" pos="+body.transform.position+" reached="+reached+" attack="+attacked;
                if(samples%20==0)
                {
                    object p=Plan(),m=((IDictionary)GetStatic(boss,"Observations"))[body];
                    ScriptContext.Logger(naturalResult+" face="+body.facingDirection+" canFire="+body.CanFire()+" gunFrame="+body.weapon.frame+" visible="+(m==null?null:Get(m,"Visible"))+" goal="+(p==null?null:Get(p,"Goal"))+" approach="+(p==null?null:Get(p,"Approach"))+" active="+(p==null?null:Get(p,"Approaching"))+" muzzle="+Call(control,"Muzzle",body));
                }
                if(elapsed>=20f) { naturalResult=(reached && attacked?"PASS ":"FAIL ")+naturalResult+" samples="+samples;ScriptContext.Logger(naturalResult);CleanupNatural(); }
                return;
            }
            if(!naturalActive || Time.time<next)return; next=Time.time+0.25f;
            object memory=((IDictionary)GetStatic(boss,"Observations"))[body];
            if(!moved && elapsed>1f && memory!=null && (int)Get(memory,"Player")==0)
            {
                GameObject roof=new GameObject("KopterRegression.NaturalRoof"); fixtures.Add(roof); roof.layer=LayerMask.NameToLayer("Ground");
                if(naturalPlatform) site=new Vector3(body.X,body.Y,0);
                roof.transform.position=site+(naturalPlatform?new Vector3(51,-29,0):new Vector3(96,-96,0));
                roof.AddComponent<BoxCollider>().size=naturalPlatform?new Vector3(96,32,64):new Vector3(256,20,6);
                hero.SetPosition(site+(naturalPlatform?new Vector3(-153,-189,0):new Vector3(100,-480,0)));
                Physics.SyncTransforms(); Set(memory,"SeenAt",Time.time-100f); moved=true;
                if(naturalPlatform){Entry(body,"RunStanding"); sampledPlatform=(float)Get(body,"groundHeight")>site.y-14f;}
            }
            if(moved)
            {
                outside |= !SortOfFollow.IsItSortOfVisible(body.X,body.Y,160f,128f);
                reached |= Mathf.Abs(body.Y-hero.Y)<64f && Mathf.Abs(body.X-hero.X)<260f;
                attacked |= (bool)Get(body,"fire") || (bool)Get(body,"special") || body.weapon.IsFiring(); samples++;
                naturalResult="natural elapsed="+elapsed.ToString("F1")+" aircraft="+body.transform.position+" hero="+hero.transform.position+" active="+body.enabled+"/"+ai.enabled+" senseAge="+(memory==null?-1:Time.time-(float)Get(memory,"TrackedAt"))+" outside="+outside+" reached="+reached+" attack="+attacked+" platform="+sampledPlatform;
            }
            if(elapsed>=120f)
            {
                bool pass=moved && (naturalPlatform?sampledPlatform:outside) && reached && attacked && body.enabled && ai.enabled;
                naturalResult=(pass?"PASS ":"FAIL ")+naturalResult+" samples="+samples; ScriptContext.Logger(naturalResult); CleanupNatural();
            }
        }
        private void Burst(float elapsed)
        {
            TankChaingun gun=(TankChaingun)body.weapon;
            if(!burstWatching && gun.IsFiring())
            {
                burstWatching=true;burstShots=nativeShots;burstLimit=gun.chainGunFireLimit;burstBegan=Time.time;burstPosition=body.transform.position;
                if(burstRound>0 && Time.time-burstEnded<settings.KopterAttackCooldown-0.06f){EndBurst(false,"post-burst cooldown was skipped");return;}
                if(burstRound==2)
                {
                    burstCover=new GameObject("KopterRegression.BurstCover");fixtures.Add(burstCover);burstCover.layer=LayerMask.NameToLayer("Ground");
                    burstCover.transform.position=body.transform.position+new Vector3(body.facingDirection*112f,0,0);burstCover.AddComponent<BoxCollider>().size=new Vector3(8,160,64);Physics.SyncTransforms();
                }
            }
            if(burstWatching)
            {
                float age=Time.time-burstBegan;
                // Only the disabled player's controlled trajectory changes; the gun and aircraft use normal Update.
                float y=burstPosition.y-12f+(burstRound==0?80f:burstRound==1?-80f:0f);
                hero.SetPosition(new Vector3(burstPosition.x+(burstRound==1?-120f:152f),y,0));
                hero.xI=0f;hero.yI=burstRound==0?180f:burstRound==1?-270f:0f;
                if(!gun.IsFiring() && gun.frame==0)
                {
                    int actual=nativeShots-burstShots;float movement=Vector3.Distance(body.transform.position,burstPosition);
                    float interval=actual>1?(nativeShotTimes[nativeShots-1]-nativeShotTimes[burstShots])/(actual-1):0f;
                    float first=actual>0?nativeShotTimes[burstShots]-burstBegan:-1f;
                    ScriptContext.Logger("BURST round="+burstRound+" native="+actual+" configured="+burstLimit+" movement="+movement.ToString("F2")+" first="+first.ToString("F3")+" interval="+interval.ToString("F3")+" total="+age.ToString("F3")+" cooldown="+Get(gun,"fireDelay"));
                    if(actual!=burstLimit || movement<=1f || Mathf.Abs(interval-0.07f)>0.04f || age>3f || Mathf.Abs((float)Get(gun,"fireDelay")-settings.KopterAttackCooldown)>0.1f)
                    {EndBurst(false,"incomplete burst, absent flight or changed native timing");return;}
                    burstEnded=Time.time;burstRound++;burstWatching=false;
                    if(burstCover!=null){UnityEngine.Object.DestroyImmediate(burstCover);burstCover=null;Physics.SyncTransforms();}
                    if(burstRound==3){EndBurst(true,"three complete moving bursts: high target, falling/crossed target, temporary cover");return;}
                    hero.xI=hero.yI=0f;hero.SetPosition(new Vector3(body.X+body.facingDirection*152f,((Vector3)Call(control,"Muzzle",body)).y-8f,0));
                }
            }
            naturalResult="moving full bursts elapsed="+elapsed.ToString("F1")+" completed="+burstRound+" native="+nativeShots;
            if(elapsed>=20f)EndBurst(false,"bounded 20-second sample did not complete three bursts");
        }
        private void EndBurst(bool pass,string reason)
        {
            naturalResult=(pass?"PASS ":"FAIL ")+reason+" completed="+burstRound+" actualProjectiles="+nativeShots;
            ScriptContext.Logger(naturalResult);CleanupNatural();
        }
        private void Stuck(float elapsed)
        {
            if(!naturalActive)return;
            if(!moved && elapsed>0.5f && Plan()!=null)
            {
                site=new Vector3(body.X,body.Y,0);
                GameObject brick=new GameObject("KopterRegression.NaturalEmbeddedCorner");fixtures.Add(brick);brick.layer=LayerMask.NameToLayer("Ground");
                brick.transform.position=site+new Vector3(0,22,0);brick.AddComponent<BoxCollider>().size=new Vector3(16,16,64);
                hero.SetPosition(site+new Vector3(152,-100,0));Physics.SyncTransforms();
                initialOverlap=!(bool)Call(control,"Clear",body,site,site,Call(boss,"BodyBounds",body));moved=true;
            }
            if(moved)reached|=(body.transform.position-site).sqrMagnitude>48f*48f;
            naturalResult="stuck Update elapsed="+elapsed.ToString("F1")+" overlap="+initialOverlap+" escaped="+reached+" nativeShots="+nativeShots+" delta="+(body.transform.position-site)+" active="+body.enabled+"/"+ai.enabled+" loaded="+typeof(Plugin).Assembly.GetName().Version;
            if(elapsed>=10f)
            {
                if(!reached || nativeShots==0)
                    ScriptContext.Logger("stuck final goal="+Get(Plan(),"Goal")+" aim="+Get(Plan(),"Aim")+" target="+Get(body,"kopterTargetX")+","+Get(body,"kopterTargetY")+" velocity="+body.xI+","+body.yI+" ground="+Get(body,"groundHeight")+" state="+body.actionState+" evading="+Get(Plan(),"Evading")+" flags="+Get(Plan(),"Flags")+" weapon="+body.weapon.enabled+"/"+body.weapon.health+"/"+body.weapon.IsFiring()+" hero="+hero.transform.position+"/"+hero.health);
                naturalResult=(initialOverlap && reached && nativeShots>0 && body.enabled && ai.enabled?"PASS ":"FAIL ")+naturalResult;
                ScriptContext.Logger(naturalResult);CleanupNatural();
            }
        }
        private void Chase(float elapsed)
        {
            if(!naturalActive)return;
            object memory=((IDictionary)GetStatic(boss,"Observations"))[body];
            if(!moved && elapsed>1f && memory!=null && (int)Get(memory,"Player")==0){moved=true;facing=body.facingDirection;}
            if(moved)hero.SetPosition(hero.transform.position+Vector3.right*(elapsed<8f?110f:-110f)*Time.deltaTime);
            if(!crossed && elapsed>12f){hero.SetPosition(new Vector3(body.X-100f,hero.Y,0));crossed=true;}
            if(Time.time<next)return;next=Time.time+0.1f;samples++;
            float gap=Mathf.Abs(body.X-hero.X);
            if(moved && body.facingDirection!=facing){turns++;facing=body.facingDirection;}
            if(memory!=null)movingObserved|=Mathf.Abs(((Vector3)Get(memory,"Velocity")).x)>80f;
            if(elapsed>4f && (elapsed<12f || elapsed>15f)){bounded&=gap<240f;maxGap=Mathf.Max(maxGap,gap);}
            attacked|=body.weapon.IsFiring();
            naturalResult="moving Update elapsed="+elapsed.ToString("F1")+" gap="+gap.ToString("F1")+" maxGap="+maxGap.ToString("F1")+" turns="+turns+" sensedMotion="+movingObserved+" attack="+attacked;
            if(elapsed>=18f)
            {
                bool pass=moved && crossed && movingObserved && bounded && turns==1 && body.facingDirection<0 && attacked && body.enabled && ai.enabled;
                naturalResult=(pass?"PASS ":"FAIL ")+naturalResult+" samples="+samples;ScriptContext.Logger(naturalResult);CleanupNatural();
            }
        }
        private void Attack(float elapsed)
        {
            if(!naturalActive)return;
            // Controlled walking, reversal, jumps and one crossing; AI, weapon and
            // movement run their normal Updates. No observation velocity injection.
            float vx=elapsed<6f?100f:-100f;
            float jump=elapsed%3f; float lift=jump<0.6f?180f*jump-300f*jump*jump:0f;
            hero.SetPosition(new Vector3(hero.X+vx*Time.deltaTime,site.y-60f+lift,0));
            hero.xI=vx; hero.yI=jump<0.6f?180f-600f*jump:0f;
            object plan=Plan(); bool evading=plan!=null && (bool)Get(plan,"Evading");
            if(naturalEvasion)
            {
                hero.fire=true;hero.transform.localScale=new Vector3(body.X>hero.X?1:-1,1,1);if(evading)evasiveSamples++;
                if(elapsed>1f && elapsed>=nextThreat)
                {
                    nextThreat=elapsed+0.4f;
                    ProjectileController.SpawnProjectileLocally(((TankChaingun)body.weapon).projectile,hero,body.X+8f,body.Y+100f,0f,-250f,hero.playerNum);
                }
            }
            if(!crossed && elapsed>10f){hero.SetPosition(new Vector3(body.X-110f,hero.Y,0));crossed=true;}
            object memory=((IDictionary)GetStatic(boss,"Observations"))[body];
            if(seen<0f && memory!=null && (bool)Get(memory,"Visible"))seen=elapsed;
            if(requested<0f && body.weapon.IsFiring())requested=elapsed;
            foreach(Projectile p in Map.projectiles)
            {
                if(p==null || p.firedBy!=body.weapon || shots.ContainsKey(p))continue;
                shots[p]=p.X-hero.X; shotCount++; if(evading)evasiveShots++; if(firstShot<0f)firstShot=elapsed;
            }
            foreach(Projectile p in shots.Keys.ToArray())
            {
                if(p==null)continue; float delta=p.X-hero.X;
                if(shots[p]*delta<0f){crossings++; if(Mathf.Abs(p.Y-hero.Y-8f)<16f)useful++;}
                shots[p]=delta;
            }
            samples++;
            naturalResult="attack Update elapsed="+elapsed.ToString("F1")+" seen="+seen.ToString("F2")+" request="+requested.ToString("F2")+" firstShot="+firstShot.ToString("F2")+" shots="+shotCount+" crossings="+crossings+" useful="+useful+" healthLost="+(500-hero.health)+" gap="+Mathf.Abs(body.X-hero.X).ToString("F1")+" evasiveFrames="+evasiveSamples+" evasiveShots="+evasiveShots+" native="+nativeShots+" nativeEvading="+nativeEvasiveShots;
            if(elapsed>=15f){ScriptContext.Logger(naturalResult+" samples="+samples+" loaded="+typeof(Plugin).Assembly.GetName().Version);CleanupNatural();}
        }
        private void Rider(float elapsed)
        {
            if(!naturalActive)return;
            if(riderCrushed || hero==null)
            {
                naturalResult=(riderCrushed && riderPulled?"PASS ":"FAIL ")+"rotor suction normal Update pulled="+riderPulled+" lethalCrush="+riderCrushed+" damage="+riderDamage+" controlled native character proxy";
                ScriptContext.Logger(naturalResult); CleanupNatural(); return;
            }
            if(elapsed<0.2f)return;
            if(!moved)
            {
                hero.enabled=true; hero.health=500;hero.actionState=ActionState.Idle;hero.xI=hero.yI=0f;hero.invulnerable=naturalHeroRider;Set(hero,"_invulnerableTime",naturalHeroRider?10f:0f);
                BoxCollider support=body.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled && !c.isTrigger && c.GetComponent<Rotors>()==null).OrderByDescending(c=>c.bounds.max.y).First();
                hero.SetPosition(new Vector3(support.bounds.center.x,support.bounds.max.y+0.1f,0));
                riderStartY=hero.Y; riderPeak=hero.Y;
                Entry(hero,"AssignGroundTransform",support.transform); moved=true;
                if(naturalHeroRider)
                {
                    object expired=Plan(); Set(expired,"Rider",hero);
                    Set(expired,"RotorTrapUntil",Time.time-0.1f); Set(expired,"NextRotorPull",Time.time-0.1f);
                }
            }
            object plan=Plan();
            riderPulled|=hero.actionState==ActionState.Jumping && hero.yI>0f && hero.yI<250f;
            reached|=naturalHeroRider?(bool)Call(control,"RotorContact",hero,((BoxCollider)Call(control,"RotorBlades",body)).bounds):hero.health<=0 && (DamageType)Get(hero,"lastDamageType")==DamageType.Crush;
            riderPeak=Mathf.Max(riderPeak,hero.Y); riderSpeed=Mathf.Max(riderSpeed,hero.yI);
            naturalResult="rotor suction Update elapsed="+elapsed.ToString("F2")+" pulled="+riderPulled+(naturalHeroRider?" bladeContact=":" crushed=")+reached+" rise="+(riderPeak-riderStartY).ToString("F1")+" peakSpeed="+riderSpeed.ToString("F0")+" health="+hero.health+" body="+body.transform.position+" rider="+hero.transform.position;
            if(reached || elapsed>=4f){naturalResult=(reached && riderPulled?"PASS ":"FAIL ")+naturalResult+(naturalHeroRider?" actual hero: expired window to protected blade contact":" controlled native character proxy");ScriptContext.Logger(naturalResult);CleanupNatural();}
        }
        private void BurtSkill(float elapsed)
        {
            if(!naturalActive)return;
            BroGummer burt=hero as BroGummer;
            bool locked=burt.targettedUnits!=null && burt.targettedUnits.Contains(body);
            if(locked && !burtTargeted)ScriptContext.Logger("BURT LOCK elapsed="+elapsed.ToString("F2")+" aircraft="+body.transform.position+" targetedUnits="+burt.targettedUnits.Count);
            burtTargeted|=locked;
            foreach(BulletGuidedRobrocop missile in UnityEngine.Object.FindObjectsOfType<BulletGuidedRobrocop>())
            {
                if(missile==null || !missile.isBroGummerBullet || missile.targetUnits==null || !missile.targetUnits.Contains(body))continue;
                if(!burtMissile){burtFirstMissile=elapsed;burtMissiles++;ScriptContext.Logger("BURT MISSILE elapsed="+elapsed.ToString("F2")+" firedBy="+(missile.firedBy==null?"null":missile.firedBy.name)+" missile="+missile.transform.position+" aircraft="+body.transform.position);}
                burtMissile=true;
                float distance=Vector3.Distance(new Vector3(missile.X,missile.Y,0f),new Vector3(body.X,body.Y,0f));
                if(distance<420f && !burtNear){burtNear=true;burtFirstNear=elapsed;ScriptContext.Logger("BURT NEAR elapsed="+elapsed.ToString("F2")+" distance="+distance.ToString("F1"));}
            }
            object plan=Plan();
            if(burtNear && plan!=null && (bool)Get(plan,"Evading")){burtEvading=true;burtEvadeFrames++;if(burtFirstEvade<0f){burtFirstEvade=elapsed;burtFirstEvadePosition=body.transform.position;ScriptContext.Logger("BURT EVADE elapsed="+elapsed.ToString("F2")+" aircraft="+burtFirstEvadePosition+" goal="+Get(plan,"Goal"));}}
            if(Time.time>=next){next=Time.time+0.25f;samples++;naturalResult="Burt skill elapsed="+elapsed.ToString("F1")+" targeted="+burtTargeted+" missile="+burtMissile+" missileNear="+burtNear+" evading="+burtEvading+" evadeFrames="+burtEvadeFrames+" aircraft="+body.transform.position+" plan="+(plan==null?"none":Get(plan,"Goal").ToString());}
            if(elapsed>=24f)
            {
                naturalResult=naturalResult+" lock="+burtTargeted+" missileAt="+burtFirstMissile.ToString("F2")+" nearAt="+burtFirstNear.ToString("F2")+" evadeAt="+burtFirstEvade.ToString("F2")+" evadeStart="+burtFirstEvadePosition+" playerSpecial="+burt.usingTargetingSystem+" samples="+samples+" nativeShots="+nativeShots+" loaded="+typeof(Plugin).Assembly.GetName().Version;
                ScriptContext.Logger(naturalResult);CleanupNatural();
            }
        }
    }
    private static void CleanupNatural()
    {
        if(!naturalActive)return; naturalActive=false;
        naturalBurst=false;
        if(shotProbe!=null){shotProbe.UnpatchAll(shotProbe.Id);shotProbe=null;}
        if(naturalSavedSettings!=null){SetStatic(typeof(Plugin),"Settings",naturalSavedSettings);naturalSavedSettings=null;}
        if(priorHero!=null){HeroController.players[0].character=priorHero;if(hero!=null)UnityEngine.Object.DestroyImmediate(hero.gameObject);hero=priorHero;priorHero=null;}
        if(hero!=null){hero.invulnerable=savedInvulnerable;Set(hero,"_invulnerableTime",savedInvulnerableTime);}
        if(hero!=null){Set(hero,"groundTransform",null);hero.health=savedHealth;hero.enabled=savedEnabled;hero.transform.localScale=savedScale;hero.SetPosition(savedPosition);hero.fire=hero.special=false;hero.xI=hero.yI=0f;if(naturalBurt){hero.SpecialAmmo=savedSpecialAmmo;HeroController.SetSpecialAmmo(0,savedSpecialAmmo);}}
        if(body!=null && Map.units!=null && Map.units.Contains(body))Map.RemoveUnit(body);
        foreach(GameObject fixture in fixtures.ToArray())if(fixture!=null)UnityEngine.Object.DestroyImmediate(fixture); fixtures.Clear();
        foreach(Projectile p in UnityEngine.Object.FindObjectsOfType<Projectile>())if(!naturalProjectiles.Contains(p))UnityEngine.Object.DestroyImmediate(p.gameObject);
        foreach(Grenade g in UnityEngine.Object.FindObjectsOfType<Grenade>())if(!naturalGrenades.Contains(g))UnityEngine.Object.DestroyImmediate(g.gameObject);
        Call(boss,"Reset");
    }
    public static void Unload(){CleanupNatural();}
    private static void RiderDamage(Mook __instance, DamageType damageType, MonoBehaviour damageSender)
    {
        if(!naturalRider || __instance!=hero || riderCrushed)return;
        riderDamage=damageType+" health="+__instance.health+" sender="+(damageSender==null?"null":damageSender.name);
        riderCrushed|=damageSender==body && damageType==DamageType.Crush && __instance.health<=0;
        ScriptContext.Logger("RIDER DAMAGE "+riderDamage);
    }
    private static void CountShot(Projectile __instance)
    {
        if(body==null || __instance.firedBy!=body.weapon)return;
        nativeShotTimes.Add(Time.time);nativeShots++;object plan=Plan();if(plan!=null && (bool)Get(plan,"Evading"))nativeEvasiveShots++;
    }
    private static object Sense(){ object memory=((IDictionary)GetStatic(boss,"Observations"))[body]; if(memory!=null)Set(memory,"NextSense",0f); Physics.SyncTransforms(); return Call(boss,"Observe",body); }
    private static void Replan(object memory){ object plan=Plan(); if(plan==null){ Call(control,"Update",body,memory); plan=Plan(); } Set(plan,"NextPlan",0f); Call(control,"Update",body,memory); }
    private static object Plan(){return ((IDictionary)GetStatic(control,"Plans"))[body];}
    private static bool[] Input(){object[] args=Enumerable.Repeat((object)false,11).ToArray(); Entry(ai,"GetInput",args);return args.Cast<bool>().ToArray();}
    private static void Tick(){Tick(float.NaN);}
    private static void Tick(float velocity)
    {
        Set(body,"t",0.02f); Set(ai,"t",0.02f); Set(Plan(),"NextPlan",0f); Set(Plan(),"NextRoute",0f);
        object memory=((IDictionary)GetStatic(boss,"Observations"))[body]; Set(memory,"NextSense",0f);
        // Frozen-time movement samples supply the velocity that normal timed sensing
        // derives from successive player positions; all flight/turning stays native.
        if(!float.IsNaN(velocity))
        {
            Set(memory,"Position",new Vector3(hero.X,hero.Y,0)); Set(memory,"Aim",new Vector3(hero.X,hero.Y,0));
            Set(memory,"Velocity",new Vector3(velocity,0,0)); Set(memory,"NextSense",Time.time+100f);
        }
        Entry(body,"RunAI"); Entry(body,"RunInput"); Entry(body,"RunAnimations"); Entry(body,"RunMovement"); Physics.SyncTransforms(); Entry(body,"RunStanding");
    }
    private static void Place(Vector3 p){body.SetXY(p.x,p.y);body.transform.position=p;body.weapon.SetXY(body.weapon.transform);}
    private static void Owners(PID owner){foreach(NetworkObject component in body.GetComponentsInChildren<NetworkObject>(true))component.SetOwner(owner);}
    private static object Call(Type type,string name,params object[] args){return AccessTools.Method(type,name,null,null).Invoke(null,args);}
    private static object Entry(object value,string name,params object[] args){return AccessTools.Method(value.GetType(),name,null,null).Invoke(value,args);}
    private static object Get(object value,string name){return AccessTools.Field(value.GetType(),name).GetValue(value);}
    private static void Set(object value,string name,object arg)
    {
        if(name=="playerNum" && value is Unit){((Unit)value).playerNum=(int)arg;return;}
        AccessTools.Field(value.GetType(),name).SetValue(value,arg);
    }
    private static object GetStatic(Type type,string name){return AccessTools.Field(type,name).GetValue(null);}
    private static void SetStatic(Type type,string name,object arg){AccessTools.Field(type,name).SetValue(null,arg);}
    private static void Check(bool value,string name){if(!value)throw new Exception("FAIL "+name);passed++;ScriptContext.Logger("PASS "+name);}
}
