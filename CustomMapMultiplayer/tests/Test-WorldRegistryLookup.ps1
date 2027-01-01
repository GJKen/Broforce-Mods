param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
[xml]$props = Get-Content -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'LocalBroforcePath.props')
$harmonyPath = Join-Path $props.Project.PropertyGroup.UnityModManagerPath '0Harmony.dll'
$fixture = @'
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
public struct NID {
 public static int BoxedEquals;
 public int Value;
 public NID(int value) { Value=value; }
 public static bool operator ==(NID a,NID b) { return a.Value==b.Value; }
 public static bool operator !=(NID a,NID b) { return !(a==b); }
 public override bool Equals(object other) { BoxedEquals++;return other is NID && this==(NID)other; }
 public override int GetHashCode() { return Value & 3; }
}
public static class Registry {
 public static List<NID> Removed=new List<NID>();
 public static List<NID> DestroyedMapObjects { get { return Removed; } }
 public static Dictionary<NID,object> Components=new Dictionary<NID,object>();
 [MethodImpl(MethodImplOptions.NoInlining)] public static object GetObject(NID id) {
  if(Removed.Contains(id))return null;
  object value;return Components.TryGetValue(id,out value)?value:null;
 }
}
namespace CustomMapMultiplayer {
 internal static partial class HarmonyDiagnostics {
  private static bool session=true;
  private static bool IsWorldSession() { return session; }
  private static MethodInfo GetPatchMethod(string name) { return typeof(HarmonyDiagnostics).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static); }
  private static int checks;
  private static void Check(bool ok,string why) { checks++;if(!ok)throw new Exception(why); }
  private static void MatchesNative(string why) {
   for(int i=0;i<8;i++) {
    var id=new NID(i);object value;
    var expected=Registry.Removed.Contains(id)?null:Registry.Components.TryGetValue(id,out value)?value:null;
    Check(object.ReferenceEquals(Registry.GetObject(id),expected),why+" id="+i);
   }
  }
  public static void Main() {
   var typed=new WorldIdComparer();
   var dictionary=new Dictionary<NID,int>(typed);
   var ids=new HashSet<NID>(typed);
   int collectionBoxes=NID.BoxedEquals;
   for(int i=-16;i<16;i++){dictionary.Add(new NID(i),i);ids.Add(new NID(i));}
   for(int i=-16;i<16;i++){
    int found;Check(dictionary.TryGetValue(new NID(i),out found)&&found==i,"typed dictionary collision lookup");
    Check(ids.Contains(new NID(i)),"typed set collision lookup");
    dictionary.Remove(new NID(i));dictionary.Add(new NID(i),i+1);
    Check(dictionary[new NID(i)]==i+1,"typed dictionary remove and reinsert");
   }
   Check(NID.BoxedEquals==collectionBoxes,"typed collections avoid boxed Equals even with hash collisions");
   var harmony=new Harmony("cmm.registry-lookup.regression");
   harmony.Patch(typeof(Registry).GetMethod("GetObject"),null,null,new HarmonyMethod(GetPatchMethod("WorldRegistryLookupTranspiler")),null);
   try {
    for(int i=1;i<7;i++)Registry.Components.Add(new NID(i),new object());
    MatchesNative("empty list and absent ID");
    Registry.Removed.Add(new NID(1));Registry.Removed.Add(new NID(3));MatchesNative("appended removals override live registry objects");
    Registry.Removed.Remove(new NID(1));Registry.Removed.Add(new NID(2));MatchesNative("remove/add preserves count");
    Registry.Removed[0]=new NID(4);MatchesNative("index replacement preserves count");
    Registry.Removed.Add(new NID(4));MatchesNative("duplicate removals");
    Registry.Removed.Remove(new NID(4));MatchesNative("one duplicate remains");
    Registry.Removed.Clear();MatchesNative("clear restores registry lookup");
    Registry.Removed=new List<NID>{new NID(5)};MatchesNative("replacement list");
    session=false;Registry.Removed[0]=new NID(6);MatchesNative("outside world session uses native semantics");
    session=true;MatchesNative("reentering world session refreshes index");
    ClearWorldRegistryLookup();MatchesNative("lifecycle reset rebuilds index");
    Registry.Components.Remove(new NID(1));MatchesNative("component removal is not cached");
    Registry.Components[new NID(2)]=new object();MatchesNative("component replacement is not cached");
    Registry.Removed.Clear();for(int i=100;i<5100;i++)Registry.Removed.Add(new NID(i));MatchesNative("large accumulated removal list");
    Check(Registry.GetObject(new NID(3000))==null,"removed absent object remains absent");
    Registry.Removed.Clear();RecordWorldDestroyedId(new NID(2));MatchesNative("indexed retirement append");
    int boxedBefore=NID.BoxedEquals;
    Check(Registry.GetObject(new NID(2))==null,"indexed tombstone still takes precedence over a live component");
    Check(NID.BoxedEquals==boxedBefore,"indexed tombstone comparison avoids boxed Equals");
    RecordWorldDestroyedId(new NID(2));Check(Registry.Removed.Count==1,"duplicate retirement is not appended");
    Registry.Removed.Add(new NID(3));RecordWorldDestroyedId(new NID(4));MatchesNative("external append before retirement");
    Registry.Removed.Remove(new NID(3));RecordWorldDestroyedId(new NID(5));MatchesNative("external removal before retirement");
    session=false;Registry.Removed.Clear();RecordWorldDestroyedId(new NID(6));MatchesNative("retirement outside world session");
    session=true;MatchesNative("retirement followed by reentry");
   } finally { harmony.UnpatchAll(harmony.Id); }
   Console.WriteLine("PASS: "+checks+" world registry lookup Harmony/IL checks");
  }
 }
}
'@
$temporaryPath = Join-Path $PSScriptRoot ('world-registry-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporaryPath | Out-Null
try {
    $fixturePath = Join-Path $temporaryPath 'Fixture.cs'
    $outputPath = Join-Path $temporaryPath 'Fixture.exe'
    [IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    Copy-Item -LiteralPath $harmonyPath -Destination (Join-Path $temporaryPath '0Harmony.dll')
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /target:exe "/reference:$harmonyPath" "/out:$outputPath" $fixturePath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorldRegistry.cs')
    if ($LASTEXITCODE -ne 0) { throw 'World registry fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'World registry regression failed.' }
}
finally {
    Remove-Item -LiteralPath $temporaryPath -Recurse -Force
}
