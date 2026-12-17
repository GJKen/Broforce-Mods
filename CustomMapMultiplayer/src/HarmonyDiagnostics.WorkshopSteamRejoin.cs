using HarmonyLib;
using System.Reflection;
using Steamworks;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static MethodInfo _workshopGeneratePlayerId;

        private static void PatchWorkshopSteamRejoin()
        {
            _workshopGeneratePlayerId = AccessTools.Method(typeof(ConnectionLayer), "GeneratePlayerID", null, null);
            _harmony.Patch(AccessTools.Method(typeof(SteamLayer), "LobbyChatUpdate_Callback", null, null),
                null, new HarmonyMethod(GetPatchMethod("WorkshopSteamMemberEnteredPostfix")), null, null);
        }

        private static void WorkshopSteamMemberEnteredPostfix(LobbyChatUpdate_t __0)
        {
            var layer = Connect.Layer as SteamLayer;
            var settings = Plugin.Settings;
            if (__0.m_rgfChatMemberStateChange != 1U || layer == null || layer.IsOffline ||
                !layer.IsHost || settings == null || !settings.EnableOnlineWorkshopInjection ||
                string.IsNullOrEmpty(GetConfiguredWorkshopId()) || !PID.ServerHasBeenSet ||
                layer.LobbySteamId.m_SteamID != __0.m_ulSteamIDLobby ||
                __0.m_ulSteamIDUserChanged == SteamLayer.steamID.m_SteamID ||
                !layer.GetLobbyMembers().Contains(new CSteamID(__0.m_ulSteamIDUserChanged)))
                return;

            IDWrapper retained = null;
            var underlyingId = __0.m_ulSteamIDUserChanged.ToString();
            foreach (var pair in layer.PlayerIDPairs)
            {
                if (pair.Value.UnderlyingID == underlyingId)
                {
                    retained = pair.Value;
                    break;
                }
            }
            if (retained == null || retained.HaveRequestedSyncStateFromPlayer ||
                retained.HaveSentSyncStateToPlayer)
                return;

            // A fast Steam rejoin can retain the old unsynchronized peer on the host
            // while the client resets its PIDs. Native first contact skips known peers.
            // Pass the stored wrapper so GeneratePlayerID reuses and rebroadcasts its PID,
            // the other peer mappings and the server PID through the native RPC path.
            _workshopGeneratePlayerId.Invoke(layer, new object[] { retained });
            DiagnosticLog.Info("Reannounced retained unsynchronized Workshop peer IDs after Steam lobby entry.");
        }
    }
}
