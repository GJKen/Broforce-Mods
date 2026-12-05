using HarmonyLib;

namespace BroforceBugFix
{
    internal static class BlockCacheInitializationFix
    {
        private const string HarmonyId = "GJKen.BroforceBugFix.BlockCacheInitialization";
        private static Harmony _harmony;

        internal static void Apply()
        {
            if (_harmony != null) return;
            var harmony = new Harmony(HarmonyId);
            harmony.Patch(AccessTools.Method(typeof(Block), "ResetBlock", null, null),
                new HarmonyMethod(typeof(BlockCacheInitializationFix), "Prefix", null),
                null, null, null);
            _harmony = harmony;
            Plugin.Log("Block cache initialization fix enabled.");
        }

        internal static void Remove()
        {
            if (_harmony == null) return;
            _harmony.UnpatchAll(HarmonyId);
            _harmony = null;
            Plugin.Log("Block cache initialization fix disabled.");
        }

        private static bool Prefix(bool ___hasDoneFirstFrame)
        {
            // Native Map.LoadArea also resets newly created background blocks during
            // a cached reload, before FirstFrame saves their actual initial state.
            // Keep their prefab state for Map.Start; reset initialized blocks normally.
            // Remove when upstream only resets blocks whose initial state was saved.
            return ___hasDoneFirstFrame;
        }
    }
}
