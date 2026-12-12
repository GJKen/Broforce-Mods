// #name Player Skill Threat Regression
// #description Read current custom skills, audit native grenade types, or check Aquabro effect threats in the offline fixture.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EnemyAIEnhancement;
using HarmonyLib;
using UnityEngine;

public static class PlayerSkillThreatRegression
{
    private const BindingFlags F=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    private static readonly Assembly mod=typeof(Plugin).Assembly;
    private static int passed;
    public static void Main()
    {
        string mode=ScriptContext.GetArg("mode","status");
        TestVanDammeAnim hero=HeroController.players[0]==null?null:HeroController.players[0].character;
        if(mode=="status")
        {
            if(hero==null){ScriptContext.Logger("No local hero");return;}
            ScriptContext.Logger(hero.GetType().FullName+" specialInput="+hero.special+" usingSpecial="+Get(hero,"usingSpecial")+" projectiles="+Map.projectiles.Count+" grenades="+Map.grenades.Count);
            FieldInfo field=AccessTools.Field(hero.GetType(),"skillVisuals");
            if(field!=null)foreach(object effect in (IEnumerable)field.GetValue(hero))
                ScriptContext.Logger("effect kind="+Get(effect,"kind")+" age="+Get(effect,"elapsed")+" xy="+Get(effect,"x")+","+Get(effect,"y"));
            return;
        }
        if(mode=="audit")
        {
            foreach(TestVanDammeAnim prefab in Resources.FindObjectsOfTypeAll<TestVanDammeAnim>().GroupBy(p=>p.GetType()).Select(g=>g.First()))
            {
                List<string> devices=new List<string>();
                for(Type t=prefab.GetType();t!=null;t=t.BaseType)foreach(FieldInfo field in t.GetFields(F|BindingFlags.DeclaredOnly))
                {
                    if(field.IsStatic || !typeof(Grenade).IsAssignableFrom(field.FieldType))continue;
                    Grenade g=field.GetValue(prefab) as Grenade;if(g==null)continue;
                    Type gt=g.GetType(); bool supported=gt==typeof(Grenade)||gt==typeof(GrenadeSmall)||gt==typeof(GrenadeCluster);
                    devices.Add(field.Name+"="+gt.Name+" groundAvoid="+supported);
                }
                if(devices.Count>0)ScriptContext.Logger(prefab.GetType().Name+" | "+string.Join("; ",devices.ToArray()));
            }
            return;
        }
        if(!Connect.IsOffline || hero==null || hero.GetType().FullName!="AquabroMod.Aquabro")throw new Exception("Offline living Aquabro required");
        Type threats=mod.GetType("EnemyAIEnhancement.PlayerSkillThreats"), boss=mod.GetType("EnemyAIEnhancement.BossController"), control=mod.GetType("EnemyAIEnhancement.KopterController");
        IList effects=(IList)Get(hero,"skillVisuals"); Type effectType=hero.GetType().Assembly.GetType("AquabroMod.AquabroSkillVisual");
        ConstructorInfo ctor=effectType.GetConstructors(F).Single(c=>!c.IsStatic && c.GetParameters().Length==9);
        FieldInfo settingsField=typeof(Plugin).GetField("Settings",F);object saved=settingsField.GetValue(null);
        var settings=new EnemyAIEnhancement.Settings();typeof(EnemyAIEnhancement.Settings).GetMethod("InitializeEnemies",F).Invoke(settings,null);
        bool enabled=hero.enabled; Vector3 position=hero.transform.position; int health=hero.health;float time=Time.timeScale;
        bool usingSpecial=(bool)Get(hero,"usingSpecial"); var created=new List<object>(); Mookopter body=null;Mook ground=null;passed=0;
        try
        {
            settingsField.SetValue(null,settings);Time.timeScale=0f;hero.enabled=false;hero.health=500;Set(hero,"usingSpecial",false);hero.SetPosition(new Vector3(500,692,0));
            body=(Mookopter)Spawn("Terrorkopter",new Vector3(640,704,0));
            Start(body);Start(body.weapon);body.enabled=true;body.health=500;body.actionState=ActionState.Idle;body.facingDirection=1;body.transform.localScale=new Vector3(-1,1,1);Set(body,"turnFrame",0);
            MookopterPolyAI ai=body.GetComponent<MookopterPolyAI>();ai.enabled=true;ai.mentalState=MentalState.Alerted;Set(ai,"firstFrame",false);
            foreach(NetworkObject n in body.GetComponentsInChildren<NetworkObject>(true))n.SetOwner(PID.MyID);
            ground=(Mook)Spawn("Mook",new Vector3(640,120,0));Start(ground);ground.SetPosition(new Vector3(640,120,0));
            Physics.SyncTransforms();
            for(int kind=0;kind<4;kind++)
            {
                object effect=ctor.Invoke(new object[]{hero,kind,640f,680f,1f,4f,0f,1f,null});created.Add(effect);effects.Add(effect);
                Set(effect,"elapsed",0.4f);if(kind==1){Set(effect,"sharkBreachElapsed",0.1f);Set(effect,"sharkVelocityY",160f);}
                Call(threats,"Gather",body);IList areas=(IList)threats.GetField("Areas",F).GetValue(null);
                Check(areas.Count==1,"skill "+kind+" remains a threat after usingSpecial ends");Bounds area=(Bounds)areas[0];
                body.SetXY(area.center.x,area.center.y-8f);body.transform.position=new Vector3(body.X,body.Y,0);body.weapon.SetXY(body.weapon.transform);Physics.SyncTransforms();
                Bounds hull=(Bounds)Call(boss,"BodyBounds",body);
                Call(control,"Gather",body,hull);object plan=Activator.CreateInstance(mod.GetType("EnemyAIEnhancement.KopterPlan"),true);
                Vector3 start=new Vector3(body.X,body.Y,0);Vector3 goal=(Vector3)Call(control,"Steer",body,start,start,hull,plan,64f);
                Check((bool)Get(plan,"Evading") && goal!=start,"skill "+kind+" produces real aircraft evasion goal");
                Set(effect,"y",120f);ground.SetPosition(new Vector3(area.center.x,120,0));Physics.SyncTransforms();Call(threats,"Gather",ground);
                Bounds foot=new Bounds(new Vector3(ground.X,ground.Y+8f,0),new Vector3(12,16,0));
                Check((float)Call(threats,"Clearance",foot)<0f,"skill "+kind+" enters ground enemy danger evaluation");
                ground.collumn=Map.GetCollumn(ground.X);ground.row=Map.GetRow(ground.Y);
                PolymorphicAI groundAi=ground.GetComponent<PolymorphicAI>();groundAi.enabled=true;
                object memory=Activator.CreateInstance(mod.GetType("EnemyAIEnhancement.Memory"),true);
                Check((bool)Call(mod.GetType("EnemyAIEnhancement.Controller"),"TryRetreat",groundAi,ground,memory) && groundAi.actionQueue.Any(a=>a.type==EnemyActionType.Move),
                    "skill "+kind+" creates a native ground retreat action");
                Set(effect,"elapsed",5f);if(kind==1)Set(effect,"sharkBreachElapsed",-1f);Call(threats,"Gather",ground);
                Check(((IList)threats.GetField("Areas",F).GetValue(null)).Count==0,"skill "+kind+" stops threatening after damage phase");
                effects.Remove(effect);effectType.GetMethod("Dispose",F).Invoke(effect,null);created.Remove(effect);
                body.SetXY(640,704);body.transform.position=new Vector3(640,704,0);
            }
            ScriptContext.Logger("PASS "+passed+" Aquabro threat checks; native masks and aircraft planning, no direct damage calls; loaded="+typeof(Plugin).Assembly.GetName().Version);
        }
        finally
        {
            foreach(object effect in created){effects.Remove(effect);effectType.GetMethod("Dispose",F).Invoke(effect,null);}
            if(body!=null)UnityEngine.Object.DestroyImmediate(body.gameObject);if(ground!=null)UnityEngine.Object.DestroyImmediate(ground.gameObject);
            hero.enabled=enabled;hero.health=health;hero.SetPosition(position);Set(hero,"usingSpecial",usingSpecial);settingsField.SetValue(null,saved);Call(boss,"Reset");Time.timeScale=time;
        }
    }
    private static Unit Spawn(string name,Vector3 at)
    {
        Type types=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("RocketLib.Utils.UnitTypes")).First(t=>t!=null);
        Unit prefab=(Unit)types.GetMethod("GetUnitPrefab").Invoke(null,new object[]{Enum.Parse(types.Assembly.GetType("RocketLib.Utils.UnitType"),name),-1,false});
        Unit unit=(Unit)UnityEngine.Object.Instantiate(prefab,at,Quaternion.identity);foreach(MonoBehaviour c in unit.GetComponentsInChildren<MonoBehaviour>(true))c.enabled=false;return unit;
    }
    private static void Start(Unit u){AccessTools.Method(u.GetType(),"Start").Invoke(u,null);}
    private static object Get(object o,string n){return AccessTools.Field(o.GetType(),n).GetValue(o);}
    private static void Set(object o,string n,object v){AccessTools.Field(o.GetType(),n).SetValue(o,v);}
    private static object Call(Type t,string n,params object[] a){return AccessTools.Method(t,n).Invoke(null,a);}
    private static void Check(bool ok,string n){if(!ok)throw new Exception("FAIL "+n);passed++;ScriptContext.Logger("PASS "+n);}
}
