param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
[xml]$props = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'LocalBroforcePath.props')
$harmonyPath = Join-Path $props.Project.PropertyGroup.UnityModManagerPath '0Harmony.dll'
$outputDirectory = Join-Path $projectRoot 'materials\workshop-subscription\test-output'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$fixture = @'
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
namespace UnityEngine {
 public enum SystemLanguage { English, Chinese }
 public static class Application { public static SystemLanguage systemLanguage=SystemLanguage.English; }
}
public static class SteamController { public static bool Enabled=true; public static bool IsSteamEnabled() { return Enabled; } }
public class GameState { public string customLevelID=""; }
public class RoomInfo { public string Name; }
public static class Connect { public static ConnectionLayer Layer; }
public class ConnectionLayer {
 public static event Action GameDestroyed;
 public RoomInfo Room,LastRoom; public int Joins,Leaves,LastController; public string LastUid; public Action LastFailure;
 [MethodImpl(MethodImplOptions.NoInlining)] public void OnGameDestroyed() { if(GameDestroyed!=null)GameDestroyed(); }
 public virtual void JoinLobby(RoomInfo room,int controller,string uid,Action failed) {
  Joins++;LastRoom=room;LastController=controller;LastUid=uid;LastFailure=failed;Room=room;
  CustomMapMultiplayer.HarmonyDiagnostics.FixtureJoinStarted(this,new object[]{room,controller,uid,failed});
 }
 public virtual void LeaveMatch(int controller) { Leaves++;Room=null;CustomMapMultiplayer.HarmonyDiagnostics.FixtureLeftRoom(); }
}
public class SteamLayer : ConnectionLayer {
 public Action DuringJoin; public bool FailJoin;
 public class SteamGameInfo : RoomInfo { public ulong Match; }
 public override void LeaveMatch(int controller) { base.LeaveMatch(controller);OnGameDestroyed(); }
 public override void JoinLobby(RoomInfo room,int controller,string uid,Action failed) {
  LeaveMatch(controller);if(DuringJoin!=null)DuringJoin();
  if(FailJoin)throw new InvalidOperationException("fixture join failure");
  base.JoinLobby(room,controller,uid,failed);
  var requested=room as SteamGameInfo;
  if(requested!=null) {
   var acceptedRoom=new SteamGameInfo{Name=room.Name,Match=requested.Match};
   var acceptedLayer=new SteamLayer{Room=acceptedRoom};Connect.Layer=acceptedLayer;
   CustomMapMultiplayer.HarmonyDiagnostics.FixtureLobbyAccepted(acceptedLayer,acceptedRoom);
  }
 }
}
namespace Steamworks {
 public struct PublishedFileId_t { public ulong m_PublishedFileId; public PublishedFileId_t(ulong id) { m_PublishedFileId=id; } }
 public static class SteamUtils { public static bool Enabled=true; public static bool IsOverlayEnabled() { return Enabled; } }
 public static class SteamFriends {
  public static string LastUrl; public static int Opens;
  public static void ActivateGameOverlayToWebPage(string url) { LastUrl=url; Opens++; }
 }
 public static class SteamUGC {
  public static List<ulong> Items=new List<ulong>(); public static int Reads;
  public static uint GetNumSubscribedItems() { Reads++; return (uint)Items.Count; }
  public static uint GetSubscribedItems(PublishedFileId_t[] items,uint count) {
   for(int i=0;i<items.Length;i++) items[i]=new PublishedFileId_t(Items[i]);
   return (uint)items.Length;
  }
 }
}
namespace RocketLib.UI {
 public enum NotificationSeverity { Info, Warning, Error }
 public class Notice { public string Message,Source; public NotificationSeverity Severity; public float Duration; public Action Click; }
 public static class Notification {
  public static List<Notice> Items=new List<Notice>();
  public static void Show(string message,NotificationSeverity severity,float duration,string source,Action onClick) {
   Items.Add(new Notice { Message=message,Severity=severity,Duration=duration,Source=source,Click=onClick });
  }
 }
}
namespace CustomMapMultiplayer {
 internal class FrpDirectLayer : ConnectionLayer {
  public override void LeaveMatch(int controller) { base.LeaveMatch(controller);OnGameDestroyed(); }
 }
 internal class DiagnosticSettings {
  public string WorkshopId="111",WorkshopSceneName="SavedScene",WorkshopCampaignName="SavedCampaign",SettingsLanguage="zh";
  public bool EnableOnlineWorkshopInjection=true;
 }
 internal static class DiagnosticLog { public static void Info(string message) {} public static void Warning(string message) {} public static void Trace(string message) {} }
 public static partial class Plugin {
  private class ModInfo { public string DisplayName="Custom Map Multiplayer"; }
  private class ModEntry { public ModInfo Info=new ModInfo(); }
  private static ModEntry _modEntry=new ModEntry();
  internal static DiagnosticSettings Settings=new DiagnosticSettings();
 }
 internal static partial class HarmonyDiagnostics {
  private static Harmony _harmony=new Harmony("cmm.workshop-subscription-notice.fixture");
  private static MethodInfo GetPatchMethod(string name) { return typeof(HarmonyDiagnostics).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static); }
  private static bool _networkSessionActive=true,_sessionIsHost,Online=true;
  private static object _workshopMapSwitchRequest;
  private static bool _workshopMapSwitchLoading;
  private static string _workshopMapSwitchIdentity;
  private static string HostId="9007199254740993",HostScene="Test Evan2",HostCampaign="HostCampaign";
  private static GameState State=new GameState();
  private static int Checks,Clears,PendingMenuLoads;
  private static bool IsOnline() { return Online; }
  internal static void FixtureJoinStarted(ConnectionLayer layer,object[] arguments) {
   ClearWorkshopIdentityState();_networkSessionActive=true;_sessionIsHost=false;
   RememberWorkshopSubscriptionJoin(layer,arguments);
  }
  internal static void FixtureLeftRoom() { ClearWorkshopIdentityState();_networkSessionActive=false; }
  internal static void FixtureLobbyAccepted(ConnectionLayer layer,RoomInfo room) { BindWorkshopSubscriptionJoinLayer(layer,room); }
  private static void ClearLateJoinState() { Clears++; }
  private static void ClearWorkshopMapSwitchProbe() {}
  private static void RefreshWorkshopLobbyDataIfNeeded(string context) {}
  private static string GetWorkshopLobbyData(string key) {
   return key==WorkshopLobbyIdKey?HostId:key==WorkshopLobbySceneKey?HostScene:HostCampaign;
  }
  private static bool SetWorkshopLobbyData(string key,string value,string context) { return true; }
  private static bool TryGetPublishedFileId(object item,out ulong id) { id=((Steamworks.PublishedFileId_t)item).m_PublishedFileId; return true; }
  private static object GetGameStateInstance(Type type) { return State; }
  private static string GetStringFieldOrProperty(object state,string name) { return ((GameState)state).customLevelID; }
  private static void Check(bool condition,string message) { Checks++; if(!condition) throw new Exception(message); }
  private static void Poll() { TrySynchronizeClientWorkshopIdentity(true,"fixture"); }
  private static void PollAfterInterval() { _workshopSubscriptionRetryAtUtc=DateTime.MinValue; Poll(); }
  private static void ProcessMenuFade() { if(PendingMenuLoads>0){PendingMenuLoads=0;Connect.Layer.LeaveMatch(-1);} }
  private static void QueueSubscriptionRecovery(ConnectionLayer layer) {
   Online=true;SteamController.Enabled=true;Connect.Layer=layer;
   layer.Room=layer is SteamLayer ? new SteamLayer.SteamGameInfo{Name="current room",Match=99} : new RoomInfo{Name="current room"};
   FixtureJoinStarted(layer,new object[]{layer.Room,3,"join parameter",null});
   Steamworks.SteamUGC.Items.Clear();Poll();Steamworks.SteamUGC.Items.Add(UInt64.Parse(HostId));PollAfterInterval();
  }
  public static void Main() {
   ConnectionLayer.GameDestroyed+=delegate{PendingMenuLoads++;};
   PatchWorkshopSubscriptionRejoinCleanup();
   var cleanupHook=Harmony.GetPatchInfo(typeof(ConnectionLayer).GetMethod("OnGameDestroyed"));
   Check(cleanupHook!=null && cleanupHook.Prefixes.Count>0,"real Harmony hook is installed on the native GameDestroyed entry");
   var layer=new SteamLayer{Room=new RoomInfo{Name="original room"}};Connect.Layer=layer;
   Action failed=delegate{};
   var joinArguments=new object[]{layer.Room,3,"join parameter",failed};
   RememberWorkshopSubscriptionJoin(layer,joinArguments);joinArguments[1]=99;
   Check(GetConfiguredWorkshopId()=="","a joining client cannot use its saved map before host metadata");
   Poll();
   Check(GetConfiguredWorkshopId()==HostId && Plugin.Settings.WorkshopId=="111","host map is adopted without changing saved configuration");
   Check(IsMissingWorkshopClientSession() && Clears==1,"missing subscription blocks this join and clears pending late join");
   var notice=RocketLib.UI.Notification.Items[0];
   Check(notice.Duration==10f && notice.Severity==RocketLib.UI.NotificationSeverity.Error,"missing-map notice lasts ten seconds");
   Check(notice.Message.Contains(HostId) && notice.Message.Contains("\n\u70b9\u6b64\u8ba2\u9605\n") && notice.Message.Contains("\u65e0\u9700\u91cd\u542f"),"Chinese notice uses concise three-line text and the host ID");
   Check(notice.Message.Split('\n').Length==3 && notice.Click!=null,"notice body is actionable with three text lines");
   Check(notice.Message.Contains("\u81ea\u52a8\u91cd\u8bd5"),"notice explains that subscribing triggers an automatic retry");
   Check(notice.Source=="Custom Map Multiplayer" && Steamworks.SteamFriends.Opens==0,"showing the notice does not open or subscribe automatically");
   notice.Click();
   Check(Steamworks.SteamFriends.LastUrl=="https://steamcommunity.com/sharedfiles/filedetails/?id="+HostId,"click opens the complete host map ID in the Steam overlay");
   Check(Steamworks.SteamUGC.Items.Count==0,"clicking never subscribes on the user's behalf");
   Poll();
   Check(Steamworks.SteamUGC.Reads==1 && RocketLib.UI.Notification.Items.Count==1,"repeated calls respect the five-second poll limit and notice deduplication");
   PollAfterInterval();
   Check(Steamworks.SteamUGC.Reads==2 && Clears==1 && RocketLib.UI.Notification.Items.Count==1,"an unchanged missing subscription is retried without repeated notices");
   State.customLevelID=HostId;
   Check(ShouldBlockMissingWorkshopLoad(HostScene),"missing map continues to block loading");
   Steamworks.SteamUGC.Items.Add(UInt64.Parse(HostId));
   Poll();
   Check(IsMissingWorkshopClientSession() && RocketLib.UI.Notification.Items.Count==1,"subscription changes wait for the next scheduled poll");
   PollAfterInterval();
   Check(_workshopSubscriptionStatus==WorkshopSubscriptionStatus.Subscribed,"subscription is detected in the same game process");
   var recovered=RocketLib.UI.Notification.Items[1];
   Check(recovered.Severity==RocketLib.UI.NotificationSeverity.Info && recovered.Message.Contains("\u5df2\u8ba2\u9605") && recovered.Message.Contains("\u91cd\u65b0\u52a0\u5165"),"recovery notice explains rejoining without claiming download completion");
   Check(IsMissingWorkshopClientSession() && ShouldBlockMissingWorkshopLoad(HostScene),"recovery keeps the rejected join blocked to protect MainMenu from queued replay");
   Check(_workshopSubscriptionRejoinPending && layer.Joins==0,"subscription callback only queues a retry outside native callbacks and RPCs");
   int reads=Steamworks.SteamUGC.Reads;
   PollAfterInterval();
   Check(Steamworks.SteamUGC.Reads==reads && RocketLib.UI.Notification.Items.Count==2,"subscribed status stops polling and recovery is only announced once");
   var currentRoom=new RoomInfo{Name="updated room"};layer.Room=currentRoom;
   Check(TryRejoinAfterWorkshopSubscription(),"Update automatically retries after detecting the subscription");
   Check(layer.Joins==1 && layer.Leaves==1,"Steam performs one fresh native join and its own departure");
   Check(object.ReferenceEquals(layer.LastRoom,currentRoom),"retry targets the current room rather than an old discovery result");
   Check(layer.LastController==3 && layer.LastUid=="join parameter" && object.ReferenceEquals(layer.LastFailure,failed),"retry preserves a copy of the original controller and connection parameters");
   Check(!TryRejoinAfterWorkshopSubscription() && layer.Joins==1,"repeated Update cannot issue duplicate retries");
   Poll();
   Check(!IsMissingWorkshopClientSession() && !ShouldBlockMissingWorkshopLoad(HostScene),"a fresh join recognizes the new subscription without restarting the game");
   Check(RocketLib.UI.Notification.Items.Count==2,"a fresh subscribed join has no missing-map notice");
   Steamworks.SteamUtils.Enabled=false;
   int opens=Steamworks.SteamFriends.Opens;
   notice.Click();
   var unavailable=RocketLib.UI.Notification.Items[2];
   Check(Steamworks.SteamFriends.Opens==opens && unavailable.Message.Contains("Steam \u6d6e\u5c42\u5f53\u524d\u4e0d\u53ef\u7528"),"disabled overlay gives an actionable localized message without an external browser");
   Check(unavailable.Click==null && unavailable.Duration==8f,"overlay failure notice retains the ordinary error duration");
   Steamworks.SteamUtils.Enabled=true;
   HostId="67890"; Plugin.Settings.WorkshopId="222";
   ClearWorkshopIdentityState(); Steamworks.SteamUGC.Items.Clear(); Poll();
   notice.Click();
   Check(Steamworks.SteamFriends.LastUrl.EndsWith("9007199254740993"),"an older notice retains its own map ID when the host changes maps");
   RocketLib.UI.Notification.Items[RocketLib.UI.Notification.Items.Count-1].Click();
   Check(Steamworks.SteamFriends.LastUrl.EndsWith("67890"),"new map notice targets the new host map instead of the saved client ID");
   Plugin.Settings.SettingsLanguage="en"; _lastMissingWorkshopNotice=null;
   ShowMissingWorkshopSubscriptionNotice(HostId);
   var english=RocketLib.UI.Notification.Items[RocketLib.UI.Notification.Items.Count-1];
   Check(english.Message.Contains("Click here to subscribe") && english.Message.Split('\n').Length==3 && english.Duration==10f,"English missing-map notice is also actionable and lasts ten seconds");
   Plugin.ShowNotice("ordinary info",RocketLib.UI.NotificationSeverity.Info);
   Plugin.ShowNotice("ordinary warning",RocketLib.UI.NotificationSeverity.Warning);
   Plugin.ShowNotice("ordinary error",RocketLib.UI.NotificationSeverity.Error);
   int count=RocketLib.UI.Notification.Items.Count;
   Check(RocketLib.UI.Notification.Items[count-3].Duration==5f && RocketLib.UI.Notification.Items[count-2].Duration==8f && RocketLib.UI.Notification.Items[count-1].Duration==8f,"unrelated notifications keep their existing durations");
   Check(RocketLib.UI.Notification.Items[count-1].Click==null,"ordinary notifications remain non-clickable");
   ClearWorkshopIdentityState(); SteamController.Enabled=false; Poll();
   Check(!IsMissingWorkshopClientSession() && _workshopSubscriptionStatus==WorkshopSubscriptionStatus.Unknown,"unavailable Steam subscription data is not treated as missing");
   SteamController.Enabled=true; _sessionIsHost=true; PollAfterInterval();
   Check(!IsMissingWorkshopClientSession(),"host behavior is unchanged");
   _sessionIsHost=false; PollAfterInterval(); Online=false;
   Check(!IsMissingWorkshopClientSession(),"offline behavior is unchanged");

   var frp=new FrpDirectLayer();QueueSubscriptionRecovery(frp);
   Check(TryRejoinAfterWorkshopSubscription(),"FRP subscription recovery automatically retries");
   Check(frp.Leaves==1 && frp.Joins==1,"FRP explicitly leaves once to clear old PIDs and queued RPCs before rejoining");
   Check(frp.LastController==3 && frp.LastUid=="join parameter" && frp.LastRoom.Name=="current room","FRP retains its selected room and original connection parameters across departure cleanup");
   Poll();Check(!IsMissingWorkshopClientSession(),"FRP fresh session reads the recovered subscription");
   Check(!TryRejoinAfterWorkshopSubscription() && frp.Joins==1,"FRP retry is consumed once");
   var leftRoom=new SteamLayer();QueueSubscriptionRecovery(leftRoom);leftRoom.LeaveMatch(3);
   Check(!TryRejoinAfterWorkshopSubscription() && leftRoom.Joins==0,"leaving before Update cancels the pending retry");
   var previousLayer=new SteamLayer();QueueSubscriptionRecovery(previousLayer);var replacementLayer=new SteamLayer{Room=new RoomInfo{Name="other room"}};Connect.Layer=replacementLayer;
   Check(!TryRejoinAfterWorkshopSubscription() && previousLayer.Joins==0 && replacementLayer.Joins==0,"connection-layer replacement cannot rejoin a previous room");
   var otherMap=new SteamLayer();QueueSubscriptionRecovery(otherMap);HostId="67891";PollAfterInterval();
   Check(!_workshopSubscriptionRejoinPending && !TryRejoinAfterWorkshopSubscription() && otherMap.Joins==0,"host map change cancels a retry for the previous map");
   Check(IsMissingWorkshopClientSession(),"a different missing map remains blocked until subscribed");
   var promoted=new SteamLayer();QueueSubscriptionRecovery(promoted);_sessionIsHost=true;
   Check(!TryRejoinAfterWorkshopSubscription() && promoted.Joins==0,"host promotion cannot auto-rejoin as a client");
   _sessionIsHost=false;var offlineLayer=new SteamLayer();QueueSubscriptionRecovery(offlineLayer);Online=false;
   Check(!TryRejoinAfterWorkshopSubscription() && offlineLayer.Joins==0,"offline transition cancels a queued retry");

   // Native Steam disconnects the request layer and completes on a different instance.
   var submitted=new SteamLayer();QueueSubscriptionRecovery(submitted);
   var accepted=new SteamLayer{Room=new SteamLayer.SteamGameInfo{Name="accepted room",Match=99}};Connect.Layer=accepted;
   Check(!object.ReferenceEquals(_workshopSubscriptionJoinLayer,Connect.Layer),"native Steam layer replacement is present in this regression sample");
   FixtureLobbyAccepted(accepted,accepted.Room);
   Check(object.ReferenceEquals(_workshopSubscriptionJoinLayer,accepted),"same lobby acceptance binds retry to the active Steam layer");
   Check(TryRejoinAfterWorkshopSubscription() && accepted.Joins==1 && submitted.Joins==0,"subscription recovery retries through the accepted layer instead of silently canceling");
   Check(!object.ReferenceEquals(Connect.Layer,accepted) && object.ReferenceEquals(_workshopSubscriptionJoinLayer,Connect.Layer),"a second native Steam layer replacement is rebound during automatic rejoin");
   Poll();Check(!IsMissingWorkshopClientSession(),"replacement-layer retry enters a fresh subscribed session");
   Check(!TryRejoinAfterWorkshopSubscription() && accepted.Joins==1,"replacement-layer recovery still issues only one retry");
   var wanted=new SteamLayer();QueueSubscriptionRecovery(wanted);
   var unrelated=new SteamLayer{Room=new SteamLayer.SteamGameInfo{Name="different lobby",Match=100}};Connect.Layer=unrelated;
   FixtureLobbyAccepted(unrelated,unrelated.Room);
   Check(object.ReferenceEquals(_workshopSubscriptionJoinLayer,wanted),"acceptance of another Steam lobby cannot bind the original retry");
   Check(!TryRejoinAfterWorkshopSubscription() && wanted.Joins==0 && unrelated.Joins==0,"different lobby acceptance cannot auto-rejoin the old room");
   FixtureLeftRoom();FixtureLobbyAccepted(unrelated,unrelated.Room);
   Check(_workshopSubscriptionJoinLayer==null && !TryRejoinAfterWorkshopSubscription(),"late lobby acceptance after leaving cannot restore a canceled retry");

   // JoinScreen schedules MainMenu on GameDestroyed. Its fade can finish after the new lobby accepts.
   var withoutScope=new SteamLayer();QueueSubscriptionRecovery(withoutScope);PendingMenuLoads=0;
   withoutScope.JoinLobby(withoutScope.Room,3,"join parameter",null);
   Check(PendingMenuLoads==1 && Connect.Layer.Room!=null,"unscoped native rejoin queues a menu fade while the new room is already connected");
   ProcessMenuFade();
   Check(Connect.Layer.Room==null,"the old menu fade disconnects the newly accepted room, reproducing the reported failure");
   var scopedSteam=new SteamLayer();QueueSubscriptionRecovery(scopedSteam);PendingMenuLoads=0;
   Check(TryRejoinAfterWorkshopSubscription(),"controlled Steam rejoin starts with the GameDestroyed hook installed");
   Check(PendingMenuLoads==0 && _workshopSubscriptionCleanupLayer==null,"controlled departure cannot queue MainMenu and the synchronous scope is cleared");
   ProcessMenuFade();
   Check(Connect.Layer.Room!=null,"fresh Steam room survives the time when the old fade would have completed");
   Connect.Layer.LeaveMatch(3);
   Check(PendingMenuLoads==1,"normal departure outside automatic rejoin retains native GameDestroyed behavior");
   var scopedFrp=new FrpDirectLayer();QueueSubscriptionRecovery(scopedFrp);PendingMenuLoads=0;
   Check(TryRejoinAfterWorkshopSubscription() && PendingMenuLoads==0 && scopedFrp.Room!=null,"FRP automatic departure also avoids queuing a stale menu fade");
   var exceptional=new SteamLayer{FailJoin=true};QueueSubscriptionRecovery(exceptional);PendingMenuLoads=0;
   bool threw=false;try{TryRejoinAfterWorkshopSubscription();}catch(InvalidOperationException){threw=true;}
   Check(threw && _workshopSubscriptionCleanupLayer==null,"a synchronous join exception cannot retain cleanup suppression");
   exceptional.OnGameDestroyed();
   Check(PendingMenuLoads==1,"native failure notification works after a failed rejoin");
   var anotherLayer=new ConnectionLayer();
   var withOtherEvent=new SteamLayer{DuringJoin=delegate{anotherLayer.OnGameDestroyed();}};
   QueueSubscriptionRecovery(withOtherEvent);PendingMenuLoads=0;
   Check(TryRejoinAfterWorkshopSubscription() && PendingMenuLoads==1,"events from another layer remain effective during our own layer cleanup");
   _harmony.UnpatchAll(_harmony.Id);
   Console.WriteLine("PASS "+Checks+" Workshop subscription notice checks");
  }
 }
}
'@
$fixturePath = Join-Path $outputDirectory 'WorkshopSubscriptionNoticeFixture.cs'
$outputPath = Join-Path $outputDirectory 'WorkshopSubscriptionNoticeFixture.exe'
$harmonyCopy = Join-Path $outputDirectory '0Harmony.dll'
try {
    [IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    Copy-Item -LiteralPath $harmonyPath -Destination $harmonyCopy -Force
    & $compiler /nologo /optimize- /target:exe "/reference:$harmonyPath" "/out:$outputPath" $fixturePath `
        (Join-Path $projectRoot 'src\Plugin.Notices.cs') `
        (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorkshopIdentity.cs') `
        (Join-Path $projectRoot 'src\SettingsUiText.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Workshop subscription notice fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Workshop subscription notice regression failed.' }
}
finally {
    Remove-Item -LiteralPath $fixturePath, $outputPath, $harmonyCopy -Force -ErrorAction SilentlyContinue
    if (@(Get-ChildItem -Force -LiteralPath $outputDirectory).Count -eq 0) {
        Remove-Item -LiteralPath $outputDirectory
        $topicDirectory = Split-Path -Parent $outputDirectory
        if (@(Get-ChildItem -Force -LiteralPath $topicDirectory).Count -eq 0) { Remove-Item -LiteralPath $topicDirectory }
    }
}
