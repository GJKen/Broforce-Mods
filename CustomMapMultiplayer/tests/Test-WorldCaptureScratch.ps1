param()
$ErrorActionPreference = 'Stop'
$sourceRoot = Join-Path (Split-Path -Parent $PSScriptRoot) 'src'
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

$world = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $sourceRoot 'HarmonyDiagnostics.WorldState.cs')
$doodads = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $sourceRoot 'HarmonyDiagnostics.WorldDoodads.cs')
$snapshot = Read-Declaration $world 'private sealed class WorldSnapshot'
$flags = Read-Declaration $world 'private enum WorldFlags'
$reset = Read-Declaration $snapshot 'internal void Reset()'
$fields = @()
foreach ($line in ($snapshot -split "`r?`n")) {
    if ($line -match '^\s*internal\s+[\w\[\]]+\s+(.+);') {
        foreach ($entry in $Matches[1].Split(',')) {
            if ($entry.Trim() -match '^([A-Za-z_]\w*)') { $fields += $Matches[1] }
        }
    }
}
if ($fields.Count -eq 0) { throw 'No current snapshot fields found' }
foreach ($field in $fields) {
    if ($reset -notmatch ('\b' + [regex]::Escape($field) + '\s*=')) { throw "Reset does not assign snapshot field $field" }
}
if ($reset -notmatch 'Inseminator\s*=\s*NID\.NoID' -or $reset -notmatch 'StatusMaterial\s*=\s*""') {
    throw 'Reset does not preserve the non-default snapshot field defaults'
}
$defaultCapture = Read-Declaration $world 'private static WorldSnapshot CaptureWorldState(WorldEntry entry)'
$reuseCapture = Read-Declaration $world 'private static WorldSnapshot CaptureWorldState(WorldEntry entry, WorldSnapshot state)'
if ($defaultCapture -notmatch 'CaptureWorldState\(entry, null\)' -or $reuseCapture -notmatch 'state\.Reset\(\)') {
    throw 'Capture overloads do not separate fresh and reset reuse'
}
$scan = Read-Declaration $world 'private static void UpdateWorldStateSynchronization()'
$detach = $scan.IndexOf('_worldCaptureScratch = null;', [StringComparison]::Ordinal)
$capture = $scan.IndexOf('CaptureWorldState(entry, state)', $detach, [StringComparison]::Ordinal)
$publish = $scan.IndexOf('entry.Last = state;', $capture, [StringComparison]::Ordinal)
$returnScratch = $scan.IndexOf('else _worldCaptureScratch = state;', $capture, [StringComparison]::Ordinal)
if ($detach -lt 0 -or $capture -lt $detach -or $publish -lt $capture -or $returnScratch -lt $publish) {
    throw 'Scan does not detach before capture and return only rejected unpublished snapshots'
}
$children = Read-Declaration $doodads 'private static void CaptureWorldDoodadState('
if ($children -notmatch 'new byte\[children\.Length\]') { throw 'Doodad child state is not independently allocated' }
$cleanup = Read-Declaration $world 'private static void ClearEntityFinalStateSynchronizationState()'
if ($cleanup -notmatch '_worldCaptureScratch\s*=\s*null') { throw 'World cleanup retains the capture scratch' }

$fixture = @'
using System;
using System.Reflection;
struct NID { public int Value; public NID(int value){Value=value;} public static NID NoID=new NID(-1); }
struct Vector2 { public float x,y; }
struct Vector3 { public float x,y,z; }
enum DamageType { None, Fire }
class SnapshotFixture {
__FLAGS__
__SNAPSHOT__
 public static int Run() {
  Type t=typeof(SnapshotFixture).GetNestedType("WorldSnapshot",BindingFlags.NonPublic);
  object reused=Activator.CreateInstance(t,true), fresh=Activator.CreateInstance(t,true);
  FieldInfo[] fields=t.GetFields(BindingFlags.Instance|BindingFlags.NonPublic);
  foreach(FieldInfo field in fields) {
   Type ft=field.FieldType; object value;
   if(ft==typeof(string)) value="stale";
   else if(ft==typeof(byte[])) value=new byte[]{1,2,3};
   else if(ft==typeof(NID)) value=new NID(99);
   else if(ft==typeof(Vector2)) value=new Vector2{x=11,y=12};
   else if(ft==typeof(Vector3)) value=new Vector3{x=11,y=12,z=13};
   else if(ft==typeof(bool)) value=true;
   else if(ft.IsEnum) value=Enum.ToObject(ft,3);
   else value=Convert.ChangeType(17,ft);
   field.SetValue(reused,value);
  }
  t.GetMethod("Reset",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(reused,null);
  foreach(FieldInfo field in fields) {
   object a=field.GetValue(reused), b=field.GetValue(fresh);
   if(a is byte[] || b is byte[]) {
    byte[] aa=a as byte[], bb=b as byte[];
    if(aa==null || bb==null || aa.Length!=bb.Length) throw new Exception("reset array "+field.Name);
    for(int i=0;i<aa.Length;i++) if(aa[i]!=bb[i]) throw new Exception("reset array contents "+field.Name);
   } else if(!Object.Equals(a,b)) throw new Exception("reset default "+field.Name);
  }
  return fields.Length;
 }
}
'@
$fixture = $fixture.Replace('__FLAGS__', $flags).Replace('__SNAPSHOT__', $snapshot)
$fixtureType = Add-Type -TypeDefinition $fixture -IgnoreWarnings -WarningAction SilentlyContinue -PassThru |
    Where-Object { $_.Name -eq 'SnapshotFixture' }
if ($null -eq $fixtureType) { throw 'Unable to compile the current snapshot fixture' }
$fieldCount = $fixtureType.GetMethod('Run').Invoke($null, @())
Write-Output "PASS: current schema Reset restored $fieldCount fields; scratch detach/publication, child-array allocation, and cleanup source checks passed."
