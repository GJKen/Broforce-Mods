param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
[xml]$props = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'LocalBroforcePath.props')
$harmonyPath = Join-Path $props.Project.PropertyGroup.UnityModManagerPath '0Harmony.dll'
$outputDirectory = Join-Path $projectRoot 'materials\missing-workshop-sync\test-output'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$fixture = @'
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
public class GameState {
 public bool loadCustomCampaign;
 public string customLevelID, sceneToLoad;
}
public static class LevelSelectionController { public const string MainMenuScene="MainMenu"; }
public class PID { }
public class IDWrapper {
 public static int Requests;
 [MethodImpl(MethodImplOptions.NoInlining)] public virtual bool InitiateHandshakeWithLocalMachine() { Requests++;return true; }
}
public class ConnectionLayer {
 public static int Requests;
 [MethodImpl(MethodImplOptions.NoInlining)] public virtual bool InitiateHandshakeForConnection(PID target) { Requests++;return true; }
}
public class InstantiationController {
 public static int Player,Hero,Helicopter,Hud;
 public void Replay() { InstantiateRPC("Player");InstantiateRPC("Hero");InstantiateRPC("Helicopter");InstantiateRPC("Hud"); }
 [MethodImpl(MethodImplOptions.NoInlining)] private void InstantiateRPC(string kind) {
  if(kind=="Player")Player++;if(kind=="Hero")Hero++;if(kind=="Helicopter")Helicopter++;if(kind=="Hud")Hud++;
 }
}
public static class GameModeController {
 public static int Applies,Loads,Fades;
 [MethodImpl(MethodImplOptions.NoInlining)] public static void LoadNextScene(GameState sceneAndGameState) { LoadSceneCore(sceneAndGameState);Loads++; }
 [MethodImpl(MethodImplOptions.NoInlining)] public static void LoadNextSceneFade(GameState sceneAndGameState) { LoadSceneCore(sceneAndGameState);Fades++; }
 [MethodImpl(MethodImplOptions.NoInlining)] private static void LoadSceneCore(GameState sceneAndGameState) { Applies++; }
 public static void DirectCore(GameState state) { LoadSceneCore(state); }
}
namespace CustomMapMultiplayer {
 internal static partial class HarmonyDiagnostics {
  private static Harmony _harmony=new Harmony("cmm.missing-workshop-sync.regression");
  private static bool Missing=true,Host,Online=true;
  private static int Checks,Notices;
  private static bool IsMissingWorkshopClientSession() { return Missing && !Host && Online; }
  private static string GetConfiguredWorkshopId() { return "12345"; }
  private static void ShowMissingWorkshopSubscriptionNotice(string id) { Notices++; }
  private static void LogMissingWorkshopLoadBlocked(string source,string scene) { }
  private static MethodInfo GetPatchMethod(string name) { return typeof(HarmonyDiagnostics).GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic); }
  private static class DiagnosticLog { public static void Info(string message) { } }
  private static void Check(bool ok,string message) { Checks++;if(!ok){Console.WriteLine("FAIL "+message);Environment.Exit(1);} }
  private static void ResetCounters() { GameModeController.Applies=GameModeController.Loads=GameModeController.Fades=0;InstantiationController.Player=InstantiationController.Hero=InstantiationController.Helicopter=InstantiationController.Hud=0;IDWrapper.Requests=ConnectionLayer.Requests=Notices=0; }
  private static bool HasGuard(MethodBase method) {
   var info=Harmony.GetPatchInfo(method);
   if(info==null)return false;
   foreach(var patch in info.Prefixes)if(patch.owner==_harmony.Id && patch.priority==Priority.First)return true;
   return false;
  }
  public static void Main() {
   var incoming=new GameState { loadCustomCampaign=true,customLevelID="12345",sceneToLoad="Test Evan2" };
   var replay=new InstantiationController();
   // Positive control for the observed native ordering, with only the final scene load rejected.
   GameModeController.LoadNextScene(incoming);replay.Replay();
   Check(GameModeController.Applies==1 && InstantiationController.Hero==1 && InstantiationController.Hud==1,
    "native replay can populate the menu after a rejected final scene load");
   ResetCounters();PatchMissingWorkshopObjectSynchronization();
   foreach(var name in new[]{"LoadNextScene","LoadNextSceneFade","LoadSceneCore"})
    Check(HasGuard(AccessTools.Method(typeof(GameModeController),name,null,null)),"scene hook installed on "+name);
   Check(HasGuard(AccessTools.Method(typeof(IDWrapper),"InitiateHandshakeWithLocalMachine",null,null)),"wrapper handshake hook installed");
   Check(HasGuard(AccessTools.Method(typeof(ConnectionLayer),"InitiateHandshakeForConnection",null,null)),"connection handshake hook installed");
   Check(HasGuard(AccessTools.Method(typeof(InstantiationController),"InstantiateRPC",null,null)),"prefab replay hook installed");
   GameModeController.LoadNextScene(incoming);GameModeController.LoadNextSceneFade(incoming);GameModeController.DirectCore(incoming);
   Check(GameModeController.Applies==0 && GameModeController.Loads==0 && GameModeController.Fades==0,"missing map blocks all late-join scene entry points before state application");
   var wrapper=new IDWrapper();var layer=new ConnectionLayer();
   Check(!wrapper.InitiateHandshakeWithLocalMachine() && !layer.InitiateHandshakeForConnection(new PID()),"missing map rejects both native handshake directions");
   Check(IDWrapper.Requests==0 && ConnectionLayer.Requests==0,"no object-sync requests escape while the map is missing");
   replay.Replay();replay.Replay();
   Check(InstantiationController.Player==0 && InstantiationController.Hero==0 && InstantiationController.Helicopter==0 && InstantiationController.Hud==0,"already queued prefab batches cannot create gameplay objects in the menu");
   Check(Notices>0,"blocked paths retain the missing-map notice");
   var menu=new GameState { loadCustomCampaign=true,customLevelID="12345",sceneToLoad="MainMenu" };
   GameModeController.LoadNextScene(menu);
   Check(GameModeController.Applies==1 && GameModeController.Loads==1,"returning to MainMenu remains allowed");
   var official=new GameState { loadCustomCampaign=false,sceneToLoad="LevelSelection" };
   GameModeController.LoadNextScene(official);
   Check(GameModeController.Applies==2,"official scene state is not mistaken for the missing Workshop map");
   var otherMap=new GameState { loadCustomCampaign=true,customLevelID="67890",sceneToLoad="Test Evan2" };
   GameModeController.LoadNextScene(otherMap);
   Check(GameModeController.Applies==3,"another map ID is not blocked by the stale transition target");
   Missing=false;ResetCounters();GameModeController.LoadNextScene(incoming);replay.Replay();
   Check(GameModeController.Applies==1 && InstantiationController.Hero==1 && InstantiationController.Hud==1,"subscribed and unknown subscription paths retain native synchronization");
   Check(wrapper.InitiateHandshakeWithLocalMachine() && layer.InitiateHandshakeForConnection(new PID()),"subscribed clients retain both handshakes");
   Missing=true;Host=true;ResetCounters();GameModeController.LoadNextScene(incoming);replay.Replay();
   Check(GameModeController.Applies==1 && InstantiationController.Hero==1 && Notices==0,"host gameplay is unaffected");
   Host=false;Online=false;ResetCounters();GameModeController.LoadNextScene(incoming);replay.Replay();
   Check(GameModeController.Applies==1 && InstantiationController.Hud==1 && Notices==0,"offline gameplay is unaffected");
   Online=true;ResetCounters();replay.Replay();
   Check(InstantiationController.Hero==0,"a later missing-map session blocks replay again");
   Missing=false;replay.Replay();
   Check(InstantiationController.Hero==1,"new session subscription recovery releases the guard");
   _harmony.UnpatchAll(_harmony.Id);
   Console.WriteLine("PASS "+Checks+" missing Workshop synchronization checks");
  }
 }
}
'@
$fixturePath = Join-Path $outputDirectory 'MissingWorkshopSyncFixture.cs'
$outputPath = Join-Path $outputDirectory 'MissingWorkshopSyncFixture.exe'
$harmonyCopy = Join-Path $outputDirectory '0Harmony.dll'
try {
    [IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    Copy-Item -LiteralPath $harmonyPath -Destination $harmonyCopy -Force
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /optimize- /target:exe "/reference:$harmonyPath" "/out:$outputPath" $fixturePath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorkshopSync.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Missing Workshop sync fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Missing Workshop sync regression failed.' }
}
finally {
    Remove-Item -LiteralPath $fixturePath, $outputPath, $harmonyCopy -Force -ErrorAction SilentlyContinue
    if (@(Get-ChildItem -Force -LiteralPath $outputDirectory).Count -eq 0) {
        Remove-Item -LiteralPath $outputDirectory
        $topicDirectory = Split-Path -Parent $outputDirectory
        if (@(Get-ChildItem -Force -LiteralPath $topicDirectory).Count -eq 0) { Remove-Item -LiteralPath $topicDirectory }
    }
}
