$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$options = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $project 'src\EnemyOptions.cs')
$enum = [regex]::Match($options, 'public enum EnemyId\s*\{[^}]+\}').Value
if (-not $enum) { throw 'EnemyId declaration not found' }
$comparer = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $project 'src\EnemyIdComparer.cs')
$fixture = @'
namespace EnemyAIEnhancement {
 public static class ComparerTests {
  public static string Run() {
   var values=new System.Collections.Generic.List<EnemyId>((EnemyId[])System.Enum.GetValues(typeof(EnemyId)));
   values.Add((EnemyId)(-1)); values.Add((EnemyId)int.MinValue); values.Add((EnemyId)int.MaxValue);
   var expected=System.Collections.Generic.EqualityComparer<EnemyId>.Default;
   var actual=EnemyIdComparer.Instance;
   var dict=new System.Collections.Generic.Dictionary<EnemyId,int>(actual);
   for(int i=0;i<values.Count;i++) {
    var x=values[i];
    if(expected.GetHashCode(x)!=actual.GetHashCode(x))throw new System.Exception("hash "+x);
    foreach(var y in values)if(expected.Equals(x,y)!=actual.Equals(x,y))throw new System.Exception("equality");
    dict.Add(x,i);
   }
   for(int i=values.Count-1;i>=0;i--) {
    int found;
    if(!dict.TryGetValue(values[i],out found)||found!=i)throw new System.Exception("lookup");
    dict.Remove(values[i]); dict.Add(values[i],i+1);
    if(dict[values[i]]!=i+1)throw new System.Exception("reinsertion");
   }
   return "PASS: "+values.Count+" enemy IDs including unknown signed values, hash/equality equivalence, dictionary lookup/removal/reinsertion";
  }
 }
}
'@
Add-Type -TypeDefinition ($comparer + "`nnamespace EnemyAIEnhancement { " + $enum + " }`n" + $fixture)
[EnemyAIEnhancement.ComparerTests]::Run()
