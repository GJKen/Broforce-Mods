using System;
using UnityModManagerNet;
using UnityEngine;

namespace BroforceBugFix
{
    public static class Plugin
    {
        private static bool _modEnabled;

        internal static UnityModManager.ModEntry ModEntry { get; private set; }
        internal static BugFixSettings Settings { get; private set; }

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            if (modEntry == null)
            {
                return false;
            }

            ModEntry = modEntry;
            modEntry.OnToggle = OnToggle;
            modEntry.OnUnload = OnUnload;
            modEntry.OnGUI = OnGUI;
            modEntry.OnSaveGUI = SaveSettings;
            try
            {
                Settings = UnityModManager.ModSettings.Load<BugFixSettings>(modEntry) ??
                           new BugFixSettings();
            }
            catch (Exception exception)
            {
                Settings = new BugFixSettings();
                modEntry.Logger.LogException(
                    "Bug-fix settings load failed; defaults are active",
                    exception);
            }

            Settings.EnableAllFixes = AreAllFixesEnabled(Settings);

            Log("Broforce Bug Fix loaded.");
            return true;
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool enabled)
        {
            try
            {
                _modEnabled = enabled;
                ApplyConfiguredFixes();
                SaveSettings(modEntry);
                return true;
            }
            catch (Exception exception)
            {
                modEntry.Logger.LogException(
                    enabled ? "Bug-fix activation failed" : "Bug-fix deactivation failed",
                    exception);
                return false;
            }
        }

        private static bool OnUnload(UnityModManager.ModEntry modEntry)
        {
            try
            {
                _modEnabled = false;
                ApplyConfiguredFixes();
                SaveSettings(modEntry);
                ModEntry = null;
                Settings = null;
                return true;
            }
            catch (Exception exception)
            {
                modEntry.Logger.LogException("Bug-fix unload failed", exception);
                return false;
            }
        }

        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            if (Settings == null)
            {
                return;
            }

            var chinese = Application.systemLanguage.ToString().StartsWith(
                "Chinese", StringComparison.OrdinalIgnoreCase);
            var allFixesChanged = DrawToggle(ref Settings.EnableAllFixes,
                chinese ? "启用全部修复" : "Enable all bug fixes");
            if (allFixesChanged)
            {
                SetAllFixes(Settings, Settings.EnableAllFixes);
            }

            GUILayout.Space(6f);
            GUILayout.Label(chinese ? "独立修复" : "Individual fixes");
            var changed = allFixesChanged;
            changed |= DrawToggle(ref Settings.EnableDoodadCrateReentryFix,
                chinese ? "防止爆炸弹药箱递归坍塌" : "Prevent recursive explosive-ammo crate collapse");
            changed |= DrawToggle(ref Settings.EnableLobbyJoinStreamFix,
                chinese ? "加入房间时清理上次残留的网络消息" : "Clear a stalled previous room's network stream when joining");
            changed |= DrawToggle(ref Settings.EnableFaceHuggerDetachFix,
                chinese ? "修复蛇/抱脸虫脱离错误及反复出血" : "Fix snake/facehugger detach errors and repeated bleeding");
            changed |= DrawToggle(ref Settings.EnableAlienEggCleanupFix,
                chinese ? "修复换关时异形卵清理错误" : "Fix alien egg cleanup after the map is unloaded");
            changed |= DrawToggle(ref Settings.EnableSandstormSetupFix,
                chinese ? "沙尘暴初始化等待地图数据就绪" : "Wait for map data before sandstorm setup");
            changed |= DrawToggle(ref Settings.EnableBroCeasarAudioFix,
                chinese ? "修复 Bro Caesar 技能后枪管循环声残留" : "Stop Bro Caesar's gun loop after the special");
            changed |= DrawToggle(ref Settings.EnableBlockCacheInitializationFix,
                chinese ? "修复地图缓存重载后地形显示异常" : "Fix terrain initialization on cached map reloads");
            changed |= DrawToggle(ref Settings.EnableRollLandSoundFix,
                chinese ? "修复角色翻滚落地时缺少语音导致的错误" : "Fix roll landing errors when a bro has no voice");
            changed |= DrawToggle(ref Settings.EnableThrowAnimationReleaseFix,
                chinese ? "修复投掷出手帧按下键重复投掷" : "Prevent repeated throws when pressing down on the release frame");

            if (changed && !allFixesChanged)
            {
                Settings.EnableAllFixes = AreAllFixesEnabled(Settings);
            }

            if (changed)
            {
                try
                {
                    ApplyConfiguredFixes();
                }
                catch (Exception exception)
                {
                    modEntry.Logger.LogException(
                        "Applying changed bug-fix settings failed",
                        exception);
                }
            }
        }

        private static bool DrawToggle(ref bool value, string label)
        {
            var previous = value;
            value = GUILayout.Toggle(value, label);
            return previous != value;
        }

        private static void ApplyConfiguredFixes()
        {
            var settings = Settings;
            var enabled = _modEnabled && settings != null;
            if (enabled && settings.EnableDoodadCrateReentryFix)
                DoodadCrateReentryFix.Apply();
            else
                DoodadCrateReentryFix.Remove();

            if (enabled && settings.EnableLobbyJoinStreamFix)
                LobbyJoinStreamFix.Apply();
            else
                LobbyJoinStreamFix.Remove();

            if (enabled && settings.EnableFaceHuggerDetachFix)
                FaceHuggerDetachFix.Apply();
            else
                FaceHuggerDetachFix.Remove();

            if (enabled && settings.EnableAlienEggCleanupFix)
                AlienEggCleanupFix.Apply();
            else
                AlienEggCleanupFix.Remove();

            if (enabled && settings.EnableSandstormSetupFix)
                SandstormSetupFix.Apply();
            else
                SandstormSetupFix.Remove();

            if (enabled && settings.EnableBroCeasarAudioFix)
                BroCeasarAudioFix.Apply();
            else
                BroCeasarAudioFix.Remove();

            if (enabled && settings.EnableBlockCacheInitializationFix)
                BlockCacheInitializationFix.Apply();
            else
                BlockCacheInitializationFix.Remove();

            if (enabled && settings.EnableRollLandSoundFix)
                RollLandSoundFix.Apply();
            else
                RollLandSoundFix.Remove();

            if (enabled && settings.EnableThrowAnimationReleaseFix)
                ThrowAnimationReleaseFix.Apply();
            else
                ThrowAnimationReleaseFix.Remove();
        }

        private static void SetAllFixes(BugFixSettings settings, bool enabled)
        {
            settings.EnableDoodadCrateReentryFix = enabled;
            settings.EnableLobbyJoinStreamFix = enabled;
            settings.EnableFaceHuggerDetachFix = enabled;
            settings.EnableAlienEggCleanupFix = enabled;
            settings.EnableSandstormSetupFix = enabled;
            settings.EnableBroCeasarAudioFix = enabled;
            settings.EnableBlockCacheInitializationFix = enabled;
            settings.EnableRollLandSoundFix = enabled;
            settings.EnableThrowAnimationReleaseFix = enabled;
        }

        private static bool AreAllFixesEnabled(BugFixSettings settings)
        {
            return settings.EnableDoodadCrateReentryFix &&
                   settings.EnableLobbyJoinStreamFix &&
                   settings.EnableFaceHuggerDetachFix &&
                   settings.EnableAlienEggCleanupFix &&
                   settings.EnableSandstormSetupFix &&
                   settings.EnableBroCeasarAudioFix &&
                   settings.EnableBlockCacheInitializationFix &&
                   settings.EnableRollLandSoundFix &&
                   settings.EnableThrowAnimationReleaseFix;
        }

        private static void SaveSettings(UnityModManager.ModEntry modEntry)
        {
            if (modEntry == null || Settings == null)
            {
                return;
            }

            try
            {
                UnityModManager.ModSettings.Save(Settings, modEntry);
            }
            catch (Exception exception)
            {
                modEntry.Logger.LogException("Bug-fix settings save failed", exception);
            }
        }

        internal static void Log(string message)
        {
            var modEntry = ModEntry;
            if (modEntry != null)
            {
                modEntry.Logger.Log(message);
            }
        }

        internal static void Warning(string message)
        {
            var modEntry = ModEntry;
            if (modEntry != null)
            {
                modEntry.Logger.Warning(message);
            }
        }
    }
}
