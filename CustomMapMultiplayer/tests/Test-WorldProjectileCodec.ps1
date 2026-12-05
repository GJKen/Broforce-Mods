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
    Read-Declaration $status 'private static void WriteWorldPersistentStatus('
    Read-Declaration $status 'private static void ReadWorldPersistentStatus('
) -join [Environment]::NewLine
$fixture = @'
using System;
using System.IO;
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
  Console.WriteLine("PASS: 5 production projectile/parachute state codec checks");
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
