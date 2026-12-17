param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$sourceRoot = Join-Path (Split-Path -Parent $projectRoot) 'Broforce_src\Broforce-Source'
[xml]$props = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'LocalBroforcePath.props')
$harmonyPath = Join-Path $props.Project.PropertyGroup.UnityModManagerPath '0Harmony.dll'
$outputDirectory = Join-Path $projectRoot 'materials\workshop-subscription\test-player-ids'

function Get-NativeMethodText([string]$file, [string]$signature) {
    $source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $sourceRoot $file)
    $start = $source.IndexOf($signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Native method not found: $signature" }
    $body = $source.IndexOf('{', $start)
    $depth = 1
    $end = $body + 1
    while ($depth -gt 0 -and $end -lt $source.Length) {
        if ($source[$end] -eq '{') { $depth++ }
        if ($source[$end] -eq '}') { $depth-- }
        $end++
    }
    if ($depth -ne 0) { throw "Unclosed native method: $signature" }
    return $source.Substring($start, $end - $start)
}

$connectionMethods = @(
    'protected bool ContainsID(', 'protected PID GeneratePlayerID(',
    'public static void PlayerHasJoinedMatch(', 'private static void RegisterPlayerID(',
    'protected void BroadcastPlayerID(', 'protected virtual void RegisterNewPlayer(',
    'public void SetPIDPair('
) | ForEach-Object { Get-NativeMethodText 'ConnectionLayer.cs' $_ }
$steamMethods = @(
    'private static void LobbyChatUpdate_Callback(', 'protected override void SpamFirstContact(',
    'private static void SendFirstContactByte(', 'public override bool IsPlayerDisconnected(',
    'private static CSteamID GetSteamID('
) | ForEach-Object { Get-NativeMethodText 'SteamLayer.cs' $_ }
$clearDisconnected = Get-NativeMethodText 'Connect.cs' 'public static void ClearDCPlayers('
$steamSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $sourceRoot 'SteamLayer.cs')
$contact = [regex]::Match($steamSource, '(?s)IDWrapper idwrapper = new SteamLayer\.SteamIDWrapper\(csteamID\);\s*if \(!this\.playerIdPairs\.ContainsValue\(idwrapper\) && Connect\.IsHost\)\s*\{\s*ConnectionLayer\.PlayerHasJoinedMatch\(idwrapper\);\s*\}')
if (-not $contact.Success) { throw 'Native first-contact branch not found.' }

$fixture = @'
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Steamworks;
using Networking;
using Localisation;
public class PID {
 public byte AsByte; public bool IsMine { get { return Equals(MyID); } }
 public static PID MyID=new PID(6),ServerID=new PID(6),NoID=new PID(0),TargetOthers=new PID(2),TargetAll=new PID(1);
 public static byte allocatedIDs=8; public static bool MyIdHasBeenSet=true,ServerHasBeenSet=true;
 public PID(byte id) { AsByte=id; }
 public static explicit operator PID(byte id) { return new PID(id); }
 public static PID Allocate() { return new PID(allocatedIDs++); }
 public static void SetMyID(byte id) { MyID=new PID(id);MyIdHasBeenSet=true; }
 public static void SetServerID(PID id) { ServerID=id;ServerHasBeenSet=true; }
 public override bool Equals(object other) { return other is PID && ((PID)other).AsByte==AsByte; }
 public override int GetHashCode() { return AsByte; }
}
public class IDWrapper {
 public string UnderlyingID; public PID pid=PID.NoID; public bool Requested,Sent;
 public bool HaveRequestedSyncStateFromPlayer { get { return Requested || pid.IsMine; } }
 public bool HaveSentSyncStateToPlayer { get { return Sent || pid.IsMine; } }
 public IDWrapper(string id,PID allocated,bool connected) { UnderlyingID=id;pid=allocated; }
 public bool InitiateHandshakeWithLocalMachine() { return false; }
 public override bool Equals(object other) { return other is IDWrapper && ((IDWrapper)other).UnderlyingID==UnderlyingID; }
 public override int GetHashCode() { return UnderlyingID.GetHashCode(); }
}
public class ConnectionLayer {
 protected Dictionary<PID,IDWrapper> playerIdPairs=new Dictionary<PID,IDWrapper>();
 private List<PID> _delayedLocalPIDSyncList=new List<PID>();
 public Dictionary<PID,IDWrapper> PlayerIDPairs { get { return playerIdPairs; } }
 public virtual bool IsOffline { get { return false; } }
 public virtual bool IsHost { get { return false; } }
 public virtual bool IsPlayerDisconnected(PID pid) { return false; }
 public virtual IDWrapper MyNetworkLayerID { get { return new IDWrapper("client",PID.NoID,true); } }
 protected virtual void SpamFirstContact() {}
 // Extracted native allocation, registration and broadcast methods are inserted here.
 __CONNECTION_METHODS__
}
public class Connect {
 public static ConnectionLayer Layer; public static bool IsHost { get { return Layer.IsHost; } }
 public static bool IsOffline { get { return Layer.IsOffline; } }
 public static float Timef; public static string PlayerName="fixture";
 public static void SetPlayerName(PID id,string name) {}
 public static void OnHostMigration(PID id,bool announce) {}
 private void DeregisterPlayer(PID pid) { Layer.PlayerIDPairs.Remove(pid); }
 __CLEAR_DISCONNECTED__
}
public class SingletonMono<T> where T:new() { public static T Instance=new T(); }
public static class IntroController { public static bool JoinedThroughFriendInvite; }
public static class Registry { public static void RequestNetworkObjectSync(PID pid) {} }
public static class PingController { public static void SetApproximateTime(PID pid,float time) {} }
public static class LevelSelectionController { public static bool IsCampaignScene; }
public static class ChatSystem { public static void AddMessage(string message,PID pid,float time) {} }
namespace BitCode { public class Singleton<T> where T:new() { public static T Instance=new T(); } }
namespace Localisation { public class LanguageManager { public string GetLocalisedString(string key) { return key; } } }
namespace Networking {
 public delegate void RpcSignature<T>(T a);
 public delegate void RpcSignature<T,U>(T a,U b);
 public delegate void RpcSignature<T,U,V>(T a,U b,V c);
 public static class Networking {
  public static List<Action> Queue=new List<Action>();
  public static void AdminRPC<T>(PID target,bool reliable,RpcSignature<T> call,T a) {
   if(call.Method.Name=="SetServerID")Queue.Add(delegate{call(a);});
  }
  public static void AdminRPC<T,U>(PID target,bool reliable,RpcSignature<T,U> call,T a,U b) {}
  public static void RPC<T,U>(PID target,bool reliable,bool buffered,RpcSignature<T,U> call,T a,U b) {}
  public static void AdminRPC<T,U,V>(PID target,bool reliable,RpcSignature<T,U,V> call,T a,U b,V c) {
   Queue.Add(delegate{call(a,b,c);});
  }
 }
}
namespace Steamworks {
 public struct CSteamID {
  public ulong m_SteamID; public CSteamID(ulong id) { m_SteamID=id; }
  public static CSteamID Nil=new CSteamID(0);
  public static bool operator ==(CSteamID a,CSteamID b) { return a.m_SteamID==b.m_SteamID; }
  public static bool operator !=(CSteamID a,CSteamID b) { return !(a==b); }
  public override bool Equals(object other) { return other is CSteamID && this==(CSteamID)other; }
  public override int GetHashCode() { return m_SteamID.GetHashCode(); }
 }
 public struct LobbyChatUpdate_t { public ulong m_ulSteamIDLobby,m_ulSteamIDUserChanged; public uint m_rgfChatMemberStateChange; }
 public enum EP2PSend { k_EP2PSendReliable }
 public enum EP2PSessionError { k_EP2PSessionErrorNone }
 public struct P2PSessionState_t { public byte m_eP2PSessionError; }
 public static class SteamNetworking {
  public static bool SendP2PPacket(CSteamID member,byte[] bytes,uint count,EP2PSend mode,int channel) { return true; }
  public static bool GetP2PSessionState(CSteamID member,out P2PSessionState_t state) { state=new P2PSessionState_t();return true; }
 }
 public static class SteamMatchmaking {
  public static List<CSteamID> Members=new List<CSteamID>{new CSteamID(10),new CSteamID(20)};
  public static CSteamID GetLobbyOwner(CSteamID lobby) { return new CSteamID(10); }
  public static int GetLobbyMemberCount(CSteamID lobby) { return Members.Count; }
  public static CSteamID GetLobbyMemberByIndex(CSteamID lobby,int index) { return Members[index]; }
 }
}
public class SteamLayer : ConnectionLayer {
 public static SteamLayer Instance; public static CSteamID steamID=new CSteamID(10);
 public CSteamID LobbySteamId=new CSteamID(99); public bool Host=true,Offline;
 private CSteamID _lobbySteamID { get { return LobbySteamId; } }
 public override bool IsHost { get { return Host; } }
 public override bool IsOffline { get { return Offline; } }
 public List<CSteamID> GetLobbyMembers() { return SteamMatchmaking.Members; }
 public static string GetNameFromSteamID(CSteamID id) { return id.m_SteamID.ToString(); }
 public void CloseP2PConnection(CSteamID id) {}
 public class SteamIDWrapper : IDWrapper { public SteamIDWrapper(CSteamID id):base(id.m_SteamID.ToString(),PID.NoID,true) {} }
 public override IDWrapper MyNetworkLayerID { get { return new SteamIDWrapper(steamID); } }
 public void ReceiveContact(CSteamID csteamID) { __FIRST_CONTACT__ }
 public static void EmitEntry(LobbyChatUpdate_t value) { LobbyChatUpdate_Callback(value); }
 __STEAM_METHODS__
}
namespace CustomMapMultiplayer {
 internal class DiagnosticSettings { public bool EnableOnlineWorkshopInjection=true; }
 public static class Plugin { internal static DiagnosticSettings Settings=new DiagnosticSettings(); }
 internal static class DiagnosticLog { public static void Info(string message) {} }
 internal static partial class HarmonyDiagnostics {
  private static Harmony _harmony=new Harmony("cmm.workshop-rejoin-player-ids.fixture");
  private static MethodInfo GetPatchMethod(string name) { return typeof(HarmonyDiagnostics).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static); }
  private static string MapId="12345";
  private static string GetConfiguredWorkshopId() { return MapId; }
  private static int Checks;
  private static void Check(bool ok,string message) { Checks++;if(!ok)throw new Exception(message); }
  private static LobbyChatUpdate_t Entry(ulong lobby,ulong member,uint change) {
   return new LobbyChatUpdate_t{m_ulSteamIDLobby=lobby,m_ulSteamIDUserChanged=member,m_rgfChatMemberStateChange=change};
  }
  private static SteamLayer Setup() {
   Networking.Networking.Queue.Clear();PID.MyID=new PID(6);PID.ServerID=PID.MyID;
   PID.MyIdHasBeenSet=PID.ServerHasBeenSet=true;PID.allocatedIDs=8;SteamLayer.steamID=new CSteamID(10);
   var host=new SteamLayer();SteamLayer.Instance=host;Connect.Layer=host;
   host.SetPIDPair(new PID(6),new IDWrapper("10",new PID(6),true));
   host.SetPIDPair(new PID(7),new IDWrapper("20",new PID(7),true));
   return host;
  }
  public static void Main() {
   var host=Setup();var entered=Entry(99,20,1);
   // Model the observed fast rejoin: host still sees both lobby members, client has reset.
   SteamLayer.EmitEntry(entered);host.ReceiveContact(new CSteamID(20));
   Check(Networking.Networking.Queue.Count==0,"native entry and first contact skip the retained peer without assigning client IDs");
   Check(host.PlayerIDPairs.Count==2,"native ClearDCPlayers retains the old peer when the member is present again");
   PatchWorkshopSteamRejoin();
   var hook=Harmony.GetPatchInfo(AccessTools.Method(typeof(SteamLayer),"LobbyChatUpdate_Callback",null,null));
   Check(hook!=null && hook.Postfixes.Count==1,"actual Harmony postfix is installed on Steam member entry");
   SteamLayer.EmitEntry(entered);host.ReceiveContact(new CSteamID(20));
   Check(Networking.Networking.Queue.Count==3,"entry replays the local PID, host mapping and server PID through native broadcasts");
   Check(PID.allocatedIDs==8 && host.PlayerIDPairs.Count==2,"native replay reuses the retained PID without allocating duplicates");
   var pending=new List<Action>(Networking.Networking.Queue);Networking.Networking.Queue.Clear();
   var client=new SteamLayer{Host=false};Connect.Layer=client;SteamLayer.Instance=client;SteamLayer.steamID=new CSteamID(20);
   PID.MyID=new PID(5);PID.ServerID=PID.MyID;PID.MyIdHasBeenSet=PID.ServerHasBeenSet=false;
   foreach(var delivery in pending)delivery();
   Check(PID.MyIdHasBeenSet && PID.MyID.AsByte==7,"reset client receives its retained ID through native RegisterNewPlayer");
   Check(PID.ServerHasBeenSet && PID.ServerID.AsByte==6,"reset client receives authoritative host ID through native SetServerID");
   Check(client.PlayerIDPairs.Count==2 && client.PlayerIDPairs[new PID(6)].UnderlyingID=="10","native broadcast rebuilds both client peer mappings");
   SteamLayer.EmitEntry(entered);Check(Networking.Networking.Queue.Count==0,"client never reannounces host-owned identities");
   host=Setup();host.PlayerIDPairs[new PID(7)].Requested=true;SteamLayer.EmitEntry(entered);
   Check(Networking.Networking.Queue.Count==0,"a peer whose object handshake already started is unchanged");
   host.PlayerIDPairs[new PID(7)].Requested=false;host.PlayerIDPairs[new PID(7)].Sent=true;SteamLayer.EmitEntry(entered);
   Check(Networking.Networking.Queue.Count==0,"a peer that already received object state is unchanged");
   host=Setup();SteamLayer.EmitEntry(Entry(100,20,1));SteamLayer.EmitEntry(Entry(99,10,1));SteamLayer.EmitEntry(Entry(99,30,1));SteamLayer.EmitEntry(Entry(99,20,2));
   Check(Networking.Networking.Queue.Count==0,"other lobbies, self, absent accounts and departure events cannot reannounce IDs");
   host.Offline=true;SteamLayer.EmitEntry(entered);host.Offline=false;
   Plugin.Settings.EnableOnlineWorkshopInjection=false;SteamLayer.EmitEntry(entered);Plugin.Settings.EnableOnlineWorkshopInjection=true;
   MapId="";SteamLayer.EmitEntry(entered);MapId="12345";
   Check(Networking.Networking.Queue.Count==0,"offline and non-Workshop behavior remains native");
   SteamMatchmaking.Members.Remove(new CSteamID(20));SteamLayer.EmitEntry(entered);
   Check(Networking.Networking.Queue.Count==0 && host.PlayerIDPairs.Count==1,"a stale entry for a departed peer follows native cleanup without reannouncement");
   SteamMatchmaking.Members.Add(new CSteamID(20));host=Setup();PID.ServerHasBeenSet=false;SteamLayer.EmitEntry(entered);
   Check(Networking.Networking.Queue.Count==0,"host identity must already be established before reannouncement");
   host=Setup();host.PlayerIDPairs.Remove(new PID(7));SteamLayer.EmitEntry(entered);
   Check(Networking.Networking.Queue.Count==0,"unknown accounts are left to native first-contact allocation");
   host.ReceiveContact(new CSteamID(20));
   Check(Networking.Networking.Queue.Count==3 && PID.allocatedIDs==9,"first-time entry still allocates and broadcasts through the native path");
   _harmony.UnpatchAll(_harmony.Id);
   Console.WriteLine("PASS "+Checks+" Workshop rejoin player-ID checks (native methods, mocked transport)");
  }
 }
}
'@
$fixture = $fixture.Replace('__CONNECTION_METHODS__', ($connectionMethods -join "`r`n"))
$fixture = $fixture.Replace('__STEAM_METHODS__', ($steamMethods -join "`r`n"))
$fixture = $fixture.Replace('__FIRST_CONTACT__', $contact.Value)
$fixture = $fixture.Replace('__CLEAR_DISCONNECTED__', $clearDisconnected)
$fixturePath = Join-Path $outputDirectory 'WorkshopRejoinPlayerIdsFixture.cs'
$outputPath = Join-Path $outputDirectory 'WorkshopRejoinPlayerIdsFixture.exe'
$harmonyCopy = Join-Path $outputDirectory '0Harmony.dll'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
try {
    [IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    Copy-Item -LiteralPath $harmonyPath -Destination $harmonyCopy -Force
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /optimize- /target:exe "/reference:$harmonyPath" "/out:$outputPath" $fixturePath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorkshopSteamRejoin.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Workshop rejoin player-ID fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Workshop rejoin player-ID regression failed.' }
}
finally {
    Remove-Item -LiteralPath $fixturePath, $outputPath, $harmonyCopy -Force -ErrorAction SilentlyContinue
    if (@(Get-ChildItem -Force -LiteralPath $outputDirectory).Count -eq 0) {
        Remove-Item -LiteralPath $outputDirectory
    }
}
