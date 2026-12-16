using System;
using HarmonyLib;
using UnityModManagerNet;
using UnityEngine;

namespace TestMod
{
    public static partial class Plugin
    {
        private static TestModBehaviour _behaviour;
        private static GameSpeedController _speedController;
        private static FrameRateController _frameRateController;
        private static Harmony _harmony;
        private static int _bindingTarget;
        private static int _ignoreHotkeysThroughFrame;

        internal static bool CapturingHotkey
        {
            get { return _bindingTarget != 0 || Time.frameCount <= _ignoreHotkeysThroughFrame; }
        }

        public static bool IsGameSpeedEnabled
        {
            get { return _speedController != null && Settings.EnableGameSpeed; }
        }

        public static float GameSpeed
        {
            get { return Settings == null ? 1f : Settings.GameSpeed; }
        }

        public static bool IsGamePaused
        {
            get { return _speedController != null && _speedController.IsPaused; }
        }

        internal static bool IsGameFrameFrozen
        {
            get { return _speedController != null && _speedController.IsFrozen; }
        }

        public static int SteppedFrames
        {
            get { return _speedController == null ? 0 : _speedController.SteppedFrames; }
        }

        public static bool IsFrameRateVisible
        {
            get { return _behaviour != null && Settings.ShowFrameRate; }
        }

        public static void SetMapObjectNamesVisible(bool visible)
        {
            if (Settings == null) return;
            Settings.ShowMapObjectNames = visible;
            SaveSettings(ModEntry);
        }

        public static void SetFrameRateVisible(bool visible)
        {
            if (Settings == null) return;
            Settings.ShowFrameRate = visible;
            SaveSettings(ModEntry);
        }

        public static bool IsFrameRateLimitEnabled
        {
            get { return _frameRateController != null && Settings.EnableFrameRateLimit; }
        }

        public static void SetFrameRateLimitEnabled(bool enabled)
        {
            if (Settings == null) return;
            Settings.EnableFrameRateLimit = enabled;
            if (_frameRateController != null) _frameRateController.ApplySettings();
            SaveSettings(ModEntry);
        }

        public static void SetTargetFrameRate(int frameRate)
        {
            if (frameRate != -1 && (frameRate < 1 || frameRate > 1000))
                throw new ArgumentOutOfRangeException("frameRate", "Use 1 to 1000, or -1 for unlimited.");
            if (Settings == null) return;
            Settings.EnableFrameRateLimit = true;
            Settings.TargetFrameRate = frameRate;
            if (frameRate > 0) _targetFrameRateText = frameRate.ToString();
            if (_frameRateController != null) _frameRateController.ApplySettings();
            SaveSettings(ModEntry);
        }

        public static void SetVSyncDisabled(bool disabled)
        {
            if (Settings == null) return;
            Settings.DisableVSync = disabled;
            if (_frameRateController != null) _frameRateController.ApplySettings();
            SaveSettings(ModEntry);
        }

        public static bool IsFocusedCameraEnabled
        {
            get { return Settings != null && Settings.EnableFocusedCamera; }
        }

        public static bool IsScreenShakeControlEnabled
        {
            get { return _behaviour != null && Settings != null && Settings.EnableScreenShakeControl; }
        }

        public static float ScreenShakeAmount
        {
            get { return Settings == null ? 1f : Settings.ScreenShakeAmount; }
        }

        public static void SetScreenShakeControlEnabled(bool enabled)
        {
            if (Settings == null) return;
            Settings.EnableScreenShakeControl = enabled;
            SaveSettings(ModEntry);
        }

        public static void SetScreenShakeAmount(float amount)
        {
            if (float.IsNaN(amount) || float.IsInfinity(amount) || amount < 0f || amount > 1f)
                throw new ArgumentOutOfRangeException("amount", "Use a screen shake amount between 0 and 1.");
            if (Settings == null) return;
            Settings.ScreenShakeAmount = amount;
            SaveSettings(ModEntry);
        }

        public static void SetFocusedCameraEnabled(bool enabled)
        {
            if (Settings == null) return;
            Settings.EnableFocusedCamera = enabled;
            if (_behaviour != null) _behaviour.UpdateCameraCompatibility();
            SaveSettings(ModEntry);
        }

        public static void SetCameraFollowPlayer(int playerNumber)
        {
            if (Settings == null) return;
            if (playerNumber < 0 || playerNumber > 3)
                throw new ArgumentOutOfRangeException("playerNumber", "Use a player number from 0 to 3.");
            Settings.CameraPlayerNumber = playerNumber;
            SaveSettings(ModEntry);
        }

        internal static int GetCameraFollowPlayer()
        {
            if (Settings == null) return -1;
            if (Connect.IsOffline) return Settings.CameraPlayerNumber;

            for (var playerNumber = 0; playerNumber < 4; playerNumber++)
            {
                if (HeroController.IsPlaying(playerNumber) && HeroController.PIDS[playerNumber] != null &&
                    HeroController.PIDS[playerNumber].IsMine)
                    return playerNumber;
            }

            return -1;
        }

        internal static bool IsPlayerIncludedInCameraFollow(int playerNumber)
        {
            if (!HeroController.IsPlaying(playerNumber)) return false;
            if (!IsFocusedCameraEnabled || Map.isEditing || GameModeController.LevelFinished)
                return true;

            var followPlayer = GetCameraFollowPlayer();
            if (followPlayer < 0) return true;

            var player = HeroController.players[followPlayer];
            if (player != null && player.character != null && player.character.health <= 0)
                return true;

            return playerNumber == followPlayer;
        }

        public static void SetGameSpeedEnabled(bool enabled)
        {
            if (Settings == null) return;
            if (SendGameSpeedCommand(SpeedCommand.Enable, enabled ? 1f : 0f)) return;
            Settings.EnableGameSpeed = enabled;
            if (_speedController != null) _speedController.ApplySettings();
            SaveSettings(ModEntry);
        }

        public static void SetGameSpeed(float speed)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed < 0f || speed > 4f)
                throw new ArgumentOutOfRangeException("speed", "Use a speed between 0 and 4.");
            if (Settings == null) return;
            if (SendGameSpeedCommand(SpeedCommand.Speed, speed)) return;
            Settings.EnableGameSpeed = true;
            if (speed > 0f) Settings.GameSpeed = Mathf.Max(0.01f, speed);
            if (_speedController != null) _speedController.SetPaused(speed == 0f);
            SaveSettings(ModEntry);
        }

        public static void SetGamePaused(bool paused)
        {
            if (Settings == null || _speedController == null) return;
            if (SendGameSpeedCommand(SpeedCommand.Pause, paused ? 1f : 0f)) return;
            Settings.EnableGameSpeed = true;
            _speedController.SetPaused(paused);
            SaveSettings(ModEntry);
        }

        public static bool StepOneFrame()
        {
            var requested = RequestGameSpeedStep();
            if (requested) SaveSettings(ModEntry);
            return requested;
        }

        internal static bool RequestGameSpeedStep()
        {
            if (_speedController == null || !CanStepGameFrame)
                return false;
            if (SendGameSpeedCommand(SpeedCommand.Step, 0f)) return true;
            Settings.EnableGameSpeed = true;
            _speedController.ApplySettings();
            return _speedController.RequestFrameStep();
        }

        internal static UnityModManager.ModEntry ModEntry { get; private set; }
        internal static TestModSettings Settings { get; private set; }

        internal static void QueueBossRushAutoJoin(int controllerId)
        {
            if (_behaviour != null)
            {
                _behaviour.QueueBossRushAutoJoin(controllerId);
            }
        }

        internal static bool AutoKillEnabled
        {
            get { return Settings != null && Settings.EnableAutoKill; }
        }

        public static bool IsAutoKillEnabled
        {
            get { return AutoKillEnabled; }
        }

        public static int LastKillCount
        {
            get { return _behaviour == null ? 0 : _behaviour.LastKillCount; }
        }

        public static void SetAutoKillEnabled(bool enabled)
        {
            if (Settings == null)
            {
                return;
            }

            Settings.EnableAutoKill = enabled;
            if (_behaviour != null)
            {
                _behaviour.OnAutoKillSettingChanged();
            }

            SaveSettings(ModEntry);
        }

        public static int KillVisibleEnemiesNow()
        {
            if (!AutoKillEnabled || _behaviour == null)
            {
                return 0;
            }

            return _behaviour.KillVisibleEnemies();
        }

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModEntry = modEntry;
            modEntry.OnToggle = OnToggle;
            modEntry.OnUnload = OnUnload;
            modEntry.OnGUI = OnGUI;
            modEntry.OnSaveGUI = OnSaveGUI;

            Settings = UnityModManager.ModSettings.Load<TestModSettings>(modEntry);
            if (Settings == null)
            {
                Settings = new TestModSettings();
            }

            NormalizeSettings();
            Log("Test Mod loaded.");
            return true;
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool enabled)
        {
            if (enabled)
            {
                Start();
            }
            else
            {
                Stop();
            }

            SaveSettings(modEntry);
            return true;
        }

        private static bool OnUnload(UnityModManager.ModEntry modEntry)
        {
            SaveSettings(modEntry);
            Stop();
            ReleaseSettingsUI();
            Settings = null;
            ModEntry = null;
            return true;
        }

        private static void OnSaveGUI(UnityModManager.ModEntry modEntry)
        {
            SaveSettings(modEntry);
        }

        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            if (Settings == null)
            {
                return;
            }

            DrawSettingsUI(modEntry);
        }

        private static void Start()
        {
            if (_behaviour == null)
            {
                _behaviour = TestModBehaviour.Create();
                _behaviour.gameObject.tag = "Unpausable";
                _harmony = new Harmony("GJKen.TestMod.GameSpeed");
                _harmony.PatchAll(typeof(Plugin).Assembly);
                ApplyEditorEnhancements();
                _speedController = _behaviour.gameObject.AddComponent<GameSpeedController>();
                _speedController.ApplySettings();
                _behaviour.gameObject.AddComponent<FrameRateDisplay>();
                _behaviour.gameObject.AddComponent<MapObjectNames>();
                _frameRateController = new FrameRateController();
                _frameRateController.ApplySettings();
                _smallerHudController = new SmallerHudController();
                _smallerHudController.ApplySettings();
            }
        }

        private static void Stop()
        {
            _bindingTarget = 0;
            EditorClipboard.Release();
            LevelEditorLocalization.Release();
            LevelEditorPreview.Release();
            StopPlayerCheats();
            if (_speedController != null) SendGameSpeedCommand(SpeedCommand.Enable, 0f);
            ResetGameSpeedNetwork();
            if (_smallerHudController != null)
            {
                _smallerHudController.Release();
                _smallerHudController = null;
            }
            if (_frameRateController != null)
            {
                _frameRateController.Release();
                _frameRateController = null;
            }
            if (_speedController != null)
            {
                _speedController.ReleaseTime();
                _speedController.enabled = false;
                _speedController = null;
            }
            if (_harmony != null)
            {
                _harmony.UnpatchAll(_harmony.Id);
                _harmony = null;
            }
            if (_behaviour != null)
            {
                _behaviour.Stop();
                _behaviour = null;
            }
        }

        private static void NormalizeSettings()
        {
            if (Settings.SettingsPanel != "speed" && Settings.SettingsPanel != "enemies" &&
                Settings.SettingsPanel != "camera" && Settings.SettingsPanel != "resolution" &&
                Settings.SettingsPanel != "fps" && Settings.SettingsPanel != "language" &&
                Settings.SettingsPanel != "cheats" && Settings.SettingsPanel != "hud" &&
                Settings.SettingsPanel != "editor")
                Settings.SettingsPanel = "speed";
            Settings.HudScaleLevel = Mathf.Clamp(Settings.HudScaleLevel, 0, 10);
            Settings.HudOffsetX = Mathf.Clamp(Settings.HudOffsetX, -200, 200);
            Settings.HudOffsetY = Mathf.Clamp(Settings.HudOffsetY, -200, 200);
            var playerHuds = Settings.PlayerHuds;
            if (playerHuds == null || playerHuds.Length != 4)
            {
                Settings.PlayerHuds = new PlayerHudSettings[4];
                if (playerHuds != null)
                    Array.Copy(playerHuds, Settings.PlayerHuds, System.Math.Min(playerHuds.Length, 4));
            }
            for (var playerNumber = 0; playerNumber < 4; playerNumber++)
            {
                if (Settings.PlayerHuds[playerNumber] == null)
                    Settings.PlayerHuds[playerNumber] = new PlayerHudSettings
                    {
                        ScaleLevel = Settings.HudScaleLevel,
                        OffsetX = Settings.HudOffsetX,
                        OffsetY = Settings.HudOffsetY
                    };
                var hud = Settings.PlayerHuds[playerNumber];
                if (float.IsNaN(hud.ScaleLevel) || float.IsInfinity(hud.ScaleLevel))
                    hud.ScaleLevel = 5f;
                hud.ScaleLevel = Mathf.Clamp(hud.ScaleLevel, 0f, 10f);
                hud.OffsetX = Mathf.Clamp(hud.OffsetX, -10000, 10000);
                hud.OffsetY = Mathf.Clamp(hud.OffsetY, -10000, 10000);
                hud.LayoutDirection = Mathf.Clamp(hud.LayoutDirection, -1, 1);
            }
            if (float.IsNaN(Settings.GameSpeed) || float.IsInfinity(Settings.GameSpeed))
                Settings.GameSpeed = 1f;
            Settings.GameSpeed = Mathf.Clamp(Settings.GameSpeed, 0.01f, 4f);
            Settings.FrameStepRepeatRate = Mathf.Clamp(Settings.FrameStepRepeatRate, 1, 60);
            Settings.CameraPlayerNumber = Mathf.Clamp(Settings.CameraPlayerNumber, 0, 3);
            if (float.IsNaN(Settings.ScreenShakeAmount) || float.IsInfinity(Settings.ScreenShakeAmount))
                Settings.ScreenShakeAmount = 1f;
            Settings.ScreenShakeAmount = Mathf.Clamp01(Settings.ScreenShakeAmount);
            if (Settings.TargetFrameRate != -1)
                Settings.TargetFrameRate = Settings.TargetFrameRate == 0 ? 60 :
                    Mathf.Clamp(Settings.TargetFrameRate, 1, 1000);
            if (!Enum.IsDefined(typeof(KeyCode), Settings.PauseKey)) Settings.PauseKey = KeyCode.None;
            if (!Enum.IsDefined(typeof(KeyCode), Settings.FrameStepKey) ||
                Settings.FrameStepKey == Settings.PauseKey) Settings.FrameStepKey = KeyCode.None;
            if (!Enum.IsDefined(typeof(KeyCode), Settings.FrameRateToggleKey) ||
                Settings.FrameRateToggleKey == Settings.PauseKey ||
                Settings.FrameRateToggleKey == Settings.FrameStepKey) Settings.FrameRateToggleKey = KeyCode.None;
            if (!Enum.IsDefined(typeof(KeyCode), Settings.MapObjectNamesKey) ||
                Settings.MapObjectNamesKey == Settings.PauseKey ||
                Settings.MapObjectNamesKey == Settings.FrameStepKey ||
                Settings.MapObjectNamesKey == Settings.FrameRateToggleKey) Settings.MapObjectNamesKey = KeyCode.None;
            if (!string.Equals(Settings.Language, "en", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(Settings.Language, "zh", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(Settings.Language, "system", StringComparison.OrdinalIgnoreCase))
            {
                Settings.Language = "system";
            }
        }

        private static int GetLanguageIndex(string language)
        {
            if (string.Equals(language, "en", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            if (string.Equals(language, "zh", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }

            return 0;
        }

        internal static bool IsChinese()
        {
            if (string.Equals(Settings.Language, "zh", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(Settings.Language, "en", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return Application.systemLanguage.ToString().StartsWith(
                "Chinese", StringComparison.OrdinalIgnoreCase);
        }

        private static void SaveSettings(UnityModManager.ModEntry modEntry)
        {
            if (Settings != null && modEntry != null)
            {
                UnityModManager.ModSettings.Save(Settings, modEntry);
            }
        }

        internal static void Log(string message)
        {
            if (ModEntry != null)
            {
                ModEntry.Logger.Log(message);
            }
        }
    }
}
