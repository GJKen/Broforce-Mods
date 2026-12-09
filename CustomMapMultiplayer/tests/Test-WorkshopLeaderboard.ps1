param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\WorkshopLeaderboard.cs')
$fixture = @'
namespace UnityEngine { public static class Time { public static float realtimeSinceStartup; } }
namespace CustomMapMultiplayer { internal static class DiagnosticLog { internal static void Warning(string message) {} } }
namespace Steamworks {
 public struct CSteamID {
  public ulong m_SteamID; public CSteamID(ulong id) { m_SteamID=id; }
  public static bool operator ==(CSteamID a,CSteamID b){return a.m_SteamID==b.m_SteamID;}
  public static bool operator !=(CSteamID a,CSteamID b){return !(a==b);}
  public override bool Equals(object o){return o is CSteamID && this==(CSteamID)o;}
  public override int GetHashCode(){return m_SteamID.GetHashCode();}
 }
 public struct SteamLeaderboard_t {
  public ulong m_SteamLeaderboard;
  public static bool operator ==(SteamLeaderboard_t a,SteamLeaderboard_t b){return a.m_SteamLeaderboard==b.m_SteamLeaderboard;}
  public static bool operator !=(SteamLeaderboard_t a,SteamLeaderboard_t b){return !(a==b);}
  public override bool Equals(object o){return o is SteamLeaderboard_t && this==(SteamLeaderboard_t)o;}
  public override int GetHashCode(){return m_SteamLeaderboard.GetHashCode();}
 }
 public struct SteamAPICall_t {public ulong m_SteamAPICall;}
 public struct SteamLeaderboardEntries_t {}
 public struct LeaderboardEntry_t {public CSteamID m_steamIDUser; public int m_nGlobalRank,m_nScore;}
 public struct LeaderboardFindResult_t {public byte m_bLeaderboardFound;public SteamLeaderboard_t m_hSteamLeaderboard;}
 public struct LeaderboardScoresDownloaded_t {public SteamLeaderboard_t m_hSteamLeaderboard;public SteamLeaderboardEntries_t m_hSteamLeaderboardEntries;public int m_cEntryCount;}
 public struct PersonaStateChange_t {public ulong m_ulSteamID;}
 public enum ELeaderboardDataRequest {k_ELeaderboardDataRequestGlobal,k_ELeaderboardDataRequestFriends,k_ELeaderboardDataRequestGlobalAroundUser}
 public sealed class CallResult<T> {
  public static CallResult<T> Active;
  public static bool Dispatching;
  private Action<T,bool> callback;
  public static CallResult<T> Create(Action<T,bool> callback){return new CallResult<T>{callback=callback};}
  public void Set(SteamAPICall_t call,Action<T,bool> unused){if(Dispatching)throw new Exception("Re-registering a running native callback");Active=this;}
  public void Cancel(){if(Dispatching)throw new Exception("Unregistering a running native callback");if(ReferenceEquals(Active,this))Active=null;}
  public static void Deliver(T value,bool failure){var target=Active;Dispatching=true;try{target.callback(value,failure);}finally{Dispatching=false;if(ReferenceEquals(Active,target))Active=null;}}
 }
 public sealed class Callback<T> {
  public static int Unregistered;
  public static Callback<T> Create(Action<T> callback){return new Callback<T>();}
  public void Unregister(){Unregistered++;}
 }
 public static class SteamAPI {public static bool IsSteamRunning(){return true;}}
 public static class SteamUser {
  public static CSteamID GetSteamID(){return new CSteamID(9999);}
  public static bool BLoggedOn(){return true;}
 }
 public static class SteamFriends {
  public static bool RequestUserInformation(CSteamID id,bool nameOnly){return false;}
  public static string GetFriendPersonaName(CSteamID id){return "Player "+id.m_SteamID;}
 }
 public static class SteamUserStats {
  public static readonly SteamLeaderboard_t Handle=new SteamLeaderboard_t{m_SteamLeaderboard=1};
  public static List<LeaderboardEntry_t> Global=new List<LeaderboardEntry_t>(),Friends=new List<LeaderboardEntry_t>(),Self=new List<LeaderboardEntry_t>();
  public static List<LeaderboardEntry_t> Pending;
  public static int Downloads,AroundDownloads,Start,End;
  public static string Board,Request;
  private static SteamAPICall_t Call(){return new SteamAPICall_t{m_SteamAPICall=1};}
  public static SteamAPICall_t FindLeaderboard(string board){Board=board;return Call();}
  public static int GetLeaderboardEntryCount(SteamLeaderboard_t handle){return 100;}
  public static SteamAPICall_t DownloadLeaderboardEntries(SteamLeaderboard_t handle,ELeaderboardDataRequest kind,int start,int end){
   if(CallResult<LeaderboardScoresDownloaded_t>.Dispatching||CallResult<LeaderboardFindResult_t>.Dispatching)throw new Exception("Download issued inside native callback");
   Downloads++;Start=start;End=end;
   Request=kind==ELeaderboardDataRequest.k_ELeaderboardDataRequestFriends?"friends":kind==ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobalAroundUser?"self":"global";
   if(Request=="self")AroundDownloads++;
   Pending=Request=="friends"?new List<LeaderboardEntry_t>(Friends):Request=="self"?new List<LeaderboardEntry_t>(Self):Global.FindAll(e=>e.m_nGlobalRank>=start&&e.m_nGlobalRank<=end);
   return Call();
  }
  public static SteamAPICall_t DownloadLeaderboardEntriesForUsers(SteamLeaderboard_t handle,CSteamID[] users,int count){
   throw new Exception("Do not use the user-array API for local-user queries");
  }
  public static bool GetDownloadedLeaderboardEntry(SteamLeaderboardEntries_t handle,int index,out LeaderboardEntry_t entry,int[] details,int count){entry=Pending[index];return true;}
  public static void Found(){CallResult<LeaderboardFindResult_t>.Deliver(new LeaderboardFindResult_t{m_bLeaderboardFound=1,m_hSteamLeaderboard=Handle},false);}
  public static void Complete(){CallResult<LeaderboardScoresDownloaded_t>.Deliver(new LeaderboardScoresDownloaded_t{m_hSteamLeaderboard=Handle,m_cEntryCount=Pending.Count},false);}
 }
}
public static class WorkshopLeaderboardFixture {
 static int checks;
 static void Check(bool condition,string message){checks++;if(!condition)throw new Exception(message);}
 static Steamworks.LeaderboardEntry_t Entry(int rank,ulong id){return new Steamworks.LeaderboardEntry_t{m_nGlobalRank=rank,m_nScore=rank*100,m_steamIDUser=new Steamworks.CSteamID(id)};}
 public static void Run(){
  for(int rank=1;rank<=100;rank++)Steamworks.SteamUserStats.Global.Add(Entry(rank,rank==83?9999UL:(ulong)rank));
  for(int rank=90;rank>=2;rank-=2)Steamworks.SteamUserStats.Friends.Add(Entry(rank,(ulong)rank));
  Steamworks.SteamUserStats.Self.Add(Entry(83,9999));
  var model=new CustomMapMultiplayer.WorkshopLeaderboard();
  model.Load(42);Check(Steamworks.SteamUserStats.Board=="42TIME","wrong board name");
  Steamworks.SteamUserStats.Found();
  Check(Steamworks.SteamUserStats.Downloads==0,"find callback must only queue the initial download");model.Update();
  Check(Steamworks.SteamUserStats.Request=="global"&&Steamworks.SteamUserStats.Start==1&&Steamworks.SteamUserStats.End==20,"global page range");
  Steamworks.SteamUserStats.Complete();Check(model.Rows.Count==20&&model.PageCount==5,"initial global page");
  model.SetFriendsOnly(true);model.Update();Check(Steamworks.SteamUserStats.Request=="friends","friends scope must use Steam friends query");
  Steamworks.SteamUserStats.Complete();Check(Steamworks.SteamUserStats.Request=="friends"&&model.Status==CustomMapMultiplayer.LeaderboardStatus.Loading,"friend callback must defer the self request");
  model.Update();Check(Steamworks.SteamUserStats.Request=="self"&&Steamworks.SteamUserStats.Start==0&&Steamworks.SteamUserStats.End==0,"include local user using around-user query");
  Steamworks.SteamUserStats.Complete();Check(model.TotalCount==46&&model.PageCount==3,"friend count must not use global total");
  Check(model.Rows.Count==20&&model.Rows[0].m_nGlobalRank==2&&model.Rows[19].m_nGlobalRank==40,"friends must keep global rank order");
  int downloads=Steamworks.SteamUserStats.Downloads;
  model.RequestPage(2);Check(model.Rows.Count==20&&model.Rows[0].m_nGlobalRank==42,"second friend page");
  model.RequestPage(Int32.MaxValue);Check(model.Page==3&&model.Rows.Count==6,"last friend page boundary");
  Check(model.Rows[1].m_nGlobalRank==83&&model.Rows[1].m_steamIDUser==Steamworks.SteamUser.GetSteamID(),"self rank must remain global");
  model.RequestPage(1);model.LocateUser();Check(model.Page==3,"locate self in friend pages");
  Check(Steamworks.SteamUserStats.Downloads==downloads,"cached friend pagination must not issue global requests");
  model.RequestPage(-1);Check(model.Page==1&&model.Names.Count==20,"first-page clamp and name snapshot");
  model.SetFriendsOnly(false);model.Update();Steamworks.SteamUserStats.Complete();Check(model.TotalCount==100&&model.Rows[0].m_nGlobalRank==1,"return to global scope");
  model.LocateUser();model.Update();Steamworks.SteamUserStats.Complete();
  Check(Steamworks.SteamUserStats.Request=="self"&&model.Status==CustomMapMultiplayer.LeaderboardStatus.Loading,"locate callback must defer page download");model.Update();
  Check(Steamworks.SteamUserStats.Start==81&&Steamworks.SteamUserStats.End==100,"locate global rank 83");
  Steamworks.SteamUserStats.Complete();Check(model.Page==5&&model.Rows.Exists(e=>e.m_steamIDUser==model.LocalUser),"global self page contents");
  model.SetFriendsOnly(true);
  Steamworks.SteamUserStats.Friends=new List<Steamworks.LeaderboardEntry_t>{Entry(83,9999),Entry(3,3),Entry(15,15)};
  int userDownloads=Steamworks.SteamUserStats.AroundDownloads;
  model.Load(43);Steamworks.SteamUserStats.Found();model.Update();Steamworks.SteamUserStats.Complete();
  Check(model.FriendsOnly&&model.TotalCount==3&&model.Rows.Count==3,"map switch must invalidate friend cache and keep scope");
  Check(Steamworks.SteamUserStats.AroundDownloads==userDownloads,"do not duplicate self included by Steam");
  Steamworks.SteamUserStats.Friends.Clear();Steamworks.SteamUserStats.Self.Clear();
  model.Load(44);Steamworks.SteamUserStats.Found();model.Update();Steamworks.SteamUserStats.Complete();model.Update();Steamworks.SteamUserStats.Complete();
  Check(model.Status==CustomMapMultiplayer.LeaderboardStatus.Ready&&model.TotalCount==0&&model.Rows.Count==0&&model.PageCount==1,"empty friends leaderboard");
  model.LocateUser();Check(model.Status==CustomMapMultiplayer.LeaderboardStatus.Unranked,"unranked local user");
  model.SetFriendsOnly(false);model.Update();Steamworks.SteamUserStats.Complete();Check(model.TotalCount==100,"empty friend scope must not hide global scores");
  model.LocateUser();model.Update();Steamworks.SteamUserStats.Complete();Check(model.Status==CustomMapMultiplayer.LeaderboardStatus.Unranked,"global locate without a score");
  Steamworks.SteamUserStats.Self.Add(Entry(1,123));model.LocateUser();model.Update();Steamworks.SteamUserStats.Complete();
  Check(model.Status==CustomMapMultiplayer.LeaderboardStatus.Unranked,"never locate a different user returned by the server");
  model.Load(45);Steamworks.SteamUserStats.Found();model.Update();UnityEngine.Time.realtimeSinceStartup=16;model.Update();
  Check(model.Status==CustomMapMultiplayer.LeaderboardStatus.TimedOut&&Steamworks.CallResult<Steamworks.LeaderboardScoresDownloaded_t>.Active==null,"cancel timed-out query");
  downloads=Steamworks.SteamUserStats.Downloads;model.LocateUser();model.Close();model.Update();
  Check(Steamworks.SteamUserStats.Downloads==downloads,"closing must cancel a queued download");
  Check(Steamworks.Callback<Steamworks.PersonaStateChange_t>.Unregistered==1,"release name callback");
  Console.WriteLine("PASS: "+checks+" production leaderboard checks with simulated Steam replies; no game or live Steam API used.");
 }
}
'@
Add-Type -TypeDefinition ($source + [Environment]::NewLine + $fixture)
[WorkshopLeaderboardFixture]::Run()
