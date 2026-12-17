using HarmonyLib;
using System;
using System.Reflection;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static void PatchMissingWorkshopObjectSynchronization()
        {
            var scenePrefix = new HarmonyMethod(GetPatchMethod("MissingWorkshopSceneTransitionPrefix"));
            scenePrefix.priority = Priority.First;
            foreach (var name in new[] { "LoadNextScene", "LoadNextSceneFade", "LoadSceneCore" })
                _harmony.Patch(AccessTools.Method(typeof(GameModeController), name, null, null), scenePrefix, null, null, null);

            var syncPrefix = new HarmonyMethod(GetPatchMethod("MissingWorkshopObjectSynchronizationPrefix"));
            syncPrefix.priority = Priority.First;
            foreach (var method in new[] {
                AccessTools.Method(typeof(IDWrapper), "InitiateHandshakeWithLocalMachine", null, null),
                AccessTools.Method(typeof(ConnectionLayer), "InitiateHandshakeForConnection", null, null),
                AccessTools.Method(typeof(InstantiationController), "InstantiateRPC", null, null) })
                _harmony.Patch(method, syncPrefix, null, null, null);

            DiagnosticLog.Info("Missing Workshop client scene and object synchronization guards enabled.");
        }

        private static bool MissingWorkshopSceneTransitionPrefix(
            GameState sceneAndGameState, MethodBase __originalMethod)
        {
            if (!IsMissingWorkshopClientSession() || sceneAndGameState == null ||
                !sceneAndGameState.loadCustomCampaign ||
                string.Equals(sceneAndGameState.sceneToLoad, LevelSelectionController.MainMenuScene,
                    StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(sceneAndGameState.customLevelID, GetConfiguredWorkshopId(), StringComparison.Ordinal))
                return true;

            // Late join receives this GameState directly, bypassing GotoNextCampaignScene.
            // Reject it before LoadSceneCore applies gameplay state to the current menu.
            ShowMissingWorkshopSubscriptionNotice(GetConfiguredWorkshopId());
            LogMissingWorkshopLoadBlocked(__originalMethod.DeclaringType.Name + "." + __originalMethod.Name,
                sceneAndGameState.sceneToLoad);
            return false;
        }

        private static bool MissingWorkshopObjectSynchronizationPrefix(MethodBase __originalMethod)
        {
            if (!IsMissingWorkshopClientSession()) return true;

            // Native object replay continues after a rejected scene load, including
            // already queued InstantiateRPCs for Player, hero, helicopter and HUD.
            ShowMissingWorkshopSubscriptionNotice(GetConfiguredWorkshopId());
            LogMissingWorkshopLoadBlocked(__originalMethod.DeclaringType.Name + "." + __originalMethod.Name,
                string.Empty);
            return false;
        }
    }
}
