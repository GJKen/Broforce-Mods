param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$fixture = @'
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
namespace UnityEngine {
 public class Object {
  public bool destroyed;
  static bool Missing(Object o){return ReferenceEquals(o,null)||o.destroyed;}
  public static bool operator ==(Object a,Object b){return Missing(a)&&Missing(b)||ReferenceEquals(a,b);}
  public static bool operator !=(Object a,Object b){return !(a==b);}
  public override bool Equals(object o){return ReferenceEquals(this,o);}
  public override int GetHashCode(){return base.GetHashCode();}
 }
}
namespace HarmonyLib {
 public class CodeInstruction {
  public OpCode opcode; public object operand; public List<Label> labels=new List<Label>();
  public CodeInstruction(OpCode op,object arg){opcode=op;operand=arg;}
 }
 public static class AccessTools {
  const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
  public static FieldInfo Field(Type t,string n){return t.GetField(n,F);}
  public static MethodInfo Method(Type t,string n,Type[] p,Type[] g){return t.GetMethod(n,F);}
 }
}
namespace Networking {
 public delegate void RpcSignature<A,B,C,D>(A a,B b,C c,D d);
 public static class Networking {
  public static void RPC<A,B,C,D>(PID target,RpcSignature<A,B,C,D> call,A a,B b,C c,D d,bool immediate){CustomMapMultiplayer.HarmonyDiagnostics.Sends++;}
 }
}
class AllowedRPC:Attribute {}
public struct PID {
 public int AsInt; public PID(int i){AsInt=i;}
 public static PID TargetOthers=new PID(-1),TargetServer=new PID(-2),ServerID=new PID(1);
 public static bool operator ==(PID a,PID b){return a.AsInt==b.AsInt;}
 public static bool operator !=(PID a,PID b){return !(a==b);}
 public override bool Equals(object o){return o is PID&&this==(PID)o;}
 public override int GetHashCode(){return AsInt;}
}
struct NID {
 public int Id; public PID OwnerID; public NID(int i){Id=i;OwnerID=new PID(2);}
 public static NID NoID;
 public static bool operator ==(NID a,NID b){return a.Id==b.Id&&a.OwnerID==b.OwnerID;}
 public static bool operator !=(NID a,NID b){return !(a==b);}
 public override bool Equals(object o){return o is NID&&this==(NID)o;}
 public override int GetHashCode(){return Id;}
}
class Projectile:UnityEngine.Object {}
class TestVanDammeAnim:UnityEngine.Object {
 protected int gunFrame; public bool IsMine,wasFire; public int health=1; public NID Nid=new NID(3);public PID Owner=new PID(2);
 public void Update(){}
}
class DemolitionBro:TestVanDammeAnim {
 protected Projectile currentBomb;
 public int Throws,Detonates,Row;
 public void SetBomb(Projectile p){currentBomb=p;}
 protected void UseFire(){
  if(!CustomMapMultiplayer.HarmonyDiagnostics.ReplayAllowed(this))throw new Exception("replay scope missing");
  if(wasFire)throw new Exception("late held input suppressed the real action");
  if(CustomMapMultiplayer.HarmonyDiagnostics.HasBomb(this,currentBomb))Detonates++;else Throws++;
  gunFrame=3;
 }
 protected void SetGunSprite(int frame,int row){Row=row+(CustomMapMultiplayer.HarmonyDiagnostics.HasBomb(this,currentBomb)?2:0);}
}
class CustomDemolition:DemolitionBro {}
class Player {public TestVanDammeAnim character;}
static class HeroController {public static Player[] players=new Player[4];}
class Info {public PID Sender=new PID(2);}
class Rpc {public Info messageInfo=new Info();}
static class RPCController {public static Rpc CurrentRPC=new Rpc();}
static class Registry {public static DemolitionBro Hero;public static object GetObject(NID id){return Hero!=null&&id==Hero.Nid?Hero:null;}}
namespace CustomMapMultiplayer {
 internal static partial class HarmonyDiagnostics {
  static long _worldEpoch=7;static bool Session=true,_worldHitMessagesPending;internal static int Sends;static int checks;
  static bool IsWorldSession(){return Session;}
  static bool AcceptWorldRpc(long e){return e==_worldEpoch&&Session&&RPCController.CurrentRPC!=null;}
  static bool IsWorldRpcObject(NID id,int owner){return RPCController.CurrentRPC.messageInfo.Sender.AsInt==owner;}
  static void PatchWorldMethod(MethodBase m,string p,string s){}
  static void PatchWorldMethod(MethodBase m,string p,string s,string t,string f){}
  static MethodInfo GetPatchMethod(string n){return typeof(HarmonyDiagnostics).GetMethod(n,BindingFlags.NonPublic|BindingFlags.Static);}
  internal static bool HasBomb(DemolitionBro h,Projectile p){return DemolitionHasBomb(p,null,h);}
  internal static bool ReplayAllowed(DemolitionBro h){byte stage;return DemolitionActionPrefix(h,null,out stage);}
  static void Check(bool b,string label){checks++;if(!b)throw new Exception(label);}
  static void Main(){
   byte action;var owner=new DemolitionBro {IsMine=true};var bomb=new Projectile();owner.SetBomb(bomb);
   Check(DemolitionActionPrefix(owner,bomb,out action)&&action==2,"owner selects real detonation");
   Check(DemolitionActionPrefix(owner,null,out action)&&action==1,"owner selects real throw");
   owner.wasFire=true;Check(DemolitionActionPrefix(owner,bomb,out action)&&action==0,"held input sends no extra action");owner.wasFire=false;
   DemolitionBombUpdatePostfix(owner);Check(Sends==1,"initial state sent");
   DemolitionBombUpdatePostfix(owner);Check(Sends==1,"unchanged state sends nothing");
   bomb.destroyed=true;DemolitionBombUpdatePostfix(owner);Check(Sends==2,"external bomb destruction ends held stage");
   DemolitionActionPostfix(owner,1,false);Check(Sends==2,"skipped native action sends nothing");
   var hero=new DemolitionBro {wasFire=true};Registry.Hero=hero;
   Check(!ReplayAllowed(hero),"replica native input cannot replay another throw");
   ReceiveDemolitionPoseRPC(7,hero.Nid,1,true);Check(hero.Throws==1&&hero.Detonates==0,"throw replay once");
   Check(hero.wasFire&&HasBomb(hero,null),"preserve input and held stage without bomb object");
   ReceiveDemolitionPoseRPC(7,hero.Nid,2,false);Check(hero.Detonates==1&&hero.Throws==1,"detonation pose survives missing bomb");
   Check(!HasBomb(hero,null)&&_replayingDemolition==null,"detonation completes and replay scope clears");
   ReceiveDemolitionPoseRPC(7,hero.Nid,0,true);Check(hero.Row==2,"late join restores held pose without replaying attack");
   ReceiveDemolitionPoseRPC(7,hero.Nid,0,false);Check(hero.Row==0&&hero.Throws==1,"external removal restores neutral pose");
   ReceiveDemolitionPoseRPC(6,hero.Nid,1,true);Check(hero.Throws==1,"old epoch rejected");
   ReceiveDemolitionPoseRPC(7,hero.Nid,3,true);Check(hero.Throws==1,"invalid action rejected");
   RPCController.CurrentRPC.messageInfo.Sender=new PID(3);ReceiveDemolitionPoseRPC(7,hero.Nid,1,true);Check(hero.Throws==1,"foreign owner rejected");
   RPCController.CurrentRPC.messageInfo.Sender=new PID(2);hero.health=0;ReceiveDemolitionPoseRPC(7,hero.Nid,1,true);Check(hero.Throws==1,"dead hero does not replay");hero.health=1;
   hero.IsMine=true;ReceiveDemolitionPoseRPC(7,hero.Nid,1,true);Check(hero.Throws==1,"owner does not replay");hero.IsMine=false;
   Session=false;Check(ReplayAllowed(hero)&&!HasBomb(hero,null),"offline keeps native behavior");Session=true;
   Check(ReplayAllowed(new CustomDemolition()),"custom subclass keeps native behavior");
   var compare=typeof(UnityEngine.Object).GetMethod("op_Inequality");var ops=new List<HarmonyLib.CodeInstruction>(DemolitionStageTranspiler(new[]{new HarmonyLib.CodeInstruction(OpCodes.Call,compare)}));
   Check(ops.Count==2&&ops[0].opcode==OpCodes.Ldarg_0&&((MethodInfo)ops[1].operand).Name=="DemolitionHasBomb","replace only semantic bomb check");
   Console.WriteLine("PASS: "+checks+" production Demolition pose checks");
  }
 }
}
'@
$temporaryPath = Join-Path $PSScriptRoot ('demolition-pose-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporaryPath | Out-Null
try {
    $fixturePath = Join-Path $temporaryPath 'Fixture.cs'
    $outputPath = Join-Path $temporaryPath 'Fixture.exe'
    [IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /nowarn:0649 /target:exe "/out:$outputPath" $fixturePath (Join-Path $projectRoot 'src\HarmonyDiagnostics.DemolitionPose.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Demolition pose fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Demolition pose regression failed.' }
}
finally { Remove-Item -LiteralPath $temporaryPath -Recurse -Force }
