using System;
using System.Collections.Generic;
using System.Globalization;
using Steamworks;
using UnityEngine;

namespace CustomMapMultiplayer
{
    internal enum LeaderboardStatus { Idle, Loading, Ready, NotFound, Offline, Failed, Unranked, TimedOut }

    internal sealed class WorkshopLeaderboard
    {
        private enum RequestKind { Page, Mine, Friends, FriendUser }
        internal const int PageSize = 20;
        internal readonly List<LeaderboardEntry_t> Rows = new List<LeaderboardEntry_t>();
        internal readonly Dictionary<ulong, string> Names = new Dictionary<ulong, string>();
        internal LeaderboardStatus Status;
        internal ulong WorkshopId;
        internal int Page = 1, TotalCount;
        internal bool FriendsOnly;
        internal CSteamID LocalUser;
        private int _globalCount;
        private readonly List<LeaderboardEntry_t> _friendRows = new List<LeaderboardEntry_t>();
        private bool _friendsLoaded;
        private SteamLeaderboard_t _handle;
        private readonly CallResult<LeaderboardFindResult_t> _find;
        private readonly CallResult<LeaderboardScoresDownloaded_t> _download;
        private Callback<PersonaStateChange_t> _persona;
        private RequestKind _requestKind;
        private bool _downloadPending;
        private float _requestStartedAt;

        internal int PageCount { get { return TotalCount == 0 ? 1 : (TotalCount - 1) / PageSize + 1; } }
        internal bool HasLeaderboard { get { return _handle.m_SteamLeaderboard != 0; } }

        internal WorkshopLeaderboard()
        {
            _find = CallResult<LeaderboardFindResult_t>.Create(OnFound);
            _download = CallResult<LeaderboardScoresDownloaded_t>.Create(OnDownloaded);
        }

        internal void Load(ulong id)
        {
            CancelRequests();
            WorkshopId = id;
            _handle = default(SteamLeaderboard_t);
            Rows.Clear();
            Names.Clear();
            Page = 1;
            TotalCount = 0;
            _globalCount = 0;
            _friendsLoaded = false;
            _friendRows.Clear();
            Status = LeaderboardStatus.Idle;
            if (id == 0) return;
            try
            {
                if (!SteamAPI.IsSteamRunning() || !SteamUser.BLoggedOn())
                {
                    Status = LeaderboardStatus.Offline;
                    return;
                }
                LocalUser = SteamUser.GetSteamID();
                if (_persona == null) _persona = Callback<PersonaStateChange_t>.Create(OnPersonaChanged);
                Status = LeaderboardStatus.Loading;
                _requestStartedAt = Time.realtimeSinceStartup;
                // Browsing must never create a board or submit the current run.
                var call = SteamUserStats.FindLeaderboard(id.ToString(CultureInfo.InvariantCulture) + "TIME");
                if (call.m_SteamAPICall == 0) Status = LeaderboardStatus.Failed;
                else _find.Set(call, null);
            }
            catch (InvalidOperationException exception)
            {
                Status = LeaderboardStatus.Offline;
                DiagnosticLog.Warning("Leaderboard Steam initialization unavailable: " + exception.Message);
            }
        }

        private void OnFound(LeaderboardFindResult_t result, bool ioFailure)
        {
            if (ioFailure) { Status = LeaderboardStatus.Failed; return; }
            if (result.m_bLeaderboardFound == 0) { Status = LeaderboardStatus.NotFound; return; }
            _handle = result.m_hSteamLeaderboard;
            _globalCount = SteamUserStats.GetLeaderboardEntryCount(_handle);
            TotalCount = FriendsOnly ? 0 : _globalCount;
            RequestPage(1);
        }

        internal void SetFriendsOnly(bool friendsOnly)
        {
            FriendsOnly = friendsOnly;
            TotalCount = friendsOnly ? _friendRows.Count : _globalCount;
            RequestPage(1);
        }

        internal void RequestPage(int page)
        {
            Page = System.Math.Max(1, System.Math.Min(page, PageCount));
            if (FriendsOnly && _friendsLoaded)
            {
                Rows.Clear();
                var start = (Page - 1) * PageSize;
                Rows.AddRange(_friendRows.GetRange(start, System.Math.Min(PageSize, TotalCount - start)));
                UpdateNames();
                Status = LeaderboardStatus.Ready;
            }
            else StartDownload(FriendsOnly ? RequestKind.Friends : RequestKind.Page);
        }

        internal void LocateUser()
        {
            if (FriendsOnly)
            {
                var index = _friendRows.FindIndex(entry => entry.m_steamIDUser == LocalUser);
                if (index >= 0) RequestPage(index / PageSize + 1);
                else { Rows.Clear(); Status = LeaderboardStatus.Unranked; }
            }
            else StartDownload(RequestKind.Mine);
        }

        private void StartDownload(RequestKind kind)
        {
            _requestKind = kind;
            Rows.Clear();
            Names.Clear();
            Status = LeaderboardStatus.Loading;
            _requestStartedAt = Time.realtimeSinceStartup;
            // The bundled CallResult keeps its native registration during the callback.
            // Dispatch follow-up requests from Update, after that callback has returned.
            _downloadPending = true;
        }

        private void DispatchDownload()
        {
            _downloadPending = false;
            _download.Cancel();
            try
            {
                var call = _requestKind == RequestKind.Mine || _requestKind == RequestKind.FriendUser
                    ? SteamUserStats.DownloadLeaderboardEntries(_handle,
                        ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobalAroundUser, 0, 0)
                    : _requestKind == RequestKind.Friends
                    ? SteamUserStats.DownloadLeaderboardEntries(_handle,
                        ELeaderboardDataRequest.k_ELeaderboardDataRequestFriends, 0, 0)
                    : SteamUserStats.DownloadLeaderboardEntries(_handle,
                        ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobal,
                        (Page - 1) * PageSize + 1, (int)System.Math.Min((long)Page * PageSize, Int32.MaxValue));
                if (call.m_SteamAPICall == 0) Status = LeaderboardStatus.Failed;
                else _download.Set(call, null);
            }
            catch (InvalidOperationException exception)
            {
                Status = LeaderboardStatus.Offline;
                DiagnosticLog.Warning("Leaderboard Steam download unavailable: " + exception.Message);
            }
        }

        private void OnDownloaded(LeaderboardScoresDownloaded_t result, bool ioFailure)
        {
            if (ioFailure || result.m_hSteamLeaderboard != _handle)
            {
                Status = LeaderboardStatus.Failed;
                return;
            }
            _globalCount = SteamUserStats.GetLeaderboardEntryCount(_handle);
            var entries = new List<LeaderboardEntry_t>();
            for (var i = 0; i < result.m_cEntryCount; i++)
            {
                LeaderboardEntry_t entry;
                if (!SteamUserStats.GetDownloadedLeaderboardEntry(result.m_hSteamLeaderboardEntries,
                    i, out entry, null, 0))
                {
                    Rows.Clear();
                    Status = LeaderboardStatus.Failed;
                    return;
                }
                entries.Add(entry);
            }
            if (_requestKind == RequestKind.Friends)
            {
                _friendRows.Clear();
                _friendRows.AddRange(entries);
                if (!_friendRows.Exists(entry => entry.m_steamIDUser == LocalUser))
                {
                    StartDownload(RequestKind.FriendUser);
                    return;
                }
                CompleteFriends();
                return;
            }
            if (_requestKind == RequestKind.FriendUser)
            {
                _friendRows.AddRange(entries.FindAll(entry => entry.m_steamIDUser == LocalUser));
                CompleteFriends();
                return;
            }
            if (_requestKind == RequestKind.Mine)
            {
                var own = entries.FindIndex(entry => entry.m_steamIDUser == LocalUser && entry.m_nGlobalRank > 0);
                if (own < 0) { Status = LeaderboardStatus.Unranked; return; }
                TotalCount = _globalCount;
                RequestPage((entries[own].m_nGlobalRank - 1) / PageSize + 1);
                return;
            }
            TotalCount = _globalCount;
            Rows.AddRange(entries);
            UpdateNames();
            Status = LeaderboardStatus.Ready;
        }

        private void CompleteFriends()
        {
            _friendRows.Sort((left, right) => left.m_nGlobalRank.CompareTo(right.m_nGlobalRank));
            _friendsLoaded = true;
            TotalCount = _friendRows.Count;
            RequestPage(1);
        }

        private void UpdateNames()
        {
            Names.Clear();
            // Steam frees downloaded entries after they are read. Keep a local snapshot for UI repaint.
            foreach (var entry in Rows)
            {
                SteamFriends.RequestUserInformation(entry.m_steamIDUser, true);
                Names[entry.m_steamIDUser.m_SteamID] = SteamFriends.GetFriendPersonaName(entry.m_steamIDUser);
            }
        }

        private void OnPersonaChanged(PersonaStateChange_t result)
        {
            if (Names.ContainsKey(result.m_ulSteamID))
                Names[result.m_ulSteamID] = SteamFriends.GetFriendPersonaName(new CSteamID(result.m_ulSteamID));
        }

        internal void Update()
        {
            if (_downloadPending) DispatchDownload();
            if (Status != LeaderboardStatus.Loading || Time.realtimeSinceStartup - _requestStartedAt < 15f) return;
            CancelRequests();
            Status = LeaderboardStatus.TimedOut;
        }

        private void CancelRequests()
        {
            _downloadPending = false;
            _find.Cancel();
            _download.Cancel();
        }

        internal void Close()
        {
            CancelRequests();
            if (_persona != null) { _persona.Unregister(); _persona = null; }
        }

        internal static bool TryParseWorkshopId(string text, out ulong id)
        {
            text = text.Trim();
            if (UInt64.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id != 0)
                return true;
            Uri uri;
            if (!Uri.TryCreate(text, UriKind.Absolute, out uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
                (!string.Equals(uri.Host, "steamcommunity.com", StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(uri.Host, "www.steamcommunity.com", StringComparison.OrdinalIgnoreCase))) return false;
            foreach (var parameter in uri.Query.TrimStart('?').Split('&'))
            {
                var pair = parameter.Split('=');
                if (pair.Length == 2 && pair[0] == "id")
                    return UInt64.TryParse(pair[1], NumberStyles.None, CultureInfo.InvariantCulture, out id) && id != 0;
            }
            return false;
        }
    }
}
