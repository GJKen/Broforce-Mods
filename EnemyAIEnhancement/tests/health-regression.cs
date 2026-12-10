// #name Enemy Health Regression
// #description Offline native prefab health scaling and XML checks; no user settings writes.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;
using EnemyAIEnhancement;
using HarmonyLib;
using UnityEngine;
using Settings = EnemyAIEnhancement.Settings;

public static class EnemyHealthRegression
{
    private static readonly BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    private static readonly Type Health=typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.EnemyHealth");
    private static readonly List<GameObject> fixtures=new List<GameObject>();
    private static int passed;
    public static void Main()
    {
        if(!Connect.IsOffline || Map.Instance==null || !Map.Instance.HasBeenSetup)throw new Exception("Loaded offline map required");
        passed=0; FieldInfo field=typeof(Plugin).GetField("Settings",F); object saved=field.GetValue(null);
        Settings settings=new Settings(); Init(settings);
        foreach(EnemyOptions options in settings.Enemies)Check(options.HealthMultiplier==1f,options.Enemy+" native default");
        Set(settings,EnemyId.Mook,2.5f); Check(Get(settings,EnemyId.StrongMook)==1f,"variants keep separate multipliers");
        Set(settings,EnemyId.Terrorkopter,3f);
        XmlSerializer xml=new XmlSerializer(typeof(Settings)); StringWriter buffer=new StringWriter(); xml.Serialize(buffer,settings);
        Settings loaded=(Settings)xml.Deserialize(new StringReader(buffer.ToString())); Init(loaded); Init(loaded);
        Check(Get(loaded,EnemyId.Mook)==2.5f && Get(loaded,EnemyId.Terrorkopter)==3f,"XML roundtrip retains per-enemy multipliers");
        Settings legacy=(Settings)xml.Deserialize(new StringReader("<Settings><EnemySettingsVersion>2</EnemySettingsVersion><Enemies><EnemyOptions><Enemy>Mook</Enemy></EnemyOptions></Enemies></Settings>")); Init(legacy);
        Check(Get(legacy,EnemyId.Mook)==1f && legacy.Enemies.Count==62,"old settings default to native and add health-only enemies once");
        Set(settings,EnemyId.Mook,float.NaN); Check(Get(settings,EnemyId.Mook)==1f,"invalid multiplier restores one");
        Set(settings,EnemyId.Mook,0f); Check(Get(settings,EnemyId.Mook)==0.25f,"lower bound is quarter health");
        Set(settings,EnemyId.Mook,1000f); Check(Get(settings,EnemyId.Mook)==100f,"upper bound is one hundredfold health");
        try
        {
            field.SetValue(null,settings);
            // Body health is read after the native Start, including its own scaling.
            foreach(EnemyId id in new[]{EnemyId.Mook,EnemyId.Bruiser,EnemyId.AttackDog,EnemyId.Terrorkopter,EnemyId.CannonTank,EnemyId.SoulCatcher,EnemyId.SandWorm})
            {
                Set(settings,id,1f); Unit normal=Spawn(id); Start(normal); int hp=normal.health, max=normal.maxHealth;
                Set(settings,id,2f); Unit doubled=Spawn(id); Start(doubled);
                ScriptContext.Logger(id+" native="+hp+"/"+max+" doubled="+doubled.health+"/"+doubled.maxHealth+" player="+doubled.playerNum+" hero="+doubled.IsHero+" start="+AccessTools.Method(doubled.GetType(),"Start").DeclaringType+" identity="+typeof(Plugin).Assembly.GetType("EnemyAIEnhancement.EnemyCatalogue").GetMethod("Identify",F).Invoke(null,new object[]{doubled}));
                Check(doubled.health==Mathf.Max(1,hp*2) && doubled.maxHealth==Mathf.Max(1,Mathf.Max(hp,max)*2),id+" native spawn scales current and maximum health once");
                int scaled=doubled.health; Apply(doubled); Check(doubled.health==scaled,id+" repeat application cannot compound");
                doubled.health--; Apply(doubled); Check(doubled.health==scaled-1,id+" injured enemy is not healed");
                Set(settings,id,0.25f); Unit quarter=Spawn(id); Start(quarter);
                Check(quarter.health==Mathf.Max(1,Mathf.RoundToInt(hp*0.25f)),id+" quarter multiplier rounds to at least one");
            }
            Set(settings,EnemyId.Terrorkopter,2f); Unit aircraft=Spawn(EnemyId.Terrorkopter); Start(aircraft);
            TankChaingun gun=(TankChaingun)((Tank)aircraft).weapon; int native=gun.health; Start(gun);
            Check(gun.health==native*2,"damageable vehicle gun inherits body multiplier");
            TestVanDammeAnim hero=HeroController.players[0].character; int playerHealth=hero.health; Apply(hero);
            Check(hero.health==playerHealth,"player health is untouched");
            Unit dead=Spawn(EnemyId.Bruiser); dead.health=0; Apply(dead); Check(dead.health==0,"dead enemies are not revived");
            Set(settings,EnemyId.Mook,4f); typeof(Settings).GetMethod("Set",F).Invoke(settings,new object[]{EnemyId.Mook,(Enhancement)(-1),false});
            Unit noAi=Spawn(EnemyId.Mook); int raw=noAi.health; Start(noAi); Check(noAi.health==raw*4,"health multiplier works with every AI feature disabled");
        }
        finally { foreach(GameObject fixture in fixtures)if(fixture!=null)UnityEngine.Object.DestroyImmediate(fixture);fixtures.Clear();field.SetValue(null,saved); }
        ScriptContext.Logger("PASS "+passed+" health checks; loaded="+typeof(Plugin).Assembly.GetName().Version+"; no settings file written");
    }
    private static Unit Spawn(EnemyId id)
    {
        Type types=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("RocketLib.Utils.UnitTypes")).First(t=>t!=null);
        Unit prefab=(Unit)types.GetMethod("GetUnitPrefab").Invoke(null,new object[]{Enum.Parse(types.Assembly.GetType("RocketLib.Utils.UnitType"),id.ToString()),-1,false});
        Unit unit=(Unit)UnityEngine.Object.Instantiate(prefab,new Vector3(640,704,0),Quaternion.identity);fixtures.Add(unit.gameObject);
        foreach(MonoBehaviour c in unit.GetComponentsInChildren<MonoBehaviour>(true))c.enabled=false;return unit;
    }
    private static void Start(Unit u){AccessTools.Method(u.GetType(),"Start").Invoke(u,null);}
    private static void Apply(Unit u){Health.GetMethod("Apply",F).Invoke(null,new object[]{u});}
    private static void Init(Settings s){typeof(Settings).GetMethod("InitializeEnemies",F).Invoke(s,null);}
    private static float Get(Settings s,EnemyId id){return(float)typeof(Settings).GetMethod("HealthMultiplier",F).Invoke(s,new object[]{id});}
    private static void Set(Settings s,EnemyId id,float v){typeof(Settings).GetMethod("SetHealthMultiplier",F).Invoke(s,new object[]{id,v});}
    private static void Check(bool value,string name){if(!value)throw new Exception("FAIL "+name);passed++;}
}
