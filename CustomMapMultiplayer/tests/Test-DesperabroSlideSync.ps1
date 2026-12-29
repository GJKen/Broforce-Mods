param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
[xml]$props = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'LocalBroforcePath.props')
$harmonyPath = Join-Path $props.Project.PropertyGroup.UnityModManagerPath '0Harmony.dll'
$slideSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.DesperabroSlide.cs')
$world = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldState.cs')
function Read-Declaration([string]$source, [string]$signature) {
    $start = $source.IndexOf($signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing production declaration: $signature" }
    $open = $source.IndexOf('{', $start)
    $depth = 0
    for ($i = $open; $i -lt $source.Length; $i++) {
        if ($source[$i] -eq '{') { $depth++ }
        if ($source[$i] -eq '}') { $depth--; if ($depth -eq 0) { return $source.Substring($start, $i - $start + 1) } }
    }
    throw "Unclosed production declaration: $signature"
}
$declarations = @(
    Read-Declaration $world 'private static void WriteWorldId('
    Read-Declaration $world 'private static NID ReadWorldId('
    Read-Declaration $world 'private static bool AcceptWorldRpc('
    Read-Declaration $world 'private static bool IsWorldRpcOwner('
    Read-Declaration $world 'private static bool IsWorldRpcObject('
) -join [Environment]::NewLine

# Compile the complete production feature; only engine and transport boundaries
# are substituted. Real Harmony checks inherited patch targets and invocation.
$fixture = @'
using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Networking;
using UnityEngine;
using Net = Networking.Networking;
namespace UnityEngine {
 public class MonoBehaviour {}
 public class GameObject { public bool activeInHierarchy=true; }
 public struct Vector2 {public float x,y;public Vector2(float a,float b){x=a;y=b;}public static Vector2 operator*(Vector2 v,float s){return new Vector2(v.x*s,v.y*s);}}
 public static class Time { public static float time,unscaledTime,timeScale=1; }
 public static class Mathf {public static float Abs(float f){return System.Math.Abs(f);}public static float Max(float a,float b){return System.Math.Max(a,b);}public static float Sign(float f){return f>=0?1:-1;}}
 public static class Random {public static float value=.75f;}
}
namespace Networking {
 public struct SID {public byte AsByte;public SID(byte v){AsByte=v;}public static bool operator==(SID a,SID b){return a.AsByte==b.AsByte;}public static bool operator!=(SID a,SID b){return !(a==b);}public override bool Equals(object o){return o is SID&&this==(SID)o;}public override int GetHashCode(){return AsByte;}}
 public struct PID {public int AsInt;public PID(int v){AsInt=v;}public static PID TargetServer=new PID(0),ServerID=new PID(6),MyID=new PID(7),TargetOthers=new PID(-1);public static bool operator==(PID a,PID b){return a.AsInt==b.AsInt;}public static bool operator!=(PID a,PID b){return !(a==b);}public override bool Equals(object o){return o is PID&&this==(PID)o;}public override int GetHashCode(){return AsInt;}}
 public struct NID {public SID Sid;public PID OwnerID;public uint GameObjectID;public ushort ComponentID;public static NID NoID;public NID(SID s,PID p,uint g,ushort c){Sid=s;OwnerID=p;GameObjectID=g;ComponentID=c;}public static bool operator==(NID a,NID b){return a.Sid==b.Sid&&a.OwnerID==b.OwnerID&&a.GameObjectID==b.GameObjectID&&a.ComponentID==b.ComponentID;}public static bool operator!=(NID a,NID b){return !(a==b);}public override bool Equals(object o){return o is NID&&this==(NID)o;}public override int GetHashCode(){return (int)GameObjectID;}}
 public class RpcSignature<A,B> {public Action<A,B> Method;public RpcSignature(Action<A,B> method){Method=method;}}
 public class Packet {public string Method;public byte[] Bytes;public bool Reliable,Immediate;public long Epoch;}
 public static class Networking {
  public static List<Packet> Packets=new List<Packet>();
  public static void RPC<A,B>(PID target,RpcSignature<A,B> signature,A a,B b,bool immediate){Packets.Add(new Packet{Method=signature.Method.Method.Name,Epoch=(long)(object)a,Bytes=(byte[])(object)b,Reliable=true,Immediate=immediate});}
  public static void UnreliableRPC<A,B>(PID target,bool a,bool b,RpcSignature<A,B> signature,A c,B d){Packets.Add(new Packet{Method=signature.Method.Method.Name,Epoch=(long)(object)c,Bytes=(byte[])(object)d,Reliable=false,Immediate=a});}
 }
}
public class AllowedRPC:Attribute {}
public class MessageInfo {public PID Sender;public double TimeStamp;}
public class RPCObject {public MessageInfo messageInfo=new MessageInfo();}
public static class RPCController {public static RPCObject CurrentRPC;}
public static class Connect {public static SID SessionID=new SID(1);public static float Timef;public static bool IsHost;}
public static class PingController {public static float GetLocalTime(PID sender){return Connect.Timef;}}
public static class Registry {
 public static Dictionary<NID,object> Objects=new Dictionary<NID,object>();
 public static object GetObject(NID id){object o;return Objects.TryGetValue(id,out o)?o:null;}
 public static NID GetNID(object o){var n=o as BroforceObject;return n==null?NID.NoID:n.Nid;}
}
public class BroforceObject:MonoBehaviour {public NID Nid;public PID Owner;public bool IsMine,destroyed;public float X,Y,xI,yI;public int health=1;public GameObject gameObject=new GameObject();}
public class TestVanDammeAnim:BroforceObject {
 protected int rollingFrames;protected float frameRate=.025f;public int playerNum=1;public float counter;public int NativeAnimations,RollAnimations,HideCalls;
 [MethodImpl(MethodImplOptions.NoInlining)] protected virtual void AnimateRunning(){NativeAnimations++;}
 [MethodImpl(MethodImplOptions.NoInlining)] protected virtual void AnimateJumping(){rollingFrames=0;NativeAnimations++;}
 protected virtual void AnimateActualIdleFrames(){NativeAnimations++;}
 protected void DeactivateGun(){HideCalls++;}
 public void RunPose(bool jumping){if(jumping)AnimateJumping();else AnimateRunning();}
 public int Rolling {get{return rollingFrames;}set{rollingFrames=value;}}
 public float Rate {get{return frameRate;}set{frameRate=value;}}
}
public class Desperabro:TestVanDammeAnim {
 public enum MariachiBroType {Desperabro,Campa,Quino}public MariachiBroType mariachiBroType;
 [MethodImpl(MethodImplOptions.NoInlining)] protected void Update(){}
 protected virtual void AnimateRolling(){RollAnimations++;DeactivateGun();}
 [MethodImpl(MethodImplOptions.NoInlining)] protected override void AnimateActualIdleFrames(){NativeAnimations++;}
}
public class CustomDesperabro:Desperabro {}
public enum DamageType {Bullet}
public class Projectile:BroforceObject {
 public int playerNum=-1,damage=1,damageInternal=1,DamageCalls;public float life=.5f;public MonoBehaviour firedBy;public bool giveDeflectAchievementOnMookKill,isDamageable,doubleSpeed;
 public void SetDamage(int d){damage=damageInternal=d;}
 public void Damage(int d,DamageType type,float x,float y,float delay,int player){DamageCalls++;}
}
public static class GameModeController {public static bool DoesPlayerNumDamage(int a,int b){return a!=b;}}
public static class Map {
 public static List<Projectile> projectiles=new List<Projectile>();
 [MethodImpl(MethodImplOptions.NoInlining)] public static bool DeflectProjectiles(MonoBehaviour owner,int player,float range,float x,float y,float vx,bool achievement){NativeCalls++;return true;}
 public static int NativeCalls;
}
public static class EffectsController {
 static int meleeStrikeYScale=1;public static int Calls,LastScale;public static float LastX,LastY;
 public static int Scale {get{return meleeStrikeYScale;}set{meleeStrikeYScale=value;}}
 public static void CreateMeleeStrikeLargeEffect(float x,float y,float vx,float vy){Calls++;LastX=x;LastY=y;LastScale=meleeStrikeYScale;meleeStrikeYScale*=-1;}
}
public class Player {public TestVanDammeAnim character;}
public static class HeroController {public static Player[] players=new Player[4];}
namespace CustomMapMultiplayer {
 internal static partial class HarmonyDiagnostics {
  __PRODUCTION__
  static long _worldEpoch=100;static int _worldSequence;static bool _worldHitMessagesPending,session=true;
  static bool IsWorldSession(){return session;}static bool IsMariachiSession(){return _worldEpoch!=0&&session;}
  class WorldSnapshot {public bool ProjectileRedirected,ProjectileDeflectAchievement;public int Player,ProjectileDamage,ProjectileDamageInternal,Revision;public NID ProjectileFiredBy;}
  class WorldEntry {public BroforceObject Object;public bool ProjectileRedirected;public WorldSnapshot Last;public float ProjectileCapturedAt;public Vector2 ProjectileCapturedPosition,ProjectileRate;}
  static List<WorldEntry> WorldCandidates=new List<WorldEntry>();static List<WorldSnapshot> SentStates=new List<WorldSnapshot>();
  static WorldEntry RegisterWorldObject(Projectile p){foreach(var e in WorldCandidates)if(e.Object==p)return e;var n=new WorldEntry{Object=p};WorldCandidates.Add(n);return n;}
  static WorldSnapshot CaptureWorldState(WorldEntry entry){var s=new WorldSnapshot();CaptureWorldProjectileRedirect((Projectile)entry.Object,entry,s);return s;}
  static void SendWorldStates(WorldSnapshot[] states,PID target,bool reliable){SentStates.AddRange(states);}
  static Harmony harmony=new Harmony("test.desperabro.slide");
  static void PatchWorldMethod(MethodBase method,string prefix,string postfix){harmony.Patch(method,prefix==null?null:new HarmonyMethod(typeof(HarmonyDiagnostics).GetMethod(prefix,BindingFlags.Static|BindingFlags.NonPublic)),postfix==null?null:new HarmonyMethod(typeof(HarmonyDiagnostics).GetMethod(postfix,BindingFlags.Static|BindingFlags.NonPublic)),null,null);}
  static int checks;static void Check(bool pass,string message){checks++;if(!pass)throw new Exception(message);}
  static NID Id(int owner,uint go){return new NID(Connect.SessionID,new PID(owner),go,2);}
  static Desperabro Hero(bool mine){var h=new Desperabro{Nid=Id(7,10),Owner=new PID(7),IsMine=mine,X=100,Y=104};Registry.Objects[h.Nid]=h;return h;}
  static Projectile Bullet(bool mine,float vx){var p=new Projectile{Nid=Id(0,(uint)(20+WorldCandidates.Count)),Owner=PID.TargetServer,IsMine=mine,X=106,Y=110,xI=vx};Registry.Objects[p.Nid]=p;RegisterWorldObject(p);return p;}
  static Packet Last(string name){for(int i=Net.Packets.Count-1;i>=0;i--)if(Net.Packets[i].Method==name)return Net.Packets[i];throw new Exception("missing packet "+name);}
  static void Sender(int owner){RPCController.CurrentRPC=new RPCObject{messageInfo=new MessageInfo{Sender=new PID(owner),TimeStamp=Connect.Timef}};}
 static void Reset(){ClearDesperabroSlides();Net.Packets.Clear();WorldCandidates.Clear();Map.projectiles.Clear();Registry.Objects.Clear();SentStates.Clear();Time.time=Time.unscaledTime=10;Connect.Timef=10;Connect.IsHost=false;EffectsController.Calls=0;EffectsController.Scale=1;session=true;_worldEpoch=100;_worldSequence=0;HeroController.players=new Player[4];}
  public static void Main(){try {
   PatchDesperabroSlide();Reset();var h=Hero(true);h.Rolling=13;DesperabroSlideUpdatePostfix(h);var start=Last("ReceiveDesperabroSlideRPC");
   Check(start.Reliable,"slide start is reliable");h.IsMine=false;Sender(7);ReceiveDesperabroSlideRPC(100,start.Bytes);var state=GetDesperabroSlide(h);
   Check(h.Rolling==13&&ProjectDesperabroRolling(state,Time.time)==13,"replica receives roll phase without dash input");
   h.RunPose(false);Check(h.RollAnimations==1&&h.NativeAnimations==0,"real Harmony inherited running patch selects knee-slide presentation");
   h.RunPose(true);Check(h.RollAnimations==1&&h.HideCalls==2&&h.Rolling==13,"jump pose cannot clear confirmed phase or repeat stage sounds");
   Check(ProjectDesperabroRolling(state,10.026f)==12&&ProjectDesperabroRolling(state,10.051f)==11,"early roll stages use native short cadence");
   Check(ProjectDesperabroRolling(state,10.12f)==11&&ProjectDesperabroRolling(state,10.132f)==10,"middle stages use native longer cadence");
   Check(ProjectDesperabroRolling(state,11)==0,"phase expires locally if corrections stop");
   var rev=state.Revision;Sender(9);ReceiveDesperabroSlideRPC(100,start.Bytes);Check(state.Revision==rev,"foreign slide sender rejected");
   h.IsMine=true;h.Rolling=0;Time.time+=.05f;DesperabroSlideUpdatePostfix(h);var stop=Last("ReceiveDesperabroSlideRPC");
   h.IsMine=false;Sender(7);ReceiveDesperabroSlideRPC(100,stop.Bytes);ReceiveDesperabroSlideRPC(100,start.Bytes);Check(state.Rolling==0,"reliable interrupt rejects delayed active phase");
   h.RunPose(false);Check(h.NativeAnimations==1,"ordinary pose resumes after interrupt");
   h.IsMine=true;h.Rolling=8;HeroController.players[1]=new Player{character=h};SendDesperabroSlideBaseline(new PID(9));var baseline=Last("ReceiveDesperabroSlideRPC");
   ClearDesperabroSlides();h.IsMine=false;Sender(7);ReceiveDesperabroSlideRPC(100,baseline.Bytes);Check(GetDesperabroSlide(h).Rolling==8,"late-join baseline restores in-progress roll");
   h.health=0;DesperabroSlideUpdatePostfix(h);Check(h.Rolling==0,"dead replica does not retain rolling gameplay field");
   Reset();h=Hero(true);var replica=Bullet(false,-400);bool result=true;
   DesperabroDeflectPrefix(h,1,8,106,110,200,true,ref result);
   Check(!result&&replica.xI==-400&&replica.playerNum==-1&&EffectsController.Calls==1,"client predicts one visual effect without mutating a non-owned bullet");
   var pulse=Last("ReceiveDesperabroDeflectionRPC");Check(!pulse.Reliable&&pulse.Immediate,"bounded active scan uses immediate unreliable transport");Check(_worldHitMessagesPending,"deflection request flushes with same-frame world messages");
   h.IsMine=false;replica.IsMine=true;Sender(7);ReceiveDesperabroDeflectionRPC(100,pulse.Bytes);
   Check(replica.xI==400&&replica.playerNum==1&&replica.firedBy==h,"projectile authority reverses registered bullet with empty Map.projectiles");
   Check(replica.damage==5&&replica.damageInternal==5&&replica.life==1&&replica.giveDeflectAchievementOnMookKill,"native damage, life and achievement changes retained");
   Check(SentStates.Count==1&&SentStates[0].ProjectileRedirected&&SentStates[0].ProjectileFiredBy==h.Nid,"confirmed redirect is captured for state and late-join baselines");
   Check(EffectsController.Calls==2,"authority creates its own effect while the client prediction remains local");
   var effect=Last("ReceiveDesperabroDeflectEffectRPC");Check(effect.Reliable&&effect.Immediate,"large effect delivered reliably and immediately");
   ReceiveDesperabroDeflectionRPC(100,pulse.Bytes);Check(EffectsController.Calls==2&&replica.life==1,"duplicate scan cannot reflect or extend twice");
   var snapshot=SentStates[0];var remoteBullet=new Projectile();var remoteEntry=new WorldEntry{Object=remoteBullet};ApplyWorldProjectileRedirect(remoteBullet,remoteEntry,snapshot);
   Check(remoteBullet.playerNum==1&&remoteBullet.firedBy==h&&remoteBullet.damage==5&&remoteBullet.damageInternal==5&&remoteBullet.giveDeflectAchievementOnMookKill,"redirect apply restores faction, actor and both damage fields");
   EffectsController.Calls=0;EffectsController.Scale=-1;Sender(6);ReceiveDesperabroDeflectEffectRPC(100,effect.Bytes);ReceiveDesperabroDeflectEffectRPC(100,effect.Bytes);
   Check(EffectsController.Calls==0&&EffectsController.Scale==-1,"authoritative effect suppresses the matching local prediction and deduplicates its echo");
   ReceiveDesperabroDeflectEffectRPC(99,effect.Bytes);Check(EffectsController.Calls==0,"old epoch cannot replay effect");
   Reset();h=Hero(true);var own=Bullet(true,-400);Map.projectiles.Add(own);Map.projectiles.Add(own);result=Map.DeflectProjectiles(h,1,8,106,110,200,true);
   Check(!result&&own.xI==400&&own.life==1&&EffectsController.Calls==1,"real Harmony Map patch suppresses caller effect and deduplicates registered/map bullet");
   Reset();h=Hero(true);own=Bullet(true,400);result=true;DesperabroDeflectPrefix(h,1,8,106,110,200,true,ref result);
   Check(own.playerNum==1&&own.firedBy==h&&own.damage==1&&own.life==.5f&&EffectsController.Calls==0&&SentStates.Count==1,"same-direction native faction-only contact syncs without white line");
   Reset();h=Hero(false);own=Bullet(true,-400);result=true;DesperabroDeflectPrefix(h,1,8,106,110,200,true,ref result);Check(own.xI==-400&&Net.Packets.Count==0,"replica native Update cannot decide contacts");
   Reset();h=Hero(true);Bullet(false,-400);result=true;DesperabroDeflectPrefix(h,1,8,106,110,200,true,ref result);pulse=Last("ReceiveDesperabroDeflectionRPC");h.IsMine=false;WorldCandidates[0].Object.IsMine=true;
   Sender(9);ReceiveDesperabroDeflectionRPC(100,pulse.Bytes);Check(SentStates.Count==0,"foreign deflection requester rejected");
   Sender(7);RPCController.CurrentRPC.messageInfo.TimeStamp=9;ReceiveDesperabroDeflectionRPC(100,pulse.Bytes);Check(SentStates.Count==0,"stale scan cannot create late reflection");
   Sender(7);GetDesperabroSlide(h).DeflectRevision=100;ReceiveDesperabroDeflectionRPC(100,pulse.Bytes);Check(SentStates.Count==0,"older scan rejected after newer authoritative phase");
   Reset();h=Hero(true);session=false;result=true;Check(DesperabroDeflectPrefix(h,1,8,106,110,200,true,ref result),"offline native deflection retained");
   session=true;var custom=new CustomDesperabro();Check(DesperabroDeflectPrefix(custom,1,8,106,110,200,true,ref result),"custom heroes remain outside this adaptation");
   Console.WriteLine("PASS: "+checks+" production Desperabro slide, authority, redirect and effect checks");
  }catch(Exception e){Console.WriteLine("FAIL: "+e);Environment.ExitCode=1;}}
 }
}
'@
$temporaryPath = Join-Path $PSScriptRoot ('desperabro-slide-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporaryPath | Out-Null
try {
    $featurePath = Join-Path $temporaryPath 'Feature.cs'
    $fixturePath = Join-Path $temporaryPath 'Fixture.cs'
    $outputPath = Join-Path $temporaryPath 'Fixture.exe'
    [IO.File]::WriteAllText($featurePath, $slideSource, (New-Object Text.UTF8Encoding($false)))
    [IO.File]::WriteAllText($fixturePath, $fixture.Replace('__PRODUCTION__', $declarations), (New-Object Text.UTF8Encoding($false)))
    Copy-Item -LiteralPath $harmonyPath -Destination $temporaryPath
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /nowarn:0649,0414 /target:exe "/reference:$harmonyPath" "/out:$outputPath" $featurePath $fixturePath
    if ($LASTEXITCODE -ne 0) { throw 'Desperabro slide fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Desperabro slide regression failed.' }
}
finally {
    if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($temporaryPath)) -ne $PSScriptRoot) { throw 'Fixture cleanup escaped the test directory.' }
    Remove-Item -LiteralPath $temporaryPath -Recurse -Force
}
