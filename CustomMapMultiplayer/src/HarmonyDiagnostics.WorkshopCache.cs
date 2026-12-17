using HarmonyLib;
using Steamworks;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace CustomMapMultiplayer
{
    // 检查 Workshop 本地地图状态、记录最近地图，并保留退出期间的加载保护。
    internal static partial class HarmonyDiagnostics
    {
        private const int WorkshopCacheFolderBufferSize = 4096;
        private const long WorkshopCacheMaxFileBytes = 512L * 1024L * 1024L;
        private const double WorkshopLoadTimeoutSeconds = 120;
        private const double WorkshopLoadRetrySeconds = 3;

        private static bool _workshopLoadRequestPending;
        private static ulong _workshopLoadRequestId;
        private static ulong _workshopLoadRequestHandle;
        private static DateTime _workshopLoadNextAttemptUtc;
        private static FieldInfo _workshopLoadDetailsResultField;
        private static FieldInfo _workshopLoadDownloadResultField;

        private static void PatchWorkshopLoadCache()
        {
            var steamControllerType = AccessTools.TypeByName("SteamController");
            if (steamControllerType == null)
            {
                DiagnosticLog.Warning("Workshop cache patch skipped: SteamController type not found.");
                return;
            }

            var loadLevel = FindStaticMethod(steamControllerType, "LoadLevel", 1);
            var loadPrefix = GetPatchMethod("WorkshopSteamLoadLevelPrefix");
            var detailsMethod = FindStaticMethod(
                steamControllerType,
                "Cloud_CloudGetPublishedFileDetailsResult",
                2);
            var detailsPrefix = GetPatchMethod("WorkshopPublishedFileDetailsPrefix");
            var downloadMethod = FindStaticMethod(steamControllerType, "Cloud_CloudDownloadUGCResult", 2);
            var downloadPrefix = GetPatchMethod("WorkshopDownloadResultPrefix");
            var completionMethod = FindStaticMethod(
                steamControllerType,
                "OnLevelLoadComplete",
                1);
            var completionPrefix = GetPatchMethod("WorkshopLevelLoadCompletePrefix");
            _workshopLoadDetailsResultField = AccessTools.Field(steamControllerType, "getPublishedFileDetailsCallResult");
            _workshopLoadDownloadResultField = AccessTools.Field(steamControllerType, "downloadPublishedFileResult");
            if (loadLevel == null || loadPrefix == null || detailsMethod == null || detailsPrefix == null ||
                downloadMethod == null || downloadPrefix == null || completionMethod == null || completionPrefix == null ||
                _workshopLoadDetailsResultField == null || _workshopLoadDownloadResultField == null)
            {
                DiagnosticLog.Warning("Workshop load guard skipped: native loading methods or call results not found.");
                return;
            }

            try
            {
                // Install completion handling before suppressing repeated requests.
                _harmony.Patch(completionMethod, new HarmonyMethod(completionPrefix), null, null, null);
                _harmony.Patch(detailsMethod, new HarmonyMethod(detailsPrefix), null, null, null);
                _harmony.Patch(downloadMethod, new HarmonyMethod(downloadPrefix), null, null, null);
                _harmony.Patch(loadLevel, new HarmonyMethod(loadPrefix), null, null, null);
                DiagnosticLog.Info("Workshop native loading and duplicate-request guard enabled.");
            }
            catch (Exception exception)
            {
                DiagnosticLog.Warning("Workshop load guard patch failed: " + exception);
            }
        }

        private static MethodInfo FindStaticMethod(Type type, string name, int parameterCount)
        {
            if (type == null)
            {
                return null;
            }

            var methods = type.GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            foreach (var method in methods)
            {
                if (method.Name == name && method.GetParameters().Length == parameterCount)
                {
                    return method;
                }
            }

            return null;
        }

        private static bool WorkshopSteamLoadLevelPrefix(object __0)
        {
            try
            {
                if (_nativeMainMenuExitPending)
                {
                    ClearWorkshopLoadRequest();
                    DiagnosticLog.InfoFileOnly(
                        "Blocked stale SteamController.LoadLevel after online Host departure; native MainMenu is pending.");
                    return false;
                }

                ulong workshopId;
                if (!IsWorkshopOnlineSession() || !TryGetPublishedFileId(__0, out workshopId) || workshopId == 0)
                {
                    ClearWorkshopLoadRequest();
                    return true;
                }

                var now = DateTime.UtcNow;
                // Fader retries every frame. Keep the native CallResult registrations alive
                // until completion or timeout instead of replacing them on every retry.
                if (_workshopLoadRequestId == workshopId && now < _workshopLoadNextAttemptUtc)
                    return false;

                if (_workshopLoadRequestPending && _workshopLoadRequestId == workshopId)
                    DiagnosticLog.Warning("Workshop load request timed out; retrying map " + workshopId + ".");
                ClearWorkshopLoadRequest();
                _workshopLoadRequestPending = true;
                _workshopLoadRequestId = workshopId;
                _workshopLoadNextAttemptUtc = now.AddSeconds(WorkshopLoadTimeoutSeconds);
                DiagnosticLog.InfoFileOnly("Started native Workshop load request for map " + workshopId + ".");
                return true;
            }
            catch (Exception exception)
            {
                DiagnosticLog.Warning("Workshop cache LoadLevel prefix failed; using original load: " + exception);
                ClearWorkshopLoadRequest();
                return true;
            }
        }

        private static bool WorkshopPublishedFileDetailsPrefix(RemoteStorageGetPublishedFileDetailsResult_t __0, bool __1)
        {
            try
            {
                if (_nativeMainMenuExitPending)
                {
                    ResetWorkshopLoadRequestState();
                    DiagnosticLog.InfoFileOnly(
                        "Blocked stale Workshop UGC details callback after online Host departure.");
                    return false;
                }

                if (!_workshopLoadRequestPending)
                    return _workshopLoadRequestId == 0;
                if (__1 || __0.m_eResult != EResult.k_EResultOK)
                {
                    RetryWorkshopLoadRequest("details failed; ioFailure=" + __1 + "; result=" + __0.m_eResult);
                    return false;
                }
                if (__0.m_nPublishedFileId.m_PublishedFileId != _workshopLoadRequestId)
                    return false;

                _workshopLoadRequestHandle = __0.m_hFile.m_UGCHandle;
                _workshopLoadNextAttemptUtc = DateTime.UtcNow.AddSeconds(WorkshopLoadTimeoutSeconds);
                // Preserve the native UGC download, campaign parsing and loading screen.
                return true;
            }
            catch (Exception exception)
            {
                DiagnosticLog.Trace("Legacy Workshop UGC cache probe failed: " + exception.Message);
                return true;
            }
        }

        private static bool WorkshopDownloadResultPrefix(RemoteStorageDownloadUGCResult_t __0, bool __1)
        {
            if (_nativeMainMenuExitPending)
            {
                ResetWorkshopLoadRequestState();
                return false;
            }
            if (!_workshopLoadRequestPending)
                return _workshopLoadRequestId == 0;
            if (__1 || __0.m_eResult != EResult.k_EResultOK)
            {
                RetryWorkshopLoadRequest("download failed; ioFailure=" + __1 + "; result=" + __0.m_eResult);
                return false;
            }
            return __0.m_hFile.m_UGCHandle == _workshopLoadRequestHandle;
        }

        private static void WorkshopLevelLoadCompletePrefix(Campaign __0)
        {
            if (!_workshopLoadRequestPending)
                return;
            if (__0 == null)
            {
                RetryWorkshopLoadRequest("campaign parsing returned null");
                return;
            }
            var workshopId = _workshopLoadRequestId;
            // This runs inside SteamAPI_RunCallbacks. The installed Steamworks SDK
            // releases its call handle after the delegate returns. Do not unregister
            // the executing callback here. Release only our managed request state.
            ResetWorkshopLoadRequestState();
            Plugin.RecordWorkshopMapUsage(workshopId);
        }

        private static void RetryWorkshopLoadRequest(string reason)
        {
            var workshopId = _workshopLoadRequestId;
            ResetWorkshopLoadRequestState();
            _workshopLoadRequestId = workshopId;
            _workshopLoadNextAttemptUtc = DateTime.UtcNow.AddSeconds(WorkshopLoadRetrySeconds);
            SteamController.downloadProgress = SteamController.DownloadProgress.Idle;
            DiagnosticLog.Warning("Workshop map " + workshopId + " " + reason + "; retry in " + WorkshopLoadRetrySeconds + "s.");
        }

        private static void UpdateWorkshopLoadRequest()
        {
            if (_workshopLoadRequestId == 0 || DateTime.UtcNow < _workshopLoadNextAttemptUtc)
                return;
            if (_nativeMainMenuExitPending || !IsWorkshopOnlineSession() ||
                GameState.Instance.customLevelID != _workshopLoadRequestId.ToString() ||
                LevelSelectionController.currentCampaign != null)
            {
                ClearWorkshopLoadRequest();
                return;
            }

            // Late joins can request a campaign without a Fader retry loop.
            // Run retries from Update, after the Steam callback has returned.
            SteamController.LoadLevel(new PublishedFileId_t(_workshopLoadRequestId));
        }

        internal static WorkshopMapLocalState GetWorkshopMapLocalState(object publishedFileId)
        {
            string folder;
            if (!TryGetInstalledWorkshopFolder(publishedFileId, out folder))
            {
                return WorkshopMapLocalState.NotInstalled;
            }

            Campaign campaign;
            return TryLoadCampaignFromFolder(folder, out campaign)
                ? WorkshopMapLocalState.InstalledReadable
                : WorkshopMapLocalState.CampaignUnreadable;
        }

        private static bool TryGetInstalledWorkshopFolder(object publishedFileId, out string folder)
        {
            folder = string.Empty;
            var steamUgcType = AccessTools.TypeByName("Steamworks.SteamUGC");
            var getInstallInfo = steamUgcType == null
                ? null
                : FindStaticMethod(steamUgcType, "GetItemInstallInfo", 5);
            if (getInstallInfo == null || publishedFileId == null)
            {
                return false;
            }

            try
            {
                var arguments = new object[]
                {
                    publishedFileId,
                    (ulong)0,
                    string.Empty,
                    (uint)WorkshopCacheFolderBufferSize,
                    false
                };
                if (!Convert.ToBoolean(getInstallInfo.Invoke(null, arguments)))
                {
                    return false;
                }

                folder = arguments[2] as string;
                return !string.IsNullOrEmpty(folder) && Directory.Exists(folder);
            }
            catch (Exception exception)
            {
                DiagnosticLog.Trace("Installed Workshop cache probe failed: " + exception.Message);
                return false;
            }
        }

        private static bool TryLoadCampaignFromFolder(string folder, out Campaign campaign)
        {
            campaign = null;
            var candidates = new List<string>();
            AddCampaignFiles(folder, "*.bfg", candidates);
            AddCampaignFiles(folder, "*.bfd", candidates);
            AddCampaignFiles(folder, "*.bfc", candidates);
            AddCampaignFiles(folder, "*.bytes", candidates);
            candidates.Sort(StringComparer.OrdinalIgnoreCase);

            foreach (var candidate in candidates)
            {
                try
                {
                    var fileInfo = new FileInfo(candidate);
                    if (!fileInfo.Exists || fileInfo.Length <= 0 ||
                        fileInfo.Length > WorkshopCacheMaxFileBytes)
                    {
                        continue;
                    }

                    var bytes = File.ReadAllBytes(candidate);
                    var parsed = FileIO.LoadCampaignBytes(bytes, true, true);
                    if (parsed != null)
                    {
                        campaign = parsed;
                        DiagnosticLog.Trace("Loaded Workshop campaign from local file: " + candidate + ".");
                        return true;
                    }
                }
                catch (Exception exception)
                {
                    DiagnosticLog.Trace(
                        "Skipped unreadable local Workshop campaign candidate " + candidate +
                        ": " + exception.Message);
                }
            }

            return false;
        }

        private static void AddCampaignFiles(string folder, string pattern, List<string> candidates)
        {
            try
            {
                candidates.AddRange(Directory.GetFiles(folder, pattern, SearchOption.AllDirectories));
            }
            catch (Exception exception)
            {
                DiagnosticLog.Trace(
                    "Workshop cache file enumeration failed for " + folder + ": " + exception.Message);
            }
        }

        internal static bool TryGetPublishedFileId(object value, out ulong workshopId)
        {
            workshopId = 0;
            if (value == null)
            {
                return false;
            }

            var id = GetFieldOrPropertyValue(value, "m_PublishedFileId") ?? value;
            var numericId = GetFieldOrPropertyValue(id, "m_PublishedFileId") ?? id;
            try
            {
                workshopId = Convert.ToUInt64(numericId);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void ClearWorkshopLoadRequest()
        {
            if (_workshopLoadRequestPending)
            {
                var details = _workshopLoadDetailsResultField.GetValue(null) as CallResult<RemoteStorageGetPublishedFileDetailsResult_t>;
                var download = _workshopLoadDownloadResultField.GetValue(null) as CallResult<RemoteStorageDownloadUGCResult_t>;
                if (details != null) details.Cancel();
                if (download != null) download.Cancel();
            }
            ResetWorkshopLoadRequestState();
        }

        private static void ResetWorkshopLoadRequestState()
        {
            _workshopLoadRequestPending = false;
            _workshopLoadRequestId = 0;
            _workshopLoadRequestHandle = 0;
            _workshopLoadNextAttemptUtc = DateTime.MinValue;
        }
    }
}
