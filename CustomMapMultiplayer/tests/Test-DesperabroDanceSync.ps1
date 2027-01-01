param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$desperabroSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.Desperabro.cs')
$nativeRoot = Join-Path (Split-Path -Parent $projectRoot) 'Broforce_src\Broforce-Source'
$nativeDesperabro = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $nativeRoot 'Desperabro.cs')
$worldActors = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldActors.cs')
$worldSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldState.cs')

function Read-Declaration([string]$source, [string]$signature) {
    $start = $source.IndexOf($signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing production declaration: $signature" }
    $open = $source.IndexOf('{', $start)
    $depth = 0
    for ($i = $open; $i -lt $source.Length; $i++) {
        if ($source[$i] -eq '{') { $depth++ }
        if ($source[$i] -eq '}') {
            $depth--
            if ($depth -eq 0) { return $source.Substring($start, $i - $start + 1) }
        }
    }
    throw "Unclosed production declaration: $signature"
}

$declarations = @(
    Read-Declaration $desperabroSource 'private struct MariachiFinishState'
    Read-Declaration $desperabroSource 'private static bool IsMariachiSession('
    Read-Declaration $desperabroSource 'private static void MariachiUpdatePrefix('
    Read-Declaration $desperabroSource 'private static Exception MariachiUpdateFinalizer('
    Read-Declaration $desperabroSource 'private static bool MariachiDancePrefix('
    Read-Declaration $worldSource 'private static void WriteWorldId('
    Read-Declaration $worldSource 'private static NID ReadWorldId('
    Read-Declaration $worldSource 'private static void RequestWorldBaselineRPC('
    [regex]::Match($worldSource, 'private const int WorldProtocol = \d+;').Value
    Read-Declaration $desperabroSource 'private static void ApplyMariachiDance('
    Read-Declaration $desperabroSource 'private static void ReceiveMariachiDanceRPC('
    Read-Declaration $desperabroSource 'private static void MariachiStopPrefix('
    Read-Declaration $desperabroSource 'private static void MariachiStopPostfix('
    Read-Declaration $desperabroSource 'private static bool MariachiFinishPrefix('
    Read-Declaration $desperabroSource 'private static void MariachiFinishPostfix('
    Read-Declaration $desperabroSource 'private static Exception MariachiFinishFinalizer('
    Read-Declaration $desperabroSource 'private static void SendMariachiTransition('
    Read-Declaration $desperabroSource 'private static void ReceiveMariachiTransitionRPC('
    Read-Declaration $desperabroSource 'private static void ReplayMariachiFinishWaveVisual('
    Read-Declaration $worldActors 'private static bool WorldStatusPrefix('
    Read-Declaration $worldActors 'private static void WorldHeroStatusPrefix('
    Read-Declaration $worldActors 'private static void WorldHeroStatusFinalizer('
) -join [Environment]::NewLine
$nativeMap = (Read-Declaration (Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $nativeRoot 'Map.cs')) 'public static void MakeMooksDance(').Replace('MakeMooksDance(', 'NativeMakeMooksDance(')
$nativeDance = (Read-Declaration (Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $nativeRoot 'TestVanDammeAnim.cs')) 'public override void Dance(').Replace('public override void Dance(', 'private void NativeDance(')
$nativeStun = (Read-Declaration (Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $nativeRoot 'Mook.cs')) 'public override void Stun(float time)').Replace('public override void Stun(', 'private void NativeStun(')
$nativeIdle = Read-Declaration $nativeDesperabro 'public override void AnimateActualIdleFrames('

$fixture = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Networking;
using Net = Networking.Networking;

namespace HarmonyLib { static class AccessTools { public static FieldInfo Field(Type t,string name){return t.GetField(name,BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);} public static MethodInfo Method(Type t,string name){return t.GetMethod(name,BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);} } }

namespace Networking {
 struct SID { public byte Value; public byte AsByte {get{return Value;}} public SID(byte v){Value=v;} public static bool operator==(SID a,SID b){return a.Value==b.Value;} public static bool operator!=(SID a,SID b){return a.Value!=b.Value;} public override bool Equals(object o){return o is SID&&this==(SID)o;} public override int GetHashCode(){return Value;} }
 struct PID { public int AsInt; public PID(int v){AsInt=v;} public static PID TargetOthers=new PID(-1),TargetServer=new PID(-2),ServerID=new PID(1); public static bool operator==(PID a,PID b){return a.AsInt==b.AsInt;} public static bool operator!=(PID a,PID b){return a.AsInt!=b.AsInt;} public override bool Equals(object o){return o is PID&&this==(PID)o;} public override int GetHashCode(){return AsInt;} }
 struct NID { public SID Sid; public PID OwnerID; public uint GameObjectID; public ushort ComponentID; public NID(SID s,int v){Sid=s;OwnerID=new PID(2);GameObjectID=(uint)v;ComponentID=0;} public NID(SID s,PID o,uint g,ushort c){Sid=s;OwnerID=o;GameObjectID=g;ComponentID=c;} public static bool operator==(NID a,NID b){return a.Sid==b.Sid&&a.OwnerID==b.OwnerID&&a.GameObjectID==b.GameObjectID&&a.ComponentID==b.ComponentID;} public static bool operator!=(NID a,NID b){return !(a==b);} public override bool Equals(object o){return o is NID&&this==(NID)o;} public override int GetHashCode(){return (int)GameObjectID;} }
 class RpcSignature<T1,T2,T3,T4> { public RpcSignature(Action<T1,T2,T3,T4> method){} }
 class RpcSignature<T1,T2> { public RpcSignature(Action<T1,T2> method){} }
 static class Networking {
  public static int Sends,UnreliableSends,StatusSends,EpochSends; public static bool Immediate,LastActive,LastFlash; public static long LastEpoch; public static NID LastId; public static PID StatusTarget; public static float LastX,LastY;public static byte[] LastBytes,StatusBytes;
  public static void RPC<T1,T2,T3,T4>(PID target,RpcSignature<T1,T2,T3,T4> signature,T1 a,T2 b,T3 c,T4 d,bool immediate){Sends++;Immediate=immediate;LastEpoch=Convert.ToInt64(a);LastId=(NID)(object)b;LastActive=typeof(T3)==typeof(bool)&&Convert.ToBoolean(c);LastFlash=typeof(T4)==typeof(bool)&&Convert.ToBoolean(d);}
  public static void RPC<T1,T2>(PID target,RpcSignature<T1,T2> signature,T1 a,T2 b,bool immediate){if(typeof(T2)==typeof(byte)){EpochSends++;return;}StatusSends++;StatusTarget=target;StatusBytes=(byte[])(object)b;}
  public static void UnreliableRPC<T1,T2>(PID target,bool a,bool b,RpcSignature<T1,T2> signature,T1 epoch,T2 message){UnreliableSends++;LastEpoch=Convert.ToInt64(epoch);LastBytes=(byte[])(object)message;}
  public static void Reset(){Sends=UnreliableSends=StatusSends=0;Immediate=LastActive=LastFlash=false;LastEpoch=0;LastId=default(NID);StatusTarget=default(PID);LastX=LastY=0;LastBytes=StatusBytes=null;}
 }
 class MessageInfo { public PID Sender; }
 class RpcState { public MessageInfo messageInfo=new MessageInfo(); }
 static class RPCController { public static RpcState CurrentRPC; }
}
class AllowedRPC:Attribute {}
static class Connect { public static SID SessionID=new SID(7);public static bool IsHost; }
static class Registry { public static object Object; public static object GetObject(NID id){return Object;} }
class Transform { public Vector3 position=new Vector3(4,5,0); }
struct Vector3 { public float x,y,z; public Vector3(float a,float b,float c){x=a;y=b;z=c;} }
static class FullScreenFlashEffect { public static int Count; public static void FlashHot(float intensity,Vector3 position){Count++;} }
class ExplosionGroundWave { public int playerNum; public BroforceObject avoidObject; public BroforceObject origins; public bool damageMooks,knockMooks,damageGround,stunUnits,smashCrates; }
static class EffectsController { public static int WaveCount; public static float WaveX,WaveY,WaveRange; public static ExplosionGroundWave LastWave; public static ExplosionGroundWave CreateMusicalShockWave(float x,float y,float range){WaveCount++;WaveX=x;WaveY=y;WaveRange=range;LastWave=new ExplosionGroundWave{damageMooks=true,knockMooks=true,damageGround=true,stunUnits=true,smashCrates=true};return LastWave;} public static void Reset(){WaveCount=0;WaveX=WaveY=WaveRange=0;LastWave=null;} }
class BroforceObject { public PID Owner; public NID Nid; public bool IsMine,world=true; public float X,Y,width=16,height=20; public bool invulnerable; public int playerNum=-1; }
class Unit:BroforceObject {
 public float dancingTime,stunTime,headHeight=12f,stunVocalDelay; public int DanceCalls,health=100,frame;public bool IsHero {get{return this is Desperabro;}}
 public virtual void Dance(float time){DanceCalls++;dancingTime=time;stunTime=time;}
 public virtual void Stun(float time){stunTime=time;} public void Stop(){} public virtual void AnimateActualIdleFrames(){}
 public void Tick(float dt){dancingTime=Math.Max(0,dancingTime-dt);stunTime=Math.Max(0,stunTime-dt);}
}
class TestVanDammeAnim:Unit {
 public override void Dance(float time){DanceCalls++;NativeDance(time);}
 __NATIVE_DANCE__
}
class Mook:TestVanDammeAnim {
 public override void Stun(float time){if(HarmonyDiagnostics.AllowStun(this,time))NativeStun(time);}
 __NATIVE_STUN__
}
class MookDog:Mook { public bool Howling=true,Special=true,UsingSpecial=true;public int CorpseEatingCount=4,QueueClears;public override void Dance(float time){Howling=false;Special=false;UsingSpecial=false;CorpseEatingCount=0;QueueClears++;base.Dance(time);} }
class MookGunplacement:Mook { public bool Ejected;public int Spawns;public override void Dance(float time){if(!Ejected){Ejected=true;Spawns++;}base.Dance(time);} }
class HellLostSoul:Mook { public bool Flying;public override void Dance(float time){Flying=true;base.Dance(time);} }
class MookTrooper:Mook { public int DanceRow=11;public override void Dance(float time){if(dancingTime<=0)DanceRow++;base.Dance(time);} }
class Desperabro:TestVanDammeAnim {
 public enum MariachiBroType { Desperabro,Partner }
 public MariachiBroType mariachiBroType;private bool isSerenading;private Desperabro campaBro,quinoBro;
 public Transform transform=new Transform();public int StopCalls,AudioStops;
 public bool Serenading {get{return isSerenading;}set{isSerenading=value;}}
 public void SetPartners(Desperabro a,Desperabro b){campaBro=a;quinoBro=b;}
 public bool SerenadingForUpdate {get{return isSerenading;}}
 private void StartSerenading(){isSerenading=true;}
 private void StopSerenading(){StopCalls++;isSerenading=false;}
 private void FinishSerenadingAudio(){AudioStops++;}
 public int idleFramesBeforePlayingGuitar=6,idleSerenadeCount;
 public float finishSerenadeTime=-10,lastAttackTime=-10,lastIdleSerenadePlayTime,idleSerenadeStartTime;
 public AudioSource idleSerenadeAudio=new AudioSource{isPlaying=true,volume=.1f};
 public Particles musicParticles=new Particles();public SoundHolder soundHolder=new SoundHolder();
 void DeactivateGun(){} void ActivateGuitar(){} void NextGuitarFrame(){}
 __NATIVE_IDLE__
}
class AudioSource {public bool isPlaying;public float volume;public object clip;public void Play(){isPlaying=true;}}
class Particles {public bool isPlaying=true;public void Emit(int count){}}
class SoundHolder {public object[] attractSounds=new object[1];}
class Sound {public static Sound GetInstance(){return new Sound();}public void StartDippingMusicVolume(float amount){}}
static class Time {public static float time=10;}
namespace UnityEngine {static class Random {public static float value {get{return .5f;}}}}
static class Map {
 public static List<Unit> units=new List<Unit>();public static int NativeCalls;
 public static void MakeMooksDance(float x,float y,float xr,float yr,float t){if(HarmonyDiagnostics.AllowDance(x,y,xr,yr,t)){NativeCalls++;NativeMakeMooksDance(x,y,xr,yr,t);}}
 __NATIVE_MAP__
}
static class Mathf { public static float Max(float a,float b){return Math.Max(a,b);} public static float Abs(float value){return Math.Abs(value);}public static float Clamp(float value,float min,float max){return Math.Max(min,Math.Min(max,value));} }
static class HarmonyDiagnostics {
 static readonly FieldInfo MariachiSerenading=AccessTools.Field(typeof(Desperabro),"isSerenading");
 static readonly FieldInfo MariachiCampa=AccessTools.Field(typeof(Desperabro),"campaBro");
 static readonly FieldInfo MariachiQuino=AccessTools.Field(typeof(Desperabro),"quinoBro");
 static readonly MethodInfo MariachiStart=AccessTools.Method(typeof(Desperabro),"StartSerenading");
 static readonly MethodInfo MariachiStop=AccessTools.Method(typeof(Desperabro),"StopSerenading");
 static readonly MethodInfo MariachiFinishAudio=AccessTools.Method(typeof(Desperabro),"FinishSerenadingAudio");
 static readonly HashSet<NID> MariachiFinishing=new HashSet<NID>();static Desperabro _mariachiUpdateSource;
 static long _worldEpoch=77;static bool session=true;static int checks,_worldApplying;static Unit _worldStatusSource;
 static bool _worldHitMessagesPending;
 static bool IsWorldSession(){return session;}
 static bool IsWorldObject(BroforceObject obj){return obj!=null&&obj.world;}
 private static void ReceiveWorldStatusRPC(long epoch,byte[] bytes) { }
 private static void ReceiveWorldEpochRPC(long epoch,byte sid) { }
 private static int baselines;
 private static void SendWorldBaseline(PID requestee){baselines++;}
 private static void Blind() { }
 __PRODUCTION__
 public static bool AllowDance(float x,float y,float xr,float yr,float time){return MariachiDancePrefix(x,y,xr,yr,time);}
 public static bool AllowStun(Mook target,float time){return WorldStatusPrefix(target,AccessTools.Method(typeof(Mook),"Stun"),new object[]{time});}
 static void Check(bool ok,string name){checks++;if(!ok)throw new Exception(name);}
 static void RunUpdate(Desperabro hero){Desperabro previous;MariachiUpdatePrefix(hero,out previous);try{if(hero.SerenadingForUpdate)Map.MakeMooksDance(hero.X,hero.Y,200f,64f,.2f);}finally{MariachiUpdateFinalizer(hero,previous,null);}}
 static void RunIdleUpdate(Desperabro hero){Desperabro previous;Unit status;WorldHeroStatusPrefix(hero,out status);MariachiUpdatePrefix(hero,out previous);try{hero.AnimateActualIdleFrames();}finally{MariachiUpdateFinalizer(hero,previous,null);WorldHeroStatusFinalizer(status);}}
 static void CheckIdleAuthority(Desperabro source,Desperabro remoteHero){
  Net.Reset();RPCController.CurrentRPC=null;source.Serenading=false;remoteHero.Serenading=false;
  var replica=new MookTrooper{IsMine=false,Owner=new PID(3),X=12,Y=0};
  Map.units=new List<Unit>{replica};RunIdleUpdate(source);
  Console.WriteLine("IDLE owner: replica dance="+replica.dancingTime+" stun="+replica.stunTime+" reliableStun="+Net.StatusSends+" pulses="+Net.UnreliableSends);
  var ownerClean=replica.DanceCalls==0&&replica.stunTime==0&&Net.StatusSends==0&&Net.UnreliableSends==1;
  var idleBytes=Net.LastBytes;var pulses=Net.UnreliableSends;
  replica.dancingTime=replica.stunTime=0;replica.DanceCalls=0;RunIdleUpdate(remoteHero);
  Console.WriteLine("IDLE replica: replica dance="+replica.dancingTime+" stun="+replica.stunTime);
  Check(ownerClean,"idle owner must broadcast one full Dance pulse without writing a replica or sending target-specific Stun");
  using(var reader=new BinaryReader(new MemoryStream(idleBytes))) {
   ReadWorldId(reader);reader.ReadSingle();reader.ReadSingle();Check(reader.ReadBoolean()&&reader.BaseStream.Position==reader.BaseStream.Length,"idle pulse carries exactly one mode byte after the unchanged identity and position");
  }
  Check(replica.DanceCalls==0&&Net.UnreliableSends==pulses,"idle replica cannot scan or renew another owner's unit");
  var target=new MookTrooper{IsMine=true,X=12,Y=0};
  Map.units=new List<Unit>{target,replica};Registry.Object=remoteHero;
  RPCController.CurrentRPC=new RpcState();RPCController.CurrentRPC.messageInfo.Sender=source.Owner;
  ReceiveMariachiDanceRPC(_worldEpoch,idleBytes);
  Check(target.DanceCalls==1&&target.dancingTime==.666f&&target.stunTime==.666f&&target.DanceRow==12,"idle receiver applies native virtual Dance, including Stun and derived side effects");
  Check(replica.DanceCalls==0,"idle receiver leaves non-owned targets untouched");
  var receivedCalls=target.DanceCalls;
  RPCController.CurrentRPC.messageInfo.Sender=new PID(9);ReceiveMariachiDanceRPC(_worldEpoch,idleBytes);
  Check(target.DanceCalls==receivedCalls,"idle pulse rejects a different sender");
  RPCController.CurrentRPC.messageInfo.Sender=source.Owner;ReceiveMariachiDanceRPC(_worldEpoch+1,idleBytes);
  Check(target.DanceCalls==receivedCalls,"idle pulse rejects a different world epoch");
  remoteHero.Serenading=true;ReceiveMariachiDanceRPC(_worldEpoch,idleBytes);
  Check(target.DanceCalls==receivedCalls,"delayed idle pulse cannot renew targets during special");remoteHero.Serenading=false;
  RPCController.CurrentRPC=null;Net.Reset();Map.units=new List<Unit>{target};
  RunIdleUpdate(source);Check(target.DanceCalls==2&&Net.UnreliableSends==1,"idle source applies owned target once and emits one broadcast");
  var before=target.DanceCalls;target.X=150;RunIdleUpdate(source);
  Check(target.DanceCalls==before,"idle range remains 112 rather than special range 200");
  target.X=12;target.Y=100;RunIdleUpdate(source);Check(target.DanceCalls==before,"idle vertical range remains 28");
  target.Y=0;source.idleSerenadeAudio.isPlaying=false;source.lastIdleSerenadePlayTime=Time.time;
  RunIdleUpdate(source);Check(target.DanceCalls==before,"audio restart retains the native one-second warm-up before renewal");
  target.Tick(.7f);Check(target.dancingTime==0&&target.stunTime==0,"idle timers expire together when pulses stop");
  source.idleSerenadeAudio.isPlaying=true;
  source.Serenading=true;RunIdleUpdate(source);Check(target.DanceCalls==before,"entering special stops idle pulses");source.Serenading=false;
  Desperabro prior;MariachiUpdatePrefix(source,out prior);
  Check(MariachiDancePrefix(0,0,111,28,.666f)&&MariachiDancePrefix(0,0,112,28,.5f),"non-target Map calls keep native behavior");
  MariachiUpdateFinalizer(source,prior,null);
  Check(_mariachiUpdateSource==null&&_worldStatusSource==null,"idle context restores both source fields");
 }
 static void Main(){
  try{
   var source=new Desperabro{Nid=new NID(Connect.SessionID,1),Owner=new PID(2),IsMine=true,X=0,Y=0,mariachiBroType=Desperabro.MariachiBroType.Desperabro,Serenading=true};
   var dog=new MookDog{IsMine=true,X=10,Y=0};var gun=new MookGunplacement{IsMine=true,X=20,Y=0};var soul=new HellLostSoul{IsMine=true,X=25,Y=0};var trooper=new MookTrooper{IsMine=true,X=30,Y=0};
   var remoteOwned=new MookDog{IsMine=false,X=12,Y=0};var outside=new MookDog{IsMine=true,X=250,Y=0};var protectedUnit=new MookDog{IsMine=true,X=8,Y=0,invulnerable=true};
   Map.units=new List<Unit>{dog,gun,soul,trooper,remoteOwned,outside,protectedUnit};
   RunUpdate(source);
   Check(Map.NativeCalls==0,"owner Desperabro suppresses its local duplicate Map scan");
   Check(Net.UnreliableSends==1&&Net.Sends==0,"one unreliable source pulse is sent per native 33.4 ms dance tick");
   Check(_worldHitMessagesPending,"dance pulse requests the existing same-frame batch flush");
   Check(dog.DanceCalls==1&&gun.DanceCalls==1&&soul.DanceCalls==1&&trooper.DanceCalls==1,"source owner applies the pulse only to its own in-range units");
   Check(remoteOwned.DanceCalls==0&&outside.DanceCalls==0&&protectedUnit.DanceCalls==0,"non-owned, out-of-range and invulnerable units are untouched locally");
   Check(dog.QueueClears==1&&!dog.Howling&&!dog.Special&&!dog.UsingSpecial&&dog.CorpseEatingCount==0,"MookDog virtual Dance side effects run on the owner");
   Check(gun.Ejected&&gun.Spawns==1,"MookGunplacement ejection runs once on the owner");
   Check(soul.Flying&&trooper.DanceRow==12,"HellLostSoul and MookTrooper virtual Dance side effects run on the owner");
   dog.X=300;RunUpdate(source);Check(dog.DanceCalls==1,"leaving the range stops renewing the native dance timer");dog.Tick(.21f);Check(dog.dancingTime==0&&dog.stunTime==0,"dance and stun expire after leaving the range");

   var remoteHero=new Desperabro{Nid=source.Nid,Owner=source.Owner,IsMine=false,X=0,Y=0,mariachiBroType=Desperabro.MariachiBroType.Desperabro,Serenading=true};
   var target=new MookDog{IsMine=true,X=12,Y=0};var otherTarget=new MookDog{IsMine=false,X=12,Y=0};Map.units=new List<Unit>{target,otherTarget};Registry.Object=remoteHero;
   RPCController.CurrentRPC=new RpcState();RPCController.CurrentRPC.messageInfo.Sender=source.Owner;
   ReceiveMariachiDanceRPC(_worldEpoch,Net.LastBytes);
   Check(target.DanceCalls==1&&otherTarget.DanceCalls==0,"receiving target owner applies the source pulse only to its own unit");
   remoteHero.Serenading=false;ReceiveMariachiDanceRPC(_worldEpoch,Net.LastBytes);
   Check(target.DanceCalls==1,"delayed special pulse cannot renew targets after special ends");remoteHero.Serenading=true;
   RPCController.CurrentRPC.messageInfo.Sender=new PID(9);ReceiveMariachiDanceRPC(_worldEpoch,Net.LastBytes);
   Check(target.DanceCalls==1,"pulse from a non-owner is rejected");

   var nativeBefore=Map.NativeCalls;var pulsesBefore=Net.UnreliableSends;
   remoteHero.IsMine=false;RunUpdate(remoteHero);
   Check(Map.NativeCalls==nativeBefore&&Net.UnreliableSends==pulsesBefore,"replica lead suppresses the native scan without sending a pulse");
   var partner=new Desperabro{mariachiBroType=Desperabro.MariachiBroType.Partner,Serenading=true,IsMine=true};
   RunUpdate(partner);partner.IsMine=false;RunUpdate(partner);
   Check(Map.NativeCalls==nativeBefore&&Net.UnreliableSends==pulsesBefore&&target.DanceCalls==1&&otherTarget.DanceCalls==0,"owned and replica band members cannot scan or renew target dance independently");
   Desperabro outer;MariachiUpdatePrefix(source,out outer);RunUpdate(partner);
   Check(_mariachiUpdateSource==source,"nested partner Update restores the surrounding lead context");
   MariachiUpdateFinalizer(source,outer,null);

   Net.Reset();source.Serenading=true;var previousStatusSource=new Unit{IsMine=true};_worldStatusSource=previousStatusSource;RPCController.CurrentRPC=null;MariachiFinishState finish;Check(MariachiFinishPrefix(source,out finish)&&finish.IsOwner&&_worldStatusSource==source,"owner finish enters the transition and establishes its Blind authority context");
   var blindTarget=new MookDog{IsMine=false,Owner=new PID(3),Nid=new NID(Connect.SessionID,new PID(3),812,0)};
   Check(!WorldStatusPrefix(blindTarget,AccessTools.Method(typeof(HarmonyDiagnostics),"Blind"),new object[0])&&Net.StatusSends==1&&Net.StatusTarget==blindTarget.Owner,"manual finish keeps Blind forwarding active for target-owned Mooks");
   bool wasActive;MariachiStopPrefix(source,out wasActive);source.Serenading=false;MariachiStopPostfix(source,wasActive);
   Check(Net.Sends==0,"nested StopSerenading does not send a duplicate end transition");
   MariachiFinishPostfix(source,finish);
   Check(Net.Sends==1&&Net.UnreliableSends==0&&!Net.Immediate&&!Net.LastActive&&Net.LastFlash,"finish reuses one reliable end transition with the local flash flag");
   MariachiFinishFinalizer(source,finish,null);Check(_worldStatusSource==previousStatusSource,"finish finalizer restores the surrounding status context");
   EffectsController.Reset();var campa=new Desperabro();var quino=new Desperabro();remoteHero.SetPartners(campa,quino);remoteHero.Serenading=true;remoteHero.X=4;remoteHero.Y=5;remoteHero.playerNum=1;remoteHero.headHeight=12;RPCController.CurrentRPC=new RpcState();RPCController.CurrentRPC.messageInfo.Sender=source.Owner;
   ReceiveMariachiTransitionRPC(Net.LastEpoch,Net.LastId,Net.LastActive,Net.LastFlash);
   Check(!remoteHero.Serenading&&remoteHero.AudioStops==1&&remoteHero.StopCalls==1&&campa.StopCalls==1&&quino.StopCalls==1,"remote finish ends performance and band once");
   Check(FullScreenFlashEffect.Count==1,"remote finish event plays one local gold flash");
   Check(EffectsController.WaveCount==1&&EffectsController.WaveX==4&&EffectsController.WaveY==17&&EffectsController.WaveRange==64,"remote finish renders the native musical ground-wave at the hero");
   Check(!EffectsController.LastWave.damageMooks&&!EffectsController.LastWave.knockMooks&&!EffectsController.LastWave.damageGround&&!EffectsController.LastWave.stunUnits&&!EffectsController.LastWave.smashCrates,"remote musical ground-wave does not replay gameplay effects");
   remoteHero.Serenading=true;ReceiveMariachiTransitionRPC(_worldEpoch,source.Nid,false,false);
   Check(FullScreenFlashEffect.Count==1,"ordinary stop does not play the finish flash");
   Check(EffectsController.WaveCount==1,"ordinary stop does not replay the finish wave");

   _worldStatusSource=null;CheckIdleAuthority(source,remoteHero);
   Connect.IsHost=true;var epochs=Net.EpochSends;
   RequestWorldBaselineRPC(WorldProtocol-1,new PID(2),0);
   Check(Net.EpochSends==epochs,"old protocol cannot bootstrap a world epoch");
   RequestWorldBaselineRPC(WorldProtocol-1,new PID(2),_worldEpoch);
   Check(baselines==0,"old protocol cannot obtain a world baseline");
   RequestWorldBaselineRPC(WorldProtocol,new PID(2),0);
   Check(Net.EpochSends==epochs+1,"current protocol bootstraps a world epoch");
   RequestWorldBaselineRPC(WorldProtocol,new PID(2),_worldEpoch);
   Check(baselines==1,"current protocol can obtain a world baseline");Connect.IsHost=false;
   var dead=new Mook{health=0,IsMine=true};var statuses=Net.StatusSends;
   Check(!WorldStatusPrefix(dead,AccessTools.Method(typeof(HarmonyDiagnostics),"Blind"),new object[0])&&Net.StatusSends==statuses,"dead Mook Blind remains blocked");
   session=false;source.Serenading=true;Map.NativeCalls=0;RunUpdate(source);Check(Map.NativeCalls==1,"outside a CMM world session the native map scan is unchanged");
   source.Serenading=false;Time.time+=1.1f;RunIdleUpdate(source);Check(Map.NativeCalls==2,"offline idle retains the native scan");
   Console.WriteLine("PASS: "+checks+" Desperabro dance authority, derived side effects, range, and end-flash checks");
  }catch(Exception e){Console.WriteLine("FAIL: "+e);Environment.ExitCode=1;}
 }
}
'@

$temporaryPath = Join-Path $PSScriptRoot ('desperabro-dance-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporaryPath | Out-Null
try {
    $fixturePath = Join-Path $temporaryPath 'Fixture.cs'
    $outputPath = Join-Path $temporaryPath 'Fixture.exe'
    $fixture = $fixture.Replace('__PRODUCTION__', $declarations).Replace('__NATIVE_MAP__', $nativeMap).
        Replace('__NATIVE_DANCE__', $nativeDance).Replace('__NATIVE_STUN__', $nativeStun).Replace('__NATIVE_IDLE__', $nativeIdle)
    [IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /nowarn:0649 /target:exe "/out:$outputPath" $fixturePath
    if ($LASTEXITCODE -ne 0) { throw 'Desperabro dance fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Desperabro dance synchronization regression failed.' }
}
finally {
    if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($temporaryPath)) -ne $PSScriptRoot) {
        throw 'Fixture cleanup path is outside the test directory.'
    }
    Remove-Item -LiteralPath $temporaryPath -Recurse -Force
}
