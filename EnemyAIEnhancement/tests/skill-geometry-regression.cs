// #name Skill Geometry Regression
// #description Shared attack geometry, devices, persistent regions and custom helper discovery; offline only.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using EnemyAIEnhancement;
public static class SkillGeometryRegression
{
    static readonly Type core=typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.SkillThreats");
    static readonly Type threats=typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.PlayerSkillThreats");
    static readonly List<GameObject> objects=new List<GameObject>();
    static int passed;
    static NaturalThreatWindow natural;
    static string naturalResult="not started";
    public static void Main()
    {
        string mode=ScriptContext.GetArg("mode","native");
        if(mode=="status"){ScriptContext.Logger(naturalResult);return;}
        if(mode=="cleanup"){Unload();return;}
        if(!Connect.IsOffline || !HeroController.PlayerIsAlive(0))throw new Exception("Offline living hero required");
        passed=0; TestVanDammeAnim hero=HeroController.players[0].character;
        if(mode=="custom") { Custom(hero); return; }
        if(mode=="natural")
        {
            if(natural!=null)throw new Exception("Natural threat sample already active");
            natural=new GameObject("SkillGeometry.Natural").AddComponent<NaturalThreatWindow>();natural.Begin(hero);return;
        }
        Vector3 old=hero.transform.position; bool enabled=hero.enabled; float speed=Time.timeScale;
        object settings=AccessTools.Field(typeof(Plugin),"Settings").GetValue(null);
        bool fire=hero.fire, special=hero.special; float xi=hero.xI,yi=hero.yI;
        try
        {
            Time.timeScale=0f;hero.enabled=false;hero.fire=hero.special=false;hero.xI=hero.yI=0f;hero.SetPosition(new Vector3(500,692,0));
            var fresh=new EnemyAIEnhancement.Settings();Call(fresh,"InitializeEnemies");AccessTools.Field(typeof(Plugin),"Settings").SetValue(null,fresh);
            Mookopter aircraft=(Mookopter)Spawn("Terrorkopter",new Vector3(640,704,0));
            Call(aircraft,"Start");Call(aircraft.weapon,"Start");aircraft.enabled=true;aircraft.invulnerable=true;
            foreach(NetworkObject component in aircraft.GetComponentsInChildren<NetworkObject>(true))component.SetOwner(PID.MyID);
            aircraft.GetComponent<MookopterPolyAI>().enabled=true;
            Mook ground=(Mook)Spawn("Mook",new Vector3(640,120,0));Call(ground,"Start");ground.enabled=true;
            foreach(Type type in new[]{typeof(Grenade),typeof(GrenadeSticky),typeof(GrenadeMolotov),typeof(GrenadeTearGas),typeof(GrenadeAirstrike),typeof(GrenadeHologram),typeof(GrenadeSummonTank)})
            {
                GameObject obj=new GameObject("SkillGeometry.Device");objects.Add(obj);Grenade grenade=(Grenade)obj.AddComponent(type);
                grenade.enabled=true;grenade.playerNum=0;grenade.life=0.2f;grenade.damage=5;grenade.range=32f;grenade.gravityM=0f;grenade.SetXY(640,704);grenade.transform.position=new Vector3(640,704,0);Map.grenades.Add(grenade);
                bool dangerous=type!=typeof(GrenadeHologram) && type!=typeof(GrenadeSummonTank);
                Check((bool)Static(core,"Dangerous",grenade)==dangerous,type.Name+" damaging mechanism classification");
                Static(threats,"Gather",aircraft);Check((Areas().Count>0)==dangerous,type.Name+" shared aircraft areas");
                if(dangerous){grenade.SetXY(640,120);grenade.transform.position=new Vector3(640,120,0);Static(threats,"Gather",ground);Check(Areas().Count>0,type.Name+" shared ground areas");}
                grenade.playerNum=-1;Static(threats,"Gather",ground);Check(Areas().Count==0,type.Name+" rejects friendly source");
                Map.grenades.Remove(grenade);UnityEngine.Object.DestroyImmediate(obj);
            }
            foreach(Type type in new[]{typeof(FlameWallExplosion),typeof(FlashBangExplosion)})
            {
                GameObject obj=new GameObject("SkillGeometry.Grid");objects.Add(obj);obj.transform.position=new Vector3(640,704,0);
                MonoBehaviour effect=(MonoBehaviour)obj.AddComponent(type);effect.enabled=true;Call(effect,"Setup",0,hero,DirectionEnum.Any);
                IList points=(IList)AccessTools.Field(type,"activeGridPoints").GetValue(effect);points.Add(new FlashBangPoint(40,44,Time.time,1,0));
                Static(threats,"Gather",aircraft);Check(Areas().Count>0,type.Name+" active propagation beyond caster action");
                points.Clear();Static(threats,"Gather",aircraft);Check(Areas().Count==0,type.Name+" empty propagation removes threat");
                UnityEngine.Object.DestroyImmediate(obj);
            }
            GameObject zoneObj=new GameObject("SkillGeometry.ReturnZone");objects.Add(zoneObj);
            ProjectileReturnZone zone=zoneObj.AddComponent<ProjectileReturnZone>();zone.SetXY(640,704);zoneObj.transform.position=new Vector3(640,704,0);zone.playerNum=0;zone.life=1f;
            ProjectileController.RegisterReturnZone(zone);Static(threats,"Gather",aircraft);Check(Areas().Count>0,"return zone native registry");
            zone.life=0f;AccessTools.Field(typeof(ProjectileReturnZone),"deathGrace").SetValue(zone,0f);Static(threats,"Gather",aircraft);Check(Areas().Count==0,"expired return zone removed");
            ProjectileController.RemoveReturnZone(zone);UnityEngine.Object.DestroyImmediate(zoneObj);
            Static(core,"Reset");Map.HitUnits(hero,hero,0,1,DamageType.Melee,12f,740f,680f,0f,0f,true,false);
            Static(threats,"Gather",aircraft);Check(Areas().Count>0,"Map.HitUnits publishes actual attack query");
            Static(core,"Reset");Map.HitUnits(hero,hero,0,0,DamageType.Melee,12f,740f,680f,0f,0f,true,false);
            Static(threats,"Gather",aircraft);Check(Areas().Count==0,"zero damage has no generic attack area");
            LifecycleChecks(hero, aircraft, fresh);
            Broden prefab=Resources.FindObjectsOfTypeAll<Broden>().First();Broden rush=(Broden)UnityEngine.Object.Instantiate(prefab,new Vector3(700,704,0),Quaternion.identity);objects.Add(rush.gameObject);
            foreach(MonoBehaviour c in rush.GetComponentsInChildren<MonoBehaviour>(true))c.enabled=false;
            rush.health=10;rush.playerNum=0;rush.xI=240f;AccessTools.Field(typeof(Broden),"specialAttackDashTime").SetValue(rush,0.4f);
            HeroController.players[0].character=rush;Static(threats,"Gather",aircraft);Check(Areas().Count>0,"timer rush recognized after usingSpecial clears");
            AccessTools.Field(typeof(Broden),"specialAttackDashTime").SetValue(rush,0f);Static(threats,"Gather",aircraft);Check(Areas().Count==0,"ended rush removes action threat");HeroController.players[0].character=hero;
            HeroController.players[0].character=rush;AccessTools.Field(typeof(TestVanDammeAnim),"dashTime").SetValue(rush,1000f);
            Static(threats,"Gather",aircraft);Check(Areas().Count==0,"ordinary dash start timestamp is not an active attack");
            AccessTools.Field(typeof(TestVanDammeAnim),"airdashTime").SetValue(rush,0.3f);
            Static(threats,"Gather",aircraft);Check(Areas().Count>0,"native airdash countdown remains recognized");
            AccessTools.Field(typeof(TestVanDammeAnim),"airdashTime").SetValue(rush,0f);
            Static(threats,"Gather",aircraft);Check(Areas().Count==0,"ended airdash ignores stale ordinary dash timestamp");HeroController.players[0].character=hero;
            ScriptContext.Logger("PASS "+passed+" shared skill geometry checks; loaded="+typeof(Plugin).Assembly.GetName().Version);
        }
        finally
        {
            HeroController.players[0].character=hero;
            foreach(GameObject obj in objects)if(obj!=null)UnityEngine.Object.DestroyImmediate(obj);objects.Clear();
            hero.SetPosition(old);hero.enabled=enabled;hero.fire=fire;hero.special=special;hero.xI=xi;hero.yI=yi;
            AccessTools.Field(typeof(Plugin),"Settings").SetValue(null,settings);Static(core,"Reset");Time.timeScale=speed;
        }
    }
    static void LifecycleChecks(TestVanDammeAnim hero, Mookopter aircraft, EnemyAIEnhancement.Settings settings)
    {
        Type kopter=typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.KopterController");
        Type boss=typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.BossController");
        GameObject crateObj=new GameObject("SkillGeometry.BurningBlock");objects.Add(crateObj);
        Block crate=crateObj.AddComponent<Block>();crate.enabled=true;crate.flamable=true;crate.burnTime=7f;crate.destroyed=true;crate.health=0;
        crate.SetXY(640,696);crateObj.transform.position=new Vector3(640,696,0);Static(core,"Register",crate);
        Static(threats,"Gather",aircraft);Check(Areas().Count==0,"destroyed block with residual burnTime has no ghost fire");
        crate.destroyed=false;crate.health=20;Static(threats,"Gather",aircraft);Check(Areas().Count>0,"intact burning block remains dangerous");
        crate.burnTime=0f;Static(threats,"Gather",aircraft);Check(Areas().Count==0,"extinguished block removes fire danger");UnityEngine.Object.DestroyImmediate(crateObj);
        float damageScale=0f;Static(core,"Reset");
        Map.WhipUnits(hero,hero,0,5,DamageType.Normal,60f,5f,1,640f,704f,50f,55f,true,true,true,ref damageScale);
        Static(threats,"Gather",aircraft);Check(Areas().Cast<Bounds>().Any(b=>b.Contains(new Vector3(640,704,0))),"native WhipUnits exposes its actual rectangle");
        Check((bool)Static(kopter,"IncomingProjectile",aircraft),"actual whip window is urgent before next response interval");
        Call(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,false);
        Check(!(bool)Static(kopter,"IncomingProjectile",aircraft),"evasion switch excludes the whip window");
        Call(settings,"Set",EnemyId.Terrorkopter,Enhancement.Evasion,true);
        foreach(object trace in (IEnumerable)AccessTools.Field(core,"traces").GetValue(null))AccessTools.Field(trace.GetType(),"Expires").SetValue(trace,Time.time-0.01f);
        Static(threats,"Gather",aircraft);Check(Areas().Count==0,"whip expires after its short attack window");
        Map.WhipUnits(hero,hero,-1,5,DamageType.Normal,60f,5f,1,640f,704f,50f,55f,true,true,true,ref damageScale);
        Static(threats,"Gather",aircraft);Check(Areas().Count==0,"friendly whip source is ignored");
        Predabro prefab=Resources.FindObjectsOfTypeAll<Predabro>().First();
        Predabro corpse=(Predabro)UnityEngine.Object.Instantiate(prefab,new Vector3(600,704,0),Quaternion.identity);objects.Add(corpse.gameObject);
        foreach(MonoBehaviour component in corpse.GetComponentsInChildren<MonoBehaviour>(true))component.enabled=false;
        corpse.enabled=true;corpse.SetXY(600,704);corpse.health=0;corpse.playerNum=0;corpse.actionState=ActionState.Dead;
        AccessTools.Field(typeof(Predabro),"selfDestructed").SetValue(corpse,false);Static(core,"Register",corpse);
        Check(Harmony.GetPatchInfo(AccessTools.Method(typeof(Predabro),"Death")).Postfixes.Any(p=>p.owner=="GJKen.EnemyAIEnhancement"),"native death registers the pending blast source");
        HeroController.players[0].character=null;Static(threats,"Gather",aircraft);
        Check((float)Static(core,"BlastClearance",new Bounds(new Vector3(732,704,0),Vector3.zero))<0f,"133px native damage radius survives an empty player slot");
        Check((float)Static(core,"BlastClearance",new Bounds(new Vector3(734,704,0),Vector3.zero))>0f,"outer knock-only region is outside the damage circle");
        Check((float)Static(core,"BlastClearance",new Bounds(new Vector3(732,836,0),Vector3.zero))>0f,"blast geometry excludes square corners outside the circle");
        Check((bool)Static(kopter,"IncomingProjectile",aircraft),"dead player's countdown is an urgent threat without a target");
        aircraft.GetComponent<MookopterPolyAI>().mentalState=MentalState.Idle;
        object memory=Static(boss,"Observe",aircraft);Static(kopter,"Update",aircraft,memory);
        object plan=((IDictionary)AccessTools.Field(kopter,"Plans").GetValue(null))[aircraft];
        Check(plan!=null && (bool)AccessTools.Field(plan.GetType(),"Evading").GetValue(plan) &&
            (Vector3)AccessTools.Field(plan.GetType(),"Goal").GetValue(plan)!=new Vector3(aircraft.X,aircraft.Y,0),"idle helicopter plans an actual escape from a pending corpse blast");
        HeroController.players[0].character=hero;Static(threats,"Gather",aircraft);
        Check(!float.IsPositiveInfinity((float)Static(core,"BlastClearance",new Bounds(new Vector3(600,704,0),Vector3.zero))),"respawned player does not replace the old danger source");
        AccessTools.Field(typeof(Predabro),"selfDestructed").SetValue(corpse,true);Static(threats,"Gather",aircraft);
        Check(float.IsPositiveInfinity((float)Static(core,"BlastClearance",new Bounds(new Vector3(600,704,0),Vector3.zero))),"completed explosion leaves no persistent visual danger");
        AccessTools.Field(typeof(Predabro),"selfDestructed").SetValue(corpse,false);corpse.actionState=ActionState.Idle;Static(threats,"Gather",aircraft);
        Check(float.IsPositiveInfinity((float)Static(core,"BlastClearance",new Bounds(new Vector3(600,704,0),Vector3.zero))),"non-counting body is not an armed corpse");
        UnityEngine.Object.DestroyImmediate(corpse.gameObject);Static(boss,"Reset");Static(core,"Reset");
    }
    static void Custom(TestVanDammeAnim hero)
    {
        Static(core,"Discover",hero);int count=0;
        foreach(DictionaryEntry pair in (IDictionary)AccessTools.Field(core,"queries").GetValue(null))
        {
            MethodInfo method=(MethodInfo)pair.Key;if(method.DeclaringType.Assembly!=hero.GetType().Assembly)continue;
            Check(Harmony.GetPatchInfo(method).Prefixes.Concat(Harmony.GetPatchInfo(method).Transpilers).Any(p=>p.owner=="GJKen.EnemyAIEnhancement"),"automatically hooked "+method.DeclaringType.Name+"."+method.Name);count++;
        }
        Check(count>0,"custom helper discovered through rectangle contract");
        Type combat=hero.GetType().Assembly.GetType("JotabroMod.PunchCombat");
        float speed=Time.timeScale, xi=hero.xI,yi=hero.yI; bool enabled=hero.enabled;Vector3 old=hero.transform.position;
        try
        {
            Time.timeScale=0f;hero.enabled=false;hero.xI=hero.yI=0f;hero.SetPosition(new Vector3(500,692,0));Static(core,"Reset");
            Mookopter aircraft=(Mookopter)Spawn("Terrorkopter",new Vector3(640,704,0));
            Call(aircraft,"Start");Call(aircraft.weapon,"Start");aircraft.enabled=true;
            Vector2 center=new Vector2(740,700);
            if(combat!=null) combat.GetMethod("Hit",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{hero,new Vector2(hero.X,hero.Y+8),center,12f,12f,1000f,1,DamageType.Melee,0f,0f,false,new HashSet<object>(),false,false,false,false});
            else
            {
                center=new Vector2(hero.X+hero.Direction*9f,hero.Y+8f);
                hero.GetType().Assembly.GetType("MichaelBroMod.KnifeCombat").GetMethod("Strike",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{hero,1,false,new HashSet<object>()});
            }
            Static(threats,"Gather",aircraft);
            Check(Areas().Cast<Bounds>().Any(b=>b.Contains(new Vector3(center.x,center.y,0))),combat!=null?"actual remote fist query publishes its center beyond caster":"local attack sphere publishes actual knife sweep");
            Static(core,"Reset");Static(threats,"Gather",aircraft);Check(Areas().Count==0,"custom traces clear without phantom regions");
        }
        finally
        {
            foreach(GameObject obj in objects)if(obj!=null)UnityEngine.Object.DestroyImmediate(obj);objects.Clear();
            hero.enabled=enabled;hero.xI=xi;hero.yI=yi;hero.SetPosition(old);Time.timeScale=speed;Static(core,"Reset");
        }
        ScriptContext.Logger("PASS "+passed+" custom discovery checks for "+hero.GetType().Name);
    }
    public sealed class NaturalThreatWindow:MonoBehaviour
    {
        TestVanDammeAnim hero;Mookopter aircraft;IndianaBrones whip;Predabro corpse;
        object settings;Vector3 old,origin;bool oldEnabled,oldFire,oldSpecial;float oldXI,oldYI,began,nextWhip,phaseAt;
        int phase,whips,evadeFrames;float peakMove,initialClearance;bool pending,escaped,exploded,finished;
        readonly List<GameObject> owned=new List<GameObject>();
        readonly Type kopter=typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.KopterController");
        readonly Type boss=typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.BossController");
        public void Begin(TestVanDammeAnim player)
        {
            hero=player;old=hero.transform.position;oldEnabled=hero.enabled;oldFire=hero.fire;oldSpecial=hero.special;oldXI=hero.xI;oldYI=hero.yI;
            settings=AccessTools.Field(typeof(Plugin),"Settings").GetValue(null);
            var fresh=new EnemyAIEnhancement.Settings();Call(fresh,"InitializeEnemies");
            Call(fresh,"Set",EnemyId.Terrorkopter,Enhancement.Attack,false);Call(fresh,"Set",EnemyId.Terrorkopter,Enhancement.Pursuit,false);Call(fresh,"Set",EnemyId.Terrorkopter,Enhancement.Reaction,false);
            Call(fresh,"SetValue",EnemyId.Terrorkopter,Enhancement.ResponseTime,1f);AccessTools.Field(typeof(Plugin),"Settings").SetValue(null,fresh);
            hero.enabled=false;hero.fire=hero.special=false;hero.xI=hero.yI=0f;hero.SetPosition(new Vector3(384,128,0));
            origin=new Vector3(640,704,0);aircraft=(Mookopter)Spawn("Terrorkopter",origin);objects.Remove(aircraft.gameObject);owned.Add(aircraft.gameObject);
            Call(aircraft,"Start");Call(aircraft.weapon,"Start");aircraft.enabled=true;aircraft.health=aircraft.maxHealth=500;
            foreach(NetworkObject component in aircraft.GetComponentsInChildren<NetworkObject>(true))component.SetOwner(PID.MyID);
            aircraft.GetComponent<MookopterPolyAI>().enabled=true;aircraft.GetComponent<MookopterPolyAI>().mentalState=MentalState.Idle;
            whip=(IndianaBrones)UnityEngine.Object.Instantiate(Resources.FindObjectsOfTypeAll<IndianaBrones>().First(),new Vector3(600,696,0),Quaternion.identity);owned.Add(whip.gameObject);
            foreach(MonoBehaviour component in whip.GetComponentsInChildren<MonoBehaviour>(true))component.enabled=false;
            whip.SetPosition(new Vector3(600,696,0));whip.playerNum=0;whip.health=100;whip.transform.localScale=Vector3.one;
            AccessTools.Field(typeof(IndianaBrones),"whipHitPoint").SetValue(whip,new Vector3(728,704,0));
            if(Map.units!=null && !Map.units.Contains(aircraft))Map.RegisterUnit(aircraft,false);
            Static(boss,"Reset");Static(core,"Reset");began=Time.time;naturalResult="running native whip and corpse countdown with normal aircraft Update";ScriptContext.Logger(naturalResult);
        }
        void Update()
        {
            if(finished)return;
            try
            {
                float elapsed=Time.time-began;
                object plan=((IDictionary)AccessTools.Field(kopter,"Plans").GetValue(null))[aircraft];
                if(plan!=null && (bool)AccessTools.Field(plan.GetType(),"Evading").GetValue(plan))evadeFrames++;
                if(phase==0)
                {
                    if(elapsed<1.2f && Time.time>=nextWhip){Call(whip,"UseWhip");whips++;nextWhip=Time.time+0.12f;}
                    peakMove=Mathf.Max(peakMove,Vector3.Distance(origin,aircraft.transform.position));
                    if(elapsed<1.7f)return;
                    if(peakMove<8f || evadeFrames==0)throw new Exception("native whip did not cause actual evasive movement");
                    Static(threats,"Gather",aircraft);if(Areas().Count!=0)throw new Exception("whip window did not expire");
                    ScriptContext.Logger("PASS native Indiana UseWhip movement="+peakMove.ToString("F2")+" evadeFrames="+evadeFrames+" attacks="+whips+" expired=true");
                    UnityEngine.Object.DestroyImmediate(whip.gameObject);
                    origin=new Vector3(640,176,0);aircraft.SetXY(origin.x,origin.y);aircraft.transform.position=origin;aircraft.xI=aircraft.yI=0f;
                    AccessTools.Field(typeof(Mookopter),"kopterTargetX").SetValue(aircraft,origin.x);AccessTools.Field(typeof(Mookopter),"kopterTargetY").SetValue(aircraft,origin.y);
                    aircraft.weapon.SetXY(aircraft.weapon.transform);aircraft.GetComponent<MookopterPolyAI>().mentalState=MentalState.Idle;
                    corpse=(Predabro)UnityEngine.Object.Instantiate(Resources.FindObjectsOfTypeAll<Predabro>().First(),new Vector3(700,128,0),Quaternion.identity);owned.Add(corpse.gameObject);
                    foreach(NetworkObject component in corpse.GetComponentsInChildren<NetworkObject>(true))component.SetOwner(PID.MyID);
                    corpse.playerNum=0;corpse.health=100;corpse.fire=corpse.special=false;
                    AccessTools.Field(typeof(BroBase),"player").SetValue(corpse,HeroController.players[0]);
                    AccessTools.Field(typeof(TestVanDammeAnim),"hasReportedKill").SetValue(corpse,true);
                    Static(boss,"Reset");Static(core,"Reset");phase=1;phaseAt=Time.time;evadeFrames=0;return;
                }
                if(phase==1)
                {
                    if(Time.time-phaseAt<0.15f)return;
                    corpse.Death(0f,0f,new DamageObject(1,DamageType.Normal,0f,0f,corpse.X,corpse.Y,hero));
                    Static(threats,"Gather",aircraft);initialClearance=(float)Static(core,"BlastClearance",Static(boss,"BodyBounds",aircraft));
                    pending=initialClearance<0f;if(!pending)throw new Exception("corpse did not register through native Death: state="+corpse.actionState+" enabled="+corpse.enabled+" active="+corpse.gameObject.activeInHierarchy+" selfDestructed="+AccessTools.Field(typeof(Predabro),"selfDestructed").GetValue(corpse)+" pos="+corpse.transform.position+" aircraft="+aircraft.transform.position+" clearance="+initialClearance+" registered="+((IEnumerable)AccessTools.Field(core,"effects").GetValue(null)).Cast<MonoBehaviour>().Contains(corpse));
                    phase=2;return;
                }
                if(corpse!=null)
                {
                    bool done=(bool)AccessTools.Field(typeof(Predabro),"selfDestructed").GetValue(corpse);
                    if(!done)
                    {
                        Static(threats,"Gather",aircraft);
                        escaped|=(float)Static(core,"BlastClearance",Static(boss,"BodyBounds",aircraft))>0f;
                    }
                    exploded|=done;
                }
                else exploded=true;
                if(exploded || elapsed>=9f)
                {
                    int beeps=corpse==null?7:(int)AccessTools.Field(typeof(Predabro),"warningBeepCount").GetValue(corpse);
                    bool controlledExplosion=!exploded;
                    if(!pending || !escaped || evadeFrames==0 || beeps<7)throw new Exception("native countdown escape incomplete pending="+pending+" escaped="+escaped+" exploded="+exploded+" beeps="+beeps+" evasion="+evadeFrames+" enabled="+(corpse!=null && corpse.enabled));
                    // This unregistered prefab cannot send its final native RPC. Complete only
                    // the native explosion method after observing all seven native warnings.
                    if(controlledExplosion)Call(corpse,"SelfDestructRPC");
                    Static(threats,"Gather",aircraft);
                    if(!float.IsPositiveInfinity((float)Static(core,"BlastClearance",Static(boss,"BodyBounds",aircraft))))throw new Exception("blast remained after native explosion");
                    naturalResult="PASS normal Update native whip and native Predabro Death/countdown: startClearance="+initialClearance.ToString("F2")+" escapedBeforeBlast="+escaped+" displacement="+Vector3.Distance(origin,aircraft.transform.position).ToString("F2")+" evasionFrames="+evadeFrames+" warnings="+beeps+" controlledFinalExplosion="+controlledExplosion+" noLingeringBlast=true";
                    ScriptContext.Logger(naturalResult);Finish();
                }
            }
            catch(Exception error){naturalResult="FAIL phase="+phase+" "+error;ScriptContext.Logger(naturalResult);Finish();}
        }
        public void Finish()
        {
            if(finished)return;finished=true;
            if(hero!=null){HeroController.players[0].character=hero;hero.SetPosition(old);hero.enabled=oldEnabled;hero.fire=oldFire;hero.special=oldSpecial;hero.xI=oldXI;hero.yI=oldYI;}
            if(aircraft!=null && Map.units!=null)Map.RemoveUnit(aircraft);
            foreach(GameObject obj in owned)if(obj!=null)UnityEngine.Object.DestroyImmediate(obj);
            AccessTools.Field(typeof(Plugin),"Settings").SetValue(null,settings);Static(core,"Reset");Static(boss,"Reset");natural=null;UnityEngine.Object.Destroy(gameObject);
        }
    }
    public static void Unload(){if(natural!=null)natural.Finish();}
    static IList Areas(){return (IList)AccessTools.Field(threats,"Areas").GetValue(null);}
    static Unit Spawn(string name,Vector3 at)
    {
        Type t=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("RocketLib.Utils.UnitTypes")).First(x=>x!=null);
        Unit prefab=(Unit)t.GetMethod("GetUnitPrefab").Invoke(null,new object[]{Enum.Parse(t.Assembly.GetType("RocketLib.Utils.UnitType"),name),-1,false});
        Unit u=(Unit)UnityEngine.Object.Instantiate(prefab,at,Quaternion.identity);objects.Add(u.gameObject);foreach(MonoBehaviour c in u.GetComponentsInChildren<MonoBehaviour>(true))c.enabled=false;return u;
    }
    static object Static(Type t,string n,params object[] a){return AccessTools.Method(t,n).Invoke(null,a);}
    static object Call(object o,string n,params object[] a){return AccessTools.Method(o.GetType(),n).Invoke(o,a);}
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);passed++;ScriptContext.Logger("PASS "+name);}
}
