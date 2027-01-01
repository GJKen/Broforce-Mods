param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$statusSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src/HarmonyDiagnostics.WorldPersistentStatus.cs')
$worldSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src/HarmonyDiagnostics.WorldState.cs')
$start = $statusSource.IndexOf('private static float ApplyWorldDanceAndStun(')
if ($start -lt 0) { throw 'Production dance presentation method missing.' }
$end = $statusSource.IndexOf('private static void ApplyWorldPersistentStatus(', $start)
if ($end -le $start) { throw 'Production dance presentation method boundary missing.' }
$method = $statusSource.Substring($start, $end - $start)
$interval = [regex]::Match($worldSource, 'private const float WorldSendInterval = [^;]+;').Value
$fixture = @'
using System;
using System.Reflection;
static class Mathf { public static float Max(float a,float b){return Math.Max(a,b);} public static float Min(float a,float b){return Math.Min(a,b);} }
static class Time { public static float timeScale=1f; }
class TestVanDammeAnim { public float stunTime=0f,dancingTime=0f; }
class WorldSnapshot { public float StunTime,DancingTime; }
public static class DancePresentationFixture {
 static FieldInfo WorldStun=typeof(TestVanDammeAnim).GetField("stunTime"),WorldDancing=typeof(TestVanDammeAnim).GetField("dancingTime");
 static int checks;
 __INTERVAL__
 __METHOD__
 static void Check(bool ok,string name){checks++;if(!ok)throw new Exception(name);}
 static bool Near(float a,float b){return Math.Abs(a-b)<.00001f;}
 public static void Run(){
  var u=new TestVanDammeAnim();var s=new WorldSnapshot{DancingTime=.0508969948f,StunTime=.0508969948f};
  ApplyWorldDanceAndStun(u,s,.05432129f);
  Check(u.dancingTime>0&&Near(u.dancingTime,u.stunTime),"captured short snapshot must not expire during an ongoing renewal");
  s.DancingTime=s.StunTime=.1834338f;ApplyWorldDanceAndStun(u,s,.184417725f);
  Check(u.dancingTime>0&&Near(u.dancingTime,u.stunTime),"captured batch-gap snapshot retains paired presentation");
  s.DancingTime=s.StunTime=.2f;ApplyWorldDanceAndStun(u,s,.12f);
  Check(u.dancingTime>0,"normal 12Hz renewal remains active");
  ApplyWorldDanceAndStun(u,s,.24f);Check(u.dancingTime>0,"one delayed update does not interrupt a short renewal");
  ApplyWorldDanceAndStun(u,s,.5f);Check(u.dancingTime==0&&u.stunTime==0,"lost renewals expire within the finite presentation buffer");
  s.DancingTime=s.StunTime=0;ApplyWorldDanceAndStun(u,s,0);Check(u.dancingTime==0&&u.stunTime==0,"explicit authoritative stop clears immediately");
  s.StunTime=1.25f;ApplyWorldDanceAndStun(u,s,.25f);Check(Near(u.stunTime,1f)&&u.dancingTime==0,"independent stun keeps authoritative elapsed time");
  s.DancingTime=.2f;ApplyWorldDanceAndStun(u,s,.25f);Check(Near(u.stunTime,1f),"long independent stun is not extended by dance buffering");
  s.StunTime=.05f;ApplyWorldDanceAndStun(u,s,.18f);Check(u.stunTime>0&&u.stunTime<u.dancingTime,"shorter stun retains its own remaining portion");
  s.DancingTime=0;s.StunTime=.1f;ApplyWorldDanceAndStun(u,s,.2f);Check(u.stunTime==0,"expired independent stun stays expired");
  s.DancingTime=s.StunTime=.2f;ApplyWorldDanceAndStun(u,s,.1f);var held=u.dancingTime;ApplyWorldDanceAndStun(u,s,.1f);Check(Near(held,u.dancingTime),"reapplying the same paused clock does not renew its deadline");
  ApplyWorldDanceAndStun(u,s,s.DancingTime+WorldSendInterval*2f+.001f);Check(u.dancingTime==0&&u.stunTime==0,"stale positive snapshot cannot hold dance indefinitely");
  Time.timeScale=2f;ApplyWorldDanceAndStun(u,s,.5f);Check(u.dancingTime>0,"double speed scales the two-unscaled-tick buffer into timer time");
  ApplyWorldDanceAndStun(u,s,.6f);Check(u.dancingTime==0&&u.stunTime==0,"double speed still expires stale positive state");
  Time.timeScale=.5f;ApplyWorldDanceAndStun(u,s,.3f);Check(u.dancingTime==0&&u.stunTime==0,"slow speed does not double the physical buffer");
  Time.timeScale=0f;ApplyWorldDanceAndStun(u,s,0f);Check(Near(u.dancingTime,.2f)&&Near(u.stunTime,.2f),"paused timer state remains stable");
  Console.WriteLine("PASS: "+checks+" world dance presentation checks");
 }
}
'@
Add-Type -TypeDefinition ($fixture.Replace('__METHOD__', $method).Replace('__INTERVAL__', $interval))
[DancePresentationFixture]::Run()
