param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldCR666.cs')
# Run the actual capture, change detector, application and Update hooks with native-order steps.
$start = $source.IndexOf('        private static readonly FieldInfo WorldCRDeathCount')
$end = $source.IndexOf('        private static void WorldBaseCR666Update(')
$production = $source.Substring($start, $end - $start)
$fixture = @'
using System;
using System.Reflection;
using System.Collections.Generic;
static class AccessTools { public static FieldInfo Field(Type t,string n){return t.GetField(n,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);} }
static class Mathf { public static float Max(float a,float b){return Math.Max(a,b);} public static float Abs(float a){return Math.Abs(a);} }
static class Time { public static float deltaTime; }
class Unit { public float t,X,Y; public int health=150; public int Nid; public bool replica,world=true; }
static class EffectsController { public static int flashes;public static float x,y;public static void CreateWhiteFlashPop(float px,float py){flashes++;x=px;y=py;} }
class Mook:Unit { public float blindTime; }
class DolfLundgrenAI { public int reviveCount; }
class DolphLundrenSoldier:Mook {
 public int deathCount,healthReviveAmount=150;public float deathDownTime,reviveTime,bonusHealth;public bool getUpQuick;
 public DolfLundgrenAI ai=new DolfLundgrenAI();public T GetComponent<T>() where T:class {return ai as T;}
}
public static class CRFixture {
 class WorldSnapshot {
  public int CRDeathCount,CRReviveCount,CRReviveHealth,Health;
  public float CRDownTime,CRReviveTime,CRBonusHealth;public bool CRGetUpQuick,CRClockReady;
  public double CRUpdateClock,CRDownClock;
 }
 class WorldEntry { public double CRUpdateClock,CRDownClock,BlindClock;public WorldSnapshot Last; }
 static Dictionary<int,WorldEntry> WorldEntries=new Dictionary<int,WorldEntry>();
 static long _worldEpoch=1;static bool session=true;static int checks,baseCalls;
 static bool IsWorldSession(){return session;}
 static bool IsWorldObject(Unit b){return b.world;}
 static bool IsWorldReplica(Unit b){return _worldEpoch!=0&&session&&b.world&&b.replica;}
 static WorldEntry RegisterWorldObject(Unit b){WorldEntry e;if(!WorldEntries.TryGetValue(b.Nid,out e)){e=new WorldEntry();WorldEntries.Add(b.Nid,e);}return e;}
 static void WorldBaseCR666Update(Mook b){baseCalls++;b.t=Time.deltaTime;if(b.health>0&&b.blindTime>0f)b.blindTime-=b.t;}
 __PRODUCTION__
 static void Check(bool v,string message){checks++;if(!v)throw new Exception(message);}
 static WorldSnapshot Capture(DolphLundrenSoldier b){var s=new WorldSnapshot{Health=b.health};CaptureWorldCR666(b,RegisterWorldObject(b),s);return s;}
 static void Receive(DolphLundrenSoldier b,WorldSnapshot s){ApplyWorldCR666(b,s,0f);RegisterWorldObject(b).Last=s;}
 static void Step(DolphLundrenSoldier b,float dt,bool hard) {
  Time.deltaTime=dt;WorldEntry e;
  if(WorldCR666UpdatePrefix(b,b.t,out e)) {
   b.bonusHealth-=b.t*b.healthReviveAmount*.25f;
   if(b.reviveTime>0f){b.reviveTime-=b.t;if(b.getUpQuick)b.reviveTime-=b.t*1.5f;}
   b.t=Math.Min(dt*(hard?2f:1f),.0334f);
   if(b.health<=0)b.deathDownTime+=b.t;
  }
  WorldCR666UpdatePostfix(b,b.t,e);
 }
 static WorldSnapshot Copy(WorldSnapshot a){return (WorldSnapshot)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(a,null);}
 public static void Run() {
  int id=0;
  foreach(bool hard in new[]{false,true})foreach(bool quick in new[]{false,true})foreach(float dt in new[]{1f/120,1f/60,1f/20,.2f,0f}) {
   var b=new DolphLundrenSoldier{Nid=++id,bonusHealth=75,reviveTime=1.7f,getUpQuick=quick,t=.01f};var a=Capture(b);
   for(int i=0;i<10;i++){Step(b,dt,hard);Check(!WorldCR666Changed(a,Capture(b)),"native revive/shield progression "+hard+" "+quick+" "+dt);}
   b.health=0;b.reviveTime=0;b.bonusHealth=-1000;a=Capture(b);
   for(int i=0;i<60;i++){Step(b,dt,hard);Check(!WorldCR666Changed(a,Capture(b)),"native down/negative shield progression");}
  }
  var body=new DolphLundrenSoldier{Nid=++id,bonusHealth=75,reviveTime=1.5f};var anchor=Capture(body);
  var changed=Copy(anchor);changed.CRReviveTime+=.2f;Check(WorldCR666Changed(anchor,changed),"renewal");
  changed=Copy(anchor);changed.CRReviveTime-=.2f;Check(WorldCR666Changed(anchor,changed),"interruption");
  changed=Copy(anchor);changed.CRBonusHealth-=1;Check(WorldCR666Changed(anchor,changed),"one absorbed damage");
  changed=Copy(anchor);changed.CRDownTime=.1f;Check(WorldCR666Changed(anchor,changed),"down timer reset/correction");
  changed=Copy(anchor);changed.CRGetUpQuick=true;Check(WorldCR666Changed(anchor,changed),"quick rate");
  changed=Copy(anchor);changed.CRReviveHealth++;Check(WorldCR666Changed(anchor,changed),"health/decay rate");
  changed=Copy(anchor);changed.CRDeathCount++;Check(WorldCR666Changed(anchor,changed),"revive start count");
  changed=Copy(anchor);changed.CRReviveCount++;Check(WorldCR666Changed(anchor,changed),"AI revive count");
  changed=Copy(anchor);changed.CRReviveTime=0;Check(WorldCR666Changed(anchor,changed),"authoritative end");
  var replica=new DolphLundrenSoldier{Nid=++id,replica=true,t=.01f,health=0};var entry=RegisterWorldObject(replica);
  var received=new WorldSnapshot{Health=0,CRReviveTime=.1f,CRReviveHealth=150,CRBonusHealth=75,CRDeathCount=2,CRReviveCount=3};
  Time.deltaTime=.01f;ApplyWorldCR666(replica,received,0f);
  for(int i=0;i<30;i++){Step(replica,.01f,false);ApplyWorldCR666(replica,received,99f);}
  Check(replica.health==0&&replica.ai.reviveCount==3&&replica.deathCount==2,"replica cannot revive/advance AI");
  Check(replica.reviveTime>0&&replica.reviveTime<.002f,"hold stage until authoritative end");
  Check(Math.Abs(replica.bonusHealth-(75-.3f*150*.25f))<.001f,"local shield decay");
  Step(replica,0,false);ApplyWorldCR666(replica,received,100f);var paused=replica.bonusHealth;var down=replica.deathDownTime;
  for(int i=0;i<30;i++){Step(replica,0,false);ApplyWorldCR666(replica,received,1000f);}
  Check(replica.bonusHealth==paused&&replica.deathDownTime==down,"pause does not multiply historic age");
  Step(replica,.005f,false);ApplyWorldCR666(replica,received,1000f);Step(replica,.005f,false);ApplyWorldCR666(replica,received,1000f);
  Check(Math.Abs(replica.bonusHealth-paused+.005f*150*.25f)<.001f,"resume/time scale integrates new steps only");
  received=new WorldSnapshot{Health=150,CRReviveTime=0,CRReviveHealth=150,CRBonusHealth=40};ApplyWorldCR666(replica,received,0);
  Check(replica.reviveTime==0&&replica.bonusHealth==40,"fresh baseline/recovery replaces anchors");
  var blindReplica=new DolphLundrenSoldier{Nid=++id,replica=true,t=.01f,blindTime=1f};var blindEntry=RegisterWorldObject(blindReplica);
  Time.deltaTime=.02f;WorldEntry blindState;Check(!WorldCR666UpdatePrefix(blindReplica,blindReplica.t,out blindState),"GR666 replica takes reverse Mook update");
  Check(Math.Abs(blindReplica.blindTime-.98f)<.0001f&&Math.Abs(blindEntry.BlindClock-.02)<.0001,"reverse Mook update accounts the native blind step once");
  var untouched=entry.CRUpdateClock;session=false;WorldEntry ignored;Check(WorldCR666UpdatePrefix(replica,.1f,out ignored)&&ignored==null&&entry.CRUpdateClock==untouched,"offline path unchanged");session=true;
  Check(baseCalls>0,"replica base presentation retained");
  var visual=new DolphLundrenSoldier{Nid=++id,replica=true,X=42,Y=80};RegisterWorldObject(visual);
  var live=new WorldSnapshot{Health=150,CRReviveTime=1.5f,CRDeathCount=1,CRReviveHealth=150};
  Receive(visual,live);Check(EffectsController.flashes==0,"mid-revive join baseline does not replay flash");
  Receive(visual,Copy(live));Check(EffectsController.flashes==0,"same-phase packet does not replay flash");
  var fallen=new WorldSnapshot{Health=0,CRReviveTime=0,CRDeathCount=1,CRReviveHealth=150};Receive(visual,fallen);
  var risen=Copy(live);risen.CRDeathCount=2;Receive(visual,risen);
  Check(EffectsController.flashes==1&&EffectsController.x==42&&EffectsController.y==92,"revive plays native flash at body offset");
  for(int i=0;i<30;i++)ApplyWorldCR666(visual,risen,99f);
  Check(EffectsController.flashes==1,"LateUpdate does not replay flash");
  Receive(visual,Copy(risen));var shield=Copy(risen);shield.CRBonusHealth=30;Receive(visual,shield);
  Check(EffectsController.flashes==1,"duplicate and shield correction do not replay flash");
  risen=Copy(risen);risen.CRDeathCount++;Receive(visual,risen);
  Check(EffectsController.flashes==2,"next revive count plays once even if down packet was missed");
  fallen=Copy(fallen);fallen.CRDeathCount=risen.CRDeathCount;Receive(visual,fallen);
  Receive(visual,Copy(risen));Check(EffectsController.flashes==3,"offscreen revive plays even when native count is unchanged");
  var expired=Copy(risen);expired.CRReviveTime=0;expired.CRDeathCount++;Receive(visual,expired);
  Check(EffectsController.flashes==3,"expired revive does not replay flash");
  var dead=Copy(expired);dead.Health=0;dead.CRReviveTime=1;Receive(visual,dead);
  Check(EffectsController.flashes==3,"non-positive health does not play revive flash");
  Console.WriteLine("PASS: "+checks+" GR666 native-clock, mutation and replica checks");
 }
}
'@
Add-Type -TypeDefinition ($fixture.Replace('__PRODUCTION__', $production)) -IgnoreWarnings
[CRFixture]::Run()
