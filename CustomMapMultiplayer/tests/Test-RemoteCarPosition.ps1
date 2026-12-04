param()
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path (Split-Path -Parent $PSScriptRoot) 'src\HarmonyDiagnostics.WorldState.cs')
$method = $source.Substring($source.IndexOf('private static bool ApplyWorldObjectState('))
$start = $method.IndexOf('entry.LerpFrom = new Vector2(obj.X, obj.Y);')
$end = $method.IndexOf('var dog = obj as MookDog;', $start)
$first = $method.Substring($start, $end - $start)
$start = $method.IndexOf('if (projectile == null && pickup == null')
$end = $method.IndexOf('if (pickup != null && !smoothPickup)', $start)
$last = $method.Substring($start, $end - $start)
$late = $source.Substring($source.IndexOf('internal static void LateUpdateWorldReplicas('))
$motionStart = $source.IndexOf('private static void RecordWorldRemoteCarMotion(')
$motion = $source.Substring($motionStart, $source.IndexOf('internal static void LateUpdateWorldReplicas(') - $motionStart)
$senderStart = $source.IndexOf('private static void WorldRemoteCarUpdatePostfix(')
$sender = $source.Substring($senderStart, $motionStart - $senderStart)
$carConstants = (($source -split "`n") | Where-Object { $_ -match 'private const float WorldRemoteCar' }) -join "`n"
$start = $late.IndexOf('var xy = ')
$end = $late.IndexOf(';', $start)
$interpolation = $late.Substring($start, $end - $start + 1)
# Execute both production position-write regions with engine boundaries stubbed.
$fixture = @'
using System;using System.Collections.Generic;
struct Vector2 { public float x,y; public Vector2(float a,float b){x=a;y=b;} public static Vector2 Lerp(Vector2 a,Vector2 b,float t){return new Vector2(a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t);} public static bool operator ==(Vector2 a,Vector2 b){return a.x==b.x&&a.y==b.y;} public static bool operator !=(Vector2 a,Vector2 b){return !(a==b);} }
static class Time { public static float unscaledTime=1f; }
static class Mathf { public static float Clamp01(float n){return Math.Max(0,Math.Min(1,n));} }
struct Vector3 { public float x,y,z; public Vector3(float a,float b,float c){x=a;y=b;z=c;} }
class Transform { public Vector3 position,eulerAngles; }
class GameObject { public bool activeSelf=true; }
class BroforceObject { public float X=10,Y=20;public int Writes,health=1;public bool IsMine=true;public Transform transform=new Transform();public void SetPosition(Vector3 p){X=p.x;Y=p.y;transform.position=p;Writes++;} }
class RemoteControlExplosiveCar:BroforceObject { }
class DerivedCar:RemoteControlExplosiveCar { }
class Projectile:BroforceObject { }
class Pickupable:BroforceObject { public GameObject gameObject=new GameObject(); }
[Flags] enum WorldFlags { None=0,Removed=1,Dead=2,Destroyed=16,PickupActive=8192 }
class WorldSnapshot { public int Life=1,Health=1,Revision;public float X=30,Y=40,VX,VY,SentAt;public WorldFlags Flags; }
struct WorldRemoteCarSample { public float Time;public Vector2 Position; }
class WorldEntry { public BroforceObject Object;public WorldSnapshot Last;public bool Dirty=true;public Vector2 LerpFrom;public float CheckAt,SentAt,LerpRotation,ReceivedAt,RemoteCarClockOffset,RemoteCarRenderedAt;public double RemoteCarPlaybackTime;public List<WorldRemoteCarSample> RemoteCarMotion; }
enum PID { TargetOthers }
class Fixture {
 const float WorldSendInterval=1f/12f;
__CONSTANTS__
 static int checks;
 static int _worldApplying,_worldSequence,sends,captures;static long _worldEpoch=1;static bool session=true;static WorldEntry registered;
 static bool IsWorldSession(){return session;}
 static WorldEntry RegisterWorldObject(BroforceObject car){if(registered==null)registered=new WorldEntry{Object=car};return registered;}
 static WorldSnapshot CaptureWorldState(WorldEntry e){captures++;return new WorldSnapshot{X=e.Object.X,Y=e.Object.Y,Health=e.Object.health,SentAt=Time.unscaledTime};}
 static bool WorldCriticalChanged(WorldSnapshot a,WorldSnapshot b){return a==null||a.Health!=b.Health;}
 static bool WorldMotionChanged(WorldSnapshot a,WorldSnapshot b){return a==null||a.X!=b.X||a.Y!=b.Y;}
 static void SendWorldStates(WorldSnapshot[] states,PID target,bool reliable){sends++;Check(states.Length==1&&states[0].Revision==_worldSequence,"versioned single-car state");}
 static void Apply(BroforceObject obj,WorldEntry entry,WorldSnapshot state){bool predictedDrop=false;
__FIRST__
var projectile=obj as Projectile;
__LAST__
 }
__MOTION__
__SENDER__
 static Vector2 RenderFrame(WorldEntry entry,WorldSnapshot state,float now){
__INTERPOLATION__
 return xy;
 }
 // Geometry is sampled independently of the monotonic playback clock.
 static Vector2 Render(WorldEntry entry,WorldSnapshot state,float now){return entry.RemoteCarMotion==null?RenderFrame(entry,state,now):SampleWorldRemoteCarPosition(entry,now-WorldRemoteCarBufferDelay);}
 static void Check(bool ok,string why){checks++;if(!ok){Console.WriteLine("FAIL: "+why);throw new Exception(why);}}
 static void Case(BroforceObject obj,WorldSnapshot old,WorldSnapshot next,int writes,bool seed,string why){var e=new WorldEntry{Last=old};Apply(obj,e,next);Check(obj.Writes==writes,why+" writes");Check(e.LerpFrom.x==(seed?30:10)&&e.LerpFrom.y==(seed?40:20),why+" interpolation origin");Check((e.RemoteCarMotion!=null)==(obj.GetType()==typeof(RemoteControlExplosiveCar)&&next.Health>0&&next.Flags==0),why+" buffer eligibility");if(writes>0)Check(obj.X==30&&obj.Y==40,why+" target");else Check(obj.X==10&&obj.Y==20,why+" deferred");}
 static void Send(BroforceObject car,WorldEntry entry,WorldSnapshot state,float now){Time.unscaledTime=now;Apply(car,entry,state);entry.Last=state;entry.ReceivedAt=now;}
 static void Near(float actual,float expected,string why){Check(Math.Abs(actual-expected)<.003f,why+" actual="+actual+" expected="+expected);}
 static void Main(){
 Case(new RemoteControlExplosiveCar(),null,new WorldSnapshot(),2,true,"first packet");
 Case(new RemoteControlExplosiveCar(),new WorldSnapshot(),new WorldSnapshot(),0,false,"same live generation");
 Case(new RemoteControlExplosiveCar(),new WorldSnapshot(),new WorldSnapshot{Life=2},2,false,"new generation");
 foreach(WorldFlags flag in new[]{WorldFlags.Dead,WorldFlags.Destroyed,WorldFlags.Removed})Case(new RemoteControlExplosiveCar(),new WorldSnapshot(),new WorldSnapshot{Flags=flag},2,false,"terminal "+flag);
 Case(new RemoteControlExplosiveCar(),new WorldSnapshot(),new WorldSnapshot{Health=0},2,false,"zero health");
 Case(new RemoteControlExplosiveCar(),new WorldSnapshot(),new WorldSnapshot{Health=-1},2,false,"negative health");
 Case(new BroforceObject(),new WorldSnapshot(),new WorldSnapshot(),2,false,"other object");
 Case(new DerivedCar(),new WorldSnapshot(),new WorldSnapshot(),2,false,"derived car excluded");
 Case(new Projectile(),new WorldSnapshot(),new WorldSnapshot(),0,false,"projectile unchanged");
 Case(new Pickupable(),new WorldSnapshot(),new WorldSnapshot(),0,false,"pickup unchanged");
 var car=new RemoteControlExplosiveCar();var entry=new WorldEntry();
 Send(car,entry,new WorldSnapshot{X=0,Y=0,VX=100,SentAt=100},10);
 Near(Render(entry,entry.Last,10.05f).x,0,"initial buffer hold");
 Send(car,entry,new WorldSnapshot{X=4,Y=0,VX=100,SentAt=100.04f},10.045f);
 Send(car,entry,new WorldSnapshot{X=8,Y=0,VX=100,SentAt=100.08f},10.09f);
 Near(Render(entry,entry.Last,10.06f+WorldRemoteCarBufferDelay).x,6,"shorter buffer continues between received targets");
 var before=Render(entry,entry.Last,10.06f+WorldRemoteCarBufferDelay).x;
 Send(car,entry,new WorldSnapshot{X=12,Y=0,VX=100,SentAt=100.12f},10.24f);
 var receipt=Render(entry,entry.Last,10.07f+WorldRemoteCarBufferDelay).x;Near(receipt-before,1,"new packet preserves sampled trajectory");
 Check(Render(entry,entry.Last,10.071f+WorldRemoteCarBufferDelay).x>receipt,"short next frame cannot rewind");
 Near(entry.ReceivedAt,10.24f,"status clock remains actual receive time");
 Send(car,entry,new WorldSnapshot{X=16,Y=0,VX=100,SentAt=100.16f},10.245f);
 Send(car,entry,new WorldSnapshot{X=20,Y=0,VX=100,SentAt=100.2f},10.26f);
 Send(car,entry,new WorldSnapshot{X=20,Y=0,SentAt=100.24f},10.28f);
 for(int i=1;i<=19;i++)Near(Render(entry,entry.Last,10+WorldRemoteCarBufferDelay+i*.01f).x,i,"uniform source trajectory despite receive jitter "+i);
 Near(Render(entry,entry.Last,10.2f+WorldRemoteCarBufferDelay).x,20,"stop reached at shorter buffered time");
 Near(Render(entry,entry.Last,11).x,20,"long gap holds known endpoint without extrapolation");
 var count=entry.RemoteCarMotion.Count;Send(car,entry,new WorldSnapshot{X=20,Y=0,SentAt=100.24f},10.29f);Check(entry.RemoteCarMotion.Count==count,"same timestamp does not create zero duration segment");
 Send(car,entry,new WorldSnapshot{Life=2,X=80,Y=0,SentAt=101},20);Check(entry.RemoteCarMotion.Count==1,"new life discards previous trajectory");Near(Render(entry,entry.Last,20).x,80,"new life starts at initialized target");
 Send(car,entry,new WorldSnapshot{Life=2,Health=0,X=80,Y=0,SentAt=101.1f},20.1f);Check(entry.RemoteCarMotion==null,"terminal clears buffer");
 entry=new WorldEntry();Send(car,entry,new WorldSnapshot{X=0,Y=0,SentAt=100},10);Send(car,entry,new WorldSnapshot{X=10,Y=0,VX=100,SentAt=101},11.02f);Near(Render(entry,entry.Last,11).x,0,"sparse stationary packets preserve idle hold");Check(Render(entry,entry.Last,10.99f+WorldRemoteCarBufferDelay).x>0,"movement follows idle anchor with shorter wait");
 for(int i=1;i<=20;i++)Send(car,entry,new WorldSnapshot{X=10+i,Y=0,VX=10,SentAt=101+i*.1f},11.02f+i*.1f);Check(entry.RemoteCarMotion.Count==8,"buffer stays bounded");
 entry.Last=null;Send(car,entry,new WorldSnapshot{X=200,Y=0,SentAt=3},30);Check(entry.RemoteCarMotion.Count==1,"new session resets old clock and samples");Near(Render(entry,entry.Last,30).x,200,"new session starts at current target");
 var other=new BroforceObject();var otherEntry=new WorldEntry{Last=new WorldSnapshot(),ReceivedAt=1};var next=new WorldSnapshot();Apply(other,otherEntry,next);Near(Render(otherEntry,next,1).x,10,"other object timing unchanged");
 // Render real frames in order through a 240ms delivery gap and a burst of
 // delayed packets, then verify recovery without holding a received endpoint.
 entry=new WorldEntry();Send(car,entry,new WorldSnapshot{X=0,Y=0,VX=130,SentAt=100},10);
 var packet=1;float shown=0;double playback=entry.RemoteCarPlaybackTime;
 for(int frame=1;frame<=200;frame++){
  var now=10+frame*.01f;
  while(packet<=50){
   var sourceTime=packet*.04f;var delivery=sourceTime>.4f&&sourceTime<=.64f?.66f:sourceTime+.02f;
   if(delivery>frame*.01f+.00001f)break;
   Send(car,entry,new WorldSnapshot{X=Math.Min(sourceTime,1.5f)*130,Y=0,VX=sourceTime<1.5f?130:0,SentAt=100+sourceTime},now);packet++;
  }
  var position=RenderFrame(entry,entry.Last,now).x;
  Check(position>=shown-.00001f&&position<=entry.Last.X+.00001f,"frame stays monotonic and inside received path");
  Check(entry.RemoteCarPlaybackTime>=playback&&(frame>150||entry.RemoteCarPlaybackTime-playback<=.0126),"bounded forward catch-up while moving");
  if(frame>=30&&frame<=150)Check(position-shown>.01f,"late packets slow movement without endpoint wait");
  if(frame==140)Check(now-entry.RemoteCarPlaybackTime<.14,"display delay recovers after burst");
  shown=position;playback=entry.RemoteCarPlaybackTime;
 }
 Near(shown,195,"released car settles at known stop");
 Near(RenderFrame(entry,entry.Last,30).x,195,"outage never extrapolates");
 // A sparse idle interval may be skipped only while displaying its same pose.
 entry=new WorldEntry();Send(car,entry,new WorldSnapshot{X=0,Y=0,SentAt=100},10);
 for(int frame=1;frame<=100;frame++)RenderFrame(entry,entry.Last,10+frame*.01f);
 Send(car,entry,new WorldSnapshot{X=10,Y=0,VX=100,SentAt=101},11.02f);
 Check(RenderFrame(entry,entry.Last,11.02f).x==0,"idle skip does not jump to moving target");
 for(int frame=3;frame<=15;frame++)RenderFrame(entry,entry.Last,11+frame*.01f);
 Check(RenderFrame(entry,entry.Last,11.16f).x>5,"idle backlog does not delay next start");
 Send(car,entry,new WorldSnapshot{Life=2,X=80,Y=0,SentAt=102},12);
 Near(RenderFrame(entry,entry.Last,12).x,80,"new life resets playback clock");
 car=new RemoteControlExplosiveCar();Time.unscaledTime=1;WorldRemoteCarUpdatePostfix(car);Check(sends==1&&captures==1&&!registered.Dirty,"first owner update publishes state");
 car.X++;Time.unscaledTime=1.02f;WorldRemoteCarUpdatePostfix(car);Check(sends==1&&captures==1,"throttle before allocating snapshot");
 Time.unscaledTime=1.034f;WorldRemoteCarUpdatePostfix(car);Check(sends==2,"car publishes independently of 83ms batch");WorldRemoteCarUpdatePostfix(car);Check(sends==2,"same frame does not send twice");
 car.IsMine=false;Time.unscaledTime=2;WorldRemoteCarUpdatePostfix(car);Check(sends==2,"mirror never publishes");car.IsMine=true;
 car.health=0;WorldRemoteCarUpdatePostfix(car);Check(sends==2,"terminal remains on lifecycle path");car.health=1;
 _worldEpoch=0;WorldRemoteCarUpdatePostfix(car);Check(sends==2,"no epoch no car publication");_worldEpoch=1;
 _worldApplying=1;WorldRemoteCarUpdatePostfix(car);Check(sends==2,"replay cannot publish");_worldApplying=0;
 session=false;WorldRemoteCarUpdatePostfix(car);Check(sends==2,"outside world session unchanged");session=true;
 WorldRemoteCarUpdatePostfix(new DerivedCar());Check(sends==2,"derived car excluded from dedicated cadence");
 Time.unscaledTime=1.9f;WorldRemoteCarUpdatePostfix(car);Check(sends==2,"stationary car stays sparse");Time.unscaledTime=1.91f;WorldRemoteCarUpdatePostfix(car);Check(captures==3,"stationary checks also stay throttled");Time.unscaledTime=2.035f;WorldRemoteCarUpdatePostfix(car);Check(sends==3,"stationary heartbeat preserved");
 Console.WriteLine("PASS: "+checks+" remote car production position-region checks");
 }
}
'@
$fixture = $fixture.Replace('__FIRST__', $first).Replace('__LAST__', $last).Replace('__INTERPOLATION__', $interpolation).Replace('__MOTION__', $motion).Replace('__SENDER__', $sender).Replace('__CONSTANTS__', $carConstants)
$temporaryPath = Join-Path $PSScriptRoot ('remote-car-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporaryPath | Out-Null
try {
    $fixturePath = Join-Path $temporaryPath 'Fixture.cs'
    $outputPath = Join-Path $temporaryPath 'Fixture.exe'
    [IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    & (Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe') /nologo /warn:0 /target:exe "/out:$outputPath" $fixturePath
    if ($LASTEXITCODE -ne 0) { throw 'Remote car fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Remote car position regression failed.' }
}
finally { Remove-Item -LiteralPath $temporaryPath -Recurse -Force }
