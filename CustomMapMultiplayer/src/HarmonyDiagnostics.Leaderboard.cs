using System;
using HarmonyLib;
using Utility;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static void PatchLeaderboardPauseInput()
        {
            _harmony.Patch(GetInstanceMethod(typeof(PauseController), "Update"),
                new HarmonyMethod(GetPatchMethod("LeaderboardPauseInputPrefix")), null, null, null);
        }

        private static bool LeaderboardPauseInputPrefix()
        {
            return Plugin.HandleLeaderboardPauseInput();
        }

        internal static bool CanShowLeaderboardMenuItem()
        {
            return GameState.Instance != null && GameState.Instance.loadCustomCampaign &&
                Map.MapData != null && !Map.isEditing && !LevelEditorGUI.levelEditorActive &&
                !SceneLoader.IsSceneLoading;
        }

        internal static ulong GetCurrentLeaderboardWorkshopId()
        {
            // CMM joining players use the identity adopted from the host, never their saved map.
            ulong id;
            if (IsLoadedWorkshopMap() && UInt64.TryParse(GetConfiguredWorkshopId(), out id))
                return id;
            var level = LevelSelectionController.currentWorkshopLevel;
            return level == null ? 0 : level.fileid.m_PublishedFileId;
        }
    }
}
