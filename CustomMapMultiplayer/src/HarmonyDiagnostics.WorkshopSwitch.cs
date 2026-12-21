using System;
using System.Collections.Generic;
using Networking;
using Steamworks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Utility;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private enum WorkshopMapSwitchResult
        {
            Ready, NotReady, MissingSubscription, DetailsFailed, DownloadFailed, ReadFailed,
            Left, Joined, TimedOut, SessionChanged
        }

        private sealed class WorkshopMapSwitchRequest
        {
            internal int Sequence, Session;
            internal string Id, Scene;
            internal DateTime Deadline;
            internal HashSet<int> Members, Waiting;
            internal Dictionary<int, string> Names;
        }

        private static WorkshopMapSwitchRequest _workshopMapSwitchRequest;
        private static int _workshopMapSwitchSequence;
        private static bool _workshopMapSwitchLoading;
        private static string _workshopMapSwitchIdentity;
        private static CallResult<RemoteStorageGetPublishedFileDetailsResult_t> _workshopMapSwitchDetails;
        private static CallResult<RemoteStorageDownloadUGCResult_t> _workshopMapSwitchDownload;
        private static Campaign _workshopMapSwitchCampaign;
        private static int _workshopMapProbeSequence;
        private static string _workshopMapProbeId;

        internal static bool WorkshopMapSwitchBusy
        {
            get { return _workshopMapSwitchRequest != null || _workshopMapSwitchLoading; }
        }

        internal static bool WorkshopMapSwitchVisible
        {
            get { return _networkSessionActive && IsWorkshopOnlineSession(); }
        }

        private static bool IsLoadedWorkshopMap()
        {
            return _networkSessionActive && IsWorkshopOnlineSession() &&
                !SceneLoader.IsSceneLoading && Map.MapData != null &&
                LevelSelectionController.currentCampaign != null && GameState.Instance.loadCustomCampaign &&
                string.Equals(SceneManager.GetActiveScene().name, GetConfiguredWorkshopSceneName(), StringComparison.OrdinalIgnoreCase) &&
                !GameModeController.InSwitchingScenesPhase();
        }

        internal static bool CanSwitchWorkshopMap(string id)
        {
            ulong numericId;
            return !WorkshopMapSwitchBusy && IsOnlineHost() && IsLoadedWorkshopMap() &&
                UInt64.TryParse(id, out numericId) && numericId != 0 &&
                numericId.ToString() != GameState.Instance.customLevelID;
        }

        private static HashSet<int> GetWorkshopMapSwitchMembers()
        {
            var members = new HashSet<int>();
            foreach (var pair in Connect.Layer.PlayerIDPairs)
                if (pair.Key != null && IsOnlinePlayerPid(pair.Key) && pair.Value != null &&
                    pair.Value.Connected && !Connect.Layer.IsPlayerDisconnected(pair.Key))
                    members.Add(pair.Key.AsInt);
            members.Add(PID.MyID.AsInt);
            return members;
        }

        internal static bool RequestWorkshopMapSwitch()
        {
            var settings = Plugin.Settings;
            var id = settings == null ? string.Empty : (settings.WorkshopId ?? string.Empty).Trim();
            if (!CanSwitchWorkshopMap(id)) return false;
            id = UInt64.Parse(id).ToString();
            var members = GetWorkshopMapSwitchMembers();
            var waiting = new HashSet<int>(members);
            var names = new Dictionary<int, string>();
            foreach (var pair in Connect.Layer.PlayerIDPairs)
                if (pair.Key != null && members.Contains(pair.Key.AsInt))
                    names[pair.Key.AsInt] = pair.Key.PlayerName;
            names[PID.MyID.AsInt] = PID.MyID.PlayerName;
            _workshopMapSwitchRequest = new WorkshopMapSwitchRequest
            {
                Sequence = ++_workshopMapSwitchSequence, Session = Connect.SessionID.AsByte,
                Id = id, Scene = (settings.WorkshopSceneName ?? string.Empty).Trim(),
                Members = members, Waiting = waiting, Names = names, Deadline = DateTime.UtcNow.AddSeconds(30)
            };
            if (string.IsNullOrEmpty(_workshopMapSwitchRequest.Scene))
                _workshopMapSwitchRequest.Scene = GetConfiguredWorkshopSceneName();
            ShowWorkshopMapSwitchPreparing(id);
            global::Networking.Networking.RPC<int, string>(PID.TargetOthers,
                new RpcSignature<int, string>(CheckWorkshopMapSwitchRPC), _workshopMapSwitchSequence, id, false);
            BeginWorkshopMapSwitchProbe(_workshopMapSwitchSequence, id);
            return true;
        }

        [AllowedRPC]
        private static void CheckWorkshopMapSwitchRPC(int sequence, string id)
        {
            if (RPCController.CurrentRPC == null || RPCController.CurrentRPC.messageInfo.Sender != PID.ServerID) return;
            ShowWorkshopMapSwitchPreparing(id);
            if (WorkshopMapSwitchBusy || !IsLoadedWorkshopMap())
            {
                ReportWorkshopMapSwitchReady(sequence, WorkshopMapSwitchResult.NotReady);
                return;
            }
            BeginWorkshopMapSwitchProbe(sequence, id);
        }

        private static void ShowWorkshopMapSwitchPreparing(string id)
        {
            Plugin.ShowNotice(SettingsUiLocalization.Get(Plugin.Settings.SettingsLanguage).WorkshopSwitchPreparing.Replace("{id}", id),
                RocketLib.UI.NotificationSeverity.Info);
        }

        private static void ReportWorkshopMapSwitchReady(int sequence, WorkshopMapSwitchResult result)
        {
            if (IsOnlineHost())
            {
                AcceptWorkshopMapSwitchReady(sequence, PID.MyID.AsInt, result);
                return;
            }
            global::Networking.Networking.RPC<int, int>(PID.TargetServer,
                new RpcSignature<int, int>(WorkshopMapSwitchReadyRPC), sequence, (int)result, false);
        }

        private static void BeginWorkshopMapSwitchProbe(int sequence, string id)
        {
            ClearWorkshopMapSwitchProbe();
            _workshopMapProbeSequence = sequence;
            _workshopMapProbeId = id;
            ulong numericId;
            if (!UInt64.TryParse(id, out numericId) || numericId == 0)
            {
                ReportWorkshopMapSwitchReady(sequence, WorkshopMapSwitchResult.DetailsFailed);
                return;
            }
            if (UseOfflineWorkshopContent())
            {
                ReportWorkshopMapSwitchReady(sequence,
                    TryLoadOfflineWorkshopCampaign(numericId, out _workshopMapSwitchCampaign)
                        ? WorkshopMapSwitchResult.Ready : WorkshopMapSwitchResult.ReadFailed);
                return;
            }
            if (GetWorkshopSubscriptionStatus(numericId) == WorkshopSubscriptionStatus.Missing)
            {
                ReportWorkshopMapSwitchReady(sequence, WorkshopMapSwitchResult.MissingSubscription);
                return;
            }
            string folder;
            if (TryGetInstalledWorkshopFolder(new PublishedFileId_t(numericId), out folder))
            {
                var readable = TryLoadCampaignFromFolder(folder, out _workshopMapSwitchCampaign);
                ReportWorkshopMapSwitchReady(sequence, readable && _workshopMapSwitchCampaign.Length > 0
                    ? WorkshopMapSwitchResult.Ready : WorkshopMapSwitchResult.ReadFailed);
                return;
            }
            // Legacy RemoteStorage Workshop maps have no SteamUGC install folder.
            // Use separate callbacks so preflight never changes SteamController's active map.
            _workshopMapSwitchDetails = new CallResult<RemoteStorageGetPublishedFileDetailsResult_t>(WorkshopMapSwitchDetailsReady);
            _workshopMapSwitchDetails.Set(SteamRemoteStorage.GetPublishedFileDetails(new PublishedFileId_t(numericId), 99999999U), null);
        }

        private static void WorkshopMapSwitchDetailsReady(RemoteStorageGetPublishedFileDetailsResult_t value, bool ioFailure)
        {
            if (ioFailure || value.m_eResult != EResult.k_EResultOK)
            {
                ReportWorkshopMapSwitchReady(_workshopMapProbeSequence, WorkshopMapSwitchResult.DetailsFailed);
                return;
            }
            _workshopMapSwitchDownload = new CallResult<RemoteStorageDownloadUGCResult_t>(WorkshopMapSwitchDownloadReady);
            _workshopMapSwitchDownload.Set(SteamRemoteStorage.UGCDownload(value.m_hFile, 0U), null);
        }

        private static void WorkshopMapSwitchDownloadReady(RemoteStorageDownloadUGCResult_t value, bool ioFailure)
        {
            if (ioFailure || value.m_eResult != EResult.k_EResultOK)
            {
                ReportWorkshopMapSwitchReady(_workshopMapProbeSequence, WorkshopMapSwitchResult.DownloadFailed);
                return;
            }
            try
            {
                var bytes = new byte[value.m_nSizeInBytes];
                var read = SteamRemoteStorage.UGCRead(value.m_hFile, bytes, bytes.Length, 0U,
                    EUGCReadAction.k_EUGCRead_ContinueReadingUntilFinished);
                if (read == bytes.Length) _workshopMapSwitchCampaign = FileIO.LoadCampaignBytes(bytes, true, true);
                ReportWorkshopMapSwitchReady(_workshopMapProbeSequence,
                    _workshopMapSwitchCampaign != null && _workshopMapSwitchCampaign.Length > 0
                        ? WorkshopMapSwitchResult.Ready : WorkshopMapSwitchResult.ReadFailed);
            }
            catch (Exception exception)
            {
                DiagnosticLog.Warning("Workshop map-switch content check failed: " + exception);
                ReportWorkshopMapSwitchReady(_workshopMapProbeSequence, WorkshopMapSwitchResult.ReadFailed);
            }
        }

        private static void ClearWorkshopMapSwitchProbe()
        {
            if (_workshopMapSwitchDetails != null) _workshopMapSwitchDetails.Cancel();
            if (_workshopMapSwitchDownload != null) _workshopMapSwitchDownload.Cancel();
            _workshopMapSwitchDetails = null;
            _workshopMapSwitchDownload = null;
            _workshopMapSwitchCampaign = null;
            _workshopMapProbeId = null;
        }

        [AllowedRPC]
        private static void WorkshopMapSwitchReadyRPC(int sequence, int result)
        {
            if (RPCController.CurrentRPC == null) return;
            AcceptWorkshopMapSwitchReady(sequence, RPCController.CurrentRPC.messageInfo.Sender.AsInt, (WorkshopMapSwitchResult)result);
        }

        private static void AcceptWorkshopMapSwitchReady(int sequence, int sender, WorkshopMapSwitchResult result)
        {
            var request = _workshopMapSwitchRequest;
            if (!IsOnlineHost() || request == null || sequence != request.Sequence || !request.Waiting.Remove(sender)) return;
            if (result != WorkshopMapSwitchResult.Ready)
            {
                CancelWorkshopMapSwitch(request, GetWorkshopMapSwitchNames(request, new int[] { sender }), result);
            }
        }

        private static string GetWorkshopMapSwitchNames(WorkshopMapSwitchRequest request, IEnumerable<int> members)
        {
            var names = new List<string>();
            foreach (var member in members)
            {
                string name;
                names.Add(request.Names.TryGetValue(member, out name) && !string.IsNullOrEmpty(name) ? name : "PID " + member);
            }
            return string.Join(", ", names.ToArray());
        }

        private static void CancelWorkshopMapSwitch(WorkshopMapSwitchRequest request, string names, WorkshopMapSwitchResult result)
        {
            _workshopMapSwitchRequest = null;
            ClearWorkshopMapSwitchProbe();
            ShowWorkshopMapSwitchFailure(request.Id, names, result);
            if (IsOnlineHost())
                global::Networking.Networking.RPC<int, string, string, int>(PID.TargetOthers,
                    new RpcSignature<int, string, string, int>(CancelWorkshopMapSwitchRPC), request.Sequence, request.Id, names, (int)result, false);
        }

        [AllowedRPC]
        private static void CancelWorkshopMapSwitchRPC(int sequence, string id, string names, int result)
        {
            if (RPCController.CurrentRPC == null || RPCController.CurrentRPC.messageInfo.Sender != PID.ServerID) return;
            if (_workshopMapProbeSequence == sequence) ClearWorkshopMapSwitchProbe();
            ShowWorkshopMapSwitchFailure(id, names, (WorkshopMapSwitchResult)result);
        }

        private static void ShowWorkshopMapSwitchFailure(string id, string names, WorkshopMapSwitchResult result)
        {
            var text = SettingsUiLocalization.Get(Plugin.Settings.SettingsLanguage);
            string reason;
            switch (result)
            {
                case WorkshopMapSwitchResult.NotReady: reason = text.WorkshopSwitchNotReady; break;
                case WorkshopMapSwitchResult.MissingSubscription: reason = text.WorkshopSwitchMissingSubscription; break;
                case WorkshopMapSwitchResult.DetailsFailed: reason = text.WorkshopSwitchDetailsFailed; break;
                case WorkshopMapSwitchResult.DownloadFailed: reason = text.WorkshopSwitchDownloadFailed; break;
                case WorkshopMapSwitchResult.ReadFailed: reason = text.WorkshopSwitchReadFailed; break;
                case WorkshopMapSwitchResult.Left: reason = text.WorkshopSwitchLeft; break;
                case WorkshopMapSwitchResult.Joined: reason = text.WorkshopSwitchJoined; break;
                case WorkshopMapSwitchResult.TimedOut: reason = text.WorkshopSwitchTimedOut; break;
                default: reason = text.WorkshopSwitchSessionChanged; break;
            }
            DiagnosticLog.Warning("Workshop map switch cancelled: id=" + id + "; members=" + names + "; reason=" + result + ".");
            Plugin.ShowNotice(text.WorkshopSwitchFailed.Replace("{id}", id).Replace("{reason}", reason.Replace("{players}", names)),
                RocketLib.UI.NotificationSeverity.Warning);
        }

        private static void UpdateWorkshopMapSwitch()
        {
            var request = _workshopMapSwitchRequest;
            if (request == null) return;
            if (!IsOnlineHost() || !IsLoadedWorkshopMap() || request.Session != Connect.SessionID.AsByte)
            {
                CancelWorkshopMapSwitch(request, string.Empty, WorkshopMapSwitchResult.SessionChanged);
                return;
            }
            var members = GetWorkshopMapSwitchMembers();
            if (!request.Members.SetEquals(members))
            {
                var left = new HashSet<int>(request.Members);
                left.ExceptWith(members);
                if (left.Count > 0)
                    CancelWorkshopMapSwitch(request, GetWorkshopMapSwitchNames(request, left), WorkshopMapSwitchResult.Left);
                else
                {
                    members.ExceptWith(request.Members);
                    foreach (var pair in Connect.Layer.PlayerIDPairs)
                        if (pair.Key != null && members.Contains(pair.Key.AsInt))
                            request.Names[pair.Key.AsInt] = pair.Key.PlayerName;
                    CancelWorkshopMapSwitch(request, GetWorkshopMapSwitchNames(request, members), WorkshopMapSwitchResult.Joined);
                }
                return;
            }
            if (DateTime.UtcNow >= request.Deadline)
            {
                CancelWorkshopMapSwitch(request, GetWorkshopMapSwitchNames(request, request.Waiting), WorkshopMapSwitchResult.TimedOut);
                return;
            }
            if (request.Waiting.Count != 0) return;
            _workshopMapSwitchRequest = null;
            var state = GameState.Instance;
            state.FullRefresh();
            state.sessionID = Connect.GetIncrementedSessionID().AsByte;
            state.PickRandomSeed();
            state.customLevelID = request.Id;
            state.sceneToLoad = request.Scene;
            state.campaignName = _workshopMapSwitchCampaign.name;
            state.levelNumber = 0;
            state.loadCustomCampaign = true;
            state.loadMode = MapLoadMode.Campaign;
            state.gameMode = GameMode.Campaign;
            state.ClearSuperCheckPointStatus();
            state.persistPastLevelLoad = false;
            state.returnToWorldMap = false;
            state.immediatelyGoToCustomCampaign = false;
            RememberWorkshopMapIdentity(request.Id, request.Scene, state.campaignName);
            PublishConfiguredWorkshopIdentity("host map switch");
            SetWorkshopLobbyReady(false, "host map switch");
            SetWorkshopLobbyPhase(WorkshopLobbyPhaseLoading, "host map switch");
            global::Networking.Networking.AdminRPC<GameState>(PID.TargetOthers, true,
                new RpcSignature<GameState>(SwitchWorkshopMapRPC), state);
            LoadSwitchedWorkshopMap(state);
        }

        [AllowedRPC]
        private static void SwitchWorkshopMapRPC(GameState state)
        {
            if (!_networkSessionActive || RPCController.CurrentRPC == null ||
                RPCController.CurrentRPC.messageInfo.Sender != PID.ServerID) return;
            LoadSwitchedWorkshopMap(state);
        }

        private static void RememberWorkshopMapIdentity(string id, string scene, string campaign)
        {
            _sessionWorkshopIdentityAdopted = true;
            _sessionWorkshopId = id;
            _sessionWorkshopScene = scene;
            _sessionWorkshopCampaign = campaign;
        }

        private static void LoadSwitchedWorkshopMap(GameState state)
        {
            _workshopMapSwitchRequest = null;
            _workshopMapSwitchLoading = true;
            _workshopMapSwitchIdentity = state.customLevelID;
            RememberWorkshopMapIdentity(state.customLevelID, state.sceneToLoad, state.campaignName);
            _workshopJoinBlockedForMissingSubscription = false;
            _workshopSubscriptionStatus = WorkshopSubscriptionStatus.Subscribed;
            ClearLateJoinState();
            ClearLifecycleState();
            ClearWorkshopLoadRequest();
            ClearDuplicateWorkshopLoadSuppression();
            ClearWorkshopLevelNumberOverride();
            // Preflight parsed the target without touching the current campaign.
            // The regular loading screen now consumes that campaign on every peer.
            LevelSelectionController.currentCampaign = _workshopMapProbeId == state.customLevelID ? _workshopMapSwitchCampaign : null;
            if (LevelSelectionController.currentCampaign != null)
                state.campaignName = LevelSelectionController.currentCampaign.name;
            ClearWorkshopMapSwitchProbe();
            LevelSelectionController.currentWorkshopLevel = null;
            LevelSelectionController.shownHelicopterIntro = false;
            LevelSelectionController.loadPublishedCampaign = true;
            LevelSelectionController.isOnlineCampaign = true;
            _injectedForSession = true;
            _workshopCompletionHandledForSession = false;
            ResetStalePauseStateForWorkshopSession("Workshop map switch");
            Plugin.ShowNotice(SettingsUiLocalization.Get(Plugin.Settings.SettingsLanguage).WorkshopSwitchLoading.Replace("{id}", state.customLevelID),
                RocketLib.UI.NotificationSeverity.Info);
            DiagnosticLog.Info("Switching Workshop map in the current room: id=" + state.customLevelID + "; level=0.");
            GameModeController.LoadNextScene(state);
        }
    }
}
