using UnityModManagerNet;

namespace BroforceBugFix
{
    public sealed class BugFixSettings : UnityModManager.ModSettings
    {
        public bool EnableAllFixes = true;
        public bool EnableDoodadCrateReentryFix = true;
        public bool EnableLobbyJoinStreamFix = true;
        public bool EnableFaceHuggerDetachFix = true;
        public bool EnableAlienEggCleanupFix = true;
        public bool EnableSandstormSetupFix = true;
        public bool EnableBroCeasarAudioFix = true;
        public bool EnableBlockCacheInitializationFix = true;
        public bool EnableRollLandSoundFix = true;
        public bool EnableThrowAnimationReleaseFix = true;
    }
}
