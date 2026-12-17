using System;
using System.Collections.Generic;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static Dictionary<int, string> _roomNoticeMembers;
        private static readonly HashSet<int> _roomNoticePendingJoins = new HashSet<int>();
        private static ConnectionLayer _roomNoticeLayer;
        private static DateTime _roomNoticePollAtUtc;

        private static void UpdateRoomMemberNotices()
        {
            if (Plugin.Settings == null || !Plugin.Settings.EnableRoomMemberNotifications ||
                !_networkSessionActive || !IsOnline() ||
                !Connect.Layer.IsOnlineRoomReady || !PID.AreIDsSet)
            {
                _roomNoticeMembers = null;
                _roomNoticePendingJoins.Clear();
                _roomNoticeLayer = null;
                _roomNoticePollAtUtc = DateTime.MinValue;
                return;
            }
            var now = DateTime.UtcNow;
            if (now < _roomNoticePollAtUtc) return;
            _roomNoticePollAtUtc = now.AddMilliseconds(500);

            var members = new Dictionary<int, string>();
            foreach (var pair in Connect.Layer.PlayerIDPairs)
                if (pair.Key != null && pair.Key != PID.MyID && pair.Value != null &&
                    pair.Value.Connected && !Connect.Layer.IsPlayerDisconnected(pair.Key))
                    members[pair.Key.AsInt] = pair.Key.PlayerName;

            // SetServerID follows the initial roster registrations. Wait for both
            // IDs above so the host and existing members form the first baseline.
            // Enabling the option or entering a room establishes a baseline.
            // Map reloads retain it, so they do not generate extra join notices.
            if (_roomNoticeMembers != null && _roomNoticeLayer == Connect.Layer)
            {
                var text = SettingsUiLocalization.Get(Plugin.Settings.SettingsLanguage);
                foreach (var member in members)
                {
                    if (!_roomNoticeMembers.ContainsKey(member.Key))
                        _roomNoticePendingJoins.Add(member.Key);
                    // PID registration precedes the separate player-name RPC,
                    // especially while loading. Announce only after it arrives.
                    if (_roomNoticePendingJoins.Contains(member.Key) &&
                        !string.IsNullOrEmpty(member.Value))
                    {
                        Plugin.ShowNotice(text.RoomMemberJoinedNotice.Replace("{player}", member.Value),
                            RocketLib.UI.NotificationSeverity.Info);
                        _roomNoticePendingJoins.Remove(member.Key);
                    }
                }
                foreach (var member in _roomNoticeMembers)
                    if (!members.ContainsKey(member.Key))
                    {
                        if (!_roomNoticePendingJoins.Remove(member.Key))
                            Plugin.ShowNotice(text.RoomMemberLeftNotice.Replace("{player}", member.Value),
                                RocketLib.UI.NotificationSeverity.Info);
                    }
            }
            else _roomNoticePendingJoins.Clear();
            _roomNoticeLayer = Connect.Layer;
            _roomNoticeMembers = members;
        }
    }
}
