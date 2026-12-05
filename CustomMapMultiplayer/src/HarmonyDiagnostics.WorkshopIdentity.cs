using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace CustomMapMultiplayer
{
    // Host-advertised Workshop identity and client-side subscription validation.
    internal static partial class HarmonyDiagnostics
    {
        private const string WorkshopLobbyIdKey = "GJKen_BroforceOnline_WorkshopId";
        private const string WorkshopLobbySceneKey = "GJKen_BroforceOnline_WorkshopScene";
        private const string WorkshopLobbyCampaignKey = "GJKen_BroforceOnline_WorkshopCampaign";
        private const int WorkshopIdentityPollMilliseconds = 500;
        private const int WorkshopSubscriptionRetrySeconds = 5;

        private static bool _sessionWorkshopIdentityAdopted;
        private static string _sessionWorkshopId = string.Empty;
        private static string _sessionWorkshopScene = string.Empty;
        private static string _sessionWorkshopCampaign = string.Empty;
        private static bool _workshopSubscriptionMissing;
        private static string _lastMissingWorkshopNotice;
        private static bool _missingWorkshopLoadBlockLogged;
        private static WorkshopSubscriptionStatus _workshopSubscriptionStatus;
        private static DateTime _workshopIdentityPollAtUtc;
        private static DateTime _workshopSubscriptionRetryAtUtc;

        private enum WorkshopSubscriptionStatus
        {
            Unknown,
            Subscribed,
            Missing
        }

        private static string GetConfiguredWorkshopId()
        {
            if (_sessionWorkshopIdentityAdopted)
            {
                return _sessionWorkshopId ?? string.Empty;
            }

            // A joining client must never fall back to its saved host configuration while
            // lobby metadata is still arriving. Saved values remain available if this
            // machine later creates its own room.
            if (_networkSessionActive && !_sessionIsHost)
            {
                return string.Empty;
            }

            var settings = Plugin.Settings;
            return settings == null ? string.Empty : (settings.WorkshopId ?? string.Empty).Trim();
        }

        internal static string GetConfiguredWorkshopSceneName()
        {
            if (_sessionWorkshopIdentityAdopted)
            {
                return _sessionWorkshopScene ?? string.Empty;
            }

            if (_networkSessionActive && !_sessionIsHost)
            {
                return string.Empty;
            }

            var settings = Plugin.Settings;
            return settings == null
                ? string.Empty
                : (settings.WorkshopSceneName ?? string.Empty).Trim();
        }

        private static string GetConfiguredWorkshopCampaignName()
        {
            if (_sessionWorkshopIdentityAdopted)
            {
                return _sessionWorkshopCampaign ?? string.Empty;
            }

            if (_networkSessionActive && !_sessionIsHost)
            {
                return string.Empty;
            }

            var settings = Plugin.Settings;
            return settings == null
                ? string.Empty
                : (settings.WorkshopCampaignName ?? string.Empty).Trim();
        }

        private static bool PublishConfiguredWorkshopIdentity(string context)
        {
            if (!_sessionIsHost)
            {
                return false;
            }

            var settings = Plugin.Settings;
            var workshopId = GetConfiguredWorkshopId();
            ulong numericWorkshopId;
            if (settings == null || !settings.EnableOnlineWorkshopInjection ||
                !UInt64.TryParse(workshopId, out numericWorkshopId) || numericWorkshopId == 0)
            {
                SetWorkshopLobbyData(WorkshopLobbyIdKey, string.Empty, "map identity cleared; " + context);
                SetWorkshopLobbyData(WorkshopLobbySceneKey, string.Empty, "map identity cleared; " + context);
                SetWorkshopLobbyData(WorkshopLobbyCampaignKey, string.Empty, "map identity cleared; " + context);
                return false;
            }

            var scene = GetConfiguredWorkshopSceneName();
            var campaign = GetConfiguredWorkshopCampaignName();
            var idWritten = SetWorkshopLobbyData(
                WorkshopLobbyIdKey,
                workshopId,
                "map identity; " + context);
            var sceneWritten = SetWorkshopLobbyData(
                WorkshopLobbySceneKey,
                scene,
                "map identity; " + context);
            var campaignWritten = SetWorkshopLobbyData(
                WorkshopLobbyCampaignKey,
                campaign,
                "map identity; " + context);
            if (idWritten && sceneWritten && campaignWritten)
            {
                DiagnosticLog.Info(
                    "Published host Workshop map identity: id=" + workshopId +
                    "; scene=" + scene + "; campaign=" + campaign +
                    "; context=" + context + ".");
            }

            return idWritten && sceneWritten && campaignWritten;
        }

        private static void TrySynchronizeClientWorkshopIdentity(bool force, string context)
        {
            var settings = Plugin.Settings;
            if (_sessionIsHost || !_networkSessionActive || settings == null ||
                !settings.EnableOnlineWorkshopInjection)
            {
                return;
            }

            var now = DateTime.UtcNow;
            if (!force && now < _workshopIdentityPollAtUtc)
            {
                return;
            }

            _workshopIdentityPollAtUtc = now.AddMilliseconds(WorkshopIdentityPollMilliseconds);
            RefreshWorkshopLobbyDataIfNeeded("Workshop map identity synchronization");

            var workshopId = GetWorkshopLobbyData(WorkshopLobbyIdKey).Trim();
            ulong numericWorkshopId;
            if (!UInt64.TryParse(workshopId, out numericWorkshopId) || numericWorkshopId == 0)
            {
                return;
            }

            var scene = GetWorkshopLobbyData(WorkshopLobbySceneKey).Trim();
            var campaign = GetWorkshopLobbyData(WorkshopLobbyCampaignKey).Trim();
            // The switch RPC can arrive before asynchronous lobby metadata catches up.
            if (!string.IsNullOrEmpty(_workshopMapSwitchIdentity))
            {
                if (!string.Equals(workshopId, _workshopMapSwitchIdentity, StringComparison.Ordinal)) return;
                _workshopMapSwitchIdentity = null;
            }
            var identityChanged = !_sessionWorkshopIdentityAdopted ||
                !string.Equals(_sessionWorkshopId, workshopId, StringComparison.Ordinal) ||
                !string.Equals(_sessionWorkshopScene, scene, StringComparison.Ordinal) ||
                !string.Equals(_sessionWorkshopCampaign, campaign, StringComparison.Ordinal);

            if (identityChanged)
            {
                var savedWorkshopId = (settings.WorkshopId ?? string.Empty).Trim();
                var savedScene = (settings.WorkshopSceneName ?? string.Empty).Trim();
                var savedCampaign = (settings.WorkshopCampaignName ?? string.Empty).Trim();
                _sessionWorkshopIdentityAdopted = true;
                _sessionWorkshopId = workshopId;
                _sessionWorkshopScene = scene;
                _sessionWorkshopCampaign = campaign;
                _workshopSubscriptionStatus = WorkshopSubscriptionStatus.Unknown;
                _workshopSubscriptionMissing = false;
                _lastMissingWorkshopNotice = null;
                _missingWorkshopLoadBlockLogged = false;
                _workshopSubscriptionRetryAtUtc = DateTime.MinValue;
                DiagnosticLog.Info(
                    "Adopted host Workshop map identity for this room: id=" + workshopId +
                    "; scene=" + scene + "; campaign=" + campaign +
                    "; context=" + context + ".");
                if (!string.IsNullOrEmpty(savedWorkshopId) &&
                    (!string.Equals(savedWorkshopId, workshopId, StringComparison.Ordinal) ||
                     !string.Equals(savedScene, scene, StringComparison.Ordinal) ||
                     !string.Equals(savedCampaign, campaign, StringComparison.Ordinal)))
                {
                    DiagnosticLog.Info(
                        "Ignored the joining client's saved Workshop map configuration for this room: " +
                        "savedId=" + savedWorkshopId + "; hostId=" + workshopId + ".");
                }
            }

            if (_workshopSubscriptionStatus != WorkshopSubscriptionStatus.Unknown ||
                now < _workshopSubscriptionRetryAtUtc)
            {
                return;
            }

            _workshopSubscriptionRetryAtUtc = now.AddSeconds(WorkshopSubscriptionRetrySeconds);
            _workshopSubscriptionStatus = GetWorkshopSubscriptionStatus(numericWorkshopId);
            if (_workshopSubscriptionStatus == WorkshopSubscriptionStatus.Missing)
            {
                _workshopSubscriptionMissing = true;
                ClearLateJoinState();
                ShowMissingWorkshopSubscriptionNotice(workshopId);
                DiagnosticLog.Warning(
                    "Host Workshop map is not subscribed locally; automatic loading is blocked: id=" +
                    workshopId + ".");
            }
            else if (_workshopSubscriptionStatus == WorkshopSubscriptionStatus.Subscribed)
            {
                _lastMissingWorkshopNotice = null;
                DiagnosticLog.Info(
                    "Verified local Steam Workshop subscription for host map: id=" + workshopId + ".");
            }
        }

        private static WorkshopSubscriptionStatus GetWorkshopSubscriptionStatus(ulong workshopId)
        {
            try
            {
                List<object> subscribedItems;
                string failure;
                if (!TryGetSubscribedWorkshopItems(out subscribedItems, out failure))
                {
                    return WorkshopSubscriptionStatus.Unknown;
                }

                for (var index = 0; index < subscribedItems.Count; index++)
                {
                    ulong subscribedWorkshopId;
                    if (TryGetPublishedFileId(subscribedItems[index], out subscribedWorkshopId) &&
                        subscribedWorkshopId == workshopId)
                    {
                        return WorkshopSubscriptionStatus.Subscribed;
                    }
                }

                return WorkshopSubscriptionStatus.Missing;
            }
            catch (Exception exception)
            {
                DiagnosticLog.Trace(
                    "Steam Workshop subscription check was unavailable: " + exception.Message);
                return WorkshopSubscriptionStatus.Unknown;
            }
        }

        internal static bool TryGetSubscribedWorkshopItems(
            out List<object> subscribedItems,
            out string failure)
        {
            subscribedItems = new List<object>();
            failure = string.Empty;
            try
            {
                var steamControllerType = AccessTools.TypeByName("SteamController");
                var isSteamEnabled = steamControllerType == null
                    ? null
                    : steamControllerType.GetMethod(
                        "IsSteamEnabled",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (isSteamEnabled != null &&
                    !Convert.ToBoolean(isSteamEnabled.Invoke(null, null)))
                {
                    failure = "Steam Workshop is unavailable.";
                    return false;
                }

                var steamUgcType = AccessTools.TypeByName("Steamworks.SteamUGC");
                var publishedFileIdType = AccessTools.TypeByName("Steamworks.PublishedFileId_t");
                var getCount = steamUgcType == null
                    ? null
                    : steamUgcType.GetMethod(
                        "GetNumSubscribedItems",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                var getItems = steamUgcType == null
                    ? null
                    : steamUgcType.GetMethod(
                        "GetSubscribedItems",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (publishedFileIdType == null || getCount == null || getItems == null)
                {
                    failure = "Steam Workshop API is unavailable.";
                    return false;
                }

                var count = Convert.ToUInt32(getCount.Invoke(null, null));
                if (count > 100000)
                {
                    DiagnosticLog.Warning(
                        "Steam Workshop subscription count was unexpectedly large; subscription check skipped: " +
                        count + ".");
                    failure = "Steam Workshop returned an invalid subscription list.";
                    return false;
                }

                var items = Array.CreateInstance(publishedFileIdType, (int)count);
                var returnedCount = Convert.ToUInt32(getItems.Invoke(
                    null,
                    new object[] { items, count }));
                var safeReturnedCount = global::System.Math.Min((int)returnedCount, items.Length);
                for (var index = 0; index < safeReturnedCount; index++)
                {
                    var item = items.GetValue(index);
                    if (item != null)
                    {
                        subscribedItems.Add(item);
                    }
                }
                return true;
            }
            catch (Exception exception)
            {
                failure = "Steam Workshop data could not be read.";
                DiagnosticLog.Trace(
                    "Steam Workshop subscription enumeration was unavailable: " + exception.Message);
                return false;
            }
        }

        private static bool ShouldBlockMissingWorkshopLoad(string nextScene)
        {
            if (!IsMissingWorkshopClientSession())
            {
                return false;
            }

            if (!TargetsMissingWorkshopLoad(nextScene, false))
            {
                return false;
            }

            ShowMissingWorkshopSubscriptionNotice(GetConfiguredWorkshopId());
            return true;
        }

        private static bool ShouldBlockMissingWorkshopTransition(MethodBase method)
        {
            if (!IsMissingWorkshopClientSession() || !IsWorkshopMapTransitionEntry(method) ||
                !TargetsMissingWorkshopLoad(string.Empty, true))
            {
                return false;
            }

            ShowMissingWorkshopSubscriptionNotice(GetConfiguredWorkshopId());
            LogMissingWorkshopLoadBlocked(method.DeclaringType.Name + "." + method.Name, string.Empty);
            return true;
        }

        private static bool IsMissingWorkshopClientSession()
        {
            return _workshopSubscriptionMissing && !_sessionIsHost && IsOnline();
        }

        private static bool IsWorkshopMapTransitionEntry(MethodBase method)
        {
            if (method == null || method.DeclaringType == null)
            {
                return false;
            }

            if (method.DeclaringType.Name == "LevelSelectionController")
            {
                return method.Name == "GotoNextCampaignScene";
            }

            return false;
        }

        private static bool TargetsMissingWorkshopLoad(string nextScene, bool allowSessionIdentity)
        {
            var configuredWorkshopId = GetConfiguredWorkshopId();
            var state = GetGameStateInstance(AccessTools.TypeByName("GameState"));
            var stateWorkshopId = state == null
                ? string.Empty
                : GetStringFieldOrProperty(state, "customLevelID").Trim();
            if (string.Equals(stateWorkshopId, configuredWorkshopId, StringComparison.Ordinal))
            {
                return true;
            }

            if (!string.IsNullOrEmpty(nextScene) &&
                string.Equals(
                    nextScene,
                    GetConfiguredWorkshopSceneName(),
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return allowSessionIdentity && _sessionWorkshopIdentityAdopted &&
                   string.Equals(_sessionWorkshopId, configuredWorkshopId, StringComparison.Ordinal);
        }

        private static void ShowMissingWorkshopSubscriptionNotice(string workshopId)
        {
            var preference = Plugin.Settings == null ? null : Plugin.Settings.SettingsLanguage;
            var message = SettingsUiLocalization.Get(preference).WorkshopSubscriptionMissingNotice.Replace(
                "{id}",
                workshopId ?? string.Empty);
            if (message == _lastMissingWorkshopNotice)
                return;
            _lastMissingWorkshopNotice = message;
            Plugin.ShowNotice(message, RocketLib.UI.NotificationSeverity.Error);
        }

        private static void LogMissingWorkshopLoadBlocked(string source, string nextScene)
        {
            if (_missingWorkshopLoadBlockLogged)
            {
                return;
            }

            _missingWorkshopLoadBlockLogged = true;
            DiagnosticLog.Warning(
                "Blocked Workshop map load because the host map is not subscribed locally: " +
                "id=" + GetConfiguredWorkshopId() + "; source=" + source +
                "; nextScene=" + (nextScene ?? string.Empty) + ".");
        }

        private static void ClearWorkshopIdentityState()
        {
            _workshopMapSwitchRequest = null;
            _workshopMapSwitchLoading = false;
            _workshopMapSwitchIdentity = null;
            ClearWorkshopMapSwitchProbe();
            _sessionWorkshopIdentityAdopted = false;
            _sessionWorkshopId = string.Empty;
            _sessionWorkshopScene = string.Empty;
            _sessionWorkshopCampaign = string.Empty;
            _workshopSubscriptionMissing = false;
            _missingWorkshopLoadBlockLogged = false;
            _workshopSubscriptionStatus = WorkshopSubscriptionStatus.Unknown;
            _workshopIdentityPollAtUtc = DateTime.MinValue;
            _workshopSubscriptionRetryAtUtc = DateTime.MinValue;
            _lastMissingWorkshopNotice = null;
        }
    }
}
