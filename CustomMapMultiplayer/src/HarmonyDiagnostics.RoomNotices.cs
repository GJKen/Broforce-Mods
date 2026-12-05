using System;
using System.Collections.Generic;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static Dictionary<int, string> _roomNoticeMembers;
        private static ConnectionLayer _roomNoticeLayer;
        private static DateTime _roomNoticePollAtUtc;

        private static void UpdateRoomMemberNotices()
        {
            if (Plugin.Settings == null || !Plugin.Settings.EnableRoomMemberNotifications ||
                !_networkSessionActive || !IsOnline())
            {
                _roomNoticeMembers = null;
                _roomNoticeLayer = null;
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

            // Enabling the option or entering a room establishes a baseline.
            // Map reloads retain it, so they do not generate extra join notices.
            if (_roomNoticeMembers != null && _roomNoticeLayer == Connect.Layer)
            {
                var text = SettingsUiLocalization.Get(Plugin.Settings.SettingsLanguage);
                foreach (var member in members)
                    if (!_roomNoticeMembers.ContainsKey(member.Key))
                        Plugin.ShowNotice(text.RoomMemberJoinedNotice.Replace("{player}", member.Value),
                            RocketLib.UI.NotificationSeverity.Info);
                foreach (var member in _roomNoticeMembers)
                    if (!members.ContainsKey(member.Key))
                        Plugin.ShowNotice(text.RoomMemberLeftNotice.Replace("{player}", member.Value),
                            RocketLib.UI.NotificationSeverity.Info);
            }
            _roomNoticeLayer = Connect.Layer;
            _roomNoticeMembers = members;
        }
    }
}
