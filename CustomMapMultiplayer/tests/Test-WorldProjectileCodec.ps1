param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$world = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldState.cs')
$status = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldPersistentStatus.cs')
function Read-Declaration([string]$source, [string]$signature) {
    $start = $source.IndexOf($signature)
    if ($start -lt 0) { throw "Missing production declaration: $signature" }
    $end = $source.IndexOf('{', $start) + 1
    $depth = 1
    while ($depth -gt 0) {
        if ($source[$end] -eq '{') { $depth++ }
        if ($source[$end] -eq '}') { $depth-- }
        $end++
    }
    return $source.Substring($start, $end - $start)
}
$declarations = @(
    Read-Declaration $world 'private enum WorldFlags'
    Read-Declaration $world 'private sealed class WorldSnapshot'
    Read-Declaration $world 'private static void WriteWorldId('
    Read-Declaration $world 'private static NID ReadWorldId('
    Read-Declaration $world 'private static void WriteWorldState('
    Read-Declaration $world 'private static WorldSnapshot ReadWorldState('
    Read-Declaration $world 'private static void ReceiveWorldStatesRPC('
    Read-Declaration $status 'private static void WriteWorldPersistentStatus('
    Read-Declaration $status 'private static void ReadWorldPersistentStatus('
) -join [Environment]::NewLine
$fixture = @'
using System;
using System.IO;
using System.Collections.Generic;
class MessageInfo { public float TimeStamp; public int Sender; }
class RPCObject { public MessageInfo messageInfo = new MessageInfo(); }
static class RPCController { public static RPCObject CurrentRPC; }
static class Time { public static float time; }
struct SID { public byte AsByte; public SID(byte b){AsByte=b;} }
struct PID { public int AsInt; public PID(int n){AsInt=n;} }
struct NID {
 public SID Sid; public PID OwnerID; public uint GameObjectID; public ushort ComponentID;
 public static NID NoID;
 public NID(SID s,PID p,uint g,ushort c){Sid=s;OwnerID=p;GameObjectID=g;ComponentID=c;}
}
struct Vector2 { public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;} }
struct Vector3 { public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;} }
enum DamageType { Bullet }
static class Fixture {
 __PRODUCTION__
 static Dictionary<NID,WorldSnapshot> WorldPending=new Dictionary<NID,WorldSnapshot>();
 static int applied;
 static bool AcceptWorldRpc(long epoch){return RPCController.CurrentRPC!=null;}
 static bool IsWorldRpcObject(NID id,int owner){return RPCController.CurrentRPC.messageInfo.Sender==owner;}
 static bool TryApplyWorldState(WorldSnapshot state){applied++;RPCController.CurrentRPC=null;return true;}
 static void Check(bool value,string label){if(!value)throw new Exception(label);}
 static void Main(){
  var projectile=new WorldSnapshot {Type="BulletTimeBro",LifeTime=.005f,SentAt=123.5f,
   Row=17,Column=19,GroundHeight=23,Flags=WorldFlags.SpritePose|WorldFlags.Pickup,
   PoseFrame=7,PoseOffset=new Vector3(1,2,3),PickupType=5,PickupDelay=.75f,StatusMaterial="test",ParachuteActive=true};
  var removed=new WorldSnapshot {Type="Projectile",Flags=WorldFlags.Removed,Revision=42,LifeTime=-.01f};
  using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
   WriteWorldState(writer,projectile);WriteWorldState(writer,removed);writer.Flush();
   var bytes=stream.ToArray();
   // Keep the existing protocol 25 layout: Row immediately follows LifeTime.
   int stepOffset=8+1+projectile.Type.Length+4+4+4+1+2+6*4+2*4+4+4+2+4+4+4+4;
   Check(BitConverter.ToInt32(bytes,stepOffset)==17,"protocol 25 Row wire position");
   stream.Position=0;
   using(var reader=new BinaryReader(stream)){
    var a=ReadWorldState(reader);var b=ReadWorldState(reader);
    Check(a.ParachuteActive&&!b.ParachuteActive,"open and closed parachutes round-trip in adjacent states");
    Check(a.LifeTime==.005f&&a.SentAt==123.5f,"existing lifetime and capture fields round-trip");
    Check(a.Row==17&&a.Column==19&&a.GroundHeight==23&&a.PoseFrame==7&&a.PoseOffset.z==3&&
     a.PickupDelay==.75f&&a.StatusMaterial=="test","following and optional fields remain aligned");
    Check(b.Flags==WorldFlags.Removed&&b.Revision==42&&b.LifeTime==-.01f&&stream.Position==stream.Length,
     "adjacent terminal state remains aligned");
   }
  }
  var worm=new WorldSnapshot {Type="AlienGiantSandWorm",WormSetup=true,WormActive=true,WormProgress=514.25f,
   WormCenterX=432.5f,WormCurveY=88,WormRadius=128,WormMinimum=12,WormDisappear=901,WormDirection=-1};
  var rain=new WorldSnapshot {Type="BossSatanFloatingHead",RainingFire=true,RainColumn=-15,RainCentre=166,
   RainDirection=1,RainHeight=1180,RainCounter=.082f};
  using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
   WriteWorldState(writer,worm);WriteWorldState(writer,rain);WriteWorldState(writer,removed);writer.Flush();stream.Position=0;
   using(var reader=new BinaryReader(stream)){
    var a=ReadWorldState(reader);var b=ReadWorldState(reader);var c=ReadWorldState(reader);
    Check(a.WormSetup&&a.WormActive&&a.WormProgress==514.25f&&a.WormCenterX==432.5f&&a.WormCurveY==88&&
     a.WormRadius==128&&a.WormMinimum==12&&a.WormDisappear==901&&a.WormDirection==-1,"worm path and progress round-trip");
    Check(b.RainingFire&&b.RainColumn==-15&&b.RainCentre==166&&b.RainDirection==1&&b.RainHeight==1180&&
     b.RainCounter==.082f,"rain state round-trips after worm extension");
    Check(c.Type=="Projectile"&&c.Revision==42&&stream.Position==stream.Length,"ordinary state after both extensions remains aligned");
   }
  }
  using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
   WriteWorldState(writer,new WorldSnapshot {Type="FireBall",ProjectileRateX=2,ProjectileRateY=-175});
   WriteWorldState(writer,removed);writer.Flush();stream.Position=0;
   using(var reader=new BinaryReader(stream)){
    var a=ReadWorldState(reader);var b=ReadWorldState(reader);
    Check(a.ProjectileRateX==2&&a.ProjectileRateY==-175&&b.Revision==42&&stream.Position==stream.Length,
     "fireball measured rate tail leaves following state aligned");
   }
   var rpc=new RPCObject();RPCController.CurrentRPC=rpc;
   ReceiveWorldStatesRPC(1,stream.ToArray());
   Check(applied==2&&RPCController.CurrentRPC==rpc,"nested native RPC cannot erase context or discard the rest of the batch");
  }
  var flesh=new WorldSnapshot {Type="AlienFleshBlock",FleshRegenerating=true,FleshFrame=13,FleshDirection=4,FleshRow=3,
   FleshHidden=11,FleshGrowing=4,FleshEdges=0x06010500,FleshVisual=0x0413,FleshRenderers=0x0313,FleshDelay=.037f,FleshSideDelay=.025f,
   FleshSize=new Vector3(13,16,64),FleshCentre=new Vector3(1.5f,0,0)};
  using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
   WriteWorldState(writer,flesh);WriteWorldState(writer,removed);writer.Flush();stream.Position=0;
   using(var reader=new BinaryReader(stream)){
    var a=ReadWorldState(reader);var b=ReadWorldState(reader);
    Check(a.FleshRegenerating&&a.FleshFrame==13&&a.FleshDirection==4&&a.FleshRow==3,"flesh growth phase and direction round-trip");
    Check(a.FleshHidden==11&&a.FleshGrowing==4&&a.FleshEdges==0x06010500&&a.FleshVisual==0x0413&&a.FleshRenderers==0x0313,"flesh neighbour edges and renderer states round-trip");
    Check(a.FleshSize.x==13&&a.FleshSize.z==64&&a.FleshCentre.x==1.5f&&a.FleshDelay==.037f&&a.FleshSideDelay==.025f,
     "flesh partial collider and animation timers round-trip");
    Check(b.Revision==42&&stream.Position==stream.Length,"flesh extension preserves the following terminal state");
   }
  }
  var cr666=new WorldSnapshot {Type="DolphLundrenSoldier",CRDeathCount=2,CRReviveCount=1,CRReviveHealth=150,
   CRReviveTime=1.25f,CRDownTime=.5f,CRBonusHealth=75,CRGetUpQuick=true,Flags=WorldFlags.SpritePose,PoseFrame=3};
  using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
   WriteWorldState(writer,cr666);WriteWorldState(writer,removed);writer.Flush();stream.Position=0;
   using(var reader=new BinaryReader(stream)){
    var a=ReadWorldState(reader);var b=ReadWorldState(reader);
    Check(a.CRDeathCount==2&&a.CRReviveCount==1&&a.CRReviveHealth==150,"GR666 authoritative revive counters round-trip");
    Check(a.CRReviveTime==1.25f&&a.CRDownTime==.5f&&a.CRBonusHealth==75&&a.CRGetUpQuick&&a.PoseFrame==3,
     "GR666 timers, health buffer and get-up pose round-trip");
    Check(b.Revision==42&&stream.Position==stream.Length,"GR666 extension preserves the following terminal state");
   }
  }
  var redirected=new WorldSnapshot {Type="BulletMook",ProjectileRedirected=true,Player=1,
   ProjectileFiredBy=new NID(new SID(1),new PID(7),70002,2),ProjectileDamage=5,ProjectileDamageInternal=4,
   ProjectileDeflectAchievement=true,LifeTime=.95f,VX=400,VY=-18};
  using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
   WriteWorldState(writer,redirected);WriteWorldState(writer,removed);writer.Flush();stream.Position=0;
   using(var reader=new BinaryReader(stream)){
    var a=ReadWorldState(reader);var b=ReadWorldState(reader);
    Check(a.ProjectileRedirected&&a.Player==1&&a.ProjectileFiredBy.OwnerID.AsInt==7&&a.ProjectileFiredBy.GameObjectID==70002,
     "redirected projectile faction and firing hero round-trip");
    Check(a.ProjectileDamage==5&&a.ProjectileDamageInternal==4&&a.ProjectileDeflectAchievement&&a.LifeTime==.95f&&a.VX==400&&a.VY==-18,
     "redirected projectile damage, achievement, lifetime and velocity round-trip");
    Check(!b.ProjectileRedirected&&b.Revision==42&&stream.Position==stream.Length,
     "optional redirect state preserves adjacent terminal packet alignment");
   }
  }
  Console.WriteLine("PASS: 20 production state codec and reentrant RPC checks");
 }
}
'@
$fixture = $fixture.Replace('__PRODUCTION__', $declarations)
$temporaryPath = Join-Path $PSScriptRoot ('projectile-codec-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporaryPath | Out-Null
try {
    $sourcePath = Join-Path $temporaryPath 'Fixture.cs'
    $outputPath = Join-Path $temporaryPath 'Fixture.exe'
    [IO.File]::WriteAllText($sourcePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /nowarn:0649 /target:exe "/out:$outputPath" $sourcePath
    if ($LASTEXITCODE -ne 0) { throw 'Projectile state codec compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Projectile state codec checks failed.' }
}
finally { Remove-Item -LiteralPath $temporaryPath -Recurse -Force }
