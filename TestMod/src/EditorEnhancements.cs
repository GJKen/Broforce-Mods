using HarmonyLib;
using UnityEngine;

namespace TestMod
{
    public static partial class Plugin
    {
        public static void SetSmokingGunEnabled(bool enabled)
        {
            if (Settings == null) return;
            Settings.EnableSmokingGun = enabled;
            // The native code also plays a sound and bounces the menu highlight.
            LevelEditorGUI.hackedEditorOn = enabled;
            SaveSettings(ModEntry);
        }

        internal static void ApplyEditorEnhancements()
        {
            // Leave manually entered codes alone when automatic activation is off.
            if (Settings.EnableSmokingGun) LevelEditorGUI.hackedEditorOn = true;
        }
    }

    [HarmonyPatch(typeof(LevelEditorGUI), "Start")]
    internal static class EditorHiddenOptionsPatch
    {
        private static void Prefix()
        {
            // Doodad lists are filtered during Start, before the editor is drawn.
            Plugin.ApplyEditorEnhancements();
        }
    }

    [HarmonyPatch(typeof(LevelEditorGUI), "AddDebugText")]
    internal static class EditorDebugTextPatch
    {
        private static bool Prefix()
        {
            // The native method clears the clock even though it only appends
            // debug output in the Unity editor. Skip that empty write in-game.
            return Application.isEditor;
        }
    }
}
