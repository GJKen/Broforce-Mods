param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$outputDirectory = Join-Path $projectRoot 'materials\room-member-notices\test-output'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$fixture = @'
using System;
using System.Collections.Generic;
public class PID {
 public static bool AreIDsSet;
 public static PID MyID = new PID(1, "Local");
 public int AsInt;
 public string PlayerName;
 public PID(int id, string name) { AsInt=id; PlayerName=name; }
}
public class IDWrapper { public bool Connected=true; public bool Disconnected; }
public class ConnectionLayer {
 public bool IsOnlineRoomReady=true;
 public Dictionary<PID,IDWrapper> PlayerIDPairs=new Dictionary<PID,IDWrapper>();
 public bool IsPlayerDisconnected(PID pid) { return PlayerIDPairs[pid].Disconnected; }
}
public static class Connect { public static ConnectionLayer Layer; }
namespace RocketLib.UI { public enum NotificationSeverity { Info } }
namespace CustomMapMultiplayer {
 public class DiagnosticSettings { public bool EnableRoomMemberNotifications=true; public string SettingsLanguage; }
 public static class Plugin {
  public static DiagnosticSettings Settings=new DiagnosticSettings();
  public static List<string> Notices=new List<string>();
  public static void ShowNotice(string message, RocketLib.UI.NotificationSeverity severity) { Notices.Add(message); }
 }
 public class SettingsUiText {
  public string RoomMemberJoinedNotice="join {player}";
  public string RoomMemberLeftNotice="leave {player}";
 }
 public static class SettingsUiLocalization { public static SettingsUiText Get(string language) { return new SettingsUiText(); } }
 internal static partial class HarmonyDiagnostics {
  private static bool _networkSessionActive=true;
  private static bool Online=true;
  private static bool IsOnline() { return Online; }
  private static int Checks;
  private static void Check(bool ok, string message) {
   Checks++;
   if(!ok) { Console.WriteLine("FAIL " + message); Environment.Exit(1); }
  }
  private static void Poll() { _roomNoticePollAtUtc=DateTime.MinValue; UpdateRoomMemberNotices(); }
  private static void ClearNotices() { Plugin.Notices.Clear(); }
  public static void Main() {
   Connect.Layer=new ConnectionLayer();
   var host=new PID(2, "");
   Connect.Layer.PlayerIDPairs.Add(PID.MyID,new IDWrapper());
   Connect.Layer.PlayerIDPairs.Add(host,new IDWrapper());
   PID.AreIDsSet=false;Poll();
   Check(Plugin.Notices.Count==0,"incomplete IDs do not establish a roster or announce members");
   PID.AreIDsSet=true;Poll();
   host.PlayerName="Host";Poll();
   Check(Plugin.Notices.Count==0,"initial host name arriving later is still part of the baseline");

   var loadingJoin=new PID(3, "");
   Connect.Layer.PlayerIDPairs.Add(loadingJoin,new IDWrapper());Poll();
   Check(Plugin.Notices.Count==0,"loading join waits instead of showing an empty player name");
   Poll();Check(Plugin.Notices.Count==0,"an unresolved name remains pending across polls");
   loadingJoin.PlayerName="Loading Player";Poll();
   Check(Plugin.Notices.Count==1 && Plugin.Notices[0]=="join Loading Player","late name produces one named join notice");
   Poll();Check(Plugin.Notices.Count==1,"later polls do not repeat a deferred notice");
   loadingJoin.PlayerName="Renamed";Poll();
   Check(Plugin.Notices.Count==1,"name changes do not become new joins");
   Connect.Layer.PlayerIDPairs.Remove(loadingJoin);Poll();
   Check(Plugin.Notices.Count==2 && Plugin.Notices[1]=="leave Renamed","announced member still receives the normal leave notice");
   ClearNotices();

   var readyJoin=new PID(4,"Ready Player");
   Connect.Layer.PlayerIDPairs.Add(readyJoin,new IDWrapper());Poll();
   Check(Plugin.Notices.Count==1 && Plugin.Notices[0]=="join Ready Player","ready-screen or in-map join keeps immediate named notification");
   Poll();Check(Plugin.Notices.Count==1,"map reload without roster changes does not repeat joins");
   ClearNotices();

   var earlyLeave=new PID(5,"");
   Connect.Layer.PlayerIDPairs.Add(earlyLeave,new IDWrapper());Poll();
   Connect.Layer.PlayerIDPairs.Remove(earlyLeave);Poll();
   earlyLeave.PlayerName="Never Joined";Poll();
   Check(Plugin.Notices.Count==0,"leaving before the name arrives cancels the pending join without a blank leave");
   Connect.Layer.PlayerIDPairs.Add(earlyLeave,new IDWrapper());Poll();
   Check(Plugin.Notices.Count==1 && Plugin.Notices[0]=="join Never Joined","rejoining after a cancelled pending notice works");
   ClearNotices();

   var beforeDisable=new PID(6,"");
   Connect.Layer.PlayerIDPairs.Add(beforeDisable,new IDWrapper());Poll();
   Plugin.Settings.EnableRoomMemberNotifications=false;Poll();
   beforeDisable.PlayerName="Disabled";
   Plugin.Settings.EnableRoomMemberNotifications=true;Poll();
   Check(Plugin.Notices.Count==0,"reenabling establishes a baseline without replaying pending joins");
   var afterEnable=new PID(7,"Enabled");
   Connect.Layer.PlayerIDPairs.Add(afterEnable,new IDWrapper());Poll();
   Check(Plugin.Notices.Count==1 && Plugin.Notices[0]=="join Enabled","new joins remain active after reenabling");
   ClearNotices();

   var oldLayerJoin=new PID(8,"");
   Connect.Layer.PlayerIDPairs.Add(oldLayerJoin,new IDWrapper());Poll();
   Connect.Layer=new ConnectionLayer();
   var replacement=new PID(8,"Other Room");
   Connect.Layer.PlayerIDPairs.Add(replacement,new IDWrapper());Poll();Poll();
   Check(Plugin.Notices.Count==0,"connection-layer replacement cannot replay a previous pending PID");
   var disconnected=new PID(9,"");
   Connect.Layer.PlayerIDPairs.Add(disconnected,new IDWrapper());Poll();
   Connect.Layer.PlayerIDPairs[disconnected].Disconnected=true;Poll();
   disconnected.PlayerName="Disconnected";Poll();
   Check(Plugin.Notices.Count==0,"disconnected members cannot complete a pending join");
   Online=false;Poll();Online=true;Poll();
   Check(Plugin.Notices.Count==0,"reconnecting establishes a fresh baseline");
   Console.WriteLine("PASS " + Checks + " room member notice checks");
  }
 }
}
'@
$fixturePath = Join-Path $outputDirectory 'RoomMemberNoticesFixture.cs'
$outputPath = Join-Path $outputDirectory 'RoomMemberNoticesFixture.exe'
[IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
try {
    & $compiler /nologo /target:exe "/out:$outputPath" $fixturePath (Join-Path $projectRoot 'src\HarmonyDiagnostics.RoomNotices.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Room member notice fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Room member notice regression failed.' }
}
finally {
    Remove-Item -LiteralPath $fixturePath, $outputPath -Force -ErrorAction SilentlyContinue
    if (@(Get-ChildItem -Force -LiteralPath $outputDirectory).Count -eq 0) {
        Remove-Item -LiteralPath $outputDirectory
        $topicDirectory = Split-Path -Parent $outputDirectory
        if (@(Get-ChildItem -Force -LiteralPath $topicDirectory).Count -eq 0) {
            Remove-Item -LiteralPath $topicDirectory
        }
    }
}
