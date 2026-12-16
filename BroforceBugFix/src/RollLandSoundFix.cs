using System;
using HarmonyLib;
using UnityEngine;

namespace BroforceBugFix
{
    internal static class RollLandSoundFix
    {
        private const string HarmonyId = "GJKen.BroforceBugFix.RollLandSound";
        private static readonly Func<BroBase, SoundHolderVoice> GetVoice =
            AccessTools.MethodDelegate<Func<BroBase, SoundHolderVoice>>(
                AccessTools.PropertyGetter(typeof(BroBase), "SoundHolderVoice"), null, true, null);
        private static Harmony _harmony;

        internal static void Apply()
        {
            if (_harmony != null) return;
            var harmony = new Harmony(HarmonyId);
            harmony.Patch(AccessTools.DeclaredMethod(typeof(BroBase), "PlayRollLandSound", null, null),
                new HarmonyMethod(typeof(RollLandSoundFix), "Prefix", null), null, null, null);
            _harmony = harmony;
            Plugin.Log("Roll landing sound fix enabled.");
        }

        internal static void Remove()
        {
            if (_harmony == null) return;
            _harmony.UnpatchAll(HarmonyId);
            _harmony = null;
            Plugin.Log("Roll landing sound fix disabled.");
        }

        private static bool Prefix(BroBase __instance, ref float ___lastLandSoundTime)
        {
            if (Time.time - ___lastLandSoundTime <= 2f || __instance.BypassNewVoices ||
                GetVoice(__instance) != null) return true;
            // Broforce's Expendabros prefabs lack the new voice holder, but this
            // native sound method dereferences it. Remove when upstream checks it.
            ___lastLandSoundTime = Time.time;
            return false;
        }
    }
}
