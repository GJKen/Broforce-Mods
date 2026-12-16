using Utility.Platforms.Desktop;

namespace TestMod
{
    internal static class BossRushLauncher
    {
        private static bool _launching;
        private static bool _leftMainMenu;

        internal static bool CanLaunch
        {
            get
            {
                return !_launching && MainMenu.instance != null && MainMenu.instance.MenuActive &&
                    LevelSelectionController.IsMainMenuScene && Connect.IsOffline;
            }
        }

        internal static bool Launch()
        {
            if (!CanLaunch) return false;

            var controllerId = DesktopControllerUserManagerBase.PrimaryUserId;
            if (controllerId < 0 || controllerId > 7) controllerId = 0;

            PlaytomicController.hasChosenBossRushDemo = true;
            HeroUnlockController.ClearHeroUnlockIntervals();
            LevelSelectionController.ResetLevelAndGameModeToDefault();
            PlayerProgress.Instance.truckBloodSplatter = 0;
            PlayerProgress.Instance.lastMissionThatBloodiedTheTruck = string.Empty;
            HeroUnlockController.Initialize();

            GameState.Instance.ResetToDefault();
            PlayerProgress.Instance.arcadeIsInHardMode = false;
            GameState.Instance.arcadeHardMode = false;
            var campaign = LevelSelectionController.ExhibitionCampaign;
            LevelSelectionController.DefaultCampaign = campaign;
            GameState.Instance.campaignName = campaign;
            GameState.Instance.sceneToLoad = LevelSelectionController.JoinScene;
            GameState.Instance.gameMode = GameMode.Campaign;
            GameState.Instance.loadMode = MapLoadMode.Campaign;
            GameState.Instance.Apply();
            _launching = true;
            Plugin.QueueBossRushAutoJoin(controllerId);
            MainMenu.instance.MenuActive = false;
            GameState.FadeToNextScene(string.Empty);
            return true;
        }

        internal static void OnSceneChanged(string sceneName)
        {
            if (!_launching) return;

            if (sceneName != LevelSelectionController.MainMenuScene)
            {
                _leftMainMenu = true;
            }
            else if (_leftMainMenu)
            {
                _launching = false;
                _leftMainMenu = false;
            }
        }
    }
}
