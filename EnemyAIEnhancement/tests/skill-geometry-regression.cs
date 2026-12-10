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
    public static void Main()
    {
        if(!Connect.IsOffline || !HeroController.PlayerIsAlive(0))throw new Exception("Offline living hero required");
        passed=0; TestVanDammeAnim hero=HeroController.players[0].character;
        if(ScriptContext.GetArg("mode","native")=="custom") { Custom(hero); return; }
        Vector3 old=hero.transform.position; bool enabled=hero.enabled; float speed=Time.timeScale;
        object settings=AccessTools.Field(typeof(Plugin),"Settings").GetValue(null);
        bool fire=hero.fire, special=hero.special; float xi=hero.xI,yi=hero.yI;
        try
        {
            Time.timeScale=0f;hero.enabled=false;hero.fire=hero.special=false;hero.xI=hero.yI=0f;hero.SetPosition(new Vector3(500,692,0));
            var fresh=new EnemyAIEnhancement.Settings();Call(fresh,"InitializeEnemies");AccessTools.Field(typeof(Plugin),"Settings").SetValue(null,fresh);
            Mookopter aircraft=(Mookopter)Spawn("Terrorkopter",new Vector3(640,704,0));
            Call(aircraft,"Start");Call(aircraft.weapon,"Start");aircraft.enabled=true;aircraft.invulnerable=true;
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
            Broden prefab=Resources.FindObjectsOfTypeAll<Broden>().First();Broden rush=(Broden)UnityEngine.Object.Instantiate(prefab,new Vector3(700,704,0),Quaternion.identity);objects.Add(rush.gameObject);
            foreach(MonoBehaviour c in rush.GetComponentsInChildren<MonoBehaviour>(true))c.enabled=false;
            rush.health=10;rush.playerNum=0;rush.xI=240f;AccessTools.Field(typeof(Broden),"specialAttackDashTime").SetValue(rush,0.4f);
            HeroController.players[0].character=rush;Static(threats,"Gather",aircraft);Check(Areas().Count>0,"timer rush recognized after usingSpecial clears");
            AccessTools.Field(typeof(Broden),"specialAttackDashTime").SetValue(rush,0f);Static(threats,"Gather",aircraft);Check(Areas().Count==0,"ended rush removes action threat");HeroController.players[0].character=hero;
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
