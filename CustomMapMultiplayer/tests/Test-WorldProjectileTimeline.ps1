param()

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldProjectiles.cs')
function Read-Declaration([string]$signature) {
    $start = $source.IndexOf($signature)
    if ($start -lt 0) { throw "Missing production declaration: $signature" }
    $brace = $source.IndexOf('{', $start)
    $depth = 1
    $end = $brace + 1
    while ($depth -gt 0 -and $end -lt $source.Length) {
        if ($source[$end] -eq '{') { $depth++ }
        if ($source[$end] -eq '}') { $depth-- }
        $end++
    }
    return $source.Substring($start, $end - $start)
}
$declarations = @(
    Read-Declaration 'private static void RecordWorldProjectileMotion('
    Read-Declaration 'private static void ApplyWorldProjectileMotion('
    Read-Declaration 'private static void GetWorldProjectileMotion('
) -join [Environment]::NewLine
$fixture = @'
using System;
using System.Collections.Generic;
using UnityEngine;
namespace UnityEngine {
 public static class Time { public static float timeScale=1f; }
 public struct Vector2 { public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;} public static Vector2 zero {get{return new Vector2();}} public float magnitude {get{return (float)Math.Sqrt(x*x+y*y);}} public static Vector2 Lerp(Vector2 a,Vector2 b,float t){return new Vector2(a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t);} public static Vector2 operator +(Vector2 a,Vector2 b){return new Vector2(a.x+b.x,a.y+b.y);} public static Vector2 operator -(Vector2 a,Vector2 b){return new Vector2(a.x-b.x,a.y-b.y);} public static Vector2 operator *(Vector2 a,float s){return new Vector2(a.x*s,a.y*s);} }
 public static class Mathf { public static float Clamp01(float v){return Math.Max(0,Math.Min(1,v));} public static float LerpAngle(float a,float b,float t){return a+(b-a)*t;} public static float Max(float a,float b){return Math.Max(a,b);} public static float Min(float a,float b){return Math.Min(a,b);} public static float Ceil(float v){return (float)Math.Ceiling(v);} }
}
class PID { public static PID TargetServer=new PID(),ServerID=new PID(); }
class PingController { public static float LocalTime; public static float GetPing(PID p){return 0;} public static float GetLocalTime(PID p){return LocalTime;} }
class Projectile { public bool doubleSpeed; public float life=1; public PID Owner; }
class FireBall : Projectile { }
class FireballBombardment : FireBall { }
struct WorldProjectileSample { public float Time,X,Y,VX,VY,Rotation,CapturedAt; public bool Captured; }
class WorldSnapshot { public float SentAt,PacketTime,X,Y,VX,VY,Rotation,LifeTime,ProjectileRateX,ProjectileRateY; }
class WorldEntry {
 public bool HasProjectileClockOffset,HasProjectileSpawnClock;
 public float ProjectileClockOffset,ProjectileSpawnTime,ProjectileSpawnStamp,ReceivedAt,LerpRotation;
 public Vector2 LerpFrom;
 public Projectile Object=new Projectile(); public WorldSnapshot Last=new WorldSnapshot();
 public Vector2 ProjectileCorrection; public float ProjectileCorrectionAt,ProjectileCorrectionDuration;
 public List<WorldProjectileSample> ProjectileMotion,SpearMotion;
}
static class Fixture {
 const float WorldSendInterval=1f/12f,WorldSpearSyncInterval=1f/60f;
 static int checks;
 static void Check(bool ok,string text){checks++;if(!ok){Console.WriteLine("FAIL: "+text);Environment.Exit(1);}}
 // These unrelated spear dispatches have their own production replay fixture.
 static bool TryGetWorldSpearTerminalMotion(Projectile p,WorldEntry e,out Vector2 v,out float r){v=new Vector2();r=0;return false;}
 static bool TryGetWorldSpearMotion(List<WorldProjectileSample> s,float t,float m,float l,bool d,out Vector2 v,out float r){v=new Vector2();r=0;return false;}
 __PRODUCTION__
 static WorldEntry Spawn(float direction,float stamp){return new WorldEntry {
  HasProjectileSpawnClock=true,ProjectileSpawnTime=10,ProjectileSpawnStamp=stamp,
  ProjectileMotion=new List<WorldProjectileSample> {new WorldProjectileSample {Time=10,X=95,VX=400*direction}}
 };}
 static float Render(WorldEntry e,float now){Vector2 p;float r;ApplyWorldProjectileMotion(e.Object,e,now,new WorldSnapshot(),out p,out r);return p.x;}
 static void State(WorldEntry e,float sent,float stamp,float x,float vx,float receipt){RecordWorldProjectileMotion(e,new WorldSnapshot {SentAt=sent,PacketTime=stamp,X=x,VX=vx},receipt);}
 static void Main(){
  foreach(float d in new float[]{1,-1}) {
   var early=Spawn(d,100);
   State(early,100.03f,100.01f,95+4*d,400*d,10.012f);
   Check(Math.Abs(Render(early,10.016f)-(95+6.4f*d))<0.01f,"first state before first Update advances from real spawn");
   var late=Spawn(d,100);
   Check(Math.Abs(Render(late,10.02f)-(95+8*d))<0.01f,"spawn-only sample extrapolates immediately");
   float before=Render(late,10.08f);
   State(late,100.07f,100.05f,95+20*d,400*d,10.08f);
   Check(Math.Abs(Render(late,10.08f)-before)<0.01f,"late first state preserves current position");
   // Captured joining-player packets, including a long frame whose SentAt is 84 ms ahead.
   var real=Spawn(d,311.158477783203f);
   float[] stamps={311.224578857422f,311.309967041016f,311.37255859375f};
   float[] sent={311.2312f,311.3152f,311.4570f};
   float[] dx={26.6933f,60.6102f,85.6725f};
   float[] receipts={10.09f,10.18f,10.31f};
   for(int i=0;i<3;i++) {
    before=Render(real,receipts[i]);
    State(real,sent[i],stamps[i],95+dx[i]*d,400*d,receipts[i]);
    float after=Render(real,receipts[i]);
    Check(Math.Abs(after-before)<0.35f,"captured packet correction remains below 0.35 units, packet "+i);
    Check((Render(real,receipts[i]+0.016f)-after)*d>1.3f,"no post-packet pause or reverse at captured owner speed");
   }
   var turn=Spawn(d,100);
   State(turn,100.11f,100.1f,95+40*d,-400*d,10.12f);
   float turned=Render(turn,10.12f);
   Check((Render(turn,10.14f)-turned)*d< -7.9f,"authoritative velocity reversal is preserved");
   // Real host packets: physical movement advances only 19.97 units over a 96 ms RPC gap.
   var clamped=Spawn(d,81.5954818725586f);
   float[] cs={81.6758270263672f,81.775505065918f,81.8745498657227f,81.9707870483398f};
   float[] cx={33.0176f,72.822f,112.5151f,132.4842f};
   float[] cr={10.0943f,10.1964f,10.3632f,10.421f};
   for(int i=0;i<4;i++) {
    before=Render(clamped,cr[i]);
    State(clamped,cs[i]+0.016f,cs[i],95+cx[i]*d,400*d,cr[i]);
    Check(Math.Abs(Render(clamped,cr[i])-before)<0.01f,"real clamped-frame packet cannot teleport presentation");
    Check((Render(clamped,cr[i]+0.016f)-before)*d>1.6f,"clamped-frame correction still travels forward at measured owner speed");
   }
   // Even an extreme correction is reconciled over time, not by pinning positions.
   before=Render(clamped,10.7f);
   State(clamped,82.3f,82.3f,95+150*d,400*d,10.7f);
   Check(Math.Abs(Render(clamped,10.7f)-before)<0.01f,"large correction starts continuously");
   float measured=clamped.ProjectileMotion[clamped.ProjectileMotion.Count-1].VX*d;
   Check((Render(clamped,10.716f)-before)*d>=measured*0.0079f,"large correction keeps at least half the measured speed");
   // Same production algorithm: BroHard half delta with N substeps; TimeBro scaled
   // delta with four substeps. VX is momentum, not either projectile's wall-clock speed.
   foreach(float multiplier in new float[]{1f,1.5f,4f,0.8f,2f}) {
    var shared=Spawn(d,100);
    shared.Object.doubleSpeed=multiplier==2f;
    State(shared,100.01f,100.01f,95+4*d*multiplier,400*d,10.012f);
    State(shared,100.02f,100.02f,95+8*d*multiplier,400*d,10.024f);
    var sample=shared.ProjectileMotion[shared.ProjectileMotion.Count-1];
    Check(Math.Abs(sample.VX-400*d*multiplier)<0.5f*multiplier,"observed substeps/time scaling/doubleSpeed set actual rate "+multiplier);
    float moving=Render(shared,10.2f);
    Check(Math.Abs((Render(shared,10.216f)-moving)-6.4f*d*multiplier)<0.03f,"shared path extrapolates measured rate "+multiplier);
    // A duplicate capture in the same sender frame must not reset a 4x rate to VX.
    State(shared,100.02f,100.02f,95+8*d*multiplier,400*d,10.23f);
    sample=shared.ProjectileMotion[shared.ProjectileMotion.Count-1];
    Check(Math.Abs(sample.VX-400*d*multiplier)<0.5f*multiplier,"same-frame capture retains measured rate "+multiplier);
   }
   var curve=Spawn(d,100);
   State(curve,100.1f,100.1f,95+40*d,400*d,10.11f);
   RecordWorldProjectileMotion(curve,new WorldSnapshot {PacketTime=100.2f,X=95+70*d,Y=20,VX=0,VY=400},10.22f);
   var curved=curve.ProjectileMotion[curve.ProjectileMotion.Count-1];
   Check(Math.Abs(curved.VX)<0.01f && curved.VY>350,"latest authoritative tangent changes direction without straight-line clamp");
   State(curve,100.3f,100.3f,95+70*d,0,10.33f);
   State(curve,100.4f,100.4f,95+70*d,0,10.44f);
   Check(curve.ProjectileMotion[curve.ProjectileMotion.Count-1].VX==0,"stationary owner is not forced to keep travelling");
   var clocks=Spawn(d,100);
   State(clocks,100.01f,100.01f,95+4*d,400*d,10.012f);
   State(clocks,100.02f,100.03f,95+8*d,400*d,10.034f);
   Check(Math.Abs(clocks.ProjectileMotion[clocks.ProjectileMotion.Count-1].VX-400*d)<0.5f,
       "rate uses capture delta when native RPC clock advances twice as far");
   State(clocks,100.02f,100.04f,95+8*d,400*d,10.044f);
   Check(Math.Abs(clocks.ProjectileMotion[clocks.ProjectileMotion.Count-1].VX-400*d)<0.5f,
       "world scan of an unchanged capture retains rate instead of introducing a zero sample");
   State(clocks,100.03f,100.05f,95+12*d,400*d,10.054f);
   Check(Math.Abs(clocks.ProjectileMotion[clocks.ProjectileMotion.Count-1].VX-400*d)<0.5f,
       "next real Update uses its actual position capture interval after stale scan");
  }
  var legacy=new WorldEntry {LerpFrom=new Vector2(0,0),ReceivedAt=20};
  State(legacy,100,100,40,400,20);
  Check(Math.Abs(Render(legacy,20)-0)<0.02f,"objects without a factory spawn retain their buffered timeline");
  Check(Math.Abs(Render(legacy,20+WorldSendInterval)-40)<0.02f,"legacy interpolation reaches its state after one tick");
  // Captured Bro Caesar sequence: expiry prediction used to pin x=194.82
  // while the real removal packet was still travelling. Test both directions.
  foreach(float d in new float[]{1,-1}) {
   var end=Spawn(d,100);
   end.ProjectileMotion.Add(new WorldProjectileSample {Time=764.9918f,X=153.926f*d,VX=400.202332f*d});
   end.Last.LifeTime=.100407518f;
   end.Object.life=.100407518f;
   float previous=Render(end,765.1004f);
   foreach(float now in new float[]{765.1091f,765.125f,765.15f}) {
    float next=Render(end,now);
    Check((next-previous)*d>3f,"captured terminal wait keeps moving until authoritative removal");
    previous=next;
   }
  }
  var paused=Spawn(1,100);
  paused.ProjectileCorrection=new Vector2(200,300);paused.ProjectileCorrectionDuration=100;
  var confirmed=new WorldSnapshot {X=42,Y=51,Rotation=90};Vector2 frozen;float angle;
  Time.timeScale=0f;
  ApplyWorldProjectileMotion(paused.Object,paused,100,confirmed,out frozen,out angle);
  Check(frozen.x==42&&frozen.y==51&&angle==90,"pause holds confirmed pose without extrapolation or correction");
  ApplyWorldProjectileMotion(paused.Object,paused,200,confirmed,out frozen,out angle);
  Check(frozen.x==42&&frozen.y==51,"unscaled time cannot move a paused replica");
  Time.timeScale=1f;
  ApplyWorldProjectileMotion(paused.Object,paused,200.016f,confirmed,out frozen,out angle);
  Check(Math.Abs(frozen.x-48.4f)<.01f&&frozen.y==51,"resume advances one frame without replaying paused wall time");
  var fire=Spawn(1,100);fire.Object=new FireBall();
  PingController.LocalTime=100.15f;
  RecordWorldProjectileMotion(fire,new WorldSnapshot {SentAt=100.1f,PacketTime=100.14f,X=95,Y=50,VY=-175,ProjectileRateY=-175},10.15f);
  var actual=fire.ProjectileMotion[fire.ProjectileMotion.Count-1];
  Check(Math.Abs(actual.Time-10.1f)<.0001f,"fireball timestamp follows position capture, not later RPC stamp");
  Check(actual.VY==-175,"fireball uses the owner's actual frame rate");
  // A heartbeat in a long pause must not dilute the first moving frame's rate.
  Time.timeScale=0;
  ApplyWorldProjectileMotion(fire.Object,fire,20,new WorldSnapshot {X=95,Y=50},out frozen,out angle);
  Time.timeScale=1;PingController.LocalTime=110.05f;
  RecordWorldProjectileMotion(fire,new WorldSnapshot {SentAt=110.04f,PacketTime=110.05f,X=95,Y=43,VY=-175,ProjectileRateY=-175},20.05f);
  Check(fire.ProjectileMotion[fire.ProjectileMotion.Count-1].VY==-175,"resume does not average speed over the paused interval");
  Check(fire.ProjectileCorrectionDuration<=WorldSendInterval,"fireball correction finishes within one send interval");
  ApplyWorldProjectileMotion(fire.Object,fire,20.05f+WorldSendInterval,new WorldSnapshot(),out frozen,out angle);
  Check(Math.Abs(frozen.y-(43-175*(.01f+WorldSendInterval)))<.02f,"resume converges to capture timeline without prolonged bias");
  var bombardment=Spawn(1,100);bombardment.Object=new FireballBombardment();
  RecordWorldProjectileMotion(bombardment,new WorldSnapshot {SentAt=100.1f,PacketTime=100.1f,X=95,Y=50,VY=-175},10.1f);
  RecordWorldProjectileMotion(bombardment,new WorldSnapshot {SentAt=100.2f,PacketTime=100.2f,X=95,Y=32.5f,VY=-175},10.2f);
  Check(Math.Abs(bombardment.ProjectileMotion[bombardment.ProjectileMotion.Count-1].VY+175)<.01f,
      "fireball subclass without the velocity wire tail retains its existing motion");
  Console.WriteLine("PASS: "+checks+" production projectile timeline replay checks");
 }
}
'@
$fixture = $fixture.Replace('__PRODUCTION__', $declarations)
$temporaryPath = Join-Path $PSScriptRoot ('projectile-timeline-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporaryPath | Out-Null
try {
    $fixturePath = Join-Path $temporaryPath 'Fixture.cs'
    $outputPath = Join-Path $temporaryPath 'Fixture.exe'
    [IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /nowarn:0649 /target:exe "/out:$outputPath" $fixturePath
    if ($LASTEXITCODE -ne 0) { throw 'Projectile timeline fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Projectile timeline replay failed.' }
}
finally { Remove-Item -LiteralPath $temporaryPath -Recurse -Force }
