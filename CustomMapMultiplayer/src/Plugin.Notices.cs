using System;
using RocketLib.UI;
using Steamworks;

namespace CustomMapMultiplayer
{
    public static partial class Plugin
    {
        internal static void ShowNotice(string message, NotificationSeverity severity)
        {
            ShowNotice(message, severity, severity == NotificationSeverity.Info ? 5f : 8f, null);
        }

        internal static void ShowNotice(string message, NotificationSeverity severity, float duration, Action onClick)
        {
            if (severity == NotificationSeverity.Error)
            {
                message = "<color=#FF4D4D><b>" + message + "</b></color>";
            }
            Notification.Show(message, severity, duration, _modEntry.Info.DisplayName, onClick);
        }

        internal static void OpenWorkshopMapPage(string workshopId)
        {
            if (!SteamUtils.IsOverlayEnabled())
            {
                ShowNotice(SettingsUiLocalization.Get(Settings.SettingsLanguage).WorkshopOverlayUnavailableNotice,
                    NotificationSeverity.Error);
                return;
            }

            SteamFriends.ActivateGameOverlayToWebPage(
                "https://steamcommunity.com/sharedfiles/filedetails/?id=" + workshopId);
        }
    }
}
