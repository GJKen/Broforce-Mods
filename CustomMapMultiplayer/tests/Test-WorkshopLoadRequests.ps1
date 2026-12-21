param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$sourceRoot = Join-Path (Split-Path -Parent $projectRoot) 'Broforce_src\Broforce-Source'
[xml]$props = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'LocalBroforcePath.props')
$harmonyPath = Join-Path $props.Project.PropertyGroup.UnityModManagerPath '0Harmony.dll'
$outputDirectory = Join-Path $projectRoot 'materials\workshop-subscription\test-load-requests'
$cacheRoot = Join-Path $outputDirectory 'offline-cache'
$previousCacheRoot = $env:CMM_WORKSHOP_CACHE_ROOT
$env:CMM_WORKSHOP_CACHE_ROOT = $cacheRoot

function Get-SteamLoadMethodText([string]$signature) {
    $source = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $sourceRoot 'SteamController.cs')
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
    return '[MethodImpl(MethodImplOptions.NoInlining)]' + "`n" + $source.Substring($start, $end - $start)
}
$nativeMethods = @(
    'public static void LoadLevel(',
    'private static void Cloud_CloudGetPublishedFileDetailsResult(',
    'private static void Cloud_CloudDownloadUGCResult(',
    'private static void OnLevelLoadComplete('
) | ForEach-Object { Get-SteamLoadMethodText $_ }

$fixture = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Steamworks;
namespace Steamworks {
 public struct PublishedFileId_t { public ulong m_PublishedFileId; public PublishedFileId_t(ulong id) { m_PublishedFileId=id; } }
 public struct UGCHandle_t { public ulong m_UGCHandle; public UGCHandle_t(ulong id) { m_UGCHandle=id; } }
 public enum EResult { k_EResultOK=1, k_EResultTimeout=16, k_EResultFileNotFound=9 }
 public enum EUGCReadAction { k_EUGCRead_ContinueReadingUntilFinished }
 public struct RemoteStorageGetPublishedFileDetailsResult_t { public PublishedFileId_t m_nPublishedFileId; public UGCHandle_t m_hFile; public EResult m_eResult; }
 public struct RemoteStorageDownloadUGCResult_t { public UGCHandle_t m_hFile; public EResult m_eResult; public int m_nSizeInBytes; }
 // Match the installed SDK's OnRunCallResult. The handle remains active during
 // the delegate, then is cleared only if that delegate did not replace it.
 public class CallResult<T> {
  public delegate void APIDispatchDelegate(T value,bool ioFailure);
  private APIDispatchDelegate callback; private bool Dispatching;
  public int Active,Cancelled,CancelledDuringDispatch;
  public CallResult(APIDispatchDelegate callback) { this.callback=callback; }
  public void Set(int call,APIDispatchDelegate replacement) { Cancel();Active=call;if(replacement!=null)callback=replacement; }
  public void Cancel() { if(Active!=0) { Cancelled++;if(Dispatching)CancelledDuringDispatch++; } Active=0; }
  public void Deliver(int call,T value,bool ioFailure) {
   if(call!=Active || call==0)return;
   Dispatching=true;
   try { callback(value,ioFailure); }
   finally { Dispatching=false;if(call==Active)Active=0; }
  }
 }
 public static class SteamRemoteStorage {
  public static int DetailsRequests,DownloadRequests,Reads,NextCall;
  public static byte[] ReadBytes=new byte[]{1,2,3,4};
  public static int GetPublishedFileDetails(PublishedFileId_t id,uint age) { DetailsRequests++;return ++NextCall; }
  public static int UGCDownload(UGCHandle_t file,uint priority) { DownloadRequests++;return ++NextCall; }
  public static int UGCRead(UGCHandle_t file,byte[] bytes,int length,uint offset,EUGCReadAction action) {
   Reads++;for(int i=0;i<length&&i<ReadBytes.Length;i++)bytes[i]=ReadBytes[i];return length;
  }
 }
}
public class Campaign { public int Length=1; public string name="fixture"; }
public class FrpDirectLayer {}
public static class Connect { public static object Layer; }
public static class FileIO {
 public static Campaign NextCampaign=new Campaign();
 public static bool MutateOnLoad;
 public static string CacheRoot=Environment.GetEnvironmentVariable("CMM_WORKSHOP_CACHE_ROOT");
 public static string GetLevelsPath(bool binary) { return CacheRoot; }
 public static Campaign LoadCampaignBytes(byte[] bytes,bool a,bool b) {
  if(MutateOnLoad && bytes.Length>0)bytes[0]=0;
  return NextCampaign;
 }
}
public class GameState { public static GameState Instance=new GameState(); public string customLevelID; }
public static class LevelSelectionController { public static Campaign currentCampaign; public static void DmRotationLevelLoadComplete(Campaign campaign) {} }
public static class SteamController {
 private static CallResult<RemoteStorageGetPublishedFileDetailsResult_t> getPublishedFileDetailsCallResult;
 private static CallResult<RemoteStorageDownloadUGCResult_t> downloadPublishedFileResult;
 private static bool loadingDMRotationLevel; public static UGCHandle_t currentlyDownloading;
 public enum DownloadProgress { Idle,RetrieveDetails,Downloading }
 public static DownloadProgress downloadProgress;
 public static event Action<Campaign> LevelLoadCompleteEvent;
 public static bool SteamEnabled=true;
 public static bool IsSteamEnabled() { return SteamEnabled; }
 private static void Init() {
  if(getPublishedFileDetailsCallResult!=null)return;
  getPublishedFileDetailsCallResult=new CallResult<RemoteStorageGetPublishedFileDetailsResult_t>(Cloud_CloudGetPublishedFileDetailsResult);
  downloadPublishedFileResult=new CallResult<RemoteStorageDownloadUGCResult_t>(Cloud_CloudDownloadUGCResult);
 }
 __NATIVE_METHODS__
 public static CallResult<RemoteStorageGetPublishedFileDetailsResult_t> Details { get { return getPublishedFileDetailsCallResult; } }
 public static CallResult<RemoteStorageDownloadUGCResult_t> Download { get { return downloadPublishedFileResult; } }
 public static void Complete(Campaign campaign) { OnLevelLoadComplete(campaign); }
 public static void Reset() { Init();Details.Cancel();Download.Cancel();Details.Cancelled=Download.Cancelled=Details.CancelledDuringDispatch=Download.CancelledDuringDispatch=0;LevelLoadCompleteEvent=null;downloadProgress=DownloadProgress.Idle; }
}
namespace CustomMapMultiplayer {
 internal enum WorkshopMapLocalState { NotInstalled,InstalledReadable,CampaignUnreadable }
 internal static class DiagnosticLog {
  public static List<string> Warnings=new List<string>();
  public static void Warning(string value) { Warnings.Add(value); }
  public static void Trace(string value) {} public static void Info(string value) {} public static void InfoFileOnly(string value) {}
 }
 internal static class Plugin { public static List<ulong> Used=new List<ulong>(); public static void RecordWorkshopMapUsage(ulong id) { Used.Add(id); } }
 internal static partial class HarmonyDiagnostics {
  private static Harmony _harmony=new Harmony("cmm.workshop-load-regression");
  private static bool _nativeMainMenuExitPending,Online=true; private static int Checks;
  private static bool IsWorkshopOnlineSession() { return Online; }
  private static MethodInfo GetPatchMethod(string name) { return AccessTools.Method(typeof(HarmonyDiagnostics),name,null,null); }
  private static object GetFieldOrPropertyValue(object value,string name) { var field=AccessTools.Field(value.GetType(),name);return field==null?null:field.GetValue(value); }
  private static void Check(bool value,string message) { if(!value)throw new Exception(message);Checks++;Console.WriteLine("PASS "+message); }
  private static void Load(ulong id,int frames) { for(int i=0;i<frames;i++)SteamController.LoadLevel(new PublishedFileId_t(id)); }
  private static void Reset() {
   ClearWorkshopLoadRequest();SteamController.Reset();Online=true;_nativeMainMenuExitPending=false;
   Connect.Layer=null;SteamController.SteamEnabled=true;
   FileIO.MutateOnLoad=false;SteamRemoteStorage.ReadBytes=new byte[]{1,2,3,4};
   SteamRemoteStorage.DetailsRequests=SteamRemoteStorage.DownloadRequests=SteamRemoteStorage.Reads=0;
   FileIO.NextCampaign=new Campaign();LevelSelectionController.currentCampaign=null;Plugin.Used.Clear();DiagnosticLog.Warnings.Clear();
  }
  private static void Expire() { _workshopLoadNextAttemptUtc=DateTime.UtcNow.AddSeconds(-1); }
  private static RemoteStorageGetPublishedFileDetailsResult_t DetailsValue(ulong id,EResult result) {
   return new RemoteStorageGetPublishedFileDetailsResult_t{m_nPublishedFileId=new PublishedFileId_t(id),m_hFile=new UGCHandle_t(id+1000),m_eResult=result};
  }
  private static void Details(ulong id,EResult result,bool io) { SteamController.Details.Deliver(SteamController.Details.Active,DetailsValue(id,result),io); }
  private static RemoteStorageDownloadUGCResult_t DownloadValue(ulong id,EResult result) { return new RemoteStorageDownloadUGCResult_t{m_hFile=new UGCHandle_t(id+1000),m_eResult=result,m_nSizeInBytes=4}; }
  private static void Download(ulong id,EResult result,bool io) { SteamController.Download.Deliver(SteamController.Download.Active,DownloadValue(id,result),io); }
  public static void Main() {
   Reset();Load(10,1);int first=SteamController.Details.Active;Load(10,100);
   Check(SteamRemoteStorage.DetailsRequests==101,"baseline replaces the native details registration on each loading frame");
   SteamController.Details.Deliver(first,DetailsValue(10,EResult.k_EResultOK),false);
   Check(SteamRemoteStorage.DownloadRequests==0,"baseline loses a completion delivered for an earlier request");
   Reset();PatchWorkshopLoadCache();
   Check(Harmony.GetPatchInfo(AccessTools.Method(typeof(SteamController),"LoadLevel",null,null)).Prefixes.Count==1,"actual Harmony load prefix is installed");
   Check(Harmony.GetPatchInfo(AccessTools.Method(typeof(SteamController),"Cloud_CloudDownloadUGCResult",null,null)).Prefixes.Count==1,"actual Harmony download prefix is installed");
   Check(Harmony.GetPatchInfo(AccessTools.Method(typeof(SteamController),"Cloud_CloudDownloadUGCResult",null,null)).Transpilers.Count==1,"actual UGCRead capture transpiler is installed");
   Load(10,5411);
   Check(SteamRemoteStorage.DetailsRequests==1 && SteamController.Details.Cancelled==0,"5411 repeated loading frames preserve one details request");
   Check(_workshopLoadNextAttemptUtc>DateTime.UtcNow.AddSeconds(119),"details request receives the 120 second timeout");
   Details(10,EResult.k_EResultOK,false);Load(10,5411);
   Check(SteamRemoteStorage.DownloadRequests==1 && SteamRemoteStorage.DetailsRequests==1,"download stage preserves its callback while loading frames continue");
   Check(SteamController.downloadProgress==SteamController.DownloadProgress.Downloading,"native download progress remains active");
   Download(10,EResult.k_EResultOK,false);
   Check(SteamRemoteStorage.Reads==1 && !_workshopLoadRequestPending && Plugin.Used.Count==1 && Plugin.Used[0]==10,"native campaign parsing completes and records successful map usage");
   Check(SteamController.Download.CancelledDuringDispatch==0 && SteamController.Download.Active==0,"success never unregisters the executing callback and the SDK releases its handle after return");

   Reset();Load(10,1);Details(10,EResult.k_EResultFileNotFound,false);Load(10,100);
   Check(SteamRemoteStorage.DownloadRequests==0 && SteamRemoteStorage.DetailsRequests==1,"details error never starts a download and repeated frames respect cooldown");
   Check(SteamController.Details.CancelledDuringDispatch==0 && SteamController.Details.Active==0,"details failure leaves executing callback cleanup to the SDK");
   Check(DiagnosticLog.Warnings[0].Contains("k_EResultFileNotFound") && _workshopLoadNextAttemptUtc>DateTime.UtcNow.AddSeconds(2),"details error preserves the actual result and three second retry interval");
   Expire();Load(10,100);Check(SteamRemoteStorage.DetailsRequests==2,"expired failure cooldown permits exactly one retry");
   Reset();Load(10,1);Details(0,EResult.k_EResultOK,true);
   Check(!_workshopLoadRequestPending && SteamRemoteStorage.DownloadRequests==0,"details I/O failure handles the default callback payload");
   Reset();Load(10,1);Details(10,EResult.k_EResultOK,false);Download(10,EResult.k_EResultTimeout,false);Load(10,100);
   Check(SteamRemoteStorage.Reads==0 && Plugin.Used.Count==0 && SteamRemoteStorage.DetailsRequests==1,"failed download is not parsed or recorded and does not retry every frame");
   Check(SteamController.Download.CancelledDuringDispatch==0 && SteamController.Download.Active==0,"download failure leaves executing callback cleanup to the SDK");
   Check(DiagnosticLog.Warnings[0].Contains("k_EResultTimeout"),"download timeout exposes the Steam error result");
   Reset();Load(10,1);Details(10,EResult.k_EResultOK,false);Download(0,EResult.k_EResultOK,true);
   Check(!_workshopLoadRequestPending && SteamRemoteStorage.Reads==0,"download I/O failure does not parse empty content");
   Reset();Load(10,1);Details(10,EResult.k_EResultOK,false);FileIO.NextCampaign=null;
   SteamController.LevelLoadCompleteEvent+=delegate(Campaign campaign) { Load(10,1); };
   Download(10,EResult.k_EResultOK,false);
   Check(SteamRemoteStorage.DetailsRequests==1 && !_workshopLoadRequestPending && Plugin.Used.Count==0,"null campaign establishes cooldown before reentrant completion listeners run");
   Check(SteamController.Download.CancelledDuringDispatch==0,"null campaign does not unregister its executing download callback");
   Reset();Load(10,1);Details(10,EResult.k_EResultOK,false);
   SteamController.LevelLoadCompleteEvent+=delegate(Campaign campaign) { Load(20,1); };
   Download(10,EResult.k_EResultOK,false);
   Check(_workshopLoadRequestPending && _workshopLoadRequestId==20 && SteamController.Details.Active!=0,"success cleanup cannot erase a new request started by a completion listener");
   Check(SteamController.Download.CancelledDuringDispatch==0,"reentrant completion preserves the native download dispatch lifetime");

   Reset();Load(10,1);first=SteamController.Details.Active;Expire();Load(10,100);
   Check(SteamRemoteStorage.DetailsRequests==2 && SteamController.Details.Cancelled==1,"details timeout cancels the old callback before one retry");
   SteamController.Details.Deliver(first,DetailsValue(10,EResult.k_EResultOK),false);
   Check(SteamRemoteStorage.DownloadRequests==0,"canceled details request cannot start a late download");
   Details(10,EResult.k_EResultOK,false);int oldDownload=SteamController.Download.Active;Expire();Load(10,1);
   Check(SteamRemoteStorage.DetailsRequests==3 && SteamController.Download.Active==0,"download timeout cancels the old download registration before retrying details");
   SteamController.Download.Deliver(oldDownload,DownloadValue(10,EResult.k_EResultOK),false);
   Check(SteamRemoteStorage.Reads==0 && _workshopLoadRequestPending,"canceled download cannot complete a newer request");
   Reset();Load(10,1);Details(10,EResult.k_EResultOK,false);oldDownload=SteamController.Download.Active;Load(20,1);
   Check(_workshopLoadRequestId==20 && SteamController.Download.Active==0 && SteamRemoteStorage.DetailsRequests==2,"map change cancels old download and immediately requests the new map");
   SteamController.Download.Deliver(oldDownload,DownloadValue(10,EResult.k_EResultOK),false);
   Check(Plugin.Used.Count==0,"late completion from a canceled map cannot enter history");
   Reset();Load(10,1);Details(10,EResult.k_EResultFileNotFound,false);Load(20,1);
   Check(_workshopLoadRequestPending && _workshopLoadRequestId==20,"failure cooldown does not delay a different map");
   Reset();Load(10,1);ClearWorkshopLoadRequest();
   Check(SteamController.Details.Active==0 && _workshopLoadRequestId==0 && _workshopLoadNextAttemptUtc==DateTime.MinValue,"leave, switch and injection cleanup release callback and retry state");
   Load(10,1);Check(SteamRemoteStorage.DetailsRequests==2,"new session can immediately load the same map");
   Reset();Load(10,1);_nativeMainMenuExitPending=true;Load(10,1);
   Check(SteamRemoteStorage.DetailsRequests==1 && SteamController.Details.Active==0 && !_workshopLoadRequestPending,"pending native menu exit cancels and blocks stale map loads");
   Check(!WorkshopPublishedFileDetailsPrefix(DetailsValue(10,EResult.k_EResultOK),false) && !WorkshopDownloadResultPrefix(DownloadValue(10,EResult.k_EResultOK),false),"native menu exit continues blocking both late callback stages");
   Reset();Load(10,1);_nativeMainMenuExitPending=true;Details(10,EResult.k_EResultOK,false);
   Check(SteamController.Details.CancelledDuringDispatch==0 && SteamRemoteStorage.DownloadRequests==0,"menu-exit details callback returns without unregistering itself");
   Reset();Load(10,1);Details(10,EResult.k_EResultOK,false);_nativeMainMenuExitPending=true;Download(10,EResult.k_EResultOK,false);
   Check(SteamController.Download.CancelledDuringDispatch==0 && SteamRemoteStorage.Reads==0,"menu-exit download callback returns without unregistering itself");
   Reset();Online=false;Load(10,10);Details(10,EResult.k_EResultOK,false);Download(10,EResult.k_EResultOK,false);
   Check(SteamRemoteStorage.DetailsRequests==10 && SteamRemoteStorage.Reads==1 && Plugin.Used.Count==0,"offline and non-Workshop native loading remains unchanged");
   Reset();Load(0,2);Check(SteamRemoteStorage.DetailsRequests==2 && !_workshopLoadRequestPending,"zero map ID is outside the Workshop request guard");
   Reset();Load(10,1);Details(20,EResult.k_EResultOK,false);
   Check(SteamRemoteStorage.DownloadRequests==0,"details for a different map are rejected");
   Reset();Load(10,1);Details(10,EResult.k_EResultOK,false);Download(20,EResult.k_EResultOK,false);
   Check(SteamRemoteStorage.Reads==0 && _workshopLoadRequestPending,"successful download for a different UGC handle is rejected");
   Reset();Load(10,1);Details(10,EResult.k_EResultOK,false);Download(10,EResult.k_EResultTimeout,false);
   UpdateWorkshopLoadRequest();Check(SteamRemoteStorage.DetailsRequests==1,"Update respects failure cooldown without relying on a Fader");
   Expire();UpdateWorkshopLoadRequest();UpdateWorkshopLoadRequest();
   Check(SteamRemoteStorage.DetailsRequests==2 && _workshopLoadRequestPending,"Update retries a failed late-join download exactly once without a Fader");
   Reset();Load(10,1);Expire();UpdateWorkshopLoadRequest();
   Check(SteamRemoteStorage.DetailsRequests==2 && SteamController.Details.Cancelled==1,"Update retries and cancels a timed-out request outside native callback dispatch");
   Reset();Load(10,1);Details(10,EResult.k_EResultTimeout,false);GameState.Instance.customLevelID="20";Expire();UpdateWorkshopLoadRequest();
   Check(_workshopLoadRequestId==0 && SteamRemoteStorage.DetailsRequests==1,"Update cancels a retry whose map identity has changed");
   Reset();Load(10,1);Details(10,EResult.k_EResultTimeout,false);Online=false;Expire();UpdateWorkshopLoadRequest();
   Check(_workshopLoadRequestId==0 && SteamRemoteStorage.DetailsRequests==1,"Update never restarts a load after leaving the Workshop session");
   Reset();Load(10,1);Details(10,EResult.k_EResultTimeout,false);LevelSelectionController.currentCampaign=new Campaign();Expire();UpdateWorkshopLoadRequest();
   Check(_workshopLoadRequestId==0 && SteamRemoteStorage.DetailsRequests==1,"Update cancels a retry when the campaign is already available");
   Reset();
   var original=new byte[]{9,8,7,6};SteamRemoteStorage.ReadBytes=(byte[])original.Clone();FileIO.MutateOnLoad=true;
   Load(700,1);Details(700,EResult.k_EResultOK,false);Download(700,EResult.k_EResultOK,false);
   Check(!_workshopLoadRequestPending && Plugin.Used.Count==1 && Plugin.Used[0]==700,"native UGC download and successful campaign completion reach the cache hook");
   var saved=File.ReadAllBytes(GetOfflineWorkshopPath(700));
   Check(saved.Length==original.Length && saved[0]==9 && saved[1]==8 && saved[2]==7 && saved[3]==6,"cache retains original UGC bytes before parser mutation");
   FileIO.NextCampaign=new Campaign();
   Campaign parsed;
   Check(TryLoadOfflineWorkshopCampaign(700,out parsed) && object.ReferenceEquals(parsed,FileIO.NextCampaign),"offline cache parses the saved campaign bytes");
   Connect.Layer=new FrpDirectLayer();SteamController.SteamEnabled=false;
   Check(GetWorkshopMapLocalState(new PublishedFileId_t(700))==WorkshopMapLocalState.InstalledReadable,"offline cache reports a readable local map");
   FileIO.NextCampaign=null;
   Check(GetWorkshopMapLocalState(new PublishedFileId_t(700))==WorkshopMapLocalState.CampaignUnreadable,"unreadable cached bytes retain an unreadable state");
   FileIO.NextCampaign=new Campaign();Reset();Connect.Layer=new FrpDirectLayer();SteamController.SteamEnabled=false;
   SteamController.LevelLoadCompleteEvent+=delegate(Campaign campaign) { LevelSelectionController.currentCampaign=campaign; };
   Check(!WorkshopSteamLoadLevelPrefix(new PublishedFileId_t(700)) && !_workshopLoadRequestPending &&
    LevelSelectionController.currentCampaign!=null && Plugin.Used.Count==1 && Plugin.Used[0]==700 &&
    SteamRemoteStorage.DetailsRequests==0,"offline map load completes from cache without a Steam request");
   Reset();SteamRemoteStorage.ReadBytes=new byte[]{5,4,3,2};FileIO.NextCampaign=null;
   Load(702,1);Details(702,EResult.k_EResultOK,false);Download(702,EResult.k_EResultOK,false);
   Check(!File.Exists(GetOfflineWorkshopPath(702)) && !_workshopLoadRequestPending &&
    _workshopLoadRequestId==702,"failed native campaign parsing does not create a cache and retains its retry cooldown");
   Reset();Connect.Layer=new FrpDirectLayer();SteamController.SteamEnabled=false;
   Check(!WorkshopSteamLoadLevelPrefix(new PublishedFileId_t(701)) && !_workshopLoadRequestPending &&
    _workshopLoadRequestId==701 && _workshopLoadNextAttemptUtc>DateTime.UtcNow.AddSeconds(2) &&
    SteamRemoteStorage.DetailsRequests==0,"missing offline cache retries locally without entering the native download path");
   Reset();Console.WriteLine("Passed "+Checks+" Workshop load request checks.");
  }
 }
}
'@
$fixture = $fixture.Replace('__NATIVE_METHODS__', ($nativeMethods -join "`n"))
$fixturePath = Join-Path $outputDirectory 'WorkshopLoadFixture.cs'
$outputPath = Join-Path $outputDirectory 'WorkshopLoadFixture.exe'
$harmonyCopy = Join-Path $outputDirectory '0Harmony.dll'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
try {
    [IO.File]::WriteAllText($fixturePath, $fixture, (New-Object Text.UTF8Encoding($false)))
    Copy-Item -LiteralPath $harmonyPath -Destination $harmonyCopy -Force
    $compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v3.5\csc.exe'
    & $compiler /nologo /optimize- /target:exe "/reference:$harmonyPath" "/out:$outputPath" $fixturePath (Join-Path $projectRoot 'src\HarmonyDiagnostics.WorkshopCache.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Workshop load fixture compilation failed.' }
    & $outputPath
    if ($LASTEXITCODE -ne 0) { throw 'Workshop load request regression failed.' }
    $switchSource = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $projectRoot 'src\\HarmonyDiagnostics.WorkshopSwitch.cs')
    $switchMethod = $switchSource.Substring($switchSource.IndexOf('private static void BeginWorkshopMapSwitchProbe('))
    if ($switchMethod.IndexOf('UseOfflineWorkshopContent()', [StringComparison]::Ordinal) -lt 0 -or
        $switchMethod.IndexOf('UseOfflineWorkshopContent()', [StringComparison]::Ordinal) -gt
        $switchMethod.IndexOf('GetWorkshopSubscriptionStatus(numericId)', [StringComparison]::Ordinal)) {
        throw 'Offline Workshop switch preflight does not bypass Steam subscription lookup.'
    }
}
finally {
    Remove-Item -LiteralPath $fixturePath, $outputPath, $harmonyCopy -Force -ErrorAction SilentlyContinue
    if (Test-Path -LiteralPath $cacheRoot) {
        $cacheFullPath = [IO.Path]::GetFullPath($cacheRoot)
        $outputFullPath = [IO.Path]::GetFullPath($outputDirectory)
        if ($cacheFullPath.StartsWith($outputFullPath, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $cacheFullPath -Recurse -Force
        }
    }
    $env:CMM_WORKSHOP_CACHE_ROOT = $previousCacheRoot
    if (@(Get-ChildItem -Force -LiteralPath $outputDirectory).Count -eq 0) {
        Remove-Item -LiteralPath $outputDirectory
    }
}
