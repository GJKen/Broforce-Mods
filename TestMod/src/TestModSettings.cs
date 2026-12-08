using UnityModManagerNet;
using UnityEngine;

namespace TestMod
{
    public sealed class TestModSettings : UnityModManager.ModSettings
    {
        public bool EnableAutoKill;
        public string Language;
        public bool EnableEditorPreview;
        public bool EnableSmokingGun;
        public bool ClipboardSingleColumn;
        public bool ShowMapObjectNames;
        public KeyCode MapObjectNamesKey;
        public string SettingsPanel;
        public bool EnableGameSpeed;
        public float GameSpeed;
        public KeyCode PauseKey;
        public KeyCode FrameStepKey;
        public bool HoldToStep;
        public int FrameStepRepeatRate;
        public bool EnableFocusedCamera;
        public int CameraPlayerNumber;
        public bool EnableScreenShakeControl;
        public float ScreenShakeAmount = 1f;
        public bool ShowFrameRate;
        public KeyCode FrameRateToggleKey;
        public bool EnableFrameRateLimit;
        public int TargetFrameRate;
        public bool DisableVSync;
        public bool EnableSmallerHud;
        public bool EnableAvatarIdleFlash;
        public int HudScaleLevel;
        public int HudOffsetX;
        public int HudOffsetY;
        public PlayerHudSettings[] PlayerHuds;

        public TestModSettings()
        {
            EnableAutoKill = true;
            Language = "system";
            EnableEditorPreview = true;
            MapObjectNamesKey = KeyCode.None;
            SettingsPanel = "speed";
            GameSpeed = 1f;
            PauseKey = KeyCode.None;
            FrameStepKey = KeyCode.None;
            HoldToStep = true;
            FrameStepRepeatRate = 10;
            EnableFocusedCamera = false;
            CameraPlayerNumber = 0;
            ShowFrameRate = true;
            FrameRateToggleKey = KeyCode.None;
            EnableFrameRateLimit = false;
            TargetFrameRate = 60;
            DisableVSync = true;
            EnableSmallerHud = false;
            HudScaleLevel = 5;
        }
    }

    public sealed class PlayerHudSettings
    {
        public float ScaleLevel = 5f;
        public int OffsetX;
        public int OffsetY;
        public int LayoutDirection;
    }
}
