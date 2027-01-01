$ErrorActionPreference = 'Stop'
[xml]$paths = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot '..\..\CustomMapMultiplayer\LocalBroforcePath.props')
$harmony = Join-Path $paths.Project.PropertyGroup.UnityModManagerPath '0Harmony.dll'
[Reflection.Assembly]::LoadFrom($harmony) | Out-Null
$source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot '..\src\InputBits.cs')
$fixture = @'
public class TestVanDammeAnim {
 public bool up,down,left,right,fire,buttonJump,highFive,special,dashing,holdingHighFive,releasingHighFive;
 public static int Reads, Writes;
 public short InputBits {
  get {
   Reads++;
   var bits=new System.Collections.BitArray(new bool[]{up,down,left,right,fire,buttonJump,highFive,special,dashing,holdingHighFive,releasingHighFive});
   var result=new int[1]; bits.CopyTo(result,0); return (short)result[0];
  }
  set {
   Writes++;
   var bits=new System.Collections.BitArray(new int[]{value});
   var b=new bool[bits.Length]; bits.CopyTo(b,0);
   up=b[0]; down=b[1]; left=b[2]; right=b[3]; fire=b[4]; buttonJump=b[5]; highFive=b[6];
   special=b[7]; dashing=b[8]; holdingHighFive=b[9]; releasingHighFive=b[10];
  }
 }
}
namespace PerformanceOptimizer {
 public class OptimizerSettings { public bool InputStatePacking=true; }
 public static class Plugin { public static OptimizerSettings Settings=new OptimizerSettings(); }
 public static class InputBitsTests {
  public static bool Filter;
  public static int PostfixCalls;
  public static void Prefix(ref short value) { if(Filter)value=(short)(value|16); }
  public static void Postfix(){PostfixCalls++;}
  public static string Run(){
   var optimizer=new HarmonyLib.Harmony("PerformanceOptimizer.InputBits.Tests");
   var compatibility=new HarmonyLib.Harmony("InputBits.ReplayCompatibility.Tests");
   var setter=typeof(TestVanDammeAnim).GetProperty("InputBits").GetSetMethod();
   compatibility.Patch(setter,new HarmonyLib.HarmonyMethod(typeof(InputBitsTests).GetMethod("Prefix")),
    new HarmonyLib.HarmonyMethod(typeof(InputBitsTests).GetMethod("Postfix")));
   optimizer.CreateClassProcessor(typeof(InputBits)).Patch();
   var reference=new TestVanDammeAnim(); var optimized=new TestVanDammeAnim();
   var fields=typeof(TestVanDammeAnim).GetFields(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance);
   for(int raw=short.MinValue;raw<=short.MaxValue;raw++){
    Plugin.Settings.InputStatePacking=false; reference.InputBits=(short)raw; short expected=reference.InputBits;
    Plugin.Settings.InputStatePacking=true; optimized.InputBits=(short)raw;
    if(optimized.InputBits!=expected)throw new System.Exception("roundtrip "+raw);
    foreach(var field in fields)if(!object.Equals(field.GetValue(reference),field.GetValue(optimized)))
     throw new System.Exception("field "+field.Name+" "+raw);
   }
   if(TestVanDammeAnim.Reads!=65536||TestVanDammeAnim.Writes!=65536)
    throw new System.Exception("optimized path still executes array conversion");
   Filter=true; int before=PostfixCalls; optimized.InputBits=0;
   if(!optimized.fire||optimized.InputBits!=16||PostfixCalls!=before+1)
    throw new System.Exception("input filter prefix/postfix was bypassed");
   optimizer.UnpatchAll(optimizer.Id);
   before=TestVanDammeAnim.Writes; optimized.InputBits=0;
   if(!optimized.fire||TestVanDammeAnim.Writes!=before+1)
    throw new System.Exception("unpatch did not restore native setter and retain filter");
   compatibility.UnpatchAll(compatibility.Id);
   return "PASS: all 65536 Int16 inputs, 11 individual fields, no conversion calls in optimized path, live fallback, replay prefix/postfix and unpatch";
  }
 }
}
'@
Add-Type -TypeDefinition ($source + $fixture) -ReferencedAssemblies $harmony -IgnoreWarnings
[PerformanceOptimizer.InputBitsTests]::Run()
