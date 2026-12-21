param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$worldSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldState.cs')
$actorSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldActors.cs')
$crSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldCR666.cs')
[xml]$props = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'LocalBroforcePath.props')
$harmonyPath = Join-Path $props.Project.PropertyGroup.UnityModManagerPath '0Harmony.dll'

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
    Read-Declaration $worldSource 'private static bool WorldBlindChanged('
    Read-Declaration $worldSource 'private static bool WorldScaredChanged('
    Read-Declaration $actorSource 'private static IEnumerable<CodeInstruction> WorldBlindCountdownTranspiler('
    Read-Declaration $actorSource 'private static void SetWorldBlindCountdown('
    Read-Declaration $actorSource 'private static void ApplyWorldBlind('
    Read-Declaration $actorSource 'private static IEnumerable<CodeInstruction> WorldScaredCountdownTranspiler('
    Read-Declaration $actorSource 'private static void SetWorldScaredCountdown('
    Read-Declaration $actorSource 'private static void ApplyWorldScared('
    Read-Declaration $crSource 'private static bool WorldCR666UpdatePrefix('
    Read-Declaration $crSource 'private static void WorldCR666UpdatePostfix('
) -join "`r`n"

$fixture = @'
using System;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using System.Reflection.Emit;
static class Time { public static float deltaTime; }
static class Mathf { public static float Max(float a,float b){return Math.Max(a,b);} public static float Abs(float a){return Math.Abs(a);} }
struct NID {
 public int value; public NID(int v){value=v;}
 public override bool Equals(object o){return o is NID&&((NID)o).value==value;}
 public override int GetHashCode(){return value;}
}
class Unit { public float t; public int health=1; public int NidValue; public NID Nid {get{return new NID(NidValue);}} public bool replica=true,world=true; }
class Mook:Unit {
 public float blindTime,scaredTime; public bool cancelInAnimation;
 [MethodImpl(MethodImplOptions.NoInlining)] public void NativeUpdate(){
  t=Time.deltaTime;
  if(health>0&&blindTime>0f)blindTime-=t;
  if(cancelInAnimation)scaredTime=0f;
  if(health>0&&scaredTime>0f)scaredTime-=t;
 }
}
class DolphLundrenSoldier:Mook {}
public static class MookTimerFixture {
 class WorldSnapshot { public float BlindTime,ScaredTime; public double BlindClock,ScaredClock; public bool BlindClockReady,ScaredClockReady; }
 class WorldEntry { public double CRUpdateClock,CRDownClock,BlindClock,ScaredClock; }
 static readonly Dictionary<NID,WorldEntry> WorldEntries=new Dictionary<NID,WorldEntry>();
 static readonly FieldInfo WorldScaredTime=AccessTools.Field(typeof(Mook),"scaredTime");
 static readonly FieldInfo WorldCRStep=AccessTools.Field(typeof(Unit),"t");
 static long _worldEpoch=1; static bool session=true; static int checks;
 static bool IsWorldSession(){return session;}
 static bool IsWorldObject(Unit u){return u.world;}
 static bool IsWorldReplica(Unit u){return _worldEpoch!=0&&session&&u.world&&u.replica;}
 static WorldEntry RegisterWorldObject(Unit u){WorldEntry e;if(!WorldEntries.TryGetValue(u.Nid,out e)){e=new WorldEntry();WorldEntries.Add(u.Nid,e);}return e;}
 static MethodInfo GetPatchMethod(string name){return typeof(MookTimerFixture).GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic);}
 [MethodImpl(MethodImplOptions.NoInlining)] static void WorldBaseCR666Update(Mook instance){throw new NotSupportedException();}
 __PRODUCTION__
 static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 static void Main(){try{
  var harmony=new Harmony("cmm.mook-timer.regression");var update=typeof(Mook).GetMethod("NativeUpdate");
  harmony.Patch(update,null,null,new HarmonyMethod(GetPatchMethod("WorldBlindCountdownTranspiler")),null);
  harmony.Patch(update,null,null,new HarmonyMethod(GetPatchMethod("WorldScaredCountdownTranspiler")),null);
  Harmony.ReversePatch(update,new HarmonyMethod(GetPatchMethod("WorldBaseCR666Update")),GetPatchMethod("WorldScaredCountdownTranspiler"));
  var ordinary=new Mook{NidValue=1,replica=false,blindTime=1f,scaredTime=1f,t=.01f};var normalEntry=RegisterWorldObject(ordinary);
  Time.deltaTime=.01f;ordinary.NativeUpdate();
  Check(Math.Abs(normalEntry.BlindClock-.01)<.0001&&Math.Abs(normalEntry.ScaredClock-.01)<.0001,"normal Mook update instruments both native countdowns once");
  var normal= new WorldSnapshot{BlindTime=1f,ScaredTime=1f,BlindClockReady=true,ScaredClockReady=true};
  var elapsed=new WorldSnapshot{BlindTime=.99f,ScaredTime=.99f,BlindClock=.01,ScaredClock=.01,BlindClockReady=true,ScaredClockReady=true};
  Check(!WorldBlindChanged(normal,elapsed)&&!WorldScaredChanged(normal,elapsed),"native countdown does not request a redundant reliable or motion snapshot");
  elapsed.BlindTime=.8f;Check(WorldBlindChanged(normal,elapsed),"blind shortening remains a correction");
  elapsed.ScaredTime=.8f;Check(WorldScaredChanged(normal,elapsed),"scared shortening remains a correction");
  elapsed.BlindTime=0;elapsed.ScaredTime=0;Check(WorldBlindChanged(normal,elapsed)&&WorldScaredChanged(normal,elapsed),"both timer expiries remain reliable transitions");
  var cr=new DolphLundrenSoldier{NidValue=2,blindTime=1f,scaredTime=1f,t=.01f,replica=true};var crEntry=RegisterWorldObject(cr);
  Time.deltaTime=.02f;WorldEntry state;
  Check(!WorldCR666UpdatePrefix(cr,cr.t,out state),"GR666 replica uses the guarded base-update path");
  Check(Math.Abs(cr.blindTime-.98f)<.0001&&Math.Abs(cr.scaredTime-.98f)<.0001,"GR666 reverse base update advances both native statuses");
  Check(Math.Abs(crEntry.BlindClock-.02)<.0001&&Math.Abs(crEntry.ScaredClock-.02)<.0001,"GR666 reverse path accounts blind wrapper and fear transpiler exactly once");
  WorldCR666UpdatePostfix(cr,cr.t,state);
  var pausedBlind=crEntry.BlindClock;var pausedScared=crEntry.ScaredClock;
  Time.deltaTime=0f;WorldCR666UpdatePrefix(cr,cr.t,out state);
  Check(crEntry.BlindClock==pausedBlind&&crEntry.ScaredClock==pausedScared,"zero native step consumes neither timer");
  cr.cancelInAnimation=true;cr.scaredTime=.7f;var beforeScared=crEntry.ScaredClock;Time.deltaTime=.01f;WorldCR666UpdatePrefix(cr,cr.t,out state);
  Check(cr.scaredTime==0f&&crEntry.ScaredClock==beforeScared,"GR666 animation cancellation is not counted as native fear countdown");
  cr.cancelInAnimation=false;cr.health=0;cr.scaredTime=.7f;beforeScared=crEntry.ScaredClock;WorldCR666UpdatePrefix(cr,cr.t,out state);
  Check(cr.scaredTime==.7f&&crEntry.ScaredClock==beforeScared,"dead replica does not locally consume fear time");cr.health=1;
  var projected=new WorldSnapshot{BlindTime=1f,ScaredTime=1f};cr.t=.01f;Time.deltaTime=.02f;
  ApplyWorldBlind(cr,projected,.1f);ApplyWorldScared(cr,projected,.1f);
  Check(Math.Abs(cr.blindTime-.95f)<.0001&&Math.Abs(cr.scaredTime-.95f)<.0001,"first receive applies age once in native-step units");
  WorldCR666UpdatePrefix(cr,cr.t,out state);ApplyWorldBlind(cr,projected,100f);ApplyWorldScared(cr,projected,100f);
  Check(Math.Abs(cr.blindTime-.93f)<.0001&&Math.Abs(cr.scaredTime-.93f)<.0001,"later projection follows actual local steps, not repeated wall age");
  harmony.UnpatchAll(harmony.Id);
  Console.WriteLine("PASS: "+checks+" production Mook timer and GR666 reverse-update checks");
  }catch(Exception e){Console.WriteLine("FAIL: "+e.GetType().FullName+" "+e.Message);Environment.ExitCode=1;}
 }
}
'@

if (-not $worldSource.Contains('"WorldBlindCountdownTranspiler"') -or
    -not $worldSource.Contains('"WorldScaredCountdownTranspiler"') -or
    -not $worldSource.Contains('Harmony.ReversePatch(mookUpdate')) {
    throw 'Normal and GR666 reverse Mook.Update timer hooks are not both installed.'
}

$temporaryPath = Join-Path $PSScriptRoot ('world-mook-timers-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporaryPath | Out-Null
try {
    $fixturePath = Join-Path $temporaryPath 'Fixture.cs'
    $outputPath = Join-Path $temporaryPath 'Fixture.exe'
    [IO.File]::WriteAllText($fixturePath, $fixture.Replace('__PRODUCTION__', $declarations), (New-Object Text.UTF8Encoding($false)))
    Copy-Item -LiteralPath $harmonyPath -Destination (Join-Path $temporaryPath '0Harmony.dll')
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /nowarn:0649 /target:exe "/reference:$harmonyPath" "/out:$outputPath" $fixturePath
    if ($LASTEXITCODE -ne 0) { throw 'Mook timer fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Mook timer regression failed.' }
}
finally {
    Remove-Item -LiteralPath $temporaryPath -Recurse -Force
}
