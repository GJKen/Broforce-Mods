$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$options = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $project 'src\EnemyOptions.cs')
$settings = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $project 'src\EnemySettings.cs')
function Get-MethodBody([string]$source, [string]$signature) {
    $start = $source.IndexOf($signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing method: $signature" }
    $brace = $source.IndexOf('{', $start)
    $depth = 1
    $end = $brace + 1
    while ($depth -gt 0) {
        if ($source[$end] -eq '{') { $depth++ }
        if ($source[$end] -eq '}') { $depth-- }
        $end++
    }
    return $source.Substring($start, $end - $start)
}
$declarations = [regex]::Match($options, '\[Flags\]\s*public enum Enhancement\s*\{[^}]+\}').Value +
    [regex]::Match($options, 'public enum EnemyId\s*\{[^}]+\}').Value
$active = Get-MethodBody $settings 'private Enhancement ActiveFeatures('
$value = Get-MethodBody $settings 'internal float Value(EnemyId id, Enhancement feature)'
$name = Get-MethodBody $options 'private static string VariantName('
$forget = Get-MethodBody $options 'internal static void Forget('
$fixture = @'
using System;
using System.Collections.Generic;
namespace EnemyAIEnhancement {
DECLARATIONS
public class NetworkObject { }
public class Unit : NetworkObject {
 public int Reads; public string Text;
 public string name { get { Reads++; return Text; } }
}
public class EnhancementValue { public Enhancement Feature; public float Value; }
public class EnemyOptions { public Enhancement Disabled; public List<EnhancementValue> Values = new List<EnhancementValue>(); }
public class EnemyDefinition { public Enhancement Features; }
public static class EnemyTuning {
 public static bool Supports(EnemyId id, Enhancement feature) { return (feature & (Enhancement.Memory | Enhancement.MovementSpeed)) != 0; }
 public static float Default(EnemyId id, Enhancement feature) { return 17f; }
}
public static class EnemyCatalogue {
 public static Dictionary<EnemyId,EnemyDefinition> ById = new Dictionary<EnemyId,EnemyDefinition>();
 private static readonly Dictionary<Unit,string> variantNames = new Dictionary<Unit,string>();
NAME
FORGET
 public static void TestNames() {
  var a=new Unit {Text="ZMookStrong(Clone)"}; var b=new Unit {Text="Scientist(Clone) [local]"};
  for(int i=0;i<100;i++) if(VariantName(a)!=a.Text || VariantName(b)!=b.Text) throw new Exception("name identity");
  if(a.Reads!=1 || b.Reads!=1) throw new Exception("repeated native name read");
  Forget(a); a.Text="Treasure(Clone)";
  if(VariantName(a)!=a.Text || a.Reads!=2 || b.Reads!=1) throw new Exception("cache eviction");
  Forget(null); Forget(new NetworkObject()); variantNames.Clear();
 }
}
public class Settings {
 public Dictionary<EnemyId,EnemyOptions> enemyIndex = new Dictionary<EnemyId,EnemyOptions>();
 private void InitializeEnemies() { throw new Exception("unexpected initialization"); }
ACTIVE
VALUE
 public static string Run() {
  var s=new Settings(); int checks=0;
  var features=new[]{Enhancement.Memory,Enhancement.Attack,Enhancement.MovementSpeed,Enhancement.None,(Enhancement)(-1)};
  foreach(EnemyId id in Enum.GetValues(typeof(EnemyId))) {
   var o=new EnemyOptions(); s.enemyIndex[id]=o;
   EnemyCatalogue.ById[id]=new EnemyDefinition {Features=(Enhancement)(-1)};
   foreach(float amount in new[]{-1f,0f,0.5f,float.NaN,float.PositiveInfinity}) {
    o.Values.Clear(); o.Values.Add(new EnhancementValue {Feature=Enhancement.Memory,Value=amount});
    o.Values.Add(new EnhancementValue {Feature=Enhancement.Memory,Value=3f});
    o.Values.Add(new EnhancementValue {Feature=Enhancement.Attack,Value=0f});
    foreach(var mask in features) foreach(var disabled in features) {
     o.Disabled=disabled; var expected=(Enhancement)(-1)&~disabled&mask;
     foreach(var v in o.Values) if(v.Value<=0f && (expected&v.Feature)!=0 && EnemyTuning.Supports(id,v.Feature)) expected&=~v.Feature;
     if(s.ActiveFeatures(id,mask)!=expected) throw new Exception("feature mask");
     float actual=s.Value(id,Enhancement.Memory);
     if(!(float.IsNaN(amount)&&float.IsNaN(actual)) && amount!=actual) throw new Exception("first matching value");
     if(s.Value(id,Enhancement.MovementSpeed)!=17f) throw new Exception("default");
     checks++;
    }
   }
  }
  if(s.ActiveFeatures((EnemyId)int.MaxValue,(Enhancement)(-1))!=Enhancement.None) throw new Exception("unknown enemy");
  EnemyCatalogue.TestNames(); return checks+" lookup cases and name-cache lifecycle passed";
 }
}
}
'@
$fixture = $fixture.Replace('DECLARATIONS', $declarations).Replace('ACTIVE', $active).Replace('VALUE', $value).Replace('NAME', $name).Replace('FORGET', $forget)
Add-Type -TypeDefinition $fixture -Language CSharp
[EnemyAIEnhancement.Settings]::Run()
